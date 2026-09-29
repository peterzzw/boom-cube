import { statsApi } from "../api/stats";
import Chart from "../components/Chart";
import Loading, { ErrorState } from "../components/Loading";
import StatCard from "../components/StatCard";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatNumber, formatPercent } from "../utils/format";

export default function Roguelike() {
  const { start, end, refreshKey } = useDateRange();
  const stats = useApiData(() => statsApi.roguelike(start, end), [start, end, refreshKey]);
  const data = stats.data;

  return (
    <>
      <div className="kpis">
        <StatCard label="Run 次数" loading={stats.loading} value={data ? formatNumber(data.runs) : undefined} />
        <StatCard label="完成 Run" loading={stats.loading} value={data ? formatNumber(data.completed_runs) : undefined} />
        <StatCard label="失败 Run" loading={stats.loading} value={data ? formatNumber(data.failed_runs) : undefined} />
        <StatCard label="完成率" loading={stats.loading} value={data ? formatPercent(data.completion_rate) : undefined} />
        <StatCard label="进入 Node" loading={stats.loading} value={data ? formatNumber(data.nodes_entered) : undefined} />
        <StatCard label="完成 Node" loading={stats.loading} value={data ? formatNumber(data.nodes_completed) : undefined} />
        <StatCard label="失败 Node" loading={stats.loading} value={data ? formatNumber(data.nodes_failed) : undefined} />
        <StatCard label="Supply 购买" loading={stats.loading} value={data ? formatNumber(data.supply_buys) : undefined} />
        <StatCard label="Recovery 触发" loading={stats.loading} value={data ? formatNumber(data.recovery_triggers) : undefined} />
      </div>
      {stats.error ? <ErrorState message={stats.error} onRetry={stats.reload} /> : null}

      <section className="card panel">
        <h3>Run 图表</h3>
        {stats.loading ? (
          <Loading />
        ) : !data ? (
          <ErrorState onRetry={stats.reload} />
        ) : (
          <Chart
            height={280}
            option={{
              backgroundColor: "transparent",
              tooltip: { trigger: "axis" },
              grid: { left: 36, right: 18, top: 24, bottom: 32 },
              xAxis: {
                type: "category",
                data: ["完成 Run", "失败 Run"],
                axisLabel: { color: "#8b9db0" },
                axisLine: { lineStyle: { color: "#273341" } },
              },
              yAxis: {
                type: "value",
                splitLine: { lineStyle: { color: "#273341" } },
                axisLabel: { color: "#8b9db0" },
              },
              series: [{ type: "bar", data: [data.completed_runs, data.failed_runs] }],
            }}
          />
        )}
      </section>

      <section className="card panel">
        <h3>Node 数据</h3>
        {/* TODO: Node detail API not implemented. Do not invent per-node stats. */}
        <div className="note">Node detail API not implemented</div>
      </section>
    </>
  );
}
