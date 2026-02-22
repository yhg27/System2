using UnityEngine;

namespace UI
{
    /// <summary>
    /// Keeps the wrist UI canvas visible and following the left controller.
    /// In XR, the "Left Controller" GameObject is often disabled when the controller isn't tracked,
    /// which hides any child (including WristUICanvas). This script reparents the canvas to a
    /// persistent object and updates its position each frame so it always shows on the wrist.
    /// </summary>
    public class WristCanvasControllerFollower : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The wrist menu canvas. If empty, finds by name 'WristUICanvas'.")]
        [SerializeField] private Canvas _wristCanvas;

        [Tooltip("Transform to follow (e.g. Left Controller). If empty, tries to find 'Left Controller' in scene.")]
        [SerializeField] private Transform _followTarget;

        [Tooltip("Parent to reparent the canvas to so it stays active when the controller is disabled. If empty, uses XR Origin or this transform.")]
        [SerializeField] private Transform _persistentParent;

        [Header("Positioning")]
        [Tooltip("Local offset from the controller (e.g. in front of wrist).")]
        [SerializeField] private Vector3 _localOffset = new Vector3(0f, 0f, 0.05f);

        [Tooltip("If true, reparent canvas to persistent parent on Start so it is not disabled with the controller.")]
        [SerializeField] private bool _reparentToPersistentOnStart = true;

        private void Start()
        {
            if (_wristCanvas == null)
            {
                GameObject go = GameObject.Find("WristUICanvas");
                if (go != null) _wristCanvas = go.GetComponent<Canvas>();
            }

            if (_followTarget == null)
            {
                GameObject left = GameObject.Find("Left Controller");
                if (left != null) _followTarget = left.transform;
            }

            if (_persistentParent == null)
            {
                var origin = UnityEngine.Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin != null) _persistentParent = origin.transform;
                if (_persistentParent == null) _persistentParent = transform;
            }

            if (_wristCanvas == null)
            {
                Debug.LogWarning("[WristCanvasControllerFollower] WristUICanvas not found. Assign it in the Inspector or ensure a Canvas is named 'WristUICanvas'.");
                return;
            }

            if (_followTarget == null)
            {
                Debug.LogWarning("[WristCanvasControllerFollower] Left Controller not found. Assign Follow Target in the Inspector or ensure a GameObject is named 'Left Controller'.");
                return;
            }

            if (_reparentToPersistentOnStart && _persistentParent != null)
            {
                Transform canvasTransform = _wristCanvas.transform;
                if (canvasTransform.parent != _persistentParent)
                {
                    canvasTransform.SetParent(_persistentParent, true);
                    Debug.Log("[WristCanvasControllerFollower] Reparented WristUICanvas to persistent parent so it stays visible when the controller is disabled.");
                }
            }

            _wristCanvas.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_wristCanvas == null || _followTarget == null) return;

            Transform t = _wristCanvas.transform;
            t.position = _followTarget.TransformPoint(_localOffset);
            t.rotation = _followTarget.rotation;
        }
    }
}
