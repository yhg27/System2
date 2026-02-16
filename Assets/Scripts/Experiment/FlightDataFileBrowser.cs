using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Experiment
{
    /// <summary>
    /// File browser UI for selecting flight data JSON files in VR.
    /// Displays a scrollable list of files that users can select from.
    /// </summary>
    public class FlightDataFileBrowser : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Transform _fileListParent; // Scrollable content parent
        [SerializeField] private GameObject _fileButtonPrefab; // Prefab for file buttons
        [SerializeField] private TMPro.TextMeshProUGUI _currentPathText;
        [SerializeField] private Button _refreshButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMPro.TextMeshProUGUI _statusText;

        [Header("File Browser Settings")]
        [Tooltip("Editor only: folder searched first (e.g. project repo). On Quest/Android this is ignored; app uses persistentDataPath/FlightData.")]
        [SerializeField] private string _editorSearchFolder = "/Users/hany/Drone Project/System2_repo";
        [Tooltip("Subfolder under persistentDataPath on device (e.g. FlightData). Created automatically on Android if missing.")]
        [SerializeField] private string _deviceSearchFolder = "FlightData";
        [SerializeField] private string[] _searchFolders = {
            "FlightData",
            "ActualFlights",
            "" // Root persistent data path
        };
        
        [SerializeField] private string _fileExtension = "*.json";
        [SerializeField] private bool _showFullPath = false;

        [Header("References")]
        [SerializeField] private FlightDataVisualizer _visualizer;
        [SerializeField] private LoadActualFlightButton _loadButton;

        private List<string> _availableFiles = new List<string>();
        private string _selectedFilePath = "";
        private float _lastRefreshTime = -999f;
        private const float RefreshDebounceSeconds = 0.6f;

        private bool _closeButtonWired;
        private bool _loadFirstButtonWired;
        private bool _refreshCloseListenersWired;

        private void Awake()
        {
            if (_visualizer == null)
                _visualizer = FindFirstObjectByType<FlightDataVisualizer>();
            if (_loadButton == null)
                _loadButton = FindFirstObjectByType<LoadActualFlightButton>();
            EnsureRefreshAndCloseFound();
            // Ensure device search folder exists on Android so adb-pushed files can be found
            if (Application.platform == RuntimePlatform.Android && !string.IsNullOrEmpty(_deviceSearchFolder))
            {
                string devicePath = Path.Combine(Application.persistentDataPath, _deviceSearchFolder);
                if (!Directory.Exists(devicePath))
                {
                    try
                    {
                        Directory.CreateDirectory(devicePath);
                        Debug.Log("[FlightDataFileBrowser] Created folder on device: " + devicePath);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[FlightDataFileBrowser] Could not create folder: " + devicePath + " - " + e.Message);
                    }
                }
            }
            // Fallback: if Inspector didn't assign Content, try to find it (e.g. after auto-setup)
            if (_fileListParent == null)
            {
                Transform content = transform.Find("ScrollView/Viewport/Content");
                if (content != null)
                {
                    _fileListParent = content;
                    Debug.Log("[FlightDataFileBrowser] Auto-found Scroll View Content for file list.");
                }
            }
        }

        /// <summary>Find Refresh and Close buttons by name if references are null (e.g. after Setup recreated panel).</summary>
        private void EnsureRefreshAndCloseFound()
        {
            if (_refreshButton == null)
            {
                Transform t = transform.Find("RefreshButton");
                if (t != null)
                {
                    _refreshButton = t.GetComponent<Button>();
                    if (_refreshButton != null)
                        Debug.Log("[FlightDataFileBrowser] Found RefreshButton by name.");
                }
            }
            if (_closeButton == null)
            {
                Transform t = transform.Find("CloseButton");
                if (t != null)
                {
                    _closeButton = t.GetComponent<Button>();
                    if (_closeButton != null)
                        Debug.Log("[FlightDataFileBrowser] Found CloseButton by name.");
                }
            }
            // Fallback: create Refresh and Close buttons if panel was set up without them (old scene, minimal setup)
            if (_refreshButton == null || _closeButton == null)
                CreateMissingRefreshAndCloseButtons();
        }

        /// <summary>Create Refresh and Close buttons at runtime when panel was set up without them.</summary>
        private void CreateMissingRefreshAndCloseButtons()
        {
            RectTransform panelRect = GetComponent<RectTransform>();
            float panelH = panelRect != null && panelRect.rect.height > 0 ? panelRect.rect.height : 48f;
            if (panelH < 1f) panelH = 48f;
            float scale = panelH / 48f;
            Vector2 btnSize = new Vector2(FlightPanelLayout.ButtonWidth, FlightPanelLayout.ButtonHeight);

            if (_refreshButton == null)
            {
                GameObject go = CreateButtonUI(transform, "Refresh", new Vector2(FlightPanelLayout.RefreshAnchorX, FlightPanelLayout.ButtonsAnchorY), btnSize, scale, FlightPanelLayout.ButtonFontSize);
                _refreshButton = go.GetComponent<Button>();
                _refreshButton.onClick.AddListener(RefreshFileList);
                Debug.Log("[FlightDataFileBrowser] Created missing Refresh button at runtime.");
            }
            if (_closeButton == null)
            {
                GameObject go = CreateButtonUI(transform, "Close", new Vector2(FlightPanelLayout.CloseAnchorX, FlightPanelLayout.ButtonsAnchorY), btnSize, scale, FlightPanelLayout.ButtonFontSize);
                _closeButton = go.GetComponent<Button>();
                _closeButton.onClick.AddListener(CloseBrowser);
                _closeButtonWired = true;
                Debug.Log("[FlightDataFileBrowser] Created missing Close button at runtime.");
            }
            if (_refreshButton != null || _closeButton != null)
                _refreshCloseListenersWired = true;
        }

        /// <param name="titleFontSize">If > 0, button font is 80% of this (title font size); otherwise use scale-based size.</param>
        private static GameObject CreateButtonUI(Transform parent, string label, Vector2 anchor, Vector2 size, float scale = 1f, int titleFontSize = 0)
        {
            GameObject buttonObj = new GameObject(label + "Button");
            buttonObj.transform.SetParent(parent, false);
            RectTransform rt = buttonObj.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            Image img = buttonObj.AddComponent<Image>();
            img.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            img.raycastTarget = true;
            Button btn = buttonObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            btn.colors = colors;

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.raycastTarget = false;
            int btnFontSize = titleFontSize > 0 ? Mathf.Max(2, Mathf.RoundToInt(titleFontSize * 0.8f)) : Mathf.Max(4, Mathf.RoundToInt(8 * scale));
            tmp.fontSize = btnFontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;

            buttonObj.SetActive(true);
            return buttonObj;
        }

        private void Start()
        {
            EnsureRefreshAndCloseFound();
            WireRefreshAndCloseIfNeeded();
        }

        private void OnEnable()
        {
            Debug.Log("[FlightDataFileBrowser] DEBUG OnEnable: panel active, applying styling and refreshing file list.");
            WireRefreshAndCloseIfNeeded();
            ApplyPanelStyling();
            RefreshFileList();
        }

        /// <summary>Wire Refresh and Close onClick after references are set (e.g. by AutoSetup after Awake). Call from OnEnable so clicks work when panel opens.</summary>
        private void WireRefreshAndCloseIfNeeded()
        {
            if (_refreshCloseListenersWired) return;
            if (_refreshButton == null || _closeButton == null) return;
            _refreshButton.onClick.AddListener(RefreshFileList);
            _closeButton.onClick.AddListener(CloseBrowser);
            _refreshCloseListenersWired = true;
            _closeButtonWired = true;
            if (_refreshButton.GetComponent<Image>() != null)
                _refreshButton.GetComponent<Image>().raycastTarget = true;
            if (_closeButton.GetComponent<Image>() != null)
                _closeButton.GetComponent<Image>().raycastTarget = true;
            Debug.Log("[FlightDataFileBrowser] Refresh and Close button listeners wired.");
        }

        /// <summary>
        /// Close the file browser panel. Called by Close button or when load succeeds.
        /// </summary>
        public void CloseBrowser()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Refresh the list of available JSON files.
        /// </summary>
        public void RefreshFileList()
        {
            const string tag = "[FlightDataFileBrowser]";
            float now = Time.unscaledTime;
            if (now - _lastRefreshTime < RefreshDebounceSeconds)
            {
                Debug.Log($"{tag} RefreshFileList skipped (debounce): last refresh {now - _lastRefreshTime:F1}s ago.");
                return;
            }
            _lastRefreshTime = now;
            _availableFiles.Clear();

            Debug.Log($"{tag} RefreshFileList: Platform={Application.platform}, persistentDataPath={Application.persistentDataPath}");

            // Clear existing buttons immediately so we don't get duplicate rows (Destroy is deferred and caused childCount=4)
            if (_fileListParent != null)
            {
                for (int i = _fileListParent.childCount - 1; i >= 0; i--)
                {
                    DestroyImmediate(_fileListParent.GetChild(i).gameObject);
                }
            }
            else
            {
                Debug.LogError($"{tag} NOT WORKING: File list is empty. Reason: _fileListParent was not assigned in Inspector (assign the scroll view Content transform). File list will not be shown.");
            }

            // 1) Search primary folder: Editor = Mac repo path, Quest/Android = persistentDataPath/FlightData (no Mac path on device)
            string primaryFolder = GetPrimarySearchPath();
            if (!string.IsNullOrEmpty(primaryFolder))
            {
                if (Directory.Exists(primaryFolder))
                {
                    string[] files = Directory.GetFiles(primaryFolder, _fileExtension);
                    foreach (var f in files) { if (!_availableFiles.Contains(f)) _availableFiles.Add(f); }
                    Debug.Log($"{tag} Primary folder: '{primaryFolder}' found {files.Length} file(s).");
                }
                else
                {
                    Debug.Log($"{tag} Primary folder: '{primaryFolder}' does not exist yet. On Quest push JSON with: adb push <file>.json " + primaryFolder + "/");
                }
            }

            // 2) Search in persistent data path and subfolders
            string basePath = Application.persistentDataPath;
            Debug.Log($"{tag} Searching persistentDataPath base: {basePath}");
            foreach (var folder in _searchFolders)
            {
                string searchPath = string.IsNullOrEmpty(folder) ? basePath : Path.Combine(basePath, folder);
                if (Directory.Exists(searchPath))
                {
                    string[] files = Directory.GetFiles(searchPath, _fileExtension);
                    foreach (var file in files) { if (!_availableFiles.Contains(file)) _availableFiles.Add(file); }
                    Debug.Log($"{tag}   {searchPath} -> {files.Length} file(s)");
                }
                else
                {
                    Debug.Log($"{tag}   {searchPath} -> (folder does not exist)");
                }
            }

            _availableFiles = _availableFiles.OrderByDescending(f => File.GetLastWriteTime(f)).ToList();
            if (_availableFiles.Count == 0)
            {
                Debug.LogError($"{tag} NOT WORKING: No files in list. Reason: No search folder existed or had .json files. On Quest push a .json via ADB to persistentDataPath/FlightData. On Mac set Default Search Folder in Inspector to repo path.");
                // One-line summary so it always appears in adb (Error level)
                string questPath = Application.platform == RuntimePlatform.Android && !string.IsNullOrEmpty(_deviceSearchFolder)
                    ? Path.Combine(Application.persistentDataPath, _deviceSearchFolder)
                    : Application.persistentDataPath;
                Debug.LogError($"{tag} NOT WORKING (summary): 0 JSON files. Quest: adb push yourfile.json {questPath}/ . Editor: put files in {_editorSearchFolder} or set Editor Search Folder in Inspector.");
            }
            Debug.Log($"{tag} Total files found: {_availableFiles.Count}");

            // Update UI
            UpdateFileListUI();
            UpdatePathDisplay();
            ShowStatus(_availableFiles.Count > 0 ? $"Found {_availableFiles.Count} file(s) — tap here to load first" : "Found 0 file(s)", false);
            WireStatusAsLoadFirstButton();

            // Scroll to top and force layout so file buttons are visible and clickable
            ScrollToTopAndForceLayout();
            ApplyFileRowStyling();
            StartCoroutine(ScrollToTopNextFrame());
            StartCoroutine(ApplyFileRowStylingNextFrame()); // Second pass next frame (fixes contentHeight=0 on first frame on Quest)

            // Debug: UI input requirements (clicks need Canvas + EventSystem)
            var canvas = GetComponentInParent<Canvas>();
            var evt = UnityEngine.EventSystems.EventSystem.current;
            Debug.Log($"{tag} DEBUG After refresh: Canvas={canvas != null} (renderMode={canvas?.renderMode}) EventSystem.current={evt != null} (enabled={evt?.enabled}). If EventSystem is null or Canvas wrong, clicks may not work.");
        }

        /// <summary>Scroll list to top and rebuild layout so buttons are visible and hittable.</summary>
        private void ScrollToTopAndForceLayout()
        {
            const string tag = "[FlightDataFileBrowser] DEBUG";
            if (_fileListParent == null) { Debug.Log($"{tag} ScrollToTopAndForceLayout: _fileListParent is null, skipping."); return; }
            RectTransform contentRect = _fileListParent as RectTransform;
            if (contentRect == null) { Debug.Log($"{tag} ScrollToTopAndForceLayout: Content is not a RectTransform, skipping."); return; }
            int childCount = _fileListParent.childCount;
            float contentHeightBefore = contentRect.rect.height;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            float contentHeightAfter = contentRect.rect.height;
            float contentWidth = contentRect.rect.width;
            RectTransform viewportRect = contentRect.parent as RectTransform;
            if (viewportRect != null && contentWidth < 1f)
            {
                contentWidth = viewportRect.rect.width;
                if (contentWidth < 1f) contentWidth = 109f;
                contentRect.sizeDelta = new Vector2(contentWidth, contentRect.sizeDelta.y);
            }
            float rowHeight = FlightPanelLayout.RowHeight;
            if (childCount > 0)
            {
                var first = _fileListParent.GetChild(0).GetComponent<LayoutElement>();
                if (first != null && first.preferredHeight > 0) rowHeight = first.preferredHeight;
            }
            float padding = FlightPanelLayout.ContentSpacing + FlightPanelLayout.ContentPadding * 2f;
            float minHeight = childCount * rowHeight + padding;
            if (contentHeightAfter < minHeight && childCount > 0)
            {
                float w = contentRect.rect.width;
                if (w < 1f) w = contentWidth > 0 ? contentWidth : 109f;
                contentRect.sizeDelta = new Vector2(w, minHeight);
                contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, minHeight);
                contentHeightAfter = minHeight;
            }
            ScrollRect scrollRect = _fileListParent.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                scrollRect.horizontalNormalizedPosition = 0f;
                Debug.Log($"{tag} ScrollToTopAndForceLayout: contentChildCount={childCount}, contentHeight before={contentHeightBefore:F0} after={contentHeightAfter:F0}, scrollVert=1 scrollHoriz=0.");
            }
            else
                Debug.Log($"{tag} ScrollToTopAndForceLayout: No ScrollRect found on parent of _fileListParent. List may not scroll.");
        }

        private IEnumerator ScrollToTopNextFrame()
        {
            yield return null; // Wait one frame so layout has run
            ScrollToTopAndForceLayout();
        }

        private void UpdateFileListUI()
        {
            if (_fileListParent == null || _fileButtonPrefab == null)
            {
                Debug.LogError("[FlightDataFileBrowser] NOT WORKING: File list not shown. Reason: _fileListParent=" + (_fileListParent != null) + ", _fileButtonPrefab=" + (_fileButtonPrefab != null) + ". Assign both in Inspector (scroll Content and file row prefab).");
                return;
            }
            int count = _availableFiles.Count;
            Debug.Log($"[FlightDataFileBrowser] UpdateFileListUI: creating {count} file buttons. _fileListParent={(_fileListParent != null ? _fileListParent.name : "null")}, prefab active={(_fileButtonPrefab != null && _fileButtonPrefab.activeSelf)}.");
            for (int i = 0; i < count; i++)
            {
                CreateFileButton(_availableFiles[i], i);
            }
            Debug.Log($"[FlightDataFileBrowser] DEBUG UpdateFileListUI: after create, _fileListParent.childCount={_fileListParent.childCount}.");
        }

        private void CreateFileButton(string filePath, int index)
        {
            const string tag = "[FlightDataFileBrowser] DEBUG";
            GameObject buttonObj = Instantiate(_fileButtonPrefab, _fileListParent);
            bool prefabWasActive = _fileButtonPrefab.activeSelf;
            buttonObj.SetActive(true);

            var layoutEl = buttonObj.GetComponent<LayoutElement>();
            float rowHeight = FlightPanelLayout.RowHeight;
            if (layoutEl != null)
            {
                if (layoutEl.preferredHeight > 0) rowHeight = layoutEl.preferredHeight;
                else { layoutEl.preferredHeight = rowHeight; layoutEl.minHeight = rowHeight; }
                if (layoutEl.preferredWidth <= 0) layoutEl.preferredWidth = FlightPanelLayout.RowPreferredWidth;
                if (layoutEl.minWidth <= 0) layoutEl.minWidth = 34f;
                layoutEl.flexibleWidth = 1f;
            }
            RectTransform btnRect = buttonObj.transform as RectTransform;
            if (btnRect != null)
            {
                btnRect.anchorMin = new Vector2(0f, 1f);
                btnRect.anchorMax = new Vector2(1f, 1f);
                btnRect.pivot = new Vector2(0.5f, 1f);
                btnRect.sizeDelta = new Vector2(0f, rowHeight);
            }

            Image rowImage = buttonObj.GetComponent<Image>();
            if (rowImage != null)
                rowImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);

            Button button = buttonObj.GetComponent<Button>();
            if (button == null)
            {
                button = buttonObj.AddComponent<Button>();
            }
            button.interactable = true;

            var graphic = buttonObj.GetComponent<UnityEngine.UI.Graphic>();
            bool hasGraphic = graphic != null;
            if (graphic != null)
                graphic.raycastTarget = true;
            string displayName = _showFullPath ? filePath : Path.GetFileName(filePath);
            int fileListFontSize = FlightPanelLayout.RowFontSize;
            var existingText = buttonObj.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (existingText != null && existingText.fontSize > 0) fileListFontSize = Mathf.Max(FlightPanelLayout.RowFontSize, existingText.fontSize);
            Color textColor = new Color(0.08f, 0.08f, 0.08f, 1f);

            var textTmp = buttonObj.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (textTmp != null)
                textTmp.gameObject.SetActive(false);

            var textLegacy = buttonObj.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (textLegacy == null)
            {
                GameObject textGo = new GameObject("Label");
                textGo.transform.SetParent(buttonObj.transform, false);
                RectTransform tr = textGo.AddComponent<RectTransform>();
                tr.anchorMin = new Vector2(0f, 0f);
                tr.anchorMax = new Vector2(1f, 1f);
                tr.pivot = new Vector2(0f, 0.5f);
                tr.anchoredPosition = Vector2.zero;
                tr.offsetMin = new Vector2(2, 0);
                tr.offsetMax = new Vector2(-2, 0);
                textLegacy = textGo.AddComponent<UnityEngine.UI.Text>();
                textLegacy.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                textLegacy.raycastTarget = false;
                textLegacy.horizontalOverflow = HorizontalWrapMode.Overflow;
                textLegacy.verticalOverflow = VerticalWrapMode.Truncate;
                textLegacy.supportRichText = false;
            }
            textLegacy.raycastTarget = false;
            textLegacy.text = displayName;
            textLegacy.color = textColor;
            textLegacy.fontSize = fileListFontSize;
            textLegacy.alignment = TextAnchor.MiddleLeft;
            textLegacy.enabled = true;
            textLegacy.gameObject.SetActive(true);
            if (textLegacy.font == null)
                textLegacy.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textLegacy.material = null;
            var canvasRen = textLegacy.canvasRenderer;
            if (canvasRen != null)
                canvasRen.SetColor(textColor);
            var shadow = textLegacy.GetComponent<UnityEngine.UI.Shadow>();
            if (shadow == null)
            {
                shadow = textLegacy.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
                shadow.effectDistance = new Vector2(1, 1);
            }
            RectTransform textRect = textLegacy.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.offsetMin = new Vector2(2, 0);
            textRect.offsetMax = new Vector2(-2, 0);
            textRect.SetAsLastSibling();

            RectTransform rt = buttonObj.transform as RectTransform;
            float w = rt != null ? rt.rect.width : 0;
            float h = rt != null ? rt.rect.height : 0;
            bool hasText = textLegacy != null;
            Debug.Log($"{tag} CreateFileButton[{index}] file='{displayName}' prefabActive={prefabWasActive} buttonActive={buttonObj.activeSelf} hasGraphic={hasGraphic} raycast={hasGraphic && graphic.raycastTarget} hasText={hasText} rectSize=({w:F0}x{h:F0}) parent={_fileListParent.name}.");

            // Add click listener (log when click fires so we know if input reaches the button)
            string pathForCapture = filePath;
            button.onClick.AddListener(() =>
            {
                Debug.Log($"[FlightDataFileBrowser] DEBUG Button onClick FIRED for: '{pathForCapture}' -> calling OnFileSelected.");
                OnFileSelected(pathForCapture);
            });

            // Highlight if selected
            if (filePath == _selectedFilePath)
            {
                HighlightButton(buttonObj, true);
            }
        }

        private void OnFileSelected(string filePath)
        {
            _selectedFilePath = filePath;
            Debug.Log($"[FlightDataFileBrowser] DEBUG OnFileSelected: path='{filePath}' -> LoadSelectedFile next.");
            if (_fileListParent != null)
            {
                foreach (Transform child in _fileListParent)
                {
                    HighlightButton(child.gameObject, child.name.Contains(Path.GetFileName(filePath)));
                }
            }
            LoadSelectedFile();
        }

        private void LoadSelectedFile()
        {
            Debug.Log($"[FlightDataFileBrowser] DEBUG LoadSelectedFile: path='{_selectedFilePath}' visualizer={(_visualizer != null)} loadButton={(_loadButton != null)}.");
            if (string.IsNullOrEmpty(_selectedFilePath))
            {
                Debug.LogError("[FlightDataFileBrowser] NOT WORKING: No file to load. Reason: _selectedFilePath is empty (selection was cleared or never set).");
                ShowStatus("No file selected", true);
                return;
            }
            if (!File.Exists(_selectedFilePath))
            {
                Debug.LogError($"[FlightDataFileBrowser] NOT WORKING: Selected file not found. Reason: File no longer exists at path (deleted or moved): {_selectedFilePath}");
                ShowStatus("File no longer exists", true);
                RefreshFileList();
                return;
            }
            if (_visualizer != null)
            {
                try
                {
                    var (success, message) = _visualizer.LoadActualFlight(_selectedFilePath);
                    Debug.Log($"[FlightDataFileBrowser] DEBUG LoadActualFlight result: success={success}, message='{message ?? "(null)"}' (red path should appear if success).");
                    if (success)
                    {
                        ShowStatus(string.IsNullOrEmpty(message) ? $"Loaded: {Path.GetFileName(_selectedFilePath)}" : message, false);
                        if (_closeButton != null)
                            Invoke(nameof(CloseBrowser), 1f);
                    }
                    else
                    {
                        Debug.LogError($"[FlightDataFileBrowser] NOT WORKING: Load failed. Reason (from FlightDataVisualizer): {message ?? "unknown"}");
                        ShowStatus(string.IsNullOrEmpty(message) ? "Load failed" : message, true);
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[FlightDataFileBrowser] NOT WORKING: Exception during load. Reason: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
                    ShowStatus($"Error: {e.Message}", true);
                }
            }
            else if (_loadButton != null)
            {
                Debug.Log("[FlightDataFileBrowser] FlightDataVisualizer not set; delegating to LoadActualFlightButton.LoadFlightDataFromPath");
                _loadButton.LoadFlightDataFromPath(_selectedFilePath);
            }
            else
            {
                Debug.LogError("[FlightDataFileBrowser] NOT WORKING: Cannot load. Reason: Neither FlightDataVisualizer nor LoadActualFlightButton is in scene or assigned in Inspector. Add FlightDataVisualizer to scene and assign it on this component (or run Setup Everything Automatically).");
                ShowStatus("No visualizer or load button found", true);
            }
        }

        private void HighlightButton(GameObject buttonObj, bool highlight)
        {
            Image buttonImage = buttonObj.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = highlight ? new Color(0.88f, 0.88f, 0.88f, 1f) : new Color(0.92f, 0.92f, 0.92f, 1f);
            }
        }

        private void UpdatePathDisplay()
        {
            if (_currentPathText != null)
            {
                string primary = GetPrimarySearchPath();
                string displayPath = string.IsNullOrEmpty(primary) ? Application.persistentDataPath : primary;
                displayPath = "Searching in: " + displayPath;
                if (_searchFolders.Length > 0 && !string.IsNullOrEmpty(_searchFolders[0]))
                {
                    displayPath += "\nAlso: " + string.Join(", ", _searchFolders.Where(f => !string.IsNullOrEmpty(f)));
                }
                _currentPathText.text = displayPath;
            }
        }

        /// <summary>
        /// Editor: Mac repo path. Quest/Android: persistentDataPath/FlightData (no Mac path on device).
        /// </summary>
        private string GetPrimarySearchPath()
        {
#if UNITY_EDITOR
            return string.IsNullOrEmpty(_editorSearchFolder) ? Application.persistentDataPath : _editorSearchFolder;
#else
            if (Application.platform == RuntimePlatform.Android && !string.IsNullOrEmpty(_deviceSearchFolder))
                return Path.Combine(Application.persistentDataPath, _deviceSearchFolder);
            return Application.persistentDataPath;
#endif
        }

        private void ShowStatus(string message, bool isError)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
                _statusText.color = isError ? Color.red : Color.green;
            }
            Debug.Log($"[FlightDataFileBrowser] {message}");
        }

        /// <summary>Workaround for Quest: tap the status text to load the first file when list rows don't receive clicks.</summary>
        private void WireStatusAsLoadFirstButton()
        {
            if (_loadFirstButtonWired || _availableFiles.Count == 0 || _statusText == null) return;
            Button btn = _statusText.GetComponent<Button>();
            if (btn == null) btn = _statusText.gameObject.AddComponent<Button>();
            _statusText.raycastTarget = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                string path = _availableFiles[0];
                Debug.Log($"[FlightDataFileBrowser] Load first (status tap): '{path}'");
                OnFileSelected(path);
            });
            _loadFirstButtonWired = true;
        }

        private string GetDefaultFolderFromButton()
        {
            if (_loadButton == null) return "";
            var field = typeof(LoadActualFlightButton).GetField("_defaultFolder", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return "";
            string value = field.GetValue(_loadButton) as string;
            Debug.Log($"[FlightDataFileBrowser] GetDefaultFolderFromButton: '{value ?? "(null)"}'");
            return value ?? "";
        }

        /// <summary>
        /// Open the file browser UI.
        /// </summary>
        public void OpenBrowser()
        {
            Debug.Log($"[FlightDataFileBrowser] OpenBrowser called. Platform={Application.platform}, persistentDataPath={Application.persistentDataPath}");
            if (Application.platform == RuntimePlatform.Android)
            {
                string pushPath = string.IsNullOrEmpty(_deviceSearchFolder) ? Application.persistentDataPath : Path.Combine(Application.persistentDataPath, _deviceSearchFolder);
                Debug.LogError("[FlightDataFileBrowser] NOT WORKING (open): File browser opened. If list is empty, push JSON: adb push <file>.json " + pushPath + "/ then tap Refresh.");
            }
            gameObject.SetActive(true);
            // ApplyPanelStyling and RefreshFileList run in OnEnable when panel becomes active; avoid double refresh here
        }

        /// <summary>Apply semi-transparent panel (like wrist UI), light grey buttons with black text. Fix Mask->RectMask2D so rows are not dark on Quest. Force content left-aligned and all file row colors.</summary>
        private void ApplyPanelStyling()
        {
            Color lightGrey = new Color(0.92f, 0.92f, 0.92f, 1f);
            Image panelImage = gameObject.GetComponent<Image>();
            if (panelImage != null)
            {
                panelImage.color = Color.white;
                panelImage.raycastTarget = false;
            }

            if (_refreshButton != null)
            {
                Image img = _refreshButton.GetComponent<Image>();
                if (img != null) { img.color = lightGrey; img.raycastTarget = true; }
                var text = _refreshButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (text != null) { text.color = Color.black; text.raycastTarget = false; }
            }
            if (_closeButton != null)
            {
                Image img = _closeButton.GetComponent<Image>();
                if (img != null) { img.color = lightGrey; img.raycastTarget = true; }
                var text = _closeButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (text != null) { text.color = Color.black; text.raycastTarget = false; }
            }
            if (_statusText != null)
            {
                _statusText.fontSize = FlightPanelLayout.StatusFontSize;
                _statusText.fontStyle = TMPro.FontStyles.Bold;
            }
            if (_currentPathText != null)
                _currentPathText.fontSize = FlightPanelLayout.PathFontSize;

            Transform scrollView = transform.Find("ScrollView");
            if (scrollView != null)
            {
                Image scrollViewImage = scrollView.GetComponent<Image>();
                if (scrollViewImage != null)
                {
                    scrollViewImage.color = new Color(0.88f, 0.88f, 0.88f, 1f); // Light grey; raycastTarget=false so controller raycasts reach file buttons
                    scrollViewImage.raycastTarget = false;
                }
                Transform viewport = scrollView.Find("Viewport");
                if (viewport != null)
                {
                    var mask = viewport.GetComponent<Mask>();
                    if (mask != null) DestroyImmediate(mask);
                    if (viewport.GetComponent<RectMask2D>() == null)
                        viewport.gameObject.AddComponent<RectMask2D>();
                    Image viewportImage = viewport.GetComponent<Image>();
                    if (viewportImage != null)
                    {
                        viewportImage.color = new Color(1f, 1f, 1f, 0f); // Transparent so white file rows are visible on Quest
                        viewportImage.raycastTarget = false;
                        viewportImage.type = Image.Type.Simple;
                    }
                }
                ScrollRect scrollRectComponent = scrollView.GetComponent<ScrollRect>();
                if (scrollRectComponent != null)
                    scrollRectComponent.horizontal = true;

                Transform scrollbar = scrollView.Find("Scrollbar");
                if (scrollbar != null)
                {
                    Transform bg = scrollbar.Find("Background");
                    if (bg != null)
                    {
                        Image bgImg = bg.GetComponent<Image>();
                        if (bgImg != null) bgImg.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                        Transform handle = bg.Find("Handle");
                        if (handle != null)
                        {
                            Image handleImg = handle.GetComponent<Image>();
                            if (handleImg != null) handleImg.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                        }
                    }
                }
                Transform hScrollbar = scrollView.Find("HorizontalScrollbar");
                if (hScrollbar != null)
                {
                    Transform hBg = hScrollbar.Find("Background");
                    if (hBg != null)
                    {
                        Image hBgImg = hBg.GetComponent<Image>();
                        if (hBgImg != null) hBgImg.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                        Transform hHandle = hBg.Find("Handle");
                        if (hHandle != null)
                        {
                            Image hHandleImg = hHandle.GetComponent<Image>();
                            if (hHandleImg != null) hHandleImg.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                        }
                    }
                }
                // Content: force left-aligned so rows start next to scrollbar (anchors full width, pivot 0,1, no offset)
                Transform content = scrollView.Find("Viewport/Content");
                if (content != null)
                {
                    RectTransform contentRect = content as RectTransform;
                    if (contentRect != null)
                    {
                        contentRect.anchorMin = new Vector2(0f, 1f);
                        contentRect.anchorMax = new Vector2(1f, 1f);
                        contentRect.pivot = new Vector2(0f, 1f);
                        contentRect.anchoredPosition = Vector2.zero;
                        contentRect.offsetMin = Vector2.zero;
                        contentRect.offsetMax = Vector2.zero;
                        var layout = content.GetComponent<VerticalLayoutGroup>();
                        if (layout != null)
                        {
                            layout.childAlignment = TextAnchor.UpperLeft;
                            layout.padding = new RectOffset(0, 0, 0, 0);
                        }
                    }
                }
                ScrollRect sr = scrollView.GetComponent<ScrollRect>();
                if (sr != null)
                {
                    sr.horizontalNormalizedPosition = 0f;
                    if (sr.content != null)
                    {
                        sr.content.anchorMin = new Vector2(0f, 1f);
                        sr.content.anchorMax = new Vector2(1f, 1f);
                        sr.content.pivot = new Vector2(0f, 1f);
                        sr.content.anchoredPosition = Vector2.zero;
                        sr.content.offsetMin = Vector2.zero;
                        sr.content.offsetMax = Vector2.zero;
                    }
                }
                }

            ApplyFileRowStyling();
        }

        /// <summary>Force every file row to visible light gray bg + dark text. Ensure text visible on Quest (Shadow + CanvasRenderer).</summary>
        private void ApplyFileRowStyling()
        {
            Color rowBg = new Color(0.92f, 0.92f, 0.92f, 1f);
            Color textCol = new Color(0.1f, 0.1f, 0.1f, 1f);
            if (_fileListParent == null) return;
            for (int i = 0; i < _fileListParent.childCount; i++)
            {
                Transform child = _fileListParent.GetChild(i);
                Image img = child.GetComponent<Image>();
                if (img != null)
                    img.color = rowBg;
                RectTransform rowRect = child as RectTransform;
                if (rowRect != null)
                {
                    rowRect.anchorMin = new Vector2(0f, 1f);
                    rowRect.anchorMax = new Vector2(1f, 1f);
                    rowRect.pivot = new Vector2(0f, 1f);
                    rowRect.offsetMin = Vector2.zero;
                    rowRect.offsetMax = Vector2.zero;
                }
                var tmp = child.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (tmp != null)
                    tmp.gameObject.SetActive(false);
                var textLegacy = child.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (textLegacy != null)
                {
                    textLegacy.color = textCol;
                    textLegacy.alignment = TextAnchor.MiddleLeft;
                    if (textLegacy.fontSize < FlightPanelLayout.RowFontSize) textLegacy.fontSize = FlightPanelLayout.RowFontSize;
                    textLegacy.enabled = true;
                    textLegacy.gameObject.SetActive(true);
                    textLegacy.raycastTarget = false;
                    textLegacy.material = null;
                    if (textLegacy.font == null)
                        textLegacy.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (textLegacy.canvasRenderer != null)
                        textLegacy.canvasRenderer.SetColor(textCol);
                    var shadow = textLegacy.GetComponent<UnityEngine.UI.Shadow>();
                    if (shadow == null)
                    {
                        shadow = textLegacy.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
                        shadow.effectDistance = new Vector2(1, 1);
                    }
                    textLegacy.rectTransform.SetAsLastSibling();
                    var tr = textLegacy.rectTransform;
                    if (tr != null)
                    {
                        tr.anchorMin = new Vector2(0f, 0f);
                        tr.anchorMax = new Vector2(1f, 1f);
                        tr.pivot = new Vector2(0f, 0.5f);
                        tr.offsetMin = new Vector2(4, 0);
                        tr.offsetMax = new Vector2(-4, 0);
                    }
                }
            }
        }

        private System.Collections.IEnumerator ApplyFileRowStylingNextFrame()
        {
            yield return null;
            ApplyFileRowStyling();
        }

        /// <summary>
        /// Get the currently selected file path.
        /// </summary>
        public string GetSelectedFilePath()
        {
            return _selectedFilePath;
        }
    }
}
