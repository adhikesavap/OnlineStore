import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { map, Observable, tap } from 'rxjs';

export interface User {
  id: number;
  name: string;
  email: string;
  role: 'Admin' | 'Customer';
}

interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: User;
}

const STORAGE_KEY = 'session';

/**
 * Who is signed in. The role here only decides which links and pages to show.
 * The API checks the token on every request, so changing it in the browser gains nothing.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly http = inject(HttpClient);
  private readonly current = signal(readStored());

  readonly user = computed(() => this.current()?.user ?? null);
  readonly token = computed(() => this.current()?.token ?? null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  signIn(email: string, password: string): Observable<User> {
    return this.start(this.http.post<LoginResponse>('/api/auth/login', { email, password }));
  }

  register(name: string, email: string, password: string): Observable<User> {
    return this.start(
      this.http.post<LoginResponse>('/api/auth/register', { name, email, password }),
    );
  }

  signOut(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.current.set(null);
  }

  private start(request: Observable<LoginResponse>): Observable<User> {
    return request.pipe(
      tap((response) => {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(response));
        this.current.set(response);
      }),
      map((response) => response.user),
    );
  }
}

function readStored(): LoginResponse | null {
  try {
    const stored = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as LoginResponse | null;
    return stored && new Date(stored.expiresAtUtc) > new Date() ? stored : null;
  } catch {
    return null;
  }
}
