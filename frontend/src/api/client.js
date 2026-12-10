import { tokenStorage } from "../auth/tokenStorage";

const BASE_URL = import.meta.env.VITE_API_URL ?? "";

export class ApiError extends Error {
  constructor(message, status, details) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.details = details;
  }
}

let refreshPromise = null;

async function tryRefresh() {
  if (!refreshPromise) {
    refreshPromise = (async () => {
      const refreshToken = tokenStorage.getRefresh();
      if (!refreshToken) return false;

      const response = await fetch(`${BASE_URL}/api/auth/refresh`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ refreshToken }),
      });

      if (!response.ok) return false;

      const auth = await response.json();
      tokenStorage.save(auth);
      return true;
    })().finally(() => {
      refreshPromise = null;
    });
  }

  return refreshPromise;
}

async function readError(response) {
  try {
    const problem = await response.json();
    const fieldErrors = problem.errors
      ? Object.values(problem.errors).flat().join(" ")
      : null;

    return new ApiError(
      fieldErrors || problem.detail || problem.title || "Request failed",
      response.status,
      problem,
    );
  } catch {
    return new ApiError(`Request failed with status ${response.status}`, response.status);
  }
}

export async function request(path, { method = "GET", body, anonymous = false, retry = true } = {}) {
  const headers = {};

  if (body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  if (!anonymous) {
    const accessToken = tokenStorage.getAccess();
    if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  if (response.status === 401 && !anonymous && retry) {
    const refreshed = await tryRefresh();

    if (refreshed) {
      return request(path, { method, body, retry: false });
    }

    tokenStorage.clear();
    window.dispatchEvent(new Event("devboard:unauthorized"));
  }

  if (!response.ok) {
    throw await readError(response);
  }

  if (response.status === 204) return null;

  return response.json();
}

export const authApi = {
  register: (payload) => request("/api/auth/register", { method: "POST", body: payload, anonymous: true }),
  login: (payload) => request("/api/auth/login", { method: "POST", body: payload, anonymous: true }),
  me: () => request("/api/auth/me"),
  logout: (refreshToken) => request("/api/auth/logout", { method: "POST", body: { refreshToken } }),
};
