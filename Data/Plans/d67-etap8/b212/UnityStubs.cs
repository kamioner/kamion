namespace UnityEngine;

// The rehearsal builds TileGraph directly and never loads Unity Resources.
internal static class JsonUtility
{
    public static T FromJson<T>(string json) => throw new NotSupportedException();
}

internal sealed class TextAsset
{
    public string text => throw new NotSupportedException();
}

internal static class Resources
{
    public static T Load<T>(string path) => throw new NotSupportedException();
}
