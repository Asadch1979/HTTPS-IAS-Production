using AIS.Models;
using AIS.Models.QualityAssurance;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AIS.Controllers
{
    public partial class ApiCallsController
    {
        // The operational routes have no QA ownership gate. Never trust a client mode,
        // referrer or button state, even if an operational grant is inherited.
        private static readonly HashSet<string> RestrictedQAOperations = new(StringComparer.OrdinalIgnoreCase)
        {
            "Get_Working_Paper_Loan_Cases", "Add_Working_Paper_Loan_Cases",
            "Get_Working_Paper_Voucher_Checking", "Add_Working_Paper_Voucher_Checking",
            "Get_Working_Paper_Account_Opening", "Add_Working_Paper_Account_Opening",
            "Get_Working_Paper_Fixed_Assets", "Add_Working_Paper_Fixed_Assets",
            "Get_Working_Paper_Cash_Counter", "Add_Working_Paper_Cash_Counter",
            "regenerate_sample_of_loans", "regenerate_exception", "create_engagement_sample_data",
            "create_engagement_Exception_data", "add_exception_account_report", "save_exception_report_format",
            "update_exception_report_format", "save_observations", "save_observations_cau", "reply_observation",
            "update_observation_text", "update_observation_status", "AddObservationToDraft",
            "FinalizeOrSettleObservation", "drop_observation", "submit_observation_to_auditee",
            "RequestDeleteObservation", "update_memo_draft_para_no", "update_para_for_manage_audit_paras",
            "submit_pre_concluding", "update_audit_para_for_finalization", "update_audit_para_for_finalization_ho",
            "add_observation_gist_and_recommendation", "submit_dsa_to_auditee", "draft_dsa",
            "add_responsible_to_observation", "delete_responsible_from_observation",
            "close_draft_audit", "conclude_draft_audit", "update_observation_numbers_for_status_reversal",
            "audit_engagement_obs_status_reversal", "assign_annexure_with_para", "authorize_para_for_manage_audit_paras",
            "referredback_para_for_manage_audit_paras", "get_list_of_reports", "draft_report_summary",
            "get_list_of_samples", "get_loan_samples", "get_biomet_sampling_details",
            "get_biomet_account_transaction_sampling_details", "get_biomet_account_documents_sampling_details",
            "get_loan_documents", "get_loan_document_data", "get_sample_loan_transactions",
            "get_exception_monitor_details", "get_exception_account_report", "get_loan_Exceptions",
            "get_finalized_observations_draft_branch", "get_finalized_observations_draft",
            "get_obs_for_pre_concluding", "get_obs_details_by_id", "get_obs_details_by_id_pre_con",
            "get_observation_text_branches", "get_responded_obs_evidences", "get_auditee_evidence_data",
            "get_observation_responsible_ppnos", "get_obs_details_by_id_pre_con_ho", "get_obs_details_by_id_ho"
        };

        private bool HasQARead(string action) =>
            sessionHandler.HasApiPermissionForPath("GET", Request.PathBase.Value, Url.Action(action, "ApiCalls"));

        private IActionResult CheckQAMonitoring(long cluster, long period, int engagement)
        {
            var denied = CheckQAAccess();
            if (denied != null) return denied;
            if (cluster <= 0 || period <= 0 || engagement <= 0) return BadRequest();
            if (!HasQARead(nameof(GetQAAuditEngagements))) return Forbid();
            // PKG_QA validates the active session, role/supervisor and FAD jurisdiction.
            var authorized = dBConnection.GetQAAuditEngagements(cluster, period).Any(row =>
                row.ENG_ID == engagement.ToString(CultureInfo.InvariantCulture) &&
                row.AUDIT_CLUSTER_ID == cluster.ToString(CultureInfo.InvariantCulture) &&
                row.PERIOD_ID == period.ToString(CultureInfo.InvariantCulture));
            return authorized && QAOwnsEngagement(engagement, cluster, period) ? null : Forbid();
        }

        [HttpGet]
        public IActionResult GetQASamples(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return PartialView("~/Views/Sampling/_SampleMonitoringGrid.cshtml",
                new QAMonitoringGrid { Samples = dBConnection.GetListOfSamples(engagement) });
        }

        [HttpGet]
        public IActionResult GetQAExceptions(long cluster, long period, int engagement)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            return PartialView("~/Views/Sampling/_ExceptionMonitoringGrid.cshtml",
                new QAMonitoringGrid { Exceptions = dBConnection.GetExceptionMonitorDetails(engagement)
                    .Where(row => row.EngId == engagement).ToList() });
        }

        [HttpGet]
        public IActionResult GetQASampleDetails(long cluster, long period, int engagement, int sample)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            var detail = QASample(engagement, sample);
            if (detail == null) return Forbid();
            return PartialView("~/Views/QualityAssurance/_MonitoringDetail.cshtml", detail);
        }

        [HttpGet]
        public IActionResult GetQAExceptionDetails(long cluster, long period, int engagement, int report)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            var detail = QAException(engagement, report);
            if (detail == null) return Forbid();
            return PartialView("~/Views/QualityAssurance/_MonitoringDetail.cshtml", detail);
        }

        private QAMonitoringDetail QASample(int engagement, int sample)
        {
            if (sample <= 0 || !HasQARead(nameof(GetQASamples))) return null;
            var item = dBConnection.GetListOfSamples(engagement).FirstOrDefault(s => s.SAMPLE_ID == sample);
            if (item == null) return null;
            var detail = new QAMonitoringDetail { Sample = sample, Title = item.SAMPLE_TYPE };
            switch (item.SAMPLE_INDICATOR?.Trim().ToUpperInvariant())
            {
                case "A":
                    // PKG_SM.P_GET_ACCOUNT aliases T_SAMPLE_ACCOUNTS_DATA.ENG_ID as BRANCHCODE.
                    detail.Accounts = dBConnection.GetBiometSamplingDetails(engagement)
                        .Where(a => a.BRANCH_CODE == engagement.ToString(CultureInfo.InvariantCulture)).ToList();
                    break;
                case "L":
                    int.TryParse(item.LOAN_STATUS, out var status);
                    detail.Loans = dBConnection.GetLoanSamples("L", status, engagement, sample);
                    break;
                default: return null;
            }
            return detail;
        }

        private static string QAValue(Dictionary<string, object> row, string key) =>
            row.TryGetValue(key, out var value) ? Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim() : null;

        private QAMonitoringDetail QAException(int engagement, int report)
        {
            if (report <= 0 || !HasQARead(nameof(GetQAExceptions))) return null;
            var item = dBConnection.GetExceptionMonitorDetails(engagement)
                .FirstOrDefault(r => r.EngId == engagement && r.ErId == report);
            if (item == null) return null;
            var data = dBConnection.GetExceptionReportData(report, engagement);
            data.Columns.RemoveAll(c => c.ReportId != report || c.IsActive != "Y" || string.IsNullOrWhiteSpace(c.ColumnName));
            data.Rows.RemoveAll(r => QAValue(r, "ENG_ID") != engagement.ToString(CultureInfo.InvariantCulture)
                || QAValue(r, "ER_ID") != report.ToString(CultureInfo.InvariantCulture));
            var detail = new QAMonitoringDetail { Report = report, Title = item.ReportTitle, Exceptions = data };
            if (string.Equals(item.ReportType?.Trim(), "L", StringComparison.OrdinalIgnoreCase))
            {
                // The legacy loan reader takes branch/period/status only. Intersect with this report.
                var cases = data.Rows.Select(r => QAValue(r, "LC_NO")).Where(v => !string.IsNullOrWhiteSpace(v)).ToHashSet();
                var config = dBConnection.GetListOfreports(engagement).FirstOrDefault(r => r.REPORT_ID == report);
                if (cases.Count > 0 && config != null)
                {
                    int.TryParse(config.LOAN_STATUS, out var status);
                    var candidates = dBConnection.GetLoanExceptions("L", status, engagement)
                        .Where(l => !string.IsNullOrWhiteSpace(l.LOAN_DISB_ID) && cases.Contains(l.LC_NO?.Trim()));
                    // If a case maps to multiple disbursements, the report must identify which one.
                    var disbursements = data.Rows.ToLookup(r => QAValue(r, "LC_NO"), r => QAValue(r, "LOAN_DISB_ID"));
                    detail.Loans = candidates.GroupBy(l => l.LC_NO.Trim()).SelectMany(group =>
                    {
                        var keys = disbursements[group.Key].Where(key => !string.IsNullOrWhiteSpace(key)).ToHashSet();
                        if (keys.Count > 0) return group.Where(l => keys.Contains(l.LOAN_DISB_ID));
                        return group.Select(l => l.LOAN_DISB_ID).Distinct().Count() == 1
                            ? group.AsEnumerable() : Enumerable.Empty<LoanCaseSampleModel>();
                    }).ToList();
                }
            }
            return detail;
        }

        private bool QAOwnsRecord(int engagement, int? sample, int? report, string account, string loan)
        {
            if (sample.HasValue == report.HasValue || string.IsNullOrWhiteSpace(account) == string.IsNullOrWhiteSpace(loan))
                return false;
            var details = sample.HasValue ? nameof(GetQASampleDetails) : nameof(GetQAExceptionDetails);
            if (!HasQARead(details)) return false;
            var parent = sample.HasValue ? QASample(engagement, sample.Value) : QAException(engagement, report.Value);
            if (parent == null) return false;
            if (!string.IsNullOrWhiteSpace(loan))
                return parent.Loans?.Any(l => l.LOAN_DISB_ID == loan) == true;
            return parent.Accounts?.Any(a => a.ACCOUNT_NO == account) == true ||
                parent.Exceptions?.Rows.Any(row => QAValue(row, "ACCOUNT_NO") == account) == true;
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GetQARecordTransactions(long cluster, long period, int engagement, int? sample, int? report, string account, string loan)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            if (!QAOwnsRecord(engagement, sample, report, account, loan)) return Forbid();
            var model = new QARecordDetail();
            if (!string.IsNullOrWhiteSpace(loan))
                model.LoanTransactions = dBConnection.GetLoanSamplesTransactions(engagement, loan);
            else
                model.AccountTransactions = dBConnection.GetBiometAccountTransactionSamplingDetails(engagement, account);
            return PartialView("~/Views/QualityAssurance/_RecordDetail.cshtml", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GetQARecordDocuments(long cluster, long period, int engagement, int? sample, int? report, string account, string loan)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            if (!QAOwnsRecord(engagement, sample, report, account, loan)) return Forbid();
            var model = new QARecordDetail();
            if (!string.IsNullOrWhiteSpace(loan))
                model.LoanDocuments = dBConnection.GetLoanSamplesDocuments(engagement, loan)
                    .Where(d => d.LOAN_DISB_ID == loan && !string.IsNullOrWhiteSpace(d.IMAGE_ID)).ToList();
            else
                model.AccountDocuments = dBConnection.GetBiometAccountDocumentsSamplingDetails(account)
                    .Where(d => d.OldAccountNo == account && d.DocImage?.Length > 0).ToList();
            return PartialView("~/Views/QualityAssurance/_RecordDetail.cshtml", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult GetQARecordDocument(long cluster, long period, int engagement, int? sample, int? report,
            string account, string loan, string document)
        {
            var denied = CheckQAMonitoring(cluster, period, engagement);
            if (denied != null) return denied;
            if (string.IsNullOrWhiteSpace(document) || !sessionHandler.HasApiPermissionForPath("POST", Request.PathBase.Value,
                Url.Action(nameof(GetQARecordDocuments), "ApiCalls")) || !QAOwnsRecord(engagement, sample, report, account, loan))
                return Forbid();
            if (!string.IsNullOrWhiteSpace(loan))
            {
                if (!int.TryParse(document, out var image) || image <= 0 || !dBConnection.GetLoanSamplesDocuments(engagement, loan)
                    .Any(d => d.LOAN_DISB_ID == loan && d.IMAGE_ID == document)) return Forbid();
                var images = dBConnection.GetLoanSamplesDocumentData(image);
                return images.Count == 1 ? QAAttachment(images[0].IMAGE_DATA) : NotFound();
            }
            var pages = dBConnection.GetBiometAccountDocumentsSamplingDetails(account)
                .Where(d => d.OldAccountNo == account && d.PageNo == document && d.DocImage?.Length > 0).ToList();
            if (pages.Count != 1) return NotFound();
            return QADownload(pages[0].DocImage);
        }

        private IActionResult QAAttachment(string content)
        {
            if (string.IsNullOrWhiteSpace(content)) return NotFound();
            try
            {
                var bytes = Convert.FromBase64String(content);
                if (bytes.Length == 0) return NotFound();
                return QADownload(bytes);
            }
            catch (FormatException) { return NotFound(); }
        }

        private IActionResult QADownload(byte[] bytes)
        {
            // Force an attachment and allow only known, passive filename extensions.
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            var extension = bytes.AsSpan().StartsWith(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2d }) ? "pdf"
                : bytes.AsSpan().StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? "jpg"
                : bytes.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47 }) ? "png" : "bin";
            return File(bytes, "application/octet-stream", "audit-document." + extension);
        }
    }
}
