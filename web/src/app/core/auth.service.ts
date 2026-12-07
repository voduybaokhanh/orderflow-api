import { Injectable, computed, signal } from '@angular/core';

const KEY = 'orderflow.token';
const ROLE_CLAIM =
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

interface JwtPayload {
  exp?: number;
  [ROLE_CLAIM]?: string | string[];
}

export function decodeJwt(token: string): JwtPayload | null {
  try {
    const b64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(
      atob(b64 + '='.repeat((4 - (b64.length % 4)) % 4)),
    ) as JwtPayload;
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly _token = signal<string | null>(this.load());
  readonly token = this._token.asReadonly();
  readonly isLoggedIn = computed(() => this._token() !== null);
  readonly isAdmin = computed(() => {
    const role = decodeJwt(this._token() ?? '')?.[ROLE_CLAIM];
    return Array.isArray(role) ? role.includes('Admin') : role === 'Admin';
  });

  setToken(token: string) {
    this._token.set(token);
    try {
      localStorage.setItem(KEY, token);
    } catch {
      /* storage bị chặn: vẫn đăng nhập được trong phiên này */
    }
  }

  logout() {
    this._token.set(null);
    try {
      localStorage.removeItem(KEY);
    } catch {
      /* không có gì để xoá */
    }
  }

  // Token hết hạn thì coi như chưa đăng nhập, khỏi gửi lên rồi nhận 401.
  private load(): string | null {
    try {
      const t = localStorage.getItem(KEY);
      const exp = t ? decodeJwt(t)?.exp : undefined;
      return t && exp && exp * 1000 > Date.now() ? t : null;
    } catch {
      return null;
    }
  }
}
