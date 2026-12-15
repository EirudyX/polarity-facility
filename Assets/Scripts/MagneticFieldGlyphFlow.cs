using UnityEngine;

namespace PolarityFacility
{
    public sealed class MagneticFieldGlyphFlow : MonoBehaviour
    {
        [SerializeField] private LineRenderer[] pulses;
        [SerializeField] private bool rings, outward;
        [SerializeField] private Color tint;

        private void LateUpdate()
        {
            float cycle = Time.unscaledTime * .85f;
            for (int i = 0; i < pulses.Length; i++)
            {
                LineRenderer pulse = pulses[i];
                float phase = Mathf.Repeat(cycle - i * .086f, 1);
                Color color = tint;
                color.a *= Mathf.SmoothStep(0, 1, Mathf.Sin(Mathf.PI * phase));
                pulse.startColor = pulse.endColor = color;
                if (rings)
                {
                    float scale = Mathf.Lerp(.28f, 1.24f, outward ? phase : 1 - phase);
                    pulse.transform.localScale = Vector3.one * scale;
                }
                else
                {
                    float tip = Mathf.Lerp(-.32f, .33f, phase);
                    pulse.SetPosition(0, Vector3.forward * Mathf.Max(-.32f, tip - .25f));
                    pulse.SetPosition(1, Vector3.forward * tip);
                }
            }
        }
    }
}
