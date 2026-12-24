import { computed, effect, Injectable, signal } from '@angular/core';

export interface CartItem {
  productId: number;
  quantity: number;
}

const STORAGE_KEY = 'cart';

/** The most of one product a single order can have. The API has the same limit. */
export const MAX_QUANTITY = 99;

/**
 * Holds only what was picked and how many. Names, prices and stock always come
 * fresh from the API, so an old cart can never show an old price.
 */
@Injectable({ providedIn: 'root' })
export class Cart {
  private readonly current = signal<CartItem[]>(readStored());

  readonly items = this.current.asReadonly();
  readonly count = computed(() => this.items().reduce((sum, item) => sum + item.quantity, 0));

  constructor() {
    effect(() => localStorage.setItem(STORAGE_KEY, JSON.stringify(this.items())));
  }

  quantityOf(productId: number): number {
    return this.items().find((item) => item.productId === productId)?.quantity ?? 0;
  }

  add(productId: number): void {
    this.setQuantity(productId, this.quantityOf(productId) + 1);
  }

  /** Zero or less takes the product out. */
  setQuantity(productId: number, quantity: number): void {
    const allowed = Math.min(quantity, MAX_QUANTITY);
    this.current.update((items) => {
      if (allowed <= 0) {
        return items.filter((item) => item.productId !== productId);
      }
      return items.some((item) => item.productId === productId)
        ? items.map((item) =>
            item.productId === productId ? { productId, quantity: allowed } : item,
          )
        : [...items, { productId, quantity: allowed }];
    });
  }

  clear(): void {
    this.current.set([]);
  }
}

function readStored(): CartItem[] {
  try {
    const stored: unknown = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
    return Array.isArray(stored) ? stored.filter(isCartItem) : [];
  } catch {
    return [];
  }
}

function isCartItem(value: unknown): value is CartItem {
  const item = value as CartItem | null;
  return (
    Number.isInteger(item?.productId) && Number.isInteger(item?.quantity) && item!.quantity > 0
  );
}
