import { TitleCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { LoanStatus } from '../../../features/loans/data-access/loan.models';

@Component({
  selector: 'app-loan-status-chip',
  standalone: true,
  imports: [TitleCasePipe],
  template: `<span class="chip" [class.chip--paid]="status() === 'paid'">{{
    status() | titlecase
  }}</span>`,
  styleUrl: './loan-status-chip.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoanStatusChipComponent {
  readonly status = input.required<LoanStatus>();
}
