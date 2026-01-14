using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI
{
    /// <summary>
    /// Helper script to visualize and adjust wrist menu button positions.
    /// Attach this to WristUICanvas to see all child UI elements in the Scene view.
    /// 
    /// Usage:
    /// 1. Select WristUICanvas in Hierarchy
    /// 2. In Scene view, switch to 2D mode (2D button in toolbar)
    /// 3. Use the RectTransform tool (T key) to drag buttons around
    /// 4. This script draws gizmos to help visualize button positions
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class WristMenuLayoutHelper : MonoBehaviour
    {
        [Header("Visualization")]
        [SerializeField] private bool _showGizmos = true;
        [SerializeField] private Color _buttonGizmoColor = new Color(0f, 1f, 0f, 0.3f);
        [SerializeField] private Color _textGizmoColor = new Color(1f, 1f, 0f, 0.2f);

        private Canvas _canvas;

        private void OnDrawGizmos()
        {
            if (!_showGizmos) return;

            _canvas = GetComponent<Canvas>();
            if (_canvas == null) return;

            // Draw gizmos for all child UI elements
            DrawChildGizmos(transform);
        }

        private void DrawChildGizmos(Transform parent)
        {
            foreach (Transform child in parent)
            {
                RectTransform rect = child.GetComponent<RectTransform>();
                if (rect != null)
                {
                    // Draw button/UI element bounds
                    Vector3[] corners = new Vector3[4];
                    rect.GetWorldCorners(corners);

                    // Determine color based on component type
                    Color gizmoColor = _buttonGizmoColor;
                    if (child.GetComponent<TextMeshProUGUI>() != null || 
                        child.GetComponent<UnityEngine.UI.Text>() != null)
                    {
                        gizmoColor = _textGizmoColor;
                    }

                    Gizmos.color = gizmoColor;
                    Gizmos.DrawLine(corners[0], corners[1]); // Bottom-left to top-left
                    Gizmos.DrawLine(corners[1], corners[2]); // Top-left to top-right
                    Gizmos.DrawLine(corners[2], corners[3]); // Top-right to bottom-right
                    Gizmos.DrawLine(corners[3], corners[0]); // Bottom-right to bottom-left

                    // Draw diagonal for better visibility
                    Gizmos.DrawLine(corners[0], corners[2]);
                    Gizmos.DrawLine(corners[1], corners[3]);
                }

                // Recursively draw children
                if (child.childCount > 0)
                {
                    DrawChildGizmos(child);
                }
            }
        }

        /// <summary>
        /// Aligns the left edge of StartButton with the left edge of DroneControlMenuTag.
        /// Call this from the Inspector context menu or Unity Editor script.
        /// </summary>
        [ContextMenu("Align Start Button with DroneControlMenuTag")]
        public void AlignStartButtonWithMenuTag()
        {
            Transform startButton = transform.Find("StartButton");
            Transform menuTag = transform.Find("DroneControlMenuTag");

            if (startButton == null)
            {
                Debug.LogError("StartButton not found as child of WristUICanvas!");
                return;
            }

            if (menuTag == null)
            {
                Debug.LogError("DroneControlMenuTag not found as child of WristUICanvas!");
                return;
            }

            RectTransform startRect = startButton.GetComponent<RectTransform>();
            RectTransform tagRect = menuTag.GetComponent<RectTransform>();

            if (startRect == null || tagRect == null)
            {
                Debug.LogError("RectTransform components not found!");
                return;
            }

            // Get world positions of left edges
            Vector3[] startCorners = new Vector3[4];
            Vector3[] tagCorners = new Vector3[4];
            startRect.GetWorldCorners(startCorners);
            tagRect.GetWorldCorners(tagCorners);

            // Calculate the difference in world space
            float leftEdgeDifference = tagCorners[0].x - startCorners[0].x; // Bottom-left corner X

            // Convert to local space difference
            Vector3 localDifference = startRect.InverseTransformVector(
                startRect.TransformVector(Vector3.right) * leftEdgeDifference
            );

            // Adjust anchored position
            Vector2 currentPos = startRect.anchoredPosition;
            startRect.anchoredPosition = new Vector2(currentPos.x + leftEdgeDifference, currentPos.y);

            Debug.Log($"Aligned StartButton left edge with DroneControlMenuTag. New position: {startRect.anchoredPosition}");
        }

        /// <summary>
        /// Positions Start and Submit buttons next to each other, aligned with DroneControlMenuTag.
        /// </summary>
        [ContextMenu("Layout Start and Submit Buttons")]
        public void LayoutButtons()
        {
            Transform startButton = transform.Find("StartButton");
            Transform submitButton = transform.Find("SubmitButton");
            Transform menuTag = transform.Find("DroneControlMenuTag");

            if (startButton == null || submitButton == null)
            {
                Debug.LogError("StartButton or SubmitButton not found!");
                return;
            }

            RectTransform startRect = startButton.GetComponent<RectTransform>();
            RectTransform submitRect = submitButton.GetComponent<RectTransform>();

            // Get DroneControlMenuTag left edge position
            float tagLeftEdge = 0f;
            if (menuTag != null)
            {
                RectTransform tagRect = menuTag.GetComponent<RectTransform>();
                if (tagRect != null)
                {
                    Vector3[] tagCorners = new Vector3[4];
                    tagRect.GetWorldCorners(tagCorners);
                    // Convert to local space relative to canvas
                    tagLeftEdge = tagRect.anchoredPosition.x - (tagRect.sizeDelta.x * (1f - tagRect.pivot.x));
                }
            }

            // Set StartButton: anchor bottom-left, align left edge with menu tag
            startRect.anchorMin = new Vector2(0f, 0f);
            startRect.anchorMax = new Vector2(0f, 0f);
            startRect.pivot = new Vector2(0f, 0f); // Pivot at bottom-left for easier alignment
            startRect.anchoredPosition = new Vector2(tagLeftEdge, 2.5f);
            startRect.sizeDelta = new Vector2(100f, 35f);

            // Set SubmitButton: position next to StartButton
            submitRect.anchorMin = new Vector2(0f, 0f);
            submitRect.anchorMax = new Vector2(0f, 0f);
            submitRect.pivot = new Vector2(0f, 0f); // Pivot at bottom-left
            float buttonSpacing = 5f; // Small gap between buttons
            submitRect.anchoredPosition = new Vector2(tagLeftEdge + startRect.sizeDelta.x + buttonSpacing, 2.5f);
            submitRect.sizeDelta = new Vector2(100f, 35f);

            Debug.Log($"Layout complete! StartButton at {startRect.anchoredPosition}, SubmitButton at {submitRect.anchoredPosition}");
        }
    }
}
