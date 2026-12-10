import { useState } from "react";

const EMPTY_FORM = {
  title: "",
  description: "",
  priority: "Medium",
  dueDate: "",
};

export function TaskFormModal({ task, isSaving, error, onClose, onSubmit }) {
  const [form, setForm] = useState(() =>
    task
      ? {
          title: task.title,
          description: task.description ?? "",
          priority: task.priority,
          dueDate: task.dueDate ?? "",
        }
      : EMPTY_FORM,
  );
  const [validationError, setValidationError] = useState("");

  function update(field, value) {
    setForm((current) => ({ ...current, [field]: value }));
  }

  function handleSubmit(event) {
    event.preventDefault();

    if (!form.title.trim()) {
      setValidationError("El título es obligatorio.");
      return;
    }

    setValidationError("");
    onSubmit({
      title: form.title.trim(),
      description: form.description.trim() || null,
      priority: form.priority,
      dueDate: form.dueDate || null,
    });
  }

  return (
    <div className="modal-backdrop" role="presentation" onClick={onClose}>
      <div
        className="modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="task-form-title"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="modal-header">
          <h2 id="task-form-title">{task ? "Editar tarea" : "Nueva tarea"}</h2>
          <button className="btn btn-ghost btn-sm" type="button" onClick={onClose}>
            Cerrar
          </button>
        </div>

        <form onSubmit={handleSubmit} className="form">
          <label>
            Título
            <input
              autoFocus
              maxLength={200}
              value={form.title}
              onChange={(event) => update("title", event.target.value)}
              placeholder="¿Qué hay que hacer?"
            />
          </label>

          <label>
            Descripción
            <textarea
              rows={3}
              maxLength={2000}
              value={form.description}
              onChange={(event) => update("description", event.target.value)}
              placeholder="Detalles opcionales"
            />
          </label>

          <div className="form-row">
            <label>
              Prioridad
              <select
                value={form.priority}
                onChange={(event) => update("priority", event.target.value)}
              >
                <option value="Low">Baja</option>
                <option value="Medium">Media</option>
                <option value="High">Alta</option>
              </select>
            </label>

            <label>
              Fecha límite
              <input
                type="date"
                value={form.dueDate}
                onChange={(event) => update("dueDate", event.target.value)}
              />
            </label>
          </div>

          {(validationError || error) && (
            <p className="form-error">{validationError || error}</p>
          )}

          <div className="modal-actions">
            <button className="btn btn-ghost" type="button" onClick={onClose}>
              Cancelar
            </button>
            <button className="btn btn-primary" type="submit" disabled={isSaving}>
              {isSaving ? "Guardando…" : task ? "Guardar cambios" : "Crear tarea"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

