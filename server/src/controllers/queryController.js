const { query } = require("../config/db");
const { ok, httpError } = require("../utils/response");
const {
  parseDateRange,
  parseOptionalInt,
  parsePage,
  parseSteamId,
  parseOptionalString,
  toNumber,
} = require("../utils/params");
const { appendDateRange, parseJsonField } = require("../utils/sql");

async function findPlayerBySteamId(steamId) {
  const rows = await query(
    `SELECT id, steam_id, first_seen, last_seen, first_version, last_version
     FROM players
     WHERE steam_id = ?
     LIMIT 1`,
    [steamId]
  );
  if (!rows.length) {
    throw httpError(404, "Player not found");
  }
  return rows[0];
}

async function player(req, res) {
  const steamId = parseSteamId(req.query.steam_id, true);
  const playerRow = await findPlayerBySteamId(steamId);

  const [sessionRows, runRows] = await Promise.all([
    query(
      `SELECT
         COUNT(*) AS sessions,
         COALESCE(SUM(duration), 0) AS play_seconds
       FROM game_sessions
       WHERE player_id = ?`,
      [playerRow.id]
    ),
    query(
      `SELECT
         COUNT(*) AS level_attempts,
         COALESCE(SUM(result = 'complete'), 0) AS level_completes,
         COALESCE(SUM(result = 'fail'), 0) AS level_fails
       FROM level_runs
       WHERE player_id = ?`,
      [playerRow.id]
    ),
  ]);

  return ok(res, {
    player: {
      id: toNumber(playerRow.id),
      steam_id: playerRow.steam_id,
      first_seen: playerRow.first_seen,
      last_seen: playerRow.last_seen,
      first_version: playerRow.first_version,
      last_version: playerRow.last_version,
    },
    summary: {
      sessions: toNumber(sessionRows[0].sessions),
      play_seconds: toNumber(sessionRows[0].play_seconds),
      level_attempts: toNumber(runRows[0].level_attempts),
      level_completes: toNumber(runRows[0].level_completes),
      level_fails: toNumber(runRows[0].level_fails),
    },
  });
}

async function players(req, res) {
  const { page, pageSize, offset } = parsePage(req.query);
  const steamId = parseSteamId(req.query.steam_id, false);

  let where = "WHERE 1=1";
  const params = [];
  if (steamId) {
    where += " AND steam_id = ?";
    params.push(steamId);
  }

  const countRows = await query(`SELECT COUNT(*) AS total FROM players ${where}`, params);
  const items = await query(
    `SELECT id, steam_id, first_seen, last_seen, first_version, last_version
     FROM players
     ${where}
     ORDER BY last_seen DESC, id DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );

  return ok(res, {
    items: items.map((row) => ({
      id: toNumber(row.id),
      steam_id: String(row.steam_id),
      first_seen: row.first_seen,
      last_seen: row.last_seen,
      first_version: row.first_version,
      last_version: row.last_version,
    })),
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

async function playerSessions(req, res) {
  const steamId = parseSteamId(req.query.steam_id, true);
  const { page, pageSize, offset } = parsePage(req.query);
  const playerRow = await findPlayerBySteamId(steamId);

  const countRows = await query(
    "SELECT COUNT(*) AS total FROM game_sessions WHERE player_id = ?",
    [playerRow.id]
  );
  const total = toNumber(countRows[0].total);
  const items = await query(
    `SELECT
       session_id, game_version, start_time, end_time, duration, exit_reason
     FROM game_sessions
     WHERE player_id = ?
     ORDER BY start_time DESC
     LIMIT ? OFFSET ?`,
    [playerRow.id, pageSize, offset]
  );

  return ok(res, {
    items,
    page,
    page_size: pageSize,
    total,
  });
}

async function playerLevels(req, res) {
  const steamId = parseSteamId(req.query.steam_id, true);
  const { page, pageSize, offset } = parsePage(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  const level = parseOptionalInt(req.query.level, "level", 0, 100000);
  const playerRow = await findPlayerBySteamId(steamId);

  let where = "WHERE player_id = ?";
  const params = [playerRow.id];
  if (chapter != null) {
    where += " AND chapter = ?";
    params.push(chapter);
  }
  if (level != null) {
    where += " AND level = ?";
    params.push(level);
  }

  const countRows = await query(
    `SELECT COUNT(*) AS total FROM level_runs ${where}`,
    params
  );
  const items = await query(
    `SELECT
       run_id, chapter, level, attempt, start_time, end_time, duration,
       score, target_score, result, fail_reason, game_version
     FROM level_runs
     ${where}
     ORDER BY start_time DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );

  return ok(res, {
    items,
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

async function playerEvents(req, res) {
  const steamId = parseSteamId(req.query.steam_id, true);
  const { page, pageSize, offset } = parsePage(req.query);
  const { start, end } = parseDateRange(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  const level = parseOptionalInt(req.query.level, "level", 0, 100000);
  const eventName = parseOptionalString(req.query.event_name, "event_name", 64);
  const playerRow = await findPlayerBySteamId(steamId);

  let where = "WHERE player_id = ?";
  const params = [playerRow.id];
  if (eventName) {
    where += " AND event_name = ?";
    params.push(eventName);
  }
  if (chapter != null) {
    where += " AND chapter = ?";
    params.push(chapter);
  }
  if (level != null) {
    where += " AND level = ?";
    params.push(level);
  }
  where = appendDateRange(where, params, "server_time", start, end);

  const countRows = await query(`SELECT COUNT(*) AS total FROM events ${where}`, params);
  const rows = await query(
    `SELECT event_id, event_name, chapter, level, client_time, server_time, data
     FROM events
     ${where}
     ORDER BY server_time DESC, id DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );

  return ok(res, {
    items: rows.map((row) => ({
      event_id: row.event_id,
      event_name: row.event_name,
      chapter: row.chapter,
      level: row.level,
      client_time: row.client_time,
      server_time: row.server_time,
      data: parseJsonField(row.data),
    })),
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

async function level(req, res) {
  const { page, pageSize, offset } = parsePage(req.query);
  const { start, end } = parseDateRange(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  const levelNo = parseOptionalInt(req.query.level, "level", 0, 100000);
  const result = parseOptionalString(req.query.result, "result", 20);
  const gameVersion = parseOptionalString(req.query.game_version, "game_version", 32);

  if (chapter == null || levelNo == null) {
    throw httpError(400, "chapter and level are required");
  }

  let where = "WHERE r.chapter = ? AND r.level = ?";
  const params = [chapter, levelNo];
  if (result) {
    where += " AND r.result = ?";
    params.push(result);
  }
  if (gameVersion) {
    where += " AND r.game_version = ?";
    params.push(gameVersion);
  }
  where = appendDateRange(where, params, "start_time", start, end, "r");

  const countRows = await query(
    `SELECT COUNT(*) AS total
     FROM level_runs r
     ${where}`,
    params
  );
  const items = await query(
    `SELECT
       p.steam_id,
       r.attempt,
       r.duration,
       r.score,
       r.target_score,
       r.result,
       r.fail_reason,
       r.game_version,
       r.start_time
     FROM level_runs r
     INNER JOIN players p ON p.id = r.player_id
     ${where}
     ORDER BY r.start_time DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );

  return ok(res, {
    items,
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

async function events(req, res) {
  const { page, pageSize, offset } = parsePage(req.query);
  const { start, end } = parseDateRange(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  const levelNo = parseOptionalInt(req.query.level, "level", 0, 100000);
  const eventName = parseOptionalString(req.query.event_name, "event_name", 64);
  const gameVersion = parseOptionalString(req.query.game_version, "game_version", 32);
  const steamId = parseSteamId(req.query.steam_id, false);

  let playerId = null;
  if (steamId) {
    const playerRow = await findPlayerBySteamId(steamId);
    playerId = playerRow.id;
  }

  let where = "WHERE 1=1";
  const params = [];
  if (playerId != null) {
    where += " AND e.player_id = ?";
    params.push(playerId);
  }
  if (eventName) {
    where += " AND e.event_name = ?";
    params.push(eventName);
  }
  if (chapter != null) {
    where += " AND e.chapter = ?";
    params.push(chapter);
  }
  if (levelNo != null) {
    where += " AND e.level = ?";
    params.push(levelNo);
  }
  if (gameVersion) {
    where += " AND e.game_version = ?";
    params.push(gameVersion);
  }
  where = appendDateRange(where, params, "server_time", start, end, "e");

  const countRows = await query(
    `SELECT COUNT(*) AS total FROM events e ${where}`,
    params
  );
  const rows = await query(
    `SELECT
       e.event_id, e.event_name, e.chapter, e.level,
       e.client_time, e.server_time, e.game_version, e.data,
       p.steam_id
     FROM events e
     INNER JOIN players p ON p.id = e.player_id
     ${where}
     ORDER BY e.server_time DESC, e.id DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );

  return ok(res, {
    items: rows.map((row) => ({
      event_id: row.event_id,
      steam_id: row.steam_id,
      event_name: row.event_name,
      chapter: row.chapter,
      level: row.level,
      client_time: row.client_time,
      server_time: row.server_time,
      game_version: row.game_version,
      data: parseJsonField(row.data),
    })),
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

module.exports = {
  player,
  players,
  playerSessions,
  playerLevels,
  playerEvents,
  level,
  events,
};
