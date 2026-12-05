import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LeadOverview } from './lead-overview';

describe('LeadOverview', () => {
    let component: LeadOverview;
    let fixture: ComponentFixture<LeadOverview>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [LeadOverview]
        }).compileComponents();

        fixture = TestBed.createComponent(LeadOverview);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
