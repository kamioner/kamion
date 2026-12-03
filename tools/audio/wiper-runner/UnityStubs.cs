using System;

namespace UnityEngine
{
    static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Cos(float radians) => MathF.Cos(radians);
    }

    // Rotation is compiled with WiperDrive but unused by the timing probe.
    public struct Vector3
    {
        public static Vector3 up => throw new NotSupportedException();
    }

    public struct Quaternion
    {
        public static Quaternion AngleAxis(float angle, Vector3 axis) => throw new NotSupportedException();
    }
}
