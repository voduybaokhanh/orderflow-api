import { TestBed } from '@angular/core/testing';
import { CartService } from './cart.service';
import { Product } from './models';

const p = (id: string, price: number): Product => ({
  id,
  sku: `SKU-${id}`,
  name: `P${id}`,
  price,
  stock: 10,
});

describe('CartService', () => {
  beforeEach(() => localStorage.clear());

  it('merges the same product and computes count/total', () => {
    const cart = TestBed.inject(CartService);
    cart.add(p('1', 10));
    cart.add(p('1', 10), 2);
    cart.add(p('2', 5));
    expect(cart.lines().length).toBe(2);
    expect(cart.count()).toBe(4);
    expect(cart.total()).toBe(35);
  });

  it('caps quantity at 1000 to match the API range', () => {
    const cart = TestBed.inject(CartService);
    cart.add(p('1', 1), 999);
    cart.add(p('1', 1), 5);
    expect(cart.lines()[0].quantity).toBe(1000);
  });

  it('removes the line when quantity set below 1', () => {
    const cart = TestBed.inject(CartService);
    cart.add(p('1', 1));
    cart.setQuantity('1', 0);
    expect(cart.lines().length).toBe(0);
  });

  it('persists to localStorage and reloads', () => {
    TestBed.inject(CartService).add(p('1', 3), 2);
    TestBed.resetTestingModule();
    expect(TestBed.inject(CartService).count()).toBe(2);
  });

  it('survives corrupt storage', () => {
    localStorage.setItem('orderflow.cart', '{bad json');
    expect(TestBed.inject(CartService).lines()).toEqual([]);
  });
});
