import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Tender } from './tender';

describe('Tender', () => {
  let component: Tender;
  let fixture: ComponentFixture<Tender>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Tender]
    })
    .compileComponents();

    fixture = TestBed.createComponent(Tender);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
