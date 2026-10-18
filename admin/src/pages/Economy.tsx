import { statsApi } from "../api/stats";
import Chart from "../components/Chart";
import DataTable from "../components/DataTable";
import Loading, { EmptyState, ErrorState } from "../components/Loading";
import StatCard from "../components/StatCard";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatNumber, skillLabel } from "../utils/format";

export default function Economy() {
  const { start, end, refreshKey } = useDateRange();
  const skills = useApiData(() => statsApi.skills(start, end), [start, end, refreshKey]);
  const coins = useApiData(() => statsApi.coins(start, end), [start, end, refreshKey]);
  const coin = coins.data;

  return (
    <>
      <section className="card panel">
        <h3>金币统计</h3>
        <div className="kpis">
          <StatCard label="总获得金币" loading={coins.loading} value={coin ? formatNumber(coin.total_earned) : undefined} />
          <StatCard label="总消耗金币" loading={coins.loading} value={coin ? formatNumber(coin.total_spent) : undefined} />
          <StatCard label="总结算金币" loading={coins.loading} value={coin ? formatNumber(coin.total_settled) : undefined} />
          <StatCard label="获得事件" loading={coins.loading} value={coin ? formatNumber(coin.earn_events) : undefined} />
          <StatCard label="消耗事件" loading={coins.loading} value={coin ? formatNumber(coin.spend_events) : undefined} />
          <StatCard label="结算事件" loading={coins.loading} value={coin ? formatNumber(coin.settle_events) : undefined} />
        </div>
        {coins.error ? <ErrorState message={coins.error} onRetry={coins.reload} /> : null}
      </section>

      <section className="card panel">
        <h3>技能统计</h3>
        <DataTable
          rows={skills.data || []}
          loading={skills.loading}
          error={skills.error}
          onRetry={skills.reload}
          columns={[
            { key: "skill_id", title: "技能", render: (r) => skillLabel(r.skill_id) },
            { key: "unique_buyers", title: "购买人数", numeric: true, render: (r) => formatNumber(r.unique_buyers) },
            { key: "buy_count", title: "购买次数", numeric: true, render: (r) => formatNumber(r.buy_count) },
            { key: "equip_count", title: "装备次数", numeric: true, render: (r) => formatNumber(r.equip_count) },
            { key: "remove_count", title: "移除次数", numeric: true, render: (r) => formatNumber(r.remove_count) },
            { key: "use_count", title: "使用次数", numeric: true, render: (r) => formatNumber(r.use_count) },
            { key: "unique_users", title: "使用玩家数", numeric: true, render: (r) => formatNumber(r.unique_users) },
          ]}
        />
      </section>

      <section className="card panel">
        <h3>技能使用图</h3>
        {skills.loading ? (
          <Loading />
        ) : skills.error ? (
          <ErrorState message={skills.error} onRetry={skills.reload} />
        ) : !skills.data?.length ? (
          <EmptyState />
        ) : (
          <Chart
            option={{
              backgroundColor: "transparent",
              tooltip: { trigger: "axis" },
              grid: { left: 36, right: 18, top: 24, bottom: 64 },
              xAxis: {
                type: "category",
                data: skills.data.map((s) => skillLabel(s.skill_id)),
                axisLabel: { color: "#8b9db0", rotate: 30 },
                axisLine: { lineStyle: { color: "#273341" } },
              },
              yAxis: {
                type: "value",
                splitLine: { lineStyle: { color: "#273341" } },
                axisLabel: { color: "#8b9db0" },
              },
              series: [{ type: "bar", data: skills.data.map((s) => s.use_count), name: "使用次数" }],
            }}
          />
        )}
      </section>
    </>
  );
}
