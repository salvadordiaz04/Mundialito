import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiError, toApiError } from '../core/api-error';
import { ApiService } from '../core/api.service';
import { ListState } from '../core/list-state';
import { Match, Team } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';
import { Pager } from '../shared/pager';

@Component({
  selector: 'app-matches-page',
  imports: [FormsModule, RouterLink, DatePipe, Pager, ErrorAlert],
  template: `
    <h1>Matches</h1>

    <form class="card" (ngSubmit)="schedule()">
      <h2>Schedule a match</h2>
      <label>
        Home
        <select name="home" [(ngModel)]="form.homeTeamId" required>
          <option value="">Select…</option>
          @for (t of teams(); track t.id) { <option [value]="t.id">{{ t.name }}</option> }
        </select>
      </label>
      <label>
        Away
        <select name="away" [(ngModel)]="form.awayTeamId" required>
          <option value="">Select…</option>
          @for (t of teams(); track t.id) { <option [value]="t.id">{{ t.name }}</option> }
        </select>
      </label>
      <label>Date & time <input name="when" type="datetime-local" [(ngModel)]="form.when" required /></label>
      <label>Venue <input name="venue" [(ngModel)]="form.venue" /></label>
      <button type="submit" [disabled]="saving() || !form.homeTeamId || !form.awayTeamId || !form.when">
        {{ saving() ? 'Saving…' : 'Schedule' }}
      </button>
      <app-error-alert [error]="saveError()" />
    </form>

    <div class="filters">
      <label>From <input type="date" [(ngModel)]="dateFrom" (ngModelChange)="list.reset()" /></label>
      <label>To <input type="date" [(ngModel)]="dateTo" (ngModelChange)="list.reset()" /></label>
      <label>
        Team
        <select [(ngModel)]="teamId" (ngModelChange)="list.reset()">
          <option value="">All</option>
          @for (t of teams(); track t.id) { <option [value]="t.id">{{ t.name }}</option> }
        </select>
      </label>
      <label>
        Status
        <select [(ngModel)]="status" (ngModelChange)="list.reset()">
          <option value="">All</option>
          <option value="Scheduled">Scheduled</option>
          <option value="Finished">Finished</option>
        </select>
      </label>
    </div>

    <app-error-alert [error]="list.error()" />
    <table>
      <thead>
        <tr>
          <th (click)="list.sort('scheduledAt')">Date{{ list.sortIndicator('scheduledAt') }}</th>
          <th (click)="list.sort('homeTeam')">Home{{ list.sortIndicator('homeTeam') }}</th>
          <th>Score</th>
          <th (click)="list.sort('awayTeam')">Away{{ list.sortIndicator('awayTeam') }}</th>
          <th (click)="list.sort('status')">Status{{ list.sortIndicator('status') }}</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        @for (m of list.result()?.data ?? []; track m.id) {
          <tr>
            <td>{{ m.scheduledAtUtc + 'Z' | date: 'yyyy-MM-dd HH:mm' }}</td>
            <td>{{ m.homeTeamName }}</td>
            <td>{{ m.status === 'Finished' ? m.homeGoals + ' - ' + m.awayGoals : 'vs' }}</td>
            <td>{{ m.awayTeamName }}</td>
            <td><span class="badge" [class.done]="m.status === 'Finished'">{{ m.status }}</span></td>
            <td>
              <a [routerLink]="['/matches', m.id]">{{ m.status === 'Finished' ? 'Details' : 'Register result' }}</a>
            </td>
          </tr>
        } @empty {
          <tr><td colspan="6">{{ list.loading() ? 'Loading…' : 'No matches found.' }}</td></tr>
        }
      </tbody>
    </table>
    <app-pager [page]="list.result()" (pageChange)="list.goTo($event)" (sizeChange)="list.setPageSize($event)" />
  `,
})
export class MatchesPage {
  private readonly api = inject(ApiService);
  protected readonly teams = signal<Team[]>([]);

  protected dateFrom = '';
  protected dateTo = '';
  protected teamId = '';
  protected status = '';
  protected readonly list = new ListState<Match>(q =>
    this.api.getMatches(q, {
      dateFrom: this.dateFrom || undefined,
      // Include the whole "to" day.
      dateTo: this.dateTo ? `${this.dateTo}T23:59:59` : undefined,
      teamId: this.teamId,
      status: this.status,
    }),
  );

  protected form = { homeTeamId: '', awayTeamId: '', when: '', venue: '' };
  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiError | null>(null);
  private idempotencyKey = crypto.randomUUID();

  constructor() {
    this.api.getTeams({ pageNumber: 1, pageSize: 100, sortBy: 'name' }).subscribe(r => this.teams.set(r.data));
    this.list.load();
  }

  protected schedule(): void {
    this.saving.set(true);
    this.saveError.set(null);
    const body = {
      homeTeamId: this.form.homeTeamId,
      awayTeamId: this.form.awayTeamId,
      // datetime-local is local time; the API stores UTC.
      scheduledAtUtc: new Date(this.form.when).toISOString(),
      venue: this.form.venue.trim() || null,
    };
    this.api.scheduleMatch(body, this.idempotencyKey).subscribe({
      next: () => {
        this.saving.set(false);
        this.form = { homeTeamId: '', awayTeamId: '', when: '', venue: '' };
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
