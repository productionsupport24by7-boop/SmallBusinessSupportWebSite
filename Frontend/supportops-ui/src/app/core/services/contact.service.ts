import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { ContactRequest } from '../models/contact-request';
import { ContactResponse } from '../models/contact-response';
import { API_BASE_URL } from './api-base-url';

@Injectable({
  providedIn: 'root'
})
export class ContactService {

  private http = inject(HttpClient);

  private apiUrl = `${inject(API_BASE_URL)}/api/contact`;

  create(request: ContactRequest): Observable<any> {

    return this.http.post(this.apiUrl, request);

  }
  getAll(){
        //console.log("getAll() called in ContactService");
    return this.http.get<ContactResponse[] >(this.apiUrl);

  }

}
