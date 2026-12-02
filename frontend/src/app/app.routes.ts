import { Routes } from '@angular/router';
import { ImportsPage } from './imports.page';
import { DetailPage } from './detail.page';

export const routes: Routes = [
  { path: '', component: ImportsPage },
  { path: 'imports/:id', component: DetailPage },
  { path: '**', redirectTo: '' },
];