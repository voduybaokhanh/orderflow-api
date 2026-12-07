import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: '',
    title: 'Products',
    loadComponent: () =>
      import('./pages/catalog.component').then((m) => m.CatalogComponent),
  },
  {
    path: 'login',
    title: 'Log in',
    loadComponent: () =>
      import('./pages/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'cart',
    title: 'Cart',
    loadComponent: () =>
      import('./pages/cart.component').then((m) => m.CartComponent),
  },
  {
    path: 'orders',
    title: 'My orders',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/orders.component').then((m) => m.OrdersComponent),
  },
  {
    path: 'orders/:id',
    title: 'Order',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/order-detail.component').then(
        (m) => m.OrderDetailComponent,
      ),
  },
  {
    path: 'admin',
    title: 'Admin',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./pages/admin.component').then((m) => m.AdminComponent),
  },
  { path: '**', redirectTo: '' },
];
