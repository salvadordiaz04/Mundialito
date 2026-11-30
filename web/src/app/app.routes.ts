import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'standings' },
  { path: 'standings', title: 'Standings', loadComponent: () => import('./features/standings.page').then(m => m.StandingsPage) },
  { path: 'scorers', title: 'Top scorers', loadComponent: () => import('./features/scorers.page').then(m => m.ScorersPage) },
  { path: 'teams', title: 'Teams', loadComponent: () => import('./features/teams.page').then(m => m.TeamsPage) },
  { path: 'teams/:id', title: 'Team', loadComponent: () => import('./features/team-detail.page').then(m => m.TeamDetailPage) },
  { path: 'matches', title: 'Matches', loadComponent: () => import('./features/matches.page').then(m => m.MatchesPage) },
  { path: 'matches/:id', title: 'Match', loadComponent: () => import('./features/match-detail.page').then(m => m.MatchDetailPage) },
  { path: '**', redirectTo: 'standings' },
];
