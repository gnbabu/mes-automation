import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TestCaseAssignmentUserHistoryComponent } from './test-case-assignment-user-history.component';

describe('TestCaseAssignmentUserHistoryComponent', () => {
  let component: TestCaseAssignmentUserHistoryComponent;
  let fixture: ComponentFixture<TestCaseAssignmentUserHistoryComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestCaseAssignmentUserHistoryComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestCaseAssignmentUserHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
