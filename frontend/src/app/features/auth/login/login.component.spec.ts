import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  let authServiceSpy: jasmine.SpyObj<AuthService>;
  let router: Router;

  function setup(routeStub?: Partial<ActivatedRoute>): ComponentFixture<LoginComponent> {
    authServiceSpy = jasmine.createSpyObj('AuthService', ['login']);

    TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: AuthService, useValue: authServiceSpy },
        ...(routeStub ? [{ provide: ActivatedRoute, useValue: routeStub }] : []),
      ],
    });

    router = TestBed.inject(Router);
    spyOn(router, 'navigateByUrl').and.resolveTo(true);

    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => TestBed.resetTestingModule());

  it('does not call AuthService.login when the form is invalid', () => {
    const fixture = setup();

    fixture.componentInstance.submit();

    expect(authServiceSpy.login).not.toHaveBeenCalled();
  });

  it('logs in and navigates to /loans on success by default', () => {
    const fixture = setup();
    authServiceSpy.login.and.returnValue(of(undefined));
    fixture.componentInstance.form.setValue({ email: 'admin@fundo.com', password: 'secret' });

    fixture.componentInstance.submit();

    expect(authServiceSpy.login).toHaveBeenCalledWith({
      email: 'admin@fundo.com',
      password: 'secret',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/loans');
  });

  it('navigates to the returnUrl query param when present', () => {
    const fixture = setup({
      snapshot: { queryParamMap: convertToParamMap({ returnUrl: '/loans?status=paid' }) },
    } as Partial<ActivatedRoute>);
    authServiceSpy.login.and.returnValue(of(undefined));
    fixture.componentInstance.form.setValue({ email: 'admin@fundo.com', password: 'secret' });

    fixture.componentInstance.submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/loans?status=paid');
  });

  it('shows the error message and re-enables the form on failure', () => {
    const fixture = setup();
    authServiceSpy.login.and.returnValue(
      throwError(() => ({ message: 'Invalid credentials.' }) as AppHttpError),
    );
    fixture.componentInstance.form.setValue({ email: 'admin@fundo.com', password: 'wrong' });

    fixture.componentInstance.submit();

    expect(fixture.componentInstance.errorMessage()).toBe('Invalid credentials.');
    expect(fixture.componentInstance.isSubmitting()).toBeFalse();
  });
});
