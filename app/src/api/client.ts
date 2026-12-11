import axios, { type AxiosError, type AxiosInstance, type AxiosRequestConfig } from 'axios';

export const TOKEN_KEY = 'dentallab.token';
export const REFRESH_TOKEN_KEY = 'dentallab.refreshToken';
export const USER_KEY = 'dentallab.user';
export const UNAUTHORIZED_EVENT = 'dentallab:unauthorized';

const BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5001/api';

/** SignalR hub endpoint. It lives beside the API, not under the `/api` prefix. */
export const HUB_URL =
  import.meta.env.VITE_HUB_URL ||
  `${BASE_URL.replace(/\/api\/?$/i, '')}/hubs/notifications`;

export class ApiError extends Error {
  readonly status?: number;

  constructor(message: string, status?: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

/** Extract a human-readable message from ASP.NET Core error/problem responses. */
export function getErrorMessage(error: unknown): string {
  const axiosError = error as AxiosError<Record<string, unknown>> | undefined;
  const data = axiosError?.response?.data;

  if (data && typeof data === 'object') {
    const direct = data['message'] ?? data['error'];
    if (typeof direct === 'string' && direct.trim()) return direct;

    const errors = data['errors'];
    if (errors && typeof errors === 'object') {
      const messages = Object.values(errors as Record<string, unknown>)
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .filter((value): value is string => typeof value === 'string');
      if (messages.length) return messages.join('\n');
    }

    // ASP.NET Core ProblemDetails keeps the actionable text in `detail`;
    // `title` is only the HTTP status label (e.g. "Unauthorized").
    const detail = data['detail'];
    if (typeof detail === 'string' && detail.trim()) return detail;

    const title = data['title'];
    if (typeof title === 'string' && title.trim()) return title;
  }

  if (error instanceof Error && error.message) return error.message;
  return 'Unexpected error. Please try again.';
}

// Note: do not set a global Content-Type here. Axios already sends JSON for
// object payloads, and a global JSON header makes FormData uploads (case
// attachments, lab logo) get serialized to JSON instead of multipart.
const api: AxiosInstance = axios.create({
  baseURL: BASE_URL,
  timeout: 30000,
});

// A bare client for the refresh call so a failing refresh never re-enters the
// response interceptor and creates a loop.
const refreshClient = axios.create({
  baseURL: BASE_URL,
  timeout: 30000,
});

let refreshPromise: Promise<string | null> | null = null;

function clearSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(REFRESH_TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

function isAuthEndpoint(url?: string) {
  return Boolean(url && /\/Auth\/(login|refresh|logout)/i.test(url));
}

async function refreshAccessToken(): Promise<string | null> {
  const stored = localStorage.getItem(REFRESH_TOKEN_KEY);
  if (!stored) return null;

  try {
    const response = await refreshClient.post('/Auth/refresh', { refreshToken: stored });
    const payload = response.data as {
      token: string;
      refreshToken: string;
      user: unknown;
    };
    if (!payload?.token) return null;

    localStorage.setItem(TOKEN_KEY, payload.token);
    localStorage.setItem(REFRESH_TOKEN_KEY, payload.refreshToken);
    if (payload.user) localStorage.setItem(USER_KEY, JSON.stringify(payload.user));
    return payload.token;
  } catch {
    return null;
  }
}

api.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<Record<string, unknown>>) => {
    const status = error.response?.status;
    const original = error.config as (AxiosRequestConfig & { __retried?: boolean }) | undefined;

    // 401: try a single-flight refresh, then replay the original request once.
    if (status === 401 && original && !original.__retried && !isAuthEndpoint(original.url)) {
      original.__retried = true;

      refreshPromise ??= refreshAccessToken().finally(() => {
        refreshPromise = null;
      });
      const token = await refreshPromise;

      if (token) {
        original.headers = { ...(original.headers ?? {}), Authorization: `Bearer ${token}` };
        return api.request(original);
      }

      clearSession();
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
    } else if (status === 401 && !isAuthEndpoint(original?.url)) {
      clearSession();
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
    }

    return Promise.reject(new ApiError(getErrorMessage(error), status));
  },
);

export default api;
