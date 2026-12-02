$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$cult = Get-Content "$base\cultivation_realms.json" -Raw | ConvertFrom-Json
$orgs = Get-Content "$base\organizations.json" -Raw | ConvertFrom-Json
$mon  = Get-Content "$base\monetization_vip_gacha.json" -Raw | ConvertFrom-Json
$eco  = Get-Content "$base\economy_crafting_seasons.json" -Raw | ConvertFrom-Json

$errors = @()

if ($cult.realms.Count -ne 9) { $errors += "Expected 9 realms, got $($cult.realms.Count)" }
if ($cult.subStageMultipliers.Count -ne 4) { $errors += "Expected 4 sub-stages, got $($cult.subStageMultipliers.Count)" }

$recipeOutputs = @()
foreach ($st in $eco.craftingStations.stations) {
  foreach ($r in $st.recipes) { $recipeOutputs += $r.outputItemId }
}

foreach ($r in $cult.realms) {
  if ($null -ne $r.nextMajorBreakthrough) {
    $bt = $r.nextMajorBreakthrough
    if ($recipeOutputs -notcontains $bt.requiredPillId) {
      $errors += "Missing Alchemy recipe for $($bt.requiredPillId)"
    }
    $manualBonus = [math]::Round((($bt.trialRecommendedAutoCp - $bt.trialClearableManualCp) / $bt.trialRecommendedAutoCp) * 100.0, 1)
    if ($manualBonus -lt 15 -or $manualBonus -gt 25) {
      $errors += "Manual skill bonus out of 15-25% range on $($r.id): $manualBonus%"
    }
  }
}

if ($recipeOutputs -notcontains $cult.breakthroughRules.majorRealmBreakthrough.meridianRecoverySkipItemId) {
  $errors += "Missing calming_pill recipe"
}

if ($orgs.organizations.Count -ne 11) { $errors += "Expected 11 orgs, got $($orgs.organizations.Count)" }
$orth = ($orgs.organizations | Where-Object { $_.factionId -eq 'orthodox_alliance' }).Count
$cultCount = ($orgs.organizations | Where-Object { $_.factionId -eq 'heavenly_demon_cult' }).Count
if ($orth -ne 7 -or $cultCount -ne 4) { $errors += "Expected 7 Orthodox + 4 Cult, got $orth + $cultCount" }

foreach ($o in $orgs.organizations) {
  if ($o.starterSkills.Count -ne 2) { $errors += "Org $($o.id) must have exactly 2 starter skills" }
}

if ($mon.vipPatronage.tiers.Count -ne 16) { $errors += "Expected VIP 0..15 (16 rows)" }
$prevXp = -1
foreach ($t in $mon.vipPatronage.tiers) {
  if ($t.cumulativeVipXp -le $prevXp) { $errors += "Non-monotonic VIP XP at tier $($t.tier)" }
  $prevXp = $t.cumulativeVipXp
  if ($t.marketplaceTaxPercent -lt 5.0 -or $t.marketplaceTaxPercent -gt 10.0) { $errors += "Tax out of 5-10% at VIP $($t.tier)" }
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
  if ([math]::Abs($raritySum - 100.0) -gt 0.0001) { $errors += "Rarity sum != 100 in $($b.bannerId)" }
  if ([math]::Abs($itemSum - 100.0) -gt 0.0001) { $errors += "Item sum != 100 in $($b.bannerId)" }
  foreach ($prop in $b.rarityWeightsPercent.PSObject.Properties) {
    $diff = [math]::Abs(([double]$prop.Value) - ([double]$byRarity[$prop.Name]))
    if ($diff -gt 0.0001) { $errors += "Rarity mismatch in $($b.bannerId) for $($prop.Name)" }
  }
}

if ($eco.seasonalFactionWars.weeks.Count -ne 4) { $errors += "Expected 4 season weeks" }
foreach ($w in $eco.seasonalFactionWars.weeks) {
  if (($w.week -in @(3,4)) -and $w.betrayalOpen) { $errors += "Betrayal must be locked in Week $($w.week)" }
  if (($w.week -in @(1,2)) -and (-not $w.betrayalOpen)) { $errors += "Betrayal must be open in Week $($w.week)" }
}

if ($errors.Count -gt 0) {
  Write-Host "M0 VALIDATION FAILED:" -ForegroundColor Red
  $errors | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
  exit 1
}

Write-Host "M0 VALIDATION PASSED (0 errors)" -ForegroundColor Green
