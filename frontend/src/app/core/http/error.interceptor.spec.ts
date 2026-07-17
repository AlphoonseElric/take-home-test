import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { AppHttpError } from './app-http-error.model';
import { errorInterceptor } from './error.interceptor';

describe('errorInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;
  let authServiceSpy: jasmine.SpyObj<AuthService>;
  let router: Router;

  beforeEach(() => {
    authServiceSpy = jasmine.createSpyObj('AuthService', ['logout']);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: AuthService, useValue: authServiceSpy },
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
  });

  afterEach(() => httpMock.verify());

  it('logs out and redirects to /login on a 401 from a protected endpoint', () => {
    httpClient.get('/loans').subscribe({ error: () => undefined });

    httpMock
      .expectOne('/loans')
      .flush(
        { code: 'AUTHENTICATION_FAILED', message: 'Unauthorized', data: null },
        { status: 401, statusText: 'Unauthorized' },
      );

    expect(authServiceSpy.logout).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], jasmine.any(Object));
  });

  it('does not log out on a 401 from the login endpoint itself', () => {
    httpClient.post('/auth/login', {}).subscribe({ error: () => undefined });

    httpMock
      .expectOne('/auth/login')
      .flush(
        { code: 'AUTHENTICATION_FAILED', message: 'Invalid credentials', data: null },
        { status: 401, statusText: 'Unauthorized' },
      );

    expect(authServiceSpy.logout).not.toHaveBeenCalled();
  });

  it('normalizes an ApiResponse error body into a message and field errors', () => {
    let captured: AppHttpError | undefined;
    httpClient.post('/loans', {}).subscribe({ error: (e: AppHttpError) => (captured = e) });

    httpMock.expectOne('/loans').flush(
      {
        code: 'VALIDATION_ERROR',
        message: 'Amount must be greater than zero.',
        data: null,
        errors: { Amount: ['Amount must be greater than zero.'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(captured?.message).toBe('Amount must be greater than zero.');
    expect(captured?.fieldErrors).toEqual({ Amount: ['Amount must be greater than zero.'] });
  });

  it('surfaces the correlationId from the error body', () => {
    let captured: AppHttpError | undefined;
    httpClient.post('/loans', {}).subscribe({ error: (e: AppHttpError) => (captured = e) });

    httpMock
      .expectOne('/loans')
      .flush(
        { code: 'VALIDATION_ERROR', message: 'Bad input', data: null, correlationId: 'abc-123' },
        { status: 400, statusText: 'Bad Request' },
      );

    expect(captured?.correlationId).toBe('abc-123');
  });

  it('reports a friendly message for a network failure', () => {
    let captured: AppHttpError | undefined;
    httpClient.get('/loans').subscribe({ error: (e: AppHttpError) => (captured = e) });

    httpMock
      .expectOne('/loans')
      .error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

    expect(captured?.message).toContain('Cannot reach the server');
  });
});
