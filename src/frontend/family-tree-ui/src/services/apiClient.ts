import axios, { type InternalAxiosRequestConfig } from 'axios';

type RetryableRequestConfig = InternalAxiosRequestConfig & { _retry?: boolean };
type RefreshApiResponse = { token?: string; Token?: string };

let refreshInFlight: Promise<string> | null = null;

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

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('family-tree-token');
  if (token && token !== 'undefined' && token !== 'null') {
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
      requestUrl.includes('/auth/logout');

    if (error.response?.status === 401 && request && !request._retry && !isAuthRequest) {
      request._retry = true;
      try {
        refreshInFlight ??= axios.post<RefreshApiResponse>(
          `${apiClient.defaults.baseURL}/Auth/refresh`,
          undefined,
          { withCredentials: true, timeout: apiClient.defaults.timeout }
        ).then((response) => {
          const token = response.data.token ?? response.data.Token;
          if (!token) {
            throw new Error('Refresh response did not include an access token.');
          }
          localStorage.setItem('family-tree-token', token);
          return token;
        }).finally(() => {
          refreshInFlight = null;
        });

        const token = await refreshInFlight;
        request.headers.Authorization = `Bearer ${token}`;
        return apiClient(request);
      } catch (refreshError) {
        localStorage.removeItem('family-tree-token');
        localStorage.removeItem('family-tree-email');
        localStorage.removeItem('family-tree-user-id');
        if (window.location.pathname !== '/login') {
          window.location.assign('/login');
        }
        return Promise.reject(refreshError);
      }
    } else if (error.response?.status === 401) {
      localStorage.removeItem('family-tree-token');
      localStorage.removeItem('family-tree-email');
      localStorage.removeItem('family-tree-user-id');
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
