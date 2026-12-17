using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        internal static bool IsHead(SessionUser user, IServiceProvider services)
        {
            var approved = services.GetRequiredService<IConfiguration>()["QualityAssurance:HeadPPNumber"];
            return user.UserEntityID == 113172 && !string.IsNullOrWhiteSpace(approved) && approved == user.PPNumber;
        }

        private IActionResult Screen(string screen)
        {
            if (!_session.TryGetUser(out var user) || _session.IsSessionRevoked(user) || user.UserEntityID != 113172 ||
                user.ID <= 0 || user.UserRoleID <= 0 || user.UserGroupID <= 0 || user.IsActive == "N" ||
                string.IsNullOrWhiteSpace(user.SessionId) || string.IsNullOrWhiteSpace(user.PPNumber))
                return Forbid();
            _permissions.EnsurePermissionsCached(user);
            var head = IsHead(user, HttpContext.RequestServices);
            if (!head && (screen == "Monitoring" || screen == "Reports")) return Forbid();
            var pageId = screen is "Dashboard" or "Assignment" or "Monitoring" ? 469 : _session.GetPageId();
            if (!_session.TryGetAllowedViewIds(out var allowed) || !allowed.Contains(pageId)) return Forbid();
            ViewData["Screen"] = screen;
            ViewData["CheckDraft"] = allowed.Contains(469) && allowed.Contains(417);
            ViewData["CheckQuality"] = allowed.Contains(469) && allowed.Contains(418);
            ViewData["TopMenu"] = _menus.GetTopMenus();
            var pages = _menus.GetTopMenusPages();
            ViewData["TopMenuPages"] = pages;
            var links = pages.OfType<MenuPagesModel>()
                .Where(page => page.Page_Path != null && page.Page_Path.Trim('/').StartsWith("QualityAssurance/", StringComparison.OrdinalIgnoreCase) && allowed.Contains(page.PageId))
                .Select(page => page.Page_Path.Trim('/').Split('/').Last()).Distinct().ToList();
            links.RemoveAll(x => !head && (x == "Monitoring" || x == "Reports"));
            if (allowed.Contains(469))
                foreach (var name in new[] { "Dashboard", "Assignment", "Monitoring" })
                    if ((head || name != "Monitoring") && !links.Contains(name)) links.Add(name);
            ViewData["QaNavigation"] = links;
            return View(screen is "Assignment" or "Monitoring" ? screen : "Workspace");
        }
        public IActionResult Dashboard() => Screen("Dashboard");
        public IActionResult Assignment() => Screen("Assignment");
        public IActionResult Review() => Screen("Review");
        public IActionResult Monitoring() => Screen("Monitoring");
        public IActionResult Reports() => Screen("Reports");
        public IActionResult Compliance() => Screen("Compliance");
    }
}
