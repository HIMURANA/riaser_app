import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OnLeave } from './on-leave';

describe('OnLeave', () => {
    let component: OnLeave;
    let fixture: ComponentFixture<OnLeave>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [OnLeave]
        }).compileComponents();

        fixture = TestBed.createComponent(OnLeave);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
});
