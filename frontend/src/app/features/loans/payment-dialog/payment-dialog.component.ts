import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { Loan } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';

export interface PaymentDialogData {
  loan: Loan;
}

@Component({
  selector: 'app-payment-dialog',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    CurrencyPipe,
  ],
  templateUrl: './payment-dialog.component.html',
  styleUrl: './payment-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaymentDialogComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly loanService = inject(LoanService);
  private readonly dialogRef = inject(MatDialogRef<PaymentDialogComponent, Loan | undefined>);

  readonly data = inject<PaymentDialogData>(MAT_DIALOG_DATA);

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.group({
    amount: [
      0,
      [Validators.required, Validators.min(0.01), Validators.max(this.data.loan.currentBalance)],
    ],
  });

  submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.loanService.makePayment(this.data.loan.id, this.form.getRawValue()).subscribe({
      next: (loan) => this.dialogRef.close(loan),
      error: (error: AppHttpError) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(error.message);
      },
    });
  }

  cancel(): void {
    this.dialogRef.close();
  }
}
