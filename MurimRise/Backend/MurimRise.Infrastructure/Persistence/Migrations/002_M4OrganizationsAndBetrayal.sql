-- Murim Rise M4 — All 11 Organizations & Betrayal PostgreSQL 16 Schema Migration

CREATE TABLE IF NOT EXISTS player_org_memberships (
    player_id UUID PRIMARY KEY REFERENCES players(id) ON DELETE CASCADE,
    faction TEXT NOT NULL DEFAULT 'Unaffiliated',
    org_id TEXT,
    org_rank INT NOT NULL DEFAULT 1 CHECK (org_rank >= 1 AND org_rank <= 5),
    contribution_tokens BIGINT NOT NULL DEFAULT 0 CHECK (contribution_tokens >= 0),
    joined_utc TIMESTAMPTZ NOT NULL,
    transfer_cooldown_until_utc TIMESTAMPTZ,
    betrayal_cooldown_until_utc TIMESTAMPTZ,
    is_leadership_holder BOOLEAN NOT NULL DEFAULT FALSE,
    apostate_until_utc TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS org_entry_trials (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    target_org_id TEXT NOT NULL,
    status TEXT NOT NULL,
    started_utc TIMESTAMPTZ NOT NULL,
    completed_utc TIMESTAMPTZ
);
CREATE INDEX IF NOT EXISTS ix_org_entry_trials_player ON org_entry_trials (player_id, target_org_id);

CREATE TABLE IF NOT EXISTS oathbreaker_bounties (
    id UUID PRIMARY KEY,
    target_player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    former_faction TEXT NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL,
    times_hunted INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE INDEX IF NOT EXISTS ix_oathbreaker_bounties_faction_active ON oathbreaker_bounties (former_faction, is_active, expires_utc);

CREATE TABLE IF NOT EXISTS betrayal_escape_sessions (
    id UUID PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    from_faction TEXT NOT NULL,
    to_faction TEXT NOT NULL,
    started_utc TIMESTAMPTZ NOT NULL,
    expires_utc TIMESTAMPTZ NOT NULL,
    status TEXT NOT NULL
);
