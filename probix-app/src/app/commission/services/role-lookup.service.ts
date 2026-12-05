import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Role } from '../models/commission.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class RoleLookupService {
    constructor(private http: HttpClient) {}

    getAll(): Observable<{ success: boolean; data: Role[] }> {
        return this.http.get<{ success: boolean; data: Role[] }>(`${API_BASE}/Role`);
    }
}
