using AIS.Models.QualityAssurance;
using AIS.Models.FieldAuditWorkflow;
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

        private bool QAHead => QualityAssuranceController.IsHead(sessionHandler.GetUserOrThrow(), HttpContext.RequestServices);

        private bool QAMine(QAExerciseProgressModel row)
        {
            var employee = sessionHandler.GetUserOrThrow().PPNumber;
            return !string.IsNullOrWhiteSpace(employee) && employee == row.ASSIGNED_TO_PPNO &&
                (row.EXERCISE_STATUS is "ASSIGNED" or "IN_PROGRESS" or "SUBMITTED_FOR_REVIEW" or "REFERRED_BACK");
        }

        private bool QAOwnsEngagement(long? engagement, long? cluster = null, long? period = null)
        {
            if (!(engagement > 0) || !HasQARead(nameof(GetQAExerciseProgress))) return false;
            return QAHead || dBConnection.GetQAExerciseProgress(cluster, period)
                .Any(row => row.ENG_ID == engagement.Value.ToString(CultureInfo.InvariantCulture) && QAMine(row));
        }

        [HttpGet]
        public IActionResult GetQAAvailableEngagements(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0) return BadRequest();
            if (HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                ["QualityAssurance:AvailableReadEnabled"] != "true") return StatusCode(503);
            return Json(dBConnection.GetQAAvailableEngagements(cluster, period));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult ClaimQAEngagement([FromForm] QaAssignmentInput input)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (input == null || input.EngagementId <= 0) return BadRequest();
            return StatusCode(503, "Atomic self-assignment is pending PKG_QA integration.");
        }

        [HttpGet]
        public IActionResult GetQAAuditClusters()
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            var clusters = dBConnection.GetQAAuditClusters();
            if (QAHead) return Json(clusters);
            if (!HasQARead(nameof(GetQAExerciseProgress))) return Forbid();
            var ids = dBConnection.GetQAExerciseProgress(null, null).Where(QAMine).Select(x => x.AUDIT_CLUSTER_ID).ToHashSet();
            return Json(clusters.Where(x => ids.Contains(x.AUDIT_CLUSTER_ID)).ToList());
        }
        [HttpGet]
        public IActionResult GetQAAuditPeriods(long? cluster)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!(cluster > 0)) return BadRequest();
            var periods = dBConnection.GetQAAuditPeriods(cluster);
            if (QAHead) return Json(periods);
            if (!HasQARead(nameof(GetQAExerciseProgress))) return Forbid();
            var mine = dBConnection.GetQAExerciseProgress(cluster, null).Where(QAMine).ToLookup(x => x.PERIOD_ID);
            return Json(periods.Where(x => mine.Contains(x.PERIOD_ID)).Select(x => new QAAuditPeriodModel
            {
                PERIOD_ID = x.PERIOD_ID, AUDIT_PERIOD = x.AUDIT_PERIOD,
                AUDIT_CLUSTER_ID = x.AUDIT_CLUSTER_ID, AUDIT_CLUSTER = x.AUDIT_CLUSTER,
                ELIGIBLE_ENGAGEMENTS = mine[x.PERIOD_ID].Select(row => row.ENG_ID).Distinct().Count()
            }).ToList());
        }
        [HttpGet]
        public IActionResult GetQAAuditEngagements(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!(cluster > 0) || !(period > 0)) return BadRequest();
            if (!HasQARead(nameof(GetQAExerciseProgress))) return Forbid();
            var eligible = dBConnection.GetQAAuditEngagements(cluster, period);
            if (QAHead) return Json(eligible);
            var mine = dBConnection.GetQAExerciseProgress(cluster, period).Where(QAMine).Select(x => x.ENG_ID).ToHashSet();
            return Json(eligible.Where(x => mine.Contains(x.ENG_ID)).ToList());
        }
        [HttpGet]
        public IActionResult GetQAEligibleStaff()
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!QAHead) return Forbid();
            return Json(dBConnection.GetQAEligibleStaff());
        }
        [HttpGet]
        public IActionResult GetQAExerciseProgress(long? cluster, long? period, bool mine = false)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0) return BadRequest();
            var rows = dBConnection.GetQAExerciseProgress(cluster, period);
            return Json(!mine && QAHead ? rows : rows.Where(QAMine).ToList());
        }
        [HttpGet]
        public IActionResult GetQAStaffPerformance(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!QAHead) return Forbid();
            if (cluster <= 0 || period <= 0) return BadRequest();
            return Json(dBConnection.GetQAStaffPerformance(cluster, period));
        }
        [HttpGet]
        public IActionResult GetQAClusterCoverage(long? cluster, long? period)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!QAHead) return Forbid();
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
            if (!QAOwnsEngagement(engagement)) return Forbid();
            if (!(engagement > 0)) return BadRequest();
            if (page != 0)
            {
                if (engagement > int.MaxValue) return BadRequest();
                var id = (int)engagement.Value;
                var population = dBConnection.GetQAAuditObservations(engagement)
                    .Where(o => o.ENG_ID == id.ToString(CultureInfo.InvariantCulture)).ToLookup(o => o.OBS_ID);
                // The authorized QA list determines scope. HD supplies the operational headings,
                // sort order and actual pre-concluding state without entering the BO workflow.
                var rows = new System.Collections.Generic.List<QACheckingRow>();
                if (page == 417)
                {
                    var draft = dBConnection.GetFinalizedDraftObservations(id)
                        .ToLookup(d => d.OBS_ID.ToString(CultureInfo.InvariantCulture));
                    foreach (var item in population)
                        rows.Add(new QACheckingRow { Observation = item.First(), Title = draft[item.Key].FirstOrDefault()?.HEADING });
                }
                else
                {
                    foreach (var item in dBConnection.GetEntityObservationDetails(id))
                    {
                        var observation = population[item.OBS_ID].FirstOrDefault(o => o.STATUS_ID == "8");
                        if (observation != null)
                            rows.Add(new QACheckingRow { Observation = observation, Title = item.HEADING, PreConcluding = item.STATUS });
                    }
                }
                ViewData["PageId"] = page;
                ViewData["QACheckingRows"] = rows;
                var partial = page == 417 ? "_CheckingDraftReportPartial" : "_CheckingQualityReviewPartial";
                return PartialView("~/Views/FieldAudit/BO_Partials/" + partial + ".cshtml",
                    new FieldAuditGridReplicaViewModel { EngagementId = id, IsReadOnly = true, CanAddToDraft = false });
            }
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
            return PartialView("~/Views/QualityAssurance/_AllObservations.cshtml", model);
        }
        private IActionResult QAObservationDetail(long? engagement, long? observation, int page)
        {
            var denied = CheckQAAccess(page);
            if (denied != null) return denied;
            if (!QAOwnsEngagement(engagement)) return Forbid();
            if (!(engagement > 0) || !(observation > 0)) return BadRequest();
            if (page != 0)
            {
                if (engagement > int.MaxValue || observation > int.MaxValue) return BadRequest();
                if (!CanReadQACheckingRow(page, (int)engagement.Value, (int)observation.Value)) return Forbid();
            }
            var detail = dBConnection.GetQAObservationDetails(engagement.Value, observation.Value);
            if (detail.Originals.Count == 0 || detail.Originals.Any(o => o.Id != observation.Value.ToString(CultureInfo.InvariantCulture)))
                return NotFound();
            if (page != 0)
            {
                ViewData["CheckingSupport"] = new QACheckingSupport
                {
                    Officials = dBConnection.GetObservationResponsiblePPNOs((int)observation.Value, (int)engagement.Value),
                    Evidence = dBConnection.GetRespondedObservationEvidences((int)observation.Value)
                };
            }
            return PartialView("~/Views/QualityAssurance/_ObservationDetail.cshtml", QaObservationMapper.Map(detail));
        }

        private bool CanReadQACheckingRow(int page, int engagement, int observation)
        {
            if (!HasQARead(page == 417 ? nameof(GetQADraftObservations) : nameof(GetQAQualityObservations))) return false;
            var key = observation.ToString(CultureInfo.InvariantCulture);
            return dBConnection.GetQAAuditObservations(engagement).Any(row =>
                row.ENG_ID == engagement.ToString(CultureInfo.InvariantCulture) && row.OBS_ID == key &&
                (page == 417 || row.STATUS_ID == "8")) &&
                (page == 417 || dBConnection.GetEntityObservationDetails(engagement).Any(o => o.OBS_ID == key));
        }

        [HttpGet]
        public IActionResult GetQADraftEvidence(int engagement, int observation, string fileId) =>
            QACheckingEvidence(417, engagement, observation, fileId);

        [HttpGet]
        public IActionResult GetQAQualityEvidence(int engagement, int observation, string fileId) =>
            QACheckingEvidence(418, engagement, observation, fileId);

        private IActionResult QACheckingEvidence(int page, int engagement, int observation, string fileId)
        {
            var denied = CheckQAAccess(page);
            if (denied != null) return denied;
            if (!QAOwnsEngagement(engagement)) return Forbid();
            if (engagement <= 0 || observation <= 0 || string.IsNullOrWhiteSpace(fileId)) return BadRequest();
            if (!HasQARead(page == 417 ? nameof(GetQADraftObservationDetails) : nameof(GetQAQualityObservationDetails))
                || !CanReadQACheckingRow(page, engagement, observation)
                || !dBConnection.GetRespondedObservationEvidences(observation).Any(f => f.FILE_ID == fileId))
                return Forbid();
            var file = dBConnection.GetAuditeeEvidenceData(fileId);
            if (file?.FILE_ID != fileId) return NotFound();
            return QAAttachment(file.IMAGE_DATA);
        }

        [HttpGet]
        public IActionResult GetQAReport(string code, long? cluster, long? period, string officer, string format = "html")
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (!QAHead) return Forbid();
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

        [HttpGet]
        public IActionResult GetQAWorkingPaperLoanCases(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return Json(dBConnection.GetWorkingPaperLoanCases(engagement.ToString(CultureInfo.InvariantCulture)));
        }

        [HttpGet]
        public IActionResult GetQAWorkingPaperVoucherChecking(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return Json(dBConnection.GetWorkingPaperVoucherChecking(engagement.ToString(CultureInfo.InvariantCulture)));
        }

        [HttpGet]
        public IActionResult GetQAWorkingPaperAccountOpening(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return Json(dBConnection.GetWorkingPaperAccountOpening(engagement.ToString(CultureInfo.InvariantCulture)));
        }

        [HttpGet]
        public IActionResult GetQAWorkingPaperFixedAssets(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return Json(dBConnection.GetWorkingPaperFixedAssets(engagement.ToString(CultureInfo.InvariantCulture)));
        }

        [HttpGet]
        public IActionResult GetQAWorkingPaperCashCounter(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return Json(dBConnection.GetWorkingPaperCashCounter(engagement.ToString(CultureInfo.InvariantCulture)));
        }
    }
}
