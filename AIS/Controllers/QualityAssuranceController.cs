using AIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AIS.Controllers {
 [Authorize]
 public sealed class QualityAssuranceController : Controller {
  readonly SessionHandler session; readonly DBConnection db; readonly IPermissionService permissions; readonly TopMenus menus;
  public QualityAssuranceController(SessionHandler sessionHandler, DBConnection connection, IPermissionService permissionService, TopMenus topMenus) { session=sessionHandler; db=connection; permissions=permissionService; menus=topMenus; }
  bool Allowed() => session.TryGetUser(out var user) && user.UserEntityID==113172 && this.UserHasPagePermissionForCurrentAction(session);
  IActionResult Screen(string screen) { if(!Allowed()) return Forbid(); ViewData["Screen"]=screen; ViewData["TopMenu"]=menus.GetTopMenus(); ViewData["TopMenuPages"]=menus.GetTopMenusPages(); return View("Workspace"); }
  public IActionResult Dashboard()=>Screen("Dashboard");
  public IActionResult Assignment()=>Screen("Assignment");
  public IActionResult Review()=>Screen("Review");
  public IActionResult Monitoring()=>Screen("Monitoring");
  public IActionResult Reports()=>Screen("Reports");
  public IActionResult Compliance()=>Screen("Compliance");
  [HttpGet] public IActionResult Clusters()=>Read("Clusters",null,null,null,null);
  [HttpGet] public IActionResult Periods(long? cluster)=>Read("Periods",cluster,null,null,null);
  [HttpGet] public IActionResult Engagements(long? cluster,long? period)=>Read("Engagements",cluster,period,null,null);
  [HttpGet] public IActionResult Staff()=>Read("Staff",null,null,null,null);
  [HttpGet] public IActionResult Progress(long? cluster,long? period)=>Read("Progress",cluster,period,null,null);
  [HttpGet] public IActionResult Performance(long? cluster,long? period)=>Read("Performance",cluster,period,null,null);
  [HttpGet] public IActionResult Coverage(long? cluster,long? period)=>Read("Coverage",cluster,period,null,null);
  [HttpGet] public IActionResult Observations(long? engagement)=>Read("Observations",null,null,engagement,null,"All");
  [HttpGet] public IActionResult DraftObservations(long? engagement)=>Read("Observations",null,null,engagement,null,"Draft");
  [HttpGet] public IActionResult QualityObservations(long? engagement)=>Read("Observations",null,null,engagement,null,"Quality");
  [HttpGet] public IActionResult Details(long? engagement,long? observation)=>Read("Details",null,null,engagement,observation,"All");
  [HttpGet] public IActionResult DraftDetails(long? engagement,long? observation)=>Read("Details",null,null,engagement,observation,"Draft");
  [HttpGet] public IActionResult QualityDetails(long? engagement,long? observation)=>Read("Details",null,null,engagement,observation,"Quality");
  [NonAction]
  public IActionResult Read(string operation,long? cluster,long? period,long? engagement,long? observation, string observationTab = null) {
   if(!Allowed() || !session.TryGetUser(out var user) || !permissions.HasApiPermissionForPath(user,Request.Method,Request.PathBase.Value,Request.Path.Value)) return Forbid();
   if(operation != "Clusters" && operation != "Periods" && operation != "Engagements" && operation != "Staff" && operation != "Progress" && operation != "Performance" && operation != "Coverage" && operation != "Observations" && operation != "Details") return BadRequest();
   if((operation=="Periods" || operation=="Engagements") && !(cluster>0)) return BadRequest();
   if(operation=="Engagements" && !(period>0)) return BadRequest();
   if((operation=="Observations" || operation=="Details") && !(engagement>0)) return BadRequest();
   if(operation=="Details" && !(observation>0)) return BadRequest();
   if(observationTab != null && observationTab != "All" && observationTab != "Draft" && observationTab != "Quality") return BadRequest();
   if(observationTab == "Draft" && !permissions.HasViewPermission(user,417)) return Forbid();
   if(observationTab == "Quality" && !permissions.HasViewPermission(user,418)) return Forbid();
   Response.Headers["Cache-Control"]="no-store";
   var data = db.ReadQa(user,operation,cluster,period,engagement,observation);
   if(operation == "Details") return PartialView("_ObservationDetail",QaObservationMapper.Map(data));
   return Json(data);
  }
 }
}


