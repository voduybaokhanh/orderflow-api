import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage } from './error-message';

describe('errorMessage', () => {
  it('uses ProblemDetails detail and traceId', () => {
    const e = new HttpErrorResponse({
      status: 409,
      error: {
        title: 'conflict',
        detail: "Insufficient stock for SKU 'A'.",
        traceId: 't1',
      },
    });
    expect(errorMessage(e)).toBe(
      "Insufficient stock for SKU 'A'. (traceId t1)",
    );
  });

  it('prefers first validation error', () => {
    const e = new HttpErrorResponse({
      status: 400,
      error: { errors: { Items: ['At least one item.'] } },
    });
    expect(errorMessage(e)).toBe('At least one item.');
  });

  it('handles network failure and non-HTTP errors', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain(
      'Cannot reach the server',
    );
    expect(errorMessage(new Error('x'))).toContain('Unexpected error');
  });
});
