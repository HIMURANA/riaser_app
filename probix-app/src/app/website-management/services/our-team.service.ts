import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { OurTeam, OurTeamRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class OurTeamService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/OurTeam/${path}` : `${API_BASE}/OurTeam`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<OurTeam[]>> {
        return this.http.get<ApiResponse<OurTeam[]>>(this.apiUrl());
    }

    add(dto: OurTeamRequest): Observable<ApiResponse<OurTeam>> {
        return this.http.put<ApiResponse<OurTeam>>(this.apiUrl(), dto);
    }

    update(dto: OurTeamRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
