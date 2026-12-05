import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TestDataManagementV2Component } from './test-data-management-v2.component';

describe('TestDataManagementV2Component', () => {
  let component: TestDataManagementV2Component;
  let fixture: ComponentFixture<TestDataManagementV2Component>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestDataManagementV2Component]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestDataManagementV2Component);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
