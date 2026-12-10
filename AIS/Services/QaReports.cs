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
  public static QaReportTable Map(string code,List<Dictionary<string,object>> rows,string officer,string scope) {
   string Value(Dictionary<string,object> row,string key)=>row.TryGetValue(key,out var value)?value == null ? null : Convert.ToString(value,CultureInfo.InvariantCulture):"Unavailable (column not supplied)";
   var keys=code=="Performance"?new[]{"PPNO","EMPLOYEE_NAME","AUDIT_CLUSTER","AUDIT_PERIOD","EXERCISES_ASSIGNED","EXERCISES_INITIATED","EXERCISES_COMPLETED","EXERCISES_PENDING","EXERCISES_OVERDUE","COMPLETION_PCT","AVG_COMPLETION_DAYS","STEPS_COMPLETED","QA_OBSERVATIONS_RAISED"}:code=="Coverage"?new[]{"AUDIT_CLUSTER","AUDIT_PERIOD","ELIGIBLE_ENGAGEMENTS","SELECTED_ENGAGEMENTS","REVIEWED_ENGAGEMENTS","PENDING_ENGAGEMENTS","COVERAGE_PCT","TOTAL_EXERCISES","REPEAT_EXERCISES","QA_OBSERVATIONS"}:new[]{"QA_ID","ENG_ID","ENTITY_NAME","AUDIT_CLUSTER","AUDIT_PERIOD","ASSIGNED_TO_PPNO","ASSIGNED_ON","TARGET_DATE","INITIATED_ON","COMPLETED_ON","COMPLETED_STEPS","APPLICABLE_STEPS","PROGRESS_PCT","QA_OBSERVATIONS","EXERCISE_STATUS","OVERDUE_DAYS"};
   var filtered=rows.AsEnumerable();
   if(code!="Coverage"&&!string.IsNullOrWhiteSpace(officer))filtered=filtered.Where(row=>Value(row,code=="Performance"?"PPNO":"ASSIGNED_TO_PPNO")==officer);
   if(code=="Pending")filtered=filtered.Where(row=>Value(row,"EXERCISE_STATUS")!="COMPLETED"&&Value(row,"EXERCISE_STATUS")!="CANCELLED");
   return new QaReportTable {Title=code=="Pending"?"Pending and Overdue QA Exercises":"QA "+code,Scope=scope,Columns=keys.Select(key=>key.Replace('_',' ')).ToArray(),Rows=filtered.Select(row=>keys.Select(key=>Value(row,key)??"Not recorded").ToArray()).ToList()};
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

