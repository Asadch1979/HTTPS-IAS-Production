using AIS.Models.QualityAssurance;
using AIS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Globalization;
using System.Linq;

namespace AIS.Controllers
{
    public partial class ApiCallsController
    {
        private IActionResult CheckQAAccess(int additionalPage = 0)
        {
            Response.Headers["Cache-Control"] = "no-store";
            Response.Headers["X-Trace-Id"] = HttpContext.TraceIdentifier;
            if (User.Identity?.IsAuthenticated != true || !sessionHandler.TryGetUser(out var user) || sessionHandler.IsSessionRevoked(user))
                return Unauthorized();
            if (user.UserEntityID != 113172 || user.ID <= 0 || user.UserRoleID <= 0 || user.UserGroupID <= 0 || user.IsActive == "N" || string.IsNullOrWhiteSpace(user.SessionId)) return Forbid();
            HttpContext.RequestServices.GetRequiredService<IPermissionService>().EnsurePermissionsCached(user);
            // Direct cached grants deliberately avoid legacy Super User shortcuts.
            if (!sessionHandler.TryGetAllowedViewIds(out var pages) || !pages.Contains(469) || (additionalPage > 0 && !pages.Contains(additionalPage))) return Forbid();
            if (!sessionHandler.HasApiPermissionForPath(Request.Method, Request.PathBase.Value, Request.Path.Value)) return Forbid();
            if (!ModelState.IsValid) return BadRequest();
            // PKG_QA additionally checks role 36 OR configured supervisor, active context and source ownership.
            return null;
        }

        [HttpGet]
        public IActionResult GetQAAuditClusters()
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            return Json(dBConnection.GetQAAuditClusters());
        }
        [HttpGet]
        public IActionResult GetQAAuditPeriods(long? cluster)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!(cluster > 0)) return BadRequest();
            return Json(dBConnection.GetQAAuditPeriods(cluster));
        }
        [HttpGet]
        public IActionResult GetQAAuditEngagements(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!(cluster > 0) || !(period > 0)) return BadRequest();
            return Json(dBConnection.GetQAAuditEngagements(cluster, period));
        }
        [HttpGet]
        public IActionResult GetQAEligibleStaff()
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            return Json(dBConnection.GetQAEligibleStaff());
        }
        [HttpGet]
        public IActionResult GetQAExerciseProgress(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0) return BadRequest();
            return Json(dBConnection.GetQAExerciseProgress(cluster, period));
        }
        [HttpGet]
        public IActionResult GetQAStaffPerformance(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0) return BadRequest();
            return Json(dBConnection.GetQAStaffPerformance(cluster, period));
        }
        [HttpGet]
        public IActionResult GetQAClusterCoverage(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0) return BadRequest();
            return Json(dBConnection.GetQAClusterCoverage(cluster, period));
        }
        [HttpGet] public IActionResult GetQAAuditObservations(long? engagement) => QAObservationList(engagement, "All", 0);
        [HttpGet] public IActionResult GetQADraftObservations(long? engagement) => QAObservationList(engagement, "Draft", 417);
        [HttpGet] public IActionResult GetQAQualityObservations(long? engagement) => QAObservationList(engagement, "Quality", 418);
        [HttpGet] public IActionResult GetQAObservationDetails(long? engagement, long? observation) => QAObservationDetail(engagement, observation, 0);
        [HttpGet] public IActionResult GetQADraftObservationDetails(long? engagement, long? observation) => QAObservationDetail(engagement, observation, 417);
        [HttpGet] public IActionResult GetQAQualityObservationDetails(long? engagement, long? observation) => QAObservationDetail(engagement, observation, 418);

        private IActionResult QAObservationList(long? engagement, string mode, int page)
        {
            var denied = CheckQAAccess(page);
            if (denied != null) return denied;
            if (!(engagement > 0)) return BadRequest();
            var model = new QaObservationList
            {
                Mode = mode,
                Rows = dBConnection.GetQAAuditObservations(engagement).Select(row => new QaObservationListRow
                {
                    Id = row.OBS_ID, Memo = row.MEMO_NUMBER, DraftPara = row.DRAFT_PARA_NO,
                    FinalPara = row.FINAL_PARA_NO, Status = row.OBS_STATUS, Risk = row.RISK_NAME,
                    Amount = row.AMOUNT_INVOLVED?.ToString(CultureInfo.InvariantCulture),
                    Instances = row.NO_OF_INSTANCES?.ToString(CultureInfo.InvariantCulture)
                }).ToList()
            };
            return PartialView("~/Views/QualityAssurance/" + (mode == "Draft" ? "_DraftObservations" : mode == "Quality" ? "_QualityObservations" : "_AllObservations") + ".cshtml", model);
        }
        private IActionResult QAObservationDetail(long? engagement, long? observation, int page)
        {
            var denied = CheckQAAccess(page);
            if (denied != null) return denied;
            if (!(engagement > 0) || !(observation > 0)) return BadRequest();
            return PartialView("~/Views/QualityAssurance/_ObservationDetail.cshtml", QaObservationMapper.Map(dBConnection.GetQAObservationDetails(engagement.Value, observation.Value)));
        }

        [HttpGet]
        public IActionResult GetQAReport(string code, long? cluster, long? period, string officer, string format = "html")
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0 || (format != "html" && format != "pdf" && format != "excel")) return BadRequest();
            string underlying = code switch
            {
                "Performance" => nameof(GetQAStaffPerformance),
                "Coverage" => nameof(GetQAClusterCoverage),
                "Progress" or "Pending" => nameof(GetQAExerciseProgress),
                _ => null
            };
            if (underlying == null) return BadRequest();
            if (!sessionHandler.HasApiPermissionForPath("GET", Request.PathBase.Value, Url.Action(underlying, "ApiCalls"))) return Forbid();
            var scope = $"Cluster: {cluster?.ToString() ?? "All"}; audit period: {period?.ToString() ?? "All"}; officer: {(code == "Coverage" ? "Not applied to coverage" : officer ?? "All")}";
            QaReportTable report = code switch
            {
                "Performance" => QaReports.Map(code, dBConnection.GetQAStaffPerformance(cluster, period), officer, scope),
                "Coverage" => QaReports.Map(code, dBConnection.GetQAClusterCoverage(cluster, period), null, scope),
                _ => QaReports.Map(code, dBConnection.GetQAExerciseProgress(cluster, period), officer, scope)
            };
            if (format == "pdf") return File(QaReports.Pdf(report), "application/pdf", "QA-" + code + ".pdf");
            if (format == "excel") return File(QaReports.Excel(report), "application/vnd.ms-excel", "QA-" + code + ".xls");
            return PartialView("~/Views/QualityAssurance/_Report.cshtml", report);
        }
    }
}
