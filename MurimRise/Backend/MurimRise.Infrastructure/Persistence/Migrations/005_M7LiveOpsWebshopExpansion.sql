-- Murim Rise M7 — Post-Launch LiveOps, DTC Webshop, Expanded Mastery Trees & Multi-Phase World Bosses

CREATE TABLE IF NOT EXISTS webshop_orders (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    provider TEXT NOT NULL,
    provider_event_id TEXT NOT NULL UNIQUE,
    sku_id TEXT NOT NULL,
    usd_cents INT NOT NULL CHECK (usd_cents > 0),
    base_jade BIGINT NOT NULL,
    bonus_jade BIGINT NOT NULL,
    vip_xp_granted BIGINT NOT NULL,
    fulfilled_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS liveops_events (
    id UUID PRIMARY KEY,
    event_key TEXT NOT NULL UNIQUE,
    event_type TEXT NOT NULL,
    starts_utc TIMESTAMPTZ NOT NULL,
    ends_utc TIMESTAMPTZ NOT NULL,
    config_json JSONB NOT NULL DEFAULT '{}'::jsonb,
    is_active BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE IF NOT EXISTS player_event_progress (
    event_id UUID NOT NULL REFERENCES liveops_events(id) ON DELETE CASCADE,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    points BIGINT NOT NULL DEFAULT 0,
    has_premium_pass BOOLEAN NOT NULL DEFAULT FALSE,
    claimed_tiers JSONB NOT NULL DEFAULT '[]'::jsonb,
    updated_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (event_id, player_id)
);

CREATE TABLE IF NOT EXISTS player_mastery_nodes (
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    organization_id TEXT NOT NULL,
    node_id TEXT NOT NULL,
    rank INT NOT NULL DEFAULT 1 CHECK (rank >= 1 AND rank <= 5),
    unlocked_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (player_id, organization_id, node_id)
);

CREATE TABLE IF NOT EXISTS world_boss_encounters (
    id UUID PRIMARY KEY,
    boss_key TEXT NOT NULL,
    phase INT NOT NULL DEFAULT 1 CHECK (phase >= 1 AND phase <= 3),
    max_hp BIGINT NOT NULL CHECK (max_hp > 0),
    current_hp BIGINT NOT NULL CHECK (current_hp >= 0),
    starts_utc TIMESTAMPTZ NOT NULL,
    ends_utc TIMESTAMPTZ NOT NULL,
    status TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS world_boss_rankings (
    encounter_id UUID NOT NULL REFERENCES world_boss_encounters(id) ON DELETE CASCADE,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    total_damage BIGINT NOT NULL DEFAULT 0,
    updated_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (encounter_id, player_id)
);
