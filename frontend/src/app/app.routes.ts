import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'loans',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/loans/loan-list/loan-list.component').then((m) => m.LoanListComponent),
  },
  { path: '', pathMatch: 'full', redirectTo: 'loans' },
  { path: '**', redirectTo: 'loans' },
];
