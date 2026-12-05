import { ComponentFixture, TestBed } from '@angular/core/testing';

import { FollowUpProperty } from './follow-up-property';

describe('FollowUpProperty', () => {
    let component: FollowUpProperty;
    let fixture: ComponentFixture<FollowUpProperty>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [FollowUpProperty]
        }).compileComponents();

        fixture = TestBed.createComponent(FollowUpProperty);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
