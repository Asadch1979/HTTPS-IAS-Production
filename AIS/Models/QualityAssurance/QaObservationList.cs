using System.Collections.Generic;
namespace AIS.Models.QualityAssurance {
 public sealed class QaObservationListRow {
  public string Id {get;set;} public string Memo {get;set;} public string DraftPara {get;set;} public string FinalPara {get;set;} public string Status {get;set;} public string Risk {get;set;} public string Amount {get;set;} public string Instances {get;set;}
 }
 public sealed class QaObservationList { public string Mode {get;set;} public List<QaObservationListRow> Rows {get;set;}=new(); }
}
