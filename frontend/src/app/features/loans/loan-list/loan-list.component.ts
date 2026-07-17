import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { LoanStatusChipComponent } from '../../../shared/ui/loan-status-chip/loan-status-chip.component';
import { CreateLoanDialogComponent } from '../create-loan-dialog/create-loan-dialog.component';
import { Loan, LoanStatus } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';
import { PaymentDialogComponent } from '../payment-dialog/payment-dialog.component';

@Component({
  selector: 'app-loan-list',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatTableModule,
    MatPaginatorModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDialogModule,
    MatSnackBarModule,
    CurrencyPipe,
    LoanStatusChipComponent,
  ],
  templateUrl: './loan-list.component.html',
  styleUrl: './loan-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoanListComponent {
  private readonly loanService = inject(LoanService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  readonly displayedColumns = ['amount', 'currentBalance', 'applicantName', 'status', 'actions'];
  readonly pageSizeOptions = [5, 10, 20, 50];

  readonly loans = signal<Loan[]>([]);
  readonly totalCount = signal(0);
  readonly pageIndex = signal(0);
  readonly pageSize = signal(10);
  readonly status = signal<LoanStatus | ''>('');
  readonly applicantName = signal('');

  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  readonly applicantNameControl = new FormControl('', { nonNullable: true });

  constructor() {
    this.applicantNameControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((value) => {
        this.pageIndex.set(0);
        this.applicantName.set(value.trim());
        this.reload();
      });

    this.reload();
  }

  onPageChange(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.reload();
  }

  onStatusChange(value: LoanStatus | ''): void {
    this.pageIndex.set(0);
    this.status.set(value);
    this.reload();
  }

  reload(): void {
    this.load({
      page: this.pageIndex() + 1,
      pageSize: this.pageSize(),
      status: this.status() || undefined,
      applicantName: this.applicantName() || undefined,
    });
  }

  openCreateDialog(): void {
    const dialogRef = this.dialog.open(CreateLoanDialogComponent, { width: '420px' });

    dialogRef.afterClosed().subscribe((createdLoan?: Loan) => {
      if (!createdLoan) {
        return;
      }
      this.snackBar.open(`Loan created for ${createdLoan.applicantName}.`, 'Dismiss', {
        duration: 4000,
      });
      this.pageIndex.set(0);
      this.reload();
    });
  }

  openPaymentDialog(loan: Loan): void {
    const dialogRef = this.dialog.open(PaymentDialogComponent, {
      width: '420px',
      data: { loan },
    });

    dialogRef.afterClosed().subscribe((updatedLoan?: Loan) => {
      if (!updatedLoan) {
        return;
      }
      this.snackBar.open('Payment recorded.', 'Dismiss', { duration: 4000 });
      this.reload();
    });
  }

  private load(query: {
    page: number;
    pageSize: number;
    status: LoanStatus | '' | undefined;
    applicantName: string | undefined;
  }): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.loanService.getLoans(query).subscribe({
      next: (result) => {
        this.loans.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error: AppHttpError) => {
        this.loans.set([]);
        this.totalCount.set(0);
        this.errorMessage.set(error.message);
        this.loading.set(false);
      },
    });
  }
}
