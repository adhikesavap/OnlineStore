import { HttpClient, httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Category, Product } from '../products/product';
import { problemMessage } from '../shared/problem';

/** Adds a product, or edits the one it is given. Closes with the saved product. */
@Component({
  selector: 'app-product-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './product-dialog.html',
  styleUrl: './product-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductDialog {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject<MatDialogRef<ProductDialog, Product>>(MatDialogRef);
  protected readonly product = inject<Product | null>(MAT_DIALOG_DATA);

  protected readonly categories = httpResource<Category[]>(() => '/api/categories', {
    defaultValue: [],
  });
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  // The same rules as SaveProductRequest in the API, which has the final say.
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.product?.name ?? '', [Validators.required, Validators.maxLength(100)]],
    description: [this.product?.description ?? '', Validators.maxLength(300)],
    categoryId: [this.product?.categoryId ?? null, Validators.required],
    price: [
      this.product?.price ?? null,
      [Validators.required, Validators.min(0.01), Validators.max(9_999_999)],
    ],
    stock: [
      this.product?.stock ?? null,
      [
        Validators.required,
        Validators.min(0),
        Validators.max(100_000),
        Validators.pattern(/^\d+$/),
      ],
    ],
    imageUrl: [
      this.product?.imageUrl ?? '',
      [Validators.maxLength(300), Validators.pattern(/^(\/|https?:\/\/).*/)],
    ],
  });

  protected save(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    const { imageUrl, ...values } = this.form.getRawValue();
    const body = { ...values, imageUrl: imageUrl || null, version: this.product?.version };
    const request = this.product
      ? this.http.put<Product>(`/api/products/${this.product.id}`, body)
      : this.http.post<Product>('/api/products', body);

    this.busy.set(true);
    this.problem.set(null);
    request.subscribe({
      next: (saved) => this.dialog.close(saved),
      error: (error: unknown) => {
        this.busy.set(false);
        this.problem.set(problemMessage(error));
      },
    });
  }
}
