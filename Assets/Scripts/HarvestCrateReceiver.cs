using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Trigger receiver on HarvestCrate prefabs that collects dropped HarvestableCropPods.
    /// </summary>
    public class HarvestCrateReceiver : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var pod = other.GetComponentInParent<HarvestableCropPod>();
            if (pod != null && !pod.isHarvested)
            {
                pod.CollectIntoCrate();
            }
        }
    }
}
