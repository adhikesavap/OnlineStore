import { CurrencyPipe, DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule } from '@angular/material/paginator';
import { Router, RouterLink } from '@angular/router';
import { Page } from '../products/product';
import { keepLast } from '../shared/keep-last';
import { Order } from './order';

@Component({
  selector: 'app-order-history',
  imports: [CurrencyPipe, DatePipe, MatButtonModule, MatPaginatorModule, RouterLink],
  templateUrl: './order-history.html',
  styleUrl: './order-history.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrderHistory {
  private readonly router = inject(Router);

  // Both come from the address bar. "placed" is the order that was just made.
  readonly placed = input<string>();
  readonly page = input<string>();

  protected readonly request = httpResource<Page<Order>>(() => ({
    url: '/api/orders',
    params: { page: Number(this.page()) || 1 },
  }));
  protected readonly orders = keepLast(this.request);
  protected readonly justPlaced = computed(() =>
    this.orders()?.items.find((order) => order.id === Number(this.placed())),
  );

  protected goTo(page: number): void {
    void this.router.navigate(['/orders'], { queryParams: { page } });
  }
}
