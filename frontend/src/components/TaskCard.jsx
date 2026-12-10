import { StatusBadge } from "./StatusBadge";

const PRIORITY_LABELS = {
  Low: "Baja",
  Medium: "Media",
  High: "Alta",
};

const NEXT_STATUS = {
  Todo: "InProgress",
  InProgress: "Done",
  Done: "Todo",
};

const NEXT_LABEL = {
  Todo: "Empezar",
  InProgress: "Terminar",
  Done: "Reabrir",
};

function formatDate(value) {
  if (!value) return null;

  return new Intl.DateTimeFormat("es", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  }).format(new Date(value));
}

export function TaskCard({ task, onStatusChange, onEdit, onDelete, isBusy }) {
  const nextStatus = NEXT_STATUS[task.status];

  return (
    <article className={`task-card priority-${task.priority.toLowerCase()}`}>
      <div className="task-card-header">
        <StatusBadge status={task.status} />
        <span className={`priority priority-${task.priority.toLowerCase()}`}>
          {PRIORITY_LABELS[task.priority] ?? task.priority}
        </span>
      </div>

      <h3>{task.title}</h3>

      {task.description && <p>{task.description}</p>}

      <div className="task-meta">
        <span>Creada {formatDate(task.createdAtUtc)}</span>
        {task.dueDate && <span>Vence {formatDate(task.dueDate)}</span>}
      </div>

      <div className="task-actions">
        <button
          className="btn btn-primary btn-sm"
          type="button"
          disabled={isBusy}
          onClick={() => onStatusChange(task.id, nextStatus)}
        >
          {NEXT_LABEL[task.status]}
        </button>
        <button className="btn btn-ghost btn-sm" type="button" onClick={() => onEdit(task)}>
          Editar
        </button>
        <button
          className="btn btn-danger btn-sm"
          type="button"
          disabled={isBusy}
          onClick={() => onDelete(task)}
        >
          Eliminar
        </button>
      </div>
    </article>
  );
}
