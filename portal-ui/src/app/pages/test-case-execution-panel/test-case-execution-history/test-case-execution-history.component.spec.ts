import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TestCaseExecutionHistoryComponent } from './test-case-execution-history.component';

describe('TestCaseExecutionHistoryComponent', () => {
  let component: TestCaseExecutionHistoryComponent;
  let fixture: ComponentFixture<TestCaseExecutionHistoryComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestCaseExecutionHistoryComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestCaseExecutionHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
