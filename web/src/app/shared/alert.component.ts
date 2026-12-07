import { Component, input } from '@angular/core';

// Dùng cho mọi trạng thái loading / error / success / empty trong app.
@Component({
  selector: 'app-alert',
  standalone: true,
  template: `<p
    class="alert"
    [class]="'alert ' + kind()"
    [attr.role]="kind() === 'error' ? 'alert' : 'status'"
  >
    <ng-content />
  </p>`,
  styles: `
    .alert {
      margin: 1rem 0;
      padding: 0.75rem 1rem;
      border-radius: var(--radius);
      border: 1px solid var(--border);
      background: var(--surface);
    }
    .error {
      border-color: var(--danger);
      color: var(--danger);
    }
    .success {
      border-color: var(--ok);
      color: var(--ok);
    }
  `,
})
export class AlertComponent {
  kind = input<'error' | 'success' | 'info'>('info');
}
