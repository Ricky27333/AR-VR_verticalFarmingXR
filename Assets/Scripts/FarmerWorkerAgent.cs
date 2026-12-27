using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Procedural working farmer agent patrolling vertical farming aisles and
    /// inspecting crop trays with walking leg/arm animation.
    /// </summary>
    public class FarmerWorkerAgent : MonoBehaviour
    {
        public Vector3 waypointA;
        public Vector3 waypointB;
        public float walkSpeed = 1.35f;
        public float inspectDuration = 2.6f;

        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public Transform head;

        private bool _goingToB = true;
        private float _inspectTimer = 0f;
        private float _walkCycle = 0f;

        private void Start()
        {
            _walkCycle = Random.Range(0f, 10f);
            _goingToB = Random.value > 0.5f;
        }

        private void Update()
        {
            if (_inspectTimer > 0f)
            {
                _inspectTimer -= Time.deltaTime;
                // Gentle inspection posture (looking at crop tray, holding tablet)
                SetLimbAngles(0f, 0f, -28f, -42f, Mathf.Sin(Time.time * 2.2f) * 14f);
                return;
            }

            Vector3 target = _goingToB ? waypointB : waypointA;
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 0.15f)
            {
                _goingToB = !_goingToB;
                _inspectTimer = inspectDuration;
                return;
            }

            Vector3 dir = toTarget / dist;
            transform.position += dir * (walkSpeed * Time.deltaTime);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);

            _walkCycle += Time.deltaTime * walkSpeed * 4.5f;
            float swing = Mathf.Sin(_walkCycle) * 26f;
            SetLimbAngles(swing, -swing, -swing * 0.7f, swing * 0.7f, 0f);
        }

        private void SetLimbAngles(float lLeg, float rLeg, float lArm, float rArm, float headYaw)
        {
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(lLeg, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(rLeg, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(lArm, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(rArm, 0f, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(0f, headYaw, 0f);
        }
    }
}
