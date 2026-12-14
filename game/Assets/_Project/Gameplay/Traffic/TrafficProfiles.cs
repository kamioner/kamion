using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    public static class TrafficProfiles
    {
        public enum Kind { Car, Van, Truck, RegionalBus }

        // SI, WORKING_VALUE for generated scenarios. Truck length includes the trailer.
        public struct Profile
        {
            public Kind Type;
            public float Length, Width, Height, MassKg, PeakAxleKg;
            public float MaxSpeed, Acceleration, Braking;
            // Rigid rear axle (truck hitch) to nose, hitch to bogie and trailer nose overhang.
            public float Nose, Drawbar, TrailerFront;

            public bool Valid =>
                Type >= Kind.Car && Type <= Kind.RegionalBus &&
                Positive(Length) && Positive(Width) && Positive(Height) &&
                Positive(MassKg) && Positive(PeakAxleKg) && PeakAxleKg <= MassKg &&
                Positive(MaxSpeed) && Positive(Acceleration) && Positive(Braking) &&
                Positive(Nose) && Nose < Length &&
                (Type == Kind.Truck
                    ? Positive(Drawbar) && Positive(TrailerFront) && TrailerFront < Nose &&
                      Nose + Drawbar < Length
                    : Drawbar == 0 && TrailerFront == 0);

            static bool Positive(float value) => value > 0 && !float.IsInfinity(value);

            // Route supplies the HGV time window evaluated at expected entry.
            public bool CanEnter(float maxLength, float maxWidth, float maxHeight,
                float maxKg, float maxAxleKg, bool noTruck, bool hgvWindowOpen) =>
                Valid && Length <= maxLength && Width <= maxWidth && Height <= maxHeight &&
                MassKg <= maxKg && PeakAxleKg <= maxAxleKg &&
                (Type != Kind.Truck || (!noTruck && hgvWindowOpen));

            public float BrakingDistance(float speed) => speed * speed / (2 * Braking);

            public Outline Start(TrafficTick traffic, TrafficTick.Agent agent, Vector2 pivot, Vector2 heading)
            {
                if (!Valid) throw new InvalidOperationException("Incomplete traffic profile.");
                var outline = new Outline(this, pivot, heading);
                traffic.Register(agent);
                return outline;
            }
        }

        public static readonly Profile Car = new Profile {
            Type = Kind.Car, Length = 4.5f, Width = 1.8f, Height = 1.5f, Nose = 3.5f,
            MassKg = 1500, PeakAxleKg = 900, MaxSpeed = 36, Acceleration = 3, Braking = 6 };
        public static readonly Profile Van = new Profile {
            Type = Kind.Van, Length = 6, Width = 2.1f, Height = 2.7f, Nose = 4.6f,
            MassKg = 3500, PeakAxleKg = 2100, MaxSpeed = 30, Acceleration = 2, Braking = 5 };
        public static readonly Profile Truck = new Profile {
            Type = Kind.Truck, Length = 16.5f, Width = 2.55f, Height = 4, Nose = 4.5f,
            Drawbar = 8, TrailerFront = 1.6f, MassKg = 40000, PeakAxleKg = 11500,
            MaxSpeed = 23, Acceleration = 1, Braking = 4 };
        public static readonly Profile RegionalBus = new Profile {
            Type = Kind.RegionalBus, Length = 12, Width = 2.55f, Height = 3.4f, Nose = 8.5f,
            MassKg = 18000, PeakAxleKg = 11000, MaxSpeed = 25, Acceleration = 1.3f, Braking = 4.5f };

        public readonly struct Body
        {
            public readonly Vector2 Front, Rear, HalfWidth;
            internal Body(Vector2 front, Vector2 rear, Vector2 forward, float width)
            {
                Front = front;
                Rear = rear;
                HalfWidth = new Vector2(-forward.y, forward.x) * (width * .5f);
            }
        }

        public sealed class Outline
        {
            readonly Profile profile;
            public Body Lead { get; private set; }
            public Body Tail { get; private set; }
            public Vector2 RearAxle { get; private set; }

            internal Outline(Profile profile, Vector2 pivot, Vector2 heading)
            {
                this.profile = profile;
                RearAxle = pivot - heading.normalized * profile.Drawbar;
                Sample(pivot, heading);
            }

            // XZ, once per fixed step. Project the previous bogie onto the hitch
            // constraint along the rolling direction (low-speed, no lateral slip).
            public void Sample(Vector2 pivot, Vector2 heading)
            {
                var forward = heading.normalized;
                if (forward == Vector2.zero) throw new ArgumentException(nameof(heading));
                var nose = pivot + forward * profile.Nose;
                if (profile.Type != Kind.Truck)
                {
                    RearAxle = pivot;
                    Lead = Tail = new Body(nose, nose - forward * profile.Length, forward, profile.Width);
                    return;
                }

                var axis = (pivot - RearAxle).normalized;
                if (axis == Vector2.zero) throw new InvalidOperationException("Degenerate trailer axis.");
                RearAxle = pivot - axis * profile.Drawbar;
                Lead = new Body(nose, pivot, forward, profile.Width);
                Tail = new Body(pivot + axis * profile.TrailerFront,
                    pivot - axis * (profile.Length - profile.Nose), axis, profile.Width);
            }
        }
    }
}
