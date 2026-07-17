import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { fakeJwt, futureExpirySeconds } from '../../testing/fake-jwt';
import { authInterceptor } from './auth.interceptor';

const SESSION_KEY = 'fundo.auth.session';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('adds the Authorization header when a valid token exists', () => {
    const token = fakeJwt({ exp: futureExpirySeconds() });
    sessionStorage.setItem(SESSION_KEY, JSON.stringify({ accessToken: token, email: 'a@b.com' }));

    httpClient.get('/loans').subscribe();

    const req = httpMock.expectOne('/loans');
    expect(req.request.headers.get('Authorization')).toBe(`Bearer ${token}`);
    req.flush({});
  });

  it('does not add the Authorization header to the login request', () => {
    const token = fakeJwt({ exp: futureExpirySeconds() });
    sessionStorage.setItem(SESSION_KEY, JSON.stringify({ accessToken: token, email: 'a@b.com' }));

    httpClient.post('/auth/login', {}).subscribe();

    const req = httpMock.expectOne('/auth/login');
    expect(req.request.headers.has('Authorization')).toBeFalse();
    req.flush({});
  });

  it('does not add the header when there is no stored token', () => {
    httpClient.get('/loans').subscribe();

    const req = httpMock.expectOne('/loans');
    expect(req.request.headers.has('Authorization')).toBeFalse();
    req.flush({});
  });
});
