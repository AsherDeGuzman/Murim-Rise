-- Murim Rise M3 Authoritative Backend — Initial PostgreSQL 16 Schema Migration

CREATE TABLE IF NOT EXISTS accounts (
    id UUID PRIMARY KEY,
    device_id TEXT NOT NULL UNIQUE,
    email TEXT UNIQUE,
    password_hash TEXT,
    created_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS players (
    id UUID PRIMARY KEY,
    account_id UUID NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
    display_name TEXT NOT NULL,
    realm_index INT NOT NULL CHECK (realm_index >= 1 AND realm_index <= 9),
    sub_stage INT NOT NULL CHECK (sub_stage >= 1 AND sub_stage <= 4),
    current_qi DOUBLE PRECISION NOT NULL DEFAULT 0,
    silver BIGINT NOT NULL DEFAULT 0 CHECK (silver >= 0),
    jade BIGINT NOT NULL DEFAULT 0 CHECK (jade >= 0),
    vip_level INT NOT NULL DEFAULT 0 CHECK (vip_level >= 0 AND vip_level <= 15),
    vip_xp BIGINT NOT NULL DEFAULT 0 CHECK (vip_xp >= 0),
    has_supreme_card BOOLEAN NOT NULL DEFAULT FALSE,
    last_saved_utc TIMESTAMPTZ NOT NULL,
    last_daily_vip_claim_utc TIMESTAMPTZ,
    meridian_recovery_until_utc TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS currency_ledger (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    currency_type TEXT NOT NULL,
    delta BIGINT NOT NULL,
    balance_after BIGINT NOT NULL,
    reason TEXT NOT NULL,
    idempotency_key TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_currency_ledger_player_created ON currency_ledger (player_id, created_utc DESC);

CREATE TABLE IF NOT EXISTS idempotency_records (
    key TEXT PRIMARY KEY,
    player_id UUID NOT NULL,
    endpoint TEXT NOT NULL,
    status_code INT NOT NULL,
    response_body JSONB NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS iap_receipts (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    store_platform TEXT NOT NULL,
    receipt_token TEXT NOT NULL UNIQUE,
    product_id TEXT NOT NULL,
    usd_cents INT NOT NULL,
    jade_granted BIGINT NOT NULL,
    vip_xp_granted BIGINT NOT NULL,
    verified_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS player_first_purchase_flags (
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    product_id TEXT NOT NULL,
    claimed_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (player_id, product_id)
);

CREATE TABLE IF NOT EXISTS gacha_pity_states (
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    banner_id TEXT NOT NULL,
    pulls_since_epic INT NOT NULL DEFAULT 0,
    pulls_since_legendary INT NOT NULL DEFAULT 0,
    pulls_since_mythic INT NOT NULL DEFAULT 0,
    guaranteed_featured_next BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (player_id, banner_id)
);

CREATE TABLE IF NOT EXISTS player_inventory_items (
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    item_id TEXT NOT NULL,
    item_type TEXT NOT NULL,
    quantity BIGINT NOT NULL DEFAULT 0,
    star_level INT NOT NULL DEFAULT 1,
    PRIMARY KEY (player_id, item_id)
);

CREATE TABLE IF NOT EXISTS trial_sessions (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    target_realm INT NOT NULL,
    snapshot_atk DOUBLE PRECISION NOT NULL,
    snapshot_hp DOUBLE PRECISION NOT NULL,
    snapshot_def DOUBLE PRECISION NOT NULL,
    snapshot_cp DOUBLE PRECISION NOT NULL,
    started_utc TIMESTAMPTZ NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL,
    status TEXT NOT NULL
);
