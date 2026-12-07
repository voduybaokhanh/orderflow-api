import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './models';

// Một chỗ duy nhất đổi lỗi HTTP thành chữ cho người dùng: ưu tiên `detail` của ProblemDetails từ API.
export function errorMessage(err: unknown): string {
  if (!(err instanceof HttpErrorResponse))
    return 'Unexpected error. Please try again.';
  if (err.status === 0)
    return 'Cannot reach the server. Check your connection.';
  const body = err.error as ProblemDetails | null;
  if (body?.errors) {
    const first = Object.values(body.errors).flat()[0];
    if (first) return first;
  }
  const trace = body?.traceId ? ` (traceId ${body.traceId})` : '';
  return body?.detail
    ? `${body.detail}${trace}`
    : `Request failed (${err.status}).`;
}
