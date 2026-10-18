import { getData, postData } from "../utils/api";
import type { Paged } from "./query";

export type GoldUserRow = {
  steam_id: string;
  gold: number;
  last_seq: number;
  created_at: string;
  updated_at: string;
  first_seen: string | null;
  last_seen: string | null;
};

export type GoldGrantResult = {
  steam_id: string;
  gold: number;
  last_seq: number;
  granted: number;
  created: boolean;
};

export type RedeemCodeRow = {
  steam_id: string;
  code: string;
  amount: number;
  balance: number | null;
  status: string;
  created_at: string;
  used_at: string | null;
};

export const goldApi = {
  users: (page = 1, pageSize = 50, steamId?: string) =>
    getData<Paged<GoldUserRow>>("/api/gold/users", {
      page,
      page_size: pageSize,
      steam_id: steamId || undefined,
    }),
  grant: (steamId: string, amount: number) =>
    postData<GoldGrantResult>("/api/gold/grant", {
      steam_id: steamId,
      amount,
    }),
  redeemCodes: (page = 1, pageSize = 50, steamId?: string, code?: string) =>
    getData<Paged<RedeemCodeRow>>("/api/redeem/codes", {
      page,
      page_size: pageSize,
      steam_id: steamId || undefined,
      code: code || undefined,
    }),
};
