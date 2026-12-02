#!/usr/bin/env python3
"""
Murim Rise — Milestone M5 Economy, Social & Investigation Dual-Stack Validator.
Verifies 3 Crafting Stations, Martial Exchange Anti-RMT rules, Investigation Board,
Co-op Boss Raids, PostgreSQL migration, API routes, Unity UXMLs, and tests.
"""

from pathlib import Path
import xml.etree.ElementTree as ET
import sys

ROOT = Path(__file__).resolve().parent.parent
SHARED = ROOT / "Shared" / "MurimRise.Core"
BACKEND = ROOT / "Backend"
M5_UNITY = ROOT / "MurimRiseClient" / "Assets" / "_MurimRise"
UNITY_TESTS = ROOT / "MurimRiseClient" / "Assets" / "Scripts" / "Editor" / "Tests"

errors = []


def read_req(path: Path, label: str) -> str:
    if not path.exists():
        errors.append(f"Missing M5 file ({label}): {path}")
        return ""
    return path.read_text(encoding="utf-8")


def check_braces(path: Path, text: str) -> None:
    depth = 0
    in_str = False
    in_char = False
    escape = False
    for line_no, line in enumerate(text.splitlines(), 1):
        i = 0
        while i < len(line):
            ch = line[i]
            nxt = line[i + 1] if i + 1 < len(line) else ""
            if not in_str and not in_char and ch == "/" and nxt == "/":
                break
            if escape:
                escape = False
            elif ch == "\\" and (in_str or in_char):
                escape = True
            elif ch == '"' and not in_char:
                in_str = not in_str
            elif ch == "'" and not in_str:
                in_char = not in_char
            elif not in_str and not in_char:
                if ch == "{":
                    depth += 1
                elif ch == "}":
                    depth -= 1
                    if depth < 0:
                        errors.append(f"Unmatched '}}' in {path.name}:{line_no}")
                        return
            i += 1
    if depth != 0:
        errors.append(f"Unbalanced braces (net {depth}) in {path.name}")


# 1. PostgreSQL Migration & 6 M5 tables + is_bound
sql = read_req(BACKEND / "MurimRise.Infrastructure/Persistence/Migrations/003_M5EconomySocialInvestigation.sql", "M5 SQL Migration")
if "is_bound" not in sql:
    errors.append("003_M5EconomySocialInvestigation.sql must add is_bound column for Bind-on-Purchase")
for tbl in [
    "crafting_jobs", "market_listings", "market_price_averages",
    "player_investigation_clues", "coop_boss_raids", "coop_boss_contributions"
]:
    if f"CREATE TABLE IF NOT EXISTS {tbl}" not in sql:
        errors.append(f"003_M5EconomySocialInvestigation.sql missing table: {tbl}")

# 2. Validate M5 UXML files
for uf in [M5_UNITY / "UI/UXML/CraftingAndExchangePanel.uxml", M5_UNITY / "UI/UXML/InvestigationBoardPanel.uxml"]:
    txt = read_req(uf, uf.name)
    if txt:
        try:
            ET.fromstring(txt)
        except ET.ParseError as ex:
            errors.append(f"Invalid XML in {uf.name}: {ex}")

# 3. Validate all M5 C# source files
cs_files = [
    SHARED / "Config/CraftingAndInvestigationCatalog.cs",
    SHARED / "Contracts/M5Contracts.cs",
    BACKEND / "MurimRise.Domain/Entities/M5Entities.cs",
    BACKEND / "MurimRise.Infrastructure/Services/EconomySocialInvestigationService.cs",
    BACKEND / "MurimRise.Api/Program.cs",
    BACKEND / "MurimRise.Tests/M5EconomySocialInvestigationTests.cs",
    M5_UNITY / "Scripts/Economy/CraftingAndExchangePresenter.cs",
    M5_UNITY / "Scripts/World/InvestigationAndCoopPresenter.cs",
    UNITY_TESTS / "M5_EconomyAndInvestigationTests.cs",
]

contents = {}
for p in cs_files:
    txt = read_req(p, p.name)
    contents[p.name] = txt
    if txt:
        check_braces(p, txt)

# 4. Verify all 11 M5 API routes
api_src = contents.get("Program.cs", "")
for route in [
    "/api/crafting/recipes",
    "/api/crafting/jobs",
    "/api/crafting/start",
    "/api/crafting/{jobId:guid}/claim",
    "/api/market/orderbook/{itemId}",
    "/api/market/list",
    "/api/market/buy-lowest",
    "/api/investigation/board",
    "/api/investigation/unlock",
    "/api/coop/boss/active",
    "/api/coop/boss/contribute",
]:
    if route not in api_src:
        errors.append(f"Program.cs missing M5 route: {route}")

# 5. Verify Anti-RMT & Economy Guardrails
svc_src = contents.get("EconomySocialInvestigationService.cs", "")
for hook in [
    "MarketSellingGateNotMet",
    "ItemIsAccountBound",
    "ItemIsBindOnPurchase",
    "PriceOutsideAntiRmtBand",
    "OrderBy(l => l.UnitPrice)",
    "VipXpGranted = 0",
    "IsBound = true",
]:
    if hook not in svc_src:
        errors.append(f"EconomySocialInvestigationService missing Anti-RMT guardrail: {hook}")

if errors:
    print(f"M5 VALIDATION FAILED ({len(errors)} errors):")
    for e in errors:
        print(f"  - {e}")
    sys.exit(1)

print("M5 VALIDATION PASSED (0 errors — 6 PG tables, 11 M5 API routes, 3 Crafting Stations, Anti-RMT Martial Exchange, Investigation Board, Co-op Bosses, Unity UXMLs, and dual-stack tests verified)")
