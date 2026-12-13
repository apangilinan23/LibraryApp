import { HttpErrorResponse } from '@angular/common/http';

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

export function extractApiError(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    const body: unknown = err.error;
    if (isRecord(body)) {
      const errors = body['errors'];
      if (isRecord(errors)) {
        const messages = Object.values(errors)
          .flatMap((value: unknown) => (Array.isArray(value) ? value : [value]))
          .filter((value: unknown): value is string => typeof value === 'string' && value.length > 0);
        if (messages.length > 0) {
          return messages.join(' ');
        }
      }
      const detail = body['detail'];
      if (typeof detail === 'string' && detail) {
        return detail;
      }
      const title = body['title'];
      if (typeof title === 'string' && title) {
        return title;
      }
    }
    if (typeof body === 'string' && body) {
      return body;
    }
    if (err.status === 0) {
      return 'Could not reach the API. Make sure the server is running.';
    }
    return `Request failed (HTTP ${err.status}).`;
  }
  return 'An unexpected error occurred.';
}
