using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Represents a real 3D grass tuft or leafy crop plant growing on a farming stage.
    /// Grows continuously when irrigation and grow lights are active (faster with Grow Boost),
    /// and can be manually harvested/picked up by the human operator and replanted.
    /// </summary>
    public class GrowableCropPlant : MonoBehaviour
    {
        public string cropName = "Vertical Greens";
        [Range(0.15f, 1.15f)] public float growth = 0.45f;
        public float baseGrowthRate = 0.035f;
        public float weightKg = 0.35f;
        public Vector3 baseMaxScale = new Vector3(1.8f, 1.9f, 1.8f);
        public bool isPickedUp = false;

        private Vector3 _homeLocalPos;
        private Quaternion _homeLocalRot;
        private Transform _homeParent;
        private float _replantTimer = -1f;
        private Renderer[] _renderers;

        private void Awake()
        {
            _homeParent = transform.parent;
            _homeLocalPos = transform.localPosition;
            _homeLocalRot = transform.localRotation;
            if (baseMaxScale.sqrMagnitude < 0.01f) baseMaxScale = transform.localScale;
            _renderers = GetComponentsInChildren<Renderer>(true);
            ApplyGrowthScale();
        }

        private void Update()
        {
            if (isPickedUp) return;

            if (_replantTimer > 0f)
            {
                _replantTimer -= Time.deltaTime;
                if (_replantTimer <= 0f)
                {
                    growth = 0.18f;
                    SetVisible(true);
                    ApplyGrowthScale();
                }
                return;
            }

            var env = FarmEnvironmentController.Instance;
            if (env == null) return;

            if (growth < 1.05f && (env.irrigationActive || env.growLightsOn))
            {
                float mult = (env.irrigationActive ? 1.0f : 0.35f) * (env.growLightsOn ? 1.25f : 0.5f) * env.growthSpeedMultiplier;
                growth = Mathf.Min(1.05f, growth + baseGrowthRate * mult * Time.deltaTime);
                ApplyGrowthScale();
            }
        }

        public void ApplyGrowthScale()
        {
            if (baseMaxScale.sqrMagnitude < 0.01f) baseMaxScale = transform.localScale;
            float xz = Mathf.Lerp(0.45f, 1.08f, growth);
            float y = Mathf.Lerp(0.32f, 1.22f, growth);
            transform.localScale = new Vector3(baseMaxScale.x * xz, baseMaxScale.y * y, baseMaxScale.z * xz);
        }

        public void OnPickedByHuman()
        {
            isPickedUp = true;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        public void OnDepositedInCrate()
        {
            isPickedUp = false;
            FarmEnvironmentController.Instance?.RegisterHarvest(weightKg * Mathf.Clamp(growth, 0.3f, 1.2f));
            transform.SetParent(_homeParent, false);
            transform.localPosition = _homeLocalPos;
            transform.localRotation = _homeLocalRot;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            SetVisible(false);
            _replantTimer = 6.0f;
        }

        public void OnDropped(Vector3 worldPos)
        {
            isPickedUp = false;
            transform.SetParent(null, true);
            transform.position = worldPos;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
        }

        private void SetVisible(bool v)
        {
            foreach (var r in _renderers) if (r != null) r.enabled = v;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = v;
        }
    }
}
