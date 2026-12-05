import axios, { type InternalAxiosRequestConfig } from 'axios';
import { getAccessToken, setAccessToken } from './tokenStore';

type RetryableRequestConfig = InternalAxiosRequestConfig & { _retry?: boolean };
type RefreshApiResponse = {
  token?: string;
  Token?: string;
  email?: string;
  Email?: string;
  userId?: string;
  UserId?: string;
};

export type RefreshedSession = { token: string; email: string | null; userId: string | null };

let refreshInFlight: Promise<RefreshedSession> | null = null;

export const getApiErrorMessage = (error: any): string => {
  const data = error?.response?.data;

  if (typeof data === 'string' && data.trim()) {
    return data.trim();
  }

  if (data && typeof data === 'object') {
    if (typeof data.message === 'string' && data.message.trim()) {
      return data.message.trim();
    }

    if (typeof data.title === 'string' && data.title.trim()) {
      return data.title.trim();
    }

    const errors = data.errors;
    if (errors && typeof errors === 'object') {
      const flattened = Object.values(errors)
        .flatMap((entry) => Array.isArray(entry) ? entry : [entry])
        .filter((entry): entry is string => typeof entry === 'string' && entry.trim().length > 0);

      if (flattened.length > 0) {
        return flattened.join(' ');
      }
    }
  }

  return error?.message ?? 'The request could not be completed. Please try again.';
};

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:56082/api/v1.0',
  timeout: 10000,
  withCredentials: true
});

// One shared refresh request: the refresh token rotates on every use, so two parallel
// calls would look like token reuse and revoke the whole session.
export const refreshSession = (): Promise<RefreshedSession> => {
  refreshInFlight ??= axios.post<RefreshApiResponse>(
    `${apiClient.defaults.baseURL}/Auth/refresh`,
    undefined,
    { withCredentials: true, timeout: apiClient.defaults.timeout }
  ).then((response) => {
    const token = response.data.token ?? response.data.Token;
    if (!token) {
      throw new Error('Refresh response did not include an access token.');
    }
    setAccessToken(token);
    return {
      token,
      email: response.data.email ?? response.data.Email ?? null,
      userId: response.data.userId ?? response.data.UserId ?? null
    };
  }).finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
};

apiClient.interceptors.request.use((config) => {
  const token = getAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const request = error.config as RetryableRequestConfig | undefined;
    const requestUrl = request?.url?.toLowerCase() ?? '';
    const isAuthRequest = requestUrl.includes('/auth/login') ||
      requestUrl.includes('/auth/register') ||
      requestUrl.includes('/auth/refresh') ||
      requestUrl.includes('/auth/logout') ||
      requestUrl.includes('/auth/forgot-password') ||
      requestUrl.includes('/auth/reset-password') ||
      requestUrl.includes('/auth/verify-email') ||
      requestUrl.includes('/auth/resend-verification');

    if (error.response?.status === 401 && request && !request._retry && !isAuthRequest) {
      request._retry = true;
      try {
        const { token } = await refreshSession();
        request.headers.Authorization = `Bearer ${token}`;
        return apiClient(request);
      } catch (refreshError) {
        setAccessToken(null);
        if (window.location.pathname !== '/login') {
          window.location.assign('/login');
        }
        return Promise.reject(refreshError);
      }
    } else if (error.response?.status === 401) {
      setAccessToken(null);
      if (window.location.pathname !== '/login') {
        window.location.assign('/login');
      }
    }

    if (error && typeof error === 'object' && !error.message) {
      error.message = getApiErrorMessage(error);
    }

    return Promise.reject(error);
  }
);
