import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { AuthResponse, AuthUser, LoginRequest } from './auth.models';
import { isJwtExpired } from './jwt.util';
import { TokenStorageService } from './token-storage.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly tokenStorage = inject(TokenStorageService);
  private readonly baseUrl = `${environment.apiUrl}/auth`;

  private readonly _user = signal<AuthUser | null>(this.restoreUser());
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null);

  login(credentials: LoginRequest): Observable<void> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.baseUrl}/login`, credentials).pipe(
      tap((response) => {
        const data = response.data!;
        this.tokenStorage.setSession({ accessToken: data.accessToken, email: data.email });
        this._user.set({ email: data.email });
      }),
      map(() => void 0),
    );
  }

  logout(): void {
    this.tokenStorage.clear();
    this._user.set(null);
  }

  /** Returns a still-valid token, or null (and clears a stale one) if it has expired. */
  token(): string | null {
    const session = this.tokenStorage.getSession();
    if (!session || isJwtExpired(session.accessToken)) {
      if (session) {
        this.logout();
      }
      return null;
    }
    return session.accessToken;
  }

  private restoreUser(): AuthUser | null {
    const session = this.tokenStorage.getSession();
    if (!session || isJwtExpired(session.accessToken)) {
      this.tokenStorage.clear();
      return null;
    }
    return { email: session.email };
  }
}
