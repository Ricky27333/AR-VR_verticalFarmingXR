using TMPro;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Vertical elevator / lifter mounted on the center pole of the vertical farm.
    /// Carries the human player (XR Origin / CharacterController) smoothly between
    /// Ground (0m), Levels 1-4 (crop tiers), and Level 5 (Overhead Tank Deck).
    /// </summary>
    public class CentralPoleLifter : MonoBehaviour
    {
        public static CentralPoleLifter Instance { get; private set; }

        [Header("Level Heights (Meters)")]
        public float[] levelHeights = { 0.08f, 2.4f, 4.8f, 7.2f, 9.6f, 12.0f };
        public int currentTargetLevel = 0;
        public float liftSpeed = 2.6f;

        [Header("References")]
        public Transform platformRoot;
        public TMP_Text levelStatusText;
        public Bounds cabCarryBounds = new Bounds(new Vector3(0f, 1.1f, 0f), new Vector3(3.3f, 2.6f, 3.3f));

        private float _currentY;
        private CharacterController _passengerCC;
        private Transform _passengerRoot;

        public bool IsMoving => platformRoot != null && Mathf.Abs(platformRoot.position.y - levelHeights[currentTargetLevel]) > 0.01f;

        private void Awake()
        {
            Instance = this;
            if (platformRoot == null) platformRoot = transform;
            _currentY = platformRoot.position.y;
        }

        private void Start()
        {
            var cc = FindFirstObjectByType<CharacterController>();
            if (cc != null)
            {
                _passengerCC = cc;
                _passengerRoot = cc.transform;
            }
            UpdateDisplay();
        }

        public void GoToLevel(int levelIndex)
        {
            if (levelHeights == null || levelHeights.Length == 0) return;
            currentTargetLevel = Mathf.Clamp(levelIndex, 0, levelHeights.Length - 1);
            UpdateDisplay();
        }

        public void MoveUp()
        {
            GoToLevel(currentTargetLevel + 1);
        }

        public void MoveDown()
        {
            GoToLevel(currentTargetLevel - 1);
        }

        private void Update()
        {
            if (platformRoot == null || levelHeights == null || levelHeights.Length == 0) return;

            float targetY = levelHeights[currentTargetLevel];
            float prevY = platformRoot.position.y;
            float nextY = Mathf.MoveTowards(prevY, targetY, liftSpeed * Time.deltaTime);
            float deltaY = nextY - prevY;

            if (Mathf.Abs(deltaY) > 0.00001f)
            {
                // Move platform
                var p = platformRoot.position;
                p.y = nextY;
                platformRoot.position = p;

                // Carry human passenger standing inside the central pole lifter cab
                if (_passengerRoot != null)
                {
                    Vector3 localPlayer = platformRoot.InverseTransformPoint(_passengerRoot.position);
                    if (Mathf.Abs(localPlayer.x) <= 1.75f && Mathf.Abs(localPlayer.z) <= 1.75f && localPlayer.y >= -0.6f && localPlayer.y <= 2.4f)
                    {
                        if (_passengerCC != null && _passengerCC.enabled)
                        {
                            _passengerCC.Move(new Vector3(0f, deltaY, 0f));
                        }
                        else
                        {
                            _passengerRoot.position += new Vector3(0f, deltaY, 0f);
                        }
                    }
                }
            }

            _currentY = nextY;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (levelStatusText == null) return;
            string lvlName = currentTargetLevel == 0 ? "GROUND (0.0m)" :
                             currentTargetLevel == 5 ? "TANK DECK (12.0m)" :
                             $"LAYER {currentTargetLevel} ({levelHeights[currentTargetLevel]:0.0}m)";
            string state = IsMoving ? "MOVING..." : "READY";
            levelStatusText.text = $"CENTRAL POLE LIFTER\nLEVEL: {lvlName}\nSTATUS: {state}\n[KEYS 1-6 / UP-DN / VR POKE]";
        }
    }
}
