using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Autonomous agricultural monitoring drone with battery lifecycle, periodic
    /// return to the Drone Charging Pad, spinning rotors, scan cone, and spatial rotor audio.
    /// </summary>
    public class AgriDroneController : MonoBehaviour
    {
        public Vector3 patrolCenter;
        public Vector2 patrolRadius = new Vector2(12f, 8f);
        public float baseAltitude = 8.5f;
        public float altitudeBob = 1.4f;
        public float orbitSpeed = 0.38f;
        public float phaseOffset = 0f;
        public Vector3 chargingPadPos = new Vector3(-4.5f, 0.38f, -15.5f);
        public Transform[] rotors;
        public Transform scanCone;

        private Vector3 _prevPos;
        private float _battery = 100f;
        private bool _recharging = false;

        private void Start()
        {
            _prevPos = transform.position;
            _battery = 45f + (phaseOffset * 17f) % 55f;

            var src = gameObject.AddComponent<AudioSource>();
            src.clip = FarmAudioSynthesizer.CreateHumClip("DroneBuzz", 210f, 0.35f, 1.5f);
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.maxDistance = 18f;
            src.volume = 0.08f;
            src.Play();
        }

        private void Update()
        {
            if (rotors != null)
            {
                float rSpeed = _recharging ? 260f : 1800f;
                for (int i = 0; i < rotors.Length; i++)
                {
                    if (rotors[i] != null) rotors[i].Rotate(0f, rSpeed * Time.deltaTime, 0f, Space.Self);
                }
            }

            if (_recharging)
            {
                transform.position = Vector3.MoveTowards(transform.position, chargingPadPos, Time.deltaTime * 4.5f);
                _battery += Time.deltaTime * 18f;
                if (scanCone != null) scanCone.gameObject.SetActive(false);
                if (_battery >= 98f)
                {
                    _battery = 100f;
                    _recharging = false;
                    if (scanCone != null) scanCone.gameObject.SetActive(true);
                }
                _prevPos = transform.position;
                return;
            }

            _battery -= Time.deltaTime * 1.1f;
            if (_battery <= 22f)
            {
                _recharging = true;
                return;
            }

            float t = Time.time * orbitSpeed + phaseOffset;
            float x = patrolCenter.x + Mathf.Sin(t) * patrolRadius.x;
            float z = patrolCenter.z + Mathf.Sin(t * 2f) * (patrolRadius.y * 0.55f) + Mathf.Cos(t) * (patrolRadius.y * 0.45f);
            float y = baseAltitude + Mathf.Sin(t * 1.7f) * altitudeBob;

            Vector3 targetPos = new Vector3(x, y, z);
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPos, Time.deltaTime * 7.5f);
            Vector3 vel = (nextPos - _prevPos) / Mathf.Max(Time.deltaTime, 0.001f);
            _prevPos = nextPos;
            transform.position = nextPos;

            Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
            if (flatVel.sqrMagnitude > 0.05f)
            {
                Quaternion look = Quaternion.LookRotation(flatVel.normalized, Vector3.up);
                Quaternion tilt = Quaternion.Euler(Mathf.Clamp(vel.magnitude * 2.2f, 0f, 16f), 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look * tilt, Time.deltaTime * 5f);
            }

            if (scanCone != null)
            {
                float s = 0.9f + 0.15f * Mathf.Sin(Time.time * 5f + phaseOffset);
                scanCone.localScale = new Vector3(s, scanCone.localScale.y, s);
            }
        }
    }
}
