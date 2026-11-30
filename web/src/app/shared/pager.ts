import { Component, input, output } from '@angular/core';
import { PagedResponse } from '../core/models';

@Component({
  selector: 'app-pager',
  template: `
    @if (page(); as p) {
      <nav class="pager">
        <button type="button" (click)="pageChange.emit(p.pageNumber - 1)" [disabled]="p.pageNumber <= 1">‹ Prev</button>
        <span>Page {{ p.pageNumber }} of {{ p.totalPages || 1 }} · {{ p.totalRecords }} records</span>
        <button type="button" (click)="pageChange.emit(p.pageNumber + 1)" [disabled]="p.pageNumber >= p.totalPages">Next ›</button>
        <label>
          Size
          <select (change)="sizeChange.emit(+$any($event.target).value)">
            @for (size of sizes; track size) {
              <option [value]="size" [selected]="size === p.pageSize">{{ size }}</option>
            }
          </select>
        </label>
      </nav>
    }
  `,
})
export class Pager {
  readonly page = input<PagedResponse<unknown> | null>(null);
  readonly pageChange = output<number>();
  readonly sizeChange = output<number>();
  protected readonly sizes = [5, 10, 20, 50];
}
