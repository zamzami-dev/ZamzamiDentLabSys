import axios, { type AxiosError, type AxiosInstance } from 'axios';

export const TOKEN_KEY = 'dentallab.token';
export const USER_KEY = 'dentallab.user';
export const UNAUTHORIZED_EVENT = 'dentallab:unauthorized';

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
    const direct = data['message'] ?? data['title'] ?? data['error'];
    if (typeof direct === 'string' && direct.trim()) return direct;

    const errors = data['errors'];
    if (errors && typeof errors === 'object') {
      const messages = Object.values(errors as Record<string, unknown>)
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .filter((value): value is string => typeof value === 'string');
      if (messages.length) return messages.join('\n');
    }
  }

  if (error instanceof Error && error.message) return error.message;
  return 'Unexpected error. Please try again.';
}

const api: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5001/api',
  headers: { 'Content-Type': 'application/json' },
  timeout: 30000,
});

api.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error: AxiosError<Record<string, unknown>>) => {
    const status = error.response?.status;

    // Refresh is not supported by this API version (501 stub), so a 401 always
    // means the session is no longer valid. Clear it and let AuthContext redirect.
    if (status === 401) {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
    }

    return Promise.reject(new ApiError(getErrorMessage(error), status));
  },
);

export default api;
