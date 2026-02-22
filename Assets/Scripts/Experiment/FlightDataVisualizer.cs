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
        [Tooltip("Line width for planned (cyan) path.")]
        [SerializeField] private float _pathLineWidth = 0.01f;
        [Tooltip("Line width for actual (pink/red) path. Leave 0 to match planned (cyan) width exactly. If pink looks much thicker than cyan, set a smaller value (e.g. same as Path Line Width).")]
        [SerializeField] private float _actualPathLineWidth = 0f;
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
        [Tooltip("Optional. Origin of the environment model (e.g. 6.02.2026 root). When set, planned paths saved as 'modelLocal' are converted from this transform's local space to world. Leave empty to auto-find '6.02.2026'.")]
        [SerializeField] private Transform _pathwayOrigin;
        [Tooltip("If ON, loaded actual flight (red) path is treated as model-local and converted using Pathway Origin.")]
        [SerializeField] private bool _assumeActualPathIsModelLocal = false;

        [Header("Actual Path Offset (if JSON coords don't match scene)")]
        [Tooltip("Added to actual path points. Tweak so the red path appears where you want in the scene.")]
        [SerializeField] private Vector3 _actualPathOffset = Vector3.zero;

        // Data structures
        private PlannedPathData _plannedPath;
        private ActualFlightData _actualFlight;
        /// <summary>True when red path was built from pathMetrics+detailedWaypoints (already converted if modelLocal).</summary>
        private bool _actualPathBuiltFromPathMetricsAndWaypoints;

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

        /// <summary>Array version for root "samples"; JsonUtility fills arrays more reliably than List.</summary>
        [Serializable]
        private class SamplesFormatWrapperArray
        {
            public SamplePoint[] samples;
        }

        [Serializable]
        public class SamplePoint
        {
            public float time;
            public Vector3 position;
        }

        /// <summary>Used to parse trial JSON dronePlannedMovement.samples. JsonUtility often does not populate List&lt;T&gt; in nested objects; arrays work.</summary>
        [Serializable]
        private class MovementSampleForLoad
        {
            public float time;
            public Vector3 position;
        }

        [Serializable]
        private class DronePlannedMovementForLoad
        {
            public float totalDistanceMoved;
            public MovementSampleForLoad[] samples;
        }

        [Serializable]
        private class TrialDataForLoad
        {
            public DronePlannedMovementForLoad dronePlannedMovement;
        }

        /// <summary>Parse dronePlannedMovement.samples from JSON string without array size limits (JsonUtility truncates on Quest).</summary>
        private static List<TrajectoryPoint> ParseSamplesArrayManually(string json)
        {
            var trajectory = new List<TrajectoryPoint>();
            int dmIdx = json.IndexOf("\"dronePlannedMovement\"", StringComparison.Ordinal);
            if (dmIdx < 0) return trajectory;
            int idx = json.IndexOf("\"samples\":[", dmIdx, StringComparison.Ordinal);
            if (idx < 0) return trajectory;
            idx += "\"samples\":[".Length;
            int depth = 1; // already inside the samples array
            int start = -1;
            for (int i = idx; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '{')
                {
                    if (depth == 1) start = i;
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 1 && start >= 0)
                    {
                        string block = json.Substring(start, i - start + 1);
                        try
                        {
                            var s = JsonUtility.FromJson<MovementSampleForLoad>(block);
                            trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                        }
                        catch { /* skip malformed */ }
                        start = -1;
                    }
                }
                else if (c == ']' && depth == 1)
                    break;
            }
            return trajectory;
        }

        #endregion

        private void Awake()
        {
            CreateVisualizationParent();
            CreateDefaultMaterials();
            if (_pathwayOrigin == null)
            {
                GameObject modelRoot = GameObject.Find("System 2 Model") ?? GameObject.Find("6.02.2026");
                if (modelRoot != null)
                {
                    _pathwayOrigin = modelRoot.transform;
                    Debug.Log($"[FlightDataVisualizer] Pathway origin set to model '{modelRoot.name}' at world position {_pathwayOrigin.position}");
                }
            }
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
                    detailedWaypoints = trialData.detailedWaypoints ?? new List<WaypointData>(),
                    detailedSegments = trialData.detailedSegments ?? new List<SegmentData>()
                };

                // Unity JsonUtility often leaves nested List<> empty; build waypoints from dronePlannedMovement.samples if needed
                if (_plannedPath.detailedWaypoints.Count == 0 && trialData.pathMetrics != null && trialData.pathMetrics.segmentCount > 1)
                {
                    var trialForLoad = JsonUtility.FromJson<TrialDataForLoad>(json);
                    if (trialForLoad?.dronePlannedMovement?.samples != null && trialForLoad.dronePlannedMovement.samples.Length > 2)
                    {
                        var samples = trialForLoad.dronePlannedMovement.samples;
                        int segCount = Mathf.Max(1, trialData.pathMetrics.segmentCount);
                        for (int i = 1; i <= segCount; i++)
                        {
                            int idx = (int)((samples.Length - 1) * (float)i / (segCount + 1));
                            if (idx >= 0 && idx < samples.Length)
                                _plannedPath.detailedWaypoints.Add(new WaypointData { id = i, position = samples[idx].position, wasDeleted = false });
                        }
                        Debug.Log($"[FlightDataVisualizer] Planned path: waypoints rebuilt from dronePlannedMovement.samples ({_plannedPath.detailedWaypoints.Count} points, JsonUtility had left lists empty).");
                    }
                }

                if (trialData.metadata != null && trialData.metadata.coordinateSpace == "modelLocal")
                {
                    Transform origin = ResolvePathwayOrigin(trialData.metadata.modelOriginName);
                    if (origin != null)
                    {
                        ConvertPlannedPathFromModelLocalToWorld(_plannedPath, origin);
                        Debug.Log($"[FlightDataVisualizer] Converted planned path from model local space (origin: {origin.gameObject.name}) to world.");
                    }
                    else
                        Debug.LogWarning($"[FlightDataVisualizer] Planned path is modelLocal but pathway origin not found (name: {trialData.metadata.modelOriginName}). Path may be in wrong place.");
                }

                Debug.Log($"[FlightDataVisualizer] Loaded planned path: {_plannedPath.detailedWaypoints.Count} waypoints, {_plannedPath.detailedSegments.Count} segments");
                
                if (_showPlannedPath)
                {
                    RenderPlannedPath();
                }
                DebugLogLoadedPathStats();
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

                // Trim BOM so simple-format files (root array) are detected even when saved with UTF-8 BOM
                if (json != null && json.Length >= 3 && (byte)json[0] == 0xEF && (byte)json[1] == 0xBB && (byte)json[2] == 0xBF)
                    json = json.Substring(3);
                bool isSimpleFormat = json != null && json.TrimStart().StartsWith("[");
                Debug.Log($"{tag} Format: {(isSimpleFormat ? "simple (array)" : "complex (object)")}");
                _actualPathBuiltFromPathMetricsAndWaypoints = false;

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
                    // Trial JSON: build red line from detailedSegments (connection order), or pathMetrics + detailedWaypoints.
                    // Unity JsonUtility often leaves nested List<> (detailedWaypoints, detailedSegments) empty; then use dronePlannedMovement.samples.
                    try
                    {
                        var trialData = JsonUtility.FromJson<TrialData>(json);
                        if (trialData != null)
                        {
                            var trajectoryFromPlanned = BuildTrajectoryFromPlannedData(trialData.pathMetrics, trialData.detailedWaypoints, trialData.detailedSegments);
                            // If we only got start+end (2 points) but the file has waypoints/segments, JsonUtility likely didn't fill the lists - use samples fallback
                            bool onlyStartEnd = trajectoryFromPlanned != null && trajectoryFromPlanned.Count == 2
                                && trialData.pathMetrics != null && (trialData.pathMetrics.segmentCount > 1
                                    || (trialData.waypointMetrics != null && trialData.waypointMetrics.finalCount > 0));
                            if (onlyStartEnd)
                                trajectoryFromPlanned = null;
                            if (trajectoryFromPlanned != null && trajectoryFromPlanned.Count >= 2)
                            {
                                if (trialData.metadata != null && trialData.metadata.coordinateSpace == "modelLocal")
                                {
                                    Transform origin = ResolvePathwayOrigin(trialData.metadata.modelOriginName);
                                    if (origin != null)
                                    {
                                        for (int i = 0; i < trajectoryFromPlanned.Count; i++)
                                        {
                                            var pt = trajectoryFromPlanned[i];
                                            pt.position = origin.TransformPoint(pt.position);
                                            trajectoryFromPlanned[i] = pt;
                                        }
                                        Debug.Log($"{tag} Converted red path from model local (origin: {origin.gameObject.name}) to world.");
                                    }
                                }
                                _actualFlight = new ActualFlightData
                                {
                                    trajectory = trajectoryFromPlanned,
                                    waypointReached = new List<WaypointReached>()
                                };
                                _actualPathBuiltFromPathMetricsAndWaypoints = true;
                                Debug.Log($"{tag} Red path built from planned data (detailedSegments or pathMetrics+detailedWaypoints): {_actualFlight.trajectory.Count} points.");
                            }
                            else
                                _actualPathBuiltFromPathMetricsAndWaypoints = false;
                        }
                        else
                            _actualPathBuiltFromPathMetricsAndWaypoints = false;
                    }
                    catch (Exception exTrial)
                    {
                        Debug.LogWarning($"{tag} Trial pathMetrics+detailedWaypoints parse failed: {exTrial.Message}");
                        _actualPathBuiltFromPathMetricsAndWaypoints = false;
                    }

                    // Fallback: use dronePlannedMovement.samples. Parse manually to avoid JsonUtility truncating large arrays on Quest.
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count < 2)
                    {
                        var manualSamples = ParseSamplesArrayManually(json);
                        if (manualSamples != null && manualSamples.Count >= 2)
                        {
                            _actualFlight = new ActualFlightData
                            {
                                trajectory = manualSamples,
                                waypointReached = new List<WaypointReached>()
                            };
                            Debug.Log($"{tag} Parsed trial JSON dronePlannedMovement.samples (manual parse): {_actualFlight.trajectory.Count} points (avoids Quest truncation).");
                        }
                        else
                        {
                            try
                            {
                                var trialDataArray = JsonUtility.FromJson<TrialDataForLoad>(json);
                                if (trialDataArray?.dronePlannedMovement?.samples != null && trialDataArray.dronePlannedMovement.samples.Length > 0)
                                {
                                    _actualFlight = new ActualFlightData
                                    {
                                        trajectory = new List<TrajectoryPoint>(),
                                        waypointReached = new List<WaypointReached>()
                                    };
                                    foreach (var s in trialDataArray.dronePlannedMovement.samples)
                                        _actualFlight.trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                                    Debug.Log($"{tag} Parsed trial JSON dronePlannedMovement (array): {_actualFlight.trajectory.Count} trajectory points");
                                }
                            }
                            catch (Exception exTrial2)
                            {
                                Debug.LogWarning($"{tag} Trial/dronePlannedMovement (array) parse failed: {exTrial2.Message}");
                            }
                        }
                    }
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count < 2)
                    {
                        try
                        {
                            var trialData = JsonUtility.FromJson<TrialData>(json);
                            if (trialData?.dronePlannedMovement?.samples != null && trialData.dronePlannedMovement.samples.Count > 0)
                            {
                                _actualFlight = new ActualFlightData
                                {
                                    trajectory = new List<TrajectoryPoint>(),
                                    waypointReached = new List<WaypointReached>()
                                };
                                foreach (var s in trialData.dronePlannedMovement.samples)
                                    _actualFlight.trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                                Debug.Log($"{tag} Parsed trial JSON dronePlannedMovement (List): {_actualFlight.trajectory.Count} trajectory points");
                            }
                        }
                        catch (Exception exTrialList)
                        {
                            Debug.LogWarning($"{tag} Trial/dronePlannedMovement (List) parse failed: {exTrialList.Message}");
                        }
                    }

                    // If no dronePlannedMovement.samples, try root "trajectory" (ActualFlightData)
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count == 0)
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
                    }

                    // If trajectory still missing or empty, try root "samples" format (array first; List often not filled by JsonUtility)
                    if (_actualFlight == null || _actualFlight.trajectory == null || _actualFlight.trajectory.Count == 0)
                    {
                        try
                        {
                            var samplesArrayWrapper = JsonUtility.FromJson<SamplesFormatWrapperArray>(json);
                            if (samplesArrayWrapper?.samples != null && samplesArrayWrapper.samples.Length > 0)
                            {
                                _actualFlight = _actualFlight ?? new ActualFlightData();
                                _actualFlight.trajectory = _actualFlight.trajectory ?? new List<TrajectoryPoint>();
                                _actualFlight.trajectory.Clear();
                                foreach (var s in samplesArrayWrapper.samples)
                                    _actualFlight.trajectory.Add(new TrajectoryPoint { time = s.time, position = s.position, velocity = Vector3.zero });
                                Debug.Log($"{tag} Parsed root 'samples' (array): {_actualFlight.trajectory.Count} trajectory points");
                            }
                        }
                        catch (Exception exSamplesArray)
                        {
                            Debug.LogWarning($"{tag} Root 'samples' (array) parse failed: {exSamplesArray.Message}");
                        }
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
                                    Debug.Log($"{tag} Parsed root 'samples' (List): {_actualFlight.trajectory.Count} trajectory points");
                                }
                            }
                            catch (Exception exSamples)
                            {
                                Debug.LogWarning($"{tag} Fallback 'samples' (List) parse failed: {exSamples.Message}");
                            }
                        }
                    }

                    if (_actualFlight == null || _actualFlight.trajectory == null)
                    {
                        string msg = "Complex format: no trajectory found. Expected trial JSON with 'dronePlannedMovement.samples' or root 'samples'. For a simple path file (array of {x,y,z,t}), save it so the file starts with '[' (root array).";
                        Debug.LogError($"{tag} NOT WORKING: Load failed. Reason: {msg}");
                        LogExecution($"ERROR: {msg}");
                        LastLoadResult = new LoadResult { success = false, message = msg };
                        return (false, msg);
                    }
                    if (_actualFlight.trajectory.Count > 0)
                        Debug.Log($"{tag} Complex format: {_actualFlight.trajectory.Count} trajectory points");
                }

                // Ensure red path always reaches end (JsonUtility can truncate large samples array on Quest)
                if (!_actualPathBuiltFromPathMetricsAndWaypoints && _actualFlight?.trajectory != null && _actualFlight.trajectory.Count >= 2)
                {
                    try
                    {
                        var trialDataForEnd = JsonUtility.FromJson<TrialData>(json);
                        if (trialDataForEnd?.pathMetrics != null)
                        {
                            Vector3 endPos = trialDataForEnd.pathMetrics.endPosition;
                            int lastIdx = _actualFlight.trajectory.Count - 1;
                            Vector3 lastPos = _actualFlight.trajectory[lastIdx].position;
                            if (Vector3.SqrMagnitude(lastPos - endPos) > 0.0001f)
                            {
                                float t = _actualFlight.trajectory[lastIdx].time;
                                _actualFlight.trajectory[lastIdx] = new TrajectoryPoint { time = t, position = endPos, velocity = Vector3.zero };
                                Debug.Log($"{tag} Red path: forced last point to pathMetrics.endPosition (samples may be truncated on device).");
                            }
                        }
                    }
                    catch { /* ignore */ }
                }

                if (!_actualPathBuiltFromPathMetricsAndWaypoints && _assumeActualPathIsModelLocal && _pathwayOrigin != null && _actualFlight?.trajectory != null)
                {
                    for (int i = 0; i < _actualFlight.trajectory.Count; i++)
                    {
                        var p = _actualFlight.trajectory[i];
                        p.position = _pathwayOrigin.TransformPoint(p.position);
                        _actualFlight.trajectory[i] = p;
                    }
                    Debug.Log($"{tag} Converted actual path from model local to world (origin: {_pathwayOrigin.gameObject.name})");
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
                DebugLogLoadedPathStats();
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
                    _plannedPath.pathMetrics = new PathMetrics
                    {
                        startPosition = Vector3.zero,
                        endPosition = Vector3.zero
                    };
                }
                // If pathMetrics still null (no start point and no experiment manager), it will be set from waypoints below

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

                // Ensure pathMetrics exists so the full path (start → waypoints → end) is drawn.
                // If Start/End objects were missing, use first/last waypoint so the path isn't truncated.
                var orderedForEnds = (_plannedPath.detailedWaypoints ?? new List<WaypointData>())
                    .Where(w => !w.wasDeleted).OrderBy(w => w.id).ToList();
                if (_plannedPath.pathMetrics == null)
                {
                    _plannedPath.pathMetrics = new PathMetrics
                    {
                        startPosition = startPoint != null ? startPoint.Position : (orderedForEnds.Count > 0 ? orderedForEnds[0].position : Vector3.zero),
                        endPosition = endPoint != null ? endPoint.Position : (orderedForEnds.Count > 0 ? orderedForEnds[orderedForEnds.Count - 1].position : Vector3.zero)
                    };
                    if (startPoint == null || endPoint == null)
                        Debug.LogWarning("[FlightDataVisualizer] Load planned path: Start or End point missing in scene; using first/last waypoint for path extent so full path is shown.");
                }
                else
                {
                    if (startPoint == null && orderedForEnds.Count > 0)
                        _plannedPath.pathMetrics.startPosition = orderedForEnds[0].position;
                    if (endPoint == null && orderedForEnds.Count > 0)
                        _plannedPath.pathMetrics.endPosition = orderedForEnds[orderedForEnds.Count - 1].position;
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
            float redWidth = _actualPathLineWidth > 0f ? _actualPathLineWidth : _pathLineWidth;
            line.startWidth = redWidth;
            line.endWidth = redWidth;

            // Use full trajectory; LineRenderer has a max position count (e.g. 32767), so clamp only if exceeded
            const int maxLinePositions = 32767;
            int totalPoints = _actualFlight.trajectory.Count;
            int positionsToRender = totalPoints;
            if (totalPoints > maxLinePositions)
            {
                positionsToRender = maxLinePositions;
                Debug.LogWarning($"[FlightDataVisualizer] Trajectory has {totalPoints} points; LineRenderer is limited to {maxLinePositions}. Path will be truncated. Consider sub-sampling the loaded file.");
            }
            line.positionCount = positionsToRender;

            Vector3 minPos = _actualFlight.trajectory[0].position + offset;
            Vector3 maxPos = minPos;
            for (int i = 0; i < positionsToRender; i++)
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

            Debug.Log($"[FlightDataVisualizer] Rendered actual path: {_actualFlight.trajectory.Count} points, color: RED. Offset=({offset.x:F2},{offset.y:F2},{offset.z:F2}). World bounds: min=({minPos.x:F2},{minPos.y:F2},{minPos.z:F2}) max=({maxPos.x:F2},{maxPos.y:F2},{maxPos.z:F2}). Line active={line.gameObject.activeInHierarchy}, width={redWidth}");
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

        /// <summary>Build trajectory (red path) from planned data. Prefers detailedSegments (connection order); else pathMetrics + detailedWaypoints.</summary>
        private static List<TrajectoryPoint> BuildTrajectoryFromPlannedData(PathMetrics pathMetrics, List<WaypointData> detailedWaypoints, List<SegmentData> detailedSegments)
        {
            var fromSegments = BuildTrajectoryFromDetailedSegments(detailedSegments);
            if (fromSegments != null && fromSegments.Count >= 2)
                return fromSegments;
            return BuildTrajectoryFromPathMetricsAndWaypoints(pathMetrics, detailedWaypoints);
        }

        /// <summary>Build trajectory from detailedSegments in order (connection/route order).</summary>
        private static List<TrajectoryPoint> BuildTrajectoryFromDetailedSegments(List<SegmentData> detailedSegments)
        {
            var valid = (detailedSegments ?? new List<SegmentData>()).Where(s => !s.wasBlocked).ToList();
            if (valid.Count == 0) return null;
            var trajectory = new List<TrajectoryPoint>();
            float t = 0f;
            trajectory.Add(new TrajectoryPoint { time = t, position = valid[0].fromPos, velocity = Vector3.zero });
            foreach (var seg in valid)
            {
                t += Vector3.Distance(seg.fromPos, seg.toPos);
                trajectory.Add(new TrajectoryPoint { time = t, position = seg.toPos, velocity = Vector3.zero });
            }
            return trajectory;
        }

        /// <summary>Build trajectory from pathMetrics + detailedWaypoints: start → waypoints (by id) → end.</summary>
        private static List<TrajectoryPoint> BuildTrajectoryFromPathMetricsAndWaypoints(PathMetrics pathMetrics, List<WaypointData> detailedWaypoints)
        {
            if (pathMetrics == null) return null;
            var points = new List<Vector3>();
            points.Add(pathMetrics.startPosition);
            var ordered = (detailedWaypoints ?? new List<WaypointData>()).Where(w => !w.wasDeleted).OrderBy(w => w.id).ToList();
            foreach (var w in ordered)
                points.Add(w.position);
            points.Add(pathMetrics.endPosition);
            if (points.Count < 2) return null;
            float t = 0f;
            var trajectory = new List<TrajectoryPoint>();
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) t += Vector3.Distance(points[i - 1], points[i]);
                trajectory.Add(new TrajectoryPoint { time = t, position = points[i], velocity = Vector3.zero });
            }
            return trajectory;
        }

        /// <summary>Resolve pathway origin transform by name. Uses _pathwayOrigin if name matches or finds by GameObject name.</summary>
        private Transform ResolvePathwayOrigin(string modelOriginName)
        {
            if (_pathwayOrigin != null && (string.IsNullOrEmpty(modelOriginName) || _pathwayOrigin.gameObject.name == modelOriginName))
                return _pathwayOrigin;
            if (!string.IsNullOrEmpty(modelOriginName))
            {
                var go = GameObject.Find(modelOriginName);
                if (go != null) return go.transform;
            }
            return _pathwayOrigin;
        }

        /// <summary>Convert all positions in planned path from model local space to world space.</summary>
        private void ConvertPlannedPathFromModelLocalToWorld(PlannedPathData path, Transform origin)
        {
            if (path == null || origin == null) return;
            if (path.pathMetrics != null)
            {
                path.pathMetrics.startPosition = origin.TransformPoint(path.pathMetrics.startPosition);
                path.pathMetrics.endPosition = origin.TransformPoint(path.pathMetrics.endPosition);
            }
            if (path.detailedWaypoints != null)
            {
                foreach (var w in path.detailedWaypoints)
                    w.position = origin.TransformPoint(w.position);
            }
            if (path.detailedSegments != null)
            {
                foreach (var s in path.detailedSegments)
                {
                    s.fromPos = origin.TransformPoint(s.fromPos);
                    s.toPos = origin.TransformPoint(s.toPos);
                }
            }
        }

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

        #region Console debug tests

        /// <summary>Log System2 / coordinate origin: visualization origin and environment center. Coordinates in the app are Unity world space (origin at scene 0,0,0).</summary>
        [ContextMenu("Debug: Log System2 / coordinate origin")]
        public void DebugLogSystem2Origin()
        {
            const string tag = "[FlightDataVisualizer] DEBUG Origin";
            Vector3 visOrigin = GetVisualizationOrigin();
            Debug.Log($"{tag} Visualization origin (path start when Origin At Start Point is ON): {visOrigin}");
            Debug.Log($"{tag} Coordinates are in Unity world space. Scene origin = (0,0,0). Path/waypoint JSON can be world-space or model-local (see metadata.coordinateSpace).");
            var modelRoot = GameObject.Find("System 2 Model") ?? GameObject.Find("6.02.2026");
            if (modelRoot != null)
                Debug.Log($"{tag} Model '{modelRoot.name}' root found: world position (its origin) = {modelRoot.transform.position}. Pathway Origin set = {_pathwayOrigin != null}.");
            else
                Debug.Log($"{tag} No GameObject 'System 2 Model' or '6.02.2026' in hierarchy. Assign Pathway Origin in Inspector for model-relative coordinates.");
        }

        /// <summary>Log loaded path stats to find why only small distance shows: point count, first/last, computed total length, pathMetrics if present.</summary>
        [ContextMenu("Debug: Log loaded path stats")]
        public void DebugLogLoadedPathStats()
        {
            const string tag = "[FlightDataVisualizer] DEBUG PathStats";
            // Actual path (red trajectory)
            if (_actualFlight != null && _actualFlight.trajectory != null)
            {
                int n = _actualFlight.trajectory.Count;
                Debug.Log($"{tag} === ACTUAL PATH (red) === Point count: {n}");
                if (n > 0)
                {
                    var first = _actualFlight.trajectory[0].position;
                    var last = _actualFlight.trajectory[n - 1].position;
                    float computedLength = 0f;
                    Vector3 minP = first, maxP = first;
                    for (int i = 0; i < n - 1; i++)
                    {
                        float seg = Vector3.Distance(_actualFlight.trajectory[i].position, _actualFlight.trajectory[i + 1].position);
                        computedLength += seg;
                        var p = _actualFlight.trajectory[i + 1].position;
                        minP = Vector3.Min(minP, p);
                        maxP = Vector3.Max(maxP, p);
                    }
                    Debug.Log($"{tag} First position: {first}, Last position: {last}");
                    Debug.Log($"{tag} Computed total length (sum of segments): {computedLength:F3} m");
                    Debug.Log($"{tag} Bounds min: {minP}, max: {maxP}");
                }
            }
            else
                Debug.Log($"{tag} No actual path loaded (trajectory null or empty).");
            // Planned path (cyan)
            if (_plannedPath != null)
            {
                Debug.Log($"{tag} === PLANNED PATH (cyan) === Waypoints: {(_plannedPath.detailedWaypoints?.Count ?? 0)}, Segments in data: {(_plannedPath.detailedSegments?.Count ?? 0)}");
                if (_plannedPath.pathMetrics != null)
                {
                    var pm = _plannedPath.pathMetrics;
                    Debug.Log($"{tag} pathMetrics.totalLength3D (from file): {pm.totalLength3D:F3} m, segmentCount: {pm.segmentCount}");
                    Debug.Log($"{tag} pathMetrics.startPosition: {pm.startPosition}, endPosition: {pm.endPosition}");
                }
                else
                    Debug.Log($"{tag} pathMetrics is null (e.g. loaded from session with no start/end).");
                if (_plannedPath.detailedWaypoints != null && _plannedPath.detailedWaypoints.Count > 0)
                {
                    var ordered = _plannedPath.detailedWaypoints.Where(w => !w.wasDeleted).OrderBy(w => w.id).ToList();
                    float computedPlanned = 0f;
                    if (_plannedPath.pathMetrics != null)
                    {
                        if (ordered.Count > 0)
                            computedPlanned += Vector3.Distance(_plannedPath.pathMetrics.startPosition, ordered[0].position);
                        for (int i = 0; i < ordered.Count - 1; i++)
                            computedPlanned += Vector3.Distance(ordered[i].position, ordered[i + 1].position);
                        if (ordered.Count > 0)
                            computedPlanned += Vector3.Distance(ordered[ordered.Count - 1].position, _plannedPath.pathMetrics.endPosition);
                    }
                    Debug.Log($"{tag} Computed full planned path length (start→waypoints→end): {computedPlanned:F3} m");
                }
            }
            else
                Debug.Log($"{tag} No planned path loaded.");
        }

        #endregion

        #endregion
    }
}
