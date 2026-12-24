import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { debounceTime, map } from 'rxjs';
import { ProductSearch } from './product-search';

/** Search and sorting, shared by the shop and the admin table. */
@Component({
  selector: 'app-search-bar',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
  ],
  template: `
    <mat-form-field class="search" subscriptSizing="dynamic">
      <mat-label>Search products</mat-label>
      <mat-icon matPrefix>search</mat-icon>
      <input matInput type="search" maxlength="100" [formControl]="text" />
    </mat-form-field>

    <mat-form-field class="sort" subscriptSizing="dynamic">
      <mat-label>Sort by</mat-label>
      <mat-select [value]="search.sort()" (valueChange)="search.change({ sort: $event })">
        <mat-option value="Name">Name</mat-option>
        <mat-option value="PriceLowToHigh">Price, low to high</mat-option>
        <mat-option value="PriceHighToLow">Price, high to low</mat-option>
        <mat-option value="Newest">Newest</mat-option>
      </mat-select>
    </mat-form-field>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
    }
    .search {
      flex: 1 1 16rem;
    }
    .sort {
      flex: 0 1 13rem;
    }
    @media (max-width: 36rem) {
      .sort {
        flex-grow: 1;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchBar {
  protected readonly search = inject(ProductSearch);
  protected readonly text = inject(NonNullableFormBuilder).control('');
  private lastSearched = '';

  constructor() {
    // Wait for a pause in typing, so we don't ask the API about every letter.
    this.text.valueChanges
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        takeUntilDestroyed(),
      )
      .subscribe((text) => {
        if (text !== this.search.text()) {
          this.lastSearched = text;
          this.search.change({ search: text || null });
        }
      });

    // Follow the address bar when it changes for another reason, like Back or a link.
    // Skipping our own changes keeps this from undoing what is still being typed.
    effect(() => {
      const text = this.search.text();
      if (text !== this.lastSearched) {
        this.lastSearched = text;
        this.text.setValue(text, { emitEvent: false });
      }
    });
  }
}
