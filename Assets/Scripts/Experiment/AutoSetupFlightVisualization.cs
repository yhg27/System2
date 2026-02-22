using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Experiment
{
    /// <summary>Saved sizes and positions for the flight file browser panel. When you click Setup, the panel uses these values so layout stays consistent.</summary>
    public static class FlightPanelLayout
    {
        public const float PanelWidth = 200f;
        public const float PanelHeight = 150f;

        public const float TitleHeight = 20f;
        public const int TitleFontSize = 12;

        public const float ScrollAnchorMinX = 0.05f;
        public const float ScrollAnchorMinY = 0.22f;
        public const float ScrollAnchorMaxX = 0.95f;
        public const float ScrollAnchorMaxY = 0.72f;

        public const float RefreshAnchorX = 0.25f;
        public const float CloseAnchorX = 0.75f;
        public const float ButtonsAnchorY = 0.08f;
        public const float ButtonWidth = 70f;
        public const float ButtonHeight = 26f;
        public const int ButtonFontSize = 12;

        public const float StatusAnchorY = 0.15f;
        public const float StatusWidth = 180f;
        public const float StatusHeight = 18f;
        public const int StatusFontSize = 10;

        public const float PathAnchorY = 0.02f;
        public const float PathWidth = 180f;
        public const float PathHeight = 14f;
        public const int PathFontSize = 9;

        public const float RowHeight = 28f;
        public const float RowPreferredWidth = 260f;
        public const int RowFontSize = 11;
        public const float ContentSpacing = 3f;
        public const int ContentPadding = 6;
    }

    /// <summary>
    /// MASTER SETUP SCRIPT - Sets up everything automatically!
    /// 
    /// Usage:
    /// 1. Add this component to ANY GameObject in the scene (or create empty GameObject)
    /// 2. Check "Setup On Start" OR right-click component → "Setup Everything"
    /// 3. OR use Menu: Flight Visualization → Setup Everything Automatically
    /// 4. Everything will be created and connected automatically!
    /// </summary>
    public class AutoSetupFlightVisualization : MonoBehaviour
    {
        [Header("Auto Setup")]
        [Tooltip("Automatically set up everything when scene starts")]
        [SerializeField] private bool _setupOnStart = true;

        [Header("Created Objects (for reference)")]
        [SerializeField] private GameObject _flightVisualizerObj;
        [SerializeField] private FlightDataVisualizer _visualizer;
        [SerializeField] private GameObject _loadButtonObj;
        [SerializeField] private LoadActualFlightButton _loadButton;
        [SerializeField] private GameObject _fileBrowserPanel;
        [SerializeField] private FlightDataFileBrowser _fileBrowser;

        private void Start()
        {
            if (_setupOnStart)
            {
                SetupEverything();
            }
        }

        [ContextMenu("Setup Everything")]
        public void SetupEverything()
        {
            Debug.Log("========================================");
            Debug.Log("[AutoSetup] Starting automatic setup...");
            Debug.Log("========================================");

            // Step 1: Create FlightDataVisualizer
            CreateFlightVisualizer();

            // Step 2: Find or create WristUICanvas
            Canvas wristCanvas = FindOrCreateWristCanvas();

            // Step 3: Find the same parent as existing wrist buttons (so we don't break layout)
            Transform buttonParent = FindWristButtonParent(wristCanvas.transform);

            // Step 4: Create Load Flight Data button alongside existing buttons
            CreateLoadButton(buttonParent);

            // Step 5: Remove file browser panel (no longer used; Load Flight Data loads first file directly)
            DestroyFileBrowserIfPresent();

            // Step 6: Connect everything
            ConnectEverything();

            Debug.Log("========================================");
            Debug.Log("[AutoSetup] Setup complete! Everything is ready.");
            Debug.Log("========================================");
        }

        private void CreateFlightVisualizer()
        {
            Debug.Log("[AutoSetup] Creating FlightDataVisualizer...");

            // Check if already exists
            _visualizer = FindFirstObjectByType<FlightDataVisualizer>();
            if (_visualizer != null)
            {
                _flightVisualizerObj = _visualizer.gameObject;
                Debug.Log("[AutoSetup] FlightDataVisualizer already exists, using existing one.");
                return;
            }

            // Create new GameObject
            _flightVisualizerObj = new GameObject("FlightVisualizer");
            _visualizer = _flightVisualizerObj.AddComponent<FlightDataVisualizer>();

            // Configure visualizer
            SetPrivateField(_visualizer, "_loadPlannedFromCurrentSession", true);
            SetPrivateField(_visualizer, "_plannedPathColor", new Color(0f, 0.7f, 0.7f)); // Cyan
            SetPrivateField(_visualizer, "_actualPathColor", Color.red);
            SetPrivateField(_visualizer, "_pathLineWidth", 0.05f);
            SetPrivateField(_visualizer, "_showPlannedPath", true);
            SetPrivateField(_visualizer, "_showActualPath", true);

            Debug.Log("[AutoSetup] ✓ FlightDataVisualizer created");
        }

        private Canvas FindOrCreateWristCanvas()
        {
            Debug.Log("[AutoSetup] Finding WristUICanvas...");

            // 1) Prefer canvas named exactly "WristUICanvas"
            GameObject wristObj = GameObject.Find("WristUICanvas");
            if (wristObj != null)
            {
                Canvas canvas = wristObj.GetComponent<Canvas>();
                if (canvas != null)
                {
                    Debug.Log("[AutoSetup] ✓ Found existing WristUICanvas");
                    return canvas;
                }
            }

            // 2) Find a Canvas that actually contains the wrist menu (StartButton/SubmitButton as descendant)
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas c in allCanvases)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                Transform startOrSubmit = FindInChildren(c.transform, "StartButton");
                if (startOrSubmit == null) startOrSubmit = FindInChildren(c.transform, "SubmitButton");
                if (startOrSubmit != null)
                {
                    Debug.Log("[AutoSetup] ✓ Found wrist menu canvas by Start/Submit button: " + c.gameObject.name);
                    return c;
                }
            }

            // 3) Only then create a new canvas (user should normally have WristUICanvas in scene)
            Debug.LogWarning("[AutoSetup] No WristUICanvas or canvas with Start/Submit found! Creating new WristUICanvas. Add your Start/Submit/Record buttons to it.");
            GameObject canvasObj = new GameObject("WristUICanvas");
            Canvas newCanvas = canvasObj.AddComponent<Canvas>();
            newCanvas.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            return newCanvas;
        }

        /// <summary>Recursive find by name so we find StartButton/SubmitButton even when nested under a Panel.</summary>
        private static Transform FindInChildren(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindInChildren(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Find the parent that already contains StartButton/SubmitButton so we add our button alongside them.
        /// Searches recursively so buttons can be nested (e.g. under a Panel).
        /// </summary>
        private Transform FindWristButtonParent(Transform canvasTransform)
        {
            Transform startBtn = FindInChildren(canvasTransform, "StartButton");
            if (startBtn != null)
            {
                Debug.Log("[AutoSetup] Found StartButton, adding Load Flight Data button to same parent.");
                return startBtn.parent;
            }
            Transform submitBtn = FindInChildren(canvasTransform, "SubmitButton");
            if (submitBtn != null)
            {
                Debug.Log("[AutoSetup] Found SubmitButton, adding Load Flight Data button to same parent.");
                return submitBtn.parent;
            }
            Transform menuTag = FindInChildren(canvasTransform, "DroneControlMenuTag");
            if (menuTag != null)
            {
                Debug.Log("[AutoSetup] Found DroneControlMenuTag, adding Load Flight Data button to same parent.");
                return menuTag.parent;
            }
            Debug.Log("[AutoSetup] No StartButton/SubmitButton/DroneControlMenuTag found; adding to canvas root.");
            return canvasTransform;
        }

        private void CreateLoadButton(Transform parent)
        {
            Debug.Log("[AutoSetup] Creating Load Flight Data button...");

            // Check if button already exists
            _loadButton = FindFirstObjectByType<LoadActualFlightButton>();
            if (_loadButton != null)
            {
                _loadButtonObj = _loadButton.gameObject;
                Debug.Log("[AutoSetup] LoadActualFlightButton already exists, using existing one.");
                return;
            }

            // Create button GameObject (same parent as StartButton/SubmitButton)
            _loadButtonObj = new GameObject("LoadFlightDataButton");
            _loadButtonObj.transform.SetParent(parent, false);

            // Set up RectTransform (position and size will be copied from RecordButton below)
            RectTransform buttonRect = _loadButtonObj.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 0f);
            buttonRect.anchorMax = new Vector2(0f, 0f);
            buttonRect.pivot = new Vector2(0f, 0f);
            buttonRect.sizeDelta = new Vector2(120, 35);
            buttonRect.anchoredPosition = Vector2.zero;

            // Add Image
            Image buttonImage = _loadButtonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.6f, 0.2f, 1f); // Green

            // Add Button
            Button button = _loadButtonObj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.2f, 0.6f, 0.2f, 1f);
            colors.highlightedColor = new Color(0.3f, 0.7f, 0.3f, 1f);
            colors.pressedColor = new Color(0.1f, 0.5f, 0.1f, 1f);
            button.colors = colors;

            // Add Text
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(_loadButtonObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "Load Flight Data";
            text.fontSize = 16;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;

            // Add LoadActualFlightButton component
            _loadButton = _loadButtonObj.AddComponent<LoadActualFlightButton>();

            // Match exact position and size of RecordButton (Record waypoint button)
            RepositionLoadButtonToMatchRecordButton(parent);

            Debug.Log("[AutoSetup] ✓ Load Flight Data button created (same position/size as Record button)");
        }

        /// <summary>
        /// Set LoadFlightDataButton to the exact position and size of RecordButton (Record waypoint button).
        /// Call from context menu to fix an already-created button.
        /// </summary>
        [ContextMenu("Reposition Load Flight Data Button (Match Record Button)")]
        public void RepositionLoadButtonToMatchRecordButton(Transform searchRoot = null)
        {
            if (searchRoot == null)
            {
                GameObject wrist = GameObject.Find("WristUICanvas");
                searchRoot = wrist != null ? wrist.transform : null;
            }
            if (searchRoot == null) return;

            Transform loadBtn = FindInChildren(searchRoot, "LoadFlightDataButton");
            Transform recordBtn = FindInChildren(searchRoot, "RecordButton");
            if (loadBtn == null || recordBtn == null)
            {
                Debug.LogWarning("[AutoSetup] Reposition: LoadFlightDataButton or RecordButton not found under search root.");
                return;
            }

            RectTransform loadRect = loadBtn.GetComponent<RectTransform>();
            RectTransform recordRect = recordBtn.GetComponent<RectTransform>();
            if (loadRect == null || recordRect == null) return;

            loadRect.anchorMin = recordRect.anchorMin;
            loadRect.anchorMax = recordRect.anchorMax;
            loadRect.pivot = recordRect.pivot;
            loadRect.anchoredPosition = recordRect.anchoredPosition;
            loadRect.sizeDelta = recordRect.sizeDelta;

            Debug.Log("[AutoSetup] Load Flight Data button set to exact position and size of RecordButton");
        }

        private void CreateFileBrowser(Transform parent)
        {
            Debug.Log("[AutoSetup] Creating File Browser UI...");

            _fileBrowser = FindFirstObjectByType<FlightDataFileBrowser>();
            if (_fileBrowser != null)
            {
                _fileBrowserPanel = _fileBrowser.gameObject;
                Debug.Log("[AutoSetup] Removing existing File Browser so a fresh one with Refresh/Close can be created.");
                Object.DestroyImmediate(_fileBrowserPanel);
                _fileBrowserPanel = null;
                _fileBrowser = null;
            }

            FlightDataFileBrowserSetup setupScript = gameObject.AddComponent<FlightDataFileBrowserSetup>();

            _fileBrowserPanel = CreateFileBrowserPanel(parent);
            _fileBrowserPanel.transform.SetAsLastSibling();

            _fileBrowser = _fileBrowserPanel.AddComponent<FlightDataFileBrowser>();

            SetupFileBrowserComponents(_fileBrowserPanel, _fileBrowser);

            EnsureScrollViewHasScrollbar(_fileBrowserPanel);

            _fileBrowserPanel.SetActive(false);

            string parentName = _fileBrowserPanel.transform.parent != null ? _fileBrowserPanel.transform.parent.name : "?";
            Debug.Log("[AutoSetup] ✓ File Browser created. In Hierarchy expand: " + parentName + " → FileBrowserPanel → (RefreshButton, CloseButton at bottom). Panel is inactive by default.");
        }

        /// <summary>If the panel's ScrollView has no vertical scrollbar, create one and assign it.</summary>
        private void EnsureScrollViewHasScrollbar(GameObject panel)
        {
            if (panel == null) return;
            Transform scrollViewT = panel.transform.Find("ScrollView");
            if (scrollViewT == null) return;
            ScrollRect scrollRect = scrollViewT.GetComponent<ScrollRect>();
            if (scrollRect == null) return;
            if (scrollRect.verticalScrollbar != null) return; // Already has one

            const float scrollbarWidth = 8f * 0.7f; // 30% thinner
            GameObject scrollbarObj = new GameObject("Scrollbar");
            scrollbarObj.transform.SetParent(scrollViewT, false);
            RectTransform scrollbarRect = scrollbarObj.AddComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(0, 0);
            scrollbarRect.anchorMax = new Vector2(0, 1);
            scrollbarRect.pivot = new Vector2(0, 1);
            scrollbarRect.sizeDelta = new Vector2(scrollbarWidth, 0);
            scrollbarRect.anchoredPosition = new Vector2(-3f, 0);

            Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(scrollbarObj.transform, false);
            RectTransform bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.anchoredPosition = Vector2.zero;
            Image bgImage = bg.AddComponent<Image>();
            bgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f); // Light grey
            scrollbar.targetGraphic = bgImage;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(bg.transform, false);
            RectTransform handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(scrollbarWidth, 20);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f); // Light grey
            scrollbar.handleRect = handleRect;

            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.horizontal = true;

            const float hScrollbarHeight = 8f;
            GameObject hScrollbarObj = new GameObject("HorizontalScrollbar");
            hScrollbarObj.transform.SetParent(scrollViewT, false);
            RectTransform hScrollbarRect = hScrollbarObj.AddComponent<RectTransform>();
            hScrollbarRect.anchorMin = new Vector2(0, 0);
            hScrollbarRect.anchorMax = new Vector2(1, 0);
            hScrollbarRect.pivot = new Vector2(0.5f, 0);
            hScrollbarRect.sizeDelta = new Vector2(0, hScrollbarHeight);
            hScrollbarRect.anchoredPosition = Vector2.zero;
            Scrollbar hScrollbar = hScrollbarObj.AddComponent<Scrollbar>();
            hScrollbar.direction = Scrollbar.Direction.LeftToRight;
            GameObject hBg = new GameObject("Background");
            hBg.transform.SetParent(hScrollbarObj.transform, false);
            RectTransform hBgRect = hBg.AddComponent<RectTransform>();
            hBgRect.anchorMin = Vector2.zero;
            hBgRect.anchorMax = Vector2.one;
            hBgRect.sizeDelta = Vector2.zero;
            hBgRect.anchoredPosition = Vector2.zero;
            Image hBgImage = hBg.AddComponent<Image>();
            hBgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            hScrollbar.targetGraphic = hBgImage;
            GameObject hHandle = new GameObject("Handle");
            hHandle.transform.SetParent(hBg.transform, false);
            RectTransform hHandleRect = hHandle.AddComponent<RectTransform>();
            hHandleRect.sizeDelta = new Vector2(8, hScrollbarHeight);
            Image hHandleImage = hHandle.AddComponent<Image>();
            hHandleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            hScrollbar.handleRect = hHandleRect;
            scrollRect.horizontalScrollbar = hScrollbar;

            RectTransform viewportRect = scrollRect.viewport;
            if (viewportRect != null)
            {
                viewportRect.offsetMin = new Vector2(scrollbarWidth, hScrollbarHeight);
                viewportRect.offsetMax = Vector2.zero;
            }
            Debug.Log("[AutoSetup] ✓ Vertical and horizontal scrollbars created and assigned to ScrollView.");
        }

        private GameObject CreateFileBrowserPanel(Transform parent)
        {
            float panelWidth = FlightPanelLayout.PanelWidth;
            float panelHeight = FlightPanelLayout.PanelHeight;

            GameObject panel = new GameObject("FileBrowserPanel");
            panel.transform.SetParent(parent, false);
            panel.transform.SetAsLastSibling();

            RectTransform panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);
            panelRect.anchoredPosition = Vector2.zero;

            LayoutElement layoutEl = panel.AddComponent<LayoutElement>();
            layoutEl.ignoreLayout = true;

            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = Color.white;
            panelImage.raycastTarget = false;

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panel.transform, false);
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(panelWidth - 6, FlightPanelLayout.TitleHeight);
            titleRect.anchoredPosition = new Vector2(0, -FlightPanelLayout.TitleHeight * 0.5f);

            TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "Select Flight Data File";
            titleText.fontSize = FlightPanelLayout.TitleFontSize;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.black;
            titleText.raycastTarget = false;

            return panel;
        }

        private float GetWristMenuHeight(Transform canvasTransform)
        {
            Transform record = FindInChildren(canvasTransform, "RecordButton");
            if (record == null) record = FindInChildren(canvasTransform, "StartButton");
            if (record != null && record.parent != null)
            {
                RectTransform parentRect = record.parent as RectTransform;
                if (parentRect != null && parentRect.rect.height > 0)
                    return parentRect.rect.height;
            }
            return 48f;
        }

        private void SetupFileBrowserComponents(GameObject panel, FlightDataFileBrowser browser)
        {
            float panelW = FlightPanelLayout.PanelWidth;
            float panelH = FlightPanelLayout.PanelHeight;
            float scale = panelH / 48f;

            // Create ScrollView using saved layout anchors
            GameObject scrollViewObj = CreateScrollView(panel.transform, scale);
            RectTransform scrollViewRect = scrollViewObj.GetComponent<RectTransform>();
            scrollViewRect.anchorMin = new Vector2(FlightPanelLayout.ScrollAnchorMinX, FlightPanelLayout.ScrollAnchorMinY);
            scrollViewRect.anchorMax = new Vector2(FlightPanelLayout.ScrollAnchorMaxX, FlightPanelLayout.ScrollAnchorMaxY);
            scrollViewRect.sizeDelta = Vector2.zero;
            scrollViewRect.anchoredPosition = Vector2.zero;

            ScrollRect scrollRect = scrollViewObj.GetComponent<ScrollRect>();
            Transform contentParent = scrollRect.content;

            GameObject buttonPrefab = CreateFileButtonPrefab(scale);

            GameObject statusObj = CreateStatusText(panel.transform, scale);
            TextMeshProUGUI statusText = statusObj.GetComponent<TextMeshProUGUI>();

            GameObject pathObj = CreatePathText(panel.transform, scale);
            TextMeshProUGUI pathText = pathObj.GetComponent<TextMeshProUGUI>();

            // Refresh and Close: saved layout sizes and positions
            Vector2 btnSize = new Vector2(FlightPanelLayout.ButtonWidth, FlightPanelLayout.ButtonHeight);
            GameObject refreshButton = CreateButton(panel.transform, "Refresh", new Vector2(FlightPanelLayout.RefreshAnchorX, FlightPanelLayout.ButtonsAnchorY), btnSize, scale, FlightPanelLayout.ButtonFontSize);
            GameObject closeButton = CreateButton(panel.transform, "Close", new Vector2(FlightPanelLayout.CloseAnchorX, FlightPanelLayout.ButtonsAnchorY), btnSize, scale, FlightPanelLayout.ButtonFontSize);
            refreshButton.SetActive(true);
            closeButton.SetActive(true);
            refreshButton.transform.SetSiblingIndex(panel.transform.childCount - 2);
            closeButton.transform.SetSiblingIndex(panel.transform.childCount - 1);
            Debug.Log("[AutoSetup] Created Refresh and Close buttons (children of FileBrowserPanel).");

            // Assign to browser component
            SetPrivateField(browser, "_fileListParent", contentParent);
            SetPrivateField(browser, "_fileButtonPrefab", buttonPrefab);
            SetPrivateField(browser, "_statusText", statusText);
            SetPrivateField(browser, "_currentPathText", pathText);
            SetPrivateField(browser, "_refreshButton", refreshButton.GetComponent<Button>());
            SetPrivateField(browser, "_closeButton", closeButton.GetComponent<Button>());
        }

        private GameObject CreateScrollView(Transform parent, float scale = 1f)
        {
            float scrollbarWidth = 4f * scale * 0.7f; // 30% thinner vertical scrollbar
            float hScrollbarHeight = 3f * scale;

            GameObject scrollView = new GameObject("ScrollView");
            scrollView.transform.SetParent(parent, false);

            RectTransform scrollRect = scrollView.AddComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.sizeDelta = Vector2.zero;
            scrollRect.anchoredPosition = Vector2.zero;

            Image scrollImage = scrollView.AddComponent<Image>();
            scrollImage.color = new Color(0.88f, 0.88f, 0.88f, 1f); // Light grey; raycastTarget=false so XR raycasts hit file buttons
            scrollImage.raycastTarget = false;

            ScrollRect scrollRectComponent = scrollView.AddComponent<ScrollRect>();
            scrollRectComponent.horizontal = true;
            scrollRectComponent.vertical = true;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollView.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.sizeDelta = Vector2.zero;
            viewportRect.anchoredPosition = Vector2.zero;

            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f); // Transparent so file rows visible; raycastTarget=false so XR/controller raycasts hit file rows
            viewportImage.raycastTarget = false;
            viewport.AddComponent<RectMask2D>();
            viewportImage.type = Image.Type.Simple;
            scrollRectComponent.viewport = viewportRect;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.sizeDelta = new Vector2(0, 0);
            contentRect.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup layoutGroup = content.AddComponent<VerticalLayoutGroup>();
            layoutGroup.spacing = FlightPanelLayout.ContentSpacing;
            layoutGroup.padding = new RectOffset(FlightPanelLayout.ContentPadding, FlightPanelLayout.ContentPadding, FlightPanelLayout.ContentPadding, FlightPanelLayout.ContentPadding);
            layoutGroup.childAlignment = TextAnchor.UpperLeft;
            layoutGroup.childControlHeight = false;
            layoutGroup.childControlWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childForceExpandWidth = true;

            ContentSizeFitter sizeFitter = content.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scrollRectComponent.content = contentRect;

            GameObject scrollbarObj = new GameObject("Scrollbar");
            scrollbarObj.transform.SetParent(scrollView.transform, false);
            RectTransform scrollbarRect = scrollbarObj.AddComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(0, 0);
            scrollbarRect.anchorMax = new Vector2(0, 1);
            scrollbarRect.pivot = new Vector2(0, 1);
            scrollbarRect.sizeDelta = new Vector2(scrollbarWidth, 0);
            scrollbarRect.anchoredPosition = Vector2.zero;

            Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(scrollbarObj.transform, false);
            RectTransform bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.anchoredPosition = Vector2.zero;
            Image bgImage = bg.AddComponent<Image>();
            bgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            scrollbar.targetGraphic = bgImage;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(bg.transform, false);
            RectTransform handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(scrollbarWidth, 5f * scale);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            scrollbar.handleRect = handleRect;

            scrollRectComponent.verticalScrollbar = scrollbar;

            GameObject hScrollbarObj = new GameObject("HorizontalScrollbar");
            hScrollbarObj.transform.SetParent(scrollView.transform, false);
            RectTransform hScrollbarRect = hScrollbarObj.AddComponent<RectTransform>();
            hScrollbarRect.anchorMin = new Vector2(0, 0);
            hScrollbarRect.anchorMax = new Vector2(1, 0);
            hScrollbarRect.pivot = new Vector2(0.5f, 0);
            hScrollbarRect.sizeDelta = new Vector2(0, hScrollbarHeight);
            hScrollbarRect.anchoredPosition = Vector2.zero;
            Scrollbar hScrollbar = hScrollbarObj.AddComponent<Scrollbar>();
            hScrollbar.direction = Scrollbar.Direction.LeftToRight;
            GameObject hBg = new GameObject("Background");
            hBg.transform.SetParent(hScrollbarObj.transform, false);
            RectTransform hBgRect = hBg.AddComponent<RectTransform>();
            hBgRect.anchorMin = Vector2.zero;
            hBgRect.anchorMax = Vector2.one;
            hBgRect.sizeDelta = Vector2.zero;
            hBgRect.anchoredPosition = Vector2.zero;
            Image hBgImage = hBg.AddComponent<Image>();
            hBgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            hScrollbar.targetGraphic = hBgImage;
            GameObject hHandle = new GameObject("Handle");
            hHandle.transform.SetParent(hBg.transform, false);
            RectTransform hHandleRect = hHandle.AddComponent<RectTransform>();
            hHandleRect.sizeDelta = new Vector2(6f * scale, hScrollbarHeight);
            Image hHandleImage = hHandle.AddComponent<Image>();
            hHandleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            hScrollbar.handleRect = hHandleRect;
            scrollRectComponent.horizontalScrollbar = hScrollbar;

            viewportRect.anchorMin = new Vector2(0, 0);
            viewportRect.anchorMax = new Vector2(1, 1);
            viewportRect.offsetMin = new Vector2(scrollbarWidth, hScrollbarHeight);
            viewportRect.offsetMax = Vector2.zero;

            return scrollView;
        }

        private GameObject CreateFileButtonPrefab(float scale = 1f)
        {
            float rowHeight = FlightPanelLayout.RowHeight;
            int fontSize = FlightPanelLayout.RowFontSize;

            GameObject button = new GameObject("FileButtonPrefab");
            button.SetActive(false);

            RectTransform buttonRect = button.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.sizeDelta = new Vector2(0f, rowHeight);
            LayoutElement layoutEl = button.AddComponent<LayoutElement>();
            layoutEl.preferredWidth = FlightPanelLayout.RowPreferredWidth;
            layoutEl.minWidth = 34f;
            layoutEl.flexibleWidth = 1f;
            layoutEl.preferredHeight = rowHeight;
            layoutEl.minHeight = rowHeight;

            Image buttonImage = button.AddComponent<Image>();
            buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);

            Button buttonComponent = button.AddComponent<Button>();
            ColorBlock colors = buttonComponent.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            buttonComponent.colors = colors;

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(button.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.offsetMin = new Vector2(4, 0);
            textRect.offsetMax = new Vector2(-4, 0);
            textRect.anchoredPosition = Vector2.zero;

            UnityEngine.UI.Text text = textObj.AddComponent<UnityEngine.UI.Text>();
            text.text = "File Name";
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = new Color(0.1f, 0.1f, 0.1f, 1f);
            text.raycastTarget = false;
            text.supportRichText = false;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shadow = textObj.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(1, 1);

            return button;
        }

        private GameObject CreateStatusText(Transform parent, float scale = 1f)
        {
            GameObject statusObj = new GameObject("StatusText");
            statusObj.transform.SetParent(parent, false);
            RectTransform statusRect = statusObj.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, FlightPanelLayout.StatusAnchorY);
            statusRect.anchorMax = new Vector2(0.5f, FlightPanelLayout.StatusAnchorY);
            statusRect.sizeDelta = new Vector2(FlightPanelLayout.StatusWidth, FlightPanelLayout.StatusHeight);
            statusRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI statusText = statusObj.AddComponent<TextMeshProUGUI>();
            statusText.text = "";
            statusText.fontSize = FlightPanelLayout.StatusFontSize;
            statusText.fontStyle = FontStyles.Bold;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.green;

            return statusObj;
        }

        private GameObject CreatePathText(Transform parent, float scale = 1f)
        {
            GameObject pathObj = new GameObject("PathText");
            pathObj.transform.SetParent(parent, false);
            RectTransform pathRect = pathObj.AddComponent<RectTransform>();
            pathRect.anchorMin = new Vector2(0.5f, FlightPanelLayout.PathAnchorY);
            pathRect.anchorMax = new Vector2(0.5f, FlightPanelLayout.PathAnchorY);
            pathRect.sizeDelta = new Vector2(FlightPanelLayout.PathWidth, FlightPanelLayout.PathHeight);
            pathRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI pathText = pathObj.AddComponent<TextMeshProUGUI>();
            pathText.text = "";
            pathText.fontSize = FlightPanelLayout.PathFontSize;
            pathText.alignment = TextAlignmentOptions.Center;
            pathText.color = new Color(0.7f, 0.7f, 0.7f, 1f);

            return pathObj;
        }

        private GameObject CreateButton(Transform parent, string label, Vector2 anchor, Vector2 size, float scale = 1f, int titleFontSize = 0)
        {
            float w = Mathf.Max(16f, size.x);
            float h = Mathf.Max(6f, size.y);
            GameObject buttonObj = new GameObject(label + "Button");
            buttonObj.transform.SetParent(parent, false);
            RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
            buttonRect.anchorMin = anchor;
            buttonRect.anchorMax = anchor;
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(w, h);
            buttonRect.anchoredPosition = Vector2.zero;

            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            buttonImage.raycastTarget = true;

            Button button = buttonObj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            button.colors = colors;

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.raycastTarget = false;
            int btnFontSize = titleFontSize > 0 ? Mathf.Max(2, Mathf.RoundToInt(titleFontSize * 0.8f)) : Mathf.Max(4, Mathf.RoundToInt(5 * scale));
            text.fontSize = btnFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.black;

            buttonObj.SetActive(true);
            return buttonObj;
        }

        private void ConnectEverything()
        {
            Debug.Log("[AutoSetup] Connecting all components...");
            Debug.Log("[AutoSetup] ✓ All components connected (file browser panel no longer used)");
        }

        /// <summary>Destroy any existing file browser panel so Load Flight Data only loads first file.</summary>
        private void DestroyFileBrowserIfPresent()
        {
            FlightDataFileBrowser browser = FindFirstObjectByType<FlightDataFileBrowser>();
            if (browser != null)
            {
                Debug.Log("[AutoSetup] Removing file browser panel (no longer used).");
                Object.DestroyImmediate(browser.gameObject);
                _fileBrowserPanel = null;
                _fileBrowser = null;
            }
        }

        private void SetPrivateField(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            
            var field = obj.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(obj, value);
            }
        }
    }
}
