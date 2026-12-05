import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { BlogComment, BlogCommentUpdateRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class BlogCommentService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/BlogComment/${path}` : `${API_BASE}/BlogComment`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<BlogComment[]>> {
        return this.http.get<ApiResponse<BlogComment[]>>(this.apiUrl());
    }

    updateStatus(dto: BlogCommentUpdateRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
