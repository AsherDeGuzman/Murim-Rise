-- Murim Rise M5 — Crafting Stations, Martial Exchange Anti-RMT, Co-op Bosses & Investigation Board

ALTER TABLE player_inventory_items
    ADD COLUMN IF NOT EXISTS is_bound BOOLEAN NOT NULL DEFAULT FALSE;

CREATE TABLE IF NOT EXISTS crafting_jobs (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    station TEXT NOT NULL,
    recipe_id TEXT NOT NULL,
    output_item_id TEXT NOT NULL,
    output_quantity BIGINT NOT NULL DEFAULT 1,
    org_synergy_bonus_percent DOUBLE PRECISION NOT NULL DEFAULT 0,
    started_utc TIMESTAMPTZ NOT NULL,
    completes_utc TIMESTAMPTZ NOT NULL,
    is_claimed BOOLEAN NOT NULL DEFAULT FALSE
);
CREATE INDEX IF NOT EXISTS ix_crafting_jobs_player_station ON crafting_jobs (player_id, station, is_claimed);

CREATE TABLE IF NOT EXISTS market_listings (
    id UUID PRIMARY KEY,
    seller_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    item_id TEXT NOT NULL,
    currency TEXT NOT NULL,
    quantity BIGINT NOT NULL CHECK (quantity > 0),
    unit_price BIGINT NOT NULL CHECK (unit_price > 0),
    status TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL,
    sold_utc TIMESTAMPTZ
);
CREATE INDEX IF NOT EXISTS ix_market_listings_lowest_price ON market_listings (item_id, status, unit_price ASC, created_utc ASC);

CREATE TABLE IF NOT EXISTS market_price_averages (
    item_id TEXT PRIMARY KEY,
    currency TEXT NOT NULL,
    rolling_7day_avg_price BIGINT NOT NULL CHECK (rolling_7day_avg_price > 0),
    trade_sample_count BIGINT NOT NULL DEFAULT 1,
    updated_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS player_investigation_clues (
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    clue_id TEXT NOT NULL,
    orthodox_half_unlocked BOOLEAN NOT NULL DEFAULT FALSE,
    cult_half_unlocked BOOLEAN NOT NULL DEFAULT FALSE,
    updated_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (player_id, clue_id)
);

CREATE TABLE IF NOT EXISTS coop_boss_raids (
    id UUID PRIMARY KEY,
    boss_id TEXT NOT NULL,
    boss_name TEXT NOT NULL,
    max_hp DOUBLE PRECISION NOT NULL,
    remaining_hp DOUBLE PRECISION NOT NULL,
    status TEXT NOT NULL,
    started_utc TIMESTAMPTZ NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS coop_boss_contributions (
    raid_id UUID NOT NULL REFERENCES coop_boss_raids(id) ON DELETE CASCADE,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    total_damage DOUBLE PRECISION NOT NULL DEFAULT 0,
    reward_claimed BOOLEAN NOT NULL DEFAULT FALSE,
    updated_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (raid_id, player_id)
);
