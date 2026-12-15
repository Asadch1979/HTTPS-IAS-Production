using System;
using System.Linq;
using AIS.Models;
using AIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AIS.Controllers
{
    [Authorize]
    public sealed class QualityAssuranceController : Controller
    {
        private readonly SessionHandler _session;
        private readonly IPermissionService _permissions;
        private readonly TopMenus _menus;
        public QualityAssuranceController(SessionHandler sessionHandler, IPermissionService permissionService, TopMenus topMenus)
        {
            _session = sessionHandler;
            _permissions = permissionService;
            _menus = topMenus;
        }
        private IActionResult Screen(string screen)
        {
            if (!_session.TryGetUser(out var user) || _session.IsSessionRevoked(user) || user.UserEntityID != 113172)
                return Forbid();
            _permissions.EnsurePermissionsCached(user);
            var pageId = screen == "Dashboard" ? 469 : _session.GetPageId();
            if (!_session.TryGetAllowedViewIds(out var allowed) || !allowed.Contains(pageId)) return Forbid();
            ViewData["Screen"] = screen;
            ViewData["CheckDraft"] = allowed.Contains(469) && allowed.Contains(417);
            ViewData["CheckQuality"] = allowed.Contains(469) && allowed.Contains(418);
            ViewData["TopMenu"] = _menus.GetTopMenus();
            var pages = _menus.GetTopMenusPages();
            ViewData["TopMenuPages"] = pages;
            ViewData["QaNavigation"] = pages.OfType<MenuPagesModel>()
                .Where(page => page.Page_Path != null && page.Page_Path.Trim('/').StartsWith("QualityAssurance/", StringComparison.OrdinalIgnoreCase) && allowed.Contains(page.PageId))
                .Select(page => page.Page_Path.Trim('/').Split('/').Last()).Distinct().ToList();
            return View("Workspace");
        }
        public IActionResult Dashboard() => Screen("Dashboard");
        public IActionResult Assignment() => Screen("Assignment");
        public IActionResult Review() => Screen("Review");
        public IActionResult Monitoring() => Screen("Monitoring");
        public IActionResult Reports() => Screen("Reports");
        public IActionResult Compliance() => Screen("Compliance");
    }
}
