using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MurimRise.M3.Network
{
    /// <summary>
    /// Ready-to-drop Unity 6 HTTP Backend Client (M3 Spec Pass 5).
    /// Connects Unity to MurimRise.Api using UnityWebRequest with Bearer JWT authentication
    /// and automatic UUID X-Idempotency-Key headers on every mutating POST route.
    /// </summary>
    public class HttpBackendService : MonoBehaviour
    {
        [Header("Backend Configuration")]
        public string baseUrl = "http://localhost:5000";
        public int timeoutSeconds = 15;

        public string AccessToken { get; private set; }
        public string PlayerId { get; private set; }
        public bool IsAuthenticated => !string.IsNullOrEmpty(AccessToken);

        [Serializable] private class GuestAuthPayload { public string deviceId; }
        [Serializable] private class GuestAuthReply { public string accessToken; public string playerId; public bool isNewAccount; }
        [Serializable] private class IapPayload { public string platform; public string productId; public string receiptToken; }
        [Serializable] private class GachaPullPayload { public string bannerId; public int count; }
        [Serializable] private class TrialRecoverPayload { public string method; }

        public async Task<string> GuestLoginAsync(string deviceId, CancellationToken ct = default)
        {
            string body = JsonUtility.ToJson(new GuestAuthPayload { deviceId = deviceId });
            string raw = await SendJsonAsync("POST", "/api/auth/guest", body, includeAuth: false, includeIdempotencyKey: false, ct: ct);
            var parsed = JsonUtility.FromJson<GuestAuthReply>(raw);
            if (parsed != null)
            {
                AccessToken = parsed.accessToken;
                PlayerId = parsed.playerId;
            }
            return raw;
        }

        public Task<string> GetProfileRawAsync(CancellationToken ct = default)
            => SendJsonAsync("GET", "/api/player/profile", null, includeAuth: true, includeIdempotencyKey: false, ct: ct);

        public Task<string> SyncCultivationRawAsync(string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/cultivation/sync", "{}", includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> ClaimOfflineRawAsync(string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/cultivation/offline-claim", "{}", includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> RefineSubStageRawAsync(string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/cultivation/refine", "{}", includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> ClaimDailyVipRawAsync(string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/vip/daily-claim", "{}", includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> VerifyIapRawAsync(string platform, string productId, string receiptToken, string idempotencyKey = null, CancellationToken ct = default)
        {
            string body = JsonUtility.ToJson(new IapPayload { platform = platform, productId = productId, receiptToken = receiptToken });
            return SendJsonAsync("POST", "/api/iap/verify", body, includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);
        }

        public Task<string> GetGachaBannersRawAsync(CancellationToken ct = default)
            => SendJsonAsync("GET", "/api/gacha/banners", null, includeAuth: true, includeIdempotencyKey: false, ct: ct);

        public Task<string> PullGachaRawAsync(string bannerId, int count, string idempotencyKey = null, CancellationToken ct = default)
        {
            string body = JsonUtility.ToJson(new GachaPullPayload { bannerId = bannerId, count = count });
            return SendJsonAsync("POST", "/api/gacha/pull", body, includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);
        }

        public Task<string> StartBreakthroughTrialRawAsync(string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/combat/trial/start", "{}", includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> CompleteBreakthroughTrialRawAsync(string completeJsonPayload, string idempotencyKey = null, CancellationToken ct = default)
            => SendJsonAsync("POST", "/api/combat/trial/complete", completeJsonPayload, includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);

        public Task<string> RecoverMeridiansRawAsync(string method, string idempotencyKey = null, CancellationToken ct = default)
        {
            string body = JsonUtility.ToJson(new TrialRecoverPayload { method = method });
            return SendJsonAsync("POST", "/api/combat/trial/recover", body, includeAuth: true, includeIdempotencyKey: true, explicitIdempotencyKey: idempotencyKey, ct: ct);
        }

        public async Task<string> SendJsonAsync(
            string method,
            string endpoint,
            string jsonBody,
            bool includeAuth,
            bool includeIdempotencyKey,
            string explicitIdempotencyKey = null,
            CancellationToken ct = default)
        {
            string url = baseUrl.TrimEnd('/') + endpoint;
            using var req = new UnityWebRequest(url, method);
            req.timeout = timeoutSeconds;
            req.downloadHandler = new DownloadHandlerBuffer();

            if (!string.IsNullOrEmpty(jsonBody))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.SetRequestHeader("Content-Type", "application/json");
            }

            if (includeAuth && !string.IsNullOrEmpty(AccessToken))
                req.SetRequestHeader("Authorization", "Bearer " + AccessToken);

            if (includeIdempotencyKey)
            {
                string key = string.IsNullOrWhiteSpace(explicitIdempotencyKey) ? Guid.NewGuid().ToString() : explicitIdempotencyKey;
                req.SetRequestHeader("X-Idempotency-Key", key);
            }

            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                ct.ThrowIfCancellationRequested();
                await Task.Yield();
            }

            if (req.result != UnityWebRequest.Result.Success)
            {
                throw new Exception($"HTTP {req.responseCode} on {method} {endpoint}: {req.downloadHandler.text}");
            }

            return req.downloadHandler.text;
        }
    }
}
