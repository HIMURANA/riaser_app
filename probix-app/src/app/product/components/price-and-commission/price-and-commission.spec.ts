import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PriceAndCommission } from './price-and-commission';

describe('PriceAndCommission', () => {
    let component: PriceAndCommission;
    let fixture: ComponentFixture<PriceAndCommission>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [PriceAndCommission]
        }).compileComponents();

        fixture = TestBed.createComponent(PriceAndCommission);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
