import { Component } from '@angular/core';
import { RouterOutlet, RouterLink } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  template: `
    <header><a routerLink="/">Müşteri Aktarım Sistemi</a></header>
    <main><router-outlet /></main>
  `,
})
export class App {}