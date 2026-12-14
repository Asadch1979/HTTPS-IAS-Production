using System;
using System.Text.Json.Serialization;
namespace AIS.Models.QualityAssurance
{
    public sealed class QAAuditClusterModel
    {
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
    }
    public sealed class QAAuditPeriodModel
    {
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
        [JsonPropertyName("PERIOD_ID")] public string PERIOD_ID { get; set; }
        [JsonPropertyName("AUDIT_PERIOD")] public string AUDIT_PERIOD { get; set; }
        [JsonPropertyName("ELIGIBLE_ENGAGEMENTS")] public decimal? ELIGIBLE_ENGAGEMENTS { get; set; }
    }
    public sealed class QAAuditEngagementModel
    {
        [JsonPropertyName("ENG_ID")] public string ENG_ID { get; set; }
        [JsonPropertyName("ENTITY_ID")] public string ENTITY_ID { get; set; }
        [JsonPropertyName("ENTITY_NAME")] public string ENTITY_NAME { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
        [JsonPropertyName("PERIOD_ID")] public string PERIOD_ID { get; set; }
        [JsonPropertyName("AUDIT_PERIOD")] public string AUDIT_PERIOD { get; set; }
        [JsonPropertyName("AUDIT_STARTDATE")] public DateTime? AUDIT_STARTDATE { get; set; }
        [JsonPropertyName("AUDIT_ENDDATE")] public DateTime? AUDIT_ENDDATE { get; set; }
        [JsonPropertyName("STATUS_ID")] public string STATUS_ID { get; set; }
        [JsonPropertyName("STATUS_NAME")] public string STATUS_NAME { get; set; }
        [JsonPropertyName("DISPLAY_TEXT")] public string DISPLAY_TEXT { get; set; }
    }
    public sealed class QAEligibleStaffModel
    {
        [JsonPropertyName("PPNO")] public string PPNO { get; set; }
        [JsonPropertyName("EMPLOYEE_NAME")] public string EMPLOYEE_NAME { get; set; }
    }
    public sealed class QAExerciseProgressModel
    {
        [JsonPropertyName("QA_ID")] public string QA_ID { get; set; }
        [JsonPropertyName("ENG_ID")] public string ENG_ID { get; set; }
        [JsonPropertyName("ENTITY_ID")] public string ENTITY_ID { get; set; }
        [JsonPropertyName("ENTITY_NAME")] public string ENTITY_NAME { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
        [JsonPropertyName("PERIOD_ID")] public string PERIOD_ID { get; set; }
        [JsonPropertyName("AUDIT_PERIOD")] public string AUDIT_PERIOD { get; set; }
        [JsonPropertyName("EXERCISE_STATUS")] public string EXERCISE_STATUS { get; set; }
        [JsonPropertyName("ASSIGNED_TO_PPNO")] public string ASSIGNED_TO_PPNO { get; set; }
        [JsonPropertyName("ASSIGNED_ON")] public DateTime? ASSIGNED_ON { get; set; }
        [JsonPropertyName("TARGET_DATE")] public DateTime? TARGET_DATE { get; set; }
        [JsonPropertyName("INITIATED_ON")] public DateTime? INITIATED_ON { get; set; }
        [JsonPropertyName("COMPLETED_ON")] public DateTime? COMPLETED_ON { get; set; }
        [JsonPropertyName("TOTAL_STEPS")] public decimal? TOTAL_STEPS { get; set; }
        [JsonPropertyName("COMPLETED_STEPS")] public decimal? COMPLETED_STEPS { get; set; }
        [JsonPropertyName("NA_STEPS")] public decimal? NA_STEPS { get; set; }
        [JsonPropertyName("APPLICABLE_STEPS")] public decimal? APPLICABLE_STEPS { get; set; }
        [JsonPropertyName("PROGRESS_PCT")] public decimal? PROGRESS_PCT { get; set; }
        [JsonPropertyName("QA_OBSERVATIONS")] public decimal? QA_OBSERVATIONS { get; set; }
        [JsonPropertyName("OVERDUE_FLAG")] public decimal? OVERDUE_FLAG { get; set; }
        [JsonPropertyName("OVERDUE_DAYS")] public decimal? OVERDUE_DAYS { get; set; }
    }
    public sealed class QAStaffPerformanceModel
    {
        [JsonPropertyName("PPNO")] public string PPNO { get; set; }
        [JsonPropertyName("EMPLOYEE_NAME")] public string EMPLOYEE_NAME { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
        [JsonPropertyName("PERIOD_ID")] public string PERIOD_ID { get; set; }
        [JsonPropertyName("AUDIT_PERIOD")] public string AUDIT_PERIOD { get; set; }
        [JsonPropertyName("EXERCISES_ASSIGNED")] public decimal? EXERCISES_ASSIGNED { get; set; }
        [JsonPropertyName("EXERCISES_INITIATED")] public decimal? EXERCISES_INITIATED { get; set; }
        [JsonPropertyName("EXERCISES_COMPLETED")] public decimal? EXERCISES_COMPLETED { get; set; }
        [JsonPropertyName("EXERCISES_PENDING")] public decimal? EXERCISES_PENDING { get; set; }
        [JsonPropertyName("EXERCISES_OVERDUE")] public decimal? EXERCISES_OVERDUE { get; set; }
        [JsonPropertyName("COMPLETION_PCT")] public decimal? COMPLETION_PCT { get; set; }
        [JsonPropertyName("AVG_COMPLETION_DAYS")] public decimal? AVG_COMPLETION_DAYS { get; set; }
        [JsonPropertyName("STEPS_COMPLETED")] public decimal? STEPS_COMPLETED { get; set; }
        [JsonPropertyName("QA_OBSERVATIONS_RAISED")] public decimal? QA_OBSERVATIONS_RAISED { get; set; }
    }
    public sealed class QAClusterCoverageModel
    {
        [JsonPropertyName("AUDIT_CLUSTER_ID")] public string AUDIT_CLUSTER_ID { get; set; }
        [JsonPropertyName("AUDIT_CLUSTER")] public string AUDIT_CLUSTER { get; set; }
        [JsonPropertyName("PERIOD_ID")] public string PERIOD_ID { get; set; }
        [JsonPropertyName("AUDIT_PERIOD")] public string AUDIT_PERIOD { get; set; }
        [JsonPropertyName("ELIGIBLE_ENGAGEMENTS")] public decimal? ELIGIBLE_ENGAGEMENTS { get; set; }
        [JsonPropertyName("SELECTED_ENGAGEMENTS")] public decimal? SELECTED_ENGAGEMENTS { get; set; }
        [JsonPropertyName("REVIEWED_ENGAGEMENTS")] public decimal? REVIEWED_ENGAGEMENTS { get; set; }
        [JsonPropertyName("PENDING_ENGAGEMENTS")] public decimal? PENDING_ENGAGEMENTS { get; set; }
        [JsonPropertyName("COVERAGE_PCT")] public decimal? COVERAGE_PCT { get; set; }
        [JsonPropertyName("TOTAL_EXERCISES")] public decimal? TOTAL_EXERCISES { get; set; }
        [JsonPropertyName("REPEAT_EXERCISES")] public decimal? REPEAT_EXERCISES { get; set; }
        [JsonPropertyName("QA_OBSERVATIONS")] public decimal? QA_OBSERVATIONS { get; set; }
    }
    public sealed class QAAuditObservationModel
    {
        [JsonPropertyName("OBS_ID")] public string OBS_ID { get; set; }
        [JsonPropertyName("ENG_ID")] public string ENG_ID { get; set; }
        [JsonPropertyName("MEMO_NUMBER")] public string MEMO_NUMBER { get; set; }
        [JsonPropertyName("DRAFT_PARA_NO")] public string DRAFT_PARA_NO { get; set; }
        [JsonPropertyName("FINAL_PARA_NO")] public string FINAL_PARA_NO { get; set; }
        [JsonPropertyName("STATUS_ID")] public string STATUS_ID { get; set; }
        [JsonPropertyName("OBS_STATUS")] public string OBS_STATUS { get; set; }
        [JsonPropertyName("RISK_ID")] public string RISK_ID { get; set; }
        [JsonPropertyName("RISK_NAME")] public string RISK_NAME { get; set; }
        [JsonPropertyName("AMOUNT_INVOLVED")] public decimal? AMOUNT_INVOLVED { get; set; }
        [JsonPropertyName("NO_OF_INSTANCES")] public decimal? NO_OF_INSTANCES { get; set; }
    }
}

