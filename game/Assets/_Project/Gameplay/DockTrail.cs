using System;

namespace Game.Gameplay
{
    /// <summary>Last 50 m travelled by the rear axle, in map metres. One buffer per driving scene.</summary>
    public sealed class DockTrail
    {
        public readonly struct Point
        {
            public readonly double X, Y, Z;
            public Point(double x, double y, double z) { X = x; Y = y; Z = z; }
            public static Point Between(Point a, Point b, double t) => new Point(
                a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }

        public readonly struct Axle
        {
            public readonly Point Left, Right;
            public Point Centre => Point.Between(Left, Right, 0.5);
            public Axle(Point left, Point right) { Left = left; Right = right; }

            public double Distance(Axle other)
            {
                double x = Centre.X - other.Centre.X, z = Centre.Z - other.Centre.Z;
                return Math.Sqrt(x * x + z * z);
            }

            // Sign of displacement along the trailer, independent of gear or steering input.
            public bool ForwardFrom(Axle previous) =>
                (Centre.Z - previous.Centre.Z) * (Right.X - Left.X) >
                (Centre.X - previous.Centre.X) * (Right.Z - Left.Z);
        }

        public struct Sample
        {
            public Axle Wheels;
            public double Metres;
            public bool Correction;
            public double Gap;
            public int Side; // -1 left, +1 right, 0 no obstacle in range
        }

        public const int RangeM = 50;
        const double StepM = 0.125, ChangeM = 0.375, JumpM = 2; // WORKING_VALUE, per physics step
        // At most 400 full intervals, one clipped start and a final partial interval.
        readonly Sample[] samples = new Sample[(int)(RangeM / StepM) + 2];
        int first, turn;
        double run;
        bool forward, reversing;
        public int Count { get; private set; }
        public Sample this[int i] => i >= 0 && i < Count ? samples[Index(i)] : throw new ArgumentOutOfRangeException();
        int Index(int i) => (first + i) % samples.Length;
        public double Length => Count < 2 ? 0 : this[Count - 1].Metres - this[0].Metres;

        public void Clear()
        {
            first = Count = turn = 0;
            run = 0;
            forward = reversing = false;
        }

        public bool NeedsSample(Axle wheels) => Count == 0 || wheels.Distance(this[Count - 1].Wheels) >= StepM;

        // 'last' is used once, at confirmation, for the remaining fraction of a step.
        public void Record(Axle wheels, double leftGap = double.PositiveInfinity,
            double rightGap = double.PositiveInfinity, bool last = false)
        {
            var previous = Count > 0 ? this[Count - 1] : default;
            double step = Count > 0 ? wheels.Distance(previous.Wheels) : 0;
            if (step > JumpM) Clear();
            if (Count > 0 && step < (last ? 0.001 : StepM)) return;
            double at = 0;
            if (Count > 0)
            {
                at = previous.Metres + step;
                bool ahead = wheels.ForwardFrom(previous.Wheels);
                if (ahead != forward)
                {
                    forward = ahead;
                    run = 0;
                    turn = Index(Count - 1);
                }
                run += step;
                if (run >= ChangeM)
                {
                    if (forward && reversing) samples[turn].Correction = true;
                    reversing = !forward;
                }

                double start = at - RangeM;
                while (Count > 1 && this[1].Metres <= start)
                {
                    first = Index(1);
                    Count--;
                }
                if (this[0].Metres < start)
                {
                    var a = this[0];
                    var b = this[1];
                    double t = (start - a.Metres) / (b.Metres - a.Metres);
                    // Do not move an old correction or obstacle along with the cut.
                    samples[first] = new Sample
                    {
                        Metres = start,
                        Wheels = new Axle(Point.Between(a.Wheels.Left, b.Wheels.Left, t),
                            Point.Between(a.Wheels.Right, b.Wheels.Right, t))
                    };
                }
            }
            double gap = Math.Min(leftGap, rightGap);
            samples[Index(Count)] = new Sample
            {
                Wheels = wheels, Metres = at, Gap = gap,
                Side = !double.IsFinite(gap) ? 0 : leftGap <= rightGap ? -1 : 1
            };
            Count++;
        }

        // Lateral distance from a wheel centre. On an open yard use the painted bay, only once both wheels are inside.
        public bool Tightest(DockEnvelope.Footprint dock, out Point point, out double metres, out bool line)
        {
            point = default;
            metres = double.PositiveInfinity;
            line = true;
            double c = Math.Cos(dock.Yaw), s = Math.Sin(dock.Yaw);
            for (int i = 0; i < Count; i++)
            {
                var sample = this[i];
                var w = sample.Wheels;
                if (sample.Side != 0)
                {
                    if (line || sample.Gap < metres)
                    {
                        point = sample.Side < 0 ? w.Left : w.Right;
                        metres = sample.Gap;
                        line = false;
                    }
                    continue;
                }
                if (!line) continue;
                double left = Margin(w.Left), right = Margin(w.Right);
                double gap = Math.Min(left, right);
                if (gap >= 0 && gap < metres)
                {
                    point = left <= right ? w.Left : w.Right;
                    metres = gap;
                }
            }
            return double.IsFinite(metres);

            double Margin(Point p)
            {
                double x = p.X - dock.X, z = p.Z - dock.Z;
                return Math.Abs(s * x + c * z) <= dock.Length / 2
                    ? dock.Width / 2 - Math.Abs(c * x - s * z) : -1;
            }
        }
    }
}
