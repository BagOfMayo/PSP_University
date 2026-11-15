using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/invoices")]
[ApiExceptionFilter]
public class InvoicesController : ControllerBase
{
    private readonly InvoiceService _invoiceService;

    public InvoicesController(InvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    // POST /api/invoices - perskaičiuoja kainą ir išsaugo sąskaitą.
    [HttpPost]
    public ActionResult<Invoice> Save(
        [FromHeader(Name = TenantHeader.Name)] string? tenantId,
        [FromBody] QuoteRequest request)
    {
        TenantContext tenant = TenantHeader.ToContext(tenantId);
        Invoice invoice = _invoiceService.Save(tenant, request);
        return Created("/api/invoices/" + invoice.Id, invoice);
    }

    // GET /api/invoices - tik šio nuomininko sąskaitos.
    [HttpGet]
    public ActionResult<List<Invoice>> List(
        [FromHeader(Name = TenantHeader.Name)] string? tenantId)
    {
        TenantContext tenant = TenantHeader.ToContext(tenantId);
        return Ok(_invoiceService.List(tenant));
    }

    // GET /api/invoices/5
    [HttpGet("{id:int}")]
    public ActionResult<Invoice> Get(
        [FromHeader(Name = TenantHeader.Name)] string? tenantId,
        int id)
    {
        TenantContext tenant = TenantHeader.ToContext(tenantId);
        return Ok(_invoiceService.Get(tenant, id));
    }

    // POST /api/invoices/5/void - anuliuoja sąskaitą.
    [HttpPost("{id:int}/void")]
    public IActionResult Void(
        [FromHeader(Name = TenantHeader.Name)] string? tenantId,
        int id)
    {
        TenantContext tenant = TenantHeader.ToContext(tenantId);
        _invoiceService.Void(tenant, id);
        return NoContent();
    }
}
