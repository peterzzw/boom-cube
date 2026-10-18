const { pool, query } = require("../config/db");
const { ok, httpError } = require("../utils/response");
const { parseSteamId, parsePage, parseIntParam, parseOptionalString, toNumber } = require("../utils/params");

const START_GOLD = 0;

async function ensurePlayer(conn, steamId) {
  await conn.query(
    `INSERT INTO players (steam_id, first_seen, last_seen, first_version, last_version)
     VALUES (?, NOW(), NOW(), NULL, NULL)
     ON DUPLICATE KEY UPDATE last_seen = VALUES(last_seen)`,
    [steamId]
  );
  const [rows] = await conn.query(
    "SELECT id FROM players WHERE steam_id = ? LIMIT 1",
    [steamId]
  );
  return rows[0].id;
}

async function pullBalance(req, res) {
  const steamId = parseSteamId(req.body && req.body.steam_id, true);
  const conn = await pool.getConnection();
  try {
    await conn.beginTransaction();
    const playerId = await ensurePlayer(conn, steamId);
    let created = false;
    try {
      await conn.query(
        `INSERT INTO player_gold (player_id, steam_id, gold, last_seq)
         VALUES (?, ?, ?, 0)`,
        [playerId, steamId, START_GOLD]
      );
      created = true;
    } catch (e) {
      if (e.code !== "ER_DUP_ENTRY")
        throw e;
    }
    const [rows] = await conn.query(
      "SELECT gold, last_seq FROM player_gold WHERE player_id = ? LIMIT 1",
      [playerId]
    );
    await conn.commit();
    const row = rows[0];
    return ok(res, {
      gold: Number(row.gold) || 0,
      last_seq: Number(row.last_seq) || 0,
      created,
    });
  } catch (err) {
    try {
      await conn.rollback();
    } catch (_e) {
      /* ignore */
    }
    throw err;
  } finally {
    conn.release();
  }
}

async function ensureGoldRow(conn, playerId, steamId) {
  let created = false;
  try {
    await conn.query(
      `INSERT INTO player_gold (player_id, steam_id, gold, last_seq)
       VALUES (?, ?, ?, 0)`,
      [playerId, steamId, START_GOLD]
    );
    created = true;
  } catch (e) {
    if (e.code !== "ER_DUP_ENTRY")
      throw e;
  }
  return created;
}

async function listUsers(req, res) {
  const { page, pageSize, offset } = parsePage(req.query);
  const steamId = parseSteamId(req.query.steam_id, false);
  let where = "WHERE 1=1";
  const params = [];
  if (steamId) {
    where += " AND g.steam_id = ?";
    params.push(steamId);
  }
  const countRows = await query(
    `SELECT COUNT(*) AS total FROM player_gold g ${where}`,
    params
  );
  const items = await query(
    `SELECT
       g.steam_id, g.gold, g.last_seq, g.created_at, g.updated_at,
       p.first_seen, p.last_seen
     FROM player_gold g
     LEFT JOIN players p ON p.id = g.player_id
     ${where}
     ORDER BY g.updated_at DESC, g.player_id DESC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );
  return ok(res, {
    items: items.map((row) => ({
      steam_id: String(row.steam_id),
      gold: toNumber(row.gold),
      last_seq: toNumber(row.last_seq),
      created_at: row.created_at,
      updated_at: row.updated_at,
      first_seen: row.first_seen,
      last_seen: row.last_seen,
    })),
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

async function syncGold(req, res) {
  const steamId = parseSteamId(req.body && req.body.steam_id, true);
  const delta = parseIntParam(req.body && req.body.delta, "delta", null, -100000000, 100000000);
  const syncId = parseOptionalString(req.body && req.body.sync_id, "sync_id", 64);
  if (delta == null)
    throw httpError(400, "delta is required");
  const conn = await pool.getConnection();
  try {
    await conn.beginTransaction();
    const playerId = await ensurePlayer(conn, steamId);
    await ensureGoldRow(conn, playerId, steamId);
    const [rows] = await conn.query(
      "SELECT gold, last_seq, last_sync_id FROM player_gold WHERE player_id = ? LIMIT 1 FOR UPDATE",
      [playerId]
    );
    const row = rows[0];
    const gold = Number(row.gold) || 0;
    const lastSeq = Number(row.last_seq) || 0;
    if (syncId && row.last_sync_id === syncId) {
      await conn.commit();
      return ok(res, { steam_id: steamId, gold, last_seq: lastSeq, applied: false });
    }
    let next = gold + delta;
    if (next < 0)
      next = 0;
    if (next > 2147483647)
      next = 2147483647;
    await conn.query(
      "UPDATE player_gold SET gold = ?, last_sync_id = ? WHERE player_id = ?",
      [next, syncId, playerId]
    );
    await conn.commit();
    return ok(res, { steam_id: steamId, gold: next, last_seq: lastSeq, applied: true });
  } catch (err) {
    try {
      await conn.rollback();
    } catch (_e) {
      /* ignore */
    }
    throw err;
  } finally {
    conn.release();
  }
}

async function grantGold(req, res) {
  const steamId = parseSteamId(req.body && req.body.steam_id, true);
  const amount = parseIntParam(req.body && req.body.amount, "amount", null, 1, 100000000);
  if (amount == null)
    throw httpError(400, "amount is required");
  const conn = await pool.getConnection();
  try {
    await conn.beginTransaction();
    const playerId = await ensurePlayer(conn, steamId);
    const created = await ensureGoldRow(conn, playerId, steamId);
    await conn.query(
      "UPDATE player_gold SET gold = gold + ? WHERE player_id = ?",
      [amount, playerId]
    );
    const [rows] = await conn.query(
      "SELECT gold, last_seq FROM player_gold WHERE player_id = ? LIMIT 1",
      [playerId]
    );
    await conn.commit();
    const row = rows[0];
    return ok(res, {
      steam_id: steamId,
      gold: Number(row.gold) || 0,
      last_seq: Number(row.last_seq) || 0,
      granted: amount,
      created,
    });
  } catch (err) {
    try {
      await conn.rollback();
    } catch (_e) {
      /* ignore */
    }
    throw err;
  } finally {
    conn.release();
  }
}

module.exports = { pullBalance, listUsers, grantGold, syncGold, START_GOLD };
