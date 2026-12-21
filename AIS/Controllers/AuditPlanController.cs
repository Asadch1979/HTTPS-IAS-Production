using AIS.AuditPlan;
using AIS.Models;
using AIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;

namespace AIS.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuditPlanController(SessionHandler session, IPermissionService permissions,
    IPageIdResolver pages, TopMenus menus, IConfiguration configuration,
    ILogger<AuditPlanController> logger) : Controller
{
    private AuditPlanDb GetStore()
    {
        pages.TryResolvePageId("/AuditPlan/Index", out var id);
        if (id <= 0 || !session.TryGetUser(out var user) || user == null ||
            !permissions.HasViewPermission(user, id) || user.UserEntityID.GetValueOrDefault() <= 0 ||
            !int.TryParse(user.PPNumber, out var pp) || pp <= 0 || user.UserRoleID <= 0)
            return null;
        var cs = configuration.GetConnectionString("IndependentAuditPlan");
        if (string.IsNullOrWhiteSpace(cs)) return null;
        return new AuditPlanDb(cs, pp, user.UserEntityID.Value, Convert.ToInt32(user.UserRoleID));
    }

    [HttpGet]
    public IActionResult Index(int office = 0, int year = 0)
    {
        var store = GetStore();
        if (store == null) return Forbid();
        if (year == 0) year = DateTime.UtcNow.Year + 1;
        if (year is < 2000 or > 2199 || office < 0) return BadRequest();
        ViewData["TopMenu"] = menus.GetTopMenus();
        ViewData["TopMenuPages"] = menus.GetTopMenusPages();
        try { return View(store.Read(office, year)); }
        catch (OracleException ex) when (ex.Number == 20100) { return Forbid(); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Independent assessment unavailable");
            return StatusCode(503, "Audit planning is unavailable. Check the module setup.");
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Index([FromForm] PlanInput input)
    {
        var store = GetStore();
        if (store == null) return Forbid();
        if (!ModelState.IsValid || input.Office <= 0 || input.Year is < 2000 or > 2199 ||
            string.IsNullOrWhiteSpace(input.Decision) || input.Note?.Length > 1000)
            return BadRequest();
        try
        {
            store.Apply(input);
            TempData["ApOk"] = "Planning record updated.";
        }
        catch (OracleException ex) when (ex.Number == 20100) { return Forbid(); }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Planning action failed for office {Office}", input.Office);
            TempData["ApError"] = ex is OracleException db && db.Number == 20101
                ? db.Message.Split('\n')[0].Replace("ORA-20101: ", "")
                : "Action could not be confirmed. Review the latest revision and history.";
        }
        return RedirectToAction(nameof(Index), new { office = input.Office, year = input.Year });
    }
}
