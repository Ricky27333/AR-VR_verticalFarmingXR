using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Agricultural monitoring drones. By default patrol is OFF so only the single human
    /// operator moves manually; enable via the manual "DRONES" toggle button or [N].
    /// </summary>
    public class AgriDroneController : MonoBehaviour
    {
        public Vector3 patrolCenter;
        public Vector2 patrolRadius = new Vector2(12f, 8f);
        public float baseAltitude = 8.5f;
        public float altitudeBob = 1.4f;
        public float orbitSpeed = 0.38f;
        public float phaseOffset = 0f;
        public Vector3 chargingPadPos = new Vector3(-6.5f, 0.38f, -18.5f);
        public Transform[] rotors;
        public Transform scanCone;

        private Vector3 _prevPos;
        private AudioSource _rotorAudio;

        private void Start()
        {
            _prevPos = transform.position;
            _rotorAudio = gameObject.AddComponent<AudioSource>();
            _rotorAudio.clip = FarmAudioSynthesizer.CreateHumClip("DroneBuzz", 210f, 0.35f, 1.5f);
            _rotorAudio.loop = true;
            _rotorAudio.spatialBlend = 1.0f;
            _rotorAudio.maxDistance = 18f;
            _rotorAudio.volume = 0f;
            _rotorAudio.Play();
        }

        private void Update()
        {
            bool active = FarmEnvironmentController.Instance != null && FarmEnvironmentController.Instance.dronesPatrolEnabled;

            if (_rotorAudio != null)
                _rotorAudio.volume = active ? 0.08f : 0f;

            if (scanCone != null && scanCone.gameObject.activeSelf != active)
                scanCone.gameObject.SetActive(active);

            if (!active)
            {
                // Park neatly near charging pad when manual drone flight is OFF
                Vector3 parkPos = chargingPadPos + new Vector3((phaseOffset % 4f - 1.5f) * 0.85f, 0f, 0f);
                transform.position = Vector3.MoveTowards(transform.position, parkPos, Time.deltaTime * 6f);
                _prevPos = transform.position;
                return;
            }

            if (rotors != null)
            {
                for (int i = 0; i < rotors.Length; i++)
                    if (rotors[i] != null) rotors[i].Rotate(0f, 1800f * Time.deltaTime, 0f, Space.Self);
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
        }
    }
}
