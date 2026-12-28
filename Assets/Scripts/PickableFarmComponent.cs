using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Marks any farm tool, nozzle, sensor box, canister, crate, or component
    /// so the human operator can manually pick it up, carry it, and place/drop it anywhere.
    /// </summary>
    public class PickableFarmComponent : MonoBehaviour
    {
        public string componentLabel = "Farm Component";
        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void PickUp(Transform handSocket)
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            transform.SetParent(handSocket, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop(Vector3 dropPos, Vector3 throwVel)
        {
            transform.SetParent(null, true);
            transform.position = dropPos;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.linearVelocity = throwVel;
            }
        }
    }
}
