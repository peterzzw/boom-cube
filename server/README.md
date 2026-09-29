# Boom Cube Analytics API

Boom Cube 后台统计 / 查询 API。读取现有 MySQL 库 `boom_cube_analytics`，不修改表结构。

当前生产地址（nginx 反代，Node 只监听本机）：

```
http://112.124.6.253/api/health
```

## 1. 安装依赖

```bash
cd server
npm install
```

需要 Node.js 18+。

## 2. .env 配置

```bash
cp .env.example .env
```

```
PORT=8787
HOST=127.0.0.1

DB_HOST=127.0.0.1
DB_PORT=3306
DB_USER=boom_cube_app
DB_PASSWORD=your_password
DB_NAME=boom_cube_analytics

CORS_ORIGIN=
```

- 密码只放 `.env`，不要写进代码或提交 Git。
- 生产环境 `HOST=127.0.0.1`，由 nginx 对外提供 `/api/`。
- `DB_HOST=localhost`（走本机 socket）。因为 MySQL 开了 `skip-name-resolve`，用 `127.0.0.1` 会连不上。
- 不要把 MySQL 3306 或 Node 8787 直接暴露到公网。
- `CORS_ORIGIN` 为空时允许所有 Origin；生产可写成具体域名。

## 3. 启动方式

开发：

```bash
npm run dev
```

生产：

```bash
npm start
```

服务器上使用 systemd：`boom-cube-analytics.service`。

## 4. API 地址

本机：`http://127.0.0.1:8787`

公网：`http://112.124.6.253/api/...`

## 5. 统一返回格式

成功：`{"success": true, "data": {}}`

失败：`{"success": false, "message": "错误信息"}`

玩家不存在：`{"success": false, "message": "Player not found"}`

空列表仍是成功：`items: []`，`total: 0`。

## 6. 日期与分页

- `start_date` / `end_date`：`YYYY-MM-DD`
- 开始含当天 `00:00:00`，结束为下一天 `00:00:00` 开区间
- 未传日期则统计全部历史；`/api/stats/recent` 默认最近 7 天
- `page` 最小 1；`page_size` 1–100，默认 50

## 7. API 列表

### 健康检查

```
GET /api/health
```

### 上报 `/api/events`

客户端批量上报埋点。重复 `event_id` 会被忽略（UNIQUE）。

```
POST /api/events
Content-Type: application/json
```

```json
{
  "events": [
    {
      "event_id": "33333333-3333-4333-8333-333333333331",
      "steam_id": "76561198000000001",
      "session_id": "11111111-1111-4111-8111-111111111111",
      "run_id": null,
      "chapter": 1,
      "level": 5,
      "event_name": "level_complete",
      "client_time": "2026-09-20 10:08:00",
      "game_version": "0.1",
      "data": { "attempt": 1, "duration": 92 }
    }
  ]
}
```

`steam_id` 必须是字符串。`run_id` 若存在，表示 Chapter 2 肉鸽 run；写入 `events.data.run_id`。表 `events.run_id` 外键指向 `level_runs.run_id`（关卡局），由 `level_start` 的 `event_id` 生成。

### 统计 `/api/stats`

| 接口 | 参数 |
|---|---|
| `/api/stats/overview` | start_date, end_date |
| `/api/stats/daily` | start_date, end_date |
| `/api/stats/chapters` | start_date, end_date |
| `/api/stats/levels` | chapter, start_date, end_date |
| `/api/stats/level-fails` | chapter, level, start_date, end_date |
| `/api/stats/skills` | start_date, end_date |
| `/api/stats/coins` | start_date, end_date |
| `/api/stats/roguelike` | start_date, end_date |
| `/api/stats/versions` | start_date, end_date |
| `/api/stats/recent` | days（默认 7，最大 90） |

### 查询 `/api/query`

| 接口 | 参数 |
|---|---|
| `/api/query/player` | steam_id |
| `/api/query/player/sessions` | steam_id, page, page_size |
| `/api/query/player/levels` | steam_id, chapter, level, page, page_size |
| `/api/query/player/events` | steam_id, event_name, chapter, level, start_date, end_date, page, page_size |
| `/api/query/level` | chapter, level（必填）, result, game_version, start_date, end_date, page, page_size |
| `/api/query/events` | event_name, chapter, level, steam_id, game_version, start_date, end_date, page, page_size |

## 8. 请求示例

```bash
curl "http://112.124.6.253/api/health"
curl "http://112.124.6.253/api/stats/overview"
curl "http://112.124.6.253/api/stats/overview?start_date=2026-09-01&end_date=2026-09-30"
curl "http://112.124.6.253/api/stats/levels?chapter=1"
curl "http://112.124.6.253/api/stats/recent?days=7"
curl "http://112.124.6.253/api/query/player?steam_id=76561198000000001"
curl "http://112.124.6.253/api/query/level?chapter=1&level=7"
curl "http://112.124.6.253/api/query/events?event_name=skill_use"
curl -X POST "http://112.124.6.253/api/events" -H "Content-Type: application/json" -d "{\"events\":[]}"
```

## 9. MySQL 说明

- 库：`boom_cube_analytics`
- 表：`players` `game_sessions` `level_runs` `events`
- 应用账号：`boom_cube_app`（仅本库 SELECT/INSERT/UPDATE）
- 查询玩家先按 `steam_id` 找 `players.id`，再用 `player_id` 查其它表
