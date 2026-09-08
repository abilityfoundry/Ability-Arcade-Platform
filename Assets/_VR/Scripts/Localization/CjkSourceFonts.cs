using UnityEngine;

/// <summary>
/// Source OTFs for runtime CJK TMP fallbacks. Kept in Resources so Quest
/// builds still include the font data even if a serialized SDF atlas is empty.
/// </summary>
public class CjkSourceFonts : ScriptableObject
{
    public Font[] fonts;
}
