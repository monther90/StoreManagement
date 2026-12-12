// Shared REST API helper for StoreManagement Frontend
// Automatically uses same origin when served by ASP.NET Core in Development,
// or falls back to http://localhost:5121 when opened via Live Server / Vite.
const API_BASE_URL =
  window.location.port === "5121" || window.location.port === "7063"
    ? window.location.origin
    : "http://localhost:5121";

const TOKEN_KEY = "store_management_token";
const USER_KEY = "store_management_user";

export function saveAuthSession(authResponse) {
  localStorage.setItem(TOKEN_KEY, authResponse.accessToken);
  localStorage.setItem(USER_KEY, JSON.stringify(authResponse.user));
}

export function getToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser() {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function clearAuthSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

export async function apiRequest(path, options = {}) {
  const token = getToken();
  const headers = {
    "Content-Type": "application/json",
    ...(options.headers || {}),
  };

  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers,
  });

  const text = await response.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { message: text };
    }
  }

  if (!response.ok) {
    const errorsList = Array.isArray(data?.errors)
      ? data.errors
      : data?.errors && typeof data.errors === "object"
        ? Object.values(data.errors).flat()
        : [];
    const message =
      errorsList.length > 0
        ? errorsList.join(" | ")
        : data?.message || data?.detail || data?.title || `HTTP ${response.status}`;
    const err = new Error(message);
    err.status = response.status;
    throw err;
  }

  return data;
}
