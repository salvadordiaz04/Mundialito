import { HttpErrorResponse } from '@angular/common/http';

/** Normalized error built from the API's RFC 7807 problem details. */
export interface ApiError {
  status: number;
  title: string;
  detail: string;
  errorCode?: string;
  traceId?: string;
  correlationId?: string;
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof HttpErrorResponse) {
    const body = (error.error ?? {}) as Record<string, unknown>;
    // 0 = browser could not connect; 502/503/504 without a problem body = the proxy could not reach the API.
    const isProblemDetails = typeof body === 'object' && 'title' in body;
    if (error.status === 0 || ([502, 503, 504].includes(error.status) && !isProblemDetails)) {
      return { status: error.status, title: 'API not reachable', detail: 'The API is not running or cannot be reached. Start it and try again.' };
    }
    return {
      status: error.status,
      title: (body['title'] as string) ?? error.statusText,
      detail: (body['detail'] as string) ?? 'Unexpected error.',
      errorCode: body['errorCode'] as string | undefined,
      traceId: (body['traceId'] as string | undefined) ?? error.headers.get('X-Trace-Id') ?? undefined,
      correlationId: (body['correlationId'] as string | undefined) ?? error.headers.get('X-Correlation-Id') ?? undefined,
    };
  }
  return { status: -1, title: 'Error', detail: String(error) };
}
