using System.ComponentModel.DataAnnotations;
namespace AIS.Models.QualityAssurance
{
 public sealed class QaObservationInput
 {
  [Range(1,long.MaxValue)] public long QaId { get; set; }
  [Range(1,long.MaxValue)] public long EngagementId { get; set; }
  [Required] public string ReviewStep { get; set; }
  public string SourceType { get; set; }
  public string SourceId { get; set; }
  [Required] public string Category { get; set; }
  [Required, StringLength(500)] public string Title { get; set; }
  [Required] public string Details { get; set; }
  public string Criteria { get; set; }
  [Required] public string Impact { get; set; }
  [Required] public string Recommendation { get; set; }
  [Required] public string Severity { get; set; }
 }
 public sealed class QaAssignmentInput
 {
  [Range(1,long.MaxValue)] public long EngagementId { get; set; }
 }
 public sealed class QaReassignmentInput
 {
  [Range(1,long.MaxValue)] public long Version { get; set; }
  [Required] public string Assignee { get; set; }
  [Required] public System.DateTime? TargetDate { get; set; }
  public string Remarks { get; set; }
  [Range(1,long.MaxValue)] public long QaId { get; set; }
  [Required] public string ReassignmentReason { get; set; }
 }
}
