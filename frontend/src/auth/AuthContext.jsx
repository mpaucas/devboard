import { createContext, useContext, useEffect, useState } from "react";
import { authApi } from "../api/client";
import { tokenStorage } from "./tokenStorage";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => tokenStorage.getUser());
  const [isBootstrapping, setIsBootstrapping] = useState(
    Boolean(tokenStorage.getAccess()),
  );

  useEffect(() => {
    let active = true;

    async function bootstrap() {
      if (!tokenStorage.getAccess()) {
        setIsBootstrapping(false);
        return;
      }

      try {
        const me = await authApi.me();
        if (active) setUser(me);
      } catch {
        tokenStorage.clear();
        if (active) setUser(null);
      } finally {
        if (active) setIsBootstrapping(false);
      }
    }

    bootstrap();

    const onUnauthorized = () => setUser(null);
    window.addEventListener("devboard:unauthorized", onUnauthorized);

    return () => {
      active = false;
      window.removeEventListener("devboard:unauthorized", onUnauthorized);
    };
  }, []);

  async function login(email, password) {
    const auth = await authApi.login({ email, password });
    tokenStorage.save(auth);
    setUser(auth.user);
    return auth;
  }

  async function register(email, displayName, password) {
    const auth = await authApi.register({ email, displayName, password });
    tokenStorage.save(auth);
    setUser(auth.user);
    return auth;
  }

  async function logout() {
    const refreshToken = tokenStorage.getRefresh();
    tokenStorage.clear();
    setUser(null);

    if (refreshToken) {
      try {
        await authApi.logout(refreshToken);
      } catch {
        // The session is already closed locally.
      }
    }
  }

  const value = {
    user,
    isAuthenticated: Boolean(user),
    isBootstrapping,
    login,
    register,
    logout,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider");
  }

  return context;
}
