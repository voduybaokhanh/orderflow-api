import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../core/api.service';
import { CartService } from '../core/cart.service';
import { errorMessage } from '../core/error-message';
import { Paged, Product } from '../core/models';
import { AlertComponent } from '../shared/alert.component';

const PAGE_SIZE = 12;

@Component({
  selector: 'app-catalog',
  standalone: true,
  imports: [DecimalPipe, AlertComponent],
  template: `
    <h1>Products</h1>
    @if (error()) {
      <app-alert kind="error">{{ error() }}</app-alert>
    }
    @if (loading()) {
      <app-alert>Loading products…</app-alert>
    }
    @if (data(); as d) {
      @if (d.items.length === 0) {
        <app-alert>No products yet.</app-alert>
      }
      <ul class="grid">
        @for (p of d.items; track p.id) {
          <li class="card">
            <h2>{{ p.name }}</h2>
            <p class="muted">{{ p.sku }}</p>
            <p class="price">{{ p.price | number: '1.2-2' }}</p>
            <p [class.muted]="p.stock > 0" [class.bad]="p.stock === 0">
              {{ p.stock > 0 ? p.stock + ' in stock' : 'Out of stock' }}
            </p>
            <button type="button" [disabled]="p.stock === 0" (click)="add(p)">
              Add to cart
            </button>
          </li>
        }
      </ul>
      <nav class="pager" aria-label="Pagination">
        <button
          type="button"
          [disabled]="d.page <= 1"
          (click)="load(d.page - 1)"
        >
          Previous
        </button>
        <span>Page {{ d.page }} of {{ pages(d) }}</span>
        <button
          type="button"
          [disabled]="d.page >= pages(d)"
          (click)="load(d.page + 1)"
        >
          Next
        </button>
      </nav>
    }
  `,
  styles: `
    .grid {
      list-style: none;
      padding: 0;
      display: grid;
      gap: 1rem;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
    }
    .card h2 {
      font-size: 1.05rem;
      margin: 0 0 0.25rem;
    }
    .card p {
      margin: 0.25rem 0;
    }
    .price {
      font-weight: 600;
    }
    .pager {
      display: flex;
      gap: 1rem;
      align-items: center;
      justify-content: center;
      margin-top: 1.5rem;
    }
  `,
})
export class CatalogComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly cart = inject(CartService);
  readonly data = signal<Paged<Product> | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');

  ngOnInit() {
    void this.load(1);
  }

  async load(page: number) {
    this.loading.set(true);
    this.error.set('');
    try {
      this.data.set(await firstValueFrom(this.api.products(page, PAGE_SIZE)));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  pages(d: Paged<Product>) {
    return Math.max(1, Math.ceil(d.totalCount / d.pageSize));
  }
  add(p: Product) {
    this.cart.add(p);
  }
}
