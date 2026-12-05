import { ComponentFixture, TestBed } from '@angular/core/testing';

import { FeatureAndAmenities } from './feature-and-amenities';

describe('FeatureAndAmenities', () => {
    let component: FeatureAndAmenities;
    let fixture: ComponentFixture<FeatureAndAmenities>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [FeatureAndAmenities]
        }).compileComponents();

        fixture = TestBed.createComponent(FeatureAndAmenities);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
