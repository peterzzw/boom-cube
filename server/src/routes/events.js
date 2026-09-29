const express = require("express");
const { asyncHandler } = require("../utils/response");
const events = require("../controllers/eventsController");

const router = express.Router();

router.post("/", asyncHandler(events.ingest));

module.exports = router;
