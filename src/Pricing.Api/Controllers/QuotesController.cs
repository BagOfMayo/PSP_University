using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Auth;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;
using Pricing.Domain.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/quotes")]
[Authorize]
[ApiExceptionFilter]
public class QuotesController : ControllerBase
{
    private readonly InvoiceService _invoiceService;

    public QuotesController(InvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpPost]
    public ActionResult<PricingResult> Calculate([FromBody] QuoteRequest request)
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        PricingResult result = _invoiceService.Quote(tenant, request);
        return Ok(result);
    }
}
