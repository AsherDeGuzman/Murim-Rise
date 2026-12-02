using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MurimRise.Api.Auth;
using MurimRise.Api.Middleware;
using MurimRise.Core.Contracts;
using MurimRise.Domain.Services;
using MurimRise.Infrastructure.Iap;
using MurimRise.Infrastructure.Persistence;
using MurimRise.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

string connStr = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=murim_rise;Username=murim_admin;Password=murim_dev_password";

builder.Services.AddDbContext<MurimRiseDbContext>(opts => opts.UseNpgsql(connStr));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<GachaEngine>();
builder.Services.AddSingleton<CombatVerifier>();
builder.Services.AddSingleton<ISeasonWeekProvider, DefaultSeasonWeekProvider>();
builder.Services.AddScoped<IIapReceiptValidator, MockIapValidator>();
builder.Services.AddScoped<AuthoritativeGameplayService>();
builder.Services.AddScoped<OrganizationAndBetrayalService>();
builder.Services.AddScoped<EconomySocialInvestigationService>();

string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "MurimRise.Api";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "MurimRise.Client";
string jwtKey = builder.Configuration["Jwt:SigningKey"] ?? "MurimRise_Dev_SuperSecret_HS256_Signing_Key_Change_In_Prod_2026!";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Global DomainException -> clean structured API error response
app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (DomainException dex)
    {
        ctx.Response.StatusCode = dex.StatusCode;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new ApiErrorResponse
        {
            ErrorCode = dex.ErrorCode,
            Message = dex.Message
        });
    }
});

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<IdempotencyMiddleware>();

static string GetIdemKey(HttpContext ctx)
    => ctx.Request.Headers[IdempotencyMiddleware.HeaderName].ToString().Trim();

// --- Health ---
app.MapGet("/api/health", (TimeProvider clock) => Results.Ok(new
{
    service = "MurimRise.Api",
    milestone = "M3",
    utcNow = clock.GetUtcNow().UtcDateTime
}));

// --- Pass 1: Auth & Player Profile ---
app.MapPost("/api/auth/guest", async (GuestAuthRequest req, AuthoritativeGameplayService svc, JwtTokenService jwt, CancellationToken ct) =>
{
    var (player, isNew) = await svc.GuestLoginOrCreateAsync(req.DeviceId, ct);
    string token = jwt.IssueToken(player.Id, player.DisplayName);
    return Results.Ok(new GuestAuthResponse
    {
        AccessToken = token,
        PlayerId = player.Id,
        IsNewAccount = isNew
    });
});

app.MapGet("/api/player/profile", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetProfileAsync(playerId, ct));
}).RequireAuthorization();

// --- Pass 2: Cultivation & Offline Claims ---
app.MapPost("/api/cultivation/sync", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.SyncCultivationAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/cultivation/offline-claim", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.ClaimOfflineAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/cultivation/refine", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.RefineSubStageAsync(playerId, ct));
}).RequireAuthorization();

// --- Pass 3: Ledger, VIP & Mockable IAP ---
app.MapPost("/api/vip/daily-claim", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.ClaimDailyVipAsync(playerId, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapPost("/api/iap/verify", async (HttpContext ctx, IapVerifyRequest req, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.VerifyIapAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapGet("/api/economy/ledger", async (HttpContext ctx, int? limit, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetLedgerAsync(playerId, limit ?? 50, ct));
}).RequireAuthorization();

// --- Pass 4: Gacha Engine (Pavilion of Lost Arts) ---
app.MapGet("/api/gacha/banners", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetGachaBannersAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/gacha/pull", async (HttpContext ctx, GachaPullRequest req, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.PullGachaAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

// --- Pass 5: Combat Verification & Breakthrough Trials ---
app.MapPost("/api/combat/trial/start", async (HttpContext ctx, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.StartBreakthroughTrialAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/combat/trial/complete", async (HttpContext ctx, TrialCompleteRequest req, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.CompleteBreakthroughTrialAsync(playerId, req, ct));
}).RequireAuthorization();

app.MapPost("/api/combat/trial/recover", async (HttpContext ctx, TrialRecoverRequest req, AuthoritativeGameplayService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.RecoverMeridiansAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

// --- M4: All 11 Organizations, Sect Transfer, Betrayal & Oathbreaker Bounties ---
app.MapGet("/api/organizations", async (HttpContext ctx, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetOrganizationsAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/organizations/{orgId}/trial/start", async (HttpContext ctx, string orgId, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.StartOrgEntryTrialAsync(playerId, orgId, ct));
}).RequireAuthorization();

app.MapPost("/api/organizations/{orgId}/trial/complete", async (HttpContext ctx, string orgId, OrgTrialCompleteRequest req, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.CompleteOrgEntryTrialAsync(playerId, orgId, req, ct));
}).RequireAuthorization();

app.MapPost("/api/organizations/transfer", async (HttpContext ctx, SectTransferRequest req, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.TransferSectAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapPost("/api/organizations/betray/start", async (HttpContext ctx, BetrayStartRequest req, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.StartBetrayalAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapPost("/api/organizations/betray/complete", async (HttpContext ctx, BetrayCompleteRequest req, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.CompleteBetrayalAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapGet("/api/bounties/oathbreakers", async (HttpContext ctx, OrganizationAndBetrayalService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetOathbreakerBountiesAsync(playerId, ct));
}).RequireAuthorization();

// --- M5: 3 Crafting Stations, Martial Exchange (Anti-RMT), Co-op Bosses & Investigation Board ---
app.MapGet("/api/crafting/recipes", () => Results.Ok(MurimRise.Core.Config.CraftingAndInvestigationCatalog.Recipes)).RequireAuthorization();

app.MapGet("/api/crafting/jobs", async (HttpContext ctx, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetCraftingJobsAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/crafting/start", async (HttpContext ctx, StartCraftRequest req, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.StartCraftAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapPost("/api/crafting/{jobId:guid}/claim", async (HttpContext ctx, Guid jobId, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.ClaimCraftAsync(playerId, jobId, ct));
}).RequireAuthorization();

app.MapGet("/api/market/orderbook/{itemId}", async (string itemId, EconomySocialInvestigationService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetMarketOrderBookAsync(itemId, ct))).RequireAuthorization();

app.MapPost("/api/market/list", async (HttpContext ctx, CreateMarketListingRequest req, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.CreateMarketListingAsync(playerId, req, ct));
}).RequireAuthorization();

app.MapPost("/api/market/buy-lowest", async (HttpContext ctx, BuyLowestMarketRequest req, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.BuyLowestListingAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.MapGet("/api/investigation/board", async (HttpContext ctx, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.GetInvestigationBoardAsync(playerId, ct));
}).RequireAuthorization();

app.MapPost("/api/investigation/unlock", async (HttpContext ctx, UnlockClueRequest req, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.UnlockClueEvidenceAsync(playerId, req, ct));
}).RequireAuthorization();

app.MapGet("/api/coop/boss/active", async (EconomySocialInvestigationService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetOrSpawnActiveCoopBossAsync(ct))).RequireAuthorization();

app.MapPost("/api/coop/boss/contribute", async (HttpContext ctx, CoopBossContributeRequest req, EconomySocialInvestigationService svc, CancellationToken ct) =>
{
    Guid playerId = JwtTokenService.GetPlayerId(ctx.User);
    return Results.Ok(await svc.ContributeToCoopBossAsync(playerId, req, GetIdemKey(ctx), ct));
}).RequireAuthorization();

app.Run();

public partial class Program { }
