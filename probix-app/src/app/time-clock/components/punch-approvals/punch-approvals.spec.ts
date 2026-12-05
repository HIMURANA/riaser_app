import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PunchApprovals } from './punch-approvals';

describe('PunchApprovals', () => {
    let component: PunchApprovals;
    let fixture: ComponentFixture<PunchApprovals>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [PunchApprovals]
        }).compileComponents();

        fixture = TestBed.createComponent(PunchApprovals);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
