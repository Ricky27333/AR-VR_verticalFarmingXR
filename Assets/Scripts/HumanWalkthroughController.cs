using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Enables seamless 1:1 human walkthrough on Desktop (WASD + Mouse Look + Shortcuts)
    /// whenever no VR HMD is active, while staying completely out of the way in VR Play Mode.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class HumanWalkthroughController : MonoBehaviour
    {
        [Header("Human Locomotion")]
        public float walkSpeed = 4.2f;
        public float sprintSpeed = 7.2f;
        public float jumpSpeed = 4.8f;
        public float gravity = -15.0f;
        public float mouseSensitivity = 0.16f;
        public float desktopEyeHeight = 1.68f;

        private CharacterController _cc;
        private Camera _cam;
        private Transform _camOffset;
        private float _verticalVelocity;
        private float _pitch;
        private bool _xrActive;
        private bool _cursorLocked;

        private void Start()
        {
            _cc = GetComponent<CharacterController>();
            _cam = GetComponentInChildren<Camera>(true);
            if (_cam != null) _camOffset = _cam.transform.parent;

            // Check if an XR display/loader is actually active
            var xrMgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            _xrActive = xrMgr != null && xrMgr.activeLoader != null;

            if (!_xrActive && _camOffset != null)
            {
                // Set natural human eye height on desktop when no HMD is tracking
                var lp = _camOffset.localPosition;
                if (lp.y < 0.5f)
                {
                    lp.y = desktopEyeHeight;
                    _camOffset.localPosition = lp;
                }
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Global farm shortcuts work in both Desktop & VR-with-keyboard testing
            if (kb != null)
            {
                if (kb.cKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleCurtains();
                if (kb.iKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleIrrigation();
                if (kb.lKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleGrowLights();
                if (kb.vKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleARMode();

                if (kb.digit1Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(0);
                if (kb.digit2Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(1);
                if (kb.digit3Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(2);
                if (kb.digit4Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(3);
                if (kb.digit5Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(4);
                if (kb.digit6Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(5);
                if (kb.upArrowKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) CentralPoleLifter.Instance?.MoveUp();
                if (kb.downArrowKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) CentralPoleLifter.Instance?.MoveDown();
            }

            if (_xrActive) return; // Let XRI Locomotion handle movement & head tracking in VR

            // Desktop Mouse Look (hold Right Mouse Button OR toggle with Tab)
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                _cursorLocked = !_cursorLocked;
                Cursor.lockState = _cursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !_cursorLocked;
            }

            if (mouse != null && (_cursorLocked || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x, Space.World);
                if (_cam != null)
                {
                    _pitch = Mathf.Clamp(_pitch - delta.y, -80f, 80f);
                    _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
            }

            // Desktop WASD Human Movement
            if (_cc != null && _cc.enabled && kb != null)
            {
                float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

                Vector3 moveDir = transform.right * h + transform.forward * v;
                if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

                float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;

                if (_cc.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
                if (_cc.isGrounded && kb.spaceKey.wasPressedThisFrame)
                {
                    _verticalVelocity = jumpSpeed;
                }
                _verticalVelocity += gravity * Time.deltaTime;

                Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
                _cc.Move(velocity * Time.deltaTime);
            }
        }
    }
}
