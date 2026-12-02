using MurimRiseServer.Models;
using MurimRiseServer.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<GameDataCatalogService>();
builder.Services.AddSingleton<ImmutableLedgerAndStore>();
builder.Services.AddSingleton<AuthTokenService>();
builder.Services.AddSingleton<AuthoritativeSystemsService>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();

// Helper to authorize bearer token
ImmutableLedgerAndStore.AccountRecord? RequireAuth(HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store)
{
    var accId = tokens.ValidateToken(ctx.Request.Headers.Authorization.ToString());
    return accId != null ? store.FindByAccountId(accId) : null;
}

app.MapGet("/api/health", () => Results.Ok(new
{
    service = "MurimRiseServer (ASP.NET Core Authoritative Backend)",
    milestone = "M3",
    utcNow = DateTime.UtcNow
}));

// --- 1. AUTHENTICATION & SESSIONS ---
app.MapPost("/api/auth/register", (AuthRegisterRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    if (string.IsNullOrWhiteSpace(req.Username) || req.Username.Length < 3 || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest(new AuthResponse(false, "Username (3+ chars) and password required.", null, null, null, 0, null));
    if (store.FindByUsername(req.Username) != null)
        return Results.Conflict(new AuthResponse(false, "Username already exists.", null, null, null, 0, null));

    string accId = "acc_" + Guid.NewGuid().ToString("N")[..12];
    var rec = new ImmutableLedgerAndStore.AccountRecord
    {
        AccountId = accId,
        Username = req.Username.Trim(),
        PasswordHash = tokens.HashPassword(req.Password),
        Save = new PlayerSaveSnapshot
        {
            AccountId = accId,
            Username = req.Username.Trim(),
            RegionCode = req.RegionCode,
            AgeGateConfirmed = req.AgeGateConfirmed,
            LastServerSeenUtcTicks = DateTime.UtcNow.AddMinutes(-15).Ticks
        }
    };
    store.SaveAccount(rec);
    store.AppendCurrencyChange(accId, "silver", rec.Save.Silver, rec.Save.Silver, "account_genesis", "init_ag");
    store.AppendCurrencyChange(accId, "bound_jade", rec.Save.BoundJade, rec.Save.BoundJade, "account_genesis", "init_jd");

    var (tok, exp) = tokens.IssueToken(accId, rec.Username);
    return Results.Ok(new AuthResponse(true, "Account created on MurimRiseServer.", accId, rec.Username, tok, exp, rec.Save));
});

app.MapPost("/api/auth/login", (AuthLoginRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    var rec = store.FindByUsername(req.Username);
    if (rec == null || !tokens.VerifyPassword(req.Password, rec.PasswordHash))
        return Results.Unauthorized();

    var (tok, exp) = tokens.IssueToken(rec.AccountId, rec.Username);
    return Results.Ok(new AuthResponse(true, "Authenticated with MurimRiseServer.", rec.AccountId, rec.Username, tok, exp, rec.Save));
});

app.MapPost("/api/auth/guest", (AuthGuestRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    string guestName = "Disciple_" + (req.DeviceId.Length >= 6 ? req.DeviceId[..6] : "Murim");
    var existing = store.FindByUsername(guestName);
    if (existing == null)
    {
        string accId = "gst_" + Guid.NewGuid().ToString("N")[..12];
        existing = new ImmutableLedgerAndStore.AccountRecord
        {
            AccountId = accId,
            Username = guestName,
            PasswordHash = string.Empty,
            Save = new PlayerSaveSnapshot
            {
                AccountId = accId,
                Username = guestName,
                RegionCode = req.RegionCode,
                AgeGateConfirmed = req.AgeGateConfirmed,
                LastServerSeenUtcTicks = DateTime.UtcNow.AddMinutes(-15).Ticks
            }
        };
        store.SaveAccount(existing);
    }
    var (tok, exp) = tokens.IssueToken(existing.AccountId, existing.Username);
    return Results.Ok(new AuthResponse(true, "Guest session issued.", existing.AccountId, existing.Username, tok, exp, existing.Save));
});

// --- 2. SERVER SAVE & SERVER-TIMESTAMPED OFFLINE CALCULATION ---
app.MapGet("/api/save/me", (HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(acc.Save);
});

app.MapPost("/api/offline/claim", (HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store, AuthoritativeSystemsService sys) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(sys.ClaimServerOfflineProgress(acc));
});

// --- 3. PAVILION OF LOST ARTS GACHA (PUBLISHED RATES + HARD PITY) ---
app.MapGet("/api/gacha/banners", (GameDataCatalogService catalog) =>
    Results.Content(catalog.MonetizationDoc.RootElement.GetProperty("pavilionOfLostArtsGacha").GetRawText(), "application/json"));

app.MapPost("/api/gacha/roll", (HttpContext ctx, GachaRollRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store, AuthoritativeSystemsService sys) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(sys.ExecuteServerGachaRoll(acc, req));
});

// --- 4. IAP RECEIPT VALIDATION, VIP PATRONAGE & FACTION RED ENVELOPES ---
app.MapPost("/api/store/validate-receipt", (HttpContext ctx, ReceiptValidationRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store, AuthoritativeSystemsService sys) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(sys.ValidateIapReceipt(acc, req));
});

app.MapPost("/api/vip/daily-drip", (HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store, AuthoritativeSystemsService sys) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    if (acc == null) return Results.Unauthorized();
    var (ok, msg, xp, profile) = sys.ClaimDailyVipDrip(acc);
    return Results.Ok(new { success = ok, message = msg, xpGranted = xp, profile });
});

app.MapGet("/api/envelopes", (HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(store.GetActiveEnvelopes(acc.Save.FactionId));
});

app.MapPost("/api/envelopes/{envelopeId}/claim", (string envelopeId, HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    if (acc == null) return Results.Unauthorized();
    var (ok, jade, msg) = store.ClaimRedEnvelope(envelopeId, acc.AccountId);
    if (ok)
    {
        acc.Save.BoundJade += jade;
        store.AppendCurrencyChange(acc.AccountId, "bound_jade", jade, acc.Save.BoundJade, $"red_envelope:{envelopeId}", $"env_{envelopeId}_{acc.AccountId}");
        store.SaveAccount(acc);
    }
    return Results.Ok(new { success = ok, message = msg, boundJadeGranted = jade, profile = acc.Save });
});

// --- 5. ANTI-CHEAT COMBAT SUMMARY VALIDATION & AUDITABLE LEDGER ---
app.MapPost("/api/combat/validate-summary", (HttpContext ctx, CombatSummaryRequest req, AuthTokenService tokens, ImmutableLedgerAndStore store, AuthoritativeSystemsService sys) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(sys.ValidateCombatSummary(acc, req));
});

app.MapGet("/api/ledger/audit", (HttpContext ctx, AuthTokenService tokens, ImmutableLedgerAndStore store) =>
{
    var acc = RequireAuth(ctx, tokens, store);
    return acc == null ? Results.Unauthorized() : Results.Ok(store.GetRecentLedgerEntries(acc.AccountId, 30));
});

app.Run("http://localhost:5188");
