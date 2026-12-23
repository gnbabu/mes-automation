import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TestDataPoolGridComponent } from './test-data-pool-grid.component';

describe('TestDataPoolGridComponent', () => {
  let component: TestDataPoolGridComponent;
  let fixture: ComponentFixture<TestDataPoolGridComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestDataPoolGridComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestDataPoolGridComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
