export function formatNumber(value: number | null | undefined): string {
  if (value == null || Number.isNaN(Number(value))) return "—";
  const num = Number(value);
  return new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 }).format(num);
}

export function formatPercent(value: number | null | undefined): string {
  if (value == null || Number.isNaN(Number(value))) return "—";
  return `${Number(value).toFixed(2)}%`;
}

export function formatDuration(seconds: number | null | undefined): string {
  if (seconds == null || Number.isNaN(Number(seconds))) return "—";
  const total = Math.max(0, Math.round(Number(seconds)));
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const secs = total % 60;
  if (hours > 0) {
    return `${hours}h ${String(minutes).padStart(2, "0")}m`;
  }
  if (minutes > 0) {
    return `${minutes}m ${String(secs).padStart(2, "0")}s`;
  }
  return `${secs}s`;
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return "—";
  return value.replace("T", " ").slice(0, 19);
}

export function formatTime(value: string | null | undefined): string {
  if (!value) return "—";
  const text = value.replace("T", " ");
  const parts = text.split(" ");
  return parts[1] ? parts[1].slice(0, 5) : text;
}

export function toDateInput(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, "0");
  const d = String(date.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

export function addDays(date: Date, days: number): Date {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

export function lastNDays(days: number): { start: string; end: string } {
  const end = new Date();
  const start = addDays(end, -(days - 1));
  return { start: toDateInput(start), end: toDateInput(end) };
}

export function formatEventData(
  eventName: string,
  data: Record<string, unknown> | null | undefined
): { title: string; lines: string[] } {
  const title = eventName;
  if (!data || typeof data !== "object") return { title, lines: [] };

  const str = (key: string) => {
    const v = data[key];
    return v == null ? "" : String(v);
  };
  const num = (key: string) => {
    const v = data[key];
    return v == null ? "" : formatNumber(Number(v));
  };

  if (eventName === "skill_use") {
    return {
      title,
      lines: [`技能：${str("skill_id") || "—"}`, `Slot：${str("slot") || "—"}`],
    };
  }
  if (eventName === "skill_buy") {
    return {
      title,
      lines: [`技能：${str("skill_id") || "—"}`, `价格：${num("price") || "—"}`],
    };
  }
  if (eventName === "skill_equip" || eventName === "skill_remove") {
    return { title, lines: [`技能：${str("skill_id") || "—"}`] };
  }
  if (eventName === "coin_earn" || eventName === "coin_spend" || eventName === "coin_settle") {
    return {
      title,
      lines: [`金币：${num("amount") || "—"}`, data.source ? `来源：${str("source")}` : ""].filter(Boolean),
    };
  }
  if (eventName === "level_complete" || eventName === "level_fail") {
    const keys = [
      ["blocks_placed", "放置"],
      ["line_clear_count", "消行"],
      ["hard_drop_count", "硬降"],
      ["rotate_count", "旋转"],
      ["move_count", "移动"],
      ["skill_use_count", "技能"],
    ] as const;
    return {
      title,
      lines: keys
        .filter(([k]) => data[k] != null)
        .map(([k, label]) => `${label}：${num(k)}`),
    };
  }

  const lines = Object.entries(data)
    .slice(0, 6)
    .map(([k, v]) => `${k}：${typeof v === "object" ? JSON.stringify(v) : String(v)}`);
  return { title, lines };
}
