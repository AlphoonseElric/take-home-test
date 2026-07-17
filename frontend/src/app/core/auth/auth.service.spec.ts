import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { fakeJwt, futureExpirySeconds, pastExpirySeconds } from '../../testing/fake-jwt';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

const SESSION_KEY = 'fundo.auth.session';

describe('AuthService', () => {
  let httpMock: HttpTestingController;
  const baseUrl = `${environment.apiUrl}/auth`;

  function createService(): AuthService {
    return TestBed.inject(AuthService);
  }

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('starts unauthenticated when there is no stored session', () => {
    const service = createService();

    expect(service.isAuthenticated()).toBeFalse();
    expect(service.token()).toBeNull();
  });

  it('rehydrates the user from a valid stored session', () => {
    const token = fakeJwt({ exp: futureExpirySeconds() });
    sessionStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: token, email: 'admin@fundo.com' }),
    );

    const service = createService();

    expect(service.isAuthenticated()).toBeTrue();
    expect(service.user()?.email).toBe('admin@fundo.com');
  });

  it('does not rehydrate, and clears storage, when the stored token is expired', () => {
    const token = fakeJwt({ exp: pastExpirySeconds() });
    sessionStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: token, email: 'admin@fundo.com' }),
    );

    const service = createService();

    expect(service.isAuthenticated()).toBeFalse();
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull();
  });

  it('login stores the session and marks the user authenticated', () => {
    const service = createService();
    const token = fakeJwt({ exp: futureExpirySeconds() });

    service.login({ email: 'admin@fundo.com', password: 'secret' }).subscribe();
    httpMock.expectOne(`${baseUrl}/login`).flush({
      code: 'OK',
      message: 'OK',
      data: {
        accessToken: token,
        expiresAtUtc: new Date().toISOString(),
        email: 'admin@fundo.com',
      },
    });

    expect(service.isAuthenticated()).toBeTrue();
    expect(service.token()).toBe(token);
  });

  it('logout clears the session and the signal', () => {
    const service = createService();
    const token = fakeJwt({ exp: futureExpirySeconds() });
    service.login({ email: 'admin@fundo.com', password: 'secret' }).subscribe();
    httpMock.expectOne(`${baseUrl}/login`).flush({
      code: 'OK',
      message: 'OK',
      data: {
        accessToken: token,
        expiresAtUtc: new Date().toISOString(),
        email: 'admin@fundo.com',
      },
    });

    service.logout();

    expect(service.isAuthenticated()).toBeFalse();
    expect(service.token()).toBeNull();
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull();
  });
});
