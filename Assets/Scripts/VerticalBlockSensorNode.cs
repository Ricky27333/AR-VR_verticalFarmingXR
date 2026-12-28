using TMPro;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Displays live block-level telemetry when inspected by the player or handheld sensor probe,
    /// and holds crop health/readiness data for the AR Digital Twin heatmap.
    /// </summary>
    public class VerticalBlockSensorNode : MonoBehaviour
    {
        public int blockId = 1;
        public string cropVariety = "Butterhead Lettuce";
        [Range(0.4f, 1.0f)] public float healthScore = 0.96f;
        public int daysToHarvest = 4;
        public Renderer digitalTwinMiniRenderer;

        private void Start()
        {
            string[] varieties = { "Butterhead Lettuce", "Sweet Genovese Basil", "Baby Kale", "Romaine Crisp" };
            cropVariety = varieties[(blockId - 1) % varieties.Length];
            healthScore = 0.88f + ((blockId * 17) % 12) * 0.01f;
            daysToHarvest = 1 + (blockId % 7);
        }

        public string GetTelemetrySummary(int layerIdx)
        {
            var env = FarmEnvironmentController.Instance;
            int idx = Mathf.Clamp(layerIdx, 0, 3);
            float t = env != null ? env.layerTempC[idx] + ((blockId % 3) - 1) * 0.2f : 23.5f;
            float m = env != null ? env.layerMoisturePct[idx] + ((blockId % 5) - 2) * 0.8f : 74f;
            float ph = env != null ? env.layerPh[idx] : 6.0f;
            float ec = env != null ? env.layerEc[idx] : 1.8f;
            return $"BLOCK #{blockId:00} ({cropVariety})\n" +
                   $"LAYER {idx + 1} | HEALTH: {(healthScore * 100f):0}% | HARVEST IN: {daysToHarvest}d\n" +
                   $"TEMP: {t:0.1}C | MOIST: {m:0}% | pH: {ph:0.1} | EC: {ec:0.1}";
        }
    }
}
