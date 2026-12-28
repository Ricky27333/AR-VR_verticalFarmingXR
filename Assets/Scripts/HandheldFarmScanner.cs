using TMPro;
using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Handheld VR IoT Probe / Farm Tablet (XRGrabInteractable).
    /// Continuously scans the vertical farming block in front of its tip and updates its mini display + HUD.
    /// </summary>
    public class HandheldFarmScanner : MonoBehaviour
    {
        public Transform scanOrigin;
        public TMP_Text screenText;
        public LineRenderer laserLine;

        private void Update()
        {
            Transform origin = scanOrigin != null ? scanOrigin : transform;
            Vector3 start = origin.position;
            Vector3 dir = origin.forward;
            float dist = 10f;

            if (Physics.Raycast(start, dir, out RaycastHit hit, dist))
            {
                if (laserLine != null)
                {
                    laserLine.SetPosition(0, start);
                    laserLine.SetPosition(1, hit.point);
                }

                var node = hit.collider.GetComponentInParent<VerticalBlockSensorNode>();
                if (node != null)
                {
                    int layerIdx = Mathf.Clamp(Mathf.RoundToInt((hit.point.y - 2.2f) / 2.4f), 0, 3);
                    string summary = node.GetTelemetrySummary(layerIdx);
                    if (screenText != null) screenText.text = summary;
                    if (FarmEnvironmentController.Instance != null)
                        FarmEnvironmentController.Instance.inspectedBlockInfo = summary.Replace("\n", " | ");
                    return;
                }
            }
            else if (laserLine != null)
            {
                laserLine.SetPosition(0, start);
                laserLine.SetPosition(1, start + dir * 2.0f);
            }
        }
    }
}
