#!/usr/bin/env python3
"""
Murim Rise M7 Post-Launch LiveOps, DTC Webshop & Content Expansion Validator
Verifies Passes 1-5 across Shared Core, PostgreSQL Schema, ASP.NET Core API,
Backend xUnit Tests, Unity UI Toolkit UXML, ScriptableObjects, Editor Generator, and Unity EditMode Tests.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ERRORS = []


def check(cond: bool, msg: str):
    if not cond:
        ERRORS.append(msg)
        print(f"[FAIL] {msg}")
    else:
        print(f"[PASS] {msg}")


def read_text(rel_path: str) -> str:
    full = os.path.join(ROOT, rel_path)
    if not os.path.isfile(full):
        check(False, f"Missing required M7 file: {rel_path}")
        return ""
    with open(full, "r", encoding="utf-8") as f:
        return f.read()


def check_cs_braces(rel_path: str):
    txt = read_text(rel_path)
    if not txt:
        return
    # Strip string literals & line comments for clean brace balance check
    cleaned = re.sub(r"//.*", "", txt)
    cleaned = re.sub(r'"(?:\\.|[^"\\])*"', '""', cleaned)
    opens = cleaned.count("{")
    closes = cleaned.count("}")
    check(opens == closes and opens > 0, f"C# brace balance ({opens}=={closes}): {rel_path}")


def main():
    print("=== Murim Rise M7 Dual-Stack Verification ===")

    # 1. Required M7 Files & C# Syntax Balance
    m7_cs_files = [
        "Shared/MurimRise.Core/Config/M7ExpansionCatalog.cs",
        "Shared/MurimRise.Core/Contracts/M7Contracts.cs",
        "Backend/MurimRise.Domain/Entities/M7Entities.cs",
        "Backend/MurimRise.Infrastructure/Persistence/MurimRiseDbContext.cs",
        "Backend/MurimRise.Infrastructure/Services/LiveOpsWebshopExpansionService.cs",
        "Backend/MurimRise.Api/Middleware/IdempotencyMiddleware.cs",
        "Backend/MurimRise.Api/Program.cs",
        "Backend/MurimRise.Tests/M7LiveOpsWebshopExpansionTests.cs",
        "MurimRiseClient/Assets/_MurimRise/Scripts/LiveOps/LiveOpsAndMasteryPresenter.cs",
        "MurimRiseClient/Assets/_MurimRise/Scripts/Expansion/RegionConfigSO.cs",
        "MurimRiseClient/Assets/_MurimRise/Scripts/Expansion/WorldBossConfigSO.cs",
        "MurimRiseClient/Assets/_MurimRise/Editor/M7_ExpansionGenerator.cs",
        "MurimRiseClient/Assets/_MurimRise/Scripts/Expansion/WorldBossRaidPresenter.cs",
        "MurimRiseClient/Assets/Scripts/Editor/Tests/M7_LiveOpsAndExpansionTests.cs",
    ]
    for f in m7_cs_files:
        check_cs_braces(f)

    # 2. Pure C# Core Guardrail (zero UnityEngine in Shared/MurimRise.Core)
    for rel in ["Shared/MurimRise.Core/Config/M7ExpansionCatalog.cs", "Shared/MurimRise.Core/Contracts/M7Contracts.cs"]:
        txt = read_text(rel)
        check("using UnityEngine" not in txt, f"Pure C# guardrail (no UnityEngine): {rel}")

    # 3. M7ExpansionCatalog Completeness (11 Orgs x 2 Mastery Nodes = 22, 4 Regions, 5 World Bosses)
    cat = read_text("Shared/MurimRise.Core/Config/M7ExpansionCatalog.cs")
    all_11_orgs = [
        "namgung", "mount_hua", "wudang", "shaolin", "tang", "zhuge", "beggars",
        "blood_demon", "shadow_demon", "asura_demon", "nether_demon"
    ]
    for org in all_11_orgs:
        has_t2 = f'"{org}"' in cat and f'"{org}_t2_' in cat
        has_t3 = f'"{org}_t3_' in cat
        check(has_t2 and has_t3, f"M7ExpansionCatalog has Tier-2 & Tier-3 Secret Arts for org '{org}'")

    for reg in ["black_wind_valley", "demon_mountain", "ancient_battlefield", "secret_summit"]:
        check(f'"{reg}"' in cat, f"M7ExpansionCatalog defines Endgame Region '{reg}'")
    for boss in ["BlackPython", "IronApe", "BloodMoon", "SwordSpirit", "UsurperGrandmaster"]:
        check(f"WorldBossKey.{boss}" in cat, f"M7ExpansionCatalog defines World Boss '{boss}'")

    # 4. PostgreSQL Schema Migration 005 (6 M7 tables)
    sql = read_text("Backend/MurimRise.Infrastructure/Persistence/Migrations/005_M7LiveOpsWebshopExpansion.sql")
    for tbl in [
        "webshop_orders",
        "liveops_events",
        "player_event_progress",
        "player_mastery_nodes",
        "world_boss_encounters",
        "world_boss_rankings",
    ]:
        check(f"CREATE TABLE IF NOT EXISTS {tbl}" in sql, f"SQL migration 005 creates table '{tbl}'")
    check("provider_event_id" in sql and "UNIQUE" in sql, "webshop_orders enforces UNIQUE provider_event_id")

    # 5. DTC Webshop Security & Unified Ledger Checks
    svc = read_text("Backend/MurimRise.Infrastructure/Services/LiveOpsWebshopExpansionService.cs")
    check("HMACSHA256" in svc and "FixedTimeEquals" in svc, "LiveOpsWebshopExpansionService verifies HMAC-SHA256 in constant time")
    check("CurrencyLedger.Add" in svc and "webshop:" in svc, "DTC Webshop writes to unified immutable currency_ledger")
    check("PlayerInvestigationClues" in svc and "UsurperGrandmaster" in svc, "UsurperGrandmaster checks dual-faction Investigation Board clues")
    check("IsSuspended = true" in svc, "Mastery tree suspends prior organization ranks without deletion")

    # 6. IdempotencyMiddleware Webhook Bypass & 7 M7 API Routes in Program.cs
    mw = read_text("Backend/MurimRise.Api/Middleware/IdempotencyMiddleware.cs")
    check("/api/webshop/webhook" in mw, "IdempotencyMiddleware bypasses external /api/webshop/webhook")

    prog = read_text("Backend/MurimRise.Api/Program.cs")
    for route in [
        'MapPost("/api/webshop/webhook"',
        'MapGet("/api/liveops/active"',
        'MapPost("/api/liveops/events/{eventKey}/claim"',
        'MapGet("/api/mastery/tree"',
        'MapPost("/api/mastery/unlock"',
        'MapGet("/api/world-boss/active"',
        'MapPost("/api/world-boss/attack"',
    ]:
        check(route in prog, f"Program.cs maps M7 route {route}")

    # 7. Unity UI Toolkit UXML Well-Formed XML Checks
    uxml_files = [
        "MurimRiseClient/Assets/_MurimRise/UI/UXML/LiveOpsEventHub.uxml",
        "MurimRiseClient/Assets/_MurimRise/UI/UXML/MasteryTreePanel.uxml",
        "MurimRiseClient/Assets/_MurimRise/UI/UXML/WorldBossRaidHud.uxml",
    ]
    for ux in uxml_files:
        txt = read_text(ux)
        try:
            ET.fromstring(txt)
            check(True, f"Valid UI Toolkit UXML: {ux}")
        except ET.ParseError as ex:
            check(False, f"Invalid XML in {ux}: {ex}")

    # 8. Unity Editor Generator & Test Coverage Checks
    gen = read_text("MurimRiseClient/Assets/_MurimRise/Editor/M7_ExpansionGenerator.cs")
    check('[MenuItem("MurimRise/M7/Generate Expansion Assets")]' in gen, "M7_ExpansionGenerator exposes required MenuItem")
    for reg in ["black_wind_valley", "demon_mountain", "ancient_battlefield", "secret_summit"]:
        check(f'"{reg}"' in gen, f"M7_ExpansionGenerator generates Region '{reg}'")
    for boss in ["BlackPython", "IronApe", "BloodMoon", "SwordSpirit", "UsurperGrandmaster"]:
        check(f'"{boss}"' in gen, f"M7_ExpansionGenerator generates World Boss '{boss}'")

    backend_tests = read_text("Backend/MurimRise.Tests/M7LiveOpsWebshopExpansionTests.cs")
    check(backend_tests.count("[Fact]") >= 4, "M7 Backend xUnit suite has >= 4 [Fact] test methods")

    unity_tests = read_text("MurimRiseClient/Assets/Scripts/Editor/Tests/M7_LiveOpsAndExpansionTests.cs")
    check(unity_tests.count("[Test]") >= 4, "M7 Unity EditMode NUnit suite has >= 4 [Test] methods")

    print("\n============================================")
    if ERRORS:
        print(f"M7 VALIDATION FAILED ({len(ERRORS)} error(s)):")
        for e in ERRORS:
            print(f"  - {e}")
        sys.exit(1)
    else:
        print("M7 VALIDATION PASSED WITH 0 ERRORS!")


if __name__ == "__main__":
    main()
