using System;
namespace UnityEngine
{
    sealed class SerializeField : Attribute { }
    static class Application { public static string persistentDataPath => throw new NotSupportedException(); }
    class TextAsset { public string text => throw new NotSupportedException(); }
    static class Resources { public static T Load<T>(string name) => throw new NotSupportedException(); }
    static class JsonUtility { public static T FromJson<T>(string json) => throw new NotSupportedException(); }
}
