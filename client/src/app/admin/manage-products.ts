import { CurrencyPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { filter, switchMap } from 'rxjs';
import { Product } from '../products/product';
import { ProductSearch } from '../products/product-search';
import { SearchBar } from '../products/search-bar';
import { ConfirmDialog, Confirmation } from '../shared/confirm-dialog';
import { problemMessage } from '../shared/problem';
import { ProductDialog } from './product-dialog';

@Component({
  selector: 'app-manage-products',
  imports: [
    CurrencyPipe,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatTableModule,
    SearchBar,
  ],
  providers: [ProductSearch],
  templateUrl: './manage-products.html',
  styleUrl: './manage-products.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManageProducts {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly search = inject(ProductSearch);
  protected readonly columns = ['name', 'category', 'price', 'stock', 'actions'];

  protected edit(product: Product | null): void {
    this.dialog
      .open<ProductDialog, Product | null, Product>(ProductDialog, {
        data: product,
        width: '36rem',
      })
      .afterClosed()
      .subscribe((saved) => {
        // Reload even after Cancel: if saving failed because someone else
        // changed the product, the next try needs their version.
        this.search.reload();
        if (saved) {
          this.say(`${saved.name} is saved.`);
        }
      });
  }

  protected delete(product: Product): void {
    this.dialog
      .open<ConfirmDialog, Confirmation, boolean>(ConfirmDialog, {
        data: {
          title: `Delete ${product.name}?`,
          message: "It will leave the shop and can't be brought back. Past orders keep showing it.",
          action: 'Delete',
        },
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => !!confirmed),
        switchMap(() => this.http.delete(`/api/products/${product.id}`)),
      )
      .subscribe({
        next: () => {
          this.say(`${product.name} is deleted.`);
          if (this.search.result()?.items.length === 1 && this.search.page() > 1) {
            this.search.change({ page: this.search.page() - 1 }); // that page is empty now
          } else {
            this.search.reload();
          }
        },
        error: (error: unknown) => this.say(problemMessage(error)),
      });
  }

  private say(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 5000 });
  }
}
