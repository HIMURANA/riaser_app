import { Injectable } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { Resolve, ActivatedRouteSnapshot, Router } from '@angular/router';

import { Observable, of, EMPTY } from 'rxjs';
import { mergeMap } from 'rxjs/operators';

import { Lead } from '../models/lead.model';
import { LeadService } from './lead.service';
import { ApiResponse } from '@/store/master/master.interface';

@Injectable({ providedIn: 'root' })
export class LeadRoutingResolveService implements Resolve<Lead | null> {
    constructor(
        protected service: LeadService,
        protected router: Router
    ) {}

    resolve(route: ActivatedRouteSnapshot): Observable<Lead> | Observable<null> {
        const id = route.params['id'];
        if (id) {
            return this.service.find(id).pipe(
                mergeMap((res: ApiResponse<Lead>) => {
                    if (res.data) {
                        return of(res.data);
                    } else {
                        this.router.navigate(['404']);
                        return EMPTY;
                    }
                })
            );
        }
        return of(null);
    }
}
