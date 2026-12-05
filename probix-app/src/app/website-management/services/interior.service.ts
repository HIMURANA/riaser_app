import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Interior, InteriorRequest, InteriorInfo, InteriorInfoRequest, WhatWeProvide, WhatWeProvideRequest, InteriorFaq, InteriorFaqRequest, InteriorGallery, InteriorGalleryRequest, JustCallAway, JustCallAwayRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class InteriorService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Interior/${path}` : `${API_BASE}/Interior`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<Interior[]>> {
        return this.http.get<ApiResponse<Interior[]>>(this.apiUrl());
    }
    add(dto: InteriorRequest): Observable<ApiResponse<Interior>> {
        return this.http.put<ApiResponse<Interior>>(this.apiUrl(), dto);
    }
    update(dto: InteriorRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class InteriorInfoService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/InteriorInfo/${path}` : `${API_BASE}/InteriorInfo`);
    constructor(private http: HttpClient) {}
    getAll(interiorId?: number): Observable<ApiResponse<InteriorInfo[]>> {
        const url = interiorId ? `${this.apiUrl()}?interiorId=${interiorId}` : this.apiUrl();
        return this.http.get<ApiResponse<InteriorInfo[]>>(url);
    }
    add(dto: InteriorInfoRequest): Observable<ApiResponse<InteriorInfo>> {
        return this.http.put<ApiResponse<InteriorInfo>>(this.apiUrl(), dto);
    }
    update(dto: InteriorInfoRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class WhatWeProvideService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/WhatWeProvide/${path}` : `${API_BASE}/WhatWeProvide`);
    constructor(private http: HttpClient) {}
    getAll(interiorId?: number): Observable<ApiResponse<WhatWeProvide[]>> {
        const url = interiorId ? `${this.apiUrl()}?interiorId=${interiorId}` : this.apiUrl();
        return this.http.get<ApiResponse<WhatWeProvide[]>>(url);
    }
    add(dto: WhatWeProvideRequest): Observable<ApiResponse<WhatWeProvide>> {
        return this.http.put<ApiResponse<WhatWeProvide>>(this.apiUrl(), dto);
    }
    update(dto: WhatWeProvideRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class InteriorFaqService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/InteriorFaq/${path}` : `${API_BASE}/InteriorFaq`);
    constructor(private http: HttpClient) {}
    getAll(interiorId?: number): Observable<ApiResponse<InteriorFaq[]>> {
        const url = interiorId ? `${this.apiUrl()}?interiorId=${interiorId}` : this.apiUrl();
        return this.http.get<ApiResponse<InteriorFaq[]>>(url);
    }
    add(dto: InteriorFaqRequest): Observable<ApiResponse<InteriorFaq>> {
        return this.http.put<ApiResponse<InteriorFaq>>(this.apiUrl(), dto);
    }
    update(dto: InteriorFaqRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class InteriorGalleryService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/InteriorGallery/${path}` : `${API_BASE}/InteriorGallery`);
    constructor(private http: HttpClient) {}
    getAll(interiorId?: number): Observable<ApiResponse<InteriorGallery[]>> {
        const url = interiorId ? `${this.apiUrl()}?interiorId=${interiorId}` : this.apiUrl();
        return this.http.get<ApiResponse<InteriorGallery[]>>(url);
    }
    add(dto: InteriorGalleryRequest): Observable<ApiResponse<InteriorGallery>> {
        return this.http.put<ApiResponse<InteriorGallery>>(this.apiUrl(), dto);
    }
    update(dto: InteriorGalleryRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class JustCallAwayService {
    apiUrl = `${API_BASE}/JustCallAway`;
    constructor(private http: HttpClient) {}
    get(interiorId: number): Observable<ApiResponse<JustCallAway | null>> {
        return this.http.get<ApiResponse<JustCallAway | null>>(`${this.apiUrl}?interiorId=${interiorId}`);
    }
    save(dto: JustCallAwayRequest): Observable<ApiResponse<JustCallAway>> {
        return this.http.put<ApiResponse<JustCallAway>>(this.apiUrl, dto);
    }
}
