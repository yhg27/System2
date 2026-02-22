using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using Experiment;

/// <summary>
/// Editor script to easily set up flight visualization system.
/// Access via: Menu → Flight Visualization → Setup Everything
/// </summary>
public class AutoSetupFlightVisualizationEditor : EditorWindow
{
    [MenuItem("Flight Visualization/Setup Everything Automatically")]
    public static void SetupEverything()
    {
        // Check if already exists
        Experiment.AutoSetupFlightVisualization existing = Object.FindFirstObjectByType<Experiment.AutoSetupFlightVisualization>();
        if (existing != null)
        {
            Debug.Log("[AutoSetup] Found existing AutoSetupFlightVisualization, running setup...");
            existing.SetupEverything();
            return;
        }

        // Create new GameObject with setup script
        GameObject setupObj = new GameObject("AutoSetup");
        Experiment.AutoSetupFlightVisualization setup = setupObj.AddComponent<Experiment.AutoSetupFlightVisualization>();
        
        Debug.Log("[AutoSetup] Created AutoSetupFlightVisualization GameObject");
        Debug.Log("[AutoSetup] Running setup...");
        
        // Run setup
        setup.SetupEverything();
        
        // Select the created object
        Selection.activeGameObject = setupObj;
        
        Debug.Log("[AutoSetup] Setup complete! Check Console for details.");
        EditorUtility.DisplayDialog("Setup Complete", 
            "Flight visualization system has been set up automatically!\n\n" +
            "Check the Console for details.\n\n" +
            "Created:\n" +
            "- FlightDataVisualizer\n" +
            "- Load Flight Data Button\n" +
            "- File Browser UI\n\n" +
            "Everything is connected and ready to use!", 
            "OK");
    }

    [MenuItem("Flight Visualization/Setup (Add to Selected Object)")]
    public static void SetupOnSelected()
    {
        if (Selection.activeGameObject == null)
        {
            EditorUtility.DisplayDialog("No Selection", 
                "Please select a GameObject in the Hierarchy first, then run this command.", 
                "OK");
            return;
        }

        // Check if already has component
        Experiment.AutoSetupFlightVisualization existing = Selection.activeGameObject.GetComponent<Experiment.AutoSetupFlightVisualization>();
        if (existing != null)
        {
            Debug.Log("[AutoSetup] Component already exists, running setup...");
            existing.SetupEverything();
            return;
        }

        // Add component
        Experiment.AutoSetupFlightVisualization setup = Selection.activeGameObject.AddComponent<Experiment.AutoSetupFlightVisualization>();
        setup.SetupEverything();
        
        Debug.Log($"[AutoSetup] Added AutoSetupFlightVisualization to {Selection.activeGameObject.name}");
        Debug.Log("[AutoSetup] Setup complete! Check Console for details.");
        
        EditorUtility.DisplayDialog("Setup Complete", 
            $"Flight visualization system has been set up on {Selection.activeGameObject.name}!\n\n" +
            "Check the Console for details.", 
            "OK");
    }

    [MenuItem("Flight Visualization/Reposition Load Flight Data Button (Match Record Button)")]
    public static void RepositionLoadButtonMatchRecord()
    {
        GameObject wrist = GameObject.Find("WristUICanvas");
        if (wrist == null)
        {
            EditorUtility.DisplayDialog("Not Found", "WristUICanvas not found in scene.", "OK");
            return;
        }

        Transform loadBtn = wrist.transform.Find("LoadFlightDataButton");
        Transform recordBtn = wrist.transform.Find("RecordButton");
        if (loadBtn == null || recordBtn == null)
        {
            EditorUtility.DisplayDialog("Not Found", "LoadFlightDataButton or RecordButton not found under WristUICanvas.", "OK");
            return;
        }

        RectTransform loadRect = loadBtn.GetComponent<RectTransform>();
        RectTransform recordRect = recordBtn.GetComponent<RectTransform>();
        if (loadRect == null || recordRect == null)
        {
            EditorUtility.DisplayDialog("Error", "Missing RectTransform on button.", "OK");
            return;
        }

        Undo.RecordObject(loadRect, "Reposition Load Flight Data Button");
        loadRect.anchorMin = recordRect.anchorMin;
        loadRect.anchorMax = recordRect.anchorMax;
        loadRect.pivot = recordRect.pivot;
        loadRect.anchoredPosition = recordRect.anchoredPosition;
        loadRect.sizeDelta = recordRect.sizeDelta;

        Debug.Log("[AutoSetup] Load Flight Data button set to exact position and size of RecordButton");
        EditorUtility.DisplayDialog("Done", "Load Flight Data button now has the exact position and size of the Record waypoint button.", "OK");
    }

    [MenuItem("Flight Visualization/Add Refresh and Close to File Browser")]
    public static void AddRefreshAndCloseToFileBrowser()
    {
        var browser = Object.FindFirstObjectByType<Experiment.FlightDataFileBrowser>();
        if (browser == null)
        {
            EditorUtility.DisplayDialog("Not Found", "No FlightDataFileBrowser in scene. Run 'Setup Everything Automatically' first.", "OK");
            return;
        }

        Transform panel = browser.transform;
        Transform refreshT = panel.Find("RefreshButton");
        Transform closeT = panel.Find("CloseButton");

        bool needRefresh = refreshT == null;
        bool needClose = closeT == null;
        if (!needRefresh && !needClose)
        {
            EditorUtility.DisplayDialog("Already Present", "Refresh and Close buttons already exist on FileBrowserPanel.", "OK");
            return;
        }

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        float panelW = panelRect != null && panelRect.rect.width > 0 ? panelRect.rect.width : 64f;
        float panelH = panelRect != null && panelRect.rect.height > 0 ? panelRect.rect.height : 48f;
        if (panelW < 1f) panelW = 64f;
        if (panelH < 1f) panelH = 48f;
        float scale = panelH / 48f;
        Vector2 btnSize = new Vector2(Experiment.FlightPanelLayout.ButtonWidth, Experiment.FlightPanelLayout.ButtonHeight);

        if (needRefresh)
        {
            GameObject go = AddButtonToPanel(panel, "Refresh", new Vector2(Experiment.FlightPanelLayout.RefreshAnchorX, Experiment.FlightPanelLayout.ButtonsAnchorY), btnSize, scale);
            Undo.RegisterCreatedObjectUndo(go, "Add Refresh Button");
            Debug.Log("[AutoSetup] Created RefreshButton on FileBrowserPanel.");
        }
        if (needClose)
        {
            GameObject go = AddButtonToPanel(panel, "Close", new Vector2(Experiment.FlightPanelLayout.CloseAnchorX, Experiment.FlightPanelLayout.ButtonsAnchorY), btnSize, scale);
            Undo.RegisterCreatedObjectUndo(go, "Add Close Button");
            Debug.Log("[AutoSetup] Created CloseButton on FileBrowserPanel.");
        }

        EditorUtility.SetDirty(panel.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Done", (needRefresh ? "Refresh" : "") + (needRefresh && needClose ? " and " : "") + (needClose ? "Close" : "") + " button(s) added.\n\nSave the scene (Ctrl+S) to keep changes.", "OK");
    }

    private static GameObject AddButtonToPanel(Transform parent, string label, Vector2 anchor, Vector2 size, float scale)
    {
        GameObject buttonObj = new GameObject(label + "Button");
        Undo.RegisterCreatedObjectUndo(buttonObj, "Add Button");
        buttonObj.transform.SetParent(parent, false);
        RectTransform rt = buttonObj.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;

        Image img = buttonObj.AddComponent<Image>();
        img.color = new Color(0.92f, 0.92f, 0.92f, 1f);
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
        var tmp = textObj.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = Experiment.FlightPanelLayout.ButtonFontSize;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = Color.black;

        buttonObj.SetActive(true);
        return buttonObj;
    }
}
