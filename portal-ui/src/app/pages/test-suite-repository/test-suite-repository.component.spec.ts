import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TestSuiteRepositoryComponent } from './test-suite-repository.component';


describe('TestSuiteRepositoryComponent', () => {
  let component: TestSuiteRepositoryComponent;
  let fixture: ComponentFixture<TestSuiteRepositoryComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestSuiteRepositoryComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TestSuiteRepositoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
