import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { request } from "../api/client";
import { TaskCard } from "../components/TaskCard";
import { TaskFormModal } from "../components/TaskFormModal";

const PAGE_SIZE = 9;

export function Board() {
  const queryClient = useQueryClient();
  const [search, setSearch] = useState("");
  const [filters, setFilters] = useState({ status: "", priority: "", q: "", page: 1 });
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingTask, setEditingTask] = useState(null);

  useEffect(() => {
    const timeout = setTimeout(() => {
      setFilters((current) =>
        current.q === search ? current : { ...current, q: search, page: 1 },
      );
    }, 350);

    return () => clearTimeout(timeout);
  }, [search]);

  const tasksQuery = useQuery({
    queryKey: ["tasks", filters],
    queryFn: () => {
      const params = new URLSearchParams();

      if (filters.status) params.set("status", filters.status);
      if (filters.priority) params.set("priority", filters.priority);
      if (filters.q) params.set("q", filters.q);
      params.set("page", String(filters.page));
      params.set("pageSize", String(PAGE_SIZE));

      return request(`/api/tasks?${params.toString()}`);
    },
  });

  function invalidateTasks() {
    return queryClient.invalidateQueries({ queryKey: ["tasks"] });
  }

  const createMutation = useMutation({
    mutationFn: (payload) => request("/api/tasks", { method: "POST", body: payload }),
    onSuccess: async () => {
      await invalidateTasks();
      closeForm();
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, payload }) =>
      request(`/api/tasks/${id}`, { method: "PUT", body: payload }),
    onSuccess: async () => {
      await invalidateTasks();
      closeForm();
    },
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status }) =>
      request(`/api/tasks/${id}/status`, { method: "PATCH", body: { status } }),
    onSuccess: invalidateTasks,
  });

  const deleteMutation = useMutation({
    mutationFn: (id) => request(`/api/tasks/${id}`, { method: "DELETE" }),
    onSuccess: invalidateTasks,
  });

  function openCreateForm() {
    setEditingTask(null);
    createMutation.reset();
    updateMutation.reset();
    setIsFormOpen(true);
  }

  function openEditForm(task) {
    setEditingTask(task);
    createMutation.reset();
    updateMutation.reset();
    setIsFormOpen(true);
  }

  function closeForm() {
    setIsFormOpen(false);
    setEditingTask(null);
  }

  function handleSubmit(payload) {
    if (editingTask) {
      updateMutation.mutate({ id: editingTask.id, payload });
    } else {
      createMutation.mutate(payload);
    }
  }

  function handleDelete(task) {
    if (window.confirm(`¿Eliminar "${task.title}"?`)) {
      deleteMutation.mutate(task.id);
    }
  }

  const page = tasksQuery.data ?? { items: [], total: 0, page: 1, pageSize: PAGE_SIZE };
  const totalPages = Math.max(1, Math.ceil(page.total / PAGE_SIZE));
  const formError = (editingTask ? updateMutation.error : createMutation.error)?.message;
  const actionError = statusMutation.error?.message || deleteMutation.error?.message;

  return (
    <section className="board">
      <header className="board-head">
        <div>
          <p className="eyebrow">Tu tablero</p>
          <h1>Tareas</h1>
          <p className="muted">
            {page.total} tarea{page.total === 1 ? "" : "s"} en total
          </p>
        </div>
        <button className="btn btn-primary" type="button" onClick={openCreateForm}>
          + Nueva tarea
        </button>
      </header>

      <div className="toolbar">
        <input
          className="search"
          type="search"
          placeholder="Buscar por título o descripción…"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />

        <select
          aria-label="Filtrar por estado"
          value={filters.status}
          onChange={(event) =>
            setFilters((current) => ({ ...current, status: event.target.value, page: 1 }))
          }
        >
          <option value="">Todos los estados</option>
          <option value="Todo">Pendientes</option>
          <option value="InProgress">En curso</option>
          <option value="Done">Hechas</option>
        </select>

        <select
          aria-label="Filtrar por prioridad"
          value={filters.priority}
          onChange={(event) =>
            setFilters((current) => ({ ...current, priority: event.target.value, page: 1 }))
          }
        >
          <option value="">Todas las prioridades</option>
          <option value="High">Alta</option>
          <option value="Medium">Media</option>
          <option value="Low">Baja</option>
        </select>
      </div>

      {actionError && <div className="alert">{actionError}</div>}

      {tasksQuery.isLoading && <div className="page-state">Cargando tareas…</div>}

      {tasksQuery.isError && (
        <div className="alert">
          No se pudieron cargar las tareas: {tasksQuery.error.message}
        </div>
      )}

      {!tasksQuery.isLoading && !tasksQuery.isError && page.items.length === 0 && (
        <div className="empty">
          <h2>No hay tareas con estos filtros</h2>
          <p className="muted">Crea tu primera tarea o cambia los filtros.</p>
          <button className="btn btn-primary" type="button" onClick={openCreateForm}>
            Crear tarea
          </button>
        </div>
      )}

      <div className="task-grid">
        {page.items.map((task) => (
          <TaskCard
            key={task.id}
            task={task}
            isBusy={statusMutation.isPending || deleteMutation.isPending}
            onStatusChange={(id, status) => statusMutation.mutate({ id, status })}
            onEdit={openEditForm}
            onDelete={handleDelete}
          />
        ))}
      </div>

      {totalPages > 1 && (
        <div className="pagination">
          <button
            className="btn btn-ghost btn-sm"
            type="button"
            disabled={filters.page <= 1}
            onClick={() => setFilters((current) => ({ ...current, page: current.page - 1 }))}
          >
            Anterior
          </button>
          <span>
            Página {filters.page} de {totalPages}
          </span>
          <button
            className="btn btn-ghost btn-sm"
            type="button"
            disabled={filters.page >= totalPages}
            onClick={() => setFilters((current) => ({ ...current, page: current.page + 1 }))}
          >
            Siguiente
          </button>
        </div>
      )}

      {isFormOpen && (
        <TaskFormModal
          key={editingTask?.id ?? "new"}
          task={editingTask}
          isSaving={createMutation.isPending || updateMutation.isPending}
          error={formError}
          onClose={closeForm}
          onSubmit={handleSubmit}
        />
      )}
    </section>
  );
}
