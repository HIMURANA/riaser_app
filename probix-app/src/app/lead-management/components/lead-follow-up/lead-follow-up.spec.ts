import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LeadFollowUp } from './lead-follow-up';

describe('LeadFollowUp', () => {
    let component: LeadFollowUp;
    let fixture: ComponentFixture<LeadFollowUp>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [LeadFollowUp]
        }).compileComponents();

        fixture = TestBed.createComponent(LeadFollowUp);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
