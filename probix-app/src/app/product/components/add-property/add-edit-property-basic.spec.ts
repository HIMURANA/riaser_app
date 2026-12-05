import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AddEditPropertyBasic } from './add-edit-property-basic';

describe('AddEditPropertyBasic', () => {
    let component: AddEditPropertyBasic;
    let fixture: ComponentFixture<AddEditPropertyBasic>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [AddEditPropertyBasic]
        }).compileComponents();

        fixture = TestBed.createComponent(AddEditPropertyBasic);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
