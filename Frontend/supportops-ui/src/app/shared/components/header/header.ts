import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../../core/services/auth';
import { SitePage } from '../../../core/models/site-content';
import { SiteContentService } from '../../../core/services/site-content.service';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, MatIconModule],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class Header implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly contentService = inject(SiteContentService);
  private readonly changeDetector = inject(ChangeDetectorRef);

  pages: SitePage[] = [];
  navigationError: string | null = null;
  menuOpen = false;

  ngOnInit(): void {
    this.contentService.getPublishedPages().subscribe({
      next: (pages) => {
        this.pages = pages;
        this.navigationError = null;
        this.changeDetector.markForCheck();
      },
      error: () => {
        this.navigationError = 'Page navigation is temporarily unavailable.';
        this.changeDetector.markForCheck();
      },
    });
  }

  pageRoute(slug: string): string {
    return slug === 'home' ? '/' : `/${slug}`;
  }

  navigationLabel(page: SitePage): string {
    const labels: Record<string, string> = {
      home: 'Home',
      services: 'Services',
      about: 'About',
      contact: 'Contact',
    };

    return labels[page.slug] ?? page.title;
  }

  toggleMenu(): void {
    this.menuOpen = !this.menuOpen;
  }

  closeMenu(): void {
    this.menuOpen = false;
  }

  isLoggedIn(): boolean {
    return this.authService.isLoggedIn();
  }

  logout(): void {
    this.closeMenu();
    this.authService.logout();
    void this.router.navigate(['/']);
  }

  get canAccessDashboard(): boolean {
    return this.authService.hasAnyRole([
      'Admin',
      'PlatformAdmin',
      'OrganizationAdmin',
      'SupportLead',
      'SupportAgent',
      'Customer',
    ]);
  }

  get canManageSiteContent(): boolean {
    return this.authService.hasAnyRole([
      'Admin',
      'OrganizationAdmin',
      'PlatformAdmin',
    ]);
  }

  get canManageOrganizations(): boolean {
    return this.authService.hasAnyRole(['Admin', 'OrganizationAdmin', 'PlatformAdmin']);
  }

  toggleAuth() {
    if (this.isLoggedIn()) {
      this.logout();
    } else {
      void this.router.navigate(['/login']);
    }
  }
}
