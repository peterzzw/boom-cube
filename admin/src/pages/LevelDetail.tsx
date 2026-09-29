import { useState } from "react";
import { useParams } from "react-router-dom";
import { queryApi } from "../api/query";
import { statsApi } from "../api/stats";
import Chart from "../components/Chart";
import DataTable from "../components/DataTable";
import Loading, { EmptyState, ErrorState } from "../components/Loading";
import Pager from "../components/Pager";
import StatCard from "../components/StatCard";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDateTime, formatDuration, formatNumber, formatPercent } from "../utils/format";

export default function LevelDetail() {
  const params = useParams();
  const chapter = Number(params.chapter);
  const level = Number(params.level);
  const { start, end, refreshKey } = useDateRange();
  const [page, setPage] = useState(1);

  const stats = useApiData(async () => {
    const rows = await statsApi.levels(chapter, start, end);
    return rows.find((r) => r.chapter === chapter && r.level === level) || null;
  }, [chapter, level, start, end, refreshKey]);

  const fails = useApiData(
    () => statsApi.levelFails(chapter, level, start, end),
    [chapter, level, start, end, refreshKey]
  );

  const records = useApiData(
    () => queryApi.level(chapter, level, { start, end, page, pageSize: 50 }),
    [chapter, level, start, end, page, refreshKey]
  );

  const row = stats.data;

  return (
    <>
      <h3 style={{ margin: 0 }}>Chapter {chapter} - Level {level}</h3>
      <div className="kpis">
        <StatCard label="玩家数" loading={stats.loading} value={row ? formatNumber(row.players) : row === null && !stats.loading ? "—" : undefined} />
        <StatCard label="尝试次数" loading={stats.loading} value={row ? formatNumber(row.attempts) : undefined} />
        <StatCard label="通关次数" loading={stats.loading} value={row ? formatNumber(row.completes) : undefined} />
        <StatCard label="失败次数" loading={stats.loading} value={row ? formatNumber(row.fails) : undefined} />
        <StatCard label="通关率" loading={stats.loading} value={row ? formatPercent(row.completion_rate) : undefined} />
        <StatCard label="平均时间" loading={stats.loading} value={row ? formatDuration(row.average_duration) : undefined} />
        <StatCard label="平均分" loading={stats.loading} value={row ? formatNumber(row.average_score) : undefined} />
        <StatCard label="平均目标分" loading={stats.loading} value={row ? formatNumber(row.average_target_score) : undefined} />
      </div>
      {stats.error ? <ErrorState message={stats.error} onRetry={stats.reload} /> : null}

      <section className="card panel">
        <h3>失败原因</h3>
        {fails.loading ? (
          <Loading />
        ) : fails.error ? (
          <ErrorState message={fails.error} onRetry={fails.reload} />
        ) : !fails.data?.length ? (
          <EmptyState />
        ) : (
          <Chart
            height={280}
            option={{
              backgroundColor: "transparent",
              tooltip: { trigger: "item" },
              legend: { textStyle: { color: "#8b9db0" } },
              series: [
                {
                  type: "pie",
                  radius: ["42%", "68%"],
                  data: fails.data.map((item) => ({
                    name: item.fail_reason,
                    value: item.count,
                  })),
                },
              ],
            }}
          />
        )}
      </section>

      <section className="card panel">
        <h3>玩家记录</h3>
        <DataTable
          rows={records.data?.items || []}
          loading={records.loading}
          error={records.error}
          onRetry={records.reload}
          columns={[
            { key: "steam_id", title: "SteamID", render: (r) => String(r.steam_id) },
            { key: "attempt", title: "尝试次数", numeric: true },
            { key: "duration", title: "时间", numeric: true, render: (r) => formatDuration(r.duration) },
            { key: "score", title: "分数", numeric: true, render: (r) => formatNumber(r.score) },
            { key: "target_score", title: "目标分", numeric: true, render: (r) => formatNumber(r.target_score) },
            { key: "result", title: "结果" },
            { key: "fail_reason", title: "失败原因", render: (r) => r.fail_reason || "—" },
            { key: "game_version", title: "游戏版本" },
            { key: "start_time", title: "开始时间", render: (r) => formatDateTime(r.start_time) },
          ]}
        />
        {records.data ? (
          <Pager
            page={records.data.page}
            pageSize={records.data.page_size}
            total={records.data.total}
            onPage={setPage}
          />
        ) : null}
      </section>
    </>
  );
}
