-- Murim Rise M6 — Seasonal Faction Wars, Regional Truce Meter, 30-Day Asymmetric Leadership & Faction Red Envelopes

CREATE TABLE IF NOT EXISTS seasons (
    season_number INT PRIMARY KEY,
    current_week INT NOT NULL CHECK (current_week >= 1 AND current_week <= 4),
    regional_truce_percent DOUBLE PRECISION NOT NULL DEFAULT 0 CHECK (regional_truce_percent >= 0 AND regional_truce_percent <= 100),
    orthodox_war_score DOUBLE PRECISION NOT NULL DEFAULT 0,
    cult_war_score DOUBLE PRECISION NOT NULL DEFAULT 0,
    orthodox_supply_buff_pct DOUBLE PRECISION NOT NULL DEFAULT 0,
    cult_supply_buff_pct DOUBLE PRECISION NOT NULL DEFAULT 0,
    started_utc TIMESTAMPTZ NOT NULL,
    updated_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS war_front_contributions (
    id UUID PRIMARY KEY,
    season_number INT NOT NULL,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    faction TEXT NOT NULL,
    org_id TEXT,
    front TEXT NOT NULL,
    points_awarded DOUBLE PRECISION NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_war_front_season_faction ON war_front_contributions (season_number, faction, org_id);

CREATE TABLE IF NOT EXISTS leadership_candidacies (
    season_number INT NOT NULL,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    faction TEXT NOT NULL,
    org_id TEXT,
    assembly_or_gauntlet_score DOUBLE PRECISION NOT NULL DEFAULT 0,
    council_votes_received BIGINT NOT NULL DEFAULT 0,
    crowned_title TEXT NOT NULL DEFAULT 'None',
    term_expires_utc TIMESTAMPTZ,
    PRIMARY KEY (season_number, player_id)
);

CREATE TABLE IF NOT EXISTS alliance_council_votes (
    season_number INT NOT NULL,
    voter_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    candidate_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    vote_weight INT NOT NULL DEFAULT 1,
    voted_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (season_number, voter_player_id)
);

CREATE TABLE IF NOT EXISTS strategic_decrees (
    id UUID PRIMARY KEY,
    faction TEXT NOT NULL,
    issued_by_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    decree_kind TEXT NOT NULL,
    bonus_percent DOUBLE PRECISION NOT NULL,
    issued_utc TIMESTAMPTZ NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_strategic_decrees_faction_issued ON strategic_decrees (faction, issued_utc DESC);

CREATE TABLE IF NOT EXISTS faction_red_envelopes (
    id UUID PRIMARY KEY,
    faction TEXT NOT NULL,
    sender_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    sender_display_name TEXT NOT NULL,
    label TEXT NOT NULL,
    remaining_jade_pool BIGINT NOT NULL CHECK (remaining_jade_pool >= 0),
    remaining_slots INT NOT NULL CHECK (remaining_slots >= 0),
    created_utc TIMESTAMPTZ NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS red_envelope_claims (
    envelope_id UUID NOT NULL REFERENCES faction_red_envelopes(id) ON DELETE CASCADE,
    claimer_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    jade_claimed BIGINT NOT NULL,
    claimed_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (envelope_id, claimer_player_id)
);
