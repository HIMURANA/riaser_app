import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TimeClockSettings } from './time-clock-settings';

describe('TimeClockSettings', () => {
    let component: TimeClockSettings;
    let fixture: ComponentFixture<TimeClockSettings>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [TimeClockSettings]
        }).compileComponents();

        fixture = TestBed.createComponent(TimeClockSettings);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
