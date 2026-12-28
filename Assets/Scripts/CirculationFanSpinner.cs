using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Spins greenhouse circulation fans with speed modulated by the layer's temperature.
    /// </summary>
    public class CirculationFanSpinner : MonoBehaviour
    {
        public Transform bladeTransform;
        public int layerIndex = 0;
        public float baseRpm = 420f;

        private void Update()
        {
            if (bladeTransform == null) return;
            float tempBoost = 1f;
            var env = FarmEnvironmentController.Instance;
            if (env != null && layerIndex >= 0 && layerIndex < env.layerTempC.Length)
            {
                tempBoost = Mathf.Clamp((env.layerTempC[layerIndex] - 20f) / 5f, 0.7f, 2.2f);
            }
            bladeTransform.Rotate(0f, 0f, baseRpm * tempBoost * 6f * Time.deltaTime, Space.Self);
        }
    }
}
