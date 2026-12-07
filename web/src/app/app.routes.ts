import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: '', title: 'Products', loadComponent: () => import('./pages/catalog.component').then(m => m.CatalogComponent) },
  { path: 'login', title: 'Log in', loadComponent: () => import('./pages/login.component').then(m => m.LoginComponent) },
  { path: 'cart', title: 'Cart', loadComponent: () => import('./pages/cart.component').then(m => m.CartComponent) },
  { path: '**', redirectTo: '' },
];
