const { query } = require("../config/db");
const { ok } = require("../utils/response");
const {
  parseDateRange,
  parseIntParam,
  parseOptionalInt,
  toNumber,
  round,
  rate,
} = require("../utils/params");
const { appendDateRange } = require("../utils/sql");

async function overview(req, res) {
  const { start, end } = parseDateRange(req.query);

  let totalSql = "SELECT COUNT(*) AS n FROM players WHERE 1=1";
  const totalParams = [];
  if (end) {
    totalSql += " AND first_seen < DATE_ADD(?, INTERVAL 1 DAY)";
    totalParams.push(end);
  }

  let newSql = "SELECT COUNT(*) AS n FROM players WHERE 1=1";
  const newParams = [];
  newSql = appendDateRange(newSql, newParams, "first_seen", start, end);

  let activeSql = `
    SELECT COUNT(DISTINCT player_id) AS active_players FROM (
      SELECT player_id FROM game_sessions WHERE 1=1
  `;
  const activeParams = [];
  activeSql = appendDateRange(activeSql, activeParams, "start_time", start, end);
  activeSql += " UNION SELECT player_id FROM level_runs WHERE 1=1";
  activeSql = appendDateRange(activeSql, activeParams, "start_time", start, end);
  activeSql += ") activity";

  let sessionSql = `
    SELECT
      COUNT(*) AS sessions,
      COALESCE(SUM(duration), 0) AS total_play_seconds
    FROM game_sessions
    WHERE 1=1
  `;
  const sessionParams = [];
  sessionSql = appendDateRange(sessionSql, sessionParams, "start_time", start, end);

  let runSql = `
    SELECT
      COUNT(*) AS level_attempts,
      COALESCE(SUM(result = 'complete'), 0) AS level_completes,
      COALESCE(SUM(result = 'fail'), 0) AS level_fails
    FROM level_runs
    WHERE 1=1
  `;
  const runParams = [];
  runSql = appendDateRange(runSql, runParams, "start_time", start, end);

  const [totalRows, newRows, activeRows, sessionRows, runRows] = await Promise.all([
    query(totalSql, totalParams),
    query(newSql, newParams),
    query(activeSql, activeParams),
    query(sessionSql, sessionParams),
    query(runSql, runParams),
  ]);

  const sessions = toNumber(sessionRows[0].sessions);
  const totalPlay = toNumber(sessionRows[0].total_play_seconds);

  return ok(res, {
    total_players: toNumber(totalRows[0].n),
    active_players: toNumber(activeRows[0].active_players),
    new_players: toNumber(newRows[0].n),
    sessions,
    total_play_seconds: totalPlay,
    average_session_seconds: sessions > 0 ? round(totalPlay / sessions, 2) : 0,
    level_attempts: toNumber(runRows[0].level_attempts),
    level_completes: toNumber(runRows[0].level_completes),
    level_fails: toNumber(runRows[0].level_fails),
  });
}

async function resolveDailyBounds(start, end) {
  if (start && end) return { start, end };
  const rows = await query(`
    SELECT
      DATE(MIN(ts)) AS min_d,
      DATE(MAX(ts)) AS max_d
    FROM (
      SELECT first_seen AS ts FROM players
      UNION ALL
      SELECT start_time AS ts FROM game_sessions
    ) t
  `);
  const minD = rows[0] && rows[0].min_d;
  const maxD = rows[0] && rows[0].max_d;
  if (!minD || !maxD) return null;
  return {
    start: start || String(minD).slice(0, 10),
    end: end || String(maxD).slice(0, 10),
  };
}

async function daily(req, res) {
  const parsed = parseDateRange(req.query);
  const bounds = await resolveDailyBounds(parsed.start, parsed.end);
  if (!bounds) return ok(res, []);

  const sql = `
    WITH RECURSIVE dates AS (
      SELECT CAST(? AS DATE) AS d
      UNION ALL
      SELECT DATE_ADD(d, INTERVAL 1 DAY) FROM dates WHERE d < ?
    )
    SELECT
      DATE_FORMAT(dates.d, '%Y-%m-%d') AS date,
      COALESCE(a.active_players, 0) AS active_players,
      COALESCE(n.new_players, 0) AS new_players,
      COALESCE(s.sessions, 0) AS sessions,
      COALESCE(s.play_seconds, 0) AS play_seconds
    FROM dates
    LEFT JOIN (
      SELECT d, COUNT(DISTINCT player_id) AS active_players
      FROM (
        SELECT DATE(start_time) AS d, player_id
        FROM game_sessions
        WHERE start_time >= ? AND start_time < DATE_ADD(?, INTERVAL 1 DAY)
        UNION
        SELECT DATE(start_time) AS d, player_id
        FROM level_runs
        WHERE start_time >= ? AND start_time < DATE_ADD(?, INTERVAL 1 DAY)
      ) activity
      GROUP BY d
    ) a ON a.d = dates.d
    LEFT JOIN (
      SELECT DATE(first_seen) AS d, COUNT(*) AS new_players
      FROM players
      WHERE first_seen >= ? AND first_seen < DATE_ADD(?, INTERVAL 1 DAY)
      GROUP BY DATE(first_seen)
    ) n ON n.d = dates.d
    LEFT JOIN (
      SELECT
        DATE(start_time) AS d,
        COUNT(*) AS sessions,
        COALESCE(SUM(duration), 0) AS play_seconds
      FROM game_sessions
      WHERE start_time >= ? AND start_time < DATE_ADD(?, INTERVAL 1 DAY)
      GROUP BY DATE(start_time)
    ) s ON s.d = dates.d
    ORDER BY dates.d
  `;

  const rows = await query(sql, [
    bounds.start,
    bounds.end,
    bounds.start,
    bounds.end,
    bounds.start,
    bounds.end,
    bounds.start,
    bounds.end,
    bounds.start,
    bounds.end,
  ]);

  return ok(
    res,
    rows.map((row) => ({
      date: row.date,
      active_players: toNumber(row.active_players),
      new_players: toNumber(row.new_players),
      sessions: toNumber(row.sessions),
      play_seconds: toNumber(row.play_seconds),
    }))
  );
}

async function chapters(req, res) {
  const { start, end } = parseDateRange(req.query);
  let sql = `
    SELECT
      chapter,
      COUNT(DISTINCT player_id) AS players,
      COUNT(*) AS attempts,
      COALESCE(SUM(result = 'complete'), 0) AS completes,
      COALESCE(SUM(result = 'fail'), 0) AS fails,
      AVG(duration) AS average_duration,
      AVG(score) AS average_score
    FROM level_runs
    WHERE 1=1
  `;
  const params = [];
  sql = appendDateRange(sql, params, "start_time", start, end);
  sql += " GROUP BY chapter ORDER BY chapter";

  const rows = await query(sql, params);
  return ok(
    res,
    rows.map((row) => {
      const attempts = toNumber(row.attempts);
      const completes = toNumber(row.completes);
      return {
        chapter: toNumber(row.chapter),
        players: toNumber(row.players),
        attempts,
        completes,
        fails: toNumber(row.fails),
        completion_rate: rate(completes, attempts),
        average_duration: round(row.average_duration, 2),
        average_score: round(row.average_score, 2),
      };
    })
  );
}

async function levels(req, res) {
  const { start, end } = parseDateRange(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  let sql = `
    SELECT
      chapter,
      level,
      COUNT(DISTINCT player_id) AS players,
      COUNT(*) AS attempts,
      COALESCE(SUM(result = 'complete'), 0) AS completes,
      COALESCE(SUM(result = 'fail'), 0) AS fails,
      AVG(duration) AS average_duration,
      AVG(score) AS average_score,
      AVG(target_score) AS average_target_score
    FROM level_runs
    WHERE 1=1
  `;
  const params = [];
  if (chapter != null) {
    sql += " AND chapter = ?";
    params.push(chapter);
  }
  sql = appendDateRange(sql, params, "start_time", start, end);
  sql += " GROUP BY chapter, level ORDER BY chapter, level";

  const rows = await query(sql, params);
  return ok(
    res,
    rows.map((row) => {
      const attempts = toNumber(row.attempts);
      const completes = toNumber(row.completes);
      const players = toNumber(row.players);
      return {
        chapter: toNumber(row.chapter),
        level: toNumber(row.level),
        players,
        attempts,
        completes,
        fails: toNumber(row.fails),
        completion_rate: rate(completes, attempts),
        average_duration: round(row.average_duration, 2),
        average_score: round(row.average_score, 2),
        average_target_score: round(row.average_target_score, 2),
        average_attempts: players > 0 ? round(attempts / players, 2) : 0,
      };
    })
  );
}

async function levelFails(req, res) {
  const { start, end } = parseDateRange(req.query);
  const chapter = parseOptionalInt(req.query.chapter, "chapter", 0, 100000);
  const level = parseOptionalInt(req.query.level, "level", 0, 100000);

  let sql = `
    SELECT
      COALESCE(NULLIF(TRIM(fail_reason), ''), 'unknown') AS fail_reason,
      COUNT(*) AS count
    FROM level_runs
    WHERE (result = 'fail' OR fail_reason IS NOT NULL)
  `;
  const params = [];
  if (chapter != null) {
    sql += " AND chapter = ?";
    params.push(chapter);
  }
  if (level != null) {
    sql += " AND level = ?";
    params.push(level);
  }
  sql = appendDateRange(sql, params, "start_time", start, end);
  sql += " GROUP BY COALESCE(NULLIF(TRIM(fail_reason), ''), 'unknown') ORDER BY count DESC";

  const rows = await query(sql, params);
  const total = rows.reduce((sum, row) => sum + toNumber(row.count), 0);
  return ok(
    res,
    rows.map((row) => ({
      fail_reason: row.fail_reason,
      count: toNumber(row.count),
      percentage: rate(row.count, total),
    }))
  );
}

async function skills(req, res) {
  const { start, end } = parseDateRange(req.query);
  let sql = `
    SELECT
      JSON_UNQUOTE(JSON_EXTRACT(data, '$.skill_id')) AS skill_id,
      COALESCE(SUM(event_name = 'skill_buy'), 0) AS buy_count,
      COALESCE(SUM(event_name = 'skill_equip'), 0) AS equip_count,
      COALESCE(SUM(event_name = 'skill_remove'), 0) AS remove_count,
      COALESCE(SUM(event_name = 'skill_use'), 0) AS use_count,
      COUNT(DISTINCT IF(event_name = 'skill_buy', player_id, NULL)) AS unique_buyers,
      COUNT(DISTINCT IF(event_name = 'skill_use', player_id, NULL)) AS unique_users
    FROM events
    WHERE event_name IN ('skill_buy', 'skill_equip', 'skill_remove', 'skill_use')
      AND JSON_EXTRACT(data, '$.skill_id') IS NOT NULL
      AND JSON_UNQUOTE(JSON_EXTRACT(data, '$.skill_id')) <> ''
  `;
  const params = [];
  sql = appendDateRange(sql, params, "server_time", start, end);
  sql += " GROUP BY JSON_UNQUOTE(JSON_EXTRACT(data, '$.skill_id')) ORDER BY use_count DESC, buy_count DESC";

  const rows = await query(sql, params);
  return ok(
    res,
    rows.map((row) => ({
      skill_id: row.skill_id,
      buy_count: toNumber(row.buy_count),
      equip_count: toNumber(row.equip_count),
      remove_count: toNumber(row.remove_count),
      use_count: toNumber(row.use_count),
      unique_buyers: toNumber(row.unique_buyers),
      unique_users: toNumber(row.unique_users),
    }))
  );
}

async function coins(req, res) {
  const { start, end } = parseDateRange(req.query);
  let sql = `
    SELECT
      COALESCE(SUM(CASE WHEN event_name = 'coin_earn' THEN CAST(JSON_UNQUOTE(JSON_EXTRACT(data, '$.amount')) AS SIGNED) ELSE 0 END), 0) AS total_earned,
      COALESCE(SUM(CASE WHEN event_name = 'coin_spend' THEN CAST(JSON_UNQUOTE(JSON_EXTRACT(data, '$.amount')) AS SIGNED) ELSE 0 END), 0) AS total_spent,
      COALESCE(SUM(CASE WHEN event_name = 'coin_settle' THEN CAST(JSON_UNQUOTE(JSON_EXTRACT(data, '$.amount')) AS SIGNED) ELSE 0 END), 0) AS total_settled,
      COALESCE(SUM(event_name = 'coin_earn'), 0) AS earn_events,
      COALESCE(SUM(event_name = 'coin_spend'), 0) AS spend_events,
      COALESCE(SUM(event_name = 'coin_settle'), 0) AS settle_events
    FROM events
    WHERE event_name IN ('coin_earn', 'coin_spend', 'coin_settle')
  `;
  const params = [];
  sql = appendDateRange(sql, params, "server_time", start, end);

  const rows = await query(sql, params);
  const row = rows[0] || {};
  return ok(res, {
    total_earned: toNumber(row.total_earned),
    total_spent: toNumber(row.total_spent),
    total_settled: toNumber(row.total_settled),
    earn_events: toNumber(row.earn_events),
    spend_events: toNumber(row.spend_events),
    settle_events: toNumber(row.settle_events),
  });
}

async function roguelike(req, res) {
  const { start, end } = parseDateRange(req.query);
  let sql = `
    SELECT
      COALESCE(SUM(event_name = 'roguelike_run_start'), 0) AS runs,
      COALESCE(SUM(event_name = 'roguelike_run_complete'), 0) AS completed_runs,
      COALESCE(SUM(event_name = 'roguelike_run_fail'), 0) AS failed_runs,
      COALESCE(SUM(event_name = 'roguelike_node_enter'), 0) AS nodes_entered,
      COALESCE(SUM(event_name = 'roguelike_node_complete'), 0) AS nodes_completed,
      COALESCE(SUM(event_name = 'roguelike_node_fail'), 0) AS nodes_failed,
      COALESCE(SUM(event_name = 'supply_buy'), 0) AS supply_buys,
      COALESCE(SUM(event_name = 'recovery_trigger'), 0) AS recovery_triggers
    FROM events
    WHERE event_name IN (
      'roguelike_run_start',
      'roguelike_node_enter',
      'roguelike_node_complete',
      'roguelike_node_fail',
      'supply_buy',
      'recovery_trigger',
      'roguelike_run_complete',
      'roguelike_run_fail'
    )
  `;
  const params = [];
  sql = appendDateRange(sql, params, "server_time", start, end);

  const rows = await query(sql, params);
  const row = rows[0] || {};
  const runs = toNumber(row.runs);
  const completed = toNumber(row.completed_runs);
  return ok(res, {
    runs,
    completed_runs: completed,
    failed_runs: toNumber(row.failed_runs),
    completion_rate: rate(completed, runs),
    nodes_entered: toNumber(row.nodes_entered),
    nodes_completed: toNumber(row.nodes_completed),
    nodes_failed: toNumber(row.nodes_failed),
    supply_buys: toNumber(row.supply_buys),
    recovery_triggers: toNumber(row.recovery_triggers),
  });
}

async function demo(req, res) {
  const { start, end } = parseDateRange(req.query);
  let sql = `
    SELECT
      COALESCE(SUM(event_name = 'demo_open'), 0) AS opens,
      COALESCE(SUM(event_name = 'demo_start'), 0) AS starts,
      COALESCE(SUM(event_name = 'demo_skip'), 0) AS skips,
      COALESCE(SUM(event_name = 'demo_end'), 0) AS ends,
      COALESCE(SUM(event_name = 'demo_end' AND JSON_UNQUOTE(JSON_EXTRACT(data, '$.reason')) = 'complete'), 0) AS watch_completes,
      COALESCE(SUM(event_name = 'demo_end' AND JSON_UNQUOTE(JSON_EXTRACT(data, '$.reason')) = 'skip'), 0) AS skip_ends,
      COALESCE(SUM(event_name = 'demo_end' AND JSON_UNQUOTE(JSON_EXTRACT(data, '$.reason')) = 'fail'), 0) AS fails,
      COALESCE(SUM(event_name = 'demo_confirm'), 0) AS confirms,
      AVG(CASE WHEN event_name = 'demo_skip'
        THEN CAST(JSON_UNQUOTE(JSON_EXTRACT(data, '$.progress')) AS DECIMAL(8,4))
        ELSE NULL END) AS avg_skip_progress
    FROM events
    WHERE event_name IN ('demo_open', 'demo_start', 'demo_skip', 'demo_end', 'demo_confirm')
  `;
  const params = [];
  sql = appendDateRange(sql, params, "server_time", start, end);

  const rows = await query(sql, params);
  const row = rows[0] || {};
  const starts = toNumber(row.starts);
  const opens = toNumber(row.opens);
  return ok(res, {
    opens,
    starts,
    skips: toNumber(row.skips),
    ends: toNumber(row.ends),
    watch_completes: toNumber(row.watch_completes),
    skip_ends: toNumber(row.skip_ends),
    fails: toNumber(row.fails),
    confirms: toNumber(row.confirms),
    skip_rate: rate(row.skips, starts),
    confirm_rate: rate(row.confirms, opens),
    average_skip_progress: round(toNumber(row.avg_skip_progress), 3),
  });
}

async function versions(req, res) {
  const { start, end } = parseDateRange(req.query);

  let playerSql = `
    SELECT game_version, COUNT(DISTINCT player_id) AS players FROM (
      SELECT game_version, player_id FROM game_sessions WHERE 1=1
  `;
  const playerParams = [];
  playerSql = appendDateRange(playerSql, playerParams, "start_time", start, end);
  playerSql += " UNION SELECT game_version, player_id FROM level_runs WHERE 1=1";
  playerSql = appendDateRange(playerSql, playerParams, "start_time", start, end);
  playerSql += ") version_players GROUP BY game_version";

  let sessionSql = `
    SELECT game_version, COUNT(*) AS sessions
    FROM game_sessions
    WHERE 1=1
  `;
  const sessionParams = [];
  sessionSql = appendDateRange(sessionSql, sessionParams, "start_time", start, end);
  sessionSql += " GROUP BY game_version";

  let runSql = `
    SELECT
      game_version,
      COUNT(*) AS level_attempts,
      COALESCE(SUM(result = 'complete'), 0) AS level_completes,
      COALESCE(SUM(result = 'fail'), 0) AS level_fails
    FROM level_runs
    WHERE 1=1
  `;
  const runParams = [];
  runSql = appendDateRange(runSql, runParams, "start_time", start, end);
  runSql += " GROUP BY game_version";

  const [playerRows, sessionRows, runRows] = await Promise.all([
    query(playerSql, playerParams),
    query(sessionSql, sessionParams),
    query(runSql, runParams),
  ]);

  const map = new Map();
  const ensure = (version) => {
    if (!map.has(version)) {
      map.set(version, {
        game_version: version,
        players: 0,
        sessions: 0,
        level_attempts: 0,
        level_completes: 0,
        level_fails: 0,
      });
    }
    return map.get(version);
  };
  for (const row of playerRows) ensure(row.game_version).players = toNumber(row.players);
  for (const row of sessionRows) ensure(row.game_version).sessions = toNumber(row.sessions);
  for (const row of runRows) {
    const current = ensure(row.game_version);
    current.level_attempts = toNumber(row.level_attempts);
    current.level_completes = toNumber(row.level_completes);
    current.level_fails = toNumber(row.level_fails);
  }

  return ok(res, Array.from(map.values()));
}

async function recent(req, res) {
  const days = parseIntParam(req.query.days, "days", 7, 1, 90);
  const offsetDays = days - 1;
  const sql = `
    WITH RECURSIVE dates AS (
      SELECT DATE_SUB(CURDATE(), INTERVAL ? DAY) AS d
      UNION ALL
      SELECT DATE_ADD(d, INTERVAL 1 DAY) FROM dates WHERE d < CURDATE()
    )
    SELECT
      DATE_FORMAT(dates.d, '%Y-%m-%d') AS date,
      COALESCE(a.players, 0) AS players,
      COALESCE(s.sessions, 0) AS sessions
    FROM dates
    LEFT JOIN (
      SELECT d, COUNT(DISTINCT player_id) AS players
      FROM (
        SELECT DATE(start_time) AS d, player_id
        FROM game_sessions
        WHERE start_time >= DATE_SUB(CURDATE(), INTERVAL ? DAY)
          AND start_time < DATE_ADD(CURDATE(), INTERVAL 1 DAY)
        UNION
        SELECT DATE(start_time) AS d, player_id
        FROM level_runs
        WHERE start_time >= DATE_SUB(CURDATE(), INTERVAL ? DAY)
          AND start_time < DATE_ADD(CURDATE(), INTERVAL 1 DAY)
      ) activity
      GROUP BY d
    ) a ON a.d = dates.d
    LEFT JOIN (
      SELECT DATE(start_time) AS d, COUNT(*) AS sessions
      FROM game_sessions
      WHERE start_time >= DATE_SUB(CURDATE(), INTERVAL ? DAY)
        AND start_time < DATE_ADD(CURDATE(), INTERVAL 1 DAY)
      GROUP BY DATE(start_time)
    ) s ON s.d = dates.d
    ORDER BY dates.d
  `;
  const rows = await query(sql, [offsetDays, offsetDays, offsetDays, offsetDays]);
  return ok(
    res,
    rows.map((row) => ({
      date: row.date,
      players: toNumber(row.players),
      sessions: toNumber(row.sessions),
    }))
  );
}

module.exports = {
  overview,
  daily,
  chapters,
  levels,
  levelFails,
  skills,
  coins,
  roguelike,
  versions,
  demo,
  recent,
};
