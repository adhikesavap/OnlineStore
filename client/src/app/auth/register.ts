import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { problemMessage } from '../shared/problem';
import { PasswordField } from './password-field';
import { returnTo } from './return-to';
import { Session } from './session';

@Component({
  selector: 'app-register',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    RouterLink,
    PasswordField,
  ],
  templateUrl: './register.html',
  styleUrl: './auth.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  private readonly session = inject(Session);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();

  // The same limits as RegisterRequest in the API, which has the final say.
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100)]],
  });
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  protected submit(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    const { name, email, password } = this.form.getRawValue();
    this.busy.set(true);
    this.problem.set(null);
    this.session.register(name, email, password).subscribe({
      next: (user) => void this.router.navigateByUrl(returnTo(this.returnUrl(), user)),
      error: (error: unknown) => {
        this.problem.set(problemMessage(error));
        this.busy.set(false);
      },
    });
  }
}
