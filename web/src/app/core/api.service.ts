import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  CreateProductBody,
  Order,
  Paged,
  Product,
  TokenResponse,
} from './models';

// Mọi lời gọi HTTP nằm ở đây; component không đụng HttpClient.
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  register(email: string, password: string) {
    return this.http.post<TokenResponse>('/api/auth/register', {
      email,
      password,
    });
  }
  login(email: string, password: string) {
    return this.http.post<TokenResponse>('/api/auth/login', {
      email,
      password,
    });
  }

  products(page: number, pageSize: number) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<Paged<Product>>('/api/products', { params });
  }
  createProduct(body: CreateProductBody) {
    return this.http.post<Product>('/api/products', body);
  }

  createOrder(items: { productId: string; quantity: number }[]) {
    return this.http.post<Order>('/api/orders', { items });
  }
  myOrders() {
    return this.http.get<Order[]>('/api/orders');
  }
  order(id: string) {
    return this.http.get<Order>(`/api/orders/${id}`);
  }
  cancelOrder(id: string) {
    return this.http.post<Order>(`/api/orders/${id}/cancel`, {});
  }
}
