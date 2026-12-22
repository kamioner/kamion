using UnityEngine;

namespace TruckSim.Audio
{
    /// <summary>One post-mix filter per listener. All acoustic parameters are WORKING_VALUE.</summary>
    [RequireComponent(typeof(AudioListener)), DisallowMultipleComponent]
    public sealed class UnderpassMix : MonoBehaviour
    {
        // Unit boxes centred below the deck, top face at the soffit. No physics triggers required.
        public Transform[] spans = System.Array.Empty<Transform>();
        public System.Func<Vector3, bool> HasDeckAbove;
        public const float MaxWet = 0.32f;
        volatile float target;
        volatile Reflections filter;
        public float TargetWet => target;

        void OnEnable()
        {
            ResetFilter();
            AudioSettings.OnAudioConfigurationChanged += OnConfigurationChanged;
        }

        void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnConfigurationChanged;
            target = 0;
            filter = null;
        }

        void OnConfigurationChanged(bool changed) => ResetFilter();
        void ResetFilter() => filter = new Reflections(Mathf.Max(1, AudioSettings.outputSampleRate));

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            Vector3 ear = transform.position;
            float coverage = spans.Length == 0 && HasDeckAbove?.Invoke(ear) == true ? 1f : 0f;
            foreach (var span in spans)
            {
                if (!span || !span.gameObject.activeInHierarchy) continue;
                Vector3 p = span.InverseTransformPoint(ear);
                if (p.y < -0.5f || p.y >= 0.5f) continue;
                float edge = 0.5f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
                coverage = Mathf.Max(coverage, Mathf.Clamp01(edge / 0.15f));
                if (coverage >= 1) break;
            }
            target = MaxWet * coverage;
        }

        void OnAudioFilterRead(float[] data, int channels) => filter?.Process(data, channels, target);

        // Convex mix of dry signal and early reflections. No feedback or per-block allocations.
        public sealed class Reflections
        {
            const int Stride = 8;
            readonly float[] history;
            readonly int first, second, third;
            readonly float step;
            int cursor, filled, layout;
            float wet;
            public float Wet => wet;

            public Reflections(int rate)
            {
                first = Mathf.Max(1, rate * 17 / 1000);
                second = Mathf.Max(1, rate * 39 / 1000);
                third = Mathf.Max(1, rate * 73 / 1000);
                history = new float[third * Stride];
                step = MaxWet / Mathf.Max(1, rate / 50);
            }

            float Tap(int delay, int channel)
            {
                if (filled < delay) return 0;
                int index = cursor - delay;
                return history[(index < 0 ? index + third : index) * Stride + channel];
            }

            public void Process(float[] data, int channels, float amount)
            {
                if (channels <= 0 || channels > Stride) return;
                if (layout != channels)
                {
                    layout = channels;
                    filled = 0;
                }
                amount = Mathf.Clamp(amount, 0, MaxWet);
                for (int i = 0; i < data.Length; i += channels)
                {
                    if (amount == 0 && wet == 0)
                    {
                        filled = 0;
                        return;
                    }
                    wet = Mathf.MoveTowards(wet, amount, step);
                    for (int c = 0; c < channels; c++)
                    {
                        float echo = 0.5f * Tap(first, c) + 0.3f * Tap(second, c) + 0.2f * Tap(third, c);
                        float dry = data[i + c];
                        history[cursor * Stride + c] = dry;
                        data[i + c] = dry + wet * (echo - dry);
                    }
                    if (++cursor == third) cursor = 0;
                    if (filled < third) filled++;
                }
            }
        }
    }
}
