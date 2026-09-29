import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { statsApi, LevelRow } from "../api/stats";
import DataTable from "../components/DataTable";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDuration, formatNumber, formatPercent } from "../utils/format";

export default function Levels() {
  const navigate = useNavigate();
  const { start, end, refreshKey } = useDateRange();
  const [chapter, setChapter] = useState<number | null>(null);
  const levels = useApiData(
    () => statsApi.levels(chapter, start, end),
    [chapter, start, end, refreshKey]
  );

  return (
    <>
      <div className="topbar-right" style={{ justifyContent: "flex-start" }}>
        <label className="field">
          Chapter
          <select
            value={chapter == null ? "all" : String(chapter)}
            onChange={(e) => setChapter(e.target.value === "all" ? null : Number(e.target.value))}
          >
            <option value="all">全部</option>
            <option value="1">Chapter 1</option>
            <option value="2">Chapter 2</option>
          </select>
        </label>
      </div>
      <section className="card panel">
        <h3>关卡表</h3>
        <DataTable
          rows={levels.data || []}
          loading={levels.loading}
          error={levels.error}
          onRetry={levels.reload}
          onRowClick={(row: LevelRow) => navigate(`/levels/${row.chapter}/${row.level}`)}
          columns={[
            { key: "chapter", title: "章节", numeric: true },
            { key: "level", title: "关卡", numeric: true },
            { key: "players", title: "玩家", numeric: true, render: (r) => formatNumber(r.players) },
            { key: "attempts", title: "尝试", numeric: true, render: (r) => formatNumber(r.attempts) },
            { key: "completes", title: "通关", numeric: true, render: (r) => formatNumber(r.completes) },
            { key: "fails", title: "失败", numeric: true, render: (r) => formatNumber(r.fails) },
            { key: "completion_rate", title: "通关率", numeric: true, render: (r) => formatPercent(r.completion_rate) },
            { key: "average_duration", title: "平均时间", numeric: true, render: (r) => formatDuration(r.average_duration) },
            { key: "average_score", title: "平均分", numeric: true, render: (r) => formatNumber(r.average_score) },
            { key: "average_target_score", title: "目标分", numeric: true, render: (r) => formatNumber(r.average_target_score) },
          ]}
        />
      </section>
    </>
  );
}
