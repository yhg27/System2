using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Experiment;
using Points;

namespace Experiment
{
    /// <summary>
    /// Visualizes planned path from JSON and actual flight data for comparison.
    /// Used in Study 2 for user feedback and path adaptation.
    /// </summary>
    public class FlightDataVisualizer : MonoBehaviour
    {
        [Header("Data Sources")]
        [SerializeField] private string _plannedPathJsonPath;
        [SerializeField] private string _actualFlightJsonPath;
        [SerializeField] private bool _loadOnStart = false;
        [SerializeField] private bool _loadPlannedFromCurrentSession = true; // Auto-load from current path

        [Header("Visualization Settings")]
        [SerializeField] private Material _plannedPathMaterial;
        [SerializeField] private Material _actualPathMaterial;
        [SerializeField] private Material _deviationLineMaterial;
        [SerializeField] private Color _plannedPathColor = new Color(0f, 0.7f, 0.7f); // Cyan (matches PathRenderer)
        [SerializeField] private Color _actualPathColor = new Color(0.5f, 0.05f, 0.12f, 1f); // Dark red/burgundy for actual flight
        [Tooltip("Line width for both planned (cyan) and actual (red) path. Matches PathRenderer default when 0.01.")]
        [SerializeField] private float _pathLineWidth = 0.01f;
        [SerializeField] private float _deviationLineWidth = 0.02f;

        [Header("Waypoint Visualization")]
        [SerializeField] private GameObject _waypointMarkerPrefab;
        [SerializeField] private GameObject _startMarkerPrefab;
        [SerializeField] private GameObject _endMarkerPrefab;
        [SerializeField] private float _waypointMarkerSize = 0.2f;
        [SerializeField] private Color _waypointColor = Color.yellow;
        [SerializeField] private Color _startColor = Color.white;
        [SerializeField] private Color _endColor = Color.black;

        [Header("Deviation Visualization")]
        [SerializeField] private bool _showDeviationLines = true;
        [SerializeField] private bool _showDeviationAtWaypoints = true;
        [SerializeField] private float _maxDeviationForColor = 1.0f; // Meters

        [Header("UI Controls")]
        [SerializeField] private bool _showPlannedPath = true;
        [SerializeField] private bool _showActualPath = true;
        [SerializeField] private bool _showWaypoints = true;

        [Header("Coordinate system")]
        [Tooltip("When ON, the visualization origin (0,0,0) is placed at the path start point. All path geometry is drawn relative to start.")]
        [SerializeField] private bool _originAtStartPoint = true;

        [Header("Actual Path Offset (if JSON coords don't match scene)")]
        [Tooltip("Added to actual path points. Tweak so the red path appears where you want in the scene.")]
        [SerializeField] private Vector3 _actualPathOffset = new Vector3(-12f, 0f, -1f);

        // Data structures
        private PlannedPathData _plannedPath;
        private ActualFlightData _actualFlight;

        /// <summary>
        /// Result of the last LoadActualFlight attempt. Check after calling LoadActualFlight.
        /// </summary>
        public struct LoadResult
        {
            public bool success;
            public string message;
        }
        public LoadResult LastLoadResult { get; private set; }

        /// <summary>
        /// Runtime execution log (last N entries). Use GetExecutionLog() to dump for debugging.
        /// </summary>
        private static readonly List<string> _executionLog = new List<string>();
        private const int MaxLogEntries = 50;

        private static void LogExecution(string message)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
            _executionLog.Add(entry);
            if (_executionLog.Count > MaxLogEntries)
                _executionLog.RemoveAt(0);
        }

        /// <summary>
        /// Get the last N execution log entries for debugging. Call from Console or a debug UI.
        /// </summary>
        public static string GetExecutionLog(int maxEntries = 20)
        {
            int start = Math.Max(0, _executionLog.Count - maxEntries);
            return string.Join("\n", _executionLog.Skip(start));
        }

        /// <summary>
        /// Dump execution log to Console. Right-click FlightDataVisualizer in Inspector to use.
        /// </summary>
        [ContextMenu("Dump Execution Log")]
        private void DumpExecutionLogToConsole()
        {
            string log = GetExecutionLog(30);
            Debug.Log($"[FlightDataVisualizer] Execution log:\n{(string.IsNullOrEmpty(log) ? "(empty)" : log)}");
        }
        private List<LineRenderer> _plannedPathLines = new List<LineRenderer>();
        private List<LineRenderer> _actualPathLines = new List<LineRenderer>();
        private List<LineRenderer> _deviationLines = new List<LineRenderer>();
        private List<GameObject> _waypointMarkers = new List<GameObject>();
        private Transform _visualizationParent;

        #region Data Structures

        [Serializable]
        public class PlannedPathData
        {
            public PathMetrics pathMetrics;
            public List<WaypointData> detailedWaypoints;
            public List<SegmentData> detailedSegments;
        }

        [Serializable]
        public class ActualFlightData
        {
            public string flightId;
            public string plannedPathId;
            public float durationSeconds;
            public bool success;
            public List<TrajectoryPoint> trajectory;
            public List<WaypointReached> waypointReached;
        }

        [Serializable]
        public class TrajectoryPoint
        {
            public float time;
            public Vector3 position;
            public Vector3 velocity;
        }

        // Simple format support (from collaborator)
        [Serializable]
        public class SimpleTrajectoryPoint
        {
            public float x;
            public float y;
            public float z;
            public float t;   // time (preferred)
            public float time; // alias for t (used if t not set)
        }

        [Serializable]
        public class WaypointReached
        {
            public int waypointId;
            public float time;
            public Vector3 position;
            public float deviation; // Distance from planned waypoint
        }

        /// <summary>Alternative format: root object with "samples" array (each has "time" and "position").</summary>
        [Serializable]
        public class SamplesFormatWrapper
        {
            public List<SamplePoint> samples;
        }

        [Serializable]
        public class SamplePoint
        {
            public float time;
            public Vector3 position;
        }

        #endregion

        private void Awake()
        {
            CreateVisualizationParent();
            CreateDefaultMaterials();
        }

        private void Start()
        {
            // Auto-load planned path from current session
            if (_loadPlannedFromCurrentSession)
            {
                LoadPlannedPathFromCurrentSession();
            }
            else if (_loadOnStart && !string.IsNullOrEmpty(_plannedPathJsonPath))
            {
                LoadPlannedPath(_plannedPathJsonPath);
            }

            if (_loadOnStart && !string.IsNullOrEmpty(_actualFlightJsonPath))
            {
                var (ok, msg) = LoadActualFlight(_actualFlightJsonPath);
                if (!ok) Debug.LogWarning($"[FlightDataVisualizer] Auto-load actual flight failed: {msg}");
            }
        }

        #region Public API

        /// <summary>
        /// Load planned path from JSON file.
        /// </summary>
        public void LoadPlannedPath(string jsonPath)
        {
            try
            {
                if (!File.Exists(jsonPath))
                {
                    Debug.LogError($"[FlightDataVisualizer] Planned path file not found: {jsonPath}");
                    return;
                }

                string json = File.ReadAllText(jsonPath);
                var trialData = JsonUtility.FromJson<TrialData>(json);

                _plannedPath = new PlannedPathData
                {
                    pathMetrics = trialData.pathMetrics,
                    detailedWaypoints = trialData.detailedWaypoints,
                    detailedSegments = trialData.detailedSegments
                };

                Debug.Log($"[FlightDataVisualizer] Loaded planned path: {_plannedPath.detailedWaypoints.Count} waypoints, {_plannedPath.detailedSegments.Count} segments");
                
                if (_showPlannedPath)
                {
                    RenderPlannedPath();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FlightDataVisualizer] Error loading planned path: {e.Message}");
            }
        }

        /// <summary>
        /// Load actual flight data from JSON file. Supports both simple array format and complex format.
        /// Returns (success, message). Check LastLoadResult for details.
        /// </summary>
        public (bool success, string message) LoadActualFlight(string jsonPath)
        {
            LastLoadResult = default;
            const string tag = "[FlightDataVisualizer]";

            try
            {
                Debug.Log($"{tag} LoadActualFlight called: path=\"{jsonPath}\"");
                Debug.LogError($"{tag} LoadActualFlight CALLED (logcat): path=\"{jsonPath}\"");
                LogExecution($"LoadActualFlight: path=\"{jsonPath}\"");

                if (string.IsNullOrWhiteSpace(jsonPath))
                {
                    string msg = "Path is null or empty";
                    Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: {msg} Caller did not pass a valid file path.");
                    LogExecution($"ERROR: {msg}");
                    LastLoadResult = new LoadResult { success = false, message = msg };
                    return (false, msg);
                }

                if (!File.Exists(jsonPath))
                {
                    string msg = $"File not found: {jsonPath}";
                    Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: File does not exist at path (path wrong, or on Quest this Mac path is not available). Path: {jsonPath}");
                    LogExecution($"ERROR: {msg}");
                    LastLoadResult = new LoadResult { success = false, message = msg };
                    return (false, msg);
                }

                Debug.Log($"{tag} File exists, reading JSON...");
                string json;
                try
                {
                    json = File.ReadAllText(jsonPath);
                }
                catch (Exception ex)
                {
                    string msg = $"Failed to read file: {ex.Message}";
                    Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: Could not read file (permission or path). {ex.Message}\n{ex.StackTrace}");
                    LogExecution($"ERROR: {msg}");
                    LastLoadResult = new LoadResult { success = false, message = msg };
                    return (false, msg);
                }

                int jsonLen = json?.Length ?? 0;
                Debug.Log($"{tag} Read {jsonLen} chars. First 100 chars: {(json != null && json.Length > 0 ? json.Substring(0, Math.Min(100, json.Length)) : "(empty)")}");

                bool isSimpleFormat = json != null && json.TrimStart().StartsWith("[");
                Debug.Log($"{tag} Format: {(isSimpleFormat ? "simple (array)" : "complex (object)")}");

                if (isSimpleFormat)
                {
                    var (parseOk, parseMsg) = LoadActualFlightSimpleFormat(json);
                    if (!parseOk)
                    {
                        Debug.LogError($"{tag} NOT WORKING: Load failed. Reason (simple format parse): {parseMsg}");
                        LogExecution($"ERROR: {parseMsg}");
                        LastLoadResult = new LoadResult { success = false, message = parseMsg };
                        return (false, parseMsg);
                    }
                }
                else
                {
                    try
                    {
                        _actualFlight = JsonUtility.FromJson<ActualFlightData>(json);
                    }
                    catch (Exception ex)
                    {
                        string msg = $"Complex format parse failed: {ex.Message}";
                        Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: JSON is not valid complex format (expected object with 'trajectory' array). {ex.Message}\n{ex.StackTrace}");
                        LogExecution($"ERROR: {msg}");
                        LastLoadResult = new LoadResult { success = false, message = msg };
                        return (false, msg);
                    }

                    // If trajectory is missing or empty, try "samples" format (e.g. { "totalDistanceMoved": ..., "samples": [{ "time", "position" }, ...] })
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count == 0)
                    {
                        try
                        {
                            var samplesWrapper = JsonUtility.FromJson<SamplesFormatWrapper>(json);
                            if (samplesWrapper?.samples != null && samplesWrapper.samples.Count > 0)
                            {
                                _actualFlight = _actualFlight ?? new ActualFlightData();
                                _actualFlight.trajectory = _actualFlight.trajectory ?? new List<TrajectoryPoint>();
                                _actualFlight.trajectory.Clear();
                                foreach (var s in samplesWrapper.samples)
                                    _actualFlight.trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                                Debug.Log($"{tag} Parsed 'samples' format: {_actualFlight.trajectory.Count} trajectory points");
                            }
                        }
                        catch (Exception exSamples)
                        {
                            Debug.LogWarning($"{tag} Fallback 'samples' parse failed: {exSamples.Message}");
                        }
                    }

                    // If still empty, try full trial JSON: use dronePlannedMovement.samples (full path start→waypoints→end, sampled every 0.1m)
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count == 0)
                    {
                        try
                        {
                            var trialData = JsonUtility.FromJson<TrialData>(json);
                            if (trialData?.dronePlannedMovement?.samples != null && trialData.dronePlannedMovement.samples.Count > 0)
                            {
                                _actualFlight = _actualFlight ?? new ActualFlightData();
                                _actualFlight.trajectory = _actualFlight.trajectory ?? new List<TrajectoryPoint>();
                                _actualFlight.trajectory.Clear();
                                foreach (var s in trialData.dronePlannedMovement.samples)
                                    _actualFlight.trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                                Debug.Log($"{tag} Parsed trial JSON dronePlannedMovement: {_actualFlight.trajectory.Count} trajectory points (full path from start to end)");
                            }
                        }
                        catch (Exception exTrial)
                        {
                            Debug.LogWarning($"{tag} Fallback trial/dronePlannedMovement parse failed: {exTrial.Message}");
                        }
                    }

                    if (_actualFlight == null || _actualFlight.trajectory == null)
                    {
                        string msg = "Complex format: trajectory is null or empty (and no root 'samples' or trial 'dronePlannedMovement.samples' found)";
                        Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: JSON has no 'trajectory', root 'samples', or trial 'dronePlannedMovement.samples' array.");
                        LogExecution($"ERROR: {msg}");
                        LastLoadResult = new LoadResult { success = false, message = msg };
                        return (false, msg);
                    }
                    if (_actualFlight.trajectory.Count > 0)
                        Debug.Log($"{tag} Complex format: {_actualFlight.trajectory.Count} trajectory points");
                }

                int pointCount = _actualFlight?.trajectory?.Count ?? 0;
                if (pointCount < 2)
                {
                    string msg = $"Need at least 2 points to render; got {pointCount}";
                    Debug.LogError($"{tag} NOT WORKING: Red line not drawn. Reason: Trajectory has fewer than 2 points (need at least 2). Got {pointCount}. Check JSON has at least 2 points with x,y,z,t.");
                    LogExecution($"WARN: {msg}");
                    LastLoadResult = new LoadResult { success = false, message = msg };
                    return (false, msg);
                }

                if (!_showActualPath)
                {
                    Debug.LogWarning($"{tag} Red path NOT drawn: Show Actual Path is OFF in Inspector. Enable 'Show Actual Path' on FlightDataVisualizer to see the red line.");
                }

                if (_showActualPath)
                {
                    try
                    {
                        RenderActualPath();
                        Debug.Log($"{tag} Rendered actual path ({pointCount} points)");
                    }
                    catch (Exception ex)
                    {
                        string msg = $"Render failed: {ex.Message}";
                        Debug.LogError($"{tag} NOT WORKING: Red line not drawn. Reason: Render failed (e.g. no line shader/material). Assign Planned Path Material and Actual Path Material in Inspector for URP. {ex.Message}\n{ex.StackTrace}");
                        LogExecution($"ERROR: {msg}");
                        LastLoadResult = new LoadResult { success = false, message = msg };
                        return (false, msg);
                    }
                }

                if (_showDeviationLines && _plannedPath != null)
                {
                    try
                    {
                        RenderDeviations();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"{tag} Deviation render failed (non-fatal): {ex.Message}");
                    }
                }

                string successMsg = $"Loaded {pointCount} trajectory points";
                Debug.Log($"{tag} SUCCESS: {successMsg}");
                Debug.Log($"{tag} DEBUG LoadActualFlight returning success; red path should be visible (pointCount={pointCount}).");
                LogExecution($"SUCCESS: {successMsg}");
                LastLoadResult = new LoadResult { success = true, message = successMsg };
                return (true, successMsg);
            }
            catch (Exception e)
            {
                string msg = $"Unexpected error: {e.Message}";
                Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: Unexpected exception. {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
                LogExecution($"ERROR: {msg}");
                LastLoadResult = new LoadResult { success = false, message = msg };
                return (false, msg);
            }
        }

        /// <summary>
        /// Load actual flight from simple JSON format: [{x, y, z, t}, ...]
        /// JsonUtility doesn't support arrays directly, so we parse manually
        /// </summary>
        private (bool success, string message) LoadActualFlightSimpleFormat(string json)
        {
            const string tag = "[FlightDataVisualizer]";
            try
            {
                json = json.Trim();
                if (json.StartsWith("[")) json = json.Substring(1);
                if (json.EndsWith("]")) json = json.Substring(0, json.Length - 1);

                string[] pointStrings = System.Text.RegularExpressions.Regex.Split(json, @"\}\s*,\s*\{");
                Debug.Log($"{tag} Simple format: split into {pointStrings.Length} raw segments");

                if (pointStrings.Length > 0)
                {
                    // Trim so each segment is just "x": ..., "y": ..., "z": ..., "t": ... (no braces)
                    pointStrings[0] = pointStrings[0].TrimStart('{', ' ', '\n', '\r', '\t').TrimEnd('}', ' ', '\n', '\r', '\t');
                    pointStrings[pointStrings.Length - 1] = pointStrings[pointStrings.Length - 1].TrimStart('{', ' ', '\n', '\r', '\t').TrimEnd('}', ' ', '\n', '\r', '\t');
                }

                _actualFlight = new ActualFlightData
                {
                    trajectory = new List<TrajectoryPoint>(),
                    waypointReached = new List<WaypointReached>()
                };

                int parseFailCount = 0;
                for (int i = 0; i < pointStrings.Length; i++)
                {
                    string trimmed = pointStrings[i].Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;

                    string wrappedJson = "{" + trimmed + "}";
                    SimpleTrajectoryPoint point = null;
                    try
                    {
                        point = JsonUtility.FromJson<SimpleTrajectoryPoint>(wrappedJson);
                    }
                    catch (Exception ex)
                    {
                        parseFailCount++;
                        if (parseFailCount <= 2)
                            Debug.LogWarning($"{tag} Simple format: failed to parse segment {i}: {ex.Message}. Json snippet: {trimmed.Substring(0, Math.Min(80, trimmed.Length))}...");
                    }

                    if (point != null)
                    {
                        float timeVal = point.t != 0f ? point.t : point.time;
                        _actualFlight.trajectory.Add(new TrajectoryPoint
                        {
                            time = timeVal,
                            position = new Vector3(point.x, point.y, point.z),
                            velocity = Vector3.zero
                        });
                    }
                }

                if (_actualFlight.trajectory.Count == 0)
                {
                    string msg = $"Simple format: no valid points (parsed {pointStrings.Length} segments, {parseFailCount} parse failures). Expected fields: x, y, z, t (or time)";
                    Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: Simple format JSON has no valid points. Expected each object to have x, y, z, t (or time). Check JSON format.");
                    return (false, msg);
                }

                Debug.Log($"{tag} Simple format: {_actualFlight.trajectory.Count} points loaded (skipped/failed: {pointStrings.Length - _actualFlight.trajectory.Count})");
                return (true, null);
            }
            catch (Exception e)
            {
                string msg = $"Simple format parse error: {e.Message}";
                Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: Simple format parse error (expected array of {{x,y,z,t}} objects). {e.Message}\n{e.StackTrace}");
                return (false, msg);
            }
        }

        /// <summary>
        /// Load planned path from current session (from FlightPathManager).
        /// </summary>
        public void LoadPlannedPathFromCurrentSession()
        {
            try
            {
                var pathManager = FindFirstObjectByType<FlightPathManager>();
                var pointManager = FindFirstObjectByType<PointPlacementManager>();
                var experimentManager = ExperimentDataManager.Instance;

                if (pathManager == null || pointManager == null)
                {
                    Debug.LogWarning("[FlightDataVisualizer] Cannot load planned path: FlightPathManager or PointPlacementManager not found");
                    return;
                }

                var completedRoute = pathManager.CompletedRoute;
                if (completedRoute == null || completedRoute.PointCount < 2)
                {
                    Debug.LogWarning("[FlightDataVisualizer] No completed route found in current session");
                    return;
                }

                // Build planned path data from current route
                _plannedPath = new PlannedPathData
                {
                    detailedWaypoints = new List<WaypointData>(),
                    detailedSegments = new List<SegmentData>()
                };

                // Get Start/End points
                var startPoint = pathManager.GetStartPoint();
                var endPoint = pathManager.GetEndPoint();
                
                if (startPoint != null)
                {
                    _plannedPath.pathMetrics = new PathMetrics
                    {
                        startPosition = startPoint.Position,
                        endPosition = endPoint != null ? endPoint.Position : Vector3.zero
                    };
                }
                else if (experimentManager != null)
                {
                    // Fallback: try to get from ExperimentDataManager if available
                    // This would require exposing the path metrics, so we'll build it manually
                    _plannedPath.pathMetrics = new PathMetrics
                    {
                        startPosition = Vector3.zero,
                        endPosition = Vector3.zero
                    };
                }

                // Extract waypoints from route
                var pointIds = completedRoute.PointIds;
                for (int i = 0; i < pointIds.Count; i++)
                {
                    int pointId = pointIds[i];
                    
                    if (pointId == -1) continue; // Start point (handled separately)
                    if (pointId == -2) continue; // End point (handled separately)
                    
                    var pointHandle = pointManager.GetPoint(pointId);
                    if (pointHandle != null)
                    {
                        _plannedPath.detailedWaypoints.Add(new WaypointData
                        {
                            id = pointId,
                            position = pointHandle.transform.position,
                            type = ConvertWaypointType(pointHandle.WaypointType),
                            yaw = 0f, // Would need to get from pointHandle if available
                            timestamp = 0f,
                            wasDeleted = false
                        });
                    }
                }

                // Build segments
                for (int i = 0; i < pointIds.Count - 1; i++)
                {
                    int fromId = pointIds[i];
                    int toId = pointIds[i + 1];
                    
                    Vector3 fromPos = GetPointPosition(fromId, pointManager, startPoint, endPoint);
                    Vector3 toPos = GetPointPosition(toId, pointManager, startPoint, endPoint);
                    
                    _plannedPath.detailedSegments.Add(new SegmentData
                    {
                        fromId = fromId,
                        toId = toId,
                        fromPos = fromPos,
                        toPos = toPos,
                        length3D = Vector3.Distance(fromPos, toPos),
                        lengthHorizontal = Vector3.Distance(
                            new Vector3(fromPos.x, 0, fromPos.z),
                            new Vector3(toPos.x, 0, toPos.z)
                        ),
                        verticalChange = Mathf.Abs(toPos.y - fromPos.y),
                        angularChangeDeg = 0f,
                        wasBlocked = false,
                        timestamp = 0f
                    });
                }

                Debug.Log($"[FlightDataVisualizer] Loaded planned path from current session: {_plannedPath.detailedWaypoints.Count} waypoints, {_plannedPath.detailedSegments.Count} segments");
                
                if (_showPlannedPath)
                {
                    RenderPlannedPath();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FlightDataVisualizer] Error loading planned path from session: {e.Message}\n{e.StackTrace}");
            }
        }

        private Vector3 GetPointPosition(int pointId, PointPlacementManager pointManager, StartEndPoint startPoint, StartEndPoint endPoint)
        {
            if (pointId == -1 && startPoint != null)
                return startPoint.Position;
            if (pointId == -2 && endPoint != null)
                return endPoint.Position;
            
            var pointHandle = pointManager.GetPoint(pointId);
            return pointHandle != null ? pointHandle.transform.position : Vector3.zero;
        }

        private PointType ConvertWaypointType(WaypointType type)
        {
            // Convert from Points.WaypointType to Experiment.PointType
            switch (type)
            {
                case WaypointType.StopTurnGo:
                    return PointType.StopAndRotate;
                case WaypointType.Record360:
                    return PointType.Record360;
                default:
                    return PointType.StopAndRotate;
            }
        }

        /// <summary>
        /// Toggle planned path visibility.
        /// </summary>
        public void TogglePlannedPath(bool show)
        {
            _showPlannedPath = show;
            foreach (var line in _plannedPathLines)
            {
                if (line != null) line.gameObject.SetActive(show);
            }
        }

        /// <summary>
        /// Toggle actual path visibility.
        /// </summary>
        public void ToggleActualPath(bool show)
        {
            _showActualPath = show;
            foreach (var line in _actualPathLines)
            {
                if (line != null) line.gameObject.SetActive(show);
            }
        }

        /// <summary>
        /// Toggle waypoint markers visibility.
        /// </summary>
        public void ToggleWaypoints(bool show)
        {
            _showWaypoints = show;
            foreach (var marker in _waypointMarkers)
            {
                if (marker != null) marker.SetActive(show);
            }
        }

        /// <summary>
        /// Clear all visualizations.
        /// </summary>
        public void ClearAll()
        {
            ClearPlannedPath();
            ClearActualPath();
            ClearDeviations();
            ClearWaypoints();
        }

        /// <summary>
        /// Unload the actual flight data and clear the actual path from the scene.
        /// Call this to "deselect" the loaded flight (path disappears). LoadActualFlight loads it again.
        /// </summary>
        public void UnloadActualFlight()
        {
            _actualFlight = null;
            ClearActualPath();
        }

        #endregion

        #region Rendering

        private void RenderPlannedPath()
        {
            // Don't clear waypoints - they should persist
            ClearPlannedPath();

            if (_plannedPath == null) return;

            UpdateVisualizationOrigin();

            Vector3 origin = _visualizationParent != null ? _visualizationParent.position : Vector3.zero;
            bool useLocal = _originAtStartPoint;

            if (_plannedPathMaterial == null)
            {
                CreateDefaultMaterials();
                if (_plannedPathMaterial == null) { Debug.LogWarning("[FlightDataVisualizer] No line shader found; assign materials in Inspector for URP."); return; }
            }

            // Build full path polyline: start → waypoints (by id) → end, so we show the whole path even when
            // the file only has one segment in detailedSegments (e.g. only last leg saved at submit).
            List<Vector3> fullPathPoints = new List<Vector3>();
            if (_plannedPath.pathMetrics != null)
                fullPathPoints.Add(_plannedPath.pathMetrics.startPosition);
            var orderedWaypoints = (_plannedPath.detailedWaypoints ?? new List<WaypointData>())
                .Where(w => !w.wasDeleted)
                .OrderBy(w => w.id)
                .ToList();
            foreach (var w in orderedWaypoints)
                fullPathPoints.Add(w.position);
            if (_plannedPath.pathMetrics != null)
                fullPathPoints.Add(_plannedPath.pathMetrics.endPosition);

            if (fullPathPoints.Count >= 2)
            {
                var line = CreateLineRenderer("PlannedPath_Full");
                line.useWorldSpace = !useLocal;
                line.material = _plannedPathMaterial;
                line.material.color = _plannedPathColor; // Cyan
                line.startWidth = _pathLineWidth;
                line.endWidth = _pathLineWidth;
                line.positionCount = fullPathPoints.Count;
                for (int i = 0; i < fullPathPoints.Count; i++)
                {
                    Vector3 p = useLocal ? fullPathPoints[i] - origin : fullPathPoints[i];
                    line.SetPosition(i, p);
                }
                _plannedPathLines.Add(line);
            }
            else
            {
                // Fallback: draw only what we have in detailedSegments (legacy or minimal data)
                var validSegments = (_plannedPath.detailedSegments ?? new List<SegmentData>())
                    .Where(s => !s.wasBlocked)
                    .ToList();
                foreach (var segment in validSegments)
                {
                    var line = CreateLineRenderer("PlannedPath_Segment");
                    line.useWorldSpace = !useLocal;
                    line.material = _plannedPathMaterial;
                    line.material.color = _plannedPathColor;
                    line.startWidth = _pathLineWidth;
                    line.endWidth = _pathLineWidth;
                    line.positionCount = 2;
                    if (useLocal)
                    {
                        line.SetPosition(0, segment.fromPos - origin);
                        line.SetPosition(1, segment.toPos - origin);
                    }
                    else
                    {
                        line.SetPosition(0, segment.fromPos);
                        line.SetPosition(1, segment.toPos);
                    }
                    _plannedPathLines.Add(line);
                }
            }

            // Render waypoints (only if not already rendered)
            if (_showWaypoints && _waypointMarkers.Count == 0)
            {
                RenderWaypoints();
            }
        }

        private void RenderActualPath()
        {
            ClearActualPath(); // Only clear actual path, keep planned path

            if (_actualFlight == null || _actualFlight.trajectory == null) return;

            if (_actualFlight.trajectory.Count < 2) return;

            if (_actualPathMaterial == null)
            {
                CreateDefaultMaterials();
                if (_actualPathMaterial == null) { Debug.LogWarning("[FlightDataVisualizer] No line shader found; assign materials in Inspector for URP."); return; }
            }

            UpdateVisualizationOrigin();
            Vector3 origin = _visualizationParent != null ? _visualizationParent.position : Vector3.zero;
            bool useLocal = _originAtStartPoint;

            // When origin is at start point, place first trajectory point at origin so red path starts at the scene start
            Vector3 offset = _actualPathOffset;
            if (useLocal && _actualFlight.trajectory.Count > 0)
            {
                Vector3 firstPos = _actualFlight.trajectory[0].position;
                offset = origin - firstPos;
            }

            var line = CreateLineRenderer("ActualPath_Trajectory");
            line.useWorldSpace = !useLocal;
            Material pathMat = new Material(_actualPathMaterial);
            pathMat.color = _actualPathColor;
            if (pathMat.HasProperty("_BaseColor")) pathMat.SetColor("_BaseColor", _actualPathColor);
            if (pathMat.HasProperty("_Color")) pathMat.SetColor("_Color", _actualPathColor);
            line.material = pathMat;
            line.startWidth = _pathLineWidth;
            line.endWidth = _pathLineWidth;
            line.positionCount = _actualFlight.trajectory.Count;

            Vector3 minPos = _actualFlight.trajectory[0].position + offset;
            Vector3 maxPos = minPos;
            for (int i = 0; i < _actualFlight.trajectory.Count; i++)
            {
                Vector3 p = _actualFlight.trajectory[i].position + offset;
                if (useLocal)
                    line.SetPosition(i, p - origin);
                else
                    line.SetPosition(i, p);
                minPos = Vector3.Min(minPos, p);
                maxPos = Vector3.Max(maxPos, p);
            }

            line.enabled = true;
            line.gameObject.SetActive(true);
            if (line.transform.parent != null)
                line.transform.parent.gameObject.SetActive(true);
            _actualPathLines.Add(line);

            Debug.Log($"[FlightDataVisualizer] Rendered actual path: {_actualFlight.trajectory.Count} points, color: RED. Offset=({offset.x:F2},{offset.y:F2},{offset.z:F2}). World bounds: min=({minPos.x:F2},{minPos.y:F2},{minPos.z:F2}) max=({maxPos.x:F2},{maxPos.y:F2},{maxPos.z:F2}). Line active={line.gameObject.activeInHierarchy}, width={_pathLineWidth}");
        }

        private void RenderWaypoints()
        {
            if (_plannedPath == null) return;
            if (_plannedPath.pathMetrics == null) return;

            // Start point
            var marker = CreateWaypointMarker(_plannedPath.pathMetrics.startPosition, _startColor, "START");
            _waypointMarkers.Add(marker);

            // Waypoints
            var validWaypoints = _plannedPath.detailedWaypoints
                .Where(w => !w.wasDeleted)
                .ToList();

            foreach (var waypoint in validWaypoints)
            {
                var wpMarker = CreateWaypointMarker(waypoint.position, _waypointColor, $"WP{waypoint.id}");
                _waypointMarkers.Add(wpMarker);
            }

            // End point
            var endMarker = CreateWaypointMarker(_plannedPath.pathMetrics.endPosition, _endColor, "END");
            _waypointMarkers.Add(endMarker);
        }

        private void RenderDeviations()
        {
            if (!_showDeviationLines) return;
            if (_plannedPath == null || _actualFlight == null) return;

            ClearDeviations();

            if (_showDeviationAtWaypoints && _actualFlight.waypointReached != null)
            {
                foreach (var reached in _actualFlight.waypointReached)
                {
                    // Find planned waypoint position
                    Vector3? plannedPos = GetPlannedWaypointPosition(reached.waypointId);
                    if (!plannedPos.HasValue) continue;

                    // Create deviation line
                    var line = CreateLineRenderer($"Deviation_WP{reached.waypointId}");
                    line.material = _deviationLineMaterial;
                    
                    // Color based on deviation magnitude
                    float normalizedDeviation = Mathf.Clamp01(reached.deviation / _maxDeviationForColor);
                    Color deviationColor = Color.Lerp(Color.green, Color.red, normalizedDeviation);
                    line.material.color = deviationColor;
                    
                    line.startWidth = _deviationLineWidth;
                    line.endWidth = _deviationLineWidth;
                    line.positionCount = 2;
                    Vector3 origin = _visualizationParent != null ? _visualizationParent.position : Vector3.zero;
                    if (_originAtStartPoint)
                    {
                        line.useWorldSpace = false;
                        line.SetPosition(0, plannedPos.Value - origin);
                        line.SetPosition(1, reached.position - origin);
                    }
                    else
                    {
                        line.useWorldSpace = true;
                        line.SetPosition(0, plannedPos.Value);
                        line.SetPosition(1, reached.position);
                    }
                    
                    _deviationLines.Add(line);
                }
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>Returns the world position used as origin (path start when Origin At Start Point is ON).</summary>
        private Vector3 GetVisualizationOrigin()
        {
            if (!_originAtStartPoint) return Vector3.zero;
            if (_plannedPath != null && _plannedPath.pathMetrics != null)
                return _plannedPath.pathMetrics.startPosition;
            var pathManager = FindFirstObjectByType<FlightPathManager>();
            if (pathManager != null)
            {
                var startPt = pathManager.GetStartPoint();
                if (startPt != null)
                    return startPt.Position;
            }
            if (_actualFlight != null && _actualFlight.trajectory != null && _actualFlight.trajectory.Count > 0)
                return _actualFlight.trajectory[0].position + _actualPathOffset;
            return Vector3.zero;
        }

        private void UpdateVisualizationOrigin()
        {
            if (_visualizationParent == null) return;
            _visualizationParent.position = GetVisualizationOrigin();
        }

        private Vector3? GetPlannedWaypointPosition(int waypointId)
        {
            if (_plannedPath == null) return null;

            if (waypointId == -1) // Start point
            {
                return _plannedPath.pathMetrics.startPosition;
            }
            if (waypointId == -2) // End point
            {
                return _plannedPath.pathMetrics.endPosition;
            }

            var waypoint = _plannedPath.detailedWaypoints
                .FirstOrDefault(w => w.id == waypointId && !w.wasDeleted);
            
            return waypoint != null ? waypoint.position : (Vector3?)null;
        }

        private LineRenderer CreateLineRenderer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_visualizationParent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var lineRenderer = go.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            lineRenderer.loop = false;
            lineRenderer.enabled = true;
            if (_visualizationParent != null && !_visualizationParent.gameObject.activeInHierarchy)
                _visualizationParent.gameObject.SetActive(true);
            return lineRenderer;
        }

        private GameObject CreateWaypointMarker(Vector3 position, Color color, string label)
        {
            GameObject marker;
            
            if (_waypointMarkerPrefab != null)
            {
                marker = Instantiate(_waypointMarkerPrefab, position, Quaternion.identity, _visualizationParent);
            }
            else
            {
                // Create default sphere
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.transform.position = position;
                marker.transform.localScale = Vector3.one * _waypointMarkerSize;
                marker.transform.SetParent(_visualizationParent);
                
                var renderer = marker.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = color;
                }
            }

            marker.name = $"WaypointMarker_{label}";
            return marker;
        }

        private void CreateVisualizationParent()
        {
            var parent = new GameObject("FlightDataVisualization");
            parent.transform.SetParent(transform);
            parent.transform.localPosition = Vector3.zero;
            parent.transform.localRotation = Quaternion.identity;
            parent.transform.localScale = Vector3.one;
            parent.SetActive(true);
            _visualizationParent = parent.transform;
        }

        private void CreateDefaultMaterials()
        {
            Shader lineShader = Shader.Find("Sprites/Default");
            if (lineShader == null)
            {
                lineShader = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Unlit/Color")
                    ?? Shader.Find("Legacy Shaders/Transparent/Diffuse");
            }
            if (lineShader == null) return;

            if (_plannedPathMaterial == null)
            {
                _plannedPathMaterial = new Material(lineShader);
                _plannedPathMaterial.color = _plannedPathColor;
                if (_plannedPathMaterial.HasProperty("_BaseColor"))
                    _plannedPathMaterial.SetColor("_BaseColor", _plannedPathColor);
            }

            if (_actualPathMaterial == null)
            {
                _actualPathMaterial = new Material(lineShader);
                _actualPathMaterial.color = _actualPathColor;
                if (_actualPathMaterial.HasProperty("_BaseColor"))
                    _actualPathMaterial.SetColor("_BaseColor", _actualPathColor);
            }

            if (_deviationLineMaterial == null)
            {
                _deviationLineMaterial = new Material(lineShader);
                _deviationLineMaterial.color = Color.red;
            }
        }

        private void ClearPlannedPath()
        {
            foreach (var line in _plannedPathLines)
            {
                if (line != null) Destroy(line.gameObject);
            }
            _plannedPathLines.Clear();
        }

        private void ClearActualPath()
        {
            foreach (var line in _actualPathLines)
            {
                if (line != null)
                {
                    if (line.material != null && line.material != _actualPathMaterial)
                        Destroy(line.material);
                    Destroy(line.gameObject);
                }
            }
            _actualPathLines.Clear();
        }

        private void ClearDeviations()
        {
            foreach (var line in _deviationLines)
            {
                if (line != null) Destroy(line.gameObject);
            }
            _deviationLines.Clear();
        }

        private void ClearWaypoints()
        {
            foreach (var marker in _waypointMarkers)
            {
                if (marker != null) Destroy(marker);
            }
            _waypointMarkers.Clear();
        }

        #endregion
    }
}
