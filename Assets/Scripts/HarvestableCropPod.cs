using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Harvestable hydroponic crop pod that can be picked up in VR (XRGrabInteractable)
    /// or harvested on Desktop (F / Left Click), deposited into a HarvestCrate, and regrown.
    /// </summary>
    public class HarvestableCropPod : MonoBehaviour
    {
        public float weightKg = 0.35f;
        public bool isHarvested = false;
        public float regrowSeconds = 18f;

        private Vector3 _homeLocalPos;
        private Quaternion _homeLocalRot;
        private Transform _homeParent;
        private Rigidbody _rb;
        private float _regrowTimer;
        private Renderer[] _renderers;

        private void Awake()
        {
            _homeParent = transform.parent;
            _homeLocalPos = transform.localPosition;
            _homeLocalRot = transform.localRotation;
            _rb = GetComponent<Rigidbody>();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void CollectIntoCrate()
        {
            if (isHarvested) return;
            isHarvested = true;
            _regrowTimer = regrowSeconds;

            FarmEnvironmentController.Instance?.RegisterHarvest(weightKg);

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }
            SetVisible(false);
        }

        private void Update()
        {
            if (!isHarvested) return;
            _regrowTimer -= Time.deltaTime;
            if (_regrowTimer <= 0f)
            {
                isHarvested = false;
                if (_homeParent != null) transform.SetParent(_homeParent, false);
                transform.localPosition = _homeLocalPos;
                transform.localRotation = _homeLocalRot;
                if (_rb != null) _rb.isKinematic = false;
                SetVisible(true);
            }
        }

        private void SetVisible(bool visible)
        {
            foreach (var r in _renderers)
            {
                if (r != null) r.enabled = visible;
            }
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = visible;
        }
    }
}
