import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PropertyMou } from './property-mou';

describe('PropertyMou', () => {
    let component: PropertyMou;
    let fixture: ComponentFixture<PropertyMou>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [PropertyMou]
        }).compileComponents();

        fixture = TestBed.createComponent(PropertyMou);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
