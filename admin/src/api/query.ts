import { getData } from "../utils/api";

export type PlayerInfo = {
  id: number;
  steam_id: string;
  first_seen: string;
  last_seen: string;
  first_version: string | null;
  last_version: string | null;
};

export type PlayerSummary = {
  sessions: number;
  play_seconds: number;
  level_attempts: number;
  level_completes: number;
  level_fails: number;
};

export type PlayerPayload = {
  player: PlayerInfo;
  summary: PlayerSummary;
};

export type Paged<T> = {
  items: T[];
  page: number;
  page_size: number;
  total: number;
};

export type SessionRow = {
  session_id: string;
  game_version: string;
  start_time: string;
  end_time: string | null;
  duration: number | null;
  exit_reason: string | null;
};

export type PlayerLevelRow = {
  run_id: string;
  chapter: number;
  level: number;
  attempt: number;
  start_time: string;
  end_time: string | null;
  duration: number | null;
  score: number | null;
  target_score: number | null;
  result: string | null;
  fail_reason: string | null;
  game_version?: string;
};

export type EventRow = {
  event_id: string;
  event_name: string;
  chapter: number | null;
  level: number | null;
  client_time: string | null;
  server_time: string;
  game_version?: string;
  steam_id?: string;
  data: Record<string, unknown> | null;
};

export type LevelQueryRow = {
  steam_id: string;
  attempt: number;
  duration: number | null;
  score: number | null;
  target_score: number | null;
  result: string | null;
  fail_reason: string | null;
  game_version: string;
  start_time: string;
};

export const queryApi = {
  players: (page = 1, pageSize = 50, steamId?: string) =>
    getData<Paged<PlayerInfo>>("/api/query/players", {
      page,
      page_size: pageSize,
      steam_id: steamId || undefined,
    }),
  player: (steamId: string) =>
    getData<PlayerPayload>("/api/query/player", { steam_id: steamId }),
  playerSessions: (steamId: string, page = 1, pageSize = 50) =>
    getData<Paged<SessionRow>>("/api/query/player/sessions", {
      steam_id: steamId,
      page,
      page_size: pageSize,
    }),
  playerLevels: (
    steamId: string,
    opts: { chapter?: number; level?: number; page?: number; pageSize?: number } = {}
  ) =>
    getData<Paged<PlayerLevelRow>>("/api/query/player/levels", {
      steam_id: steamId,
      chapter: opts.chapter,
      level: opts.level,
      page: opts.page ?? 1,
      page_size: opts.pageSize ?? 50,
    }),
  playerEvents: (
    steamId: string,
    opts: {
      eventName?: string;
      chapter?: number;
      level?: number;
      start?: string | null;
      end?: string | null;
      page?: number;
      pageSize?: number;
    } = {}
  ) =>
    getData<Paged<EventRow>>("/api/query/player/events", {
      steam_id: steamId,
      event_name: opts.eventName,
      chapter: opts.chapter,
      level: opts.level,
      start_date: opts.start || undefined,
      end_date: opts.end || undefined,
      page: opts.page ?? 1,
      page_size: opts.pageSize ?? 50,
    }),
  level: (
    chapter: number,
    level: number,
    opts: {
      result?: string;
      gameVersion?: string;
      start?: string | null;
      end?: string | null;
      page?: number;
      pageSize?: number;
    } = {}
  ) =>
    getData<Paged<LevelQueryRow>>("/api/query/level", {
      chapter,
      level,
      result: opts.result,
      game_version: opts.gameVersion,
      start_date: opts.start || undefined,
      end_date: opts.end || undefined,
      page: opts.page ?? 1,
      page_size: opts.pageSize ?? 50,
    }),
};
