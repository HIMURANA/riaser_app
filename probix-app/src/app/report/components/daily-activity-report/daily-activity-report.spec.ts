import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DailyActivityReport } from './daily-activity-report';

describe('DailyActivityReport', () => {
    let component: DailyActivityReport;
    let fixture: ComponentFixture<DailyActivityReport>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [DailyActivityReport]
        }).compileComponents();

        fixture = TestBed.createComponent(DailyActivityReport);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
