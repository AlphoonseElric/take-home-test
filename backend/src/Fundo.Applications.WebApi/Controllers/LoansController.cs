using Fundo.Application.Common.Models;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Services;
using Fundo.Applications.WebApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fundo.Applications.WebApi.Controllers;

[ApiController]
[Route("loans")]
[Authorize]
public class LoansController : ControllerBase
{
    private readonly ICreateLoanService _createLoanService;
    private readonly IGetLoanByIdService _getLoanByIdService;
    private readonly IGetLoansService _getLoansService;
    private readonly IMakePaymentService _makePaymentService;

    public LoansController(
        ICreateLoanService createLoanService,
        IGetLoanByIdService getLoanByIdService,
        IGetLoansService getLoansService,
        IMakePaymentService makePaymentService)
    {
        _createLoanService = createLoanService;
        _getLoanByIdService = getLoanByIdService;
        _getLoansService = getLoansService;
        _makePaymentService = makePaymentService;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<LoanDto>>> Create(CreateLoanRequest request, CancellationToken cancellationToken)
    {
        var loan = await _createLoanService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = loan.Id }, loan);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<LoanDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var loan = await _getLoanByIdService.GetByIdAsync(id, cancellationToken);
        return Ok(loan);
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<LoanDto>>>> Get([FromQuery] LoanQuery query, CancellationToken cancellationToken)
    {
        var result = await _getLoansService.GetAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/payment")]
    public async Task<ActionResult<ApiResponse<LoanDto>>> MakePayment(
        Guid id,
        MakePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var loan = await _makePaymentService.MakePaymentAsync(id, request, cancellationToken);
        return Ok(loan);
    }
}
