function ok(res, data) {
  return res.json({ success: true, data });
}

function fail(res, message, status = 400) {
  return res.status(status).json({ success: false, message });
}

class HttpError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

function httpError(status, message) {
  return new HttpError(status, message);
}

function asyncHandler(fn) {
  return (req, res, next) => {
    Promise.resolve(fn(req, res, next)).catch(next);
  };
}

module.exports = { ok, fail, HttpError, httpError, asyncHandler };
