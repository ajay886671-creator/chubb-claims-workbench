import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./features/dashboard/dashboard').then((m) => m.DashboardComponent),
  },
  {
    path: 'claims',
    loadComponent: () =>
      import('./features/claims/claims').then((m) => m.ClaimsComponent),
  },
  {
    path: 'claims/new',
    loadComponent: () =>
      import('./features/claim-new/claim-new').then((m) => m.ClaimNewComponent),
  },
  {
    path: 'claims/:id',
    loadComponent: () =>
      import('./features/claim-detail/claim-detail').then((m) => m.ClaimDetailComponent),
  },
  { path: '**', redirectTo: 'dashboard' },
];
