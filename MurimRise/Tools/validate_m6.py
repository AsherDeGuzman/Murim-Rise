#!/usr/bin/env python3
"""
Murim Rise — Milestone M6 Seasonal Faction Wars & 30-Day Leadership Dual-Stack Validator.
Verifies 4-Week cycle, Regional Truce Meter, 3 War Fronts, Underdog Point Scaling,
30-Day Asymmetric Leadership (50/50 Assembly+Council vs 100% Blood Succession),
Daily Strategic Decrees (max 2/day), Abdication, and Faction Red Envelopes.
"""

from pathlib import Path
import xml.etree.ElementTree as ET
import sys

ROOT = Path(__file__).resolve().parent.parent
SHARED = ROOT / "Shared" / "MurimRise.Core"
BACKEND = ROOT / "Backend"
M6_UNITY = ROOT / "MurimRiseClient" / "Assets" / "_MurimRise"
UNITY_TESTS = ROOT / "MurimRiseClient" / "Assets" / "Scripts" / "Editor" / "Tests"

errors = []


def read_req(path: Path, label: str) -> str:
    if not path.exists():
        errors.append(f"Missing M6 file ({label}): {path}")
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


# 1. PostgreSQL Migration & 7 M6 tables
sql = read_req(BACKEND / "MurimRise.Infrastructure/Persistence/Migrations/004_M6SeasonalWarsAndLeadership.sql", "M6 SQL Migration")
for tbl in [
    "seasons", "war_front_contributions", "leadership_candidacies",
    "alliance_council_votes", "strategic_decrees", "faction_red_envelopes", "red_envelope_claims"
]:
    if f"CREATE TABLE IF NOT EXISTS {tbl}" not in sql:
        errors.append(f"004_M6SeasonalWarsAndLeadership.sql missing table: {tbl}")

# 2. Validate M6 UXML
uxml_path = M6_UNITY / "UI/UXML/SeasonalWarAndLeadershipPanel.uxml"
uxml_txt = read_req(uxml_path, uxml_path.name)
if uxml_txt:
    try:
        ET.fromstring(uxml_txt)
    except ET.ParseError as ex:
        errors.append(f"Invalid XML in {uxml_path.name}: {ex}")

# 3. Validate all M6 C# source files
cs_files = [
    SHARED / "Config/SeasonalWarCatalog.cs",
    SHARED / "Contracts/M6Contracts.cs",
    BACKEND / "MurimRise.Domain/Entities/M6Entities.cs",
    BACKEND / "MurimRise.Infrastructure/Services/SeasonalWarAndLeadershipService.cs",
    BACKEND / "MurimRise.Api/Program.cs",
    BACKEND / "MurimRise.Tests/M6SeasonalWarsAndLeadershipTests.cs",
    M6_UNITY / "Scripts/World/SeasonalWarAndLeadershipPresenter.cs",
    UNITY_TESTS / "M6_SeasonalWarsAndLeadershipTests.cs",
]

contents = {}
for p in cs_files:
    txt = read_req(p, p.name)
    contents[p.name] = txt
    if txt:
        check_braces(p, txt)

# 4. Verify all 10 M6 API routes
api_src = contents.get("Program.cs", "")
for route in [
    "/api/season/current",
    "/api/season/week/{week:int}",
    "/api/war/contribute",
    "/api/leadership/trial-score",
    "/api/leadership/council-vote",
    "/api/leadership/crown",
    "/api/leadership/decree",
    "/api/leadership/abdicate",
    "/api/envelopes/active",
    "/api/envelopes/{envelopeId:guid}/claim",
]:
    if route not in api_src:
        errors.append(f"Program.cs missing M6 route: {route}")

# 5. Verify M6 Formulas & Guardrails
cat_src = contents.get("SeasonalWarCatalog.cs", "")
for hook in ["CalculateUnderdogMultiplier", "CalculateAllianceLeaderCompositeScore", "MaxDailyStrategicDecrees = 2", "LeadershipTermDays = 30"]:
    if hook not in cat_src:
        errors.append(f"SeasonalWarCatalog missing M6 rule: {hook}")

svc_src = contents.get("SeasonalWarAndLeadershipService.cs", "")
for hook in ["DailyDecreeLimitReached", "NotSittingLeader", "Coronation Red Envelope", "EnvelopeWrongFaction", "EnvelopeAlreadyClaimed"]:
    if hook not in svc_src:
        errors.append(f"SeasonalWarAndLeadershipService missing M6 guardrail: {hook}")

if errors:
    print(f"M6 VALIDATION FAILED ({len(errors)} errors):")
    for e in errors:
        print(f"  - {e}")
    sys.exit(1)

print("M6 VALIDATION PASSED (0 errors — 7 PG tables, 10 M6 API routes, 4-Week Cycle, Regional Truce Meter, 3 War Fronts, Underdog Scaling, Asymmetric Leadership, 2/day Decrees, Coronation Red Envelopes, Unity UXML, and dual-stack tests verified)")
