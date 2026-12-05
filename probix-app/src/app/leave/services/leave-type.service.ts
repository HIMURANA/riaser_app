import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { LeaveType, LeaveTypeRequest } from '../models/leave.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class LeaveTypeService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/LeaveType/${path}` : `${API_BASE}/LeaveType`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<{ success: boolean; data: LeaveType[] }> {
        return this.http.get<{ success: boolean; data: LeaveType[] }>(this.apiUrl());
    }

    getById(id: number): Observable<{ success: boolean; data: LeaveType }> {
        return this.http.get<{ success: boolean; data: LeaveType }>(this.apiUrl(`${id}`));
    }

    add(dto: LeaveTypeRequest): Observable<{ success: boolean; data: LeaveType }> {
        // Backend: [HttpPut()] on /api/LeaveType
        return this.http.put<{ success: boolean; data: LeaveType }>(this.apiUrl(), dto);
    }

    update(id: number, dto: LeaveTypeRequest): Observable<{ success: boolean; data: LeaveType }> {
        // Backend: [HttpPatch()] on /api/LeaveType
        return this.http.patch<{ success: boolean; data: LeaveType }>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<any> {
        return this.http.delete(this.apiUrl(`${id}`));
    }
}
