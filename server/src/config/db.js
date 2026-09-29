const mysql = require("mysql2/promise");

function createPool() {
  const host = process.env.DB_HOST;
  const user = process.env.DB_USER;
  const password = process.env.DB_PASSWORD;
  const database = process.env.DB_NAME;
  if (!host || !user || !database) {
    throw new Error("Missing DB_HOST, DB_USER, or DB_NAME");
  }

  return mysql.createPool({
    host,
    port: Number(process.env.DB_PORT || 3306),
    user,
    password: password || "",
    database,
    waitForConnections: true,
    connectionLimit: 10,
    namedPlaceholders: false,
    dateStrings: true,
    charset: "utf8mb4",
  });
}

const pool = createPool();

async function query(sql, params = []) {
  const [rows] = await pool.query(sql, params);
  return rows;
}

async function ping() {
  await pool.query("SELECT 1");
}

module.exports = { pool, query, ping };
