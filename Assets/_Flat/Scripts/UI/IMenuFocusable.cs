/// <summary>
/// Something the menu can put focus on. Both levels of the menu implement it - the
/// three big panels and the rows inside one - so <see cref="MainMenuUI"/> can drive
/// either without knowing which it is holding.
/// </summary>
public interface IMenuFocusable
{
    void SetFocused(bool focused);

    /// <summary>Draws confirm-hold progress, 0..1.</summary>
    void SetCharge(float progress);

    /// <summary>Plays the checkmark used after a hold or a double-tap confirm.</summary>
    void ShowSuccess();

    void ClearCharge();
}
