import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class AttachmentService {
    apiUrl = (path: string) => `${API_BASE}/attachment/${path}`;

    constructor(private http: HttpClient) {}

    upload(payload: FormData): Observable<any> {
        return this.http.post(this.apiUrl('upload'), payload);
    }

    uploadImageVedio(payload: FormData): Observable<any> {
        return this.http.post(this.apiUrl('upload/imagevideo'), payload);
    }
}
