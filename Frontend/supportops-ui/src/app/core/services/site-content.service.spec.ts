import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { API_BASE_URL } from './api-base-url';
import { SiteContentService } from './site-content.service';
import { SitePageInput } from '../models/site-content';

describe('SiteContentService', () => {
  let service: SiteContentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
      ],
    });
    service = TestBed.inject(SiteContentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads published pages and a published page by slug', () => {
    service.getPublishedPages().subscribe((pages) => expect(pages).toEqual([]));
    http.expectOne({ method: 'GET', url: '/api/site-content' }).flush([]);

    service.getPublishedPage('help-center').subscribe((page) =>
      expect(page.slug).toBe('help-center'),
    );
    http
      .expectOne({ method: 'GET', url: '/api/site-content/help-center' })
      .flush({ slug: 'help-center' });
  });

  it('uses the admin CRUD endpoints with the supplied page content', () => {
    const input: SitePageInput = {
      slug: 'help-center',
      title: 'Help center',
      subtitle: '',
      body: 'Helpful information',
      actionLabel: null,
      actionUrl: null,
      isPublished: false,
      sortOrder: 1,
      sections: [],
    };

    service.getAdminPages().subscribe();
    http.expectOne({ method: 'GET', url: '/api/site-content/admin' }).flush([]);

    service.getAdminPage(7).subscribe();
    http.expectOne({ method: 'GET', url: '/api/site-content/admin/7' }).flush({});

    service.createPage(input).subscribe();
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/site-content' &&
      request.body.slug === 'help-center',
    ).flush({});

    service.updatePage(7, input).subscribe();
    http.expectOne((request) =>
      request.method === 'PUT' &&
      request.url === '/api/site-content/7' &&
      request.body.isPublished === false,
    ).flush({});

    service.deletePage(7).subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/site-content/7' }).flush(null);
  });
});
