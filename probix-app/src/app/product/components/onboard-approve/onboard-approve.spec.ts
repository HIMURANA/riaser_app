import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OnboardApprove } from './onboard-approve';

describe('OnboardApprove', () => {
    let component: OnboardApprove;
    let fixture: ComponentFixture<OnboardApprove>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [OnboardApprove]
        }).compileComponents();

        fixture = TestBed.createComponent(OnboardApprove);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
