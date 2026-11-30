import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { ListState } from '../core/list-state';
import { Team, TopScorer } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';
import { Pager } from '../shared/pager';

@Component({
  selector: 'app-scorers-page',
  imports: [FormsModule, RouterLink, Pager, ErrorAlert],
  template: `
    <h1>Top scorers</h1>
    <div class="filters">
      <label>
        Team
        <select [(ngModel)]="teamId" (ngModelChange)="list.reset()">
          <option value="">All teams</option>
          @for (team of teams(); track team.id) {
            <option [value]="team.id">{{ team.name }}</option>
          }
        </select>
      </label>
    </div>
    <app-error-alert [error]="list.error()" />
    <table>
      <thead>
        <tr>
          <th>#</th>
          <th (click)="list.sort('playerName')">Player{{ list.sortIndicator('playerName') }}</th>
          <th (click)="list.sort('teamName')">Team{{ list.sortIndicator('teamName') }}</th>
          <th (click)="list.sort('goals')">Goals{{ list.sortIndicator('goals') }}</th>
        </tr>
      </thead>
      <tbody>
        @for (row of list.result()?.data ?? []; track row.playerId) {
          <tr>
            <td>{{ row.rank }}</td>
            <td>{{ row.playerName }}</td>
            <td><a [routerLink]="['/teams', row.teamId]">{{ row.teamName }}</a></td>
            <td><strong>{{ row.goals }}</strong></td>
          </tr>
        } @empty {
          <tr><td colspan="4">{{ list.loading() ? 'Loading…' : 'No goals registered yet.' }}</td></tr>
        }
      </tbody>
    </table>
    <app-pager [page]="list.result()" (pageChange)="list.goTo($event)" (sizeChange)="list.setPageSize($event)" />
  `,
})
export class ScorersPage {
  private readonly api = inject(ApiService);
  protected teamId = '';
  protected readonly teams = signal<Team[]>([]);
  protected readonly list = new ListState<TopScorer>(q => this.api.getTopScorers(q, { teamId: this.teamId }));

  constructor() {
    this.api.getTeams({ pageNumber: 1, pageSize: 100, sortBy: 'name' }).subscribe(r => this.teams.set(r.data));
    this.list.load();
  }
}
