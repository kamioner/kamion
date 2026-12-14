namespace Game.Gameplay
{
    // Fictional Zambrow dairy. IDs are WORKING_VALUE. Geometry and HGV access are UNVERIFIED.
    public static class DockModes
    {
        public enum Operation { Unknown, Receive, Dispatch }
        public enum Cargo { Unknown, TankerMilk, ChilledPallets }
        public enum Dock { Unknown, Yard, Ramp }

        // Direction relative to the plant.
        public enum Flow { None, Inbound, Outbound }

        public static bool TryResolve(Operation operation, Cargo cargo, Dock dock,
            out string placeId, out Flow direction)
        {
            switch (operation, cargo, dock)
            {
                case (Operation.Receive, Cargo.TankerMilk, Dock.Yard):
                    placeId = "zambrow.dairy.milk-yard";
                    direction = Flow.Inbound;
                    return true;
                case (Operation.Dispatch, Cargo.ChilledPallets, Dock.Ramp):
                    placeId = "zambrow.dairy.chilled-ramp";
                    direction = Flow.Outbound;
                    return true;
                default:
                    placeId = null;
                    direction = Flow.None;
                    return false;
            }
        }
    }
}
