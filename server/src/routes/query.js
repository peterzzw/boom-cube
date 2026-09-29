const express = require("express");
const { asyncHandler } = require("../utils/response");
const query = require("../controllers/queryController");

const router = express.Router();

router.get("/players", asyncHandler(query.players));
router.get("/player", asyncHandler(query.player));
router.get("/player/sessions", asyncHandler(query.playerSessions));
router.get("/player/levels", asyncHandler(query.playerLevels));
router.get("/player/events", asyncHandler(query.playerEvents));
router.get("/level", asyncHandler(query.level));
router.get("/events", asyncHandler(query.events));

module.exports = router;
