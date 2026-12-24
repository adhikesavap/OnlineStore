import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule } from '@angular/material/paginator';
import { RouterLink } from '@angular/router';
import { Category } from './product';
import { ProductCard } from './product-card';
import { ProductSearch } from './product-search';
import { SearchBar } from './search-bar';

@Component({
  selector: 'app-product-list',
  imports: [MatButtonModule, MatPaginatorModule, RouterLink, ProductCard, SearchBar],
  providers: [ProductSearch],
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductList {
  protected readonly search = inject(ProductSearch);
  protected readonly categories = httpResource<Category[]>(() => '/api/categories', {
    defaultValue: [],
  });
}
