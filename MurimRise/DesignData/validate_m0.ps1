$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$streamingDir = Join-Path (Split-Path -Parent $base) "MurimRiseClient\Assets\StreamingAssets\DesignData"

$cult = Get-Content "$base\cultivation_realms.json" -Raw | ConvertFrom-Json
$orgs = Get-Content "$base\organizations.json" -Raw | ConvertFrom-Json
$mon  = Get-Content "$base\monetization_vip_gacha.json" -Raw | ConvertFrom-Json
$eco  = Get-Content "$base\economy_crafting_seasons.json" -Raw | ConvertFrom-Json

$errors = @()

# 1. Grounded Realm Ladder & Exact M0 Progression Formulas
$expectedBaseQi = @(2, 8, 30, 110, 380, 1300, 4200, 13000, 40000)
$expectedCaps   = @(4, 6, 8, 8, 10, 10, 12, 12, 12)
$expectedPills  = @(1, 2, 3, 5, 8, 12, 20, 35, 50)

if ($cult.realms.Count -ne 9) { $errors += "Expected 9 realms, got $($cult.realms.Count)" }
if ($cult.subStageMultipliers.Count -ne 4) { $errors += "Expected 4 sub-stages, got $($cult.subStageMultipliers.Count)" }
if (-not $cult.breakthroughRules.zeroRngFailure) { $errors += "Breakthroughs must enforce zeroRngFailure = true" }
if ($cult.breakthroughRules.majorRealmBreakthrough.meridianRecoveryCooldownSec -ne 1800) {
  $errors += "Expected 1800s (30 min) Meridian Recovery cooldown"
}
if ($cult.breakthroughRules.majorRealmBreakthrough.meridianRecoverySkipJadeCost -ne 50) {
  $errors += "Expected 50 Jade Meridian Recovery instant-reset cost"
}

$recipeOutputs = @()
foreach ($st in $eco.craftingStations.stations) {
  foreach ($r in $st.recipes) { $recipeOutputs += $r.outputItemId }
}

for ($i = 0; $i -lt $cult.realms.Count; $i++) {
  $r = $cult.realms[$i]
  $Rnum = $i + 1
  if ([double]$r.baseQiPerSec -ne [double]$expectedBaseQi[$i]) {
    $errors += "Realm $Rnum ($($r.id)) baseQiPerSec=$($r.baseQiPerSec), expected $($expectedBaseQi[$i])"
  }
  if ([double]$r.baseOfflineCapHours -ne [double]$expectedCaps[$i]) {
    $errors += "Realm $Rnum ($($r.id)) baseOfflineCapHours=$($r.baseOfflineCapHours), expected $($expectedCaps[$i])"
  }
  for ($s = 1; $s -le 4; $s++) {
    $expectedCost = [math]::Round(100.0 * [math]::Pow(4.2, $Rnum - 1) * [math]::Pow(1.45, $s - 1))
    $actualCost = [long]$r.subStageQiCosts[$s - 1]
    if ($actualCost -ne $expectedCost) {
      $errors += "Realm $Rnum sub-stage $s cost=$actualCost, expected $expectedCost"
    }
  }

  if ($i -lt 8) {
    $bt = $r.nextMajorBreakthrough
    if ($null -eq $bt) {
      $errors += "Realm $Rnum ($($r.id)) missing nextMajorBreakthrough"
    } else {
      if ($bt.requiredPillQty -ne $expectedPills[$i]) {
        $errors += "Realm $Rnum pill qty=$($bt.requiredPillQty), expected $($expectedPills[$i])"
      }
      if ($recipeOutputs -notcontains $bt.requiredPillId) {
        $errors += "Missing Alchemy recipe for $($bt.requiredPillId)"
      }
      if ($bt.meridianRecoveryCooldownSec -ne 1800) {
        $errors += "Realm $Rnum recovery CD=$($bt.meridianRecoveryCooldownSec), expected 1800"
      }
      $manualBonus = [math]::Round((($bt.trialRecommendedAutoCp - $bt.trialClearableManualCp) / $bt.trialRecommendedAutoCp) * 100.0, 1)
      if ($manualBonus -lt 15.0 -or $manualBonus -gt 25.0) {
        $errors += "Manual skill bonus out of 15-25% range on $($r.id): $manualBonus%"
      }
    }
  } else {
    if ($null -ne $r.nextMajorBreakthrough) {
      $errors += "Martial Saint (Realm 9) must be the grounded cap (nextMajorBreakthrough = null)"
    }
    if ($r.endgameAscensionSink.requiredPillQty -ne 50) {
      $errors += "Martial Saint endgame sink must require 50x Saint Ascension Elixir"
    }
    if ($recipeOutputs -notcontains $r.endgameAscensionSink.requiredPillId) {
      $errors += "Missing Alchemy recipe for $($r.endgameAscensionSink.requiredPillId)"
    }
  }
}

if ($recipeOutputs -notcontains $cult.breakthroughRules.majorRealmBreakthrough.meridianRecoverySkipItemId) {
  $errors += "Missing calming_pill recipe in Alchemy Furnace"
}

# 2. All 11 Organizations & Starter Kit Balance Matrix
$expectedOrgIds = @("namgung", "mount_hua", "wudang", "shaolin", "tang", "zhuge", "beggars", "blood_demon", "shadow_demon", "asura_demon", "nether_demon")
if ($orgs.organizations.Count -ne 11) { $errors += "Expected 11 orgs, got $($orgs.organizations.Count)" }
$orth = ($orgs.organizations | Where-Object { $_.factionId -eq 'orthodox_alliance' }).Count
$cultCount = ($orgs.organizations | Where-Object { $_.factionId -eq 'heavenly_demon_cult' }).Count
if ($orth -ne 7 -or $cultCount -ne 4) { $errors += "Expected 7 Orthodox + 4 Cult, got $orth + $cultCount" }

$actualOrgIds = @($orgs.organizations | ForEach-Object { $_.id })
foreach ($eid in $expectedOrgIds) {
  if ($actualOrgIds -notcontains $eid) { $errors += "Missing canonical org ID: $eid" }
}

foreach ($o in $orgs.organizations) {
  if ($null -eq $o.passive -or [string]::IsNullOrWhiteSpace($o.passive.name)) {
    $errors += "Org $($o.id) missing passive trait"
  }
  if ($o.starterSkills.Count -ne 2) {
    $errors += "Org $($o.id) must have exactly 2 starter skills"
  } else {
    $s1 = $o.starterSkills[0]
    $s2 = $o.starterSkills[1]
    if ($s1.cooldownSec -lt 6.0 -or $s1.cooldownSec -gt 8.0) {
      $errors += "Org $($o.id) Skill 1 CD $($s1.cooldownSec)s out of 6-8s M0 budget"
    }
    if ($s2.cooldownSec -lt 14.0 -or $s2.cooldownSec -gt 18.0) {
      $errors += "Org $($o.id) Skill 2 CD $($s2.cooldownSec)s out of 14-18s M0 budget"
    }
  }
  if ($o.vfxPalette.primaryHex -notmatch '^#[0-9A-Fa-f]{6}$') {
    $errors += "Org $($o.id) invalid VFX primaryHex: $($o.vfxPalette.primaryHex)"
  }
}

# Cross-check crafting synergy org IDs
foreach ($st in $eco.craftingStations.stations) {
  foreach ($synOrg in $st.synergyOrganizations) {
    if ($actualOrgIds -notcontains $synOrg) {
      $errors += "Crafting station $($st.id) references unknown synergy org ID: $synOrg"
    }
  }
}

# 3. VIP Patronage & Gacha Drop Tables
if ($mon.currencyExchange.standardJadePerUsd -ne 60) { $errors += "Expected $1 USD = 60 Jade" }
if ($mon.currencyExchange.singlePullJade -ne 150 -or $mon.currencyExchange.tenPullJade -ne 1500) {
  $errors += "Expected 150 Jade single / 1,500 Jade 10-pull"
}
if ($mon.vipPatronage.vipXpPerUsd -ne 60) { $errors += "Expected $1 USD = 60 VIP XP" }
if ($mon.vipPatronage.dailyLoginVipXpDrip.xpPerDailyLogin -ne 15) { $errors += "Expected 15 VIP XP/day F2P drip" }

$expectedVipUsd = @(0, 1, 5, 15, 35, 75, 150, 300, 500, 800, 1200, 2000, 3500, 5000, 8000, 12000)
if ($mon.vipPatronage.tiers.Count -ne 16) { $errors += "Expected VIP 0..15 (16 rows)" }
$prevXp = -1
for ($i = 0; $i -lt $mon.vipPatronage.tiers.Count; $i++) {
  $t = $mon.vipPatronage.tiers[$i]
  $expXp = $expectedVipUsd[$i] * 60
  if ($t.cumulativeVipXp -ne $expXp) { $errors += "VIP $($t.tier) XP=$($t.cumulativeVipXp), expected $expXp" }
  if ($t.cumulativeVipXp -le $prevXp) { $errors += "Non-monotonic VIP XP at tier $($t.tier)" }
  $prevXp = $t.cumulativeVipXp
  if ($t.marketplaceTaxPercent -lt 5.0 -or $t.marketplaceTaxPercent -gt 10.0) { $errors += "Tax out of 5-10% at VIP $($t.tier)" }
}

if ($mon.pavilionOfLostArtsGacha.pullCosts.singlePullJade -ne 150 -or $mon.pavilionOfLostArtsGacha.pullCosts.tenPullJade -ne 1500) {
  $errors += "Gacha pullCosts must be 150 / 1500 Jade"
}
$shards = $mon.pavilionOfLostArtsGacha.duplicateAwakening.shardsPerDuplicate
if ($shards.mythic_forbidden -ne 60 -or $shards.legendary -ne 40 -or $shards.epic -ne 20 -or $shards.rare -ne 10) {
  $errors += "Expected duplicate shards 60/40/20/10"
}
if ($mon.pavilionOfLostArtsGacha.duplicateAwakening.skillMultiplierBonusPerStarPercent -ne 12) {
  $errors += "Expected +12% skill multiplier per awakening star"
}

foreach ($b in $mon.pavilionOfLostArtsGacha.banners) {
  $raritySum = 0.0
  foreach ($prop in $b.rarityWeightsPercent.PSObject.Properties) { $raritySum += [double]$prop.Value }
  $itemSum = 0.0
  $byRarity = @{}
  foreach ($it in $b.itemPool) {
    $itemSum += [double]$it.dropRatePercent
    if (-not $it.accountBound) { $errors += "Gacha item $($it.itemId) must be accountBound" }
    if (-not $byRarity.ContainsKey($it.rarity)) { $byRarity[$it.rarity] = 0.0 }
    $byRarity[$it.rarity] += [double]$it.dropRatePercent
  }
  if ([math]::Abs($raritySum - 100.0) -gt 0.0001) { $errors += "Rarity sum != 100 in $($b.bannerId) ($raritySum)" }
  if ([math]::Abs($itemSum - 100.0) -gt 0.0001) { $errors += "Item sum != 100 in $($b.bannerId) ($itemSum)" }
  foreach ($prop in $b.rarityWeightsPercent.PSObject.Properties) {
    $diff = [math]::Abs(([double]$prop.Value) - ([double]$byRarity[$prop.Name]))
    if ($diff -gt 0.0001) { $errors += "Rarity mismatch in $($b.bannerId) for $($prop.Name)" }
  }
  if (-not $b.pityRules.tenPullEpicPlusGuarantee) { $errors += "Banner $($b.bannerId) must enforce 10-pull Epic+ guarantee" }
  if ($b.pityRules.legendaryHardPity -ne 50) { $errors += "Banner $($b.bannerId) must enforce 50-pull Legendary hard pity" }
}

# 4. 4-Week Seasonal Cycle & Betrayal Lockout
if ($eco.seasonalFactionWars.weeks.Count -ne 4) { $errors += "Expected 4 season weeks" }
foreach ($w in $eco.seasonalFactionWars.weeks) {
  if (($w.week -in @(3,4)) -and $w.betrayalOpen) { $errors += "Betrayal must be locked in Week $($w.week)" }
  if (($w.week -in @(1,2)) -and (-not $w.betrayalOpen)) { $errors += "Betrayal must be open in Week $($w.week)" }
}

# 5. Unity StreamingAssets DesignData Parity Check
if (Test-Path $streamingDir) {
  foreach ($f in @("cultivation_realms.json", "organizations.json", "monetization_vip_gacha.json", "economy_crafting_seasons.json")) {
    $srcHash = (Get-FileHash (Join-Path $base $f) -Algorithm SHA256).Hash
    $dstPath = Join-Path $streamingDir $f
    if (-not (Test-Path $dstPath)) {
      $errors += "Missing StreamingAssets mirror: $f"
    } else {
      $dstHash = (Get-FileHash $dstPath -Algorithm SHA256).Hash
      if ($srcHash -ne $dstHash) {
        $errors += "StreamingAssets mirror out of sync with DesignData: $f"
      }
    }
  }
}

if ($errors.Count -gt 0) {
  Write-Host "M0 VALIDATION FAILED ($($errors.Count) errors):" -ForegroundColor Red
  $errors | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
  exit 1
}

Write-Host "M0 VALIDATION PASSED (0 errors — all 36 milestones, 11 orgs, VIP 0-15, Gacha banners, Crafting sinks, and StreamingAssets mirrors verified)" -ForegroundColor Green
