import type { AuthResponse } from './types';
const KEY = 'sharednote.auth';
export const authStorage = { get: (): AuthResponse | null => { try { return JSON.parse(localStorage.getItem(KEY) || 'null'); } catch { return null; } }, set: (v: AuthResponse) => localStorage.setItem(KEY, JSON.stringify(v)), clear: () => localStorage.removeItem(KEY) };
