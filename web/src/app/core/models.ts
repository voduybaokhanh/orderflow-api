// Khớp src/OrderFlow.Api/Contracts/Dtos.cs. Đổi DTO phía API thì sửa file này.
export interface TokenResponse {
  accessToken: string;
  expiresAtUtc: string;
}
export interface Product {
  id: string;
  sku: string;
  name: string;
  price: number;
  stock: number;
}
export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}
export interface OrderLine {
  productId: string;
  quantity: number;
  unitPrice: number;
}
export type OrderStatus = 'Confirmed' | 'Cancelled';
export interface Order {
  id: string;
  status: OrderStatus;
  total: number;
  createdAtUtc: string;
  items: OrderLine[];
}
export interface CreateProductBody {
  sku: string;
  name: string;
  price: number;
  stock: number;
}
export interface ProblemDetails {
  title?: string;
  detail?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}
