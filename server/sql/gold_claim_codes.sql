USE boom_cube_analytics;

CREATE TABLE IF NOT EXISTS gold_claim_codes (
  code CHAR(6) NOT NULL,
  steam_id VARCHAR(32) COLLATE utf8mb4_unicode_ci NOT NULL,
  amount INT NOT NULL DEFAULT 10000,
  status VARCHAR(16) NOT NULL DEFAULT 'pending',
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  used_at DATETIME NULL,
  PRIMARY KEY (code),
  KEY idx_gold_claim_steam (steam_id, status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci
  COMMENT='Discord gold claim codes bound to a player';

GRANT SELECT, INSERT, UPDATE ON boom_cube_analytics.gold_claim_codes TO 'boom_cube_app'@'localhost';
GRANT SELECT, INSERT, UPDATE ON boom_cube_analytics.gold_claim_codes TO 'boom_cube_app'@'127.0.0.1';
FLUSH PRIVILEGES;
