import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LeadKyc } from './lead-kyc';

describe('LeadKyc', () => {
    let component: LeadKyc;
    let fixture: ComponentFixture<LeadKyc>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [LeadKyc]
        }).compileComponents();

        fixture = TestBed.createComponent(LeadKyc);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
