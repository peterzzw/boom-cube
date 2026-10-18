const express = require("express");
const { asyncHandler } = require("../utils/response");
const redeem = require("../controllers/redeemController");

const router = express.Router();

router.get("/codes", asyncHandler(redeem.listCodes));
router.post("/issue", asyncHandler(redeem.issue));
router.post("/claim", asyncHandler(redeem.claim));
router.post("/", asyncHandler(redeem.hit));
router.post("/:code", asyncHandler(redeem.hit));
router.get("/:code", asyncHandler(redeem.hit));

module.exports = router;
