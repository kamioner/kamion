namespace Game.Gameplay
{
    /// <summary>One gate per fifth wheel. Feed it successive FifthWheel.Coupled values.</summary>
    public sealed class CouplingCueGate
    {
        private bool? _previous;

        /// <returns>True only for an observed open-to-closed transition.</returns>
        public bool Step(bool coupled)
        {
            bool closed = coupled && _previous == false;
            _previous = coupled;
            return closed;
        }

        /// <summary>Call before sampling a restored vehicle to establish a silent baseline.</summary>
        public void Reset() => _previous = null;
    }
}
