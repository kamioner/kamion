namespace Game.Gameplay
{
    public readonly struct GateRedirect
    {
        public enum State { NoData, WrongGate, CorrectGate }

        public State Status { get; }
        public string Hint { get; }
        public (double East, double North, double Height)? NavigationPoint { get; }
        public bool DockMatches => Status == State.CorrectGate;

        GateRedirect(State status, string hint, CompanyDirectory.Gate destination)
        {
            Status = status;
            Hint = hint;
            NavigationPoint = destination?.GlobalPosition;
        }

        public static GateRedirect Evaluate(CompanyDirectory directory,
            (string Region, string Company, string Gate) target,
            (string Region, string Company, string Gate) encountered)
        {
            if (directory == null ||
                !directory.TryGetGate(target.Region, target.Company, target.Gate, out var destination))
                return new GateRedirect(State.NoData, "Brak danych o bramie docelowej.", null);

            if (target == encountered)
                return new GateRedirect(State.CorrectGate, string.Empty, destination);

            return new GateRedirect(State.WrongGate,
                $"To inny wjazd. Jedź do bramy {destination.GateId} firmy {destination.CompanyName}.",
                destination);
        }
    }
}
