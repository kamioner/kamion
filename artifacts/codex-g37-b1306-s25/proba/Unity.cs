using System;

namespace UnityEngine
{
    public sealed class SerializeField : Attribute { }
    public static class Application { public static string persistentDataPath => throw new NotSupportedException(); }
    public class TextAsset { public string text => throw new NotSupportedException(); }
    public static class Resources { public static T Load<T>(string name) => throw new NotSupportedException(); }
    public static class JsonUtility { public static T FromJson<T>(string json) => throw new NotSupportedException(); }
}
