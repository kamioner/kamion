using System;
using System.Collections.Generic;
using System.IO;
using Game.Core.Settings;
using UnityEngine;

namespace Game.Core
{
    public static class RouteBookmarkStore
    {
        public enum SaveStage { Prepared, Published }

        // Only the canonical file is committed. A restart can ignore any leftover directories.
        public static void Save(string profileDirectory, string[] stopIds, int visitIndex,
            Action<SaveStage> onStage = null)
        {
            if (string.IsNullOrWhiteSpace(profileDirectory))
                throw new ArgumentException(nameof(profileDirectory));
            var profile = Path.GetFullPath(profileDirectory);
            if (!Directory.Exists(profile)) throw new DirectoryNotFoundException(profile);

            var staging = Path.Combine(profile, ".route-" + Guid.NewGuid().ToString("N"));
            var source = Path.Combine(staging, RouteBookmark.FileName);
            var target = Path.Combine(profile, RouteBookmark.FileName);
            Directory.CreateDirectory(staging);
            try
            {
                RouteBookmark.Save(staging, stopIds, visitIndex);
                onStage?.Invoke(SaveStage.Prepared);
                if (File.Exists(target))
                    File.Replace(source, target, null);
                else
                    File.Move(source, target);
                onStage?.Invoke(SaveStage.Published);
            }
            finally
            {
                // Cleanup must never mask the commit result or remove another writer's files.
                try
                {
                    File.Delete(source);
                    Directory.Delete(staging);
                }
                catch (System.IO.IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>Version 1 uses metres in streamer anchor order and yaw in degrees clockwise from north.</summary>
    [Serializable]
    public sealed class DriveCheckpoint
    {
        public const int CurrentVersion = 1;
        public int version;
        public string regionId, roadId, tripId;
        public int lane;
        public Member tractor, trailer;

        // Optional v1 extension. Direction is the ordered edge regionId -> nextRegionId.
        // Zero means no itinerary, including documents written before this extension.
        public int visitNumber;
        public string nextRegionId;

        public bool TryRestoreVisit(IReadOnlyList<string> route, out int visitIndex, out string nextId)
        {
            visitIndex = -1;
            nextId = null;
            if (!IsValid || route == null || visitNumber <= 0 || visitNumber >= route.Count ||
                route[visitNumber - 1] != regionId || route[visitNumber] != nextRegionId) return false;
            visitIndex = visitNumber - 1;
            nextId = nextRegionId;
            return true;
        }

        [Serializable]
        public struct Member
        {
            public double east, north, height, yawDegrees;

            internal bool Valid => Finite(east) && Finite(north) && Finite(height) && Finite(yawDegrees);

            internal Vector3 Local(Origin origin) => new Vector3(
                (float)(east - origin.east), (float)(height - origin.height), (float)(north - origin.north));
        }

        // WorldStreamer.AnchorX/Y/Z. FloatingOrigin.TotalOffset is only a float diagnostic.
        public readonly struct Origin
        {
            public readonly double east, north, height;

            public Origin(double east, double north, double height)
            {
                if (!Finite(east) || !Finite(north) || !Finite(height))
                    throw new ArgumentException("Invalid world anchor.");
                this.east = east;
                this.north = north;
                this.height = height;
            }

            public Member Capture(Vector3 local, double yawDegrees)
            {
                var member = new Member
                {
                    east = east + local.x, north = north + local.z, height = height + local.y,
                    yawDegrees = yawDegrees
                };
                if (!member.Valid) throw new ArgumentException("Invalid vehicle pose.");
                return member;
            }
        }

        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);

        public bool IsValid => version == CurrentVersion && !string.IsNullOrWhiteSpace(regionId)
            && !string.IsNullOrWhiteSpace(roadId) && !string.IsNullOrWhiteSpace(tripId)
            && tractor.Valid && trailer.Valid
            && (visitNumber == 0 ? string.IsNullOrEmpty(nextRegionId)
                : visitNumber > 0 && !string.IsNullOrWhiteSpace(nextRegionId) && nextRegionId != regionId);

        // Translation leaves both headings unchanged. Never return only half of the rig.
        public bool TryRestore(Origin origin, out Vector3 tractorLocal, out Vector3 trailerLocal)
        {
            tractorLocal = trailerLocal = default;
            if (!IsValid) return false;
            var a = tractor.Local(origin);
            var b = trailer.Local(origin);
            if (!Finite(a) || !Finite(b)) return false;
            tractorLocal = a;
            trailerLocal = b;
            return true;
        }

        public string ToJson()
        {
            if (!IsValid) throw new InvalidOperationException("Invalid drive checkpoint.");
            return JsonUtility.ToJson(this);
        }

        // JsonUtility silently defaults missing coordinates to zero.
        static bool Complete(object value) => value is Dictionary<string, object> fields
            && Number(fields, nameof(Member.east)) && Number(fields, nameof(Member.north))
            && Number(fields, nameof(Member.height)) && Number(fields, nameof(Member.yawDegrees));

        static bool Number(Dictionary<string, object> fields, string key) =>
            fields.TryGetValue(key, out var value) && value is double d && Finite(d);

        public static bool TryFromJson(string json, out DriveCheckpoint checkpoint)
        {
            checkpoint = null;
            var fields = UserJson.ReadObjectOrNull(json);
            if (fields == null || !fields.TryGetValue(nameof(version), out var v) || !(v is double n)
                || n != CurrentVersion || !fields.TryGetValue(nameof(lane), out var l) || !(l is double index)
                || !(index >= int.MinValue && index <= int.MaxValue) || index != Math.Truncate(index)
                || !fields.TryGetValue(nameof(tractor), out var a) || !Complete(a)
                || !fields.TryGetValue(nameof(trailer), out var b) || !Complete(b)) return false;

            bool hasVisit = fields.TryGetValue(nameof(visitNumber), out var number);
            if (hasVisit != fields.TryGetValue(nameof(nextRegionId), out var next) ||
                (hasVisit && (!(number is double count) || count < 0 || count > int.MaxValue ||
                    count != Math.Truncate(count) || !(next is string)))) return false;

            try
            {
                var candidate = JsonUtility.FromJson<DriveCheckpoint>(json);
                if (candidate == null || !candidate.IsValid) return false;
                if (hasVisit && (candidate.visitNumber != (double)number || candidate.nextRegionId != (string)next))
                    return false;
                checkpoint = candidate;
                return true;
            }
            catch (ArgumentException) { return false; }
        }
    }
}
