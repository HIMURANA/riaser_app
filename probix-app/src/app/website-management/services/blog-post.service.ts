import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { BlogPost, BlogPostRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class BlogPostService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/BlogPost/${path}` : `${API_BASE}/BlogPost`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<BlogPost[]>> {
        return this.http.get<ApiResponse<BlogPost[]>>(this.apiUrl());
    }

    add(dto: BlogPostRequest): Observable<ApiResponse<BlogPost>> {
        return this.http.put<ApiResponse<BlogPost>>(this.apiUrl(), dto);
    }

    update(dto: BlogPostRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
