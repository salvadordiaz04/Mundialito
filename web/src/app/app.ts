import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header>
      <strong>⚽ Mundialito</strong>
      <nav>
        <a routerLink="/standings" routerLinkActive="active">Standings</a>
        <a routerLink="/matches" routerLinkActive="active">Matches</a>
        <a routerLink="/teams" routerLinkActive="active">Teams</a>
        <a routerLink="/scorers" routerLinkActive="active">Top scorers</a>
      </nav>
    </header>
    <main>
      <router-outlet />
    </main>
  `,
})
export class App {}
