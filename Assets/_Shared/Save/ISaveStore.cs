/// <summary>Local or remote store for the current PlayerSave blob. Phase 1 is local only.</summary>
public interface ISaveStore
{
    bool Exists(string playerId);
    PlayerSave Load(string playerId);
    void Save(PlayerSave save);
}
