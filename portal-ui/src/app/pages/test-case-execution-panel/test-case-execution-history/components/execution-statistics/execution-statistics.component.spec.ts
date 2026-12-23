import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ExecutionStatisticsComponent } from './execution-statistics.component';

describe('ExecutionStatisticsComponent', () => {
  let component: ExecutionStatisticsComponent;
  let fixture: ComponentFixture<ExecutionStatisticsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExecutionStatisticsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(ExecutionStatisticsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
