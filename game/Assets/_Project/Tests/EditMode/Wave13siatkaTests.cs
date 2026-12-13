using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave13siatkaTests
    {
        // Synthetic repeat, in base texels. Wire widths and texel density from ADR 0239.
        const int Width = 32, Height = 128;
        const float Area = 1f - (Width - 3) * (Height - 4f) / (Width * Height);

        static float[,] Mask(int phase)
        {
            var a = new float[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if ((x + phase) % Width < 3 || (y + phase * Height / Width) % Height < 4)
                        a[y, x] = 1f;
            return a;
        }

        static float[,] Box(float[,] a)
        {
            int h = a.GetLength(0), w = a.GetLength(1);
            var next = new float[Mathf.Max(1, h / 2), Mathf.Max(1, w / 2)];
            for (int y = 0; y < next.GetLength(0); y++)
                for (int x = 0; x < next.GetLength(1); x++)
                {
                    int i = 2 * y, j = 2 * x;
                    int r = (j + 1) % w, b = (i + 1) % h;
                    next[y, x] = (a[i, j] + a[i, r] + a[b, j] + a[b, r]) * 0.25f;
                }
            return next;
        }

        static double Coverage(float[,] a, float fade, bool msaa)
        {
            const int screen = 128;
            int h = a.GetLength(0), w = a.GetLength(1);
            double sum = 0;
            for (int y = 0; y < screen; y++)
                for (int x = 0; x < screen; x++)
                {
                    int i = y % h, j = x % w;
                    float alpha = a[i, j];
                    // Neighbour in the same 2x2 fragment quad, including single-texel mips.
                    float fw = Mathf.Abs(alpha - a[i, (x ^ 1) % w]) + Mathf.Abs(alpha - a[(y ^ 1) % h, j]);
                    float sharp = Mathf.Clamp01((alpha - 0.5f) / Mathf.Max(fw, 0.0001f) + 0.5f);
                    sum += FenceMeshCoverage.Alpha(sharp, alpha, fade,
                        FenceMeshCoverage.Noise(x + 0.5f, y + 0.5f), msaa);
                }
            return sum / (screen * screen);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FractionalPeriod_PreservesMeshAcrossBoxMips(bool msaa)
        {
            var phases = new float[Width + 1][,];
            for (int p = 0; p <= Width; p++)
                phases[p] = Mask(p);
            Assert.AreNotEqual(phases[0][0, 0], phases[Width / 2][0, 0]);

            for (int mip = 0; ; mip++)
            {
                float fade = FenceMeshCoverage.Fade((1 << mip) / 512f);
                double start = Coverage(phases[0], fade, msaa);
                double min = start, max = start;
                for (int p = 1; p <= Width; p++)
                {
                    double value = Coverage(phases[p], fade, msaa);
                    min = System.Math.Min(min, value);
                    max = System.Math.Max(max, value);
                    if (p == Width)
                        Assert.AreEqual(start, value, $"Full period, mip {mip}");
                }

                Debug.Log($"Fence msaa={msaa} mip={mip} fade={fade:F5} min={min:F8} max={max:F8}");
                // WORKING_VALUE: retain at least half the wire area during the cutoff transition.
                double floor = fade == 1f ? Area - 0.02 : Area / 2;
                double empty = Coverage(new float[phases[0].GetLength(0), phases[0].GetLength(1)], fade, msaa);
                Assert.AreEqual(0d, empty, $"Empty mask, mip {mip}");
                Assert.Less(empty, floor);
                Assert.GreaterOrEqual(min, floor, $"Mesh vanished, mip {mip}");
                if (fade == 1f)
                    Assert.LessOrEqual(max, Area + 0.02, $"Excess far coverage, mip {mip}");
                if (phases[0].Length == 1) break;
                for (int p = 0; p <= Width; p++)
                    phases[p] = Box(phases[p]);
            }
        }
    }
}
