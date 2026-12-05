import { environment } from '@/environments/environment';

/** Product name shown in the demo build ("Leonis HR" by default, "Leonis CRM" in the CRM demo build). */
export const demoName: string = (environment as { demoName?: string }).demoName ?? 'Leonis HR';

/** True only in the CRM demo build: HR widgets (attendance, time clock, leave) are hidden on the dashboard there. */
export const isCrmDemo: boolean = environment.demo && demoName === 'Leonis CRM';
