using UnityEngine;
using UnityEngine.UI;

namespace Points
{
	/// <summary>
	/// Updates the wrist mode UI so the active state matches the current placement/path mode.
	/// Also changes the color of the active mode indicator (dark green for path mode).
	/// </summary>
	public class ModeIndicatorUI : MonoBehaviour
	{
		[SerializeField] private FlightPathManager _pathManager;

		[Header("Point Mode Visuals")]
		[SerializeField] private GameObject _pointActiveRoot;
		[SerializeField] private GameObject _pointInactiveRoot;

		[Header("Path Mode Visuals")]
		[SerializeField] private GameObject _pathActiveRoot;
		[SerializeField] private GameObject _pathInactiveRoot;

		[Header("Color Settings")]
		[SerializeField] private Color _pathModeActiveColor = new Color(0f, 0.4f, 0f, 1f); // Dark green background
		[SerializeField] private Color _pointModeActiveColor = new Color(0.3f, 0.3f, 0.3f, 1f); // Dark grey background
		[SerializeField] private Color _pathModeTextColor = Color.black; // Black text when path mode is active
		[SerializeField] private Color _pointModeTextColor = Color.black; // Black text when point mode is active - NEW FIELD

		private void Awake()
		{
			if (_pathManager == null)
			{
				_pathManager = UnityEngine.Object.FindFirstObjectByType<FlightPathManager>();
			}
		}

		private void OnEnable()
		{
			if (_pathManager != null)
			{
				_pathManager.OnPathModeChanged += HandlePathModeChanged;
				UpdateVisuals(_pathManager.PathModeEnabled);
			}
			else
			{
				UpdateVisuals(false);
			}
		}

		private void OnDisable()
		{
			if (_pathManager != null)
			{
				_pathManager.OnPathModeChanged -= HandlePathModeChanged;
			}
		}

		private void HandlePathModeChanged(bool pathModeEnabled)
		{
			UpdateVisuals(pathModeEnabled);
		}

		private void UpdateVisuals(bool pathModeEnabled)
		{
			// Show/hide GameObjects
			if (_pointActiveRoot != null) _pointActiveRoot.SetActive(!pathModeEnabled);
			if (_pointInactiveRoot != null) _pointInactiveRoot.SetActive(pathModeEnabled);

			if (_pathActiveRoot != null) _pathActiveRoot.SetActive(pathModeEnabled);
			if (_pathInactiveRoot != null) _pathInactiveRoot.SetActive(!pathModeEnabled);

			// Update colors based on active mode
			if (pathModeEnabled)
			{
				// Path mode is active - change path indicator background to dark green, text to black
				SetColorRecursive(_pathActiveRoot, _pathModeActiveColor, _pathModeTextColor);
				// Point mode is inactive - use default colors (no special text color needed)
				SetColorRecursive(_pointActiveRoot, _pointModeActiveColor);
			}
			else
			{
				// Point mode is active - change point indicator background to dark grey, text to black
				SetColorRecursive(_pointActiveRoot, _pointModeActiveColor, _pointModeTextColor);
				// Path mode is inactive - use default colors (no special text color needed)
				SetColorRecursive(_pathActiveRoot, _pathModeActiveColor);
			}
		}

		private void SetColorRecursive(GameObject root, Color color)
		{
			SetColorRecursive(root, color, color); // Default: use same color for background and text
		}

		private void SetColorRecursive(GameObject root, Color backgroundColor, Color textColor)
		{
			if (root == null) return;

			// Update Image components (UI) - use background color
			Image[] images = root.GetComponentsInChildren<Image>();
			foreach (Image img in images)
			{
				img.color = backgroundColor;
			}

			// Update Text/TextMeshProUGUI components - use text color
			TMPro.TextMeshProUGUI[] textMeshPros = root.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
			foreach (TMPro.TextMeshProUGUI text in textMeshPros)
			{
				text.color = textColor;
			}

			// Update Renderer components (3D objects) - use background color
			Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in renderers)
			{
				foreach (Material mat in renderer.materials)
				{
					if (mat != null)
					{
						if (mat.HasProperty("_Color"))
						{
							mat.color = backgroundColor;
						}
						if (mat.HasProperty("_BaseColor"))
						{
							mat.SetColor("_BaseColor", backgroundColor);
						}
					}
				}
			}
		}
	}
}

