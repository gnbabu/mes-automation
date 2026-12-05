import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TestSuiteDetailsComponent } from './test-suite-details.component';

describe('TestSuiteDetailsComponent', () => {
  let component: TestSuiteDetailsComponent;
  let fixture: ComponentFixture<TestSuiteDetailsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestSuiteDetailsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestSuiteDetailsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
