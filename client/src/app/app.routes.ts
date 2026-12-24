import { Routes } from '@angular/router';
import { Login } from './auth/login';
import { Register } from './auth/register';

export const routes: Routes = [
  { path: 'login', component: Login, title: 'Sign in · Online Store' },
  { path: 'register', component: Register, title: 'Create an account · Online Store' },
];
