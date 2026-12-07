import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { errorMessage } from '../core/error-message';
import { AlertComponent } from '../shared/alert.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, AlertComponent],
  template: `
    <h1>{{ register() ? 'Create account' : 'Log in' }}</h1>
    <form [formGroup]="form" (ngSubmit)="submit()" class="stack narrow">
      <label
        >Email
        <input type="email" formControlName="email" autocomplete="email" />
      </label>
      @if (form.controls.email.touched && form.controls.email.invalid) {
        <small class="bad">Enter a valid email.</small>
      }
      <label
        >Password
        <input
          type="password"
          formControlName="password"
          [autocomplete]="register() ? 'new-password' : 'current-password'"
        />
      </label>
      @if (form.controls.password.touched && form.controls.password.invalid) {
        <small class="bad">At least 8 characters.</small>
      }
      @if (error()) {
        <app-alert kind="error">{{ error() }}</app-alert>
      }
      <button type="submit" [disabled]="busy()">
        {{ busy() ? 'Please wait…' : register() ? 'Register' : 'Log in' }}
      </button>
    </form>
    <p>
      <button type="button" class="link" (click)="register.set(!register())">
        {{
          register()
            ? 'Already have an account? Log in'
            : 'No account? Register'
        }}
      </button>
    </p>
  `,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly register = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  async submit() {
    if (this.form.invalid) return this.form.markAllAsTouched();
    this.busy.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    try {
      const res = await firstValueFrom(
        this.register()
          ? this.api.register(email, password)
          : this.api.login(email, password),
      );
      this.auth.setToken(res.accessToken);
      const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
      // Chỉ nhận đường dẫn nội bộ, chặn open redirect qua ?returnUrl=https://...
      await this.router.navigateByUrl(
        returnUrl?.startsWith('/') && !returnUrl.startsWith('//')
          ? returnUrl
          : '/',
      );
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
