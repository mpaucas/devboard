import { render, screen } from "@testing-library/react";
import { StatusBadge } from "../components/StatusBadge";

describe("StatusBadge", () => {
  it("shows the Spanish label for each status", () => {
    const { rerender } = render(<StatusBadge status="Todo" />);
    expect(screen.getByText("Pendiente")).toBeInTheDocument();

    rerender(<StatusBadge status="InProgress" />);
    expect(screen.getByText("En curso")).toBeInTheDocument();

    rerender(<StatusBadge status="Done" />);
    expect(screen.getByText("Hecha")).toBeInTheDocument();
  });
});
