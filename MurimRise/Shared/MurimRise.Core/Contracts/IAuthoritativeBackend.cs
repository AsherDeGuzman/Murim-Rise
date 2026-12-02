using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MurimRise.Core.Contracts
{
    /// <summary>
    /// Shared M3 Authoritative Backend contract (M3 Spec Pass 5).
    /// Implemented in Unity by HttpBackendService.cs using UnityWebRequest + X-Idempotency-Key headers.
    /// </summary>
    public interface IAuthoritativeBackend
    {
        Task<GuestAuthResponse> GuestLoginAsync(string deviceId, CancellationToken ct = default);
        Task<PlayerStateDto> GetProfileAsync(CancellationToken ct = default);
        Task<CultivationSyncResponse> SyncCultivationAsync(CancellationToken ct = default);
        Task<OfflineClaimResponseDto> ClaimOfflineAsync(CancellationToken ct = default);
        Task<RefineResponseDto> RefineSubStageAsync(CancellationToken ct = default);
        Task<VipDailyClaimResponse> ClaimDailyVipAsync(CancellationToken ct = default);
        Task<IapVerifyResponse> VerifyIapAsync(IapVerifyRequest request, CancellationToken ct = default);
        Task<List<CurrencyLedgerEntryDto>> GetLedgerAsync(int limit = 50, CancellationToken ct = default);
        Task<List<GachaBannerViewDto>> GetGachaBannersAsync(CancellationToken ct = default);
        Task<GachaPullResponse> PullGachaAsync(GachaPullRequest request, CancellationToken ct = default);
        Task<TrialStartResponse> StartBreakthroughTrialAsync(CancellationToken ct = default);
        Task<TrialCompleteResponse> CompleteBreakthroughTrialAsync(TrialCompleteRequest request, CancellationToken ct = default);
        Task<TrialRecoverResponse> RecoverMeridiansAsync(TrialRecoverRequest request, CancellationToken ct = default);
    }
}
