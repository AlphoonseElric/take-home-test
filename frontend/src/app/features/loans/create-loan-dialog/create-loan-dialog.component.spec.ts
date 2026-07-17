import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { Loan } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';
import { CreateLoanDialogComponent } from './create-loan-dialog.component';

describe('CreateLoanDialogComponent', () => {
  let loanServiceSpy: jasmine.SpyObj<LoanService>;
  let dialogRefSpy: jasmine.SpyObj<MatDialogRef<CreateLoanDialogComponent, Loan | undefined>>;

  function setup(): ComponentFixture<CreateLoanDialogComponent> {
    loanServiceSpy = jasmine.createSpyObj('LoanService', ['createLoan']);
    dialogRefSpy = jasmine.createSpyObj('MatDialogRef', ['close']);

    TestBed.configureTestingModule({
      imports: [CreateLoanDialogComponent],
      providers: [
        provideNoopAnimations(),
        { provide: LoanService, useValue: loanServiceSpy },
        { provide: MatDialogRef, useValue: dialogRefSpy },
      ],
    });

    const fixture = TestBed.createComponent(CreateLoanDialogComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('does not submit when the applicant name is missing', () => {
    const fixture = setup();
    fixture.componentInstance.form.setValue({ applicantName: '', amount: 1000 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.createLoan).not.toHaveBeenCalled();
  });

  it('does not submit a zero amount', () => {
    const fixture = setup();
    fixture.componentInstance.form.setValue({ applicantName: 'Maria Silva', amount: 0 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.createLoan).not.toHaveBeenCalled();
  });

  it('submits a valid request and closes the dialog with the created loan', () => {
    const fixture = setup();
    const createdLoan: Loan = {
      id: 'loan-1',
      amount: 1000,
      currentBalance: 1000,
      applicantName: 'Maria Silva',
      status: 'active',
      createdAtUtc: new Date().toISOString(),
    };
    loanServiceSpy.createLoan.and.returnValue(of(createdLoan));
    fixture.componentInstance.form.setValue({ applicantName: 'Maria Silva', amount: 1000 });

    fixture.componentInstance.submit();

    expect(loanServiceSpy.createLoan).toHaveBeenCalledWith({
      applicantName: 'Maria Silva',
      amount: 1000,
    });
    expect(dialogRefSpy.close).toHaveBeenCalledWith(createdLoan);
  });

  it('shows the server error and re-enables the form on failure', () => {
    const fixture = setup();
    loanServiceSpy.createLoan.and.returnValue(
      throwError(() => ({ message: 'Validation failed.' }) as AppHttpError),
    );
    fixture.componentInstance.form.setValue({ applicantName: 'Maria Silva', amount: 1000 });

    fixture.componentInstance.submit();

    expect(fixture.componentInstance.errorMessage()).toBe('Validation failed.');
    expect(fixture.componentInstance.isSubmitting()).toBeFalse();
  });

  it('cancel closes the dialog without a result', () => {
    const fixture = setup();

    fixture.componentInstance.cancel();

    expect(dialogRefSpy.close).toHaveBeenCalledWith();
  });
});
