using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Procedural working farmer agent patrolling vertical farming aisles,
    /// pushing harvest carts or carrying crates/tablets, and yielding politely
    /// when the human walks near.
    /// </summary>
    public class FarmerWorkerAgent : MonoBehaviour
    {
        public Vector3 waypointA;
        public Vector3 waypointB;
        public float walkSpeed = 1.35f;
        public float inspectDuration = 2.4f;
        public bool isCartPusher = false;

        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public Transform head;

        private bool _goingToB = true;
        private float _inspectTimer = 0f;
        private float _walkCycle = 0f;
        private Transform _player;

        private void Start()
        {
            _walkCycle = Random.Range(0f, 10f);
            _goingToB = Random.value > 0.5f;
            var cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) _player = cc.transform;
        }

        private void Update()
        {
            // Yield gently if human is very close
            if (_player != null && Vector3.Distance(transform.position, _player.position) < 1.6f)
            {
                Vector3 lookDir = _player.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 5f);
                SetLimbAngles(0f, 0f, -15f, -15f, 0f);
                return;
            }

            if (_inspectTimer > 0f)
            {
                _inspectTimer -= Time.deltaTime;
                SetLimbAngles(0f, 0f, isCartPusher ? -50f : -28f, isCartPusher ? -50f : -42f, Mathf.Sin(Time.time * 2.2f) * 14f);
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
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 6f);

            _walkCycle += Time.deltaTime * walkSpeed * 4.5f;
            float swing = Mathf.Sin(_walkCycle) * 26f;
            if (isCartPusher)
                SetLimbAngles(swing, -swing, -58f, -58f, 0f);
            else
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
