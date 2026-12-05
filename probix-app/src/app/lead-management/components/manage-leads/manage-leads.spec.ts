import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ManageLeads } from './manage-leads';

describe('ManageLeads', () => {
    let component: ManageLeads;
    let fixture: ComponentFixture<ManageLeads>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [ManageLeads]
        }).compileComponents();

        fixture = TestBed.createComponent(ManageLeads);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
