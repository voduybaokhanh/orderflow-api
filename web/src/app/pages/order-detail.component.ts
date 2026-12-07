import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { errorMessage } from '../core/error-message';
import { Order } from '../core/models';
import { AlertComponent } from '../shared/alert.component';

@Component({
  selector: 'app-order-detail',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink, AlertComponent],
  template: `
    <p><a routerLink="/orders">← My orders</a></p>
    @if (error()) {
      <app-alert kind="error">{{ error() }}</app-alert>
    }
    @if (loading()) {
      <app-alert>Loading order…</app-alert>
    }
    @if (order(); as o) {
      <h1>
        Order <code>{{ o.id.slice(0, 8) }}</code>
      </h1>
      <p>
        Placed {{ o.createdAtUtc | date: 'medium' }} · Status:
        <strong [class.bad]="o.status === 'Cancelled'">{{ o.status }}</strong>
      </p>
      <table>
        <thead>
          <tr>
            <th>Product id</th>
            <th class="num">Qty</th>
            <th class="num">Unit price</th>
            <th class="num">Subtotal</th>
          </tr>
        </thead>
        <tbody>
          @for (l of o.items; track l.productId) {
            <tr>
              <td>
                <code>{{ l.productId.slice(0, 8) }}</code>
              </td>
              <td class="num">{{ l.quantity }}</td>
              <td class="num">{{ l.unitPrice | number: '1.2-2' }}</td>
              <td class="num">
                {{ l.unitPrice * l.quantity | number: '1.2-2' }}
              </td>
            </tr>
          }
        </tbody>
        <tfoot>
          <tr>
            <th colspan="3" scope="row">Total</th>
            <td class="num">
              <strong>{{ o.total | number: '1.2-2' }}</strong>
            </td>
          </tr>
        </tfoot>
      </table>
      @if (o.status === 'Confirmed') {
        <button type="button" (click)="cancel()" [disabled]="busy()">
          {{ busy() ? 'Cancelling…' : 'Cancel order' }}
        </button>
      }
    }
  `,
})
export class OrderDetailComponent implements OnInit {
  id = input.required<string>(); // route param, bật bằng withComponentInputBinding
  private readonly api = inject(ApiService);
  readonly order = signal<Order | null>(null);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal('');

  async ngOnInit() {
    try {
      this.order.set(await firstValueFrom(this.api.order(this.id())));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  async cancel() {
    this.busy.set(true);
    this.error.set('');
    try {
      this.order.set(await firstValueFrom(this.api.cancelOrder(this.id())));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
