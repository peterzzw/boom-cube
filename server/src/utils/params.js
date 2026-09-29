const { httpError } = require("./response");

const DATE_RE = /^\d{4}-\d{2}-\d{2}$/;

function parseOptionalDate(value, name) {
  if (value == null || value === "") return null;
  if (typeof value !== "string" || !DATE_RE.test(value)) {
    throw httpError(400, `Invalid ${name}`);
  }
  const [year, month, day] = value.split("-").map(Number);
  const dt = new Date(Date.UTC(year, month - 1, day));
  if (
    dt.getUTCFullYear() !== year ||
    dt.getUTCMonth() !== month - 1 ||
    dt.getUTCDate() !== day
  ) {
    throw httpError(400, `Invalid ${name}`);
  }
  return value;
}

function parseDateRange(query) {
  const start = parseOptionalDate(query.start_date, "start_date");
  const end = parseOptionalDate(query.end_date, "end_date");
  if (start && end && start > end) {
    throw httpError(400, "start_date must be <= end_date");
  }
  return { start, end };
}

function parseIntParam(value, name, defaultValue, min, max) {
  if (value == null || value === "") return defaultValue;
  if (typeof value !== "string" && typeof value !== "number") {
    throw httpError(400, `Invalid ${name}`);
  }
  const text = String(value).trim();
  if (!/^-?\d+$/.test(text)) {
    throw httpError(400, `Invalid ${name}`);
  }
  const num = Number(text);
  if (!Number.isSafeInteger(num) || num < min || num > max) {
    throw httpError(400, `Invalid ${name}`);
  }
  return num;
}

function parseOptionalInt(value, name, min = 0, max = 100000) {
  if (value == null || value === "") return null;
  return parseIntParam(value, name, null, min, max);
}

function parsePage(query) {
  const page = parseIntParam(query.page, "page", 1, 1, 1000000);
  const pageSize = parseIntParam(query.page_size, "page_size", 50, 1, 100);
  return {
    page,
    pageSize,
    offset: (page - 1) * pageSize,
  };
}

function parseSteamId(value, required) {
  if (value == null || value === "") {
    if (required) throw httpError(400, "steam_id is required");
    return null;
  }
  const steamId = String(value).trim();
  if (!steamId || steamId.length > 32) {
    throw httpError(400, "Invalid steam_id");
  }
  return steamId;
}

function parseOptionalString(value, name, maxLen) {
  if (value == null || value === "") return null;
  const text = String(value).trim();
  if (!text || text.length > maxLen) {
    throw httpError(400, `Invalid ${name}`);
  }
  return text;
}

function toNumber(value, fallback = 0) {
  const num = Number(value);
  return Number.isFinite(num) ? num : fallback;
}

function round(value, digits = 2) {
  const num = toNumber(value, 0);
  const factor = 10 ** digits;
  return Math.round(num * factor) / factor;
}

function rate(part, whole) {
  const w = toNumber(whole, 0);
  if (w <= 0) return 0;
  return round((toNumber(part, 0) / w) * 100, 2);
}

module.exports = {
  parseOptionalDate,
  parseDateRange,
  parseIntParam,
  parseOptionalInt,
  parsePage,
  parseSteamId,
  parseOptionalString,
  toNumber,
  round,
  rate,
};
