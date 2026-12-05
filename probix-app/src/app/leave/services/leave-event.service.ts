import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

export type LeaveEvent = 'approved' | 'rejected' | 'cancelled' | 'assignment-accepted' | 'assignment-rejected';

export interface LeaveEventPayload {
    event: LeaveEvent;
    leaveId?: number;
    userId?: number;
}

/**
 * Shared event bus for leave state changes across components.
 * When HR approves/rejects a leave, this service broadcasts the event
 * so that any open LeaveOverview component can reload its data.
 */
@Injectable({ providedIn: 'root' })
export class LeaveEventService {
    private _event$ = new Subject<LeaveEventPayload>();

    /** Emit a leave change event (approve/reject/cancel) */
    emit(payload: LeaveEventPayload): void {
        this._event$.next(payload);
    }

    /** Observable all components can subscribe to */
    get events$() {
        return this._event$.asObservable();
    }
}
