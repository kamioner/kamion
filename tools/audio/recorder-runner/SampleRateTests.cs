using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Game.Core.Recording;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace RecorderRunner
{
    public sealed class SampleRateTests
    {
        [Test]
        public void RateChange_DoesNotWaitForCheckpoint()
        {
            string directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "audio.wav");
            string sync = path + ".sync.json";
            AudioSettings.outputSampleRate = 48000;
            var recorder = GameAudioRecorder.StartFromArguments(new[] { "Kamion.exe", "-record_audio", path });
            using var checkpointEntered = new ManualResetEventSlim();
            using var releaseCheckpoint = new ManualResetEventSlim();
            Task configChange = null;
            Task shutdown = null;
            WavStreamWriter writer = null;
            try
            {
                Lifecycle(recorder, "Start");
                writer = WriterOf(recorder);
                var checkpoint = writer.OnCheckpoint;
                long first = Stopwatch.GetTimestamp();
                GameAudioRecorder.PushFromBusAt(Block(48000, 0.125f), 2, first);
                writer.OnCheckpoint = w =>
                {
                    checkpoint(w);
                    checkpointEntered.Set();
                    releaseCheckpoint.Wait();
                };
                Assert.That(checkpointEntered.Wait(TimeSpan.FromSeconds(10)), Is.True);
                string periodic = File.ReadAllText(sync);
                GameAudioRecorder.PushFromBusAt(Block(48000, 0.25f), 2, first + Stopwatch.Frequency / 100);

                var timer = Stopwatch.StartNew();
                configChange = Task.Run(() => AudioSettings.ChangeRate(44100, true));
                bool returned = configChange.Wait(TimeSpan.FromSeconds(1));
                TestContext.WriteLine($"Held checkpoint: config callback returned={returned}, observed {timer.Elapsed.TotalMilliseconds:F1} ms");
                Assert.That(returned, Is.True, "Mixer event must return while the writer is blocked");
                Assert.That(GameAudioRecorder.Active, Is.False);
                GameAudioRecorder.PushFromBus(Block(44100, 0.75f), 2);

                timer.Restart();
                shutdown = Task.Run(() =>
                {
                    Lifecycle(recorder, "OnApplicationQuit");
                    Lifecycle(recorder, "OnDestroy");
                });
                bool shutdownReturned = shutdown.Wait(TimeSpan.FromSeconds(3));
                TestContext.WriteLine($"Held checkpoint: quit and destroy returned={shutdownReturned}, observed {timer.Elapsed.TotalMilliseconds:F1} ms");
                Assert.That(shutdownReturned, Is.True, "Shutdown must have a bounded wait even if the writer is still blocked");
                Assert.That(File.ReadAllText(sync), Is.EqualTo(periodic), "Shutdown must leave both files with the writer");
                Assert.That(writer.IsOpen, Is.True);

                releaseCheckpoint.Set();
                Assert.That(writer.WaitForStop(5000), Is.True);
                Assert.That(writer.IsOpen, Is.False);
                byte[] wav = File.ReadAllBytes(path);
                Assert.That(BitConverter.ToUInt32(wav, 46), Is.EqualTo(960));
                Assert.That(wav.Length, Is.EqualTo(WavFormat.Float32HeaderSize + 960 * 8));
                Assert.That(BitConverter.ToSingle(wav, WavFormat.Float32HeaderSize + 480 * 8), Is.EqualTo(0.25f));
                using var sidecar = JsonDocument.Parse(File.ReadAllText(sync));
                var data = sidecar.RootElement;
                Assert.That(data.GetProperty("closed").GetBoolean(), Is.True);
                Assert.That(data.GetProperty("stopReason").GetString(), Is.EqualTo("sampleRateChanged"));
                Assert.That(data.GetProperty("changedSampleRate").GetInt32(), Is.EqualTo(44100));
                Assert.That(data.GetProperty("framesWritten").GetInt64(), Is.EqualTo(960));
                Assert.That(File.Exists(sync + ".tmp"), Is.False);
                TestContext.WriteLine($"After checkpoint release: WAV={writer.FramesWritten} frames / {wav.Length} bytes; " +
                    $"sidecar closed={data.GetProperty("closed").GetBoolean()}, reason={data.GetProperty("stopReason").GetString()}");
            }
            finally
            {
                releaseCheckpoint.Set();
                configChange?.GetAwaiter().GetResult();
                shutdown?.GetAwaiter().GetResult();
                Lifecycle(recorder, "OnDestroy");
                writer?.Stop();
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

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

                push(Block(changedRate, 0.75f), 2);
                AudioSettings.ChangeRate(originalRate, true);
                push(Block(originalRate, 0.5f), 2);
                Assert.That(WriterOf(recorder).WaitForStop(5000), Is.True);
                string finalBeforeQuit = File.ReadAllText(sync);
                Lifecycle(recorder, "OnApplicationQuit");

                byte[] wav = File.ReadAllBytes(path);
                string final = File.ReadAllText(sync);
                using var sidecar = JsonDocument.Parse(final);
                JsonElement data = sidecar.RootElement;
                uint frames = BitConverter.ToUInt32(wav, 46);
                TestContext.WriteLine($"mixer {originalRate} -> {changedRate} Hz; active after change={activeAfterChange}; " +
                    $"WAV={frames} frames / {wav.Length} bytes; " +
                    $"last block frame={data.GetProperty("lastPushFramesStart").GetInt64()}");

                Assert.That(activeAfterChange, Is.False);
                Assert.That(finalBeforeQuit, Is.EqualTo(final), "Quit must leave the rate-change sidecar intact");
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
                WriterOf(recorder)?.Stop();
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

        static WavStreamWriter WriterOf(GameAudioRecorder recorder) =>
            (WavStreamWriter)typeof(GameAudioRecorder).GetField("m_Writer", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(recorder);
    }
}
