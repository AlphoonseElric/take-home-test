export type LoanStatus = 'active' | 'paid';

export interface Loan {
  id: string;
  amount: number;
  currentBalance: number;
  applicantName: string;
  status: LoanStatus;
  createdAtUtc: string;
}

export interface CreateLoanRequest {
  amount: number;
  applicantName: string;
}

export interface MakePaymentRequest {
  amount: number;
}

export interface LoanQuery {
  page?: number;
  pageSize?: number;
  status?: LoanStatus | '';
  applicantName?: string;
}
