using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

#pragma warning disable CS0618 // ContinuousMoveProviderBase is obsolete in XRI 3.0; use ContinuousMoveProvider when you upgrade the package.

public class PlayerVerticalThruster : MonoBehaviour
{
    [Header("Rig root to move (XR Origin / XR Rig)")]
    public Transform rigRoot;   // drag "XR Origin (XR Rig)" here

    [Header("Vertical Flight")]
    public float verticalSpeed = 2f;

    [Header("Input Actions")]
    public InputActionProperty flyUpAction;    // Y button (left controller) - FLY UP
    public InputActionProperty flyDownAction;  // X button (left controller) - FLY DOWN

    [Header("Ground Detection")]
    [Tooltip("Distance to check for ground below player (in meters)")]
    public float groundCheckDistance = 0.2f;
    [Tooltip("Layer mask for ground detection (leave as Everything if unsure)")]
    public LayerMask groundLayerMask = -1;

    private CharacterController _characterController;
    private ContinuousMoveProviderBase _moveProvider;
    private bool _originalGravityEnabled = true;
    private bool _wasFlyingLastFrame = false;
    private bool _wasGroundedLastFrame = true;

    private void Awake()
    {
        if (rigRoot == null)
            rigRoot = transform;

        // Try to find CharacterController on the rig
        _characterController = rigRoot.GetComponent<CharacterController>();
        
        if (_characterController == null)
        {
            Debug.LogWarning("PlayerVerticalThruster: No CharacterController found. Vertical movement will ignore collisions.");
        }

        // Try to find ContinuousMoveProvider (XR Interaction Toolkit locomotion)
        _moveProvider = rigRoot.GetComponentInChildren<ContinuousMoveProviderBase>();
        if (_moveProvider != null)
        {
            _originalGravityEnabled = _moveProvider.useGravity;
        }
    }

    private void OnEnable()
    {
        if (flyUpAction.action != null)
        {
            flyUpAction.action.Enable();
        }
        else
        {
            Debug.LogWarning("PlayerVerticalThruster: flyUpAction is not assigned! Please assign it in the Inspector.");
        }
        
        if (flyDownAction.action != null)
        {
            flyDownAction.action.Enable();
        }
        else
        {
            Debug.LogWarning("PlayerVerticalThruster: flyDownAction is not assigned! Please assign it in the Inspector.");
        }
    }

    private void OnDisable()
    {
        flyUpAction.action?.Disable();
        flyDownAction.action?.Disable();
        
        // Restore gravity when component is disabled
        RestoreGravity();
    }

    private void Update()
    {
        if (rigRoot == null)
            return;

        // Check if either fly button is pressed
        bool flyUpPressed = false;
        bool flyDownPressed = false;
        
        if (flyUpAction.action != null)
        {
            flyUpPressed = flyUpAction.action.IsPressed();
        }
        else if (Time.frameCount % 60 == 0) // Log warning every 60 frames to avoid spam
        {
            Debug.LogWarning("PlayerVerticalThruster: flyUpAction.action is null. Please assign Input Actions in Inspector.");
        }
        
        if (flyDownAction.action != null)
        {
            flyDownPressed = flyDownAction.action.IsPressed();
        }
        else if (Time.frameCount % 60 == 0) // Log warning every 60 frames to avoid spam
        {
            Debug.LogWarning("PlayerVerticalThruster: flyDownAction.action is null. Please assign Input Actions in Inspector.");
        }
        
        bool anyFlyButtonPressed = flyUpPressed || flyDownPressed;

        // SOLUTION 1: Ground Detection
        // Check if player is grounded (on stairs/ground)
        bool isGrounded = CheckIfGrounded();

        // Vertical movement from Y (fly up) and X (fly down) buttons
        float vertical = 0f;
        if (flyUpPressed) 
            vertical += 1f;
        if (flyDownPressed) 
            vertical -= 1f;

        // CRITICAL LOGIC: Disable gravity when:
        // 1. Pressing Y (fly up) - always disable gravity to allow upward movement
        // 2. OR pressing X (fly down) AND not grounded - allow controlled descent in air
        // This allows:
        // - Pressing Y from ground = takes off and flies up
        // - Pressing Y in air = continues flying up
        // - Walking on stairs without buttons = gravity stays on = natural walking down
        // - Pressing X in air = controlled descent
        bool shouldDisableGravity = flyUpPressed || (flyDownPressed && !isGrounded);

        // Handle gravity state changes
        if (shouldDisableGravity && (!_wasFlyingLastFrame || (_wasGroundedLastFrame && flyUpPressed)))
        {
            // Just started flying - disable gravity
            DisableGravity();
            if (Time.frameCount % 60 == 0) // Log occasionally to avoid spam
            {
                Debug.Log($"PlayerVerticalThruster: Disabled gravity - Y pressed: {flyUpPressed}, Grounded: {isGrounded}");
            }
        }
        else if (!shouldDisableGravity && _wasFlyingLastFrame)
        {
            // Just stopped flying or landed - restore gravity
            RestoreGravity();
            if (Time.frameCount % 60 == 0) // Log occasionally to avoid spam
            {
                Debug.Log($"PlayerVerticalThruster: Restored gravity - Grounded: {isGrounded}");
            }
        }

        // Update state tracking
        _wasFlyingLastFrame = shouldDisableGravity;
        _wasGroundedLastFrame = isGrounded;

    }

    // Use LateUpdate to apply movement AFTER the locomotion system has applied gravity
    // This ensures our upward movement isn't overridden by gravity
    private void LateUpdate()
    {
        if (rigRoot == null)
            return;

        // Check button states again
        bool flyUpPressed = flyUpAction.action != null && flyUpAction.action.IsPressed();
        bool flyDownPressed = flyDownAction.action != null && flyDownAction.action.IsPressed();
        bool anyFlyButtonPressed = flyUpPressed || flyDownPressed;

        if (!anyFlyButtonPressed)
            return; // No buttons pressed, let gravity work normally

        // Check if grounded
        bool isGrounded = CheckIfGrounded();
        bool shouldDisableGravity = flyUpPressed || (flyDownPressed && !isGrounded);

        // Only apply movement if gravity is disabled (flying) or pressing Y (always fly up)
        if (!shouldDisableGravity && !flyUpPressed)
            return; // On ground pressing X only - let gravity handle it

        // Calculate vertical movement
        float vertical = 0f;
        if (flyUpPressed) 
            vertical += 1f;
        if (flyDownPressed) 
            vertical -= 1f;

        if (vertical != 0f || (shouldDisableGravity && !isGrounded))
        {
            Vector3 move = Vector3.up * vertical * verticalSpeed * Time.deltaTime;
            
            // If in air and gravity should be disabled, apply movement directly
            // This bypasses any remaining gravity effects
            if (shouldDisableGravity || !isGrounded)
            {
                // Direct position manipulation when flying - bypasses CharacterController gravity
                rigRoot.position += move;
            }
            
            // Debug output occasionally
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"PlayerVerticalThruster LateUpdate: Moving vertical={vertical}, speed={verticalSpeed}, grounded={isGrounded}, gravityDisabled={shouldDisableGravity}, position={rigRoot.position.y}");
            }
        }
    }

    /// <summary>
    /// Checks if the player is grounded (on stairs/ground).
    /// Uses CharacterController.isGrounded if available, otherwise uses raycast.
    /// </summary>
    private bool CheckIfGrounded()
    {
        // Method 1: Use CharacterController.isGrounded (most reliable)
        if (_characterController != null)
        {
            return _characterController.isGrounded;
        }

        // Method 2: Raycast downward to check for ground
        Vector3 rayStart = rigRoot.position;
        // Start ray slightly above the player's feet
        if (_characterController != null)
        {
            rayStart.y += _characterController.height * 0.5f - _characterController.radius;
        }
        else
        {
            // Default height check if no CharacterController
            rayStart.y += 0.1f; // Small offset from center
        }

        // Cast ray downward
        float checkDistance = groundCheckDistance;
        if (_characterController != null)
        {
            checkDistance = _characterController.skinWidth + groundCheckDistance;
        }

        bool hitGround = Physics.Raycast(rayStart, Vector3.down, checkDistance, groundLayerMask, QueryTriggerInteraction.Ignore);

        return hitGround;
    }

    private void DisableGravity()
    {
        // Disable gravity in ContinuousMoveProvider if it exists
        if (_moveProvider != null)
        {
            _moveProvider.useGravity = false;
        }
    }

    private void RestoreGravity()
    {
        // Restore gravity in ContinuousMoveProvider if it exists
        if (_moveProvider != null)
        {
            _moveProvider.useGravity = _originalGravityEnabled;
        }
    }
}

#pragma warning restore CS0618
