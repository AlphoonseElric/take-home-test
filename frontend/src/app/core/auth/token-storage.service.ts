import { Injectable } from '@angular/core';

export interface StoredSession {
  accessToken: string;
  email: string;
}

const STORAGE_KEY = 'fundo.auth.session';

/**
 * Session lives in sessionStorage, not localStorage: it's still readable by an XSS payload,
 * but it dies with the tab instead of persisting indefinitely across sessions. The properly
 * XSS-proof answer is an httpOnly cookie + refresh token, which needs backend support this
 * take-home didn't scope in - see frontend/README.md.
 */
@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  getSession(): StoredSession | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as StoredSession;
    } catch {
      return null;
    }
  }

  setSession(session: StoredSession): void {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  clear(): void {
    sessionStorage.removeItem(STORAGE_KEY);
  }
}
