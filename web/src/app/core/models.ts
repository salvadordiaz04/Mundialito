export interface PagedResponse<T> {
  data: T[];
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
  totalPages: number;
}

export interface PageQuery {
  pageNumber: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

export interface Team {
  id: string;
  name: string;
  city: string | null;
  playerCount: number;
  createdAtUtc: string;
}

export type Position = 'Goalkeeper' | 'Defender' | 'Midfielder' | 'Forward';
export const POSITIONS: Position[] = ['Goalkeeper', 'Defender', 'Midfielder', 'Forward'];

export interface Player {
  id: string;
  teamId: string;
  teamName: string;
  firstName: string;
  lastName: string;
  shirtNumber: number;
  position: Position;
  goals: number;
}

export type MatchStatus = 'Scheduled' | 'Finished';

export interface Match {
  id: string;
  homeTeamId: string;
  homeTeamName: string;
  awayTeamId: string;
  awayTeamName: string;
  scheduledAtUtc: string;
  venue: string | null;
  status: MatchStatus;
  homeGoals: number | null;
  awayGoals: number | null;
}

export interface MatchGoal {
  playerId: string;
  playerName: string;
  teamId: string;
  teamName: string;
  minute: number;
}

export interface MatchDetails {
  match: Match;
  goals: MatchGoal[];
}

export interface StandingRow {
  position: number;
  teamId: string;
  teamName: string;
  played: number;
  won: number;
  drawn: number;
  lost: number;
  goalsFor: number;
  goalsAgainst: number;
  goalDifference: number;
  points: number;
}

export interface TopScorer {
  rank: number;
  playerId: string;
  playerName: string;
  teamId: string;
  teamName: string;
  goals: number;
}

export interface GoalInput {
  playerId: string;
  teamId: string;
  minute: number;
}

export interface CreatedResponse {
  id: string;
}
