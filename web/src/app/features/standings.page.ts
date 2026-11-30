import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { ListState } from '../core/list-state';
import { StandingRow } from '../core/models';
import { ErrorAlert } from '../shared/error-alert';
import { Pager } from '../shared/pager';

@Component({
  selector: 'app-standings-page',
  imports: [RouterLink, Pager, ErrorAlert],
  template: `
    <h1>Standings</h1>
    <p class="hint">Ordered by points, goal difference and goals for. Click a column to sort.</p>
    <app-error-alert [error]="list.error()" />
    <table>
      <thead>
        <tr>
          <th (click)="list.sort('position')">#{{ list.sortIndicator('position') }}</th>
          <th (click)="list.sort('teamName')">Team{{ list.sortIndicator('teamName') }}</th>
          <th>P</th><th>W</th><th>D</th><th>L</th>
          <th (click)="list.sort('goalsFor')">GF{{ list.sortIndicator('goalsFor') }}</th>
          <th>GA</th>
          <th (click)="list.sort('goalDifference')">GD{{ list.sortIndicator('goalDifference') }}</th>
          <th (click)="list.sort('points')">Pts{{ list.sortIndicator('points') }}</th>
        </tr>
      </thead>
      <tbody>
        @for (row of list.result()?.data ?? []; track row.teamId) {
          <tr>
            <td>{{ row.position }}</td>
            <td><a [routerLink]="['/teams', row.teamId]">{{ row.teamName }}</a></td>
            <td>{{ row.played }}</td><td>{{ row.won }}</td><td>{{ row.drawn }}</td><td>{{ row.lost }}</td>
            <td>{{ row.goalsFor }}</td><td>{{ row.goalsAgainst }}</td>
            <td>{{ row.goalDifference }}</td>
            <td><strong>{{ row.points }}</strong></td>
          </tr>
        } @empty {
          <tr><td colspan="10">{{ list.loading() ? 'Loading…' : 'No teams yet.' }}</td></tr>
        }
      </tbody>
    </table>
    <app-pager [page]="list.result()" (pageChange)="list.goTo($event)" (sizeChange)="list.setPageSize($event)" />
  `,
})
export class StandingsPage {
  private readonly api = inject(ApiService);
  protected readonly list = new ListState<StandingRow>(q => this.api.getStandings(q));

  constructor() {
    this.list.load();
  }
}
