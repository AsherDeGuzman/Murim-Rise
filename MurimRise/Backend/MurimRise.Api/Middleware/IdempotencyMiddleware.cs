using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MurimRise.Api.Auth;
using MurimRise.Core.Contracts;
using MurimRise.Domain.Entities;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Api.Middleware;

/// <summary>
/// Mandatory Idempotency Middleware (M3 Spec Section 2):
/// Enforces X-Idempotency-Key on every authenticated mutating POST endpoint.
/// Replays cached StatusCode & JSON body from PostgreSQL idempotency_records without re-executing mutations.
/// </summary>
public sealed class IdempotencyMiddleware
{
    public const string HeaderName = "X-Idempotency-Key";
    private readonly RequestDelegate _next;

    public IdempotencyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, MurimRiseDbContext db, TimeProvider clock)
    {
        bool isPost = HttpMethods.IsPost(context.Request.Method);
        string path = context.Request.Path.Value ?? string.Empty;

        // Public auth routes and HMAC-authenticated external DTC Webshop webhooks do not use client X-Idempotency-Key
        // (webshop deduplicates idempotently via unique provider_event_id in webshop_orders)
        if (!isPost
            || path.StartsWith("/api/auth/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/webshop/webhook", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var keyVals) || string.IsNullOrWhiteSpace(keyVals.ToString()))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new ApiErrorResponse
            {
                ErrorCode = ErrorCodes.MissingIdempotencyKey,
                Message = $"Header '{HeaderName}' (UUID) is required on all mutating POST routes."
            }));
            return;
        }

        string idempotencyKey = keyVals.ToString().Trim();
        Guid playerId = JwtTokenService.GetPlayerId(context.User);

        var cached = await db.IdempotencyRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == idempotencyKey && r.PlayerId == playerId, context.RequestAborted);
        if (cached != null)
        {
            context.Response.StatusCode = cached.StatusCode;
            context.Response.ContentType = "application/json";
            context.Response.Headers["X-Idempotency-Replayed"] = "true";
            await context.Response.WriteAsync(cached.ResponseBody);
            return;
        }

        // Capture downstream response body so we can persist it atomically
        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);

            buffer.Seek(0, SeekOrigin.Begin);
            string responseText = await new StreamReader(buffer).ReadToEndAsync();

            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 500 && playerId != Guid.Empty)
            {
                db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    Key = idempotencyKey,
                    PlayerId = playerId,
                    Endpoint = path,
                    StatusCode = context.Response.StatusCode,
                    ResponseBody = string.IsNullOrWhiteSpace(responseText) ? "{}" : responseText,
                    CreatedUtc = clock.GetUtcNow().UtcDateTime
                });
                try
                {
                    await db.SaveChangesAsync(context.RequestAborted);
                }
                catch (DbUpdateException)
                {
                    // Concurrent replay beat us to inserting the key; safe to return current response
                }
            }

            buffer.Seek(0, SeekOrigin.Begin);
            await buffer.CopyToAsync(originalBody);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }
}
