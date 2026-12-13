import { InjectionToken } from '@angular/core';

/**
 * Base address of the REST API.
 *
 * Defaults to '' so requests go to the same origin and are forwarded to the
 * backend by the dev-server proxy (see src/proxy.conf.js). Override this
 * provider in AppModule to point directly at another API address, e.g.:
 *
 *   { provide: API_BASE_URL, useValue: 'https://localhost:7294' }
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '',
});
