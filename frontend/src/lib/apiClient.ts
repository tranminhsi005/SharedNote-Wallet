import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { authStorage } from './authStorage';
import type { ApiResponse, AuthResponse } from './types';

const client = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'https://localhost:7264/api',
  headers: { 'Content-Type': 'application/json' },
});

let refreshPromise: Promise<AuthResponse> | null = null;

client.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const auth = authStorage.get();
  if (auth?.accessToken) {
    config.headers.Authorization = `Bearer ${auth.accessToken}`;
  }
  return config;
});

client.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as InternalAxiosRequestConfig & { _retry?: boolean };
    if (
      error.response?.status !== 401 ||
      original?._retry ||
      !authStorage.get()?.refreshToken ||
      original?.url?.includes('/auth/refresh')
    ) {
      throw error;
    }

    original._retry = true;
    // Share one refresh request across concurrent 401s so tokens are not rotated twice.
    refreshPromise ??= client
      .post<ApiResponse<AuthResponse>>('/auth/refresh', {
        refreshToken: authStorage.get()!.refreshToken,
      })
      .then((response) => {
        authStorage.set(response.data.data);
        return response.data.data;
      })
      .finally(() => {
        refreshPromise = null;
      });

    try {
      const auth = await refreshPromise;
      original.headers.Authorization = `Bearer ${auth.accessToken}`;
      return client(original);
    } catch {
      authStorage.clear();
      throw error;
    }
  },
);

export const api = client;
