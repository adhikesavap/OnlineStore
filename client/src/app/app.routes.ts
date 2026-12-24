import { Routes } from '@angular/router';
import { signedInOnly } from './auth/guards';

// Each page is its own download, so opening the shop doesn't fetch the admin pages too.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'products' },
  {
    path: 'products',
    title: 'Shop · Online Store',
    loadComponent: () => import('./products/product-list').then((m) => m.ProductList),
  },
  {
    path: 'cart',
    title: 'Your cart · Online Store',
    loadComponent: () => import('./cart/cart-page').then((m) => m.CartPage),
  },
  {
    path: 'orders',
    title: 'Your orders · Online Store',
    canActivate: [signedInOnly],
    loadComponent: () => import('./orders/order-history').then((m) => m.OrderHistory),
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
