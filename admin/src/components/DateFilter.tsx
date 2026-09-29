import { lastNDays, toDateInput } from "../utils/format";
import { DatePreset, useDateRange } from "../hooks/dateRange";

export default function DateFilter() {
  const { preset, start, end, setPreset, setCustom } = useDateRange();
  const apply = (next: DatePreset) => {
    setPreset(next);
  };

  return (
    <div className="date-filter">
      <div className="seg">
        <button className={`btn ${preset === "today" ? "on" : ""}`} onClick={() => apply("today")}>
          今天
        </button>
        <button className={`btn ${preset === "7d" ? "on" : ""}`} onClick={() => apply("7d")}>
          最近 7 天
        </button>
        <button className={`btn ${preset === "30d" ? "on" : ""}`} onClick={() => apply("30d")}>
          最近 30 天
        </button>
        <button className={`btn ${preset === "all" ? "on" : ""}`} onClick={() => apply("all")}>
          全部
        </button>
      </div>
      <label className="field">
        开始
        <input
          type="date"
          value={start || ""}
          onChange={(e) => setCustom(e.target.value, end || toDateInput(new Date()))}
        />
      </label>
      <label className="field">
        结束
        <input
          type="date"
          value={end || ""}
          onChange={(e) => setCustom(start || lastNDays(7).start, e.target.value)}
        />
      </label>
    </div>
  );
}
