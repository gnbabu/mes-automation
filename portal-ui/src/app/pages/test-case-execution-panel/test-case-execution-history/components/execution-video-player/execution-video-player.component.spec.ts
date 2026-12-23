import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ExecutionVideoPlayerComponent } from './execution-video-player.component';

describe('ExecutionVideoPlayerComponent', () => {
  let component: ExecutionVideoPlayerComponent;
  let fixture: ComponentFixture<ExecutionVideoPlayerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExecutionVideoPlayerComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(ExecutionVideoPlayerComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
