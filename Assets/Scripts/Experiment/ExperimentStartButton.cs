using UnityEngine;
using UnityEngine.UI;

namespace Experiment
{
    /// <summary>
    /// Component for the Start button that begins trial data tracking.
    /// Attach this to your wrist menu's Start button GameObject.
    /// Place this button to the left of the Submit button.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ExperimentStartButton : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private StartConfirmationPopup _confirmationPopup;

        private Button _button;
        private bool _trialStarted = false;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(OnStartClicked);
            }
        }

        private void OnStartClicked()
        {
            var experimentManager = ExperimentDataManager.Instance;
            if (experimentManager == null)
            {
                Debug.LogError("[ExperimentStartButton] ExperimentDataManager not found in scene!");
                return;
            }

            // Check if trial is already started
            if (_trialStarted)
            {
                Debug.LogWarning("[ExperimentStartButton] Trial already started!");
                return;
            }

            // Start trial data tracking
            experimentManager.StartTrial();
            _trialStarted = true;

            // Show confirmation popup
            if (_confirmationPopup != null)
            {
                _confirmationPopup.Show();
            }

            // Optionally disable the button after starting (prevents multiple starts)
            if (_button != null)
            {
                _button.interactable = false;
            }

            Debug.Log("[ExperimentStartButton] ========================================");
            Debug.Log("[ExperimentStartButton] TRIAL STARTED SUCCESSFULLY!");
            Debug.Log($"[ExperimentStartButton] ExperimentDataManager.StartTrial() was called.");
            Debug.Log("[ExperimentStartButton] You can now place waypoints and collect data.");
            Debug.Log("[ExperimentStartButton] Remember to click SUBMIT when finished.");
            Debug.Log("[ExperimentStartButton] ========================================");
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnStartClicked);
            }
        }
    }
}
