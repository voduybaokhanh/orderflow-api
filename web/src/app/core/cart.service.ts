import { Injectable, computed, signal } from '@angular/core';
import { Product } from './models';

export interface CartLine {
  product: Pick<Product, 'id' | 'sku' | 'name' | 'price' | 'stock'>;
  quantity: number;
}
const KEY = 'orderflow.cart';
const MAX_QTY = 1000; // khớp [Range(1, 1000)] của OrderLineRequest

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly _lines = signal<CartLine[]>(this.load());
  readonly lines = this._lines.asReadonly();
  readonly count = computed(() =>
    this._lines().reduce((n, l) => n + l.quantity, 0),
  );
  readonly total = computed(() =>
    this._lines().reduce((s, l) => s + l.product.price * l.quantity, 0),
  );

  add(product: Product, qty = 1) {
    this.update((lines) => {
      const existing = lines.find((l) => l.product.id === product.id);
      const { id, sku, name, price, stock } = product;
      return existing
        ? lines.map((l) =>
            l === existing
              ? { ...l, quantity: Math.min(l.quantity + qty, MAX_QTY) }
              : l,
          )
        : [
            ...lines,
            {
              product: { id, sku, name, price, stock },
              quantity: Math.min(qty, MAX_QTY),
            },
          ];
    });
  }

  setQuantity(productId: string, qty: number) {
    const q = Math.floor(qty);
    if (!Number.isFinite(q) || q < 1) return this.remove(productId);
    this.update((lines) =>
      lines.map((l) =>
        l.product.id === productId
          ? { ...l, quantity: Math.min(q, MAX_QTY) }
          : l,
      ),
    );
  }

  remove(productId: string) {
    this.update((lines) => lines.filter((l) => l.product.id !== productId));
  }
  clear() {
    this.update(() => []);
  }

  private update(fn: (lines: CartLine[]) => CartLine[]) {
    const next = fn(this._lines());
    this._lines.set(next);
    try {
      localStorage.setItem(KEY, JSON.stringify(next));
    } catch {
      /* storage bị chặn: giỏ chỉ sống trong phiên */
    }
  }

  private load(): CartLine[] {
    try {
      const raw = JSON.parse(localStorage.getItem(KEY) ?? '[]') as unknown;
      return Array.isArray(raw)
        ? (raw as CartLine[]).filter((l) => l?.product?.id && l.quantity >= 1)
        : [];
    } catch {
      return [];
    }
  }
}
