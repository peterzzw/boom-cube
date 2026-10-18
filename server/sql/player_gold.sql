CREATE TABLE IF NOT EXISTS player_gold (
  player_id BIGINT UNSIGNED NOT NULL,
  steam_id VARCHAR(32) COLLATE utf8mb4_unicode_ci NOT NULL,
  gold INT NOT NULL DEFAULT 10000,
  last_seq BIGINT NOT NULL DEFAULT 0,
  last_sync_id VARCHAR(64) NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (player_id),
  UNIQUE KEY uk_player_gold_steam_id (steam_id),
  CONSTRAINT fk_player_gold_player
    FOREIGN KEY (player_id) REFERENCES players (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci
  COMMENT='Server-authoritative gold balance';

GRANT SELECT, INSERT, UPDATE ON boom_cube_analytics.player_gold TO 'boom_cube_app'@'localhost';
GRANT SELECT, INSERT, UPDATE ON boom_cube_analytics.player_gold TO 'boom_cube_app'@'127.0.0.1';
FLUSH PRIVILEGES;
