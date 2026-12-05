import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { GalleryAlbum, GalleryAlbumRequest, AboutUsGallery, AboutUsGalleryRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class GalleryAlbumService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/GalleryAlbum/${path}` : `${API_BASE}/GalleryAlbum`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<GalleryAlbum[]>> {
        return this.http.get<ApiResponse<GalleryAlbum[]>>(this.apiUrl());
    }
    add(dto: GalleryAlbumRequest): Observable<ApiResponse<GalleryAlbum>> {
        return this.http.put<ApiResponse<GalleryAlbum>>(this.apiUrl(), dto);
    }
    update(dto: GalleryAlbumRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class AboutUsGalleryService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/AboutUsGallery/${path}` : `${API_BASE}/AboutUsGallery`);
    constructor(private http: HttpClient) {}
    getAll(albumId?: number): Observable<ApiResponse<AboutUsGallery[]>> {
        const url = albumId ? `${this.apiUrl()}?albumId=${albumId}` : this.apiUrl();
        return this.http.get<ApiResponse<AboutUsGallery[]>>(url);
    }
    add(dto: AboutUsGalleryRequest): Observable<ApiResponse<AboutUsGallery>> {
        return this.http.put<ApiResponse<AboutUsGallery>>(this.apiUrl(), dto);
    }
    update(dto: AboutUsGalleryRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
