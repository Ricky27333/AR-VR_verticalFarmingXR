using TMPro;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Vertical elevator / lifter mounted on the center pole of the vertical farm.
    /// Includes rotating top hoist pulley, auto-closing safety gates while moving,
    /// procedural motor hum + arrival chime, and smooth human passenger transport.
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
        public Transform hoistPulleyWheel;
        public Transform frontSafetyGate;
        public Transform rearSafetyGate;
        public TMP_Text levelStatusText;

        private CharacterController _passengerCC;
        private Transform _passengerRoot;
        private float _gateClosedBlend = 0f;
        private bool _wasMoving = false;
        private AudioSource _motorAudio;
        private AudioSource _chimeAudio;
        private AudioClip _chimeClip;

        public bool IsMoving => platformRoot != null && Mathf.Abs(platformRoot.position.y - levelHeights[currentTargetLevel]) > 0.015f;

        private void Awake()
        {
            Instance = this;
            if (platformRoot == null) platformRoot = transform;
        }

        private void Start()
        {
            var cc = FindFirstObjectByType<CharacterController>();
            if (cc != null)
            {
                _passengerCC = cc;
                _passengerRoot = cc.transform;
            }

            _motorAudio = gameObject.AddComponent<AudioSource>();
            _motorAudio.clip = FarmAudioSynthesizer.CreateHumClip("LiftMotor", 110f, 0.25f, 1.5f);
            _motorAudio.loop = true;
            _motorAudio.spatialBlend = 0.8f;
            _motorAudio.volume = 0f;
            _motorAudio.Play();

            _chimeAudio = gameObject.AddComponent<AudioSource>();
            _chimeAudio.spatialBlend = 0.6f;
            _chimeAudio.volume = 0.32f;
            _chimeClip = FarmAudioSynthesizer.CreateChimeClip("LiftChime", 587f, 880f, 0.5f);

            UpdateDisplay();
        }

        public void GoToLevel(int levelIndex)
        {
            if (levelHeights == null || levelHeights.Length == 0) return;
            currentTargetLevel = Mathf.Clamp(levelIndex, 0, levelHeights.Length - 1);
            UpdateDisplay();
        }

        public void MoveUp() => GoToLevel(currentTargetLevel + 1);
        public void MoveDown() => GoToLevel(currentTargetLevel - 1);

        private void Update()
        {
            if (platformRoot == null || levelHeights == null || levelHeights.Length == 0) return;

            bool moving = IsMoving;
            float targetGate = moving ? 1f : 0f;
            _gateClosedBlend = Mathf.MoveTowards(_gateClosedBlend, targetGate, Time.deltaTime * 4.0f);
            ApplySafetyGates(_gateClosedBlend);

            float targetY = levelHeights[currentTargetLevel];
            float prevY = platformRoot.position.y;
            float nextY = Mathf.MoveTowards(prevY, targetY, liftSpeed * Time.deltaTime);
            float deltaY = nextY - prevY;

            if (Mathf.Abs(deltaY) > 0.00001f)
            {
                var p = platformRoot.position;
                p.y = nextY;
                platformRoot.position = p;

                if (hoistPulleyWheel != null)
                {
                    hoistPulleyWheel.Rotate(deltaY * 140f, 0f, 0f, Space.Self);
                }

                // Carry human passenger standing inside the central pole lifter cab
                if (_passengerRoot != null)
                {
                    Vector3 localPlayer = platformRoot.InverseTransformPoint(_passengerRoot.position);
                    if (Mathf.Abs(localPlayer.x) <= 1.85f && Mathf.Abs(localPlayer.z) <= 1.85f && localPlayer.y >= -0.6f && localPlayer.y <= 2.5f)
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

            if (_motorAudio != null)
            {
                _motorAudio.volume = Mathf.MoveTowards(_motorAudio.volume, moving ? 0.22f : 0f, Time.deltaTime * 1.5f);
            }

            if (_wasMoving && !moving && _chimeAudio != null && _chimeClip != null)
            {
                _chimeAudio.PlayOneShot(_chimeClip);
            }
            _wasMoving = moving;

            UpdateDisplay();
        }

        private void ApplySafetyGates(float closedBlend)
        {
            // Gates stay lowered (open) at y = -0.35 when docked, raise to y = 0.55 when moving
            float y = Mathf.Lerp(-0.35f, 0.55f, closedBlend);
            if (frontSafetyGate != null)
            {
                var lp = frontSafetyGate.localPosition;
                lp.y = y;
                frontSafetyGate.localPosition = lp;
            }
            if (rearSafetyGate != null)
            {
                var lp = rearSafetyGate.localPosition;
                lp.y = y;
                rearSafetyGate.localPosition = lp;
            }
        }

        private void UpdateDisplay()
        {
            if (levelStatusText == null) return;
            string lvlName = currentTargetLevel == 0 ? "GROUND (0.0m)" :
                             currentTargetLevel == 5 ? "TANK DECK (12.0m)" :
                             $"LAYER {currentTargetLevel} ({levelHeights[currentTargetLevel]:0.0}m)";
            string state = IsMoving ? "GATES LOCKED - MOVING" : "DOCKED - OPEN";
            levelStatusText.text = $"CENTRAL POLE LIFTER\nLEVEL: {lvlName}\nSTATUS: {state}\n[KEYS 1-6 / UP-DN / VR POKE]";
        }
    }
}
