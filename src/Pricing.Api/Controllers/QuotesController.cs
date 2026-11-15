using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;
using Pricing.Domain.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/quotes")]
[ApiExceptionFilter]
public class QuotesController : ControllerBase
{
    private readonly InvoiceService _invoiceService;

    public QuotesController(InvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    // POST /api/quotes
    [HttpPost]
    public ActionResult<PricingResult> Calculate(
        [FromHeader(Name = TenantHeader.Name)] string? tenantId,
        [FromBody] QuoteRequest request)
    {
        TenantContext tenant = TenantHeader.ToContext(tenantId);
        PricingResult result = _invoiceService.Quote(tenant, request);
        return Ok(result);
    }
}
