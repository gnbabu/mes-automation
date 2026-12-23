import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ExecutionFlowComponent } from './execution-flow.component';

describe('ExecutionFlowComponent', () => {
  let component: ExecutionFlowComponent;
  let fixture: ComponentFixture<ExecutionFlowComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExecutionFlowComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(ExecutionFlowComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
