import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CreatedResponse, GoalInput, Match, MatchDetails, PageQuery, PagedResponse,
  Player, Position, StandingRow, Team, TopScorer,
} from './models';

type Params = Record<string, string | number | null | undefined>;

/**
 * Thin typed client for the Mundialito API. Components never build URLs or headers themselves.
 * POST calls take an idempotency key: the caller creates it once per form submission
 * and reuses it if the user retries, so a retry never creates duplicates.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  // Teams
  getTeams(page: PageQuery, filters: { name?: string; city?: string } = {}): Observable<PagedResponse<Team>> {
    return this.http.get<PagedResponse<Team>>(`${this.base}/teams`, { params: toParams({ ...page, ...filters }) });
  }
  getTeam(id: string): Observable<Team> {
    return this.http.get<Team>(`${this.base}/teams/${id}`);
  }
  createTeam(body: { name: string; city?: string | null }, idempotencyKey: string): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(`${this.base}/teams`, body, { headers: idem(idempotencyKey) });
  }
  deleteTeam(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/teams/${id}`);
  }

  // Players
  getPlayers(page: PageQuery, filters: { teamId?: string; name?: string; position?: string } = {}): Observable<PagedResponse<Player>> {
    return this.http.get<PagedResponse<Player>>(`${this.base}/players`, { params: toParams({ ...page, ...filters }) });
  }
  createPlayer(
    teamId: string,
    body: { firstName: string; lastName: string; shirtNumber: number; position: Position },
    idempotencyKey: string,
  ): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(`${this.base}/teams/${teamId}/players`, body, { headers: idem(idempotencyKey) });
  }

  // Matches
  getMatches(
    page: PageQuery,
    filters: { dateFrom?: string; dateTo?: string; teamId?: string; status?: string } = {},
  ): Observable<PagedResponse<Match>> {
    return this.http.get<PagedResponse<Match>>(`${this.base}/matches`, { params: toParams({ ...page, ...filters }) });
  }
  getMatch(id: string): Observable<MatchDetails> {
    return this.http.get<MatchDetails>(`${this.base}/matches/${id}`);
  }
  scheduleMatch(
    body: { homeTeamId: string; awayTeamId: string; scheduledAtUtc: string; venue?: string | null },
    idempotencyKey: string,
  ): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(`${this.base}/matches`, body, { headers: idem(idempotencyKey) });
  }
  registerResult(
    matchId: string,
    body: { homeGoals: number; awayGoals: number; goals: GoalInput[] },
    idempotencyKey: string,
  ): Observable<unknown> {
    return this.http.post(`${this.base}/matches/${matchId}/result`, body, { headers: idem(idempotencyKey) });
  }

  // Tournament
  getStandings(page: PageQuery): Observable<PagedResponse<StandingRow>> {
    return this.http.get<PagedResponse<StandingRow>>(`${this.base}/standings`, { params: toParams({ ...page }) });
  }
  getTopScorers(page: PageQuery, filters: { teamId?: string } = {}): Observable<PagedResponse<TopScorer>> {
    return this.http.get<PagedResponse<TopScorer>>(`${this.base}/top-scorers`, { params: toParams({ ...page, ...filters }) });
  }
}

function idem(key: string): HttpHeaders {
  return new HttpHeaders({ 'Idempotency-Key': key });
}

function toParams(values: Params): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(values)) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}
