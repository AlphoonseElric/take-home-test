import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { PagedResult } from '../../../core/models/paged-result.model';
import { CreateLoanDialogComponent } from '../create-loan-dialog/create-loan-dialog.component';
import { Loan } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';
import { PaymentDialogComponent } from '../payment-dialog/payment-dialog.component';
import { LoanListComponent } from './loan-list.component';

describe('LoanListComponent', () => {
  let loanServiceSpy: jasmine.SpyObj<LoanService>;
  let dialogSpy: jasmine.SpyObj<MatDialog>;
  let snackBarSpy: jasmine.SpyObj<MatSnackBar>;

  const emptyPage: PagedResult<Loan> = {
    items: [],
    page: 1,
    pageSize: 10,
    totalCount: 0,
    totalPages: 0,
  };

  function makeLoan(overrides: Partial<Loan> = {}): Loan {
    return {
      id: '1',
      amount: 1000,
      currentBalance: 500,
      applicantName: 'Maria Silva',
      status: 'active',
      createdAtUtc: new Date().toISOString(),
      ...overrides,
    };
  }

  // Configure the LoanService spy's behavior *before* the component (and its constructor's
  // initial reload()) is created - reassigning it afterwards would be too late.
  function setup(
    configureLoanService?: (spy: jasmine.SpyObj<LoanService>) => void,
  ): ComponentFixture<LoanListComponent> {
    loanServiceSpy = jasmine.createSpyObj('LoanService', ['getLoans', 'createLoan', 'makePayment']);
    loanServiceSpy.getLoans.and.returnValue(of(emptyPage));
    configureLoanService?.(loanServiceSpy);

    dialogSpy = jasmine.createSpyObj('MatDialog', ['open']);
    snackBarSpy = jasmine.createSpyObj('MatSnackBar', ['open']);

    TestBed.configureTestingModule({
      imports: [LoanListComponent],
      providers: [provideNoopAnimations(), { provide: LoanService, useValue: loanServiceSpy }],
    });
    // MatDialogModule/MatSnackBarModule (imported by the component) provide their own real
    // MatDialog/MatSnackBar; a plain `providers` entry loses to those. overrideProvider wins.
    TestBed.overrideProvider(MatDialog, { useValue: dialogSpy });
    TestBed.overrideProvider(MatSnackBar, { useValue: snackBarSpy });

    const fixture = TestBed.createComponent(LoanListComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('loads loans on init with the default page/pageSize', () => {
    setup();

    expect(loanServiceSpy.getLoans).toHaveBeenCalledWith({
      page: 1,
      pageSize: 10,
      status: undefined,
      applicantName: undefined,
    });
  });

  it('shows the empty state when there are no results', () => {
    const fixture = setup();

    const state: HTMLElement = fixture.nativeElement.querySelector('.loans__state');
    expect(state.textContent).toContain('No loans found.');
  });

  it('shows the error state and re-queries on retry', () => {
    const fixture = setup((spy) =>
      spy.getLoans.and.returnValue(
        throwError(() => ({ message: 'Server error.' }) as AppHttpError),
      ),
    );

    const state: HTMLElement = fixture.nativeElement.querySelector('.loans__state');
    expect(state.textContent).toContain('Server error.');

    loanServiceSpy.getLoans.and.returnValue(of(emptyPage));
    const retryButton: HTMLButtonElement = state.querySelector('button')!;
    retryButton.click();
    fixture.detectChanges();

    expect(loanServiceSpy.getLoans).toHaveBeenCalledTimes(2);
  });

  it('renders a loan row when data is returned', () => {
    const fixture = setup((spy) =>
      spy.getLoans.and.returnValue(
        of({ items: [makeLoan()], page: 1, pageSize: 10, totalCount: 1, totalPages: 1 }),
      ),
    );

    const cell: HTMLElement = fixture.nativeElement.querySelector('td.mat-column-applicantName');
    expect(cell.textContent).toContain('Maria Silva');
  });

  it('disables "Make payment" for a loan that is already paid', () => {
    const fixture = setup((spy) =>
      spy.getLoans.and.returnValue(
        of({
          items: [makeLoan({ status: 'paid', currentBalance: 0 })],
          page: 1,
          pageSize: 10,
          totalCount: 1,
          totalPages: 1,
        }),
      ),
    );

    const button: HTMLButtonElement = fixture.nativeElement.querySelector(
      'td.mat-column-actions button',
    );
    expect(button.disabled).toBeTrue();
  });

  it('resets to the first page and re-queries when the status filter changes', () => {
    const fixture = setup();
    fixture.componentInstance.pageIndex.set(2);

    fixture.componentInstance.onStatusChange('active');

    expect(fixture.componentInstance.pageIndex()).toBe(0);
    expect(loanServiceSpy.getLoans).toHaveBeenCalledWith(
      jasmine.objectContaining({ status: 'active', page: 1 }),
    );
  });

  it('debounces the applicant name filter into a single query', fakeAsync(() => {
    const fixture = setup();
    loanServiceSpy.getLoans.calls.reset();

    fixture.componentInstance.applicantNameControl.setValue('Mar');
    tick(100);
    fixture.componentInstance.applicantNameControl.setValue('Maria');
    tick(300);

    expect(loanServiceSpy.getLoans).toHaveBeenCalledTimes(1);
    expect(loanServiceSpy.getLoans).toHaveBeenCalledWith(
      jasmine.objectContaining({ applicantName: 'Maria' }),
    );
  }));

  it('opens the create-loan dialog and reloads the list when a loan is created', () => {
    const fixture = setup();
    const createdLoan = makeLoan({ id: '2', applicantName: 'New Applicant' });
    dialogSpy.open.and.returnValue({ afterClosed: () => of(createdLoan) } as ReturnType<
      MatDialog['open']
    >);
    loanServiceSpy.getLoans.calls.reset();

    fixture.componentInstance.openCreateDialog();

    expect(dialogSpy.open).toHaveBeenCalledWith(CreateLoanDialogComponent, jasmine.any(Object));
    expect(snackBarSpy.open).toHaveBeenCalled();
    expect(loanServiceSpy.getLoans).toHaveBeenCalled();
  });

  it('does not reload when the create-loan dialog closes without a result', () => {
    const fixture = setup();
    dialogSpy.open.and.returnValue({ afterClosed: () => of(undefined) } as ReturnType<
      MatDialog['open']
    >);
    loanServiceSpy.getLoans.calls.reset();

    fixture.componentInstance.openCreateDialog();

    expect(snackBarSpy.open).not.toHaveBeenCalled();
    expect(loanServiceSpy.getLoans).not.toHaveBeenCalled();
  });

  it('opens the payment dialog with the selected loan and reloads on success', () => {
    const fixture = setup();
    const loan = makeLoan();
    const updatedLoan: Loan = { ...loan, currentBalance: 0, status: 'paid' };
    dialogSpy.open.and.returnValue({ afterClosed: () => of(updatedLoan) } as ReturnType<
      MatDialog['open']
    >);
    loanServiceSpy.getLoans.calls.reset();

    fixture.componentInstance.openPaymentDialog(loan);

    expect(dialogSpy.open).toHaveBeenCalledWith(
      PaymentDialogComponent,
      jasmine.objectContaining({ data: { loan } }),
    );
    expect(snackBarSpy.open).toHaveBeenCalled();
    expect(loanServiceSpy.getLoans).toHaveBeenCalled();
  });
});
