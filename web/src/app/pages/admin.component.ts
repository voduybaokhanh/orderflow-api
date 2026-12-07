import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { errorMessage } from '../core/error-message';
import { AlertComponent } from '../shared/alert.component';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [ReactiveFormsModule, AlertComponent],
  template: `
    <h1>Create product</h1>
    <form [formGroup]="form" (ngSubmit)="submit()" class="stack narrow">
      <label>SKU <input formControlName="sku" maxlength="64" /></label>
      <label>Name <input formControlName="name" maxlength="200" /></label>
      <label
        >Price
        <input type="number" step="0.01" min="0.01" formControlName="price"
      /></label>
      <label
        >Stock <input type="number" step="1" min="0" formControlName="stock"
      /></label>
      @if (form.touched && form.invalid) {
        <small class="bad"
          >All fields are required: price &gt; 0, stock ≥ 0.</small
        >
      }
      @if (error()) {
        <app-alert kind="error">{{ error() }}</app-alert>
      }
      @if (created()) {
        <app-alert kind="success">Created {{ created() }}.</app-alert>
      }
      <button type="submit" [disabled]="busy()">
        {{ busy() ? 'Saving…' : 'Create product' }}
      </button>
    </form>
  `,
})
export class AdminComponent {
  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder).nonNullable;
  readonly busy = signal(false);
  readonly error = signal('');
  readonly created = signal('');
  readonly form = this.fb.group({
    sku: ['', [Validators.required, Validators.maxLength(64)]],
    name: ['', [Validators.required, Validators.maxLength(200)]],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0)]],
  });

  async submit() {
    if (this.form.invalid) return this.form.markAllAsTouched();
    this.busy.set(true);
    this.error.set('');
    this.created.set('');
    try {
      const p = await firstValueFrom(
        this.api.createProduct(this.form.getRawValue()),
      );
      this.created.set(`${p.sku} (${p.name})`);
      this.form.reset();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
