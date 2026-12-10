using System;
using System.Collections.Generic;
namespace AIS.Models.QualityAssurance
{
 // Identifiers cross the JSON boundary as strings to preserve Oracle NUMBER precision.
 public sealed class QaCluster { public string Id {get;set;} public string Name {get;set;} }
 public sealed class QaPeriod { public string Id {get;set;} public string Name {get;set;} public string ClusterId {get;set;} }
 public sealed class QaOfficer { public string PpNumber {get;set;} public string Name {get;set;} }
 public sealed class QaEngagement { public string Id {get;set;} public string Entity {get;set;} public string Cluster {get;set;} public string Period {get;set;} public DateTime? Start {get;set;} public DateTime? End {get;set;} public string Status {get;set;} }
 public sealed class QaSourceReference { public string EngagementId {get;set;} public string StepCode {get;set;} public string SourceType {get;set;} public string SourceId {get;set;} }
 public sealed class QaEvidence { public string Id {get;set;} public string FileName {get;set;} public string MediaType {get;set;} public long? Length {get;set;} }
 public sealed class QaHistoryEntry { public string Id {get;set;} public string Actor {get;set;} public string Action {get;set;} public DateTime? OccurredOn {get;set;} public string Remarks {get;set;} }
 public sealed class QaReviewStep { public string Id {get;set;} public string Name {get;set;} public string Status {get;set;} public string AssignedReviewer {get;set;} public string ActualReviewer {get;set;} public DateTime? InitiatedOn {get;set;} public DateTime? CompletedOn {get;set;} public string Remarks {get;set;} public string NotApplicableReason {get;set;} public string ApprovedBy {get;set;} public int? Findings {get;set;} }
 public sealed class QaExercise { public string Id {get;set;} public string EngagementId {get;set;} public string Version {get;set;} public string Status {get;set;} public string Assignee {get;set;} public decimal? Progress {get;set;} public List<QaReviewStep> Steps {get;set;} = new(); public List<QaHistoryEntry> History {get;set;} = new(); }
 public sealed class QaFinding { public string Id {get;set;} public string QaId {get;set;} public string Version {get;set;} public QaSourceReference Source {get;set;} public string Title {get;set;} public string Details {get;set;} public string CategoryId {get;set;} public string SeverityId {get;set;} public string Status {get;set;} public List<QaEvidence> Evidence {get;set;} = new(); }
 public sealed class QaSourceReview { public string Title {get;set;} public string Contract {get;set;} public string[] Columns {get;set;} public string[] DetailSections {get;set;} public bool Available {get;set;} }
 public sealed class QaOriginalObservation { public string Id {get;set;} public string Heading {get;set;} public string SanitizedHtml {get;set;} public string Process {get;set;} public string SubProcess {get;set;} public string Checklist {get;set;} public string Annexure {get;set;} public string Risk {get;set;} public string Memo {get;set;} public string DraftPara {get;set;} public string FinalPara {get;set;} public string Amount {get;set;} public string Instances {get;set;} }
 public sealed class QaObservationDetail { public List<QaOriginalObservation> Originals {get;set;} = new(); public List<string> AuditeeResponses {get;set;} = new(); public List<string> AuditorRecommendations {get;set;} = new(); public List<string> HeadComments {get;set;} = new(); public List<string> QualityRecommendations {get;set;} = new(); public List<string> QualityGists {get;set;} = new(); }
 public sealed class QaTransitionRequest { public string QaId {get;set;} public string Version {get;set;} public string Action {get;set;} public string Remarks {get;set;} }
 public sealed class QaCompliance { public string FindingId {get;set;} public string Version {get;set;} public string Status {get;set;} public DateTime? DueOn {get;set;} public int? AgingDays {get;set;} public List<QaHistoryEntry> History {get;set;} = new(); }
 public sealed class QaReport { public string Code {get;set;} public string Title {get;set;} public DateTime GeneratedOn {get;set;} public string FilterDescription {get;set;} }
}
