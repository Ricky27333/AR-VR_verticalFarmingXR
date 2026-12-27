using System.Collections.Generic;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Controls the smart vertical farm's controlled-environment systems:
    /// one-button retractable green shade curtains/mats, overhead tank irrigation,
    /// per-layer LED grow lights, per-layer IoT sensor telemetry, and VR/AR mode.
    /// </summary>
    public class FarmEnvironmentController : MonoBehaviour
    {
        public static FarmEnvironmentController Instance { get; private set; }

        [Header("Curtains / Green Shade Mats")]
        public bool curtainsClosed = false;
        public float curtainSpeed = 1.8f;
        public List<Transform> sideCurtainMats = new List<Transform>();
        public List<Transform> roofCurtainMats = new List<Transform>();

        [Header("Irrigation & Overhead Tank")]
        public bool irrigationActive = true;
        public Transform tankWaterColumn;
        public List<ParticleSystem> mistEmitters = new List<ParticleSystem>();
        public List<Renderer> irrigationPipeRenderers = new List<Renderer>();
        [Range(0.2f, 1.0f)] public float tankLevel = 0.88f;

        [Header("Controlled-Environment Layer Lights & Sensors")]
        public bool growLightsOn = true;
        public List<Renderer> growLightRingRenderers = new List<Renderer>();
        public List<Renderer> sensorStatusLedRenderers = new List<Renderer>();

        [Header("VR / AR Spatial Mode")]
        public bool arSpatialMode = false;
        public GameObject outdoorGroundObj;
        public GameObject arGridFloorObj;
        public Material vrSkyboxMaterial;

        // Live simulated per-layer telemetry (4 crop layers)
        public float[] layerTempC = { 23.4f, 24.1f, 24.8f, 25.3f };
        public float[] layerHumidityPct = { 68f, 65f, 63f, 61f };
        public float[] layerCo2Ppm = { 820f, 845f, 860f, 810f };
        public float[] layerMoisturePct = { 76f, 74f, 72f, 70f };
        public float[] layerPh = { 5.9f, 6.0f, 5.8f, 6.1f };
        public float[] layerEc = { 1.8f, 1.9f, 1.7f, 1.8f };

        private float _curtainBlend = 0f; // 0 = open, 1 = closed
        private MaterialPropertyBlock _mpb;
        private readonly Dictionary<Transform, Vector3> _sideClosedScales = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _sideClosedPos = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _roofClosedScales = new Dictionary<Transform, Vector3>();

        private void Awake()
        {
            Instance = this;
            _mpb = new MaterialPropertyBlock();
            CacheCurtainRestPoses();
        }

        private void Start()
        {
            _curtainBlend = curtainsClosed ? 1f : 0f;
            ApplyCurtainPose(_curtainBlend);
            ApplyIrrigationVisuals();
            ApplyGrowLights();
            ApplyARMode();
        }

        private void CacheCurtainRestPoses()
        {
            _sideClosedScales.Clear();
            _sideClosedPos.Clear();
            foreach (var t in sideCurtainMats)
            {
                if (t == null) continue;
                _sideClosedScales[t] = t.localScale;
                _sideClosedPos[t] = t.localPosition;
            }
            _roofClosedScales.Clear();
            foreach (var t in roofCurtainMats)
            {
                if (t == null) continue;
                _roofClosedScales[t] = t.localScale;
            }
        }

        private void Update()
        {
            float target = curtainsClosed ? 1f : 0f;
            if (!Mathf.Approximately(_curtainBlend, target))
            {
                _curtainBlend = Mathf.MoveTowards(_curtainBlend, target, Time.deltaTime * curtainSpeed);
                ApplyCurtainPose(_curtainBlend);
            }

            SimulateEnvironment(Time.deltaTime);
        }

        public void ToggleCurtains()
        {
            curtainsClosed = !curtainsClosed;
        }

        public void SetCurtainsClosed(bool closed)
        {
            curtainsClosed = closed;
        }

        public void ToggleIrrigation()
        {
            irrigationActive = !irrigationActive;
            ApplyIrrigationVisuals();
        }

        public void ToggleGrowLights()
        {
            growLightsOn = !growLightsOn;
            ApplyGrowLights();
        }

        public void ToggleARMode()
        {
            arSpatialMode = !arSpatialMode;
            ApplyARMode();
        }

        private void ApplyCurtainPose(float blend)
        {
            // Side green curtain mats retract upward to the top beam when open (blend -> 0)
            float scaleY = Mathf.Lerp(0.06f, 1.0f, blend);
            foreach (var t in sideCurtainMats)
            {
                if (t == null || !_sideClosedScales.TryGetValue(t, out var baseScale)) continue;
                var basePos = _sideClosedPos[t];
                float fullH = baseScale.y;
                float newH = fullH * scaleY;
                float topY = basePos.y + fullH * 0.5f;
                t.localScale = new Vector3(baseScale.x, newH, baseScale.z);
                t.localPosition = new Vector3(basePos.x, topY - newH * 0.5f, basePos.z);
            }

            // Roof canopy green mats slide/collapse along Z when open
            float scaleZ = Mathf.Lerp(0.05f, 1.0f, blend);
            foreach (var t in roofCurtainMats)
            {
                if (t == null || !_roofClosedScales.TryGetValue(t, out var baseScale)) continue;
                t.localScale = new Vector3(baseScale.x, baseScale.y, baseScale.z * scaleZ);
            }
        }

        private void ApplyIrrigationVisuals()
        {
            foreach (var ps in mistEmitters)
            {
                if (ps == null) continue;
                if (irrigationActive)
                {
                    if (!ps.isPlaying) ps.Play();
                }
                else
                {
                    if (ps.isPlaying) ps.Stop();
                }
            }
        }

        private void ApplyGrowLights()
        {
            Color emit = growLightsOn ? new Color(1.6f, 0.45f, 1.35f, 1f) : Color.black;
            Color baseCol = growLightsOn ? new Color(0.95f, 0.55f, 0.9f, 1f) : new Color(0.25f, 0.25f, 0.28f, 1f);
            foreach (var r in growLightRingRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", baseCol);
                _mpb.SetColor("_EmissionColor", emit);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void ApplyARMode()
        {
            if (outdoorGroundObj != null) outdoorGroundObj.SetActive(!arSpatialMode);
            if (arGridFloorObj != null) arGridFloorObj.SetActive(arSpatialMode);

            if (arSpatialMode)
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientLight = new Color(0.22f, 0.28f, 0.34f);
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.03f, 0.06f, 0.09f, 1f);
                }
            }
            else
            {
                if (vrSkyboxMaterial != null) RenderSettings.skybox = vrSkyboxMaterial;
                RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.48f);
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.Skybox;
                }
            }
        }

        private void SimulateEnvironment(float dt)
        {
            // Tank slowly cycles between 0.55 and 0.95 with recirculation pump
            if (irrigationActive)
            {
                tankLevel -= dt * 0.003f;
                if (tankLevel < 0.55f) tankLevel = 0.92f;
            }
            if (tankWaterColumn != null)
            {
                var s = tankWaterColumn.localScale;
                s.y = Mathf.Lerp(0.15f, 1.0f, tankLevel);
                tankWaterColumn.localScale = s;
            }

            // Pulse pipe emission when irrigation is active
            float pulse = irrigationActive ? (0.65f + 0.35f * Mathf.Sin(Time.time * 3.5f)) : 0.08f;
            Color pipeEmit = irrigationActive ? new Color(0.05f, 0.55f * pulse, 0.85f * pulse) : Color.black;
            foreach (var r in irrigationPipeRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", pipeEmit);
                r.SetPropertyBlock(_mpb);
            }

            // Update per-layer climate variables smoothly
            for (int i = 0; i < 4; i++)
            {
                float targetTemp = 22.5f + i * 0.6f + (growLightsOn ? 1.2f : 0f) + (curtainsClosed ? 0.8f : -0.5f) - (irrigationActive ? 0.7f : 0f);
                float targetHum = 54f + (curtainsClosed ? 12f : 0f) + (irrigationActive ? 9f : -4f) - i * 1.5f;
                float targetCo2 = curtainsClosed ? (880f + i * 15f) : (460f + i * 8f);
                float targetMoist = irrigationActive ? (76f - i * 1.2f) : (58f - i * 1.5f);

                layerTempC[i] = Mathf.Lerp(layerTempC[i], targetTemp, dt * 0.6f);
                layerHumidityPct[i] = Mathf.Lerp(layerHumidityPct[i], targetHum, dt * 0.6f);
                layerCo2Ppm[i] = Mathf.Lerp(layerCo2Ppm[i], targetCo2, dt * 0.6f);
                layerMoisturePct[i] = Mathf.Lerp(layerMoisturePct[i], targetMoist, dt * 0.6f);
            }

            // Sensor LEDs blink gently
            float ledGlow = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            Color ledCol = irrigationActive && growLightsOn
                ? new Color(0.1f, 1.2f * ledGlow, 0.35f)
                : new Color(1.1f * ledGlow, 0.7f, 0.1f);
            for (int i = 0; i < sensorStatusLedRenderers.Count; i++)
            {
                var r = sensorStatusLedRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", ledCol);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
