import { CurrencyPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Session } from '../auth/session';
import { Page, Product } from '../products/product';
import { keepLast } from '../shared/keep-last';
import { totalOf } from '../shared/money';
import { Cart, MAX_QUANTITY } from './cart';
import { Checkout } from './checkout';

@Component({
  selector: 'app-cart-page',
  imports: [CurrencyPipe, MatButtonModule, MatIconModule, RouterLink, Checkout],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CartPage {
  protected readonly cart = inject(Cart);
  protected readonly user = inject(Session).user;

  // Only changes when a product is added or removed, so changing a quantity asks for nothing.
  private readonly productIds = computed(() => this.cart.items().map((item) => item.productId), {
    equal: (a, b) => a.length === b.length && a.every((id, i) => id === b[i]),
  });
  protected readonly request = httpResource<Page<Product>>(() =>
    this.productIds().length
      ? { url: '/api/products', params: { ids: this.productIds(), pageSize: 100 } }
      : undefined,
  );
  private readonly products = keepLast(this.request);

  /** Null until the first answer, so the page doesn't say "no longer sold" while it loads. */
  protected readonly lines = computed(() => {
    const products = this.products()?.items;
    if (!products) {
      return null;
    }
    return this.cart.items().map(({ productId, quantity }) => {
      const product = products.find((p) => p.id === productId);
      return {
        productId,
        quantity,
        product,
        price: product?.price ?? 0,
        most: Math.min(product?.stock ?? 0, MAX_QUANTITY),
        available: !!product && quantity <= product.stock,
      };
    });
  });
  protected readonly total = computed(() => totalOf(this.lines() ?? []));
  protected readonly ready = computed(() => this.lines()?.every((line) => line.available) ?? false);
}
