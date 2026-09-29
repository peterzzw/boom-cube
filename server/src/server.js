require("dotenv").config();

const app = require("./app");
const { ping } = require("./config/db");

const port = Number(process.env.PORT || 8787);
const host = process.env.HOST || "0.0.0.0";

async function start() {
  try {
    await ping();
    console.log("MySQL connected");
  } catch (err) {
    console.error("MySQL connection failed");
    console.error(err.message);
    process.exit(1);
  }

  app.listen(port, host, () => {
    console.log(`Boom Cube analytics API listening on http://${host}:${port}`);
  });
}

start();
