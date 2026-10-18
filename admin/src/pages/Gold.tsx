import { FormEvent, useState } from "react";
import { goldApi } from "../api/gold";
import DataTable from "../components/DataTable";
import Pager from "../components/Pager";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDateTime, formatNumber } from "../utils/format";

export default function Gold() {
  const { refreshKey } = useDateRange();
  const [page, setPage] = useState(1);
  const [filterId, setFilterId] = useState("");
  const [filterCode, setFilterCode] = useState("");
  const [grantId, setGrantId] = useState("");
  const [grantAmount, setGrantAmount] = useState("10000");
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const claims = useApiData(
    () => goldApi.redeemCodes(page, 50, filterId.trim() || undefined, filterCode.trim() || undefined),
    [page, filterId, filterCode, refreshKey]
  );

  const onFilter = (e: FormEvent) => {
    e.preventDefault();
    setPage(1);
    void claims.reload();
  };

  const onGrant = async (e: FormEvent) => {
    e.preventDefault();
    const steamId = grantId.trim();
    const amount = Number(grantAmount);
    if (!steamId) {
      setError("请填写 SteamID");
      return;
    }
    if (!Number.isInteger(amount) || amount < 1) {
      setError("发放数量必须是正整数");
      return;
    }
    setBusy(true);
    setError(null);
    setMessage(null);
    try {
      const r = await goldApi.grant(steamId, amount);
      setMessage(
        `已给 ${r.steam_id} 发放 ${formatNumber(r.granted)}，当前余额 ${formatNumber(r.gold)}`
      );
      setPage(1);
      void claims.reload();
    } catch (err) {
      setError(err instanceof Error ? err.message : "发放失败");
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <section className="card panel">
        <h3>发放金币</h3>
        <form className="search-row" onSubmit={onGrant}>
          <label className="field">
            SteamID
            <input
              value={grantId}
              onChange={(e) => setGrantId(e.target.value)}
              placeholder="玩家 SteamID"
            />
          </label>
          <label className="field">
            数量
            <input
              value={grantAmount}
              onChange={(e) => setGrantAmount(e.target.value)}
              placeholder="10000"
              style={{ minWidth: 120 }}
            />
          </label>
          <button className="btn primary" type="submit" disabled={busy}>
            {busy ? "发放中…" : "发放"}
          </button>
        </form>
        {message ? <p className="note" style={{ marginTop: 12 }}>{message}</p> : null}
        {error ? <p className="state" style={{ padding: "12px 0 0" }}><strong>{error}</strong></p> : null}
      </section>

      <section className="card panel">
        <h3>领取记录</h3>
        <form className="search-row" style={{ marginBottom: 12 }} onSubmit={onFilter}>
          <label className="field">
            SteamID
            <input
              value={filterId}
              onChange={(e) => setFilterId(e.target.value)}
              placeholder="留空列出全部"
            />
          </label>
          <label className="field">
            验证码
            <input
              value={filterCode}
              onChange={(e) => setFilterCode(e.target.value)}
              placeholder="6 位数字"
              maxLength={6}
            />
          </label>
          <button className="btn primary" type="submit">
            查询
          </button>
        </form>
        <DataTable
          rows={claims.data?.items || []}
          loading={claims.loading}
          error={claims.error}
          onRetry={claims.reload}
          columns={[
            { key: "steam_id", title: "SteamID" },
            { key: "code", title: "验证码" },
            { key: "amount", title: "领取金币", numeric: true, render: (r) => formatNumber(r.amount) },
            { key: "balance", title: "当前余额", numeric: true, render: (r) => formatNumber(r.balance) },
            { key: "status", title: "状态", render: (r) => (r.status === "used" ? "已领取" : "待领取") },
            { key: "used_at", title: "领取时间", render: (r) => formatDateTime(r.used_at) },
          ]}
        />
        {claims.data ? (
          <Pager
            page={claims.data.page}
            pageSize={claims.data.page_size}
            total={claims.data.total}
            onPage={setPage}
          />
        ) : null}
      </section>
    </>
  );
}
