import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { Order, PlaceOrder } from '../orders/order';
import { problemMessage } from '../shared/problem';
import { Cart } from './cart';

@Component({
  selector: 'app-checkout',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    @if (problem(); as message) {
      <p class="problem" role="alert">{{ message }}</p>
    }
    <form [formGroup]="form" (ngSubmit)="placeOrder()">
      <mat-form-field>
        <mat-label>Delivery address</mat-label>
        <textarea
          matInput
          rows="3"
          formControlName="deliveryAddress"
          autocomplete="street-address"
        ></textarea>
        <mat-error>Enter the full address, up to 300 characters.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Phone</mat-label>
        <input matInput type="tel" formControlName="phone" autocomplete="tel" />
        <mat-error>Enter a phone number using digits only.</mat-error>
      </mat-form-field>
      <button mat-flat-button type="submit" [disabled]="busy() || !ready()">
        {{ busy() ? 'Placing order…' : 'Place order' }}
      </button>
    </form>
    <p class="note">You pay when it is delivered.</p>
  `,
  styles: `
    :host,
    form {
      display: grid;
      gap: 0.75rem;
    }
    .note {
      color: var(--muted);
      font-size: 0.875rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Checkout {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly cart = inject(Cart);

  readonly total = input.required<number>();
  readonly ready = input.required<boolean>();
  /** The API turned the order down, so what the cart shows is out of date. */
  readonly refused = output<void>();

  // The same rules as PlaceOrderRequest in the API, which has the final say.
  protected readonly form = inject(NonNullableFormBuilder).group({
    deliveryAddress: [
      '',
      [Validators.required, Validators.minLength(10), Validators.maxLength(300)],
    ],
    phone: ['', [Validators.required, Validators.pattern(/^\+?[0-9 -]{8,20}$/)]],
  });
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  protected placeOrder(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    const order: PlaceOrder = {
      ...this.form.getRawValue(),
      lines: this.cart.items(),
      expectedTotal: this.total(),
    };
    this.busy.set(true);
    this.problem.set(null);
    this.http.post<Order>('/api/orders', order).subscribe({
      next: ({ id }) => {
        this.cart.clear();
        void this.router.navigate(['/orders'], { queryParams: { placed: id } });
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.problem.set(problemMessage(error));
        if (error instanceof HttpErrorResponse && error.status === 409) {
          this.refused.emit();
        }
      },
    });
  }
}
