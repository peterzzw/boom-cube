const { pool } = require("../config/db");
const { ok, fail, httpError } = require("../utils/response");
const { parseSteamId } = require("../utils/params");

const UUID_RE =
  /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;
const MAX_BATCH = 100;
const IMPORTANT_LEVEL = new Set(["level_start", "level_complete", "level_fail"]);

function asString(value, maxLen) {
  if (value == null) return null;
  const text = String(value).trim();
  if (!text) return null;
  return text.length > maxLen ? text.slice(0, maxLen) : text;
}

function asUuid(value) {
  const text = asString(value, 36);
  if (!text || !UUID_RE.test(text)) return null;
  return text;
}

function asInt(value) {
  if (value == null || value === "") return null;
  const num = Number(value);
  if (!Number.isInteger(num) || num < 0 || num > 100000) return null;
  return num;
}

function asDateTime(value) {
  if (value == null || value === "") return null;
  const text = String(value).trim();
  if (/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$/.test(text)) return text;
  const d = new Date(text);
  if (Number.isNaN(d.getTime())) return null;
  const pad = (n) => String(n).padStart(2, "0");
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} ${pad(
    d.getUTCHours()
  )}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())}`;
}

function nowSql() {
  const d = new Date();
  const pad = (n) => String(n).padStart(2, "0");
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} ${pad(
    d.getUTCHours()
  )}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())}`;
}

function dataObject(value) {
  if (value == null) return null;
  if (typeof value === "object" && !Array.isArray(value)) return value;
  return null;
}

function dataInt(data, key) {
  if (!data || data[key] == null || data[key] === "") return null;
  const num = Number(data[key]);
  if (!Number.isFinite(num)) return null;
  return Math.trunc(num);
}

function dataStr(data, key, maxLen) {
  if (!data || data[key] == null) return null;
  return asString(data[key], maxLen);
}

async function upsertPlayer(conn, steamId, version, seenAt) {
  await conn.query(
    `INSERT INTO players (steam_id, first_seen, last_seen, first_version, last_version)
     VALUES (?, ?, ?, ?, ?)
     ON DUPLICATE KEY UPDATE
       last_seen = VALUES(last_seen),
       last_version = VALUES(last_version)`,
    [steamId, seenAt, seenAt, version, version]
  );
  const [rows] = await conn.query(
    "SELECT id FROM players WHERE steam_id = ? LIMIT 1",
    [steamId]
  );
  if (!rows.length) throw httpError(500, "Failed to upsert player");
  return rows[0].id;
}

async function ensureSession(conn, sessionId, playerId, version, startTime) {
  if (!sessionId) return;
  await conn.query(
    `INSERT INTO game_sessions (session_id, player_id, game_version, start_time)
     VALUES (?, ?, ?, ?)
     ON DUPLICATE KEY UPDATE game_version = game_version`,
    [sessionId, playerId, version || "0.1", startTime]
  );
}

async function findOpenLevelRun(conn, playerId, sessionId, chapter, level) {
  if (chapter == null || level == null) return null;
  const [rows] = await conn.query(
    `SELECT run_id FROM level_runs
     WHERE player_id = ? AND session_id <=> ? AND chapter = ? AND level = ? AND end_time IS NULL
     ORDER BY start_time DESC
     LIMIT 1`,
    [playerId, sessionId, chapter, level]
  );
  return rows.length ? rows[0].run_id : null;
}

async function insertLevelRun(conn, runId, playerId, sessionId, chapter, level, attempt, startTime, version) {
  await conn.query(
    `INSERT INTO level_runs (
       run_id, player_id, session_id, chapter, level, attempt, start_time, game_version
     ) VALUES (?, ?, ?, ?, ?, ?, ?, ?)
     ON DUPLICATE KEY UPDATE run_id = run_id`,
    [
      runId,
      playerId,
      sessionId,
      chapter == null ? 0 : chapter,
      level == null ? 0 : level,
      attempt == null || attempt < 1 ? 1 : attempt,
      startTime,
      version || "0.1",
    ]
  );
}

async function finishLevelRun(conn, playerId, sessionId, chapter, level, event, data, endTime) {
  const runId = await findOpenLevelRun(conn, playerId, sessionId, chapter, level);
  if (!runId) return null;
  const result = event === "level_complete" ? "complete" : "fail";
  const failReason = result === "fail" ? dataStr(data, "fail_reason", 32) : null;
  await conn.query(
    `UPDATE level_runs
     SET end_time = ?, duration = ?, score = ?, target_score = ?, result = ?, fail_reason = ?
     WHERE run_id = ?`,
    [
      endTime,
      dataInt(data, "duration"),
      dataInt(data, "score"),
      dataInt(data, "target_score"),
      result,
      failReason,
      runId,
    ]
  );
  return runId;
}

async function ingestOne(conn, raw, serverTime) {
  if (!raw || typeof raw !== "object") {
    return { ok: false, error: "Invalid event" };
  }

  const eventId = asUuid(raw.event_id);
  const eventName = asString(raw.event_name, 64);
  if (!eventId || !eventName) {
    return { ok: false, error: "event_id and event_name are required" };
  }

  let steamId;
  try {
    steamId = parseSteamId(raw.steam_id, true);
  } catch (_err) {
    return { ok: false, error: "Invalid steam_id", event_id: eventId };
  }

  const sessionId = asUuid(raw.session_id);
  const gameVersion = asString(raw.game_version, 32) || "0.1";
  const chapter = asInt(raw.chapter);
  const level = asInt(raw.level);
  const clientTime = asDateTime(raw.client_time) || serverTime;
  const data = dataObject(raw.data);
  const clientRunId = asUuid(raw.run_id);

  const playerId = await upsertPlayer(conn, steamId, gameVersion, clientTime);
  await ensureSession(conn, sessionId, playerId, gameVersion, clientTime);

  if (eventName === "game_start" && sessionId) {
    await conn.query(
      `UPDATE game_sessions SET game_version = ?, start_time = ?
       WHERE session_id = ? AND end_time IS NULL`,
      [gameVersion, clientTime, sessionId]
    );
  }

  if (eventName === "game_exit" && sessionId) {
    await conn.query(
      `UPDATE game_sessions
       SET end_time = ?, duration = ?, exit_reason = ?
       WHERE session_id = ?`,
      [
        clientTime,
        dataInt(data, "duration"),
        dataStr(data, "exit_reason", 32) || "quit",
        sessionId,
      ]
    );
  }

  let dbRunId = null;
  if (eventName === "level_start") {
    dbRunId = eventId;
    await insertLevelRun(
      conn,
      dbRunId,
      playerId,
      sessionId,
      chapter,
      level,
      dataInt(data, "attempt"),
      clientTime,
      gameVersion
    );
  } else if (IMPORTANT_LEVEL.has(eventName)) {
    dbRunId = await finishLevelRun(
      conn,
      playerId,
      sessionId,
      chapter,
      level,
      eventName,
      data,
      clientTime
    );
  } else {
    dbRunId = await findOpenLevelRun(conn, playerId, sessionId, chapter, level);
  }

  // DB events.run_id FK → level_runs.run_id. Chapter 2 肉鸽 run_id 只进 data，不写 FK 列。
  const payload = data ? { ...data } : {};
  if (clientRunId && payload.run_id == null) payload.run_id = clientRunId;

  const jsonData = Object.keys(payload).length ? JSON.stringify(payload) : null;
  const [result] = await conn.query(
    `INSERT IGNORE INTO events (
       event_id, player_id, session_id, run_id, event_name,
       chapter, level, client_time, server_time, game_version, data
     ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, CAST(? AS JSON))`,
    [
      eventId,
      playerId,
      sessionId,
      dbRunId,
      eventName,
      chapter,
      level,
      clientTime,
      serverTime,
      gameVersion,
      jsonData,
    ]
  );

  return {
    ok: true,
    event_id: eventId,
    inserted: result.affectedRows > 0,
  };
}

async function ingest(req, res) {
  const body = req.body;
  const list = body && Array.isArray(body.events) ? body.events : null;
  if (!list) {
    return fail(res, "events array is required", 400);
  }
  if (list.length === 0) {
    return ok(res, { accepted: 0, inserted: 0, duplicates: 0, rejected: [] });
  }
  if (list.length > MAX_BATCH) {
    return fail(res, `Too many events (max ${MAX_BATCH})`, 400);
  }

  const serverTime = nowSql();
  const rejected = [];
  let accepted = 0;
  let inserted = 0;
  const conn = await pool.getConnection();
  try {
    await conn.beginTransaction();
    for (let i = 0; i < list.length; i++) {
      try {
        const result = await ingestOne(conn, list[i], serverTime);
        if (!result.ok) {
          rejected.push({ index: i, event_id: result.event_id || null, error: result.error });
          continue;
        }
        accepted += 1;
        if (result.inserted) inserted += 1;
      } catch (err) {
        rejected.push({
          index: i,
          event_id: list[i] && list[i].event_id ? String(list[i].event_id) : null,
          error: err.message || "ingest failed",
        });
      }
    }
    await conn.commit();
  } catch (err) {
    await conn.rollback();
    throw err;
  } finally {
    conn.release();
  }

  return ok(res, {
    accepted,
    inserted,
    duplicates: accepted - inserted,
    rejected,
  });
}

module.exports = { ingest };
