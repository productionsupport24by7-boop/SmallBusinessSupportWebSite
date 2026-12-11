import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { SitePage, SitePageInput } from '../models/site-content';
import { API_BASE_URL } from './api-base-url';

@Injectable({ providedIn: 'root' })
export class SiteContentService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${inject(API_BASE_URL)}/api/site-content`;

  getPublishedPages(): Observable<SitePage[]> {
    return this.http.get<SitePage[]>(this.apiUrl);
  }

  getPublishedPage(slug: string): Observable<SitePage> {
    return this.http.get<SitePage>(`${this.apiUrl}/${encodeURIComponent(slug)}`);
  }

  getAdminPages(): Observable<SitePage[]> {
    return this.http.get<SitePage[]>(`${this.apiUrl}/admin`);
  }

  getAdminPage(id: number): Observable<SitePage> {
    return this.http.get<SitePage>(`${this.apiUrl}/admin/${id}`);
  }

  createPage(page: SitePageInput): Observable<SitePage> {
    return this.http.post<SitePage>(this.apiUrl, page);
  }

  updatePage(id: number, page: SitePageInput): Observable<SitePage> {
    return this.http.put<SitePage>(`${this.apiUrl}/${id}`, page);
  }

  deletePage(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
