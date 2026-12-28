using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Drives the Ground Control Kiosk, Main Column Lift Console, and Desktop Overlay HUD.
    /// </summary>
    public class FarmHUDController : MonoBehaviour
    {
        public TMP_Text telemetryText;
        public TMP_Text curtainButtonLabel;
        public TMP_Text autoClimateButtonLabel;
        public TMP_Text irrigationButtonLabel;
        public TMP_Text lightsButtonLabel;
        public TMP_Text growthBoostButtonLabel;
        public TMP_Text dronesButtonLabel;
        public TMP_Text arModeButtonLabel;

        [Header("Buttons")]
        public Button btnCurtains;
        public Button btnAutoClimate;
        public Button btnIrrigation;
        public Button btnGrowLights;
        public Button btnGrowthBoost;
        public Button btnDrones;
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
            if (btnGrowthBoost != null) btnGrowthBoost.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleGrowthBoost());
            if (btnDrones != null) btnDrones.onClick.AddListener(() => FarmEnvironmentController.Instance?.ToggleDronesPatrol());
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
                curtainButtonLabel.text = env.curtainsClosed ? "CURTAINS: CLOSED [C]" : "CURTAINS: OPEN [C]";
            if (autoClimateButtonLabel != null)
                autoClimateButtonLabel.text = env.autoClimateMode ? "AUTO CLIM: ON [T]" : "AUTO CLIM: OFF [T]";
            if (irrigationButtonLabel != null)
                irrigationButtonLabel.text = env.irrigationActive ? "IRRIG: ON [I]" : "IRRIG: OFF [I]";
            if (lightsButtonLabel != null)
                lightsButtonLabel.text = env.growLightsOn ? "LIGHTS: ON [L]" : "LIGHTS: OFF [L]";
            if (growthBoostButtonLabel != null)
                growthBoostButtonLabel.text = env.growthSpeedMultiplier > 2f ? "GROWTH: 6X [B]" : "GROWTH: 1X [B]";
            if (dronesButtonLabel != null)
                dronesButtonLabel.text = env.dronesPatrolEnabled ? "DRONES: ON [N]" : "DRONES: OFF [N]";
            if (arModeButtonLabel != null)
                arModeButtonLabel.text = env.arSpatialMode ? "MODE: AR [V]" : "MODE: VR [V]";

            if (telemetryText != null)
            {
                int activeStage = lift != null ? Mathf.Clamp(lift.currentTargetLevel - 1, 0, 3) : 0;
                string lvlText = lift != null ? $"S{lift.currentTargetLevel} ({lift.levelHeights[lift.currentTargetLevel]:0.0}m)" : "G";
                telemetryText.text =
                    $"SINGLE-OPERATOR VERTICAL FARM — 4 LARGE STAGES | 40 BLOCKS | 1 HUMAN OPERATOR\n" +
                    $"COLUMN LIFT: {lvlText} | TANK: {(env.tankLevel * 100f):0}% | CURTAINS: {(env.curtainsClosed ? "CLOSED" : "OPEN")} | HARVEST: {env.harvestedPodCount} ({env.harvestedWeightKg:0.0}kg)\n" +
                    $"STAGE {activeStage + 1} SENSORS -> TEMP: {env.layerTempC[activeStage]:0.1}C  HUM: {env.layerHumidityPct[activeStage]:0}%  CO2: {env.layerCo2Ppm[activeStage]:0}ppm  MOIST: {env.layerMoisturePct[activeStage]:0}%  pH: {env.layerPh[activeStage]:0.1}  EC: {env.layerEc[activeStage]:0.1}\n" +
                    $"{env.inspectedBlockInfo}";
            }
        }
    }
}
