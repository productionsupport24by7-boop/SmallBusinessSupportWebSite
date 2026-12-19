import { Injectable, inject, PLATFORM_ID } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { isPlatformBrowser } from '@angular/common';

import { jwtDecode } from 'jwt-decode';
import { API_BASE_URL } from './api-base-url';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expires: string;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface RegisterResponse {
  message: string;
}

interface JwtPayload {
  sub?: string;
  email?: string;
  role?: string | string[];
  exp?: number;
  iss?: string;
  aud?: string;
  [key: string]: unknown;
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly apiUrl = `${inject(API_BASE_URL)}/api/auth`;

  private readonly tokenKey = 'supportops_token';
  private readonly expirationKey = 'supportops_token_expiration';
  private readonly lastvisitedcomp = 'home';
  private readonly http = inject(HttpClient);
  private readonly platformId = inject(PLATFORM_ID);

  //constructor(private http: HttpClient) {}

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.apiUrl}/login`, request).pipe(
      tap(
        (response) => {
          // if (isPlatformBrowser(this.platformId)) {
          console.log('LOGIN RESPONSE:', response);
          sessionStorage.setItem(this.tokenKey, response.token);
          sessionStorage.setItem(this.expirationKey, response.expires);
          sessionStorage.setItem(this.lastvisitedcomp, 'ticket-list');
        },
        //}
      ),
    );
  }

  logout(): void {
    this.http.post(`${this.apiUrl}/logout`, {}).subscribe({
      next: () => undefined,
      error: () => undefined,
    });

    if (!isPlatformBrowser(this.platformId)) {
      return;
    }
    sessionStorage.removeItem(this.tokenKey);
    sessionStorage.removeItem(this.expirationKey);
    sessionStorage.removeItem(this.lastvisitedcomp);
  }

  getToken(): string | null {
    if (!isPlatformBrowser(this.platformId)) {
      return null;
    }
    return sessionStorage.getItem(this.tokenKey);
  }

  hasRole(role: string): boolean {
    return this.hasAnyRole([role]);
  }

  hasAnyRole(roles: string[]): boolean {
    const allowedRoles = new Set(roles.map((role) => role.toLowerCase()));
    return this.getRoles().some((role) => allowedRoles.has(role.toLowerCase()));
  }

  public getRole(): string | null {
    return this.getRoles()[0] ?? null;
  }

  public getRoles(): string[] {
    const token = this.getToken();

    if (!token) {
      return [];
    }

    try {
      const decoded = jwtDecode<JwtPayload>(token);
      console.log('DECODED JWT:', decoded);
      const roleClaim =
        decoded.role ??
        decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

      const roles = typeof roleClaim === 'string'
        ? [roleClaim]
        : Array.isArray(roleClaim)
          ? roleClaim.filter((role): role is string => typeof role === 'string')
          : [];

      console.log('JWT Roles:', roles);
      return roles;
    } catch (error) {
      console.error('Unable to decode JWT:', error);

      return [];
    }
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }
  // isLoggedIn(): boolean {
  //   const token = this.getToken();

  //   if (!token) {
  //     return false;
  //   }

  //   try {
  //     const decoded = jwtDecode<JwtPayload>(token);

  //     if (!decoded.exp) {
  //       return false;
  //     }

  //     return decoded.exp * 1000 > Date.now();
  //   } catch {
  //     return false;
  //   }
  // }

  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(`${this.apiUrl}/register`, request);
  }
}
