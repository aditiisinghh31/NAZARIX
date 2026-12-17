import { Component, OnInit, computed, inject, signal } from '@angular/core';
import {
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet
} from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from './services/auth.service';
import { EvidenceStateService } from './services/evidence-state.service';
import { I18nService } from './services/i18n.service';

export interface NavItem {
  key: string;
  name: string;
  icon: string;
  route: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App implements OnInit {
  private readonly router = inject(Router);
  readonly auth = inject(AuthService);
  readonly evidenceState = inject(EvidenceStateService);
  readonly i18n = inject(I18nService);

  readonly activeSectionKey = signal('nav.overview');
  readonly activeSection = computed(() => this.i18n.t(this.activeSectionKey()));

  private readonly baseNavItems: NavItem[] = [
    { key: 'nav.overview', name: 'Overview', icon: '◈', route: '/overview' },
    { key: 'nav.scanner', name: 'Smart Scanner', icon: '⌕', route: '/scanner' },
    { key: 'nav.visualTruth', name: 'Visual Truth Lens', icon: '◎', route: '/visual-truth-lens' },
    { key: 'nav.priceSimulator', name: 'True Price Simulator', icon: '◇', route: '/price-simulator' },
    { key: 'nav.ethicalMirror', name: 'Ethical Mirror', icon: '◉', route: '/ethical-mirror' },
    { key: 'nav.consumerGuardian', name: 'Consumer Guardian', icon: '⬡', route: '/consumer-guardian' },
    { key: 'nav.evidenceStudio', name: 'Evidence Studio', icon: '▤', route: '/evidence' }
  ];

  readonly navItems = computed<NavItem[]>(() => {
    const items = [...this.baseNavItems];
    if (this.auth.hasRole('Admin') || this.auth.hasRole('Reviewer')) {
      items.push({ key: 'nav.adminConsole', name: 'Admin Console', icon: '⚙', route: '/admin' });
    }
    return items;
  });

  ngOnInit(): void {
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe(event => this.syncBreadcrumb(event.urlAfterRedirects));

    this.syncBreadcrumb(this.router.url);
    this.evidenceState.checkApiHealth();

    if (this.auth.isAuthenticated()) {
      this.evidenceState.loadEvidence();
    }
  }

  signOut(): void {
    this.auth.logout().subscribe({
      next: () => {
        this.evidenceState.resetSessionState();
        void this.router.navigate(['/overview']);
      }
    });
  }

  private syncBreadcrumb(url: string): void {
    const path = url.split('?')[0];
    if (path === '/login') {
      this.activeSectionKey.set('nav.signIn');
      return;
    }
    if (path === '/register') {
      this.activeSectionKey.set('nav.register');
      return;
    }
    if (path === '/admin') {
      this.activeSectionKey.set('nav.adminConsole');
      return;
    }

    const match = this.baseNavItems.find(item => item.route === path);
    this.activeSectionKey.set(match?.key ?? 'nav.overview');
  }
}
