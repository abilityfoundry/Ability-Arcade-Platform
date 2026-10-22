using System;
using System.Runtime.InteropServices;

namespace LeastSquares.Overtone
{
    public static class TTSNative
    {
#if UNITY_IOS && !UNITY_EDITOR
        private const string OvertoneLibrary = "__Internal";
#elif !(UNITY_WEBGL && !UNITY_EDITOR)
        private const string OvertoneLibrary = "overtone";
#endif
        
    [StructLayout(LayoutKind.Sequential)]
    public struct OvertoneResult
    {
        public uint Channels;
        public uint SampleRate;
        public uint LengthSamples;
        public IntPtr Samples;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    public static IntPtr OvertoneStart() => IntPtr.Zero;
    public static OvertoneResult OvertoneText2Audio(IntPtr ctx, IntPtr text, IntPtr voice) => default;
    public static IntPtr OvertoneLoadVoice(IntPtr configBuffer, uint configBufferSize, IntPtr modelBuffer, uint modelBufferSize) => IntPtr.Zero;
    public static void OvertoneSetSpeakerId(IntPtr voice, long speakerId) { }
    public static void OvertoneFreeVoice(IntPtr voice) { }
    public static void OvertoneFreeResult(OvertoneResult result) { }
    public static void OvertoneFree(IntPtr ctx) { }
#else
    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_start")]
    public static extern IntPtr OvertoneStart();

    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_text_2_audio")]
    public static extern OvertoneResult OvertoneText2Audio(IntPtr ctx, IntPtr text, IntPtr voice);

    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_load_voice")]
    public static extern IntPtr OvertoneLoadVoice(IntPtr configBuffer, uint configBufferSize, IntPtr modelBuffer, uint modelBufferSize);

    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_set_speaker_id")]
    public static extern void OvertoneSetSpeakerId(IntPtr voice, long speakerId);
    
    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_free_voice")]
    public static extern void OvertoneFreeVoice(IntPtr voice);
    
    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_free_result")]
    public static extern void OvertoneFreeResult(OvertoneResult result);

    [DllImport(OvertoneLibrary, CallingConvention = CallingConvention.Cdecl, EntryPoint = "overtone_free")]
    public static extern void OvertoneFree(IntPtr ctx);
#endif
    }
}
