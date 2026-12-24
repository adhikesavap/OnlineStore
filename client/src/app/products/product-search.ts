import { httpResource } from '@angular/common/http';
import { computed, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { keepLast } from '../shared/keep-last';
import { Page, Product } from './product';

export type Sort = 'Name' | 'PriceLowToHigh' | 'PriceHighToLow' | 'Newest';

interface SearchParams {
  search: string | null;
  category: number | null;
  sort: Sort | null;
  page: number | null;
}

/**
 * The search lives in the address bar: every signal here is read from it, and change()
 * writes to it. That makes Back, refresh and shared links work without extra code.
 */
@Injectable()
export class ProductSearch {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

  readonly text = computed(() => this.params().get('search') ?? '');
  readonly category = computed(() => Number(this.params().get('category')) || null);
  readonly sort = computed(() => (this.params().get('sort') ?? 'Name') as Sort);
  readonly page = computed(() => Number(this.params().get('page')) || 1);

  private readonly request = httpResource<Page<Product>>(() => {
    const params: Record<string, string | number> = { sort: this.sort(), page: this.page() };
    const category = this.category();
    if (this.text()) {
      params['search'] = this.text();
    }
    if (category) {
      params['categoryId'] = category;
    }
    return { url: '/api/products', params };
  });

  readonly result = keepLast(this.request);
  readonly loading = this.request.isLoading;
  readonly error = this.request.error;

  /** Changing anything but the page goes back to page 1. Null takes a setting out of the address. */
  change(changes: Partial<SearchParams>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: null, ...changes },
      queryParamsHandling: 'merge',
    });
  }

  reload(): void {
    this.request.reload();
  }
}
