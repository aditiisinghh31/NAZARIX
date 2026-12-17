import { Routes } from '@angular/router';
import { adminGuard } from './guards/admin.guard';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'overview' },
  {
    path: 'overview',
    loadComponent: () =>
      import('./components/overview/overview.component').then(m => m.OverviewComponent)
  },
  {
    path: 'scanner',
    loadComponent: () =>
      import('./components/scanner/smart-scanner.component').then(m => m.SmartScannerComponent)
  },
  {
    path: 'visual-truth-lens',
    loadComponent: () =>
      import('./components/visual-truth/visual-truth-lens.component').then(
        m => m.VisualTruthLensComponent
      )
  },
  {
    path: 'price-simulator',
    loadComponent: () =>
      import('./components/price-simulator/true-price-simulator.component').then(
        m => m.TruePriceSimulatorComponent
      )
  },
  {
    path: 'ethical-mirror',
    loadComponent: () =>
      import('./components/ethical-mirror/ethical-mirror.component').then(
        m => m.EthicalMirrorComponent
      )
  },
  {
    path: 'consumer-guardian',
    loadComponent: () =>
      import('./components/guardian/consumer-guardian.component').then(
        m => m.ConsumerGuardianComponent
      )
  },
  {
    path: 'evidence',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/evidence-studio/evidence-studio.component').then(
        m => m.EvidenceStudioComponent
      )
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./components/admin/admin.component').then(m => m.AdminComponent)
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./components/auth/login.component').then(m => m.LoginComponent)
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./components/auth/register.component').then(m => m.RegisterComponent)
  },
  { path: '**', redirectTo: 'overview' }
];
