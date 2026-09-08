using System.Threading.Tasks;

/// <summary>
/// Flat-shell counterpart of the VR <c>Narration</c> facade.
/// <para>
/// The Flat build ships without the Overtone TTS engine, so every entry point here
/// is a no-op. The API is kept identical to the VR version on purpose: gameplay
/// scripts that call <c>Narration.SpeakCurrentButton()</c> compile unchanged in both
/// shells, which is what lets the Monster Mash scripts stay in sync.
/// </para>
/// <para>
/// If the Flat build ever gains speech (e.g. the Web Speech API), implement it here
/// and no call site has to change.
/// </para>
/// </summary>
public static class Narration
{
    /// <summary>Always false: the Flat shell has no speech engine.</summary>
    public static bool IsAvailable => false;

    public static void SpeakCurrentButton()
    {
    }

    public static void Speak(string text)
    {
    }

    public static Task SpeakAndWait(string text)
    {
        return Task.CompletedTask;
    }

    /// <summary>Keeps <c>GameManager.isTTSOn</c> in sync so settings UI still toggles.</summary>
    public static void SetEnabled(bool enabled)
    {
        GameManager.isTTSOn = enabled;
    }
}
