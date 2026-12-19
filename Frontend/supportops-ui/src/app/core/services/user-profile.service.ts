import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { UserProfile, UpdateUserProfileRequest } from '../models/UserProfile';
import { API_BASE_URL } from './api-base-url';

@Injectable({
  providedIn: 'root',
})
export class UserProfileService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${inject(API_BASE_URL)}/api/users`;

  getMyProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${this.apiUrl}/me`);
  }

  updateMyProfile(request: UpdateUserProfileRequest): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/me`, request);
  }

  changePassword(request: {
    currentPassword: string;
    newPassword: string;
    confirmNewPassword: string;
  }): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/me/change-password`, request);
  }
}
