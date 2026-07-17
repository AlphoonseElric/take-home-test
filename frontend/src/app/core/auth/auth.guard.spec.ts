import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
  let authServiceSpy: jasmine.SpyObj<AuthService>;

  beforeEach(() => {
    authServiceSpy = jasmine.createSpyObj('AuthService', ['token']);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: authServiceSpy }],
    });
  });

  it('allows navigation when a valid token exists', () => {
    authServiceSpy.token.and.returnValue('a-token');

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/loans' } as RouterStateSnapshot),
    );

    expect(result).toBeTrue();
  });

  it('redirects to /login with a returnUrl when there is no token', () => {
    authServiceSpy.token.and.returnValue(null);

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/loans' } as RouterStateSnapshot),
    ) as UrlTree;

    const router = TestBed.inject(Router);
    expect(router.serializeUrl(result)).toContain('/login');
    expect(router.serializeUrl(result)).toContain('returnUrl');
  });
});
