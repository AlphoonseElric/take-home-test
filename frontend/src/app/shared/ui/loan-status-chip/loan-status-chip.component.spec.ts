import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LoanStatusChipComponent } from './loan-status-chip.component';

describe('LoanStatusChipComponent', () => {
  let fixture: ComponentFixture<LoanStatusChipComponent>;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [LoanStatusChipComponent] });
    fixture = TestBed.createComponent(LoanStatusChipComponent);
  });

  it('renders "Active" without the paid styling class', () => {
    fixture.componentRef.setInput('status', 'active');
    fixture.detectChanges();

    const span: HTMLElement = fixture.nativeElement.querySelector('.chip');
    expect(span.textContent?.trim()).toBe('Active');
    expect(span.classList).not.toContain('chip--paid');
  });

  it('renders "Paid" with the paid styling class', () => {
    fixture.componentRef.setInput('status', 'paid');
    fixture.detectChanges();

    const span: HTMLElement = fixture.nativeElement.querySelector('.chip');
    expect(span.textContent?.trim()).toBe('Paid');
    expect(span.classList).toContain('chip--paid');
  });
});
