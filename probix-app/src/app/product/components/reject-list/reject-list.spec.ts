import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RejectList } from './reject-list';

describe('RejectList', () => {
    let component: RejectList;
    let fixture: ComponentFixture<RejectList>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [RejectList]
        }).compileComponents();

        fixture = TestBed.createComponent(RejectList);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
