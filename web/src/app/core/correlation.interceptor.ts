import { HttpInterceptorFn } from '@angular/common/http';

/** Sends a correlation id with every request so frontend actions can be traced in the API logs. */
export const correlationInterceptor: HttpInterceptorFn = (req, next) =>
  next(req.clone({ setHeaders: { 'X-Correlation-Id': crypto.randomUUID() } }));
