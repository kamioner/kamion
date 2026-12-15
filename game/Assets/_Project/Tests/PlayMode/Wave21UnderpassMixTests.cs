using System.IO;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;

namespace Game.Tests
{
    public class Wave21UnderpassMixTests
    {
        // Synthetic fixture, geometry, speed and signal are WORKING_VALUE.
        const int Rate = 48000, Block = Rate / 20;

        static Transform Box(Transform root, float x)
        {
            var box = new GameObject("Soffit").transform;
            box.SetParent(root, false);
            box.localPosition = new Vector3(x, 3, 0);
            box.localScale = new Vector3(16, 6, 10);
            return box;
        }

        static float[] Input()
        {
            var pcm = new float[Block];
            for (int i = 0; i < Block; i++)
            {
                float t = i / (float)Rate;
                pcm[i] = 0.22f * Mathf.Sin(2 * Mathf.PI * 80 * t)
                       + 0.38f * Mathf.Exp(-240 * t) * Mathf.Sin(2 * Mathf.PI * 760 * t);
            }
            return pcm;
        }

        static float Peak(float[] pcm)
        {
            float peak = 0;
            foreach (float s in pcm) peak = Mathf.Max(peak, Mathf.Abs(s));
            return peak;
        }

        static void WriteWav(string path, float[] samples)
        {
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF".ToCharArray());
            w.Write(36 + samples.Length * 2);
            w.Write("WAVEfmt ".ToCharArray());
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write("data".ToCharArray());
            w.Write(samples.Length * 2);
            foreach (float sample in samples) w.Write((short)Mathf.RoundToInt(sample * 32767));
        }

        [Test]
        public void SameTrackBelowAndAbove()
        {
            var root = new GameObject("B539");
            try
            {
                var ambient = root.AddComponent<AmbientAudio>();
                ambient.ChannelGain = 0.37f;
                ambient.Interior = 0.65f;
                var ear = new GameObject("Ear").AddComponent<AudioListener>();
                ear.transform.SetParent(root.transform, false);
                var spans = new[] { Box(root.transform, -5), Box(root.transform, 5) };
                var mix = ambient.BindUnderpasses(ear, spans);
                Assert.AreSame(mix, ambient.BindUnderpasses(ear, spans));
                var input = Input();
                var csv = new System.Text.StringBuilder("level,x_m,wet_before,wet_after,peak_before,peak_after\n");
                string dir = System.Environment.GetEnvironmentVariable("B539_EVIDENCE");
                foreach (int y in new[] { 2, 8 })
                {
                    var dsp = new UnderpassMix.Reflections(Rate);
                    var track = new float[81 * Block];
                    string level = y == 2 ? "pod" : "po";
                    for (int k = -40; k <= 40; k++)
                    {
                        float x = k * 0.5f;
                        ear.transform.position = new Vector3(x, y, 0);
                        mix.Refresh();
                        var pcm = (float[])input.Clone();
                        dsp.Process(pcm, 1, mix.TargetWet);
                        float peak = Peak(pcm);
                        Assert.That(peak, Is.LessThanOrEqualTo(Peak(input)));
                        if (y == 8 || Mathf.Abs(x) >= 13)
                        {
                            Assert.Zero(dsp.Wet);
                            if (x != 13) CollectionAssert.AreEqual(input, pcm);
                        }
                        else if (Mathf.Abs(x) <= 10)
                        {
                            Assert.AreEqual(UnderpassMix.MaxWet, dsp.Wet);
                            Assert.AreNotEqual(input[100], pcm[100]);
                        }
                        csv.AppendLine(System.FormattableString.Invariant($"{level},{x},0,{dsp.Wet:R},{Peak(input):R},{peak:R}"));
                        pcm.CopyTo(track, (k + 40) * Block);
                    }
                    if (!string.IsNullOrEmpty(dir)) WriteWav(Path.Combine(dir, level + ".wav"), track);
                }
                Assert.AreEqual(0.37f, ambient.ChannelGain);
                Assert.AreEqual(0.65f, ambient.Interior);
                if (!string.IsNullOrEmpty(dir)) File.WriteAllText(Path.Combine(dir, "mix.csv"), csv.ToString());
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ReflectionsStayInTheirChannelAndDecay()
        {
            var dsp = new UnderpassMix.Reflections(Rate);
            var pcm = new float[Rate / 2];
            pcm[0] = 1;
            dsp.Process(pcm, 2, UnderpassMix.MaxWet);
            Assert.Greater(pcm[2 * 816], 0);
            for (int i = 1; i < pcm.Length; i += 2) Assert.Zero(pcm[i]);
            Assert.Zero(pcm[2 * 7008]);
        }
    }
}
