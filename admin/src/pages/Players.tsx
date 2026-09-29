import { FormEvent, useState } from "react";
import { useNavigate } from "react-router-dom";
import { queryApi } from "../api/query";
import DataTable from "../components/DataTable";
import Pager from "../components/Pager";
import { useDateRange } from "../hooks/dateRange";
import { useApiData } from "../hooks/useApiData";
import { formatDateTime } from "../utils/format";

export default function Players() {
  const [steamId, setSteamId] = useState("");
  const [page, setPage] = useState(1);
  const navigate = useNavigate();
  const { refreshKey } = useDateRange();
  const list = useApiData(
    () => queryApi.players(page, 50),
    [page, refreshKey]
  );

  const onSubmit = (e: FormEvent) => {
    e.preventDefault();
    const id = steamId.trim();
    if (!id) {
      setPage(1);
      void list.reload();
      return;
    }
    navigate(`/players/${encodeURIComponent(id)}`);
  };

  return (
    <>
      <section className="card panel">
        <h3>查询玩家</h3>
        <form className="search-row" onSubmit={onSubmit}>
          <label className="field">
            SteamID
            <input
              value={steamId}
              onChange={(e) => setSteamId(e.target.value)}
              placeholder="留空则列出全部玩家"
            />
          </label>
          <button className="btn primary" type="submit">
            查询
          </button>
        </form>
      </section>

      <section className="card panel">
        <h3>玩家列表</h3>
        <DataTable
          rows={list.data?.items || []}
          loading={list.loading}
          error={list.error}
          onRetry={list.reload}
          onRowClick={(row) => navigate(`/players/${encodeURIComponent(String(row.steam_id))}`)}
          columns={[
            { key: "steam_id", title: "SteamID", render: (r) => String(r.steam_id) },
            { key: "first_seen", title: "首次游玩", render: (r) => formatDateTime(r.first_seen) },
            { key: "last_seen", title: "最近游玩", render: (r) => formatDateTime(r.last_seen) },
            { key: "first_version", title: "首次版本", render: (r) => r.first_version || "—" },
            { key: "last_version", title: "当前版本", render: (r) => r.last_version || "—" },
          ]}
        />
        {list.data ? (
          <Pager
            page={list.data.page}
            pageSize={list.data.page_size}
            total={list.data.total}
            onPage={setPage}
          />
        ) : null}
      </section>
    </>
  );
}
