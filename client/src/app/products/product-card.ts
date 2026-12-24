import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Cart, MAX_QUANTITY } from '../cart/cart';
import { Product } from './product';

@Component({
  selector: 'app-product-card',
  imports: [CurrencyPipe, MatButtonModule],
  templateUrl: './product-card.html',
  styleUrl: './product-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductCard {
  private readonly cart = inject(Cart);

  readonly product = input.required<Product>();

  protected readonly inCart = computed(() => this.cart.quantityOf(this.product().id));
  protected readonly noMore = computed(
    () => this.inCart() >= Math.min(this.product().stock, MAX_QUANTITY),
  );

  protected add(): void {
    this.cart.add(this.product().id);
  }
}
