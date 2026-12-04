namespace UnityEngine
{
    static class Time
    {
        public static float time;
    }

    static class Mathf
    {
        public static float SmoothStep(float from, float to, float t)
        {
            t = System.Math.Clamp(t, 0f, 1f);
            t = t * t * (3f - 2f * t);
            return to * t + from * (1f - t);
        }
    }
}
