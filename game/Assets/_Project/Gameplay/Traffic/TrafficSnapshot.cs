using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Game.Gameplay.Traffic
{
    // One detached section per committed tick. All local keys include a tile revision.
    public sealed class TrafficSnapshot
    {
        public struct Lane
        {
            public string Tile;
            public int Revision, Directed, Index;
        }

        public struct Body
        {
            // Tile-local centre, Euler angles, linear and angular velocity, oriented box.
            public double X, Y, Z, Pitch, Yaw, Roll, Vx, Vy, Vz, Wx, Wy, Wz;
            public double Length, Width, Height;
        }

        public struct Inlet
        {
            public Lane Lane;
            public decimal Balance;
            public uint RandomState;
            public long Attempts, Refused;
        }

        public struct Signal
        {
            public Lane Lane;
            public int Connector;
            public TrafficPhase.Light Light;
            public long RemainingTicks;
            public bool Failed;
        }

        public sealed class Agent
        {
            public int Id;
            public uint RandomState;
            public TrafficProfiles.Kind Profile;
            public string Intent, StopReason;
            public double S, Speed, Acceleration;
            public long WaitingTicks, QuietTicks;
            public bool PlayerContact, Warned;
            public Body[] Bodies;
            // Primary lane first. Route includes the destination as its final entry.
            public Lane[] Occupied, Route;
            public TrafficPass.Phase Pass;
            public double SignalSeconds, ShiftSeconds;
            [XmlElement(Namespace = "urn:traffic:bus")] public TrafficBus.Phase Bus;
            public int Line, NextStop, Served, Skipped;
            public long ParkedAt;
            // Stable resource IDs scoped to the primary tile.
            public string Bay;
            public string[] Zones = Array.Empty<string>();
        }

        public int Version;
        public long Tick;
        public double GameSeconds, StepSeconds;
        public uint Seed, RandomState;
        public int NextId;
        public Inlet[] Inlets;
        public Signal[] Signals;
        public Agent[] Agents;

        public enum Status { Missing, Invalid, Loaded }

        public sealed class Result
        {
            public readonly TrafficSnapshot State;
            public readonly Dictionary<int, Agent> ById = new Dictionary<int, Agent>();
            public readonly Dictionary<Lane, List<int>> Lanes = new Dictionary<Lane, List<int>>();
            public readonly Dictionary<(string tile, string key), int> Bays = new Dictionary<(string, string), int>();
            public readonly Dictionary<(string tile, string key), int> Zones = new Dictionary<(string, string), int>();
            public readonly HashSet<int> ActiveContacts = new HashSet<int>();

            internal Result(TrafficSnapshot state) => State = state;

            public TrafficTick CreateTick()
            {
                var tick = new TrafficTick(Math.Max(1, ById.Count), State.StepSeconds);
                foreach (var a in State.Agents)
                    tick.Register(new TrafficTick.Agent(a.Id, a.S, a.Speed));
                // TrafficTick starts at zero. Session clock = State.Tick + tick.Tick.
                return tick;
            }
        }

        const int Current = 1;
        const int MaxBytes = 16 * 1024 * 1024; // WORKING_VALUE, section only
        static readonly XmlSerializer Codec = new XmlSerializer(typeof(TrafficSnapshot));

        public byte[] Encode()
        {
            if (!Valid()) throw new InvalidDataException("Invalid traffic session");
            using var stream = new MemoryStream();
            Codec.Serialize(stream, this);
            if (stream.Length > MaxBytes) throw new InvalidDataException("Traffic section too large");
            return stream.ToArray();
        }

        // Call after restoring the player and graph, before admitting any new traffic.
        // Publish only the returned replacement. Missing/invalid AI leaves the player untouched.
        public static Status Restore(byte[] section, Func<Lane, bool> current,
            Func<Agent, bool> conflictsWithPlayer, out Result result)
        {
            result = new Result(new TrafficSnapshot
            {
                Version = Current, NextId = 1, Agents = Array.Empty<Agent>(),
                Signals = Array.Empty<Signal>(), Inlets = Array.Empty<Inlet>()
            }); // Caller supplies the new session clock and seed on fallback.
            if (section == null) return Status.Missing;
            if (section.Length == 0 || section.Length > MaxBytes) return Status.Invalid;
            TrafficSnapshot state;
            try
            {
                using var reader = XmlReader.Create(new MemoryStream(section), new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxBytes
                });
                state = (TrafficSnapshot)Codec.Deserialize(reader);
                if (reader.MoveToContent() != XmlNodeType.None) return Status.Invalid;
            }
            catch (InvalidOperationException) { return Status.Invalid; }
            catch (XmlException) { return Status.Invalid; }
            if (state == null || !state.Valid()) return Status.Invalid;

            state.Inlets = Array.FindAll(state.Inlets, i => current(i.Lane));
            state.Signals = Array.FindAll(state.Signals, s => current(s.Lane));
            Array.Sort(state.Agents, (a, b) => a.Id.CompareTo(b.Id));
            var rebuilt = new Result(state);
            var kept = new List<Agent>();
            foreach (var a in state.Agents)
            {
                if (!Array.TrueForAll(a.Occupied, l => current(l)) ||
                    !Array.TrueForAll(a.Route, l => current(l)) || conflictsWithPlayer(a)) continue;
                string tile = a.Occupied[0].Tile;
                if ((a.Bay != null && rebuilt.Bays.ContainsKey((tile, a.Bay))) ||
                    Array.Exists(a.Zones, z => rebuilt.Zones.ContainsKey((tile, z)))) continue;

                kept.Add(a);
                rebuilt.ById.Add(a.Id, a);
                if (a.PlayerContact) rebuilt.ActiveContacts.Add(a.Id);
                if (a.Bay != null) rebuilt.Bays.Add((tile, a.Bay), a.Id);
                foreach (string zone in a.Zones) rebuilt.Zones.Add((tile, zone), a.Id);
                foreach (var lane in a.Occupied)
                {
                    if (!rebuilt.Lanes.TryGetValue(lane, out var ids))
                        rebuilt.Lanes.Add(lane, ids = new List<int>());
                    ids.Add(a.Id);
                }
            }
            state.Agents = kept.ToArray();
            foreach (var ids in rebuilt.Lanes.Values)
                ids.Sort((x, y) =>
                {
                    int order = rebuilt.ById[x].S.CompareTo(rebuilt.ById[y].S);
                    return order != 0 ? order : x.CompareTo(y);
                });
            result = rebuilt;
            return Status.Loaded;
        }

        static bool Finite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);
        static bool ValidLane(Lane l) => !string.IsNullOrWhiteSpace(l.Tile) &&
            l.Revision >= 0 && l.Directed >= 0 && l.Index >= 0;

        static bool ValidBody(Body b) =>
            b.Length > 0 && b.Width > 0 && b.Height > 0 &&
            Finite(b.Length) && Finite(b.Width) && Finite(b.Height) &&
            Finite(b.X) && Finite(b.Y) && Finite(b.Z) && Finite(b.Pitch) && Finite(b.Yaw) &&
            Finite(b.Roll) && Finite(b.Vx) && Finite(b.Vy) && Finite(b.Vz) &&
            Finite(b.Wx) && Finite(b.Wy) && Finite(b.Wz);

        bool Valid()
        {
            if (Version != Current || Tick < 0 || NextId <= 0 || !Finite(GameSeconds) ||
                GameSeconds < 0 || !Finite(StepSeconds) || StepSeconds <= 0 ||
                Agents == null || Inlets == null || Signals == null) return false;
            var inlets = new HashSet<Lane>();
            foreach (var i in Inlets)
                if (!ValidLane(i.Lane) || !inlets.Add(i.Lane) || i.Refused < 0 ||
                    i.Attempts < i.Refused || i.Balance >= 3600m) return false;
            var signals = new HashSet<(Lane, int)>();
            foreach (var s in Signals)
                if (!ValidLane(s.Lane) || s.Connector < 0 || !signals.Add((s.Lane, s.Connector)) ||
                    s.RemainingTicks < 0 || !Enum.IsDefined(typeof(TrafficPhase.Light), s.Light)) return false;
            var ids = new HashSet<int>();
            foreach (var a in Agents)
            {
                if (a == null || a.Id < 0 || a.Id >= NextId || !ids.Add(a.Id) ||
                    !Finite(a.S) || a.S < 0 || !Finite(a.Speed) || a.Speed < 0 || !Finite(a.Acceleration) ||
                    !Finite(a.SignalSeconds) || a.SignalSeconds < 0 || !Finite(a.ShiftSeconds) || a.ShiftSeconds < 0 ||
                    a.WaitingTicks < 0 || a.QuietTicks < 0 || a.ParkedAt < 0 || a.ParkedAt > Tick ||
                    a.Line < 0 || a.NextStop < 0 || a.Served < 0 || a.Skipped < 0 ||
                    !Enum.IsDefined(typeof(TrafficProfiles.Kind), a.Profile) ||
                    !Enum.IsDefined(typeof(TrafficBus.Phase), a.Bus) ||
                    !Enum.IsDefined(typeof(TrafficPass.Phase), a.Pass) ||
                    a.Bodies == null || a.Bodies.Length == 0 || !Array.TrueForAll(a.Bodies, ValidBody) ||
                    a.Occupied == null || a.Occupied.Length == 0 || !Array.TrueForAll(a.Occupied, ValidLane) ||
                    new HashSet<Lane>(a.Occupied).Count != a.Occupied.Length ||
                    a.Route == null || a.Route.Length == 0 || !Array.TrueForAll(a.Route, ValidLane) ||
                    a.Zones == null || Array.Exists(a.Zones, string.IsNullOrWhiteSpace) ||
                    new HashSet<string>(a.Zones).Count != a.Zones.Length ||
                    (a.Bay != null && string.IsNullOrWhiteSpace(a.Bay))) return false;
                if ((a.Pass == TrafficPass.Phase.MovingLeft || a.Pass == TrafficPass.Phase.MovingRight)
                    && a.Occupied.Length < 2) return false;
                if (a.Bus != TrafficBus.Phase.Driving && a.Profile != TrafficProfiles.Kind.RegionalBus) return false;
                if (a.Bus == TrafficBus.Phase.Dwelling && (a.Bay == null || a.Speed != 0)) return false;
            }
            return true;
        }
    }
}
