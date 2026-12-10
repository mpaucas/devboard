const LABELS = {
  Todo: "Pendiente",
  InProgress: "En curso",
  Done: "Hecha",
};

const CLASSES = {
  Todo: "status-todo",
  InProgress: "status-progress",
  Done: "status-done",
};

export function StatusBadge({ status }) {
  return (
    <span className={`badge ${CLASSES[status] ?? "status-todo"}`}>
      {LABELS[status] ?? status}
    </span>
  );
}
