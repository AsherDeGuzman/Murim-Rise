# MurimRiseServer — ASP.NET Core Authoritative Backend (Milestone M3)

Implements Master Plan Sections 09 & 11:
- **Account Authentication**: PBKDF2 password hashing + HMAC-SHA256 bearer session tokens (`/api/auth/register`, `/api/auth/login`, `/api/auth/guest`).
- **Canonical M0 Shared Data**: Reads directly from `../DesignData/*.json` (realms, VIP 0–15 tiers, gacha banners & exact drop tables, economy rules).
- **Immutable Currency Ledger**: Append-only SHA-256 hash-chained ledger (`DataStore/currency_ledger.jsonl`) recording every Silver, Bound Jade, Market Jade, and VIP XP mutation.
- **Server-Timestamped Offline Progression**: Strictly uses `DateTime.UtcNow` (`/api/offline/claim`) with VIP & Card caps.
- **Server-Side Pavilion Gacha**: Cryptographic RNG, hard pity (50 Legendary / 100 Featured Mythic / 120 Core Mythic), 1–5★ Duplicate Awakening, strictly Account-Bound (`/api/gacha/roll`, `/api/gacha/banners`).
- **Monetization & Compliance**: Platform receipt validation (`/api/store/validate-receipt`) with duplicate-transaction idempotency, regional age-gate enforcement, VIP 0–15 + free daily drip up to VIP 3 (`/api/vip/daily-drip`), First Top-Up, Passes, 2-hour Trigger Pop-Up Packs, and Faction Red Envelopes (`/api/envelopes`).
- **Anti-Cheat Combat Verification**: Server-side verification of DPS ceilings, minimum clear times, skill cooldown floors, and Blood Crucible no-healing rule (`/api/combat/validate-summary`, audit log in `DataStore/anticheat_audit.jsonl`).

## Quick Start (.NET 8 SDK)
```powershell
cd d:\Murim-RIse-Repository\Murim-Rise\MurimRise\MurimRiseServer
dotnet run
```
Server listens on `http://localhost:5188`. The Unity client (`MurimBackendClient`) automatically detects and connects to it on launch (and falls back seamlessly to its local SHA-256 authoritative mirror if offline).
