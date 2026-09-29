import { useState } from "react";
import { useParams } from "react-router-dom";
import { queryApi } from "../api/query";
import DataTable from "../components/DataTable";
import Loading, { EmptyState, ErrorState } from "../components/Loading";
import Pager from "../components/Pager";
import StatCard from "../components/StatCard";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDateTime, formatDuration, formatEventData, formatNumber, formatTime } from "../utils/format";

export default function PlayerDetail() {
  const { steamId = "" } = useParams();
  const id = decodeURIComponent(steamId);
  const { start, end, refreshKey } = useDateRange();
  const [chapter, setChapter] = useState<string>("");
  const [level, setLevel] = useState<string>("");
  const [levelPage, setLevelPage] = useState(1);
  const [sessionPage, setSessionPage] = useState(1);
  const [eventPage, setEventPage] = useState(1);

  const player = useApiData(() => queryApi.player(id), [id, refreshKey]);
  const playerOk = Boolean(player.data?.player);
  const levels = useApiData(
    () =>
      playerOk
        ? queryApi.playerLevels(id, {
            chapter: chapter ? Number(chapter) : undefined,
            level: level ? Number(level) : undefined,
            page: levelPage,
            pageSize: 50,
          })
        : Promise.resolve({ items: [], page: 1, page_size: 50, total: 0 }),
    [playerOk, id, chapter, level, levelPage, refreshKey]
  );
  const sessions = useApiData(
    () =>
      playerOk
        ? queryApi.playerSessions(id, sessionPage, 50)
        : Promise.resolve({ items: [], page: 1, page_size: 50, total: 0 }),
    [playerOk, id, sessionPage, refreshKey]
  );
  const events = useApiData(
    () =>
      playerOk
        ? queryApi.playerEvents(id, { start, end, page: eventPage, pageSize: 50 })
        : Promise.resolve({ items: [], page: 1, page_size: 50, total: 0 }),
    [playerOk, id, start, end, eventPage, refreshKey]
  );

  if (player.loading && !player.data) {
    return <Loading />;
  }
  if (player.error === "Player not found") {
    return (
      <div className="state">
        <strong>Player not found</strong>
      </div>
    );
  }
  if (player.error) {
    return <ErrorState message={player.error} onRetry={player.reload} />;
  }

  const info = player.data?.player;
  const summary = player.data?.summary;
  const avgSession =
    summary && summary.sessions > 0 ? summary.play_seconds / summary.sessions : 0;

  return (
    <>
      <section className="card panel">
        <h3>玩家基本信息</h3>
        <div className="kpis">
          <StatCard label="SteamID" loading={player.loading} value={info ? String(info.steam_id) : undefined} />
          <StatCard label="首次游玩" loading={player.loading} value={info ? formatDateTime(info.first_seen) : undefined} />
          <StatCard label="最近游玩" loading={player.loading} value={info ? formatDateTime(info.last_seen) : undefined} />
          <StatCard label="首次版本" loading={player.loading} value={info ? (info.first_version || "—") : undefined} />
          <StatCard label="当前版本" loading={player.loading} value={info ? (info.last_version || "—") : undefined} />
        </div>
      </section>

      <section className="card panel">
        <h3>游戏统计</h3>
        <div className="kpis">
          <StatCard label="游戏启动次数" loading={player.loading} value={summary ? formatNumber(summary.sessions) : undefined} />
          <StatCard label="总游戏时间" loading={player.loading} value={summary ? formatDuration(summary.play_seconds) : undefined} />
          <StatCard label="平均单次游戏时间" loading={player.loading} value={summary ? formatDuration(avgSession) : undefined} />
          <StatCard label="关卡尝试次数" loading={player.loading} value={summary ? formatNumber(summary.level_attempts) : undefined} />
          <StatCard label="通关次数" loading={player.loading} value={summary ? formatNumber(summary.level_completes) : undefined} />
          <StatCard label="失败次数" loading={player.loading} value={summary ? formatNumber(summary.level_fails) : undefined} />
        </div>
      </section>

      <section className="card panel">
        <h3>关卡记录</h3>
        <div className="search-row" style={{ marginBottom: 12 }}>
          <label className="field">
            Chapter
            <input value={chapter} onChange={(e) => { setChapter(e.target.value); setLevelPage(1); }} placeholder="全部" />
          </label>
          <label className="field">
            Level
            <input value={level} onChange={(e) => { setLevel(e.target.value); setLevelPage(1); }} placeholder="全部" />
          </label>
        </div>
        <DataTable
          rows={levels.data?.items || []}
          loading={levels.loading}
          error={levels.error}
          onRetry={levels.reload}
          columns={[
            { key: "chapter", title: "Chapter", numeric: true },
            { key: "level", title: "Level", numeric: true },
            { key: "attempt", title: "Attempt", numeric: true },
            { key: "duration", title: "Duration", numeric: true, render: (r) => formatDuration(r.duration) },
            { key: "score", title: "Score", numeric: true, render: (r) => formatNumber(r.score) },
            { key: "target_score", title: "Target Score", numeric: true, render: (r) => formatNumber(r.target_score) },
            { key: "result", title: "Result" },
            { key: "fail_reason", title: "Fail Reason", render: (r) => r.fail_reason || "—" },
            { key: "start_time", title: "Start Time", render: (r) => formatDateTime(r.start_time) },
          ]}
        />
        {levels.data ? (
          <Pager page={levels.data.page} pageSize={levels.data.page_size} total={levels.data.total} onPage={setLevelPage} />
        ) : null}
      </section>

      <section className="card panel">
        <h3>游戏 Session</h3>
        <DataTable
          rows={sessions.data?.items || []}
          loading={sessions.loading}
          error={sessions.error}
          onRetry={sessions.reload}
          columns={[
            { key: "start_time", title: "开始时间", render: (r) => formatDateTime(r.start_time) },
            { key: "end_time", title: "结束时间", render: (r) => formatDateTime(r.end_time) },
            { key: "duration", title: "持续时间", numeric: true, render: (r) => formatDuration(r.duration) },
            { key: "exit_reason", title: "退出原因", render: (r) => r.exit_reason || "—" },
            { key: "game_version", title: "游戏版本" },
          ]}
        />
        {sessions.data ? (
          <Pager page={sessions.data.page} pageSize={sessions.data.page_size} total={sessions.data.total} onPage={setSessionPage} />
        ) : null}
      </section>

      <section className="card panel">
        <h3>行为时间线</h3>
        {events.loading ? (
          <div className="state">正在加载...</div>
        ) : events.error ? (
          <ErrorState message={events.error} onRetry={events.reload} />
        ) : !events.data?.items.length ? (
          <EmptyState />
        ) : (
          <div className="timeline">
            {events.data.items.map((ev) => {
              const parsed = formatEventData(ev.event_name, ev.data);
              return (
                <div className="event" key={ev.event_id}>
                  <div className="t">{formatTime(ev.server_time)}</div>
                  <div>
                    <div className="name">{parsed.title}</div>
                    {parsed.lines.length ? <div className="meta">{parsed.lines.join("　")}</div> : null}
                  </div>
                </div>
              );
            })}
          </div>
        )}
        {events.data ? (
          <Pager page={events.data.page} pageSize={events.data.page_size} total={events.data.total} onPage={setEventPage} />
        ) : null}
      </section>
    </>
  );
}
