import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PropertyMedia } from './property-media';

describe('PropertyMedia', () => {
    let component: PropertyMedia;
    let fixture: ComponentFixture<PropertyMedia>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [PropertyMedia]
        }).compileComponents();

        fixture = TestBed.createComponent(PropertyMedia);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
