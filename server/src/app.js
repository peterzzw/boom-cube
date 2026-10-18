const express = require("express");
const cors = require("cors");
const { ping } = require("./config/db");
const { ok, fail, HttpError } = require("./utils/response");
const statsRoutes = require("./routes/stats");
const queryRoutes = require("./routes/query");
const eventsRoutes = require("./routes/events");
const goldRoutes = require("./routes/gold");
const redeemRoutes = require("./routes/redeem");

const app = express();

const corsOrigin = (process.env.CORS_ORIGIN || "").trim();
app.use(
  cors(
    corsOrigin
      ? { origin: corsOrigin.split(",").map((item) => item.trim()).filter(Boolean) }
      : undefined
  )
);

app.use(express.json({ limit: "1mb" }));
app.set("trust proxy", 1);

app.get("/api/health", async (_req, res) => {
  try {
    await ping();
    return ok(res, { status: "ok", database: "ok" });
  } catch (_err) {
    return fail(res, "Database connection failed", 503);
  }
});

app.use("/api/stats", statsRoutes);
app.use("/api/query", queryRoutes);
app.use("/api/events", eventsRoutes);
app.use("/api/gold", goldRoutes);
app.use("/api/redeem", redeemRoutes);

app.use((req, res) => {
  return fail(res, "Not found", 404);
});

app.use((err, _req, res, _next) => {
  if (err instanceof HttpError) {
    return fail(res, err.message, err.status);
  }
  console.error(err);
  return fail(res, "Internal server error", 500);
});

module.exports = app;
