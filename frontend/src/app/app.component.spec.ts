import { WritableSignal, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { Router, provideRouter } from '@angular/router';
import { AppComponent } from './app.component';
import { AuthUser } from './core/auth/auth.models';
import { AuthService } from './core/auth/auth.service';

describe('AppComponent', () => {
  let userSignal: WritableSignal<AuthUser | null>;
  let authServiceSpy: jasmine.SpyObj<AuthService>;

  function setup(): ComponentFixture<AppComponent> {
    userSignal = signal<AuthUser | null>(null);
    authServiceSpy = jasmine.createSpyObj('AuthService', ['logout'], {
      user: userSignal.asReadonly(),
      isAuthenticated: () => userSignal() !== null,
    });

    TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter([]),
        provideNoopAnimations(),
        { provide: AuthService, useValue: authServiceSpy },
      ],
    });

    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('does not show the user email or logout button when unauthenticated', () => {
    const fixture = setup();

    const email: HTMLElement | null = fixture.nativeElement.querySelector('.app-toolbar__email');
    expect(email).toBeNull();
  });

  it('shows the user email when authenticated', () => {
    const fixture = setup();
    userSignal.set({ email: 'admin@fundo.com' });
    fixture.detectChanges();

    const email: HTMLElement | null = fixture.nativeElement.querySelector('.app-toolbar__email');
    expect(email?.textContent?.trim()).toBe('admin@fundo.com');
  });

  it('logout calls AuthService.logout and navigates to /login', () => {
    const fixture = setup();
    userSignal.set({ email: 'admin@fundo.com' });
    fixture.detectChanges();
    const router = TestBed.inject(Router);
    spyOn(router, 'navigateByUrl').and.resolveTo(true);

    fixture.componentInstance.logout();

    expect(authServiceSpy.logout).toHaveBeenCalled();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
  });
});
