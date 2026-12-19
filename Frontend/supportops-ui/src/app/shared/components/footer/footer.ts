import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SitePage } from '../../../core/models/site-content';
import { SiteContentService } from '../../../core/services/site-content.service';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './footer.html',
  styleUrl: './footer.css',
})
export class Footer implements OnInit {
  private readonly contentService = inject(SiteContentService);
  private readonly changeDetector = inject(ChangeDetectorRef);
  pages: SitePage[] = [];
  navigationError: string | null = null;
  readonly currentYear = new Date().getFullYear();

  ngOnInit(): void {
    this.contentService.getPublishedPages().subscribe({
      next: (pages) => {
        this.pages = pages;
        this.navigationError = null;
        this.changeDetector.markForCheck();
      },
      error: () => {
        this.navigationError = 'Site links are temporarily unavailable.';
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
}
