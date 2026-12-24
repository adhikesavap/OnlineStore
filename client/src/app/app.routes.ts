import { Routes } from '@angular/router';

// Each page is its own download, so opening the shop doesn't fetch the admin pages too.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'products' },
  {
    path: 'products',
    title: 'Shop · Online Store',
    loadComponent: () => import('./products/product-list').then((m) => m.ProductList),
  },
  {
    path: 'login',
    title: 'Sign in · Online Store',
    loadComponent: () => import('./auth/login').then((m) => m.Login),
  },
  {
    path: 'register',
    title: 'Create an account · Online Store',
    loadComponent: () => import('./auth/register').then((m) => m.Register),
  },
  { path: '**', redirectTo: 'products' },
];
