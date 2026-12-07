import { TestBed } from '@angular/core/testing';
import { AuthService, decodeJwt } from './auth.service';

const ROLE = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
const jwt = (payload: object) =>
  `h.${btoa(JSON.stringify(payload)).replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_')}.s`;
const future = () => Math.floor(Date.now() / 1000) + 3600;

describe('AuthService', () => {
  beforeEach(() => localStorage.clear());

  it('decodes base64url payload', () => {
    expect(decodeJwt(jwt({ exp: 5, [ROLE]: 'Admin' }))?.exp).toBe(5);
  });

  it('returns null for garbage token', () => {
    expect(decodeJwt('not-a-jwt')).toBeNull();
  });

  it('detects Admin role and persists token', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ exp: future(), [ROLE]: 'Admin' }));
    expect(auth.isLoggedIn()).toBeTrue();
    expect(auth.isAdmin()).toBeTrue();
    expect(localStorage.getItem('orderflow.token')).toBeTruthy();
  });

  it('plain User is not admin; logout clears state', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ exp: future(), [ROLE]: 'User' }));
    expect(auth.isAdmin()).toBeFalse();
    auth.logout();
    expect(auth.isLoggedIn()).toBeFalse();
    expect(localStorage.getItem('orderflow.token')).toBeNull();
  });

  it('ignores an expired stored token on startup', () => {
    localStorage.setItem('orderflow.token', jwt({ exp: 1, [ROLE]: 'Admin' }));
    expect(TestBed.inject(AuthService).isLoggedIn()).toBeFalse();
  });
});
