import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatBadgeModule } from '@angular/material/badge';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from './auth/session';
import { Cart } from './cart/cart';

@Component({
  selector: 'app-root',
  imports: [
    MatBadgeModule,
    MatButtonModule,
    MatIconModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly cart = inject(Cart);

  protected signOut(): void {
    this.session.signOut();
    // The next person on this computer shouldn't see what was in it.
    this.cart.clear();
    void this.router.navigateByUrl('/');
  }
}
