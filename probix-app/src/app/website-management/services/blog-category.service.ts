import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { BlogCategory, BlogCategoryRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class BlogCategoryService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/BlogCategory/${path}` : `${API_BASE}/BlogCategory`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<BlogCategory[]>> {
        return this.http.get<ApiResponse<BlogCategory[]>>(this.apiUrl());
    }

    add(dto: BlogCategoryRequest): Observable<ApiResponse<BlogCategory>> {
        return this.http.put<ApiResponse<BlogCategory>>(this.apiUrl(), dto);
    }

    update(dto: BlogCategoryRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
