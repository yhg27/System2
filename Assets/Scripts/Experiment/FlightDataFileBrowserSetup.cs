using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Experiment
{
    /// <summary>
    /// Helper script to automatically set up the file browser UI.
    /// Attach this to WristUICanvas and click "Setup File Browser" in Inspector.
    /// </summary>
    public class FlightDataFileBrowserSetup : MonoBehaviour
    {
        [Header("Setup")]
        [Tooltip("Click this button in Play mode to create the file browser UI")]
        [SerializeField] private bool _setupOnStart = false;

        [Header("UI References (Auto-created)")]
        [SerializeField] private GameObject _fileBrowserPanel;
        [SerializeField] private FlightDataFileBrowser _fileBrowser;
        [SerializeField] private LoadActualFlightButton _loadButton;

        private void Start()
        {
            if (_setupOnStart)
            {
                SetupFileBrowser();
            }
        }

        [ContextMenu("Setup File Browser UI")]
        public void SetupFileBrowser()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[FlightDataFileBrowserSetup] No Canvas component found! Attach this to WristUICanvas.");
                return;
            }

            // Check if already set up
            if (_fileBrowserPanel != null && _fileBrowserPanel.activeSelf)
            {
                Debug.LogWarning("[FlightDataFileBrowserSetup] File browser already exists!");
                return;
            }

            Debug.Log("[FlightDataFileBrowserSetup] Creating file browser UI...");

            // Create main panel
            _fileBrowserPanel = CreateFileBrowserPanel(canvas.transform);
            
            // Create file browser component
            _fileBrowser = _fileBrowserPanel.AddComponent<FlightDataFileBrowser>();
            
            // Setup all UI elements
            SetupFileBrowserComponents(_fileBrowserPanel, _fileBrowser);
            
            // Connect to load button
            ConnectToLoadButton();

            // Hide by default
            _fileBrowserPanel.SetActive(false);

            Debug.Log("[FlightDataFileBrowserSetup] File browser UI created successfully!");
        }

        private GameObject CreateFileBrowserPanel(Transform parent)
        {
            // Main panel
            GameObject panel = new GameObject("FileBrowserPanel");
            panel.transform.SetParent(parent, false);
            
            RectTransform panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 0);
            panelRect.anchorMax = new Vector2(1, 1);
            panelRect.sizeDelta = Vector2.zero;
            panelRect.anchoredPosition = Vector2.zero;

            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = Color.white;
            panelImage.raycastTarget = false; // So file list and buttons receive XR raycasts

            // Title
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panel.transform, false);
            
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0.9f);
            titleRect.anchorMax = new Vector2(0.5f, 0.9f);
            titleRect.sizeDelta = new Vector2(400, 40);
            titleRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "Select Flight Data File";
            titleText.fontSize = 24;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.black;

            return panel;
        }

        private void SetupFileBrowserComponents(GameObject panel, FlightDataFileBrowser browser)
        {
            // Create ScrollView
            GameObject scrollViewObj = CreateScrollView(panel.transform);
            RectTransform scrollViewRect = scrollViewObj.GetComponent<RectTransform>();
            scrollViewRect.anchorMin = new Vector2(0.1f, 0.2f);
            scrollViewRect.anchorMax = new Vector2(0.9f, 0.75f);
            scrollViewRect.sizeDelta = Vector2.zero;
            scrollViewRect.anchoredPosition = Vector2.zero;

            ScrollRect scrollRect = scrollViewObj.GetComponent<ScrollRect>();
            Transform contentParent = scrollRect.content;

            // Create file button prefab (simple button with text)
            GameObject buttonPrefab = CreateFileButtonPrefab();

            // Create status text
            GameObject statusObj = CreateStatusText(panel.transform);
            TextMeshProUGUI statusText = statusObj.GetComponent<TextMeshProUGUI>();

            // Create path display text
            GameObject pathObj = CreatePathText(panel.transform);
            TextMeshProUGUI pathText = pathObj.GetComponent<TextMeshProUGUI>();

            // Create buttons
            GameObject refreshButton = CreateButton(panel.transform, "Refresh", new Vector2(0.25f, 0.1f), new Vector2(120, 40));
            GameObject closeButton = CreateButton(panel.transform, "Close", new Vector2(0.75f, 0.1f), new Vector2(120, 40));

            // Assign to browser component using reflection (since fields are private)
            SetPrivateField(browser, "_fileListParent", contentParent);
            SetPrivateField(browser, "_fileButtonPrefab", buttonPrefab);
            SetPrivateField(browser, "_statusText", statusText);
            SetPrivateField(browser, "_currentPathText", pathText);
            SetPrivateField(browser, "_refreshButton", refreshButton.GetComponent<Button>());
            SetPrivateField(browser, "_closeButton", closeButton.GetComponent<Button>());
        }

        private GameObject CreateScrollView(Transform parent)
        {
            // ScrollView GameObject
            GameObject scrollView = new GameObject("ScrollView");
            scrollView.transform.SetParent(parent, false);
            
            RectTransform scrollRect = scrollView.AddComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.sizeDelta = Vector2.zero;
            scrollRect.anchoredPosition = Vector2.zero;

            Image scrollImage = scrollView.AddComponent<Image>();
            scrollImage.color = new Color(0.88f, 0.88f, 0.88f, 1f);
            scrollImage.raycastTarget = false; // So XR raycasts hit file buttons

            ScrollRect scrollRectComponent = scrollView.AddComponent<ScrollRect>();
            scrollRectComponent.horizontal = true;
            scrollRectComponent.vertical = true;

            // Viewport
            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollView.transform, false);
            
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.sizeDelta = Vector2.zero;
            viewportRect.anchoredPosition = Vector2.zero;

            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = new Color(0.88f, 0.88f, 0.88f, 1f);
            viewportImage.raycastTarget = false;
            viewportImage.type = Image.Type.Simple;
            viewport.AddComponent<RectMask2D>(); // Mask renders black on Quest/URP; RectMask2D does not

            scrollRectComponent.viewport = viewportRect;

            // Content
            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.sizeDelta = new Vector2(0, 0);
            contentRect.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup layoutGroup = content.AddComponent<VerticalLayoutGroup>();
            layoutGroup.spacing = 0.125f;
            layoutGroup.padding = new RectOffset(0, 0, 0, 0);
            layoutGroup.childAlignment = TextAnchor.UpperLeft;
            layoutGroup.childControlHeight = false;
            layoutGroup.childControlWidth = false;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childForceExpandWidth = false;

            ContentSizeFitter sizeFitter = content.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRectComponent.content = contentRect;

            // Vertical scrollbar on the left
            const float scrollbarWidth = 8f;
            const float hScrollbarHeight = 8f;
            GameObject scrollbarObj = CreateScrollbar(scrollView.transform, scrollbarWidth);
            scrollRectComponent.verticalScrollbar = scrollbarObj.GetComponent<Scrollbar>();
            // Horizontal scrollbar at bottom
            GameObject hScrollbarObj = CreateHorizontalScrollbar(scrollView.transform, hScrollbarHeight);
            scrollRectComponent.horizontalScrollbar = hScrollbarObj.GetComponent<Scrollbar>();
            viewportRect.offsetMin = new Vector2(scrollbarWidth, hScrollbarHeight);
            viewportRect.offsetMax = Vector2.zero;

            return scrollView;
        }

        private GameObject CreateHorizontalScrollbar(Transform parent, float height = 8f)
        {
            GameObject scrollbarObj = new GameObject("HorizontalScrollbar");
            scrollbarObj.transform.SetParent(parent, false);
            RectTransform scrollbarRect = scrollbarObj.AddComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(0, 0);
            scrollbarRect.anchorMax = new Vector2(1, 0);
            scrollbarRect.pivot = new Vector2(0.5f, 0);
            scrollbarRect.sizeDelta = new Vector2(0, height);
            scrollbarRect.anchoredPosition = Vector2.zero;
            Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.LeftToRight;
            GameObject background = new GameObject("Background");
            background.transform.SetParent(scrollbarObj.transform, false);
            RectTransform bgRect = background.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.anchoredPosition = Vector2.zero;
            Image bgImage = background.AddComponent<Image>();
            bgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            scrollbar.targetGraphic = bgImage;
            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(background.transform, false);
            RectTransform handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(20, height);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            scrollbar.handleRect = handleRect;
            return scrollbarObj;
        }

        private GameObject CreateScrollbar(Transform parent, float width = 8f)
        {
            GameObject scrollbarObj = new GameObject("Scrollbar");
            scrollbarObj.transform.SetParent(parent, false);

            RectTransform scrollbarRect = scrollbarObj.AddComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(0, 0);
            scrollbarRect.anchorMax = new Vector2(0, 1);
            scrollbarRect.pivot = new Vector2(0, 1);
            scrollbarRect.sizeDelta = new Vector2(width, 0);
            scrollbarRect.anchoredPosition = new Vector2(-3f, 0); // Nudge further left

            Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject background = new GameObject("Background");
            background.transform.SetParent(scrollbarObj.transform, false);
            RectTransform bgRect = background.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.anchoredPosition = Vector2.zero;
            Image bgImage = background.AddComponent<Image>();
            bgImage.color = new Color(0.75f, 0.75f, 0.75f, 1f); // Light grey
            scrollbar.targetGraphic = bgImage;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(background.transform, false);
            RectTransform handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(width, 20);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.75f, 0.75f, 0.75f, 1f); // Light grey
            scrollbar.handleRect = handleRect;

            return scrollbarObj;
        }

        private GameObject CreateFileButtonPrefab()
        {
            GameObject button = new GameObject("FileButtonPrefab");
            button.SetActive(false); // Prefab should be inactive

            RectTransform buttonRect = button.AddComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(0, 50);
            LayoutElement layoutEl = button.AddComponent<LayoutElement>();
            layoutEl.preferredWidth = 400f;
            layoutEl.minWidth = 100f;
            layoutEl.preferredHeight = 40f;
            layoutEl.minHeight = 36f;

            Image buttonImage = button.AddComponent<Image>();
            buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f); // Light grey so black text is visible

            Button buttonComponent = button.AddComponent<Button>();
            ColorBlock colors = buttonComponent.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            buttonComponent.colors = colors;

            // Text
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(button.transform, false);
            
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10, 2);
            textRect.offsetMax = new Vector2(-10, -2);
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "File Name";
            text.fontSize = 14;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = new Color(0f, 0f, 0f, 1f); // Black, full alpha
            text.margin = new Vector4(10, 0, 10, 0);
            text.overflowMode = TMPro.TextOverflowModes.Overflow;
            if (TMPro.TMP_Settings.defaultFontAsset != null)
                text.font = TMPro.TMP_Settings.defaultFontAsset;

            return button;
        }

        private GameObject CreateStatusText(Transform parent)
        {
            GameObject statusObj = new GameObject("StatusText");
            statusObj.transform.SetParent(parent, false);
            
            RectTransform statusRect = statusObj.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0.15f);
            statusRect.anchorMax = new Vector2(0.5f, 0.15f);
            statusRect.sizeDelta = new Vector2(400, 30);
            statusRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI statusText = statusObj.AddComponent<TextMeshProUGUI>();
            statusText.text = "";
            statusText.fontSize = 16;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.green;

            return statusObj;
        }

        private GameObject CreatePathText(Transform parent)
        {
            GameObject pathObj = new GameObject("PathText");
            pathObj.transform.SetParent(parent, false);
            
            RectTransform pathRect = pathObj.AddComponent<RectTransform>();
            pathRect.anchorMin = new Vector2(0.5f, 0.05f);
            pathRect.anchorMax = new Vector2(0.5f, 0.05f);
            pathRect.sizeDelta = new Vector2(600, 40);
            pathRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI pathText = pathObj.AddComponent<TextMeshProUGUI>();
            pathText.text = "";
            pathText.fontSize = 12;
            pathText.alignment = TextAlignmentOptions.Center;
            pathText.color = new Color(0.7f, 0.7f, 0.7f, 1f);

            return pathObj;
        }

        private GameObject CreateButton(Transform parent, string label, Vector2 anchor, Vector2 size)
        {
            GameObject buttonObj = new GameObject(label + "Button");
            buttonObj.transform.SetParent(parent, false);
            
            RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
            buttonRect.anchorMin = anchor;
            buttonRect.anchorMax = anchor;
            buttonRect.sizeDelta = size;
            buttonRect.anchoredPosition = Vector2.zero;

            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f); // Light grey (same as file row)

            Button button = buttonObj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            button.colors = colors;

            // Text
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);
            
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 18;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.black;

            return buttonObj;
        }

        private void ConnectToLoadButton()
        {
            // Find LoadActualFlightButton
            _loadButton = FindFirstObjectByType<LoadActualFlightButton>();
            
            if (_loadButton != null && _fileBrowser != null)
            {
                // Connect using reflection
                SetPrivateField(_loadButton, "_fileBrowser", _fileBrowser);
                SetPrivateField(_fileBrowser, "_visualizer", FindFirstObjectByType<FlightDataVisualizer>());
                SetPrivateField(_fileBrowser, "_loadButton", _loadButton);
                
                Debug.Log("[FlightDataFileBrowserSetup] Connected to LoadActualFlightButton");
            }
            else
            {
                Debug.LogWarning("[FlightDataFileBrowserSetup] LoadActualFlightButton not found. Create it manually and assign File Browser reference.");
            }
        }

        private void SetPrivateField(object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(obj, value);
            }
            else
            {
                Debug.LogWarning($"[FlightDataFileBrowserSetup] Field '{fieldName}' not found in {obj.GetType().Name}");
            }
        }
    }
}
