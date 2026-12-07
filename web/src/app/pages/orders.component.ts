import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { errorMessage } from '../core/error-message';
import { Order } from '../core/models';
import { AlertComponent } from '../shared/alert.component';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink, AlertComponent],
  template: `
    <h1>My orders</h1>
    @if (error()) {
      <app-alert kind="error">{{ error() }}</app-alert>
    }
    @if (loading()) {
      <app-alert>Loading orders…</app-alert>
    } @else if (orders().length === 0 && !error()) {
      <app-alert>No orders yet. <a routerLink="/">Start shopping</a></app-alert>
    } @else {
      <table>
        <thead>
          <tr>
            <th>Placed</th>
            <th>Status</th>
            <th class="num">Total</th>
            <th><span class="sr">Details</span></th>
          </tr>
        </thead>
        <tbody>
          @for (o of orders(); track o.id) {
            <tr>
              <td>{{ o.createdAtUtc | date: 'medium' }}</td>
              <td [class.bad]="o.status === 'Cancelled'">{{ o.status }}</td>
              <td class="num">{{ o.total | number: '1.2-2' }}</td>
              <td><a [routerLink]="['/orders', o.id]">View</a></td>
            </tr>
          }
        </tbody>
      </table>
    }
  `,
})
export class OrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly orders = signal<Order[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  async ngOnInit() {
    try {
      this.orders.set(await firstValueFrom(this.api.myOrders()));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
