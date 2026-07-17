import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../../environments/environment';
import { Loan } from './loan.models';
import { LoanService } from './loan.service';

describe('LoanService', () => {
  let service: LoanService;
  let httpMock: HttpTestingController;
  const baseUrl = `${environment.apiUrl}/loans`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(LoanService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('sends page/pageSize/status/applicantName as query params', () => {
    service
      .getLoans({ page: 2, pageSize: 10, status: 'active', applicantName: 'Maria' })
      .subscribe();

    const req = httpMock.expectOne(
      (r) =>
        r.url === baseUrl &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '10' &&
        r.params.get('status') === 'active' &&
        r.params.get('applicantName') === 'Maria',
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      code: 'OK',
      message: 'OK',
      data: { items: [], page: 2, pageSize: 10, totalCount: 0, totalPages: 0 },
    });
  });

  it('omits filters that were not provided', () => {
    service.getLoans({}).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.params.keys().length).toBe(0);
    req.flush({
      code: 'OK',
      message: 'OK',
      data: { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 },
    });
  });

  it('getLoanById calls GET /loans/{id}', () => {
    service.getLoanById('abc-123').subscribe();

    const req = httpMock.expectOne(`${baseUrl}/abc-123`);
    expect(req.request.method).toBe('GET');
    req.flush({ code: 'OK', message: 'OK', data: {} as Loan });
  });

  it('createLoan calls POST /loans with the request body', () => {
    const request = { amount: 100, applicantName: 'Test' };
    service.createLoan(request).subscribe();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ code: 'CREATED', message: 'Created', data: {} as Loan });
  });

  it('makePayment calls POST /loans/{id}/payment with the request body', () => {
    service.makePayment('abc-123', { amount: 50 }).subscribe();

    const req = httpMock.expectOne(`${baseUrl}/abc-123/payment`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ amount: 50 });
    req.flush({ code: 'OK', message: 'OK', data: {} as Loan });
  });
});
