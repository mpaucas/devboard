import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { TaskCard } from "../components/TaskCard";

const task = {
  id: "11111111-1111-1111-1111-111111111111",
  title: "Escribir tests",
  description: "Cubrir el flujo principal",
  status: "Todo",
  priority: "High",
  dueDate: null,
  createdAtUtc: "2026-12-01T10:00:00Z",
  updatedAtUtc: "2026-12-01T10:00:00Z",
  completedAtUtc: null,
};

describe("TaskCard", () => {
  it("renders the task information and triggers the status change", async () => {
    const user = userEvent.setup();
    const onStatusChange = vi.fn();

    render(
      <TaskCard
        task={task}
        onStatusChange={onStatusChange}
        onEdit={() => {}}
        onDelete={() => {}}
      />,
    );

    expect(screen.getByText("Escribir tests")).toBeInTheDocument();
    expect(screen.getByText("Cubrir el flujo principal")).toBeInTheDocument();
    expect(screen.getByText("Alta")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Empezar" }));

    expect(onStatusChange).toHaveBeenCalledWith(task.id, "InProgress");
  });
});
