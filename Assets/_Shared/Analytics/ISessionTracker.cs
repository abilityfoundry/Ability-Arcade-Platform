public interface IGameplayEventSink
{
    void Append(GameplayEvent evt);
}

public interface ISessionStore
{
    void Upsert(GameSession session);
}

public interface ISessionTracker
{
    GameSession Current { get; }
    bool TryOpen(string game, int? startLevel);
    void Close(int? endLevel);
    void SetGameplayInProgress(bool inProgress);
}
