using System;

// Only the Unity surface used by the linked recorder. The tests dispatch configuration events
// explicitly, so they exercise the managed recorder lifecycle without emulating the native mixer.
namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { BeforeSceneLoad }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType when) { }
    }

    public class MonoBehaviour
    {
        public bool enabled;
        public bool isActiveAndEnabled;
        protected static void DontDestroyOnLoad(GameObject gameObject) { }
        protected static void Destroy(object component) { }
        protected static T FindAnyObjectByType<T>() where T : class => null;
    }

    public sealed class GameObject
    {
        public GameObject(string name) { }
        public T AddComponent<T>() where T : new() => new T();
    }

    public sealed class AudioListener
    {
        public string name;
        public GameObject gameObject;

        public bool TryGetComponent<T>(out T component) where T : class
        {
            component = null;
            return false;
        }
    }

    public enum AudioSpeakerMode { Mono, Stereo, Quad, Surround, Mode5point1, Mode7point1, Prologic }

    public struct AudioConfiguration
    {
        public AudioSpeakerMode speakerMode;
        public int dspBufferSize;
    }

    public static class AudioSettings
    {
        public static int outputSampleRate { get; set; }
        public static event Action<bool> OnAudioConfigurationChanged;

        public static AudioConfiguration GetConfiguration() =>
            new AudioConfiguration { speakerMode = AudioSpeakerMode.Stereo, dspBufferSize = 512 };

        public static void ChangeRate(int rate, bool deviceWasChanged)
        {
            outputSampleRate = rate;
            OnAudioConfigurationChanged?.Invoke(deviceWasChanged);
        }
    }

    public static class Time
    {
        public static float realtimeSinceStartup => 0;
        public static double realtimeSinceStartupAsDouble => 0;
    }

    public static class Debug
    {
        public static void Log(string message) => Console.WriteLine(message);
        public static void LogWarning(string message) => Console.WriteLine(message);
    }
}

namespace Game.Gameplay
{
    public sealed class CabinBusFilter : UnityEngine.MonoBehaviour { }
}
