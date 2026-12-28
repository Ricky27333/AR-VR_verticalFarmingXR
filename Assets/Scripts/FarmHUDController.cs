using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Drives the world-space VR/Desktop Farm Control Kiosk & Lift Cab Console,
    /// including One-Button Curtains, Auto-Climate, Irrigation, Grow Lights, AR Mode,
    /// Lift Controls, and Harvest/Block Inspection telemetry.
    /// </summary>
    public class FarmHUDController : MonoBehaviour
    {
        public TMP_Text telemetryText;
        public TMP_Text curtainButtonLabel;
        public TMP_Text autoClimateButtonLabel;
        public TMP_Text irrigationButtonLabel;
        public TMP_Text lightsButtonLabel;
        public TMP_Text arModeButtonLabel;

        [Header("Buttons")]
        public Button btnCurtains;
        public Button btnAutoClimate;
        public Button btnIrrigation;
        public Button btnGrowLights;
        public Button btnARMode;
        public Button btnLiftUp;
        public Button btnLiftDown;
        public Button[] btnLevels;

        private void Start()
        {
            if (btnCurtains != null) btnCurtains.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleCurtains());
            if (btnAutoClimate != null) btnAutoClimate.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleAutoClimate());
            if (btnIrrigation != null) btnIrrigation.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleIrrigation());
            if (btnGrowLights != null) btnGrowLights.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleGrowLights());
            if (btnARMode != null) btnARMode.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleARMode());
            if (btnLiftUp != null) btnLiftUp.onClick.AddListener(() => CentralPoleLifter.Instance?.MoveUp());
            if (btnLiftDown != null) btnLiftDown.onClick.AddListener(() => CentralPoleLifter.Instance?.MoveDown());

            if (btnLevels != null)
            {
                for (int i = 0; i < btnLevels.Length; i++)
                {
                    int idx = i;
                    if (btnLevels[i] != null)
                        btnLevels[i].onClick.AddListener(() => CentralPoleLifter.Instance?.GoToLevel(idx));
                }
            }
        }

        private void Update()
        {
            var env = FarmEnvironmentController.Instance;
            var lift = CentralPoleLifter.Instance;
            if (env == null) return;

            if (curtainButtonLabel != null)
                curtainButtonLabel.text = env.curtainsClosed ? "CURTAINS: CLOSED\n[CLICK / C]" : "CURTAINS: OPEN\n[CLICK / C]";
            if (autoClimateButtonLabel != null)
                autoClimateButtonLabel.text = env.autoClimateMode ? "AUTO CLIMATE: ON [T]" : "AUTO CLIMATE: OFF [T]";
            if (irrigationButtonLabel != null)
                irrigationButtonLabel.text = env.irrigationActive ? "IRRIGATION: ON [I]" : "IRRIGATION: OFF [I]";
            if (lightsButtonLabel != null)
                lightsButtonLabel.text = env.growLightsOn ? "GROW LIGHTS: ON [L]" : "GROW LIGHTS: OFF [L]";
            if (arModeButtonLabel != null)
                arModeButtonLabel.text = env.arSpatialMode ? "MODE: AR TWIN [V]" : "MODE: VR FARM [V]";

            if (telemetryText != null)
            {
                int activeLayer = lift != null ? Mathf.Clamp(lift.currentTargetLevel - 1, 0, 3) : 0;
                string lvlText = lift != null ? $"L{lift.currentTargetLevel} ({lift.levelHeights[lift.currentTargetLevel]:0.0}m)" : "G";
                telemetryText.text =
                    $"SMART VERTICAL FARM — 40 BLOCKS | 20 FARMERS | 8 DRONES\n" +
                    $"LIFT: {lvlText} | TANK: {(env.tankLevel * 100f):0}% | CURTAINS: {(env.curtainsClosed ? "CLOSED" : "OPEN")}{(env.autoClimateMode ? " (AUTO)" : "")} | HARVEST: {env.harvestedPodCount} ({env.harvestedWeightKg:0.0}kg)\n" +
                    $"LAYER {activeLayer + 1} -> TEMP: {env.layerTempC[activeLayer]:0.1}C  HUM: {env.layerHumidityPct[activeLayer]:0}%  CO2: {env.layerCo2Ppm[activeLayer]:0}ppm  MOIST: {env.layerMoisturePct[activeLayer]:0}%  pH: {env.layerPh[activeLayer]:0.1}  EC: {env.layerEc[activeLayer]:0.1}\n" +
                    $"{env.inspectedBlockInfo}";
            }
        }
    }
}
