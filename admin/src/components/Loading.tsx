type Props = {
  title?: string;
  message?: string;
  onRetry?: () => void;
};

export default function Loading({ title = "正在加载..." }: Props) {
  return (
    <div className="state">
      <strong>{title}</strong>
    </div>
  );
}

export function EmptyState({ text = "暂无数据" }: { text?: string }) {
  return (
    <div className="state">
      <strong>{text}</strong>
    </div>
  );
}

export function ErrorState({ message = "数据加载失败", onRetry }: Props) {
  return (
    <div className="state">
      <strong>数据加载失败</strong>
      <div>{message}</div>
      {onRetry ? (
        <div style={{ marginTop: 12 }}>
          <button className="btn primary" onClick={onRetry}>
            重新加载
          </button>
        </div>
      ) : null}
    </div>
  );
}
