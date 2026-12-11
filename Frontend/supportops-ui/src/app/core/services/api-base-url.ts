import { isPlatformServer } from '@angular/common';
import { inject, InjectionToken, PLATFORM_ID } from '@angular/core';

const serverEnvironment = globalThis as typeof globalThis & {
  process?: { env?: Record<string, string | undefined> };
};

export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => {
    if (!isPlatformServer(inject(PLATFORM_ID))) {
      return '';
    }

    return serverEnvironment.process?.env?.['API_BASE_URL'] ?? 'http://localhost:5263';
  },
});
