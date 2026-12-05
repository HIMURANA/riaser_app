import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OnboardRequest } from './onboard-request';

describe('OnboardRequest', () => {
    let component: OnboardRequest;
    let fixture: ComponentFixture<OnboardRequest>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [OnboardRequest]
        }).compileComponents();

        fixture = TestBed.createComponent(OnboardRequest);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
