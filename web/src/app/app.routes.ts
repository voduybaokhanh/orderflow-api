import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: 'login', title: 'Log in', loadComponent: () => import('./pages/login.component').then(m => m.LoginComponent) },
  { path: '**', redirectTo: '' },
];
