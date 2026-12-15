namespace Game.Vehicle.Physics
{
    /// <summary>Time history of yellow-line pressure at the coupling. One writer per fixed
    /// step, independent taps at the trailer axles. No allocations during stepping.</summary>
    public sealed class ServiceLine
    {
        // WORKING_VALUE: straight kingpin-to-axle runs, effective propagation speed [m/s].
        public static double DelaySeconds(double positionZ) => System.Math.Abs(positionZ) / 340.0;

        // 128 fixed steps cover the tridem even at 1 kHz.
        const int Capacity = 128;
        readonly double[] _time = new double[Capacity];
        readonly double[] _pressure = new double[Capacity];
        int _head, _count;
        double _initial;

        public void Reset(double pressure)
        {
            _initial = pressure;
            _head = _count = 0;
            Push(0, pressure);
        }

        public void Push(double dt, double pressure)
        {
            double end = (_count == 0 ? 0 : _time[_head]) + dt;
            _head = (_head + 1) % Capacity;
            _time[_head] = end;
            _pressure[_head] = pressure;
            if (_count < Capacity) _count++;
        }

        // Input is already filtered by the tractor valve. Interpolate its end-of-step
        // samples at the retarded time, never across the start of the first step.
        public double Read(double age)
        {
            double t = _time[_head] - age;
            int hi = _head;
            if (age <= 0) return _pressure[hi];
            for (int i = 1; i < _count; i++)
            {
                int lo = (hi + Capacity - 1) % Capacity;
                if (t >= _time[lo])
                {
                    double f = (t - _time[lo]) / (_time[hi] - _time[lo]);
                    return _pressure[lo] + f * (_pressure[hi] - _pressure[lo]);
                }
                hi = lo;
            }
            return _count == Capacity ? _pressure[hi] : _initial;
        }

        public ServiceLine() => Reset(0);
    }
}
