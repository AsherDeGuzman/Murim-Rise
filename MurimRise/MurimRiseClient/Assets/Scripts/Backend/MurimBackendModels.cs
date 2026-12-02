using System;
using System.Collections.Generic;

namespace MurimRise.Backend
{
    [Serializable]
    public class CurrencyLedgerEntryDto
    {
        public string entryId;
        public string accountId;
        public long utcTimestampUnix;
        public string currencyType; // silver | bound_jade | market_jade | vip_xp
        public long delta;
        public long balanceAfter;
        public string reason;
        public string idempotencyKey;
        public string prevHash;
        public string entryHash;
    }

    [Serializable]
    public class GachaItemResultDto
    {
        public string itemId;
        public string name;
        public string category;
        public string rarity;
        public bool accountBound = true;
        public bool isDuplicateAwakening;
        public int newStarLevel;
        public bool triggeredHardPity;
    }

    [Serializable]
    public class GachaRollResultDto
    {
        public bool success;
        public string message;
        public string bannerId;
        public long jadeSpent;
        public int legendaryPityAfter;
        public int mythicPityAfter;
        public List<GachaItemResultDto> results = new List<GachaItemResultDto>();
    }

    [Serializable]
    public class FactionRedEnvelopeClientDto
    {
        public string envelopeId;
        public string senderUsername;
        public string factionId;
        public string envelopeTier;
        public long totalBoundJadePool;
        public int qiBonusPercent;
        public int remainingSlots;
        public bool claimedByMe;
    }

    [Serializable]
    public class TriggerOfferClientDto
    {
        public string offerId;
        public string triggerId;
        public string title;
        public string contents;
        public float priceUsd;
        public long expiresAtUtcUnix;
        public bool claimed;
    }

    [Serializable]
    public class ReceiptResultDto
    {
        public bool success;
        public string message;
        public string productId;
        public long marketJadeGranted;
        public long boundJadeGranted;
        public long vipXpGranted;
        public int newVipTier;
        public FactionRedEnvelopeClientDto redEnvelopeTriggered;
    }

    [Serializable]
    public class CombatSummaryDto
    {
        public string trialMode;
        public bool victory;
        public float elapsedSec;
        public float totalDamageDealt;
        public float bossMaxHp;
        public int skillCasts;
        public int perfectParries;
        public int perfectDodges;
        public int healingPillsUsed;
        public float clientReportedCp;
        public string sessionNonce;
    }

    [Serializable]
    public class CombatValidationDto
    {
        public bool verified;
        public string message;
        public List<string> auditFlags = new List<string>();
        public TriggerOfferClientDto triggerOfferUnlocked;
    }
}
