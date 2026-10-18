const express = require("express");
const { asyncHandler } = require("../utils/response");
const gold = require("../controllers/goldController");

const router = express.Router();

router.post("/balance", asyncHandler(gold.pullBalance));
router.post("/sync", asyncHandler(gold.syncGold));
router.get("/users", asyncHandler(gold.listUsers));
router.post("/grant", asyncHandler(gold.grantGold));

module.exports = router;
