#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using AOT;
using UnityEngine;

/// <summary>
/// Offline, real-time speech for the VR shell. eSpeak NG synthesizes PCM and
/// Unity creates and plays the clip on its main thread.
/// </summary>
public sealed class RealtimeSpeech : MonoBehaviour
{
    private const string DataVersion = "espeak-1.52.0-en-cmn-ja-es";
    private static readonly object SynthesisLock = new object();
    private static readonly Native.SynthCallback Callback = ReceiveSamples;
    private static List<short> currentSamples;
    private static RealtimeSpeech instance;
    private static int sampleRate;

    private AudioSource source;
    private AudioClip currentClip;
    private int requestId;
    private bool ready;

    public static bool IsAvailable => instance != null && instance.ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (instance != null) instance.Shutdown();
        instance = null;
        currentSamples = null;
        sampleRate = 0;
    }

    public static void EnsureInitialized()
    {
        if (instance != null) return;

        var host = new GameObject("Ability Arcade Realtime Speech");
        DontDestroyOnLoad(host);
        host.AddComponent<RealtimeSpeech>();
    }

    private void OnEnable()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        // OnEnable also runs after an Editor script reload, when the component
        // survives but its non-serialized managed fields have been reset.
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        lock (SynthesisLock)
        {
            bool nativeLoaded = false;
            try
            {
                string dataPath = PrepareData();
                // Native globals survive Unity domain reloads. Initialize alone
                // frees/reloads phontab but leaves cached phoneme pointers intact.
                // Terminate resets those caches, including state left by an old
                // play session that did not shut the engine down.
                Native.SetSynthCallback(null);
                Native.Terminate();
                nativeLoaded = true;
                sampleRate = Native.Initialize(2, 60, Utf8(dataPath), 0);
                if (sampleRate <= 0)
                    throw new InvalidOperationException("eSpeak NG could not load its voice data.");
                Native.SetSynthCallback(Callback);
                ready = true;
            }
            catch (Exception error)
            {
                if (nativeLoaded) Native.Terminate();
                sampleRate = 0;
                ready = false;
                Debug.LogError("Realtime speech initialization failed: " + error.Message);
            }
        }
    }

    private static string PrepareData()
    {
        string home = Path.Combine(Application.persistentDataPath, "AbilityArcadeSpeech", DataVersion);
        string marker = Path.Combine(home, "ready.txt");
        if (File.Exists(marker)) return home;

        byte[] archive = ReadDataArchive();

        if (Directory.Exists(home)) Directory.Delete(home, true);
        Directory.CreateDirectory(home);
        string fullHome = Path.GetFullPath(home) + Path.DirectorySeparatorChar;
        using (var bytes = new MemoryStream(archive))
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Read))
        {
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string target = Path.GetFullPath(Path.Combine(home, entry.FullName));
                if (!target.StartsWith(fullHome, StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid eSpeak NG data path.");
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                {
                    Directory.CreateDirectory(target);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (Stream input = entry.Open())
                using (FileStream output = File.Create(target)) input.CopyTo(output);
            }
        }
        File.WriteAllText(marker, DataVersion);
        return home;
    }

    private static byte[] ReadDataArchive()
    {
#if UNITY_EDITOR_OSX
        string path = Path.GetFullPath(Path.Combine(Application.dataPath,
            "../ThirdParty/eSpeakNG/espeak-ng-data.zip"));
        return File.ReadAllBytes(path);
#elif UNITY_ANDROID && !UNITY_EDITOR
        using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var helper = new AndroidJavaClass("com.abilityarcade.tts.EspeakData"))
            return helper.CallStatic<byte[]>("readAsset", activity);
#else
        throw new PlatformNotSupportedException("Realtime speech is available in the Mac Editor and Android VR build.");
#endif
    }

    private static byte[] Utf8(string value)
    {
        return Encoding.UTF8.GetBytes(value + "\0");
    }

    private static string VoiceForLocale(string code)
    {
        switch (code)
        {
            case "zh-Hans":
            case "zh-Hant": return "cmn";
            case "ja": return "ja";
            case "es": return "es";
            default: return "en";
        }
    }

    public static Task SpeakAndWait(string text)
    {
        if (!IsAvailable || !GameManager.isTTSOn || string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;
        return instance.SpeakOnMainThread(text, VoiceForLocale(XogoLocale.CurrentCode()));
    }

    private Task SpeakOnMainThread(string text, string voice)
    {
        int id = ++requestId;
        try
        {
            short[] pcm = Synthesize(text, voice);
            if (this == null || !ready || !GameManager.isTTSOn || id != requestId || pcm.Length == 0)
                return Task.CompletedTask;

            source.Stop();
            if (currentClip != null) Destroy(currentClip);
            currentClip = AudioClip.Create("Realtime narration", pcm.Length, 1, sampleRate, false);
            float[] samples = new float[pcm.Length];
            for (int i = 0; i < pcm.Length; i++) samples[i] = pcm[i] / 32768f;
            currentClip.SetData(samples, 0);
            source.clip = currentClip;
            source.Play();
        }
        catch (Exception error)
        {
            Debug.LogWarning("Realtime speech failed: " + error.Message);
        }
        return Task.CompletedTask;
    }

    private static short[] Synthesize(string text, string voice)
    {
        lock (SynthesisLock)
        {
            currentSamples = new List<short>();
            try
            {
                if (Native.SetVoiceByName(Utf8(voice)) != 0)
                    throw new InvalidOperationException("eSpeak NG voice unavailable: " + voice);
                byte[] input = Utf8(text);
                GCHandle pinnedInput = GCHandle.Alloc(input, GCHandleType.Pinned);
                try
                {
                    if (Native.Synth(pinnedInput.AddrOfPinnedObject(), (UIntPtr)input.Length,
                            0, 0, 0, 1, IntPtr.Zero, IntPtr.Zero) != 0)
                        throw new InvalidOperationException("eSpeak NG synthesis failed.");
                }
                finally
                {
                    pinnedInput.Free();
                }
                return currentSamples.ToArray();
            }
            finally
            {
                currentSamples = null;
            }
        }
    }

    [MonoPInvokeCallback(typeof(Native.SynthCallback))]
    private static int ReceiveSamples(IntPtr wave, int count, IntPtr events)
    {
        if (wave == IntPtr.Zero || count <= 0 || currentSamples == null) return 0;
        var block = new short[count];
        Marshal.Copy(wave, block, 0, count);
        currentSamples.AddRange(block);
        return 0;
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled || instance == null) return;
        instance.requestId++;
        instance.source.Stop();
        if (instance.currentClip != null) Destroy(instance.currentClip);
        instance.currentClip = null;
        instance.source.clip = null;
    }

    private void Shutdown()
    {
        if (instance != this) return;
        requestId++;
        if (source != null)
        {
            source.Stop();
            source.clip = null;
        }
        if (currentClip != null) Destroy(currentClip);
        currentClip = null;

        lock (SynthesisLock)
        {
            if (ready)
            {
                ready = false;
                // Do not leave a native callback pointing into an unloaded
                // managed domain when Play Mode stops or scripts recompile.
                Native.SetSynthCallback(null);
                Native.Terminate();
            }
            currentSamples = null;
            sampleRate = 0;
        }
    }

    private void OnDisable() => Shutdown();

    private void OnDestroy()
    {
        Shutdown();
        if (instance == this) instance = null;
    }

    private static class Native
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int SynthCallback(IntPtr wave, int count, IntPtr events);

        [DllImport("espeak-ng", EntryPoint = "espeak_Terminate", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Terminate();

        [DllImport("espeak-ng", EntryPoint = "espeak_Initialize", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Initialize(int output, int bufferLength, byte[] path, int options);

        [DllImport("espeak-ng", EntryPoint = "espeak_SetSynthCallback", CallingConvention = CallingConvention.Cdecl)]
        public static extern void SetSynthCallback(SynthCallback callback);

        [DllImport("espeak-ng", EntryPoint = "espeak_SetVoiceByName", CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetVoiceByName(byte[] voice);

        [DllImport("espeak-ng", EntryPoint = "espeak_Synth", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Synth(IntPtr text, UIntPtr size, uint position, int positionType,
            uint endPosition, uint flags, IntPtr uniqueIdentifier, IntPtr userData);
    }
}
#endif
