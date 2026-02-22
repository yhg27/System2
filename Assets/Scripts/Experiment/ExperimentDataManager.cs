using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Points;

namespace Experiment
{
    /// <summary>
    /// Manages experiment data collection and tracking for the VR drone path study.
    /// Tracks all metrics in real-time and saves to JSON on trial submission.
    /// </summary>
    public class ExperimentDataManager : MonoBehaviour
    {
        #region Singleton
        private static ExperimentDataManager _instance;
        public static ExperimentDataManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<ExperimentDataManager>();
                }
                return _instance;
            }
        }
        #endregion

        [Header("Experiment Configuration")]
        [Tooltip("Participant ID (P01-P16)")]
        public string participantID = "P01";

        [Tooltip("Task variant for this build")]
        public TaskVariant taskVariant = TaskVariant.RoomView_Staircase;

        [Header("References")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private FlightPathManager _flightPathManager;
        [SerializeField] private PointPlacementManager _pointPlacementManager;
        [SerializeField] private DronePathFollower _dronePathFollower;
        [Tooltip("Optional. When set, path coordinates are saved in this transform's local space (e.g. 6.02.2026 model root). Leave empty to auto-find '6.02.2026' in hierarchy.")]
        [SerializeField] private Transform _pathwayOrigin;

        [Header("Tracking Settings")]
        [SerializeField] private float _movementSampleRate = 0.1f; // 10Hz

        // Trial state
        private bool _trialActive = false;
        private float _trialStartTime;
        private float _lastMovementSampleTime;

        // Waypoint tracking
        private List<WaypointData> _waypoints = new List<WaypointData>();
        private int _totalPointsPlaced = 0;
        private int _totalPointsDeleted = 0;
        private Dictionary<PointType, int> _pointTypeCount = new Dictionary<PointType, int>();

        // Path tracking
        private List<SegmentData> _segments = new List<SegmentData>();
        private int _placementBlockedCount = 0;
        private int _segmentBlockedCount = 0;

        // Movement tracking
        private List<MovementSample> _movementSamples = new List<MovementSample>();
        private Vector3 _lastCameraPosition;
        private float _totalDistanceMoved = 0f;

        // Drone tracking
        private float _droneFlightStartTime = -1f;
        private float _droneFlightDuration = 0f;
        private bool _droneFlightSuccess = false;

        // Event log
        private List<EventLogEntry> _eventLog = new List<EventLogEntry>();

        #region Unity Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            // Auto-find references if not set
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_flightPathManager == null) _flightPathManager = FindFirstObjectByType<FlightPathManager>();
            if (_pointPlacementManager == null) _pointPlacementManager = FindFirstObjectByType<PointPlacementManager>();
            if (_dronePathFollower == null) _dronePathFollower = FindFirstObjectByType<DronePathFollower>();
            if (_pathwayOrigin == null)
            {
                GameObject modelRoot = GameObject.Find("System 2 Model") ?? GameObject.Find("6.02.2026");
                if (modelRoot != null)
                {
                    _pathwayOrigin = modelRoot.transform;
                    Debug.Log($"[ExperimentDataManager] Pathway origin set to model '{modelRoot.name}' at world position {_pathwayOrigin.position}");
                }
            }

            // Initialize point type counter
            _pointTypeCount[PointType.FlyThrough] = 0;
            _pointTypeCount[PointType.StopAndRotate] = 0;
            _pointTypeCount[PointType.Record360] = 0;
        }

        private void Start()
        {
            // Trial no longer starts automatically - user must press Start button
            // StartTrial(); // REMOVED: Now started manually via Start button
            Debug.Log($"[ExperimentDataManager] Ready. Waiting for Start button to begin trial: {participantID} - {taskVariant}");
        }

        private void Update()
        {
            if (!_trialActive) return;

            // Sample camera movement at fixed rate
            float currentTime = Time.time - _trialStartTime;
            if (currentTime - _lastMovementSampleTime >= _movementSampleRate)
            {
                SampleCameraMovement(currentTime);
                _lastMovementSampleTime = currentTime;
            }
        }

        #endregion

        #region Trial Control

        /// <summary>
        /// Start the trial and begin tracking data.
        /// Called when user presses the Start button on wrist menu.
        /// </summary>
        public void StartTrial()
        {
            if (_trialActive)
            {
                Debug.LogWarning("[ExperimentDataManager] Trial already active! Cannot start again.");
                return;
            }

            // Reset tracking data
            _waypoints.Clear();
            _segments.Clear();
            _eventLog.Clear();
            _movementSamples.Clear();
            _totalPointsPlaced = 0;
            _totalPointsDeleted = 0;
            _placementBlockedCount = 0;
            _segmentBlockedCount = 0;
            _totalDistanceMoved = 0f;
            _droneFlightStartTime = -1f;
            _droneFlightDuration = 0f;
            _droneFlightSuccess = false;
            _pointTypeCount[PointType.FlyThrough] = 0;
            _pointTypeCount[PointType.StopAndRotate] = 0;
            _pointTypeCount[PointType.Record360] = 0;

            _trialActive = true;
            _trialStartTime = Time.time;
            _lastMovementSampleTime = 0f;
            
            if (_mainCamera != null)
            {
                _lastCameraPosition = _mainCamera.transform.position;
            }
            else
            {
                Debug.LogWarning("[ExperimentDataManager] Main camera reference is null! Camera movement tracking may not work.");
            }

            LogEvent("TrialStarted");
            Debug.Log("[ExperimentDataManager] ========================================");
            Debug.Log($"[ExperimentDataManager] TRIAL STARTED: {participantID} - {taskVariant}");
            Debug.Log($"[ExperimentDataManager] Start time: {Time.time}");
            Debug.Log($"[ExperimentDataManager] Data collection is now active.");
            Debug.Log("[ExperimentDataManager] ========================================");
        }

        /// <summary>
        /// Call this method when the user presses the Submit button.
        /// Stops tracking, calculates metrics, and saves data.
        /// </summary>
        public void SubmitTrial()
        {
            if (!_trialActive)
            {
                Debug.LogWarning("[ExperimentDataManager] ========================================");
                Debug.LogWarning("[ExperimentDataManager] SUBMIT FAILED: No active trial!");
                Debug.LogWarning("[ExperimentDataManager] You must click the START button first to begin data collection.");
                Debug.LogWarning("[ExperimentDataManager] ========================================");
                return;
            }

            Debug.Log("[ExperimentDataManager] Submitting trial data...");

            // Build full path: either backfill all segments from the completed route, or at least add last segment to End
            if (!RebuildSegmentsFromCompletedRoute())
            {
                CreateEndSegment();
            }

            // If the user started the drone this trial but submitted before it finished, still count as success
            if (_droneFlightStartTime >= 0 && !_droneFlightSuccess)
            {
                _droneFlightSuccess = true;
                Debug.Log("[ExperimentDataManager] Drone was started this trial; marking droneFlight.success = true for save.");
            }
            
            _trialActive = false;
            LogEvent("TrialSubmitted");

            // Save data
            try
            {
                Debug.Log($"[ExperimentDataManager] About to call SaveTrialData()...");
                Debug.Log($"[ExperimentDataManager] Waypoints count: {_waypoints.Count}");
                Debug.Log($"[ExperimentDataManager] Segments count: {_segments.Count}");
                Debug.Log($"[ExperimentDataManager] Event log count: {_eventLog.Count}");
                
                string filePath = SaveTrialData();
                Debug.Log($"[ExperimentDataManager] ========================================");
                Debug.Log($"[ExperimentDataManager] Trial complete! Data saved to: {filePath}");
                Debug.Log($"[ExperimentDataManager] ========================================");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ExperimentDataManager] ========================================");
                Debug.LogError($"[ExperimentDataManager] CRITICAL ERROR: Failed to save trial data!");
                Debug.LogError($"[ExperimentDataManager] Error: {e.Message}");
                Debug.LogError($"[ExperimentDataManager] Stack trace: {e.StackTrace}");
                Debug.LogError($"[ExperimentDataManager] ========================================");
            }
        }
        
        private void CreateEndSegment()
        {
            if (_flightPathManager == null) return;
            
            var endPoint = _flightPathManager.GetEndPoint();
            if (endPoint == null) return;
            
            // Find the last active waypoint
            var activeWaypoints = _waypoints.Where(w => !w.wasDeleted).OrderBy(w => w.id).ToList();
            if (activeWaypoints.Count == 0) return;
            
            var lastWaypoint = activeWaypoints[activeWaypoints.Count - 1];
            
            // Create segment from last waypoint to end point
            OnSegmentCreated(
                lastWaypoint.id,
                -2, // End point ID
                lastWaypoint.position,
                endPoint.Position
            );
        }

        /// <summary>
        /// Rebuild _segments from the completed route so the full path (Start → waypoints → End) is saved.
        /// Path mode may not have fired OnSegmentCreated for every link; this ensures we have all segments.
        /// Returns true if segments were rebuilt (caller can skip CreateEndSegment).
        /// </summary>
        private bool RebuildSegmentsFromCompletedRoute()
        {
            if (_flightPathManager == null || _pointPlacementManager == null) return false;
            var route = _flightPathManager.GetActiveRoute();
            if (route == null || route.PointIds == null || route.PointIds.Count < 2) return false;

            var ids = route.PointIds;
            var fromPos = GetWorldPositionForPointId(ids[0]);
            if (!fromPos.HasValue) return false;

            _segments.Clear();
            float timestamp = Time.time - _trialStartTime;
            for (int i = 1; i < ids.Count; i++)
            {
                var toPos = GetWorldPositionForPointId(ids[i]);
                if (!toPos.HasValue) return false;
                float length3D = Vector3.Distance(fromPos.Value, toPos.Value);
                float lengthHorizontal = Vector3.Distance(
                    new Vector3(fromPos.Value.x, 0, fromPos.Value.z),
                    new Vector3(toPos.Value.x, 0, toPos.Value.z)
                );
                float verticalChange = Mathf.Abs(toPos.Value.y - fromPos.Value.y);
                float angularChange = 0f;
                if (_segments.Count > 0)
                {
                    var prev = _segments[_segments.Count - 1];
                    Vector3 prevDir = (prev.toPos - prev.fromPos).normalized;
                    Vector3 curDir = (toPos.Value - fromPos.Value).normalized;
                    angularChange = Vector3.Angle(prevDir, curDir);
                }
                _segments.Add(new SegmentData
                {
                    fromId = ids[i - 1],
                    toId = ids[i],
                    fromPos = fromPos.Value,
                    toPos = toPos.Value,
                    length3D = length3D,
                    lengthHorizontal = lengthHorizontal,
                    verticalChange = verticalChange,
                    angularChangeDeg = angularChange,
                    wasBlocked = false,
                    timestamp = timestamp
                });
                fromPos = toPos;
            }
            Debug.Log($"[ExperimentDataManager] Rebuilt {_segments.Count} segments from completed route (full path will be in dronePlannedMovement).");
            return true;
        }

        private System.Nullable<Vector3> GetWorldPositionForPointId(int pointId)
        {
            if (_flightPathManager == null || _pointPlacementManager == null) return null;
            if (pointId == -1)
            {
                var start = _flightPathManager.GetStartPoint();
                return start != null ? start.Position : (System.Nullable<Vector3>)null;
            }
            if (pointId == -2)
            {
                var end = _flightPathManager.GetEndPoint();
                return end != null ? end.Position : (System.Nullable<Vector3>)null;
            }
            var handle = _pointPlacementManager.GetPoint(pointId);
            return handle != null ? handle.transform.position : (System.Nullable<Vector3>)null;
        }

        #endregion

        #region Waypoint Tracking

        public void OnWaypointPlaced(Vector3 position, PointType type, float yaw)
        {
            if (!_trialActive) return;

            _totalPointsPlaced++;
            _pointTypeCount[type]++;

            int waypointId = _waypoints.Count + 1;
            float timestamp = Time.time - _trialStartTime;

            _waypoints.Add(new WaypointData
            {
                id = waypointId,
                position = position,
                type = type,
                yaw = yaw,
                timestamp = timestamp,
                wasDeleted = false
            });

            LogEvent("WaypointPlaced", $"ID={waypointId}, Type={type}");
        }

        public void OnWaypointDeleted(int waypointId)
        {
            if (!_trialActive) return;

            _totalPointsDeleted++;

            // Mark waypoint as deleted
            var waypoint = _waypoints.FirstOrDefault(w => w.id == waypointId);
            if (waypoint != null)
            {
                waypoint.wasDeleted = true;
            }

            LogEvent("WaypointDeleted", $"ID={waypointId}");
        }

        #endregion

        #region Path Tracking

        public void OnSegmentCreated(int fromId, int toId, Vector3 fromPos, Vector3 toPos)
        {
            if (!_trialActive) return;

            float timestamp = Time.time - _trialStartTime;
            float length3D = Vector3.Distance(fromPos, toPos);
            float lengthHorizontal = Vector3.Distance(
                new Vector3(fromPos.x, 0, fromPos.z),
                new Vector3(toPos.x, 0, toPos.z)
            );
            float verticalChange = Mathf.Abs(toPos.y - fromPos.y);

            // Calculate angular change (if not first segment)
            float angularChange = 0f;
            if (_segments.Count > 0)
            {
                var prevSegment = _segments[_segments.Count - 1];
                Vector3 prevDir = (prevSegment.toPos - prevSegment.fromPos).normalized;
                Vector3 currentDir = (toPos - fromPos).normalized;
                angularChange = Vector3.Angle(prevDir, currentDir);
            }

            _segments.Add(new SegmentData
            {
                fromId = fromId,
                toId = toId,
                fromPos = fromPos,
                toPos = toPos,
                length3D = length3D,
                lengthHorizontal = lengthHorizontal,
                verticalChange = verticalChange,
                angularChangeDeg = angularChange,
                wasBlocked = false,
                timestamp = timestamp
            });

            LogEvent("SegmentCreated", $"From={fromId} To={toId}");
        }

        public void OnPlacementBlocked(Vector3 position, string reason)
        {
            if (!_trialActive) return;

            _placementBlockedCount++;
            LogEvent("PlacementBlocked", reason);
        }

        public void OnSegmentBlocked(Vector3 fromPos, Vector3 toPos, string reason)
        {
            if (!_trialActive) return;

            _segmentBlockedCount++;
            LogEvent("SegmentBlocked", reason);
        }

        #endregion

        #region Movement Tracking

        private void SampleCameraMovement(float currentTime)
        {
            if (_mainCamera == null) return;

            Vector3 currentPos = _mainCamera.transform.position;
            
            // Calculate distance moved since last sample
            float distanceMoved = Vector3.Distance(_lastCameraPosition, currentPos);
            _totalDistanceMoved += distanceMoved;

            _movementSamples.Add(new MovementSample
            {
                time = currentTime,
                position = currentPos
            });

            _lastCameraPosition = currentPos;
        }

        #endregion

        #region Drone Tracking

        public void OnDroneFlightStarted()
        {
            if (!_trialActive) return;

            _droneFlightStartTime = Time.time - _trialStartTime;
            LogEvent("DroneFlightStarted");
        }

        public void OnDroneFlightCompleted(bool success)
        {
            if (!_trialActive) return;

            if (_droneFlightStartTime >= 0)
            {
                _droneFlightDuration = (Time.time - _trialStartTime) - _droneFlightStartTime;
            }
            _droneFlightSuccess = success;

            LogEvent("DroneFlightCompleted", $"Success={success}");
        }

        #endregion

        #region Event Logging

        private void LogEvent(string eventName, string details = "")
        {
            float timestamp = _trialActive ? (Time.time - _trialStartTime) : 0f;
            _eventLog.Add(new EventLogEntry
            {
                time = timestamp,
                eventName = eventName,
                details = details
            });
        }

        #endregion

        #region Data Calculation

        private PathMetrics CalculatePathMetrics()
        {
            var activeSegments = _segments.Where(s => !s.wasBlocked).ToList();

            // Get Start/End positions
            Vector3 startPos = Vector3.zero;
            Vector3 endPos = Vector3.zero;
            
            if (_flightPathManager != null)
            {
                var startPoint = _flightPathManager.GetStartPoint();
                var endPoint = _flightPathManager.GetEndPoint();
                
                if (startPoint != null)
                {
                    startPos = startPoint.Position;
                }
                
                if (endPoint != null)
                {
                    endPos = endPoint.Position;
                }
            }

            if (activeSegments.Count == 0)
            {
                return new PathMetrics
                {
                    startPosition = startPos,
                    endPosition = endPos
                };
            }

            float totalLength3D = activeSegments.Sum(s => s.length3D);
            float totalLengthHorizontal = activeSegments.Sum(s => s.lengthHorizontal);
            float totalVerticalChange = activeSegments.Sum(s => s.verticalChange);

            var lengths = activeSegments.Select(s => s.length3D).ToList();
            float avgSegmentLength = lengths.Average();
            float stdSegmentLength = CalculateStdDev(lengths);

            // Angular changes (skip first segment which has 0 angle)
            var angles = activeSegments.Skip(1).Select(s => s.angularChangeDeg).ToList();
            float avgAngularChange = angles.Count > 0 ? angles.Average() : 0f;
            float stdAngularChange = angles.Count > 0 ? CalculateStdDev(angles) : 0f;
            float maxAngularChange = angles.Count > 0 ? angles.Max() : 0f;

            return new PathMetrics
            {
                startPosition = startPos,
                endPosition = endPos,
                totalLength3D = totalLength3D,
                totalLengthHorizontal2D = totalLengthHorizontal,
                totalVerticalChange = totalVerticalChange,
                segmentCount = activeSegments.Count,
                avgSegmentLength = avgSegmentLength,
                stdSegmentLength = stdSegmentLength,
                avgAngularChangeDeg = avgAngularChange,
                stdAngularChangeDeg = stdAngularChange,
                maxAngularChangeDeg = maxAngularChange
            };
        }

        private float CalculateStdDev(List<float> values)
        {
            if (values.Count <= 1) return 0f;

            float avg = values.Average();
            float sumOfSquares = values.Sum(v => (v - avg) * (v - avg));
            return Mathf.Sqrt(sumOfSquares / values.Count);
        }

        /// <summary>
        /// Builds sampled path along the planned drone path in the same order as the cyan path:
        /// the connection order (route order) — Start, then each waypoint in the order it was connected, then End.
        /// Sampled every 0.1m; time = cumulative distance (meters). Matches the path formed by segment connections.
        /// </summary>
        private DronePlannedMovement BuildDronePlannedMovement()
        {
            const float sampleStepMeters = 0.1f;
            var samples = new List<MovementSample>();
            var activeSegments = _segments.Where(s => !s.wasBlocked).ToList();

            // Prefer route order (segment connection order) so samples match the cyan path exactly
            if (activeSegments.Count > 0)
            {
                float totalDist = 0f;
                foreach (var seg in activeSegments)
                {
                    float segLen = seg.length3D;
                    if (segLen <= 0f) continue;
                    int numSteps = Mathf.Max(1, Mathf.RoundToInt(segLen / sampleStepMeters));
                    for (int i = 0; i <= numSteps; i++)
                    {
                        float t = (numSteps > 0) ? (i / (float)numSteps) : 1f;
                        Vector3 pos = Vector3.Lerp(seg.fromPos, seg.toPos, t);
                        samples.Add(new MovementSample { time = totalDist + t * segLen, position = pos });
                    }
                    totalDist += segLen;
                }
                if (samples.Count > 0 && activeSegments.Count > 0)
                {
                    var lastSeg = activeSegments[activeSegments.Count - 1];
                    samples[samples.Count - 1] = new MovementSample { time = totalDist, position = lastSeg.toPos };
                }
                return new DronePlannedMovement { totalDistanceMoved = totalDist, samples = samples };
            }

            // Fallback: build from route PointIds (connection order) if we have a route but no segments
            var route = _flightPathManager != null ? _flightPathManager.GetActiveRoute() : null;
            if (route != null && route.PointIds != null && route.PointIds.Count >= 2)
            {
                var ids = route.PointIds;
                var polyline = new List<Vector3>();
                foreach (int id in ids)
                {
                    var pos = GetWorldPositionForPointId(id);
                    if (pos.HasValue) polyline.Add(pos.Value);
                }
                if (polyline.Count >= 2)
                {
                    float totalDist = 0f;
                    for (int i = 0; i < polyline.Count - 1; i++)
                    {
                        Vector3 from = polyline[i], to = polyline[i + 1];
                        float segLen = Vector3.Distance(from, to);
                        if (segLen <= 0f) continue;
                        int numSteps = Mathf.Max(1, Mathf.RoundToInt(segLen / sampleStepMeters));
                        for (int j = 0; j <= numSteps; j++)
                        {
                            float t = (numSteps > 0) ? (j / (float)numSteps) : 1f;
                            samples.Add(new MovementSample { time = totalDist + t * segLen, position = Vector3.Lerp(from, to, t) });
                        }
                        totalDist += segLen;
                    }
                    if (samples.Count > 0)
                        samples[samples.Count - 1] = new MovementSample { time = totalDist, position = polyline[polyline.Count - 1] };
                    return new DronePlannedMovement { totalDistanceMoved = totalDist, samples = samples };
                }
            }

            // Last fallback: Start + waypoints by id + End (legacy)
            Vector3? startPos = _flightPathManager != null && _flightPathManager.GetStartPoint() != null ? _flightPathManager.GetStartPoint().Position : (Vector3?)null;
            Vector3? endPos = _flightPathManager != null && _flightPathManager.GetEndPoint() != null ? _flightPathManager.GetEndPoint().Position : (Vector3?)null;
            var orderedById = _waypoints.Where(w => !w.wasDeleted).OrderBy(w => w.id).ToList();
            if (!startPos.HasValue || !endPos.HasValue || orderedById.Count == 0)
                return new DronePlannedMovement { totalDistanceMoved = 0f, samples = samples };

            var line = new List<Vector3> { startPos.Value };
            foreach (var w in orderedById) line.Add(w.position);
            line.Add(endPos.Value);
            float d = 0f;
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector3 from = line[i], to = line[i + 1];
                float segLen = Vector3.Distance(from, to);
                if (segLen <= 0f) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt(segLen / sampleStepMeters));
                for (int j = 0; j <= n; j++)
                {
                    float t = (n > 0) ? (j / (float)n) : 1f;
                    samples.Add(new MovementSample { time = d + t * segLen, position = Vector3.Lerp(from, to, t) });
                }
                d += segLen;
            }
            if (samples.Count > 0)
                samples[samples.Count - 1] = new MovementSample { time = d, position = endPos.Value };
            return new DronePlannedMovement { totalDistanceMoved = d, samples = samples };
        }

        #endregion

        #region Data Saving

        private string SaveTrialData()
        {
            // Validate that we have trial data
            if (_trialStartTime <= 0)
            {
                throw new System.InvalidOperationException("Cannot save trial data: Trial was never started. _trialStartTime is invalid.");
            }

            float trialDuration = Time.time - _trialStartTime;
            var pathMetrics = CalculatePathMetrics();
            var activeWaypoints = _waypoints.Where(w => !w.wasDeleted).ToList();

            // Build trial data structure
            var trialData = new TrialData
            {
                metadata = new TrialMetadata
                {
                    participantId = participantID,
                    taskVariant = taskVariant.ToString(),
                    viewMode = GetViewMode(),
                    environment = GetEnvironment(),
                    unityVersion = Application.unityVersion,
                    timestampStart = DateTime.Now.AddSeconds(-trialDuration).ToString("o"),
                    timestampEnd = DateTime.Now.ToString("o"),
                    durationSeconds = trialDuration
                },

                waypointMetrics = new WaypointMetrics
                {
                    totalPlaced = _totalPointsPlaced,
                    totalDeleted = _totalPointsDeleted,
                    finalCount = activeWaypoints.Count,
                    byType = new WaypointTypeCounts
                    {
                        FlyThrough = _pointTypeCount[PointType.FlyThrough],
                        StopRotate = _pointTypeCount[PointType.StopAndRotate],
                        Record360 = _pointTypeCount[PointType.Record360]
                    }
                },

                pathMetrics = pathMetrics,

                errorMetrics = new ErrorMetrics
                {
                    placementBlockedCount = _placementBlockedCount,
                    segmentBlockedCount = _segmentBlockedCount,
                    submittedWithGaps = CheckForGaps(),
                    droneCollisions = 0, // TODO: Implement if needed
                    droneFlightFailed = !_droneFlightSuccess
                },

                participantMovement = new ParticipantMovement
                {
                    totalDistanceMoved = _totalDistanceMoved,
                    startPosition = _movementSamples.Count > 0 ? _movementSamples[0].position : Vector3.zero,
                    endPosition = _movementSamples.Count > 0 ? _movementSamples[_movementSamples.Count - 1].position : Vector3.zero
                },

                droneFlight = new DroneFlightData
                {
                    durationSeconds = _droneFlightDuration,
                    success = _droneFlightSuccess
                },

                dronePlannedMovement = BuildDronePlannedMovement(),

                detailedWaypoints = _waypoints,
                detailedSegments = _segments,
                eventLog = _eventLog
            };

            if (_pathwayOrigin != null)
            {
                trialData = ConvertTrialDataToModelLocalSpace(CloneTrialData(trialData), _pathwayOrigin);
            }

            // Validate JSON serialization
            if (trialData == null)
            {
                throw new System.Exception("Trial data is null - cannot serialize to JSON");
            }

            // Serialize to JSON
            string json = JsonUtility.ToJson(trialData, true);
            
            if (string.IsNullOrEmpty(json))
            {
                throw new System.Exception("JSON serialization returned null or empty string");
            }
            
            Debug.Log($"[ExperimentDataManager] JSON serialized successfully. Length: {json.Length} characters");

            // Determine save path with timestamp to avoid overwriting
            string folderPath = GetSaveFolderPath();
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"{participantID}_System2_Planned path_{timestamp}.json";
            string fullPath = Path.Combine(folderPath, fileName);

            // Ensure directory exists
            Directory.CreateDirectory(folderPath);

            // Write to file
            try
            {
                // Verify directory was created
                if (!Directory.Exists(folderPath))
                {
                    Debug.LogError($"[ExperimentDataManager] ERROR: Directory does not exist after creation: {folderPath}");
                    throw new System.Exception($"Failed to create directory: {folderPath}");
                }

                Debug.Log($"[ExperimentDataManager] Writing file to: {fullPath}");
                Debug.Log($"[ExperimentDataManager] File size: {json.Length} bytes");
                
                File.WriteAllText(fullPath, json);
                
                // Verify file was actually written
                if (!File.Exists(fullPath))
                {
                    Debug.LogError($"[ExperimentDataManager] ERROR: File does not exist after write operation!");
                    throw new System.Exception($"File write appeared to succeed but file not found: {fullPath}");
                }

                // Get file info to confirm
                FileInfo fileInfo = new FileInfo(fullPath);
                Debug.Log($"[ExperimentDataManager] File verified. Size on disk: {fileInfo.Length} bytes");
                
                // Log with clear formatting for easy copy-paste
                Debug.Log($"[ExperimentDataManager] ========================================");
                Debug.Log($"[ExperimentDataManager] TRIAL DATA SAVED SUCCESSFULLY!");
                Debug.Log($"[ExperimentDataManager] File: {fileName}");
                Debug.Log($"[ExperimentDataManager] Full Path: {fullPath}");
                Debug.Log($"[ExperimentDataManager] File Size: {fileInfo.Length} bytes");
                Debug.Log($"[ExperimentDataManager] ========================================");
                
                // Also log the persistent data path for reference
                Debug.Log($"[ExperimentDataManager] Persistent Data Path: {Application.persistentDataPath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ExperimentDataManager] ========================================");
                Debug.LogError($"[ExperimentDataManager] ERROR saving trial data!");
                Debug.LogError($"[ExperimentDataManager] Error Message: {e.Message}");
                Debug.LogError($"[ExperimentDataManager] Attempted path: {fullPath}");
                Debug.LogError($"[ExperimentDataManager] Directory exists: {Directory.Exists(folderPath)}");
                Debug.LogError($"[ExperimentDataManager] Stack trace: {e.StackTrace}");
                Debug.LogError($"[ExperimentDataManager] ========================================");
                throw;
            }
            
            return fullPath;
        }

        /// <summary>Deep clone trial data so we can convert positions without mutating internal state.</summary>
        private TrialData CloneTrialData(TrialData src)
        {
            var m = src.metadata;
            var meta = new TrialMetadata
            {
                participantId = m?.participantId,
                taskVariant = m?.taskVariant,
                viewMode = m?.viewMode,
                environment = m?.environment,
                unityVersion = m?.unityVersion,
                timestampStart = m?.timestampStart,
                timestampEnd = m?.timestampEnd,
                durationSeconds = m?.durationSeconds ?? 0f
            };
            var pm = src.pathMetrics;
            PathMetrics pathMetrics = null;
            if (pm != null)
                pathMetrics = new PathMetrics
                {
                    startPosition = pm.startPosition,
                    endPosition = pm.endPosition,
                    totalLength3D = pm.totalLength3D,
                    totalLengthHorizontal2D = pm.totalLengthHorizontal2D,
                    totalVerticalChange = pm.totalVerticalChange,
                    segmentCount = pm.segmentCount,
                    avgSegmentLength = pm.avgSegmentLength,
                    stdSegmentLength = pm.stdSegmentLength,
                    avgAngularChangeDeg = pm.avgAngularChangeDeg,
                    stdAngularChangeDeg = pm.stdAngularChangeDeg,
                    maxAngularChangeDeg = pm.maxAngularChangeDeg
                };
            var waypoints = src.detailedWaypoints == null ? new List<WaypointData>() : new List<WaypointData>(src.detailedWaypoints.Select(w => new WaypointData { id = w.id, position = w.position, type = w.type, yaw = w.yaw, timestamp = w.timestamp, wasDeleted = w.wasDeleted }));
            var segments = src.detailedSegments == null ? new List<SegmentData>() : new List<SegmentData>(src.detailedSegments.Select(s => new SegmentData { fromId = s.fromId, toId = s.toId, fromPos = s.fromPos, toPos = s.toPos, length3D = s.length3D, lengthHorizontal = s.lengthHorizontal, verticalChange = s.verticalChange, angularChangeDeg = s.angularChangeDeg, wasBlocked = s.wasBlocked, timestamp = s.timestamp }));
            DronePlannedMovement dpm = null;
            if (src.dronePlannedMovement != null && src.dronePlannedMovement.samples != null)
                dpm = new DronePlannedMovement { totalDistanceMoved = src.dronePlannedMovement.totalDistanceMoved, samples = new List<MovementSample>(src.dronePlannedMovement.samples.Select(s => new MovementSample { time = s.time, position = s.position })) };
            var part = src.participantMovement;
            ParticipantMovement partMov = null;
            if (part != null)
                partMov = new ParticipantMovement { totalDistanceMoved = part.totalDistanceMoved, startPosition = part.startPosition, endPosition = part.endPosition };
            var events = src.eventLog == null ? new List<EventLogEntry>() : new List<EventLogEntry>(src.eventLog.Select(e => new EventLogEntry { time = e.time, eventName = e.eventName, details = e.details }));
            return new TrialData
            {
                metadata = meta,
                waypointMetrics = src.waypointMetrics,
                pathMetrics = pathMetrics,
                errorMetrics = src.errorMetrics,
                participantMovement = partMov,
                droneFlight = src.droneFlight,
                dronePlannedMovement = dpm,
                detailedWaypoints = waypoints,
                detailedSegments = segments,
                eventLog = events
            };
        }

        /// <summary>
        /// Converts all position data in trial data from world space to the given transform's local space.
        /// Sets metadata.coordinateSpace and metadata.modelOriginName so loaders can convert back.
        /// </summary>
        private TrialData ConvertTrialDataToModelLocalSpace(TrialData data, Transform origin)
        {
            if (data.metadata == null) data.metadata = new TrialMetadata();
            data.metadata.coordinateSpace = "modelLocal";
            data.metadata.modelOriginName = origin.gameObject.name;

            if (data.pathMetrics != null)
            {
                data.pathMetrics.startPosition = origin.InverseTransformPoint(data.pathMetrics.startPosition);
                data.pathMetrics.endPosition = origin.InverseTransformPoint(data.pathMetrics.endPosition);
            }
            if (data.detailedWaypoints != null)
            {
                foreach (var w in data.detailedWaypoints)
                    w.position = origin.InverseTransformPoint(w.position);
            }
            if (data.detailedSegments != null)
            {
                foreach (var s in data.detailedSegments)
                {
                    s.fromPos = origin.InverseTransformPoint(s.fromPos);
                    s.toPos = origin.InverseTransformPoint(s.toPos);
                }
            }
            if (data.dronePlannedMovement?.samples != null)
            {
                foreach (var sample in data.dronePlannedMovement.samples)
                    sample.position = origin.InverseTransformPoint(sample.position);
            }
            if (data.participantMovement != null)
            {
                data.participantMovement.startPosition = origin.InverseTransformPoint(data.participantMovement.startPosition);
                data.participantMovement.endPosition = origin.InverseTransformPoint(data.participantMovement.endPosition);
            }
            Debug.Log($"[ExperimentDataManager] Saved path coordinates in model local space (origin: {origin.gameObject.name})");
            return data;
        }

        /// <summary>
        /// Gets the folder path where JSON files are saved. Useful for debugging.
        /// </summary>
        public string GetCurrentSaveFolder()
        {
            return GetSaveFolderPath();
        }

        /// <summary>
        /// Gets the persistent data path base directory. Useful for finding saved files.
        /// </summary>
        public string GetPersistentDataPath()
        {
            return Application.persistentDataPath;
        }

        /// <summary>
        /// Diagnostic method to check if files exist in the save folder.
        /// Call this from Unity Console or Inspector to debug file saving issues.
        /// </summary>
        [ContextMenu("Check Saved Files")]
        public void CheckSavedFiles()
        {
            string folderPath = GetSaveFolderPath();
            Debug.Log($"[ExperimentDataManager] ========================================");
            Debug.Log($"[ExperimentDataManager] DIAGNOSTIC: Checking saved files");
            Debug.Log($"[ExperimentDataManager] Folder path: {folderPath}");
            Debug.Log($"[ExperimentDataManager] Folder exists: {Directory.Exists(folderPath)}");
            Debug.Log($"[ExperimentDataManager] Persistent data path: {Application.persistentDataPath}");
            
            if (Directory.Exists(folderPath))
            {
                string[] files = Directory.GetFiles(folderPath, "*.json");
                Debug.Log($"[ExperimentDataManager] Found {files.Length} JSON files:");
                foreach (string file in files)
                {
                    FileInfo info = new FileInfo(file);
                    Debug.Log($"[ExperimentDataManager]   - {Path.GetFileName(file)} ({info.Length} bytes, modified: {info.LastWriteTime})");
                }
            }
            else
            {
                Debug.LogWarning($"[ExperimentDataManager] WARNING: Save folder does not exist!");
            }
            Debug.Log($"[ExperimentDataManager] ========================================");
        }

        private string GetSaveFolderPath()
        {
            string basePath = Application.persistentDataPath;
            // Use actual task variant to create folder name
            string folderName = $"{GetViewMode()}_{GetEnvironment()}";
            string experimentFolder = Path.Combine(basePath, folderName);
            return experimentFolder;
        }

        private string GetViewMode()
        {
            return taskVariant.ToString().StartsWith("RoomView") ? "RoomView" : "BirdsEye";
        }

        private string GetEnvironment()
        {
            return taskVariant.ToString().EndsWith("Corridor") ? "Corridor" : "Staircase";
        }

        private bool CheckForGaps()
        {
            // Check if there are any disconnected segments in the final path
            if (_flightPathManager == null) return false;

            var activeRoute = _flightPathManager.ActiveRoute;
            if (activeRoute == null || activeRoute.PointCount <= 1) return false;

            // Check if waypoints are sequentially connected
            var pointIds = activeRoute.PointIds;
            for (int i = 0; i < pointIds.Count - 1; i++)
            {
                int currentId = pointIds[i];
                int nextId = pointIds[i + 1];

                // Check if there's a segment connecting them
                bool hasConnection = _segments.Any(s => 
                    !s.wasBlocked && 
                    s.fromId == currentId && 
                    s.toId == nextId
                );

                if (!hasConnection)
                {
                    return true; // Gap found
                }
            }

            return false;
        }

        #endregion
    }

    #region Data Structures

    public enum TaskVariant
    {
        RoomView_Corridor,
        RoomView_Staircase,
        BirdsEye_Corridor,
        BirdsEye_Staircase
    }

    public enum PointType
    {
        FlyThrough,
        StopAndRotate,
        Record360
    }

    [Serializable]
    public class TrialData
    {
        public TrialMetadata metadata;
        public WaypointMetrics waypointMetrics;
        public PathMetrics pathMetrics;
        public ErrorMetrics errorMetrics;
        public ParticipantMovement participantMovement;
        public DroneFlightData droneFlight;
        public DronePlannedMovement dronePlannedMovement;
        public List<WaypointData> detailedWaypoints;
        public List<SegmentData> detailedSegments;
        public List<EventLogEntry> eventLog;
    }

    [Serializable]
    public class TrialMetadata
    {
        public string participantId;
        public string taskVariant;
        public string viewMode;
        public string environment;
        public string unityVersion;
        public string timestampStart;
        public string timestampEnd;
        public float durationSeconds;
        /// <summary>If "modelLocal", path coordinates are relative to modelOriginName (e.g. 6.02.2026). Otherwise "world".</summary>
        public string coordinateSpace;
        /// <summary>Name of the GameObject used as pathway origin when coordinateSpace is modelLocal (e.g. "6.02.2026").</summary>
        public string modelOriginName;
    }

    [Serializable]
    public class WaypointMetrics
    {
        public int totalPlaced;
        public int totalDeleted;
        public int finalCount;
        public WaypointTypeCounts byType;
    }

    [Serializable]
    public class WaypointTypeCounts
    {
        public int FlyThrough;
        public int StopRotate;
        public int Record360;
    }

    [Serializable]
    public class PathMetrics
    {
        public Vector3 startPosition;
        public Vector3 endPosition;
        public float totalLength3D;
        public float totalLengthHorizontal2D;
        public float totalVerticalChange;
        public int segmentCount;
        public float avgSegmentLength;
        public float stdSegmentLength;
        public float avgAngularChangeDeg;
        public float stdAngularChangeDeg;
        public float maxAngularChangeDeg;
    }

    [Serializable]
    public class ErrorMetrics
    {
        public int placementBlockedCount;
        public int segmentBlockedCount;
        public bool submittedWithGaps;
        public int droneCollisions;
        public bool droneFlightFailed;
    }

    [Serializable]
    public class ParticipantMovement
    {
        public float totalDistanceMoved;
        public Vector3 startPosition;
        public Vector3 endPosition;
    }

    [Serializable]
    public class DronePlannedMovement
    {
        public float totalDistanceMoved;
        public List<MovementSample> samples;
    }

    [Serializable]
    public class DroneFlightData
    {
        public float durationSeconds;
        public bool success;
    }

    [Serializable]
    public class WaypointData
    {
        public int id;
        public Vector3 position;
        public PointType type;
        public float yaw;
        public float timestamp;
        public bool wasDeleted;
    }

    [Serializable]
    public class SegmentData
    {
        public int fromId;
        public int toId;
        public Vector3 fromPos;
        public Vector3 toPos;
        public float length3D;
        public float lengthHorizontal;
        public float verticalChange;
        public float angularChangeDeg;
        public bool wasBlocked;
        public float timestamp;
    }

    [Serializable]
    public class MovementSample
    {
        public float time;
        public Vector3 position;
    }

    [Serializable]
    public class EventLogEntry
    {
        public float time;
        public string eventName;
        public string details;
    }

    #endregion
}

