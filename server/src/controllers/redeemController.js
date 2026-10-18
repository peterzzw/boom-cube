const crypto = require("crypto");
const { pool, query } = require("../config/db");
const { ok, httpError } = require("../utils/response");
const { parsePage, parseSteamId, toNumber } = require("../utils/params");

const GRANT_GOLD = 10000;
const DAILY_CLAIM_LIMIT = 5;
const DAILY_LIMIT_MESSAGE = "每天最多领取五次";

function parseCode(raw) {
  const code = String(raw == null ? "" : raw).trim();
  if (!/^\d{6}$/.test(code)) {
    throw httpError(400, "兑换码无效");
  }
  return code;
}

function randomCode() {
  return String(crypto.randomInt(0, 1000000)).padStart(6, "0");
}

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

async function addGold(conn, playerId, steamId, amount) {
  try {
    await conn.query(
      `INSERT INTO player_gold (player_id, steam_id, gold, last_seq)
       VALUES (?, ?, ?, 0)`,
      [playerId, steamId, amount]
    );
  } catch (e) {
    if (e.code !== "ER_DUP_ENTRY")
      throw e;
    await conn.query(
      "UPDATE player_gold SET gold = gold + ? WHERE player_id = ?",
      [amount, playerId]
    );
  }
  const [rows] = await conn.query(
    "SELECT gold FROM player_gold WHERE player_id = ? LIMIT 1",
    [playerId]
  );
  return Number(rows[0].gold) || 0;
}

function todayClaimCountSql() {
  return `SELECT COUNT(*) AS n FROM gold_claim_codes
     WHERE steam_id = ? AND status = 'used'
       AND used_at >= CURDATE() AND used_at < CURDATE() + INTERVAL 1 DAY`;
}

async function issue(req, res) {
  const steamId = parseSteamId(req.body && req.body.steam_id, true);
  const usedRows = await query(todayClaimCountSql(), [steamId]);
  if (toNumber(usedRows[0] && usedRows[0].n) >= DAILY_CLAIM_LIMIT) {
    throw httpError(400, DAILY_LIMIT_MESSAGE);
  }
  const pending = await query(
    `SELECT code, amount FROM gold_claim_codes
     WHERE steam_id = ? AND status = 'pending'
     ORDER BY created_at DESC
     LIMIT 1`,
    [steamId]
  );
  if (pending.length) {
    return ok(res, {
      code: String(pending[0].code),
      steam_id: steamId,
      amount: toNumber(pending[0].amount) || GRANT_GOLD,
    });
  }

  for (let i = 0; i < 20; i++) {
    const code = randomCode();
    try {
      await query(
        `INSERT INTO gold_claim_codes (code, steam_id, amount, status)
         VALUES (?, ?, ?, 'pending')`,
        [code, steamId, GRANT_GOLD]
      );
      return ok(res, { code, steam_id: steamId, amount: GRANT_GOLD });
    } catch (e) {
      if (e.code !== "ER_DUP_ENTRY")
        throw e;
    }
  }
  throw httpError(500, "兑换码生成失败");
}

async function claim(req, res) {
  const code = parseCode((req.body && req.body.code) || (req.params && req.params.code) || req.query.code);
  const conn = await pool.getConnection();
  try {
    await conn.beginTransaction();
    const [rows] = await conn.query(
      "SELECT code, steam_id, amount, status FROM gold_claim_codes WHERE code = ? LIMIT 1 FOR UPDATE",
      [code]
    );
    if (!rows.length) {
      throw httpError(400, "兑换码无效");
    }
    const row = rows[0];
    if (row.status !== "pending") {
      throw httpError(400, "兑换码已使用");
    }
    const amount = toNumber(row.amount) || GRANT_GOLD;
    const steamId = String(row.steam_id);
    const playerId = await ensurePlayer(conn, steamId);
    await conn.query(
      "SELECT player_id FROM player_gold WHERE steam_id = ? LIMIT 1 FOR UPDATE",
      [steamId]
    );
    const [usedRows] = await conn.query(todayClaimCountSql(), [steamId]);
    if (toNumber(usedRows[0] && usedRows[0].n) >= DAILY_CLAIM_LIMIT) {
      throw httpError(400, DAILY_LIMIT_MESSAGE);
    }
    const gold = await addGold(conn, playerId, steamId, amount);
    const [updated] = await conn.query(
      `UPDATE gold_claim_codes
       SET status = 'used', used_at = NOW()
       WHERE code = ? AND status = 'pending'`,
      [code]
    );
    if (!updated.affectedRows) {
      throw httpError(400, "兑换码已使用");
    }
    await conn.commit();
    return ok(res, {
      code,
      steam_id: steamId,
      granted: amount,
      gold,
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

async function hit(req, res) {
  const code = parseCode((req.params && req.params.code) || (req.body && req.body.code) || req.query.code);
  await query(
    `INSERT INTO redeem_codes (code, request_count, first_seen, last_seen)
     VALUES (?, 1, NOW(), NOW())
     ON DUPLICATE KEY UPDATE
       request_count = request_count + 1,
       last_seen = NOW()`,
    [code]
  );
  const rows = await query(
    "SELECT code, request_count, first_seen, last_seen FROM redeem_codes WHERE code = ? LIMIT 1",
    [code]
  );
  const row = rows[0];
  return ok(res, {
    code: row.code,
    request_count: toNumber(row.request_count),
    first_seen: row.first_seen,
    last_seen: row.last_seen,
  });
}

async function listCodes(req, res) {
  const { page, pageSize, offset } = parsePage(req.query);
  const steamId = parseSteamId(req.query.steam_id, false);
  let codeFilter = null;
  const raw = req.query.code == null ? "" : String(req.query.code).trim();
  if (raw) {
    if (!/^\d{1,6}$/.test(raw)) {
      throw httpError(400, "Invalid code filter");
    }
    codeFilter = raw;
  }
  let where = "WHERE 1=1";
  const params = [];
  if (steamId) {
    where += " AND c.steam_id = ?";
    params.push(steamId);
  }
  if (codeFilter) {
    where += " AND c.code LIKE ?";
    params.push(codeFilter + "%");
  }
  const countRows = await query(
    `SELECT COUNT(*) AS total FROM gold_claim_codes c ${where}`,
    params
  );
  const items = await query(
    `SELECT c.code, c.steam_id, c.amount, c.status, c.created_at, c.used_at,
            g.gold AS balance
     FROM gold_claim_codes c
     LEFT JOIN player_gold g ON g.steam_id = c.steam_id
     ${where}
     ORDER BY c.used_at DESC, c.created_at DESC, c.code ASC
     LIMIT ? OFFSET ?`,
    [...params, pageSize, offset]
  );
  return ok(res, {
    items: items.map((row) => ({
      steam_id: String(row.steam_id),
      code: String(row.code),
      amount: row.status === "used" ? toNumber(row.amount) : 0,
      balance: row.balance == null ? null : toNumber(row.balance),
      status: String(row.status),
      created_at: row.created_at,
      used_at: row.used_at,
    })),
    page,
    page_size: pageSize,
    total: toNumber(countRows[0].total),
  });
}

module.exports = { hit, listCodes, issue, claim, GRANT_GOLD };
