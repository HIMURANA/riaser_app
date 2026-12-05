export type NotificationType = 'LeadAssigned' | 'ProductAssigned' | 'LeaveRequested' | 'LeaveApproved' | 'LeaveRejected' | 'Notice';

export interface AppNotification {
    id: number;
    userId: number;
    type: NotificationType;
    title: string;
    message: string;
    link?: string | null;
    relatedId?: number | null;
    isRead: boolean;
    readAt?: number | null;
    createdAt?: number | null;
}
