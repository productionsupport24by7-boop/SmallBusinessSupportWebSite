import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { SitePage } from '../../../core/models/site-content';
import { SiteContentService } from '../../../core/services/site-content.service';

@Component({
  selector: 'app-site-page',
  standalone: true,
  imports: [MatButtonModule, MatCardModule, MatIconModule, RouterLink],
  templateUrl: './site-page.html',
  styleUrl: './site-page.css',
})
export class SitePageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly contentService = inject(SiteContentService);
  private readonly changeDetector = inject(ChangeDetectorRef);

  page: SitePage | null = null;
  loading = true;
  errorMessage: string | null = null;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const slug = this.route.snapshot.data['slug'] as string | undefined
        ?? params.get('slug');

      if (!slug) {
        this.loading = false;
        this.errorMessage = 'This page could not be loaded.';
        this.changeDetector.markForCheck();
        return;
      }

      this.loading = true;
      this.errorMessage = null;
      this.contentService.getPublishedPage(slug).subscribe({
        next: (page) => {
          this.page = page;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
        error: () => {
          this.page = null;
          this.errorMessage = 'This page is unavailable right now.';
          this.loading = false;
          this.changeDetector.markForCheck();
        },
      });
    });
  }

  internalPath(url: string | null): string | null {
    return url?.startsWith('/') && !url.startsWith('//') ? url : null;
  }
}
