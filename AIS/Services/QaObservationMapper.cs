using AIS.Models.QualityAssurance;
using System.Collections.Generic;
using System.Linq;
namespace AIS.Services
{
 public static class QaObservationMapper
 {
  public static QaObservationDetail Map(Dictionary<string,List<Dictionary<string,object>>> cursors)
  {
   string Text(Dictionary<string,object> row,string key) => row.TryGetValue(key,out var value) ? value?.ToString() : null;
   List<string> Children(string cursor,string key) => cursors[cursor].Select(row=>ParaDisplayHtml.Sanitize(Text(row,key))).ToList();
   return new QaObservationDetail {
    Originals=cursors["IO_DETAILS"].Select(row=>new QaOriginalObservation { Id=Text(row,"OBS_ID"),Heading=Text(row,"HEADINGS"),SanitizedHtml=ParaDisplayHtml.Sanitize(Text(row,"TEXT")),Process=Text(row,"PROCESS"),SubProcess=Text(row,"SUB_PROCESS"),Checklist=Text(row,"CHECK_LIST_DETAIL"),Annexure=Text(row,"ANNEXURE_NAME") ?? (Text(row,"ANNEX_ID") == null ? "Not recorded" : "Annexure ID " + Text(row,"ANNEX_ID")),Risk=Text(row,"RISK_NAME") ?? (Text(row,"SEVERITY") == null ? "Not recorded" : "Risk ID " + Text(row,"SEVERITY")),Memo=Text(row,"MEMO_NUMBER"),DraftPara=Text(row,"DRAFT_PARA_NO"),FinalPara=Text(row,"FINAL_PARA_NO"),Amount=Text(row,"AMOUNT_INVOLVED"),Instances=Text(row,"NO_OF_INSTANCES") }).ToList(),
    AuditeeResponses=Children("IO_AUDITEE_RESPONSE","REPLY"),AuditorRecommendations=Children("IO_AUDITOR_RECOM","RECOMMENDATION"),HeadComments=Children("IO_HEAD_RECOM","HEAD_RECOM"),QualityRecommendations=Children("IO_QA_RECOM","QA_RECOM"),QualityGists=Children("IO_QA_GIST","QA_GIST")
   };
  }
 }
}

