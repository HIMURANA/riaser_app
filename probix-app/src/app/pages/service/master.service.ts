import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse, Area, City, Zone } from '@/store/master/master.interface';

/** Body of PUT/PATCH /Area (snake_case, as the API expects). */
export interface AreaPayload {
    name: string;
    name_bn: string;
    serial_no: number;
    city_id: number;
}

/** Body of PUT/PATCH /Zone (snake_case, as the API expects). */
export interface ZonePayload {
    name: string;
    name_bn: string;
    serial_no: number;
    area_id: number;
}

export interface DeveloperCompany {
    id?: number;
    name?: string;
    nameBn?: string;
    NameBn?: string;
    isActive?: boolean;
}

@Injectable({
    providedIn: 'root'
})
export class MasterService {
    private devCompUrl = `${environment.apiBaseUrl}/DeveloperCompany`;
    private areaUrl = `${environment.apiBaseUrl}/Area`;
    private zoneUrl = `${environment.apiBaseUrl}/Zone`;
    private cityUrl = `${environment.apiBaseUrl}/City`;

    constructor(private http: HttpClient) {}

    getDeveloperCompanies(): Observable<any> {
        return this.http.get<any>(this.devCompUrl);
    }

    addDeveloperCompany(data: DeveloperCompany): Observable<any> {
        return this.http.put<any>(this.devCompUrl, data);
    }

    updateDeveloperCompany(data: DeveloperCompany): Observable<any> {
        return this.http.patch<any>(this.devCompUrl, data);
    }

    deleteDeveloperCompany(id: number): Observable<any> {
        return this.http.delete<any>(`${this.devCompUrl}/${id}`);
    }

    // ---- Area ----------------------------------------------------------------------------------
    getAreas(): Observable<ApiResponse<Area[]>> {
        return this.http.get<ApiResponse<Area[]>>(this.areaUrl);
    }

    addArea(data: AreaPayload): Observable<ApiResponse<Area>> {
        return this.http.put<ApiResponse<Area>>(this.areaUrl, data);
    }

    updateArea(data: AreaPayload & { id: number }): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.areaUrl, data);
    }

    deleteArea(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(`${this.areaUrl}/${id}`);
    }

    // ---- Zone ----------------------------------------------------------------------------------
    getZones(): Observable<ApiResponse<Zone[]>> {
        return this.http.get<ApiResponse<Zone[]>>(this.zoneUrl);
    }

    addZone(data: ZonePayload): Observable<ApiResponse<Zone>> {
        return this.http.put<ApiResponse<Zone>>(this.zoneUrl, data);
    }

    updateZone(data: ZonePayload & { id: number }): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.zoneUrl, data);
    }

    deleteZone(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(`${this.zoneUrl}/${id}`);
    }

    getCities(): Observable<ApiResponse<City[]>> {
        return this.http.get<ApiResponse<City[]>>(this.cityUrl);
    }
}
