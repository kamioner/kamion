using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Game.Core.Recording;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace RecorderRunner
{
    public sealed class SampleRateTests
    {
        [TestCase(48000, 44100, true)]
        [TestCase(44100, 48000, false)]
        public void SameChannelRateChange_ClosesWavAndSync(int originalRate, int changedRate, bool fromBus)
        {
            string directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "audio.wav");
            string sync = path + ".sync.json";
            Action<float[], int> push = fromBus ? GameAudioRecorder.PushFromBus : GameAudioRecorder.PushFromTap;
            AudioSettings.outputSampleRate = originalRate;
            var recorder = GameAudioRecorder.StartFromArguments(new[] { "Kamion.exe", "-record_audio", path });
            try
            {
                Lifecycle(recorder, "Start");
                push(Block(originalRate, 0.125f), 2);
                AudioSettings.ChangeRate(originalRate, true);
                Assert.That(GameAudioRecorder.Active, Is.True, "Same mixer rate should keep recording");
                push(Block(originalRate, 0.25f), 2);
                AudioSettings.ChangeRate(changedRate, fromBus);
                bool activeAfterChange = GameAudioRecorder.Active;
                bool syncExistsAtChange = File.Exists(sync);
                string finalAtChange = syncExistsAtChange ? File.ReadAllText(sync) : null;

                push(Block(changedRate, 0.75f), 2);
                AudioSettings.ChangeRate(originalRate, true);
                push(Block(originalRate, 0.5f), 2);
                Lifecycle(recorder, "OnApplicationQuit");

                byte[] wav = File.ReadAllBytes(path);
                string final = File.ReadAllText(sync);
                using var sidecar = JsonDocument.Parse(final);
                JsonElement data = sidecar.RootElement;
                uint frames = BitConverter.ToUInt32(wav, 46);
                TestContext.WriteLine($"mixer {originalRate} -> {changedRate} Hz; active after change={activeAfterChange}; " +
                    $"immediate sidecar={syncExistsAtChange}; WAV={frames} frames / {wav.Length} bytes; " +
                    $"last block frame={data.GetProperty("lastPushFramesStart").GetInt64()}");

                Assert.That(activeAfterChange, Is.False);
                Assert.That(finalAtChange, Is.EqualTo(final), "Quit must leave the rate-change sidecar intact");
                Assert.That(BitConverter.ToInt32(wav, 24), Is.EqualTo(originalRate));
                Assert.That(BitConverter.ToUInt16(wav, 22), Is.EqualTo(2));
                Assert.That(BitConverter.ToUInt32(wav, 4), Is.EqualTo(wav.Length - 8));
                int blockFrames = originalRate / 100;
                Assert.That(frames, Is.EqualTo(2 * blockFrames));
                Assert.That(BitConverter.ToUInt32(wav, 54), Is.EqualTo(frames * 8));
                Assert.That(wav.Length, Is.EqualTo(WavFormat.Float32HeaderSize + frames * 8));
                for (int i = 0; i < frames * 2; i++)
                {
                    float expected = i < blockFrames * 2 ? 0.125f : 0.25f;
                    Assert.That(BitConverter.ToSingle(wav, WavFormat.Float32HeaderSize + i * 4), Is.EqualTo(expected));
                }
                Assert.That(data.GetProperty("sampleRate").GetInt32(), Is.EqualTo(originalRate));
                Assert.That(data.GetProperty("changedSampleRate").GetInt32(), Is.EqualTo(changedRate));
                Assert.That(data.GetProperty("channels").GetInt32(), Is.EqualTo(2));
                Assert.That(data.GetProperty("framesWritten").GetInt64(), Is.EqualTo(frames));
                Assert.That(data.GetProperty("framesPushed").GetInt64(), Is.EqualTo(frames));
                Assert.That(data.GetProperty("lastPushFramesStart").GetInt64(), Is.EqualTo(blockFrames));
                Assert.That(data.GetProperty("lastPushUtc").GetDateTime(), Is.GreaterThanOrEqualTo(data.GetProperty("firstBlockUtc").GetDateTime()));
                Assert.That(data.GetProperty("closed").GetBoolean(), Is.True);
                Assert.That(data.GetProperty("stopReason").GetString(), Is.EqualTo("sampleRateChanged"));
            }
            finally
            {
                Lifecycle(recorder, "OnDestroy");
                if (File.Exists(sync)) File.Delete(sync);
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }

        static float[] Block(int sampleRate, float value)
        {
            // 10 ms of stereo at the specified rate; each block has a distinct sample value.
            var samples = new float[sampleRate / 100 * 2];
            Array.Fill(samples, value);
            return samples;
        }

        static void Lifecycle(GameAudioRecorder recorder, string method) =>
            typeof(GameAudioRecorder).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(recorder, null);
    }
}
