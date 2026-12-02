namespace MurimRise.Persistence
{
    /// <summary>
    /// Interface-first persistence boundary (M1/M2 LocalSaveService -> M3 HttpBackendService 1-for-1 swap).
    /// All state mutations route through this contract so client UI and managers never couple to storage.
    /// </summary>
    public interface IGameBackend
    {
        PlayerState LoadOrCreateState();
        void SaveState(PlayerState state);
        OfflineClaimResult EvaluatePendingOffline(PlayerState state, double overrideSecondsAway = -1.0);
        OfflineClaimResult ClaimOffline(PlayerState state, double overrideSecondsAway = -1.0);
        bool TryRefineSubStage(PlayerState state, long silverCost, out string message);
        bool CompleteBreakthroughTrial(PlayerState state, bool victory, int requiredPillQty, long silverCost, out string message);
        bool TryRecoverMeridians(PlayerState state, bool preferCalmingPill, out string message);
    }
}
