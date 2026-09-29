const ALLOWED_COLUMNS = new Set([
  "first_seen",
  "last_seen",
  "start_time",
  "server_time",
  "created_at",
]);

function appendDateRange(sql, params, column, start, end, tableAlias) {
  if (!ALLOWED_COLUMNS.has(column)) {
    throw new Error("Invalid date column");
  }
  const qualified = tableAlias ? `${tableAlias}.${column}` : column;
  if (start) {
    sql += ` AND ${qualified} >= ?`;
    params.push(`${start} 00:00:00`);
  }
  if (end) {
    sql += ` AND ${qualified} < DATE_ADD(?, INTERVAL 1 DAY)`;
    params.push(end);
  }
  return sql;
}

function parseJsonField(value) {
  if (value == null) return null;
  if (typeof value === "object") return value;
  if (typeof value === "string") {
    try {
      return JSON.parse(value);
    } catch (_err) {
      return value;
    }
  }
  return value;
}

module.exports = { appendDateRange, parseJsonField };
