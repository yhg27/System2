using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Experiment
{
    /// <summary>
    /// UI button component for loading actual flight JSON file.
    /// On click: loads the first file in available files (same as tapping the first row). No file browser panel.
    /// If no file available, shows "No file available" and optional warning popup (same image as other error warnings).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class LoadActualFlightButton : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FlightDataVisualizer _visualizer;
        
        [Header("File Path Settings")]
        [Tooltip("Default folder to look for flight data files (Editor). On device, also searches persistentDataPath/FlightData, ActualFlights.")]
        [SerializeField] private string _defaultFolder = "/Users/hany/Drone Project/System2_repo";
        
        [Tooltip("File extension filter")]
        [SerializeField] private string _fileExtension = "*.json";
        
        [Header("UI Feedback")]
        [SerializeField] private TMPro.TextMeshProUGUI _statusText;
        [SerializeField] private string _successMessage = "Flight data loaded!";
        [SerializeField] private string _errorMessage = "Failed to load flight data";
        [Tooltip("Shown when no JSON file is available in any search folder.")]
        [SerializeField] private string _noFileAvailableMessage = "No file available";
        [Tooltip("Optional: same warning popup as path errors (icon + message). Shown when no file available.")]
        [SerializeField] private Points.PathWarningPopup _warningPopup;

        private Button _button;
        private string _lastLoadedPath = "";

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(OnButtonClicked);
                Debug.Log("[LoadActualFlightButton] Awake: Button found, click listener added.");
            }
            else
            {
                Debug.LogError("[LoadActualFlightButton] NOT WORKING: No Button component on this GameObject. Add a Button component or use a GameObject that has one.");
            }

            if (_visualizer == null)
            {
                _visualizer = FindFirstObjectByType<FlightDataVisualizer>();
            }
            if (_visualizer == null)
            {
                Debug.LogError("[LoadActualFlightButton] NOT WORKING: FlightDataVisualizer not in scene. Reason: Add a GameObject with FlightDataVisualizer (e.g. run Flight Visualization > Setup Everything Automatically) or assign Visualizer in Inspector.");
            }
            else
            {
                Debug.Log("[LoadActualFlightButton] Awake: FlightDataVisualizer found.");
            }

            if (string.IsNullOrEmpty(_defaultFolder))
            {
                _defaultFolder = Path.GetDirectoryName(Application.dataPath);
                Debug.Log($"[LoadActualFlightButton] Awake: Default folder was empty, using project root: {_defaultFolder}");
            }

        }

        private void OnButtonClicked()
        {
            Debug.Log("[LoadActualFlightButton] Button clicked.");
            if (_visualizer == null)
            {
                Debug.LogError("[LoadActualFlightButton] NOT WORKING: Cannot load. Reason: FlightDataVisualizer not in scene or was destroyed.");
                ShowStatus("Error: Visualizer not found", true);
                return;
            }

            // Same as WireStatusAsLoadFirstButton: load first path in available files (same as tapping first row).
            List<string> available = GetAvailableFlightFiles();
            if (available != null && available.Count > 0)
            {
                string firstPath = available[0];
                Debug.Log($"[LoadActualFlightButton] Loading first file: {firstPath}");
                LoadFlightData(firstPath);
            }
            else
            {
                Debug.LogWarning("[LoadActualFlightButton] No file available. Push a .json via ADB or set Default Folder.");
                ShowStatus(_noFileAvailableMessage, true);
                _warningPopup?.ShowMessage(_noFileAvailableMessage);
            }
        }

        /// <summary>Preferred filenames so the right file loads. First match wins. Trial files with full dronePlannedMovement preferred.</summary>
        private static readonly string[] PreferredFileNames = { "P01_System2_Planned path_20260219_005115.json", "20260218_example2.json", "example_path2.json", "example_path1.json" };

        /// <summary>Build list of available JSON files (default folder + persistentDataPath folders). Prefers 20260218_example2.json if present, otherwise most recent first.</summary>
        private List<string> GetAvailableFlightFiles()
        {
            var list = new List<string>();
            if (!string.IsNullOrEmpty(_defaultFolder) && Directory.Exists(_defaultFolder))
            {
                foreach (var f in Directory.GetFiles(_defaultFolder, _fileExtension))
                    if (!list.Contains(f)) list.Add(f);
            }
            string basePath = Application.persistentDataPath;
            foreach (var folder in new[] { "FlightData", "ActualFlights", "" })
            {
                string searchPath = string.IsNullOrEmpty(folder) ? basePath : Path.Combine(basePath, folder);
                if (!Directory.Exists(searchPath)) continue;
                foreach (var f in Directory.GetFiles(searchPath, _fileExtension))
                    if (!list.Contains(f)) list.Add(f);
            }
            foreach (string preferredName in PreferredFileNames)
            {
                string preferred = list.FirstOrDefault(f => string.Equals(Path.GetFileName(f), preferredName, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrEmpty(preferred))
                {
                    list.Remove(preferred);
                    list.Insert(0, preferred);
                    Debug.Log($"[LoadActualFlightButton] Preferring simple-format file: {Path.GetFileName(preferred)}");
                    return list;
                }
            }
            return list.OrderByDescending(f => File.GetLastWriteTime(f)).ToList();
        }

        /// <summary>
        /// Load flight data from a specific file path.
        /// Can be called from UI input field or other sources.
        /// </summary>
        public void LoadFlightDataFromPath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                Debug.LogError("[LoadActualFlightButton] NOT WORKING: LoadFlightDataFromPath called with empty path. Reason: Caller did not pass a file path.");
                ShowStatus("No file path provided", true);
                return;
            }
            if (!File.Exists(filePath))
            {
                Debug.LogError($"[LoadActualFlightButton] NOT WORKING: File not found. Reason: Path does not exist or is not readable on this device: {filePath}");
                ShowStatus($"File not found: {filePath}", true);
                return;
            }
            LoadFlightData(filePath);
        }

        private void LoadFlightData(string filePath)
        {
            try
            {
                Debug.Log($"[LoadActualFlightButton] Attempting to load: {filePath}");
                var (success, message) = _visualizer.LoadActualFlight(filePath);

                if (success)
                {
                    _lastLoadedPath = filePath;
                    ShowStatus(string.IsNullOrEmpty(message) ? _successMessage : message, false);
                    Debug.Log($"[LoadActualFlightButton] Success: {message}");
                }
                else
                {
                    Debug.LogError($"[LoadActualFlightButton] NOT WORKING: Load failed. Reason (from FlightDataVisualizer): {message ?? _errorMessage}");
                    ShowStatus(string.IsNullOrEmpty(message) ? _errorMessage : message, true);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[LoadActualFlightButton] NOT WORKING: Exception during load. Reason: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
                ShowStatus($"{e.GetType().Name}: {e.Message}", true);
            }
        }

        private string GetFilePathToLoad()
        {
            if (!string.IsNullOrEmpty(_lastLoadedPath) && File.Exists(_lastLoadedPath))
            {
                Debug.Log($"[LoadActualFlightButton] GetFilePathToLoad: using last loaded path: {_lastLoadedPath}");
                return _lastLoadedPath;
            }

            if (!string.IsNullOrEmpty(_defaultFolder) && Directory.Exists(_defaultFolder))
            {
                string[] files = Directory.GetFiles(_defaultFolder, _fileExtension);
                if (files.Length > 0)
                {
                    System.Array.Sort(files, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
                    Debug.Log($"[LoadActualFlightButton] GetFilePathToLoad: using most recent from default folder ({files.Length} files): {files[0]}");
                    return files[0];
                }
                Debug.Log($"[LoadActualFlightButton] GetFilePathToLoad: default folder exists but has no {_fileExtension} files: {_defaultFolder}");
            }
            else
            {
                Debug.Log($"[LoadActualFlightButton] GetFilePathToLoad: default folder empty or does not exist: '{_defaultFolder}'");
            }

            Debug.Log("[LoadActualFlightButton] GetFilePathToLoad: returning empty (no last path, no files in default folder).");
            return "";
        }

        private void TryLoadFromPersistentDataPath()
        {
            string persistentPath = Application.persistentDataPath;
            string[] searchPaths = {
                persistentPath,
                Path.Combine(persistentPath, "FlightData"),
                Path.Combine(persistentPath, "ActualFlights")
            };

            Debug.Log($"[LoadActualFlightButton] Searching for {_fileExtension} in: " + string.Join("; ", searchPaths));

            foreach (var searchPath in searchPaths)
            {
                if (!Directory.Exists(searchPath))
                {
                    Debug.Log($"[LoadActualFlightButton] Folder does not exist (skipped): {searchPath}");
                    continue;
                }
                string[] files = Directory.GetFiles(searchPath, _fileExtension);
                Debug.Log($"[LoadActualFlightButton] Found {files.Length} file(s) in {searchPath}");
                if (files.Length > 0)
                {
                    System.Array.Sort(files, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
                    LoadFlightData(files[0]);
                    return;
                }
            }

            Debug.LogError("[LoadActualFlightButton] NOT WORKING: No file loaded. Reason: No JSON files found in any of these paths: " + string.Join("; ", searchPaths) + ". On Quest/Android push a .json file via ADB to persistentDataPath or FlightData/ActualFlights subfolder. On Mac set Default Folder in Inspector to a folder that contains your .json.");
            ShowStatus("No JSON files found. Push file via ADB or set Default Folder.", true);
        }

        private void ShowStatus(string message, bool isError)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
                _statusText.color = isError ? Color.red : Color.green;
                
                // Auto-hide after 3 seconds
                CancelInvoke(nameof(ClearStatus));
                Invoke(nameof(ClearStatus), 3f);
            }
            
            Debug.Log($"[LoadActualFlightButton] {message}");
        }

        private void ClearStatus()
        {
            if (_statusText != null)
            {
                _statusText.text = "";
            }
        }

        /// <summary>
        /// Set the file path to load (can be called from UI input field).
        /// </summary>
        public void SetFilePath(string filePath)
        {
            _lastLoadedPath = filePath;
        }
    }
}
