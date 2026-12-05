import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LeadProgress } from './lead-progress';

describe('LeadProgress', () => {
    let component: LeadProgress;
    let fixture: ComponentFixture<LeadProgress>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [LeadProgress]
        }).compileComponents();

        fixture = TestBed.createComponent(LeadProgress);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
