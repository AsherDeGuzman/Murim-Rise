using MurimRise.Core.Config;
using MurimRise.Domain.Entities;

namespace MurimRise.Infrastructure.Iap;

public sealed record IapProductDefinition(
    string ProductId,
    int UsdCents,
    long BaseJade,
    bool EligibleForFirstBuyDouble,
    bool GrantsSupremeCard);

public sealed record IapValidationResult(
    bool IsValid,
    string? Error,
    StorePlatform Platform,
    IapProductDefinition? Product);

public interface IIapReceiptValidator
{
    Task<IapValidationResult> ValidateAsync(string platform, string productId, string receiptToken, CancellationToken ct = default);
}

/// <summary>
/// Deterministic mock IAP receipt validator for dev & integration tests (M3 Spec Pass 3).
/// Standard M0 exchange: $1.00 USD = 60 Jade, $1.00 USD = 60 VIP XP.
/// </summary>
public sealed class MockIapValidator : IIapReceiptValidator
{
    public static readonly IReadOnlyDictionary<string, IapProductDefinition> Catalog =
        new Dictionary<string, IapProductDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["jade_pack_60"]             = new("jade_pack_60",             100,   60,   true,  false),
            ["jade_pack_300"]            = new("jade_pack_300",            500,   300,  true,  false),
            ["jade_pack_900"]            = new("jade_pack_900",            1500,  900,  true,  false),
            ["jade_pack_3000"]           = new("jade_pack_3000",           5000,  3000, true,  false),
            ["first_topup_099"]          = new("first_topup_099",          100,   60,   true,  false),
            ["monthly_jade_card"]        = new("monthly_jade_card",        500,   300,  false, false),
            ["supreme_cultivation_card"] = new("supreme_cultivation_card", 1500,  900,  false, true)
        };

    public Task<IapValidationResult> ValidateAsync(string platform, string productId, string receiptToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(receiptToken) || receiptToken.StartsWith("invalid", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(new IapValidationResult(false, "Rejected invalid receipt token.", StorePlatform.Mock, null));

        if (!Catalog.TryGetValue(productId, out var product))
            return Task.FromResult(new IapValidationResult(false, $"Unknown IAP productId: {productId}", StorePlatform.Mock, null));

        StorePlatform parsedPlatform = Enum.TryParse<StorePlatform>(platform, true, out var p) ? p : StorePlatform.Mock;
        return Task.FromResult(new IapValidationResult(true, null, parsedPlatform, product));
    }

    public static long CalculateVipXpFromCents(int usdCents)
        => (long)Math.Round((usdCents / 100.0) * VipTable.VipXpPerUsd, MidpointRounding.AwayFromZero);
}
