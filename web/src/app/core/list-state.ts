import { DestroyRef, inject, signal } from '@angular/core';
import { Observable, Subscription } from 'rxjs';
import { ApiError, toApiError } from './api-error';
import { PageQuery, PagedResponse } from './models';

/**
 * Reusable state for a paged, sortable, filterable list:
 * page query, loading flag, last response and last error, all as signals.
 */
export class ListState<T> {
  readonly query = signal<PageQuery>({ pageNumber: 1, pageSize: 10 });
  readonly loading = signal(false);
  readonly result = signal<PagedResponse<T> | null>(null);
  readonly error = signal<ApiError | null>(null);

  private subscription?: Subscription;

  constructor(
    private readonly fetch: (query: PageQuery) => Observable<PagedResponse<T>>,
    initial: Partial<PageQuery> = {},
  ) {
    this.query.update(q => ({ ...q, ...initial }));
    inject(DestroyRef).onDestroy(() => this.subscription?.unsubscribe());
  }

  load(): void {
    this.subscription?.unsubscribe();
    this.loading.set(true);
    this.error.set(null);
    this.subscription = this.fetch(this.query()).subscribe({
      next: response => {
        this.result.set(response);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(toApiError(err));
        this.loading.set(false);
      },
    });
  }

  goTo(pageNumber: number): void {
    this.query.update(q => ({ ...q, pageNumber }));
    this.load();
  }

  setPageSize(pageSize: number): void {
    this.query.update(q => ({ ...q, pageSize, pageNumber: 1 }));
    this.load();
  }

  /** Click on a column: same column toggles direction, a new column starts ascending. */
  sort(field: string): void {
    this.query.update(q => ({
      ...q,
      pageNumber: 1,
      sortBy: field,
      sortDirection: q.sortBy === field && q.sortDirection === 'asc' ? 'desc' : 'asc',
    }));
    this.load();
  }

  /** Call after changing filters: go back to page 1 and reload. */
  reset(): void {
    this.query.update(q => ({ ...q, pageNumber: 1 }));
    this.load();
  }

  sortIndicator(field: string): string {
    const q = this.query();
    return q.sortBy === field ? (q.sortDirection === 'desc' ? ' ▼' : ' ▲') : '';
  }
}
