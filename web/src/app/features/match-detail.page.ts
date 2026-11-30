import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiError, toApiError } from '../core/api-error';
import { ApiService } from '../core/api.service';
import { MatchDetails, Player } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';

interface GoalRow {
  side: 'home' | 'away';
  playerId: string;
  minute: number;
}

@Component({
  selector: 'app-match-detail-page',
  imports: [FormsModule, RouterLink, DatePipe, ErrorAlert],
  template: `
    <p><a routerLink="/matches">‹ Matches</a></p>
    <app-error-alert [error]="loadError()" />

    @if (details(); as d) {
      <h1>{{ d.match.homeTeamName }} vs {{ d.match.awayTeamName }}</h1>
      <p class="hint">{{ d.match.scheduledAtUtc + 'Z' | date: 'yyyy-MM-dd HH:mm' }} · {{ d.match.venue ?? 'No venue' }} · {{ d.match.status }}</p>

      @if (d.match.status === 'Finished') {
        <p class="score">{{ d.match.homeGoals }} - {{ d.match.awayGoals }}</p>
        <h2>Goals</h2>
        <ul>
          @for (g of d.goals; track $index) {
            <li>{{ g.minute }}' {{ g.playerName }} ({{ g.teamName }})</li>
          } @empty {
            <li>No goals.</li>
          }
        </ul>
      } @else {
        <form class="card" (ngSubmit)="register()">
          <h2>Register result</h2>
          <p class="score">{{ homeGoals() }} - {{ awayGoals() }}</p>
          <p class="hint">Add one row per goal. The score is calculated from the scorers.</p>

          @for (row of goals(); track $index; let i = $index) {
            <div class="goal-row">
              <select [name]="'side' + i" [(ngModel)]="row.side" (ngModelChange)="row.playerId = ''; touch()">
                <option value="home">{{ d.match.homeTeamName }}</option>
                <option value="away">{{ d.match.awayTeamName }}</option>
              </select>
              <select [name]="'player' + i" [(ngModel)]="row.playerId" required>
                <option value="">Scorer…</option>
                @for (p of (row.side === 'home' ? homePlayers() : awayPlayers()); track p.id) {
                  <option [value]="p.id">{{ p.shirtNumber }} · {{ p.firstName }} {{ p.lastName }}</option>
                }
              </select>
              <input [name]="'minute' + i" type="number" min="1" max="130" [(ngModel)]="row.minute" required />
              <button type="button" (click)="removeGoal(i)">✕</button>
            </div>
          }
          <button type="button" (click)="addGoal()">+ Goal</button>
          <button type="submit" [disabled]="saving() || !isValid()">{{ saving() ? 'Saving…' : 'Save result' }}</button>
          <app-error-alert [error]="saveError()" />
        </form>
      }
    }
  `,
})
export class MatchDetailPage implements OnInit {
  readonly id = input.required<string>();

  private readonly api = inject(ApiService);
  protected readonly details = signal<MatchDetails | null>(null);
  protected readonly loadError = signal<ApiError | null>(null);
  protected readonly homePlayers = signal<Player[]>([]);
  protected readonly awayPlayers = signal<Player[]>([]);

  protected readonly goals = signal<GoalRow[]>([]);
  protected readonly homeGoals = computed(() => this.goals().filter(g => g.side === 'home').length);
  protected readonly awayGoals = computed(() => this.goals().filter(g => g.side === 'away').length);

  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiError | null>(null);
  private idempotencyKey = crypto.randomUUID();

  ngOnInit(): void {
    this.load();
  }

  protected addGoal(): void {
    this.goals.update(g => [...g, { side: 'home', playerId: '', minute: 1 }]);
  }

  protected removeGoal(index: number): void {
    this.goals.update(g => g.filter((_, i) => i !== index));
  }

  /** ngModel mutates the row objects; create a new array so computed score values refresh. */
  protected touch(): void {
    this.goals.update(g => [...g]);
  }

  protected isValid(): boolean {
    return this.goals().every(g => g.playerId && g.minute >= 1 && g.minute <= 130);
  }

  protected register(): void {
    const match = this.details()!.match;
    this.saving.set(true);
    this.saveError.set(null);
    const body = {
      homeGoals: this.homeGoals(),
      awayGoals: this.awayGoals(),
      goals: this.goals().map(g => ({
        playerId: g.playerId,
        teamId: g.side === 'home' ? match.homeTeamId : match.awayTeamId,
        minute: Number(g.minute),
      })),
    };
    this.api.registerResult(match.id, body, this.idempotencyKey).subscribe({
      next: () => {
        this.saving.set(false);
        this.load();
      },
      error: err => {
        this.saving.set(false);
        this.saveError.set(toApiError(err));
      },
    });
  }

  private load(): void {
    this.api.getMatch(this.id()).subscribe({
      next: d => {
        this.details.set(d);
        const all = { pageNumber: 1, pageSize: 100, sortBy: 'shirtNumber' };
        this.api.getPlayers(all, { teamId: d.match.homeTeamId }).subscribe(r => this.homePlayers.set(r.data));
        this.api.getPlayers(all, { teamId: d.match.awayTeamId }).subscribe(r => this.awayPlayers.set(r.data));
      },
      error: err => this.loadError.set(toApiError(err)),
    });
  }
}
