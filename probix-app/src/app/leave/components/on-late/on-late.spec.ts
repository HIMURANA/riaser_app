import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OnLate } from './on-late';

describe('OnLate', () => {
    let component: OnLate;
    let fixture: ComponentFixture<OnLate>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [OnLate]
        }).compileComponents();

        fixture = TestBed.createComponent(OnLate);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
