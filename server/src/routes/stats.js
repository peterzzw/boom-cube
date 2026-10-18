const express = require("express");
const { asyncHandler } = require("../utils/response");
const stats = require("../controllers/statsController");

const router = express.Router();

router.get("/overview", asyncHandler(stats.overview));
router.get("/daily", asyncHandler(stats.daily));
router.get("/chapters", asyncHandler(stats.chapters));
router.get("/levels", asyncHandler(stats.levels));
router.get("/level-fails", asyncHandler(stats.levelFails));
router.get("/skills", asyncHandler(stats.skills));
router.get("/coins", asyncHandler(stats.coins));
router.get("/roguelike", asyncHandler(stats.roguelike));
router.get("/versions", asyncHandler(stats.versions));
router.get("/demo", asyncHandler(stats.demo));
router.get("/recent", asyncHandler(stats.recent));

module.exports = router;
