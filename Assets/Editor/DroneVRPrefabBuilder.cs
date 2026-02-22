using UnityEngine;
using UnityEditor;

/// <summary>
/// Builds the Drone_VR prefab from the Drone_VR.obj model so it displays correctly
/// in the scene (materials and scale). Run once via menu, then assign the prefab
/// to DronePathFollower's Drone Prefab field.
/// </summary>
public static class DroneVRPrefabBuilder
{
    private const string ModelPath = "Assets/Drone_VR/Drone_VR.obj";
    private const string PrefabPath = "Assets/Drone_VR/Drone_VR.prefab";

    [MenuItem("Tools/Drone VR/Create Drone_VR Prefab")]
    public static void CreateDroneVRPrefab()
    {
        // Ensure model is imported with current settings (scale, materials)
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError($"DroneVRPrefabBuilder: Could not load model at {ModelPath}. Check that Drone_VR.obj exists.");
            return;
        }

        GameObject modelInstance = Object.Instantiate(modelAsset);
        modelInstance.name = "Drone_VR";

        // Ensure model is active and visible
        modelInstance.SetActive(true);
        foreach (Transform t in modelInstance.GetComponentsInChildren<Transform>(true))
            t.gameObject.SetActive(true);

        modelInstance.transform.localScale = Vector3.one;

        // Dummy parent (DroneRig): we move/rotate this so the center stays on the path; the model is a child.
        GameObject rig = new GameObject("DroneRig");
        rig.transform.SetParent(null, false);
        rig.transform.localPosition = Vector3.zero;
        rig.transform.localRotation = Quaternion.identity;
        rig.transform.localScale = Vector3.one;

        modelInstance.transform.SetParent(rig.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;
        modelInstance.transform.localRotation = Quaternion.identity;
        modelInstance.transform.localScale = Vector3.one;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rig, PrefabPath);
        Object.DestroyImmediate(rig);

        if (prefab != null)
        {
            Debug.Log($"DroneVRPrefabBuilder: Created prefab at {PrefabPath} (hierarchy: DroneRig > Drone_VR). Assign it to DronePathFollower's Drone Prefab field.");
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }
        else
        {
            Debug.LogError("DroneVRPrefabBuilder: Failed to save prefab.");
        }
    }
}
