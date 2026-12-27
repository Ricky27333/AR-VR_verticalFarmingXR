using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Autonomous agricultural monitoring & spraying drone flying above and between
    /// the 40 vertical farming blocks with spinning rotors and crop-scan beam.
    /// </summary>
    public class AgriDroneController : MonoBehaviour
    {
        public Vector3 patrolCenter;
        public Vector2 patrolRadius = new Vector2(12f, 8f);
        public float baseAltitude = 8.5f;
        public float altitudeBob = 1.4f;
        public float orbitSpeed = 0.38f;
        public float phaseOffset = 0f;
        public Transform[] rotors;
        public Transform scanCone;

        private Vector3 _prevPos;

        private void Start()
        {
            _prevPos = transform.position;
        }

        private void Update()
        {
            float t = Time.time * orbitSpeed + phaseOffset;
            float x = patrolCenter.x + Mathf.Sin(t) * patrolRadius.x;
            float z = patrolCenter.z + Mathf.Sin(t * 2f) * (patrolRadius.y * 0.55f) + Mathf.Cos(t) * (patrolRadius.y * 0.45f);
            float y = baseAltitude + Mathf.Sin(t * 1.7f) * altitudeBob;

            Vector3 nextPos = new Vector3(x, y, z);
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

            if (rotors != null)
            {
                for (int i = 0; i < rotors.Length; i++)
                {
                    if (rotors[i] != null) rotors[i].Rotate(0f, 1800f * Time.deltaTime, 0f, Space.Self);
                }
            }

            if (scanCone != null)
            {
                float s = 0.9f + 0.15f * Mathf.Sin(Time.time * 5f + phaseOffset);
                scanCone.localScale = new Vector3(s, scanCone.localScale.y, s);
            }
        }
    }
}
