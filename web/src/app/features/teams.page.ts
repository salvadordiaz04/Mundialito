import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiError, toApiError } from '../core/api-error';
import { ApiService } from '../core/api.service';
import { ListState } from '../core/list-state';
import { Team } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';
import { Pager } from '../shared/pager';

@Component({
  selector: 'app-teams-page',
  imports: [FormsModule, RouterLink, Pager, ErrorAlert],
  template: `
    <h1>Teams</h1>

    <form class="card" (ngSubmit)="create()">
      <h2>New team</h2>
      <label>Name <input name="name" [(ngModel)]="newName" required maxlength="100" /></label>
      <label>City <input name="city" [(ngModel)]="newCity" maxlength="100" /></label>
      <button type="submit" [disabled]="saving() || !newName.trim()">{{ saving() ? 'Saving…' : 'Create' }}</button>
      <app-error-alert [error]="saveError()" />
    </form>

    <div class="filters">
      <label>Name <input [(ngModel)]="name" (keyup.enter)="list.reset()" placeholder="contains…" /></label>
      <label>City <input [(ngModel)]="city" (keyup.enter)="list.reset()" placeholder="contains…" /></label>
      <button type="button" (click)="list.reset()">Search</button>
    </div>

    <app-error-alert [error]="list.error()" />
    <table>
      <thead>
        <tr>
          <th (click)="list.sort('name')">Name{{ list.sortIndicator('name') }}</th>
          <th (click)="list.sort('city')">City{{ list.sortIndicator('city') }}</th>
          <th (click)="list.sort('playerCount')">Players{{ list.sortIndicator('playerCount') }}</th>
          <th (click)="list.sort('createdAt')">Created{{ list.sortIndicator('createdAt') }}</th>
        </tr>
      </thead>
      <tbody>
        @for (team of list.result()?.data ?? []; track team.id) {
          <tr>
            <td><a [routerLink]="['/teams', team.id]">{{ team.name }}</a></td>
            <td>{{ team.city ?? '—' }}</td>
            <td>{{ team.playerCount }}</td>
            <td>{{ team.createdAtUtc.substring(0, 10) }}</td>
          </tr>
        } @empty {
          <tr><td colspan="4">{{ list.loading() ? 'Loading…' : 'No teams found.' }}</td></tr>
        }
      </tbody>
    </table>
    <app-pager [page]="list.result()" (pageChange)="list.goTo($event)" (sizeChange)="list.setPageSize($event)" />
  `,
})
export class TeamsPage {
  private readonly api = inject(ApiService);

  protected name = '';
  protected city = '';
  protected readonly list = new ListState<Team>(
    q => this.api.getTeams(q, { name: this.name, city: this.city }),
    { sortBy: 'name' },
  );

  protected newName = '';
  protected newCity = '';
  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiError | null>(null);
  /** One key per submission attempt; kept if the request fails so a retry is safe. */
  private idempotencyKey = crypto.randomUUID();

  constructor() {
    this.list.load();
  }

  protected create(): void {
    this.saving.set(true);
    this.saveError.set(null);
    this.api.createTeam({ name: this.newName.trim(), city: this.newCity.trim() || null }, this.idempotencyKey).subscribe({
      next: () => {
        this.saving.set(false);
        this.newName = '';
        this.newCity = '';
        this.idempotencyKey = crypto.randomUUID();
        this.list.load();
      },
      error: err => {
        this.saving.set(false);
        this.saveError.set(toApiError(err));
      },
    });
  }
}
