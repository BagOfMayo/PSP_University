using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Auth;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize]
[ApiExceptionFilter]
public class InvoicesController : ControllerBase
{
    private readonly InvoiceService _invoiceService;

    public InvoicesController(InvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpPost]
    public ActionResult<Invoice> Save([FromBody] QuoteRequest request)
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        Invoice invoice = _invoiceService.Save(tenant, request);
        return Created("/api/invoices/" + invoice.Id, invoice);
    }

    [HttpGet]
    public ActionResult<List<Invoice>> List()
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        return Ok(_invoiceService.List(tenant));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Invoice> Get(int id)
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        return Ok(_invoiceService.Get(tenant, id));
    }

    [HttpPost("{id:int}/void")]
    [Authorize(Roles = Roles.Admin)]
    public IActionResult Void(int id)
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        _invoiceService.Void(tenant, id);
        return NoContent();
    }
}
