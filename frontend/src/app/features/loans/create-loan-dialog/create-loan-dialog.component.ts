import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AppHttpError } from '../../../core/http/app-http-error.model';
import { Loan } from '../data-access/loan.models';
import { LoanService } from '../data-access/loan.service';

@Component({
  selector: 'app-create-loan-dialog',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './create-loan-dialog.component.html',
  styleUrl: './create-loan-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CreateLoanDialogComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly loanService = inject(LoanService);
  private readonly dialogRef = inject(MatDialogRef<CreateLoanDialogComponent, Loan | undefined>);

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.group({
    applicantName: ['', [Validators.required, Validators.maxLength(200)]],
    amount: [0, [Validators.required, Validators.min(0.01)]],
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

    this.loanService.createLoan(this.form.getRawValue()).subscribe({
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
