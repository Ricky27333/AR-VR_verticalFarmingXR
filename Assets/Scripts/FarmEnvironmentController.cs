using System.Collections.Generic;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Controls the smart vertical farm's controlled-environment systems:
    /// one-button & auto-climate retractable green shade curtains/mats,
    /// overhead tank irrigation + leaf wetness, per-layer LED grow lights,
    /// sensor telemetry, harvest counter, spatial audio, and VR/AR Digital-Twin mode.
    /// </summary>
    public class FarmEnvironmentController : MonoBehaviour
    {
        public static FarmEnvironmentController Instance { get; private set; }

        [Header("Curtains / Green Shade Mats")]
        public bool curtainsClosed = false;
        public bool autoClimateMode = false;
        public float curtainSpeed = 1.8f;
        public List<Transform> sideCurtainMats = new List<Transform>();
        public List<Transform> roofCurtainMats = new List<Transform>();

        [Header("Irrigation & Overhead Tank")]
        public bool irrigationActive = true;
        public Transform tankWaterColumn;
        public List<ParticleSystem> mistEmitters = new List<ParticleSystem>();
        public List<Renderer> irrigationPipeRenderers = new List<Renderer>();
        public Material cropLeavesMaterial;
        [Range(0.2f, 1.0f)] public float tankLevel = 0.88f;

        [Header("Controlled-Environment Layer Lights & Sensors")]
        public bool growLightsOn = true;
        public List<Renderer> growLightRingRenderers = new List<Renderer>();
        public List<Renderer> sensorStatusLedRenderers = new List<Renderer>();
        public List<VerticalBlockSensorNode> blockSensors = new List<VerticalBlockSensorNode>();

        [Header("VR / AR Spatial & Digital Twin Mode")]
        public bool arSpatialMode = false;
        public GameObject outdoorGroundObj;
        public GameObject arGridFloorObj;
        public GameObject digitalTwinRoot;
        public Transform digitalTwinLifterMarker;
        public Material vrSkyboxMaterial;

        [Header("Harvest Tracking")]
        public int harvestedPodCount = 0;
        public float harvestedWeightKg = 0f;
        public string inspectedBlockInfo = "Aim probe / press [F] at any block or crop pod";

        [Header("Spatial Audio Sources")]
        public Transform tankAudioAnchor;
        public Transform centerAudioAnchor;
        private AudioSource _waterAudio;
        private AudioSource _ambienceAudio;
        private AudioSource _sfxAudio;
        private AudioClip _harvestClip;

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
            SetupProceduralAudio();
        }

        private void SetupProceduralAudio()
        {
            if (tankAudioAnchor != null)
            {
                _waterAudio = tankAudioAnchor.gameObject.AddComponent<AudioSource>();
                _waterAudio.clip = FarmAudioSynthesizer.CreateHumClip("WaterFlow", 145f, 0.85f, 2.0f);
                _waterAudio.loop = true;
                _waterAudio.spatialBlend = 1.0f;
                _waterAudio.maxDistance = 32f;
                _waterAudio.volume = irrigationActive ? 0.25f : 0.03f;
                _waterAudio.Play();
            }

            Transform ambHost = centerAudioAnchor != null ? centerAudioAnchor : transform;
            _ambienceAudio = ambHost.gameObject.AddComponent<AudioSource>();
            _ambienceAudio.clip = FarmAudioSynthesizer.CreateHumClip("FarmFans", 92f, 0.45f, 2.0f);
            _ambienceAudio.loop = true;
            _ambienceAudio.spatialBlend = 0.2f;
            _ambienceAudio.volume = 0.14f;
            _ambienceAudio.Play();

            _sfxAudio = ambHost.gameObject.AddComponent<AudioSource>();
            _sfxAudio.spatialBlend = 0f;
            _sfxAudio.volume = 0.35f;
            _harvestClip = FarmAudioSynthesizer.CreateChimeClip("HarvestPop", 520f, 780f, 0.28f);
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
            if (autoClimateMode)
            {
                // Auto close green shade curtains if upper layer warms up, open if cool
                if (layerTempC[3] > 25.0f && !curtainsClosed) curtainsClosed = true;
                else if (layerTempC[3] < 23.6f && curtainsClosed) curtainsClosed = false;
            }

            float target = curtainsClosed ? 1f : 0f;
            if (!Mathf.Approximately(_curtainBlend, target))
            {
                _curtainBlend = Mathf.MoveTowards(_curtainBlend, target, Time.deltaTime * curtainSpeed);
                ApplyCurtainPose(_curtainBlend);
            }

            if (_ambienceAudio != null)
            {
                // Dampen ambient sound slightly when green curtains close
                _ambienceAudio.volume = Mathf.Lerp(0.16f, 0.07f, _curtainBlend);
            }
            if (_waterAudio != null)
            {
                _waterAudio.volume = irrigationActive ? 0.25f : 0.02f;
            }

            SimulateEnvironment(Time.deltaTime);
            UpdateDigitalTwin();
        }

        public void ToggleCurtains()
        {
            autoClimateMode = false;
            curtainsClosed = !curtainsClosed;
        }

        public void ToggleAutoClimate()
        {
            autoClimateMode = !autoClimateMode;
        }

        public void SetCurtainsClosed(bool closed)
        {
            autoClimateMode = false;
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

        public void RegisterHarvest(float weightKg)
        {
            harvestedPodCount++;
            harvestedWeightKg += weightKg;
            if (_sfxAudio != null && _harvestClip != null)
            {
                _sfxAudio.PlayOneShot(_harvestClip);
            }
        }

        private void ApplyCurtainPose(float blend)
        {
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

            if (cropLeavesMaterial != null)
            {
                cropLeavesMaterial.SetFloat("_Smoothness", irrigationActive ? 0.66f : 0.25f);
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
            if (digitalTwinRoot != null) digitalTwinRoot.SetActive(true); // Always visible on workbench pedestal, enhanced in AR

            if (arSpatialMode)
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientLight = new Color(0.24f, 0.30f, 0.36f);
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

        private void UpdateDigitalTwin()
        {
            if (digitalTwinLifterMarker != null && CentralPoleLifter.Instance != null && CentralPoleLifter.Instance.platformRoot != null)
            {
                var lp = digitalTwinLifterMarker.localPosition;
                lp.y = CentralPoleLifter.Instance.platformRoot.position.y * 0.05f;
                digitalTwinLifterMarker.localPosition = lp;
            }

            foreach (var node in blockSensors)
            {
                if (node == null || node.digitalTwinMiniRenderer == null) continue;
                Color c = irrigationActive
                    ? Color.Lerp(new Color(0.1f, 0.75f, 0.45f), new Color(0.15f, 0.98f, 0.88f), node.healthScore)
                    : new Color(0.95f, 0.65f, 0.12f);
                node.digitalTwinMiniRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_EmissionColor", arSpatialMode ? c * 1.4f : c * 0.4f);
                node.digitalTwinMiniRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void SimulateEnvironment(float dt)
        {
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

            float pulse = irrigationActive ? (0.65f + 0.35f * Mathf.Sin(Time.time * 3.5f)) : 0.08f;
            Color pipeEmit = irrigationActive
                ? new Color(0.05f, (arSpatialMode ? 0.85f : 0.55f) * pulse, (arSpatialMode ? 1.25f : 0.85f) * pulse)
                : Color.black;
            foreach (var r in irrigationPipeRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", pipeEmit);
                r.SetPropertyBlock(_mpb);
            }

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
