using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Auth;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;
using Pricing.Domain.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize]
[ApiExceptionFilter]
public class SettingsController : ControllerBase
{
    private readonly TenantSettingsService _settingsService;

    public SettingsController(TenantSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public ActionResult<TenantSettings> Get()
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        return Ok(_settingsService.Get(tenant));
    }

    [HttpPut]
    [Authorize(Roles = Roles.Admin)]
    public ActionResult<TenantSettings> Update([FromBody] TenantRatesUpdate update)
    {
        TenantContext tenant = CurrentUser.Tenant(User);
        return Ok(_settingsService.UpdateRates(tenant, update));
    }
}
