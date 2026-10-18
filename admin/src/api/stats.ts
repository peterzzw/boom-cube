import { getData, QueryParams } from "../utils/api";

export type OverviewStats = {
  total_players: number;
  active_players: number;
  new_players: number;
  sessions: number;
  total_play_seconds: number;
  average_session_seconds: number;
  level_attempts: number;
  level_completes: number;
  level_fails: number;
};

export type DailyRow = {
  date: string;
  active_players: number;
  new_players: number;
  sessions: number;
  play_seconds: number;
};

export type ChapterRow = {
  chapter: number;
  players: number;
  attempts: number;
  completes: number;
  fails: number;
  completion_rate: number;
  average_duration: number;
  average_score: number;
};

export type LevelRow = {
  chapter: number;
  level: number;
  players: number;
  attempts: number;
  completes: number;
  fails: number;
  completion_rate: number;
  average_duration: number;
  average_score: number;
  average_target_score: number;
  average_attempts: number;
};

export type FailReasonRow = {
  fail_reason: string;
  count: number;
  percentage: number;
};

export type SkillRow = {
  skill_id: string;
  buy_count: number;
  equip_count: number;
  remove_count: number;
  use_count: number;
  unique_buyers: number;
  unique_users: number;
};

export type CoinStats = {
  total_earned: number;
  total_spent: number;
  total_settled: number;
  earn_events: number;
  spend_events: number;
  settle_events: number;
};

export type RoguelikeStats = {
  runs: number;
  completed_runs: number;
  failed_runs: number;
  completion_rate: number;
  nodes_entered: number;
  nodes_completed: number;
  nodes_failed: number;
  supply_buys: number;
  recovery_triggers: number;
};

export type VersionRow = {
  game_version: string;
  players: number;
  sessions: number;
  level_attempts: number;
  level_completes: number;
  level_fails: number;
};

export type DemoStats = {
  opens: number;
  starts: number;
  skips: number;
  ends: number;
  watch_completes: number;
  skip_ends: number;
  fails: number;
  confirms: number;
  skip_rate: number;
  confirm_rate: number;
  average_skip_progress: number;
};

export function dateParams(start?: string | null, end?: string | null): QueryParams {
  return { start_date: start || undefined, end_date: end || undefined };
}

export const statsApi = {
  overview: (start?: string | null, end?: string | null) =>
    getData<OverviewStats>("/api/stats/overview", dateParams(start, end)),
  daily: (start?: string | null, end?: string | null) =>
    getData<DailyRow[]>("/api/stats/daily", dateParams(start, end)),
  chapters: (start?: string | null, end?: string | null) =>
    getData<ChapterRow[]>("/api/stats/chapters", dateParams(start, end)),
  levels: (chapter?: number | null, start?: string | null, end?: string | null) =>
    getData<LevelRow[]>("/api/stats/levels", {
      ...dateParams(start, end),
      chapter: chapter ?? undefined,
    }),
  levelFails: (chapter?: number | null, level?: number | null, start?: string | null, end?: string | null) =>
    getData<FailReasonRow[]>("/api/stats/level-fails", {
      ...dateParams(start, end),
      chapter: chapter ?? undefined,
      level: level ?? undefined,
    }),
  skills: (start?: string | null, end?: string | null) =>
    getData<SkillRow[]>("/api/stats/skills", dateParams(start, end)),
  coins: (start?: string | null, end?: string | null) =>
    getData<CoinStats>("/api/stats/coins", dateParams(start, end)),
  roguelike: (start?: string | null, end?: string | null) =>
    getData<RoguelikeStats>("/api/stats/roguelike", dateParams(start, end)),
  versions: (start?: string | null, end?: string | null) =>
    getData<VersionRow[]>("/api/stats/versions", dateParams(start, end)),
  demo: (start?: string | null, end?: string | null) =>
    getData<DemoStats>("/api/stats/demo", dateParams(start, end)),
};
