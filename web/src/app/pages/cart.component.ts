import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { CartService } from '../core/cart.service';
import { errorMessage } from '../core/error-message';
import { AlertComponent } from '../shared/alert.component';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [DecimalPipe, RouterLink, AlertComponent],
  template: `
    <h1>Cart</h1>
    @if (cart.lines().length === 0) {
      <app-alert
        >Your cart is empty. <a routerLink="/">Browse products</a></app-alert
      >
    } @else {
      <table>
        <thead>
          <tr>
            <th>Product</th>
            <th class="num">Price</th>
            <th class="num">Qty</th>
            <th class="num">Subtotal</th>
            <th><span class="sr">Remove</span></th>
          </tr>
        </thead>
        <tbody>
          @for (l of cart.lines(); track l.product.id) {
            <tr>
              <td>
                {{ l.product.name }}
                <span class="muted">{{ l.product.sku }}</span>
              </td>
              <td class="num">{{ l.product.price | number: '1.2-2' }}</td>
              <td class="num">
                <input
                  type="number"
                  min="1"
                  max="1000"
                  [value]="l.quantity"
                  [attr.aria-label]="'Quantity of ' + l.product.name"
                  (change)="setQty(l.product.id, $event)"
                />
              </td>
              <td class="num">
                {{ l.product.price * l.quantity | number: '1.2-2' }}
              </td>
              <td>
                <button
                  type="button"
                  class="link"
                  (click)="cart.remove(l.product.id)"
                >
                  Remove
                </button>
              </td>
            </tr>
          }
        </tbody>
        <tfoot>
          <tr>
            <th colspan="3" scope="row">Total</th>
            <td class="num">
              <strong>{{ cart.total() | number: '1.2-2' }}</strong>
            </td>
            <td></td>
          </tr>
        </tfoot>
      </table>
      @if (error()) {
        <app-alert kind="error">{{ error() }}</app-alert>
      }
      <button type="button" (click)="placeOrder()" [disabled]="busy()">
        {{
          busy()
            ? 'Placing order…'
            : auth.isLoggedIn()
              ? 'Place order'
              : 'Log in to place order'
        }}
      </button>
    }
  `,
  styles: `
    input[type='number'] {
      width: 5rem;
    }
  `,
})
export class CartComponent {
  readonly cart = inject(CartService);
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  readonly busy = signal(false);
  readonly error = signal('');

  setQty(id: string, e: Event) {
    this.cart.setQuantity(id, +(e.target as HTMLInputElement).value);
  }

  async placeOrder() {
    if (!this.auth.isLoggedIn())
      return void this.router.navigate(['/login'], {
        queryParams: { returnUrl: '/cart' },
      });
    this.busy.set(true);
    this.error.set('');
    try {
      const order = await firstValueFrom(
        this.api.createOrder(
          this.cart
            .lines()
            .map((l) => ({ productId: l.product.id, quantity: l.quantity })),
        ),
      );
      this.cart.clear();
      await this.router.navigate(['/orders', order.id]);
    } catch (e) {
      // Giữ nguyên giỏ khi lỗi (vd. 409 hết hàng) để người dùng chỉnh lại số lượng.
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
