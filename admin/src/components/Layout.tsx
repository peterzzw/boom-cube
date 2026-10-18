import { useMemo, useState } from "react";
import { NavLink, Outlet, useLocation } from "react-router-dom";
import DateFilter from "./DateFilter";
import { DatePreset, DateRangeContext, DateRangeState, initialRange } from "../hooks/dateRange";
import { lastNDays, toDateInput } from "../utils/format";

const titles: Record<string, string> = {
  "/overview": "数据总览",
  "/levels": "关卡分析",
  "/players": "玩家查询",
  "/gold": "金币",
  "/economy": "技能与经济",
  "/roguelike": "Chapter 2",
};

function pageTitle(pathname: string) {
  if (pathname.startsWith("/levels/")) return "关卡详情";
  if (pathname.startsWith("/players/")) return "玩家详情";
  return titles[pathname] || "Boom Cube Analytics";
}

export default function Layout() {
  const location = useLocation();
  const [preset, setPresetState] = useState<DatePreset>(initialRange().preset);
  const [start, setStart] = useState<string | null>(initialRange().start);
  const [end, setEnd] = useState<string | null>(initialRange().end);
  const [refreshKey, setRefreshKey] = useState(0);

  const value = useMemo<DateRangeState>(() => {
    const setPreset = (next: DatePreset) => {
      setPresetState(next);
      if (next === "today") {
        const d = toDateInput(new Date());
        setStart(d);
        setEnd(d);
      } else if (next === "7d") {
        const r = lastNDays(7);
        setStart(r.start);
        setEnd(r.end);
      } else if (next === "30d") {
        const r = lastNDays(30);
        setStart(r.start);
        setEnd(r.end);
      } else if (next === "all") {
        setStart(null);
        setEnd(null);
      }
    };
    const setCustom = (s: string, e: string) => {
      setPresetState("custom");
      setStart(s || null);
      setEnd(e || null);
    };
    return {
      preset,
      start,
      end,
      refreshKey,
      setPreset,
      setCustom,
      refresh: () => setRefreshKey((n) => n + 1),
    };
  }, [preset, start, end, refreshKey]);

  return (
    <DateRangeContext.Provider value={value}>
      <div className="layout">
        <aside className="sidebar">
          <div className="brand">
            <h1>Boom Cube Analytics</h1>
            <p>内部数据后台</p>
          </div>
          <nav className="nav">
            <NavLink to="/overview">数据总览</NavLink>
            <NavLink to="/levels">关卡分析</NavLink>
            <NavLink to="/players">玩家查询</NavLink>
            <NavLink to="/gold">金币</NavLink>
            <NavLink to="/economy">技能与经济</NavLink>
            <NavLink to="/roguelike">Chapter 2</NavLink>
          </nav>
        </aside>
        <div className="main">
          <header className="topbar">
            <div className="topbar-row">
              <h2>{pageTitle(location.pathname)}</h2>
              <button className="btn primary" onClick={value.refresh}>
                刷新数据
              </button>
            </div>
            <div className="topbar-tools">
              <DateFilter />
            </div>
          </header>
          <div className="content">
            <Outlet />
          </div>
        </div>
      </div>
    </DateRangeContext.Provider>
  );
}
