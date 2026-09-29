import { createContext, useContext } from "react";
import { lastNDays } from "../utils/format";

export type DatePreset = "today" | "7d" | "30d" | "all" | "custom";

export type DateRangeState = {
  preset: DatePreset;
  start: string | null;
  end: string | null;
  refreshKey: number;
  setPreset: (preset: DatePreset) => void;
  setCustom: (start: string, end: string) => void;
  refresh: () => void;
};

export function initialRange(): Pick<DateRangeState, "preset" | "start" | "end"> {
  const range = lastNDays(7);
  return { preset: "7d", start: range.start, end: range.end };
}

export const DateRangeContext = createContext<DateRangeState | null>(null);

export function useDateRange() {
  const ctx = useContext(DateRangeContext);
  if (!ctx) throw new Error("DateRangeContext missing");
  return ctx;
}
