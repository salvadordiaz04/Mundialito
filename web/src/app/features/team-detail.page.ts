import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiError, toApiError } from '../core/api-error';
import { ApiService } from '../core/api.service';
import { ListState } from '../core/list-state';
import { Player, POSITIONS, Position, Team } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';
import { Pager } from '../shared/pager';

@Component({
  selector: 'app-team-detail-page',
  imports: [FormsModule, RouterLink, Pager, ErrorAlert],
  template: `
    <p><a routerLink="/teams">‹ Teams</a></p>
    <app-error-alert [error]="teamError()" />
    @if (team(); as t) {
      <h1>{{ t.name }}</h1>
      <p class="hint">{{ t.city ?? 'No city' }} · {{ t.playerCount }} players</p>
    }

    <form class="card" (ngSubmit)="addPlayer()">
      <h2>Add player</h2>
      <label>First name <input name="firstName" [(ngModel)]="form.firstName" required /></label>
      <label>Last name <input name="lastName" [(ngModel)]="form.lastName" required /></label>
      <label>Number <input name="shirtNumber" type="number" min="1" max="99" [(ngModel)]="form.shirtNumber" required /></label>
      <label>
        Position
        <select name="position" [(ngModel)]="form.position">
          @for (p of positions; track p) { <option [value]="p">{{ p }}</option> }
        </select>
      </label>
      <button type="submit" [disabled]="saving()">{{ saving() ? 'Saving…' : 'Add' }}</button>
      <app-error-alert [error]="saveError()" />
    </form>

    <div class="filters">
      <label>Name <input [(ngModel)]="name" (keyup.enter)="players.reset()" placeholder="contains…" /></label>
      <label>
        Position
        <select [(ngModel)]="position" (ngModelChange)="players.reset()">
          <option value="">All</option>
          @for (p of positions; track p) { <option [value]="p">{{ p }}</option> }
        </select>
      </label>
      <button type="button" (click)="players.reset()">Search</button>
    </div>

    <app-error-alert [error]="players.error()" />
    <table>
      <thead>
        <tr>
          <th (click)="players.sort('shirtNumber')">#{{ players.sortIndicator('shirtNumber') }}</th>
          <th (click)="players.sort('lastName')">Name{{ players.sortIndicator('lastName') }}</th>
          <th (click)="players.sort('position')">Position{{ players.sortIndicator('position') }}</th>
          <th (click)="players.sort('goals')">Goals{{ players.sortIndicator('goals') }}</th>
        </tr>
      </thead>
      <tbody>
        @for (p of players.result()?.data ?? []; track p.id) {
          <tr>
            <td>{{ p.shirtNumber }}</td>
            <td>{{ p.firstName }} {{ p.lastName }}</td>
            <td>{{ p.position }}</td>
            <td>{{ p.goals }}</td>
          </tr>
        } @empty {
          <tr><td colspan="4">{{ players.loading() ? 'Loading…' : 'No players found.' }}</td></tr>
        }
      </tbody>
    </table>
    <app-pager [page]="players.result()" (pageChange)="players.goTo($event)" (sizeChange)="players.setPageSize($event)" />
  `,
})
export class TeamDetailPage implements OnInit {
  /** Bound from the route parameter (withComponentInputBinding). */
  readonly id = input.required<string>();

  private readonly api = inject(ApiService);
  protected readonly positions = POSITIONS;

  protected readonly team = signal<Team | null>(null);
  protected readonly teamError = signal<ApiError | null>(null);

  protected name = '';
  protected position = '';
  protected readonly players = new ListState<Player>(
    q => this.api.getPlayers(q, { teamId: this.id(), name: this.name, position: this.position }),
    { sortBy: 'shirtNumber' },
  );

  protected form = { firstName: '', lastName: '', shirtNumber: 1, position: 'Forward' as Position };
  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiError | null>(null);
  private idempotencyKey = crypto.randomUUID();

  ngOnInit(): void {
    this.loadTeam();
    this.players.load();
  }

  protected addPlayer(): void {
    this.saving.set(true);
    this.saveError.set(null);
    this.api.createPlayer(this.id(), { ...this.form, shirtNumber: Number(this.form.shirtNumber) }, this.idempotencyKey).subscribe({
      next: () => {
        this.saving.set(false);
        this.form = { firstName: '', lastName: '', shirtNumber: 1, position: 'Forward' };
        this.idempotencyKey = crypto.randomUUID();
        this.loadTeam();
        this.players.load();
      },
      error: err => {
        this.saving.set(false);
        this.saveError.set(toApiError(err));
      },
    });
  }

  private loadTeam(): void {
    this.api.getTeam(this.id()).subscribe({
      next: t => this.team.set(t),
      error: err => this.teamError.set(toApiError(err)),
    });
  }
}
