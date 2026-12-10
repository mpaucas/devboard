import { Link, NavLink, Outlet, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext";

export function Layout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    await logout();
    navigate("/login");
  }

  return (
    <div className="app-shell">
      <header className="topbar">
        <Link className="brand" to="/">
          <span className="brand-mark">DB</span>
          <span>DevBoard</span>
        </Link>

        <nav className="topnav">
          {user ? (
            <>
              <NavLink to="/" end>
                Tablero
              </NavLink>
              <span className="user-chip">{user.displayName}</span>
              <button className="btn btn-ghost btn-sm" type="button" onClick={handleLogout}>
                Salir
              </button>
            </>
          ) : (
            <>
              <NavLink to="/login">Entrar</NavLink>
              <NavLink className="btn btn-primary btn-sm" to="/register">
                Crear cuenta
              </NavLink>
            </>
          )}
        </nav>
      </header>

      <main className="main">
        <Outlet />
      </main>

      <footer className="footer">
        DevBoard · React 19 + ASP.NET Core 10 + PostgreSQL
      </footer>
    </div>
  );
}
