import { statsApi } from "../api/stats";
import Chart from "../components/Chart";
import DataTable from "../components/DataTable";
import Loading, { EmptyState, ErrorState } from "../components/Loading";
import StatCard from "../components/StatCard";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDuration, formatNumber, formatPercent } from "../utils/format";

export default function Overview() {
  const { start, end, refreshKey } = useDateRange();
  const overview = useApiData(() => statsApi.overview(start, end), [start, end, refreshKey]);
  const daily = useApiData(() => statsApi.daily(start, end), [start, end, refreshKey]);
  const chapters = useApiData(() => statsApi.chapters(start, end), [start, end, refreshKey]);
  const versions = useApiData(() => statsApi.versions(start, end), [start, end, refreshKey]);
  const demo = useApiData(() => statsApi.demo(start, end), [start, end, refreshKey]);

  const ov = overview.data;

  return (
    <>
      <div className="kpis">
        <StatCard label="总玩家数" loading={overview.loading} value={ov ? formatNumber(ov.total_players) : undefined} />
        <StatCard label="活跃玩家" loading={overview.loading} value={ov ? formatNumber(ov.active_players) : undefined} />
        <StatCard label="新增玩家" loading={overview.loading} value={ov ? formatNumber(ov.new_players) : undefined} />
        <StatCard label="游戏启动次数" loading={overview.loading} value={ov ? formatNumber(ov.sessions) : undefined} />
        <StatCard label="总游戏时长" loading={overview.loading} value={ov ? formatDuration(ov.total_play_seconds) : undefined} />
        <StatCard label="平均游戏时长" loading={overview.loading} value={ov ? formatDuration(ov.average_session_seconds) : undefined} />
        <StatCard label="关卡尝试" loading={overview.loading} value={ov ? formatNumber(ov.level_attempts) : undefined} />
        <StatCard label="关卡通关" loading={overview.loading} value={ov ? formatNumber(ov.level_completes) : undefined} />
      </div>
      {overview.error ? <ErrorState message={overview.error} onRetry={overview.reload} /> : null}

      <section className="card panel">
        <h3>活跃趋势</h3>
        {daily.loading ? (
          <Loading />
        ) : daily.error ? (
          <ErrorState message={daily.error} onRetry={daily.reload} />
        ) : !daily.data?.length ? (
          <EmptyState />
        ) : (
          <Chart
            option={{
              backgroundColor: "transparent",
              tooltip: { trigger: "axis" },
              legend: { data: ["活跃玩家", "新增玩家", "游戏启动次数"], textStyle: { color: "#8b9db0" } },
              grid: { left: 36, right: 18, top: 36, bottom: 32 },
              xAxis: {
                type: "category",
                data: daily.data.map((d) => d.date),
                axisLabel: { color: "#8b9db0" },
                axisLine: { lineStyle: { color: "#273341" } },
              },
              yAxis: {
                type: "value",
                splitLine: { lineStyle: { color: "#273341" } },
                axisLabel: { color: "#8b9db0" },
              },
              series: [
                { name: "活跃玩家", type: "line", smooth: true, data: daily.data.map((d) => d.active_players) },
                { name: "新增玩家", type: "line", smooth: true, data: daily.data.map((d) => d.new_players) },
                { name: "游戏启动次数", type: "line", smooth: true, data: daily.data.map((d) => d.sessions) },
              ],
            }}
          />
        )}
      </section>

      <section className="card panel">
        <h3>第 1 关演示视频</h3>
        <div className="kpis">
          <StatCard label="进入开屏" loading={demo.loading} value={demo.data ? formatNumber(demo.data.opens) : undefined} />
          <StatCard label="开始播放" loading={demo.loading} value={demo.data ? formatNumber(demo.data.starts) : undefined} />
          <StatCard label="点跳过" loading={demo.loading} value={demo.data ? formatNumber(demo.data.skips) : undefined} />
          <StatCard label="看完" loading={demo.loading} value={demo.data ? formatNumber(demo.data.watch_completes) : undefined} />
          <StatCard label="点确认" loading={demo.loading} value={demo.data ? formatNumber(demo.data.confirms) : undefined} />
          <StatCard label="跳过率" loading={demo.loading} value={demo.data ? formatPercent(demo.data.skip_rate) : undefined} />
        </div>
        {demo.error ? <ErrorState message={demo.error} onRetry={demo.reload} /> : null}
      </section>

      <section className="card panel">
        <h3>章节概况</h3>
        <DataTable
          rows={chapters.data || []}
          loading={chapters.loading}
          error={chapters.error}
          onRetry={chapters.reload}
          columns={[
            { key: "chapter", title: "Chapter", render: (r) => `Chapter ${r.chapter}` },
            { key: "players", title: "玩家", numeric: true, render: (r) => formatNumber(r.players) },
            { key: "attempts", title: "尝试", numeric: true, render: (r) => formatNumber(r.attempts) },
            { key: "completes", title: "通关", numeric: true, render: (r) => formatNumber(r.completes) },
            { key: "fails", title: "失败", numeric: true, render: (r) => formatNumber(r.fails) },
            { key: "completion_rate", title: "通关率", numeric: true, render: (r) => formatPercent(r.completion_rate) },
            { key: "average_duration", title: "平均时间", numeric: true, render: (r) => formatDuration(r.average_duration) },
            { key: "average_score", title: "平均分", numeric: true, render: (r) => formatNumber(r.average_score) },
          ]}
        />
      </section>

      <section className="card panel">
        <h3>游戏版本统计</h3>
        <DataTable
          rows={versions.data || []}
          loading={versions.loading}
          error={versions.error}
          onRetry={versions.reload}
          columns={[
            { key: "game_version", title: "版本" },
            { key: "players", title: "玩家", numeric: true, render: (r) => formatNumber(r.players) },
            { key: "sessions", title: "Session", numeric: true, render: (r) => formatNumber(r.sessions) },
            { key: "level_attempts", title: "关卡尝试", numeric: true, render: (r) => formatNumber(r.level_attempts) },
            { key: "level_completes", title: "通关", numeric: true, render: (r) => formatNumber(r.level_completes) },
            { key: "level_fails", title: "失败", numeric: true, render: (r) => formatNumber(r.level_fails) },
          ]}
        />
      </section>
    </>
  );
}
