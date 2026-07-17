import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { PagedResult } from '../../../core/models/paged-result.model';
import { CreateLoanRequest, Loan, LoanQuery, MakePaymentRequest } from './loan.models';

/** The only place in the app that knows the /loans API shape. */
@Injectable({ providedIn: 'root' })
export class LoanService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/loans`;

  getLoans(query: LoanQuery): Observable<PagedResult<Loan>> {
    let params = new HttpParams();
    if (query.page) {
      params = params.set('page', query.page);
    }
    if (query.pageSize) {
      params = params.set('pageSize', query.pageSize);
    }
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.applicantName) {
      params = params.set('applicantName', query.applicantName);
    }

    return this.http
      .get<ApiResponse<PagedResult<Loan>>>(this.baseUrl, { params })
      .pipe(map((res) => res.data!));
  }

  getLoanById(id: string): Observable<Loan> {
    return this.http.get<ApiResponse<Loan>>(`${this.baseUrl}/${id}`).pipe(map((res) => res.data!));
  }

  createLoan(request: CreateLoanRequest): Observable<Loan> {
    return this.http.post<ApiResponse<Loan>>(this.baseUrl, request).pipe(map((res) => res.data!));
  }

  makePayment(id: string, request: MakePaymentRequest): Observable<Loan> {
    return this.http
      .post<ApiResponse<Loan>>(`${this.baseUrl}/${id}/payment`, request)
      .pipe(map((res) => res.data!));
  }
}
