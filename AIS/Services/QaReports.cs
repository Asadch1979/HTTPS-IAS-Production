using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Net;
using iText.Kernel.Pdf;
using iText.Kernel.Geom;
using iText.Layout;
using iText.Layout.Element;
namespace AIS.Services {
 public sealed class QaReportTable {
  public string Title {get;set;}
  public string Scope {get;set;}
  public string[] Columns {get;set;}
  public List<string[]> Rows {get;set;} = new();
 }
 public static class QaReports {
  private static string QAReportValue(object value) => value == null ? "Not recorded" : Convert.ToString(value, CultureInfo.InvariantCulture);
  public static QaReportTable Map(string code, IEnumerable<AIS.Models.QualityAssurance.QAStaffPerformanceModel> rows, string officer, string scope)
  {
   if (!string.IsNullOrWhiteSpace(officer)) rows = rows.Where(row => row.PPNO == officer);
   return new QaReportTable { Title = "QA " + code, Scope = scope, Columns = new[] { "PPNO","EMPLOYEE NAME","AUDIT CLUSTER","AUDIT PERIOD","EXERCISES ASSIGNED","EXERCISES INITIATED","EXERCISES COMPLETED","EXERCISES PENDING","EXERCISES OVERDUE","COMPLETION PCT","AVG COMPLETION DAYS","STEPS COMPLETED","QA OBSERVATIONS RAISED" }, Rows = rows.Select(row => new[] { QAReportValue(row.PPNO),QAReportValue(row.EMPLOYEE_NAME),QAReportValue(row.AUDIT_CLUSTER),QAReportValue(row.AUDIT_PERIOD),QAReportValue(row.EXERCISES_ASSIGNED),QAReportValue(row.EXERCISES_INITIATED),QAReportValue(row.EXERCISES_COMPLETED),QAReportValue(row.EXERCISES_PENDING),QAReportValue(row.EXERCISES_OVERDUE),QAReportValue(row.COMPLETION_PCT),QAReportValue(row.AVG_COMPLETION_DAYS),QAReportValue(row.STEPS_COMPLETED),QAReportValue(row.QA_OBSERVATIONS_RAISED) }).ToList() };
  }

  public static QaReportTable Map(string code, IEnumerable<AIS.Models.QualityAssurance.QAClusterCoverageModel> rows, string officer, string scope)
  {
   return new QaReportTable { Title = "QA " + code, Scope = scope, Columns = new[] { "AUDIT CLUSTER","AUDIT PERIOD","ELIGIBLE ENGAGEMENTS","SELECTED ENGAGEMENTS","REVIEWED ENGAGEMENTS","PENDING ENGAGEMENTS","COVERAGE PCT","TOTAL EXERCISES","REPEAT EXERCISES","QA OBSERVATIONS" }, Rows = rows.Select(row => new[] { QAReportValue(row.AUDIT_CLUSTER),QAReportValue(row.AUDIT_PERIOD),QAReportValue(row.ELIGIBLE_ENGAGEMENTS),QAReportValue(row.SELECTED_ENGAGEMENTS),QAReportValue(row.REVIEWED_ENGAGEMENTS),QAReportValue(row.PENDING_ENGAGEMENTS),QAReportValue(row.COVERAGE_PCT),QAReportValue(row.TOTAL_EXERCISES),QAReportValue(row.REPEAT_EXERCISES),QAReportValue(row.QA_OBSERVATIONS) }).ToList() };
  }

  public static QaReportTable Map(string code, IEnumerable<AIS.Models.QualityAssurance.QAExerciseProgressModel> rows, string officer, string scope)
  {
   if (!string.IsNullOrWhiteSpace(officer)) rows = rows.Where(row => row.ASSIGNED_TO_PPNO == officer);
   if (code == "Pending") rows = rows.Where(row => row.EXERCISE_STATUS != "COMPLETED" && row.EXERCISE_STATUS != "CANCELLED");
   return new QaReportTable { Title = "QA " + code, Scope = scope, Columns = new[] { "QA ID","ENG ID","ENTITY NAME","AUDIT CLUSTER","AUDIT PERIOD","ASSIGNED TO PPNO","ASSIGNED ON","TARGET DATE","INITIATED ON","COMPLETED ON","COMPLETED STEPS","APPLICABLE STEPS","PROGRESS PCT","QA OBSERVATIONS","EXERCISE STATUS","OVERDUE DAYS" }, Rows = rows.Select(row => new[] { QAReportValue(row.QA_ID),QAReportValue(row.ENG_ID),QAReportValue(row.ENTITY_NAME),QAReportValue(row.AUDIT_CLUSTER),QAReportValue(row.AUDIT_PERIOD),QAReportValue(row.ASSIGNED_TO_PPNO),QAReportValue(row.ASSIGNED_ON),QAReportValue(row.TARGET_DATE),QAReportValue(row.INITIATED_ON),QAReportValue(row.COMPLETED_ON),QAReportValue(row.COMPLETED_STEPS),QAReportValue(row.APPLICABLE_STEPS),QAReportValue(row.PROGRESS_PCT),QAReportValue(row.QA_OBSERVATIONS),QAReportValue(row.EXERCISE_STATUS),QAReportValue(row.OVERDUE_DAYS) }).ToList() };
  }
  public static byte[] Excel(QaReportTable report) {
   // Excel-compatible HTML follows the existing IAS export convention. Cells are explicit text.
   var html=new StringBuilder("<html><head><meta charset=\"utf-8\"></head><body>");
   html.Append("<h1>").Append(WebUtility.HtmlEncode(report.Title)).Append("</h1><p>").Append(WebUtility.HtmlEncode(report.Scope)).Append("</p><table border=\"1\">");
   foreach(var row in new[]{report.Columns}.Concat(report.Rows)){html.Append("<tr>");foreach(var cell in row)html.Append("<td style=\"mso-number-format:'\\@'\">").Append(WebUtility.HtmlEncode(AIS.Services.CsvSanitizer.Sanitize(cell))).Append("</td>");html.Append("</tr>");}
   return Encoding.UTF8.GetBytes(html.Append("</table></body></html>").ToString());
  }
  public static byte[] Pdf(QaReportTable report) {
   using var stream=new MemoryStream();
   using(var pdf=new PdfDocument(new PdfWriter(stream)))using(var document=new Document(pdf,PageSize.A3.Rotate())) {
    document.Add(new Paragraph(report.Title));document.Add(new Paragraph(report.Scope).SetFontSize(9));
    var table=new Table(report.Columns.Length).UseAllAvailableWidth();foreach(var column in report.Columns)table.AddHeaderCell(new Cell().Add(new Paragraph(column).SetFontSize(7)));
    foreach(var row in report.Rows)foreach(var cell in row)table.AddCell(new Cell().Add(new Paragraph(cell??"Not recorded").SetFontSize(7)));
    document.Add(table);
   }
   return stream.ToArray();
  }
 }
}


