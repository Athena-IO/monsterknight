namespace MonsterKnight.Match
{
    /// <summary>
    /// Explicit state-machine phases for a 2-player online MonsterKnight match.
    /// </summary>
    public enum MatchPhase
    {
        Lobby,
        Waves,
        Shop,
        WaitingForOpponent,
        DuelCountdown,
        PvP,
        MatchOver
    }
}
