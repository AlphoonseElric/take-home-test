import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { Loan } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';
import { PaymentDialogComponent } from './payment-dialog.component';

describe('PaymentDialogComponent', () => {
  let loanServiceSpy: jasmine.SpyObj<LoanService>;
  let dialogRefSpy: jasmine.SpyObj<MatDialogRef<PaymentDialogComponent, Loan | undefined>>;

  const loan: Loan = {
    id: 'loan-1',
    amount: 1000,
    currentBalance: 500,
    applicantName: 'Maria Silva',
    status: 'active',
    createdAtUtc: new Date().toISOString(),
  };

  function setup(): ComponentFixture<PaymentDialogComponent> {
    loanServiceSpy = jasmine.createSpyObj('LoanService', ['makePayment']);
    dialogRefSpy = jasmine.createSpyObj('MatDialogRef', ['close']);

    TestBed.configureTestingModule({
      imports: [PaymentDialogComponent],
      providers: [
        provideNoopAnimations(),
        { provide: LoanService, useValue: loanServiceSpy },
        { provide: MatDialogRef, useValue: dialogRefSpy },
        { provide: MAT_DIALOG_DATA, useValue: { loan } },
      ],
    });

    const fixture = TestBed.createComponent(PaymentDialogComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('does not submit when the amount exceeds the current balance', () => {
    const fixture = setup();
    fixture.componentInstance.form.setValue({ amount: 600 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.makePayment).not.toHaveBeenCalled();
  });

  it('does not submit a zero amount', () => {
    const fixture = setup();
    fixture.componentInstance.form.setValue({ amount: 0 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.makePayment).not.toHaveBeenCalled();
  });

  it('submits a valid payment and closes the dialog with the updated loan', () => {
    const fixture = setup();
    const updatedLoan: Loan = { ...loan, currentBalance: 300 };
    loanServiceSpy.makePayment.and.returnValue(of(updatedLoan));
    fixture.componentInstance.form.setValue({ amount: 200 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.makePayment).toHaveBeenCalledWith('loan-1', { amount: 200 });
    expect(dialogRefSpy.close).toHaveBeenCalledWith(updatedLoan);
  });

  it('shows the server error and re-enables the form on failure', () => {
    const fixture = setup();
    loanServiceSpy.makePayment.and.returnValue(
      throwError(() => ({ message: 'Concurrency conflict.' }) as AppHttpError),
    );
    fixture.componentInstance.form.setValue({ amount: 200 });

    fixture.componentInstance.submit();

    expect(fixture.componentInstance.errorMessage()).toBe('Concurrency conflict.');
    expect(fixture.componentInstance.isSubmitting()).toBeFalse();
  });

  it('cancel closes the dialog without a result', () => {
    const fixture = setup();

    fixture.componentInstance.cancel();

    expect(dialogRefSpy.close).toHaveBeenCalledWith();
  });
});
