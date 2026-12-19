import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { API_BASE_URL } from './api-base-url';
import { AuthService } from './auth';

describe('AuthService', () => {
  let service: AuthService;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        { provide: API_BASE_URL, useValue: '' },
      ],
    });
    service = TestBed.inject(AuthService);
  });

  afterEach(() => {
    sessionStorage.clear();
  });

  it('recognizes every role in a multi-role JWT claim', () => {
    const encode = (value: object) =>
      btoa(JSON.stringify(value))
        .replace(/=/g, '')
        .replace(/\+/g, '-')
        .replace(/\//g, '_');
    const token = [
      encode({ alg: 'none', typ: 'JWT' }),
      encode({ role: ['Admin', 'PlatformAdmin'] }),
      'signature',
    ].join('.');
    sessionStorage.setItem('supportops_token', token);

    expect(service.getRoles()).toEqual(['Admin', 'PlatformAdmin']);
    expect(service.getRole()).toBe('Admin');
    expect(service.hasRole('admin')).toBe(true);
    expect(service.hasAnyRole(['OrganizationAdmin', 'PlatformAdmin'])).toBe(true);
  });
});
