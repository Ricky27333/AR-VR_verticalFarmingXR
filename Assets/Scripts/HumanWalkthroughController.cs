using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Management;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Full manual control for the single Human Operator maintaining the vertical farm:
    /// walking, sprinting, jumping, 1st/3rd-person avatar view toggle (P),
    /// picking up / carrying / dropping any component or crop (F / G),
    /// and clicking world UI buttons or commanding the Main Column Lift (1-6 / Up-Down).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class HumanWalkthroughController : MonoBehaviour
    {
        [Header("Human Locomotion")]
        public float walkSpeed = 4.6f;
        public float sprintSpeed = 7.6f;
        public float jumpSpeed = 5.6f;
        public float gravity = -15.0f;
        public float mouseSensitivity = 0.16f;
        public float desktopEyeHeight = 1.68f;

        [Header("Visible Human Operator Avatar")]
        public Transform avatarRoot;
        public GameObject firstPersonHiddenBody;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public Transform handCarrySocket;

        private CharacterController _cc;
        private Camera _cam;
        private Transform _camOffset;
        private float _verticalVelocity;
        private float _pitch;
        private bool _xrActive;
        private bool _cursorLocked;
        private bool _thirdPersonView = false;
        private float _walkCycle = 0f;

        private PickableFarmComponent _carriedComponent;
        private GrowableCropPlant _carriedCrop;

        private void Start()
        {
            _cc = GetComponent<CharacterController>();
            _cam = GetComponentInChildren<Camera>(true);
            if (_cam != null) _camOffset = _cam.transform.parent;

            var xrMgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            _xrActive = xrMgr != null && xrMgr.activeLoader != null;

            if (!_xrActive && _camOffset != null)
            {
                var lp = _camOffset.localPosition;
                if (lp.y < 0.5f)
                {
                    lp.y = desktopEyeHeight;
                    _camOffset.localPosition = lp;
                }
            }
            if (firstPersonHiddenBody != null) firstPersonHiddenBody.SetActive(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.cKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleCurtains();
                if (kb.tKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleAutoClimate();
                if (kb.iKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleIrrigation();
                if (kb.lKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleGrowLights();
                if (kb.vKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleARMode();
                if (kb.bKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleGrowthBoost();
                if (kb.nKey.wasPressedThisFrame) FarmEnvironmentController.Instance?.ToggleDronesPatrol();

                if (kb.digit1Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(0);
                if (kb.digit2Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(1);
                if (kb.digit3Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(2);
                if (kb.digit4Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(3);
                if (kb.digit5Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(4);
                if (kb.digit6Key.wasPressedThisFrame) CentralPoleLifter.Instance?.GoToLevel(5);
                if (kb.upArrowKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) CentralPoleLifter.Instance?.MoveUp();
                if (kb.downArrowKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) CentralPoleLifter.Instance?.MoveDown();

                if (kb.pKey.wasPressedThisFrame && !_xrActive) ToggleCameraPerspective();
                if (kb.fKey.wasPressedThisFrame) ManualPickOrInteract();
                if (kb.gKey.wasPressedThisFrame) DropCarriedItem();
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_xrActive)
            {
                TryClickWorldButtonOrInteract();
            }

            if (_xrActive) return;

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

            float moveMag = 0f;
            if (_cc != null && _cc.enabled && kb != null)
            {
                float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

                Vector3 moveDir = transform.right * h + transform.forward * v;
                if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
                moveMag = moveDir.magnitude;

                float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;

                if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
                if (_cc.isGrounded && kb.spaceKey.wasPressedThisFrame) _verticalVelocity = jumpSpeed;
                _verticalVelocity += gravity * Time.deltaTime;

                _cc.Move((moveDir * speed + Vector3.up * _verticalVelocity) * Time.deltaTime);
            }

            AnimateHumanAvatar(moveMag);
        }

        private void ToggleCameraPerspective()
        {
            _thirdPersonView = !_thirdPersonView;
            if (firstPersonHiddenBody != null) firstPersonHiddenBody.SetActive(_thirdPersonView);
            if (_camOffset != null)
            {
                _camOffset.localPosition = _thirdPersonView
                    ? new Vector3(0.45f, 2.05f, -2.5f)
                    : new Vector3(0f, desktopEyeHeight, 0f);
            }
        }

        private void AnimateHumanAvatar(float moveMag)
        {
            if (avatarRoot == null) return;
            bool carrying = _carriedComponent != null || _carriedCrop != null;
            if (moveMag > 0.05f)
            {
                _walkCycle += Time.deltaTime * 9.5f;
                float swing = Mathf.Sin(_walkCycle) * 28f;
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(carrying ? -65f : swing * 0.7f, 0f, 0f);
            }
            else
            {
                if (leftLeg != null) leftLeg.localRotation = Quaternion.identity;
                if (rightLeg != null) rightLeg.localRotation = Quaternion.identity;
                if (leftArm != null) leftArm.localRotation = Quaternion.identity;
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(carrying ? -65f : 0f, 0f, 0f);
            }
        }

        private void TryClickWorldButtonOrInteract()
        {
            if (_cam == null) return;
            Ray ray = _cursorLocked
                ? new Ray(_cam.transform.position, _cam.transform.forward)
                : _cam.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (Physics.Raycast(ray, out RaycastHit hit, 12f))
            {
                var btn = hit.collider.GetComponentInParent<Button>();
                if (btn != null && btn.interactable)
                {
                    btn.onClick.Invoke();
                    return;
                }
            }
        }

        private void ManualPickOrInteract()
        {
            if (_cam == null) return;
            Transform socket = handCarrySocket != null ? handCarrySocket : _cam.transform;

            // If already carrying something, check if looking at a HarvestCrate to deposit
            if (_carriedCrop != null || _carriedComponent != null)
            {
                if (Physics.Raycast(_cam.transform.position, _cam.transform.forward, out RaycastHit crateHit, 6f))
                {
                    if (_carriedCrop != null && crateHit.collider.GetComponentInParent<HarvestCrateReceiver>() != null)
                    {
                        _carriedCrop.OnDepositedInCrate();
                        _carriedCrop = null;
                        if (FarmEnvironmentController.Instance != null)
                            FarmEnvironmentController.Instance.inspectedBlockInfo = "Deposited harvested crop into crate!";
                        return;
                    }
                }
                DropCarriedItem();
                return;
            }

            if (Physics.Raycast(_cam.transform.position, _cam.transform.forward, out RaycastHit hit, 8f))
            {
                // 1. Pick up a real 3D growable crop plant
                var crop = hit.collider.GetComponentInParent<GrowableCropPlant>();
                if (crop != null && !crop.isPickedUp)
                {
                    crop.OnPickedByHuman();
                    crop.transform.SetParent(socket, false);
                    crop.transform.localPosition = new Vector3(0f, -0.05f, 0.35f);
                    _carriedCrop = crop;
                    if (FarmEnvironmentController.Instance != null)
                        FarmEnvironmentController.Instance.inspectedBlockInfo = $"Picked {crop.cropName} ({(crop.growth * 100f):0}% grown) — Press [F] on Crate to harvest or [G] to drop";
                    return;
                }

                // 2. Pick up any farm component / tool / crate / probe
                var comp = hit.collider.GetComponentInParent<PickableFarmComponent>();
                if (comp != null)
                {
                    comp.PickUp(socket);
                    if (handCarrySocket == null) comp.transform.localPosition = new Vector3(0.25f, -0.18f, 0.55f);
                    _carriedComponent = comp;
                    if (FarmEnvironmentController.Instance != null)
                        FarmEnvironmentController.Instance.inspectedBlockInfo = $"Carrying {comp.componentLabel} — Press [F] or [G] to place";
                    return;
                }

                // 3. Inspect block telemetry
                var node = hit.collider.GetComponentInParent<VerticalBlockSensorNode>();
                if (node != null && FarmEnvironmentController.Instance != null)
                {
                    int stageIdx = Mathf.Clamp(Mathf.RoundToInt((hit.point.y - 3.8f) / 3.8f), 0, 3);
                    FarmEnvironmentController.Instance.inspectedBlockInfo = node.GetTelemetrySummary(stageIdx);
                }
            }
        }

        private void DropCarriedItem()
        {
            Vector3 dropPos = (_cam != null) ? _cam.transform.position + _cam.transform.forward * 1.4f : transform.position + transform.forward * 1.2f;
            if (_carriedCrop != null)
            {
                _carriedCrop.OnDropped(dropPos);
                _carriedCrop = null;
            }
            if (_carriedComponent != null)
            {
                _carriedComponent.Drop(dropPos, transform.forward * 1.5f);
                _carriedComponent = null;
            }
        }
    }
}
