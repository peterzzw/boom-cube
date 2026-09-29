type Props = {
  label: string;
  value?: string;
  loading?: boolean;
};

export default function StatCard({ label, value, loading }: Props) {
  return (
    <div className="card stat-card">
      <div className="label">{label}</div>
      {loading || value == null ? <div className="skeleton" /> : <div className="value">{value}</div>}
    </div>
  );
}
