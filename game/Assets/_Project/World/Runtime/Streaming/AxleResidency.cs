using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>Reusable tile indices for one axle sample. Check IsProtected before scheduling an unload.</summary>
    public sealed class AxleResidency
    {
        readonly TileGraph graph;
        readonly List<int> tractor = new List<int>();
        readonly List<int> trailer = new List<int>();
        readonly List<int> occupied = new List<int>();

        public AxleResidency(TileGraph graph) => this.graph = graph;

        public IReadOnlyList<int> Tractor => tractor;
        public IReadOnlyList<int> Trailer => trailer;
        public IReadOnlyList<int> Protected => occupied;
        public bool IsProtected(int tile) => occupied.Contains(tile);

        /// <summary>EPSG:2180 metres. Views stay valid until the next update. Omit trailer axes after detaching.</summary>
        public void Update(IReadOnlyList<(double x, double y)> tractorAxles,
                           IReadOnlyList<(double x, double y)> trailerAxles = null)
        {
            tractor.Clear();
            trailer.Clear();
            occupied.Clear();
            // Graph order makes results stable and includes every tile touching a shared edge or corner.
            for (int tile = 0; tile < graph.Count; tile++)
            {
                bool cab = Touches(tile, tractorAxles);
                bool load = trailerAxles != null && Touches(tile, trailerAxles);
                if (cab) tractor.Add(tile);
                if (load) trailer.Add(tile);
                if (cab || load) occupied.Add(tile);
            }
        }

        bool Touches(int tile, IReadOnlyList<(double x, double y)> axles)
        {
            for (int i = 0; i < axles.Count; i++)
            {
                var point = axles[i];
                if (graph.Contains(tile, point.x, point.y)) return true;
            }
            return false;
        }
    }
}
