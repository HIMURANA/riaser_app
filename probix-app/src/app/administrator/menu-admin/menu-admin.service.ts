import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';

export interface MenuGroupRow {
    id: number;
    name: string | null;
    icon: string | null;
    content_key: string | null;
    serial_no: number;
    menu_count: number;
}

export interface MenuRow {
    id: number;
    name: string | null;
    icon: string | null;
    content_key: string | null;
    route: string | null;
    group_id: number;
    group_name: string | null;
    parent_id: number;
    serial_no: number;
    is_menu: boolean;
    is_folder: boolean;
    granted_roles: number;
    used_by_code: boolean;
}

export interface MenuGroupSave {
    id?: number | null;
    name?: string;
    icon?: string;
    content_key?: string;
    serial_no?: number;
}

export interface MenuSave {
    id?: number | null;
    name?: string;
    icon?: string;
    content_key?: string;
    route?: string;
    group_id?: number;
    parent_id?: number;
    serial_no?: number;
    is_menu?: boolean;
}

export interface SaveResult {
    success: boolean;
    message?: string;
    data?: { id: number };
}

/** api/menu-admin: menu groups (menu_group_management) and menus (menu_management). */
@Injectable({ providedIn: 'root' })
export class MenuAdminService {
    private readonly http = inject(HttpClient);
    private readonly api = `${environment.apiBaseUrl}/menu-admin`;

    groups(): Observable<ApiResponse<MenuGroupRow[]>> {
        return this.http.get<ApiResponse<MenuGroupRow[]>>(`${this.api}/groups`);
    }

    saveGroup(body: MenuGroupSave): Observable<SaveResult> {
        return body.id ? this.http.patch<SaveResult>(`${this.api}/groups`, body) : this.http.put<SaveResult>(`${this.api}/groups`, body);
    }

    deleteGroup(id: number): Observable<SaveResult> {
        return this.http.delete<SaveResult>(`${this.api}/groups/${id}`);
    }

    menus(): Observable<ApiResponse<MenuRow[]>> {
        return this.http.get<ApiResponse<MenuRow[]>>(`${this.api}/menus`);
    }

    saveMenu(body: MenuSave): Observable<SaveResult> {
        return body.id ? this.http.patch<SaveResult>(`${this.api}/menus`, body) : this.http.put<SaveResult>(`${this.api}/menus`, body);
    }

    deleteMenu(id: number): Observable<SaveResult> {
        return this.http.delete<SaveResult>(`${this.api}/menus/${id}`);
    }
}
