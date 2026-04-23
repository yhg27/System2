using UnityEngine;
using UnityEditor;

/// <summary>
/// Creates a white floor plane (player can stand on), bright background, and 3 dark grey boxes on Environment layer.
/// Positions and sizes are stored so re-running after deleting objects recreates the same layout.
/// Menu: Scene Setup → Create White Floor and Environment Boxes
/// Menu: Scene Setup → Apply Saved Layout to Player Spawn and Start/End
/// </summary>
public static class SceneSetupWhiteFloorAndBoxes
{
    private const string EnvironmentLayerName = "Environment";
    private const string FloorName = "WhiteFloor";
    private const string BoxesParentName = "EnvironmentBoxes";

    #region Saved layout (positions and sizes from current scene – delete and re-run setup to restore)

    private static readonly Vector3 FloorPosition = new Vector3(0f, 0f, 0f);
    private static readonly Quaternion FloorRotation = Quaternion.identity;
    private static readonly Vector3 FloorScale = new Vector3(2f, 1f, 2f); // 20x20 units

    private static readonly Vector3[] BoxPositions = new Vector3[]
    {
        new Vector3(3f, 0.5f, 2f),
        new Vector3(-2f, 0.5f, -1f),
        new Vector3(1f, 0.5f, -3f)
    };
    private static readonly Vector3 BoxScale = new Vector3(1f, 1f, 1f);

    private static readonly Vector3 PlayerSpawnPosition = new Vector3(7.13f, -3.73f, 6.7f);
    private static readonly Vector3 PlayerSpawnEuler = new Vector3(0f, 349.414f, 180f);
    private static readonly Vector3 PlayerSpawnScale = Vector3.one;

    private static readonly Vector3 StartPointPosition = new Vector3(7.19f, -3.74f, 5.67f);
    private static readonly Vector3 StartPointEuler = new Vector3(0f, 90f, 0f);
    private static readonly Vector3 StartPointScale = new Vector3(0.2f, 0.2f, 0.2f);

    private static readonly Vector3 EndPointPosition = new Vector3(-3.11f, 0.04f, -3.59f);
    private static readonly Vector3 EndPointEuler = new Vector3(0f, 0f, 0f);
    private static readonly Vector3 EndPointScale = new Vector3(0.2f, 0.2f, 0.2f);

    #endregion

    [MenuItem("Scene Setup/Create White Floor and Environment Boxes")]
    public static void CreateWhiteFloorAndBoxes()
    {
        int environmentLayer = LayerMask.NameToLayer(EnvironmentLayerName);
        if (environmentLayer < 0)
        {
            Debug.LogError("[SceneSetup] Layer 'Environment' not found. Add it in Edit → Project Settings → Tags and Layers.");
            return;
        }

        // 1. White floor plane (saved position/size)
        GameObject existingFloor = GameObject.Find(FloorName);
        if (existingFloor != null)
        {
            ApplyTransform(existingFloor.transform, FloorPosition, FloorRotation, FloorScale);
            Debug.Log("[SceneSetup] White floor already exists; applied saved layout.");
        }
        else
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = FloorName;
            plane.transform.position = FloorPosition;
            plane.transform.rotation = FloorRotation;
            plane.transform.localScale = FloorScale;
            var floorRenderer = plane.GetComponent<Renderer>();
            if (floorRenderer != null)
                floorRenderer.material.color = Color.white;
            Undo.RegisterCreatedObjectUndo(plane, "Create White Floor");
            Debug.Log("[SceneSetup] Created white floor plane (saved layout).");
        }

        // 2. Bright background (camera solid color + ambient)
        Camera cam = Object.FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.53f, 0.81f, 0.98f, 1f); // light/sky blue
            Debug.Log("[SceneSetup] Set camera to bright sky blue background.");
        }
        RenderSettings.ambientLight = new Color(0.6f, 0.8f, 0.95f); // light blue tint
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        // 3. Parent for boxes
        Transform boxesParent = null;
        GameObject parentGo = GameObject.Find(BoxesParentName);
        if (parentGo != null)
            boxesParent = parentGo.transform;
        else
        {
            parentGo = new GameObject(BoxesParentName);
            boxesParent = parentGo.transform;
            Undo.RegisterCreatedObjectUndo(parentGo, "Create Environment Boxes Parent");
        }

        // 4. Create 3 boxes (saved positions/sizes)

        for (int i = 0; i < 3; i++)
        {
            string boxName = $"EnvironmentBox_{i + 1}";
            Transform existing = boxesParent.Find(boxName);
            if (existing != null)
            {
                ApplyTransform(existing, BoxPositions[i], Quaternion.identity, BoxScale);
                continue;
            }

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = boxName;
            cube.transform.SetParent(boxesParent);
            cube.transform.position = BoxPositions[i];
            cube.transform.localScale = BoxScale;
            cube.layer = environmentLayer;

            var boxCollider = cube.GetComponent<BoxCollider>();
            if (boxCollider == null)
                cube.AddComponent<BoxCollider>();

            // Use the cube's default material and set dark grey (avoids pink/missing shader)
            var boxRenderer = cube.GetComponent<Renderer>();
            if (boxRenderer != null)
                boxRenderer.material.color = new Color(0.25f, 0.25f, 0.28f, 1f);

            Undo.RegisterCreatedObjectUndo(cube, "Create Environment Box");
        }

        Debug.Log("[SceneSetup] Created 3 dark grey boxes on Environment layer with BoxColliders (saved layout).");
        EditorUtility.DisplayDialog("Scene Setup", "Created:\n• White floor plane (saved position/size)\n• Bright camera background\n• 3 dark grey boxes (saved positions/sizes)", "OK");
    }

    [MenuItem("Scene Setup/Apply Saved Layout to Player Spawn and Start/End")]
    public static void ApplySavedLayoutToSpawnAndEndpoints()
    {
        int applied = 0;
        GameObject go = GameObject.Find("PlayerSpawn");
        if (go != null)
        {
            ApplyTransform(go.transform, PlayerSpawnPosition, Quaternion.Euler(PlayerSpawnEuler), PlayerSpawnScale);
            applied++;
        }
        go = GameObject.Find("StartPoint");
        if (go != null)
        {
            ApplyTransform(go.transform, StartPointPosition, Quaternion.Euler(StartPointEuler), StartPointScale);
            applied++;
        }
        go = GameObject.Find("EndPoint");
        if (go != null)
        {
            ApplyTransform(go.transform, EndPointPosition, Quaternion.Euler(EndPointEuler), EndPointScale);
            applied++;
        }
        Debug.Log($"[SceneSetup] Applied saved layout to {applied} object(s) (PlayerSpawn, StartPoint, EndPoint).");
        EditorUtility.DisplayDialog("Scene Setup", $"Applied saved positions/sizes to {applied} object(s):\n• PlayerSpawn\n• StartPoint\n• EndPoint", "OK");
    }

    private static void ApplyTransform(Transform t, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        t.position = position;
        t.rotation = rotation;
        t.localScale = scale;
    }
}
