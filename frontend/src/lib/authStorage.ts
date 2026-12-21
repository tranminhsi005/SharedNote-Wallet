import type { AuthResponse } from './types';

const KEY = 'sharednote.auth';

export const authStorage = {
  get: (): AuthResponse | null => {
    try {
      return JSON.parse(localStorage.getItem(KEY) || 'null');
    } catch {
      return null;
    }
  },
  set: (value: AuthResponse) => localStorage.setItem(KEY, JSON.stringify(value)),
  clear: () => localStorage.removeItem(KEY),
};
