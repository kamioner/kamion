using System;

namespace UnityEngine
{
    static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Cos(float radians) => MathF.Cos(radians);
    }

    // Rotation is compiled with WiperDrive but unused by the timing probe.
    public readonly struct Vector3
    {
        public readonly float x, y, z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public Vector3 normalized
        {
            get
            {
                float length = MathF.Sqrt(x * x + y * y + z * z);
                return length > 1e-5f ? new Vector3(x / length, y / length, z / length) : default;
            }
        }

        public static Vector3 up => throw new NotSupportedException();
    }

    public struct Quaternion
    {
        public static Quaternion AngleAxis(float angle, Vector3 axis) => throw new NotSupportedException();
    }
}
