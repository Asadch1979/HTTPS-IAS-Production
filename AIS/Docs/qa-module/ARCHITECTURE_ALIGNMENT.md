# QA architectural alignment — final mapping

For the shared Sampling, Exception Monitoring and BO checking components, see the [operational dependency matrix](OPERATIONAL_REVIEW.md). It supplements the original nine PKG_QA contracts below. The All-tab HTTP routes remain registered pending owner review.

All methods below are in DBConnection.QA.cs and obtain their own user from SessionHandler. All procedure names have PKG_QA prefix. ApiCallsController.QA.cs contains the GET actions. No generic public dispatcher or nested dictionary retrieval remains.

| API action | Dedicated DBConnection method | Procedure | Result |
|---|---|---|---|
| GetQAAuditClusters | GetQAAuditClusters | P_GET_AUDIT_CLUSTERS | List<QAAuditClusterModel> |
| GetQAAuditPeriods | GetQAAuditPeriods | P_GET_AUDIT_PERIODS | List<QAAuditPeriodModel> |
| GetQAAuditEngagements | GetQAAuditEngagements | P_GET_ENGAGEMENTS | List<QAAuditEngagementModel> |
| GetQAEligibleStaff | GetQAEligibleStaff | P_GET_ELIGIBLE_STAFF | List<QAEligibleStaffModel> |
| GetQAExerciseProgress | GetQAExerciseProgress | P_GET_EXERCISE_PROGRESS | List<QAExerciseProgressModel> |
| GetQAStaffPerformance | GetQAStaffPerformance | P_GET_STAFF_PERFORMANCE | List<QAStaffPerformanceModel> |
| GetQAClusterCoverage | GetQAClusterCoverage | P_GET_CLUSTER_COVERAGE | List<QAClusterCoverageModel> |
| GetQAAuditObservations, GetQADraftObservations, GetQAQualityObservations | GetQAAuditObservations | P_GET_OBSERVATIONS | List<QAAuditObservationModel>, mapped to distinct Razor list partials |
| GetQAObservationDetails, GetQADraftObservationDetails, GetQAQualityObservationDetails | GetQAObservationDetails | P_GET_OBSERVATION_DETAILS | QAObservationDetailsModel, all six cursors retained and mapped to sanitized view |
| GetQAReport | GetQAStaffPerformance / GetQAClusterCoverage / GetQAExerciseProgress | P_GET_STAFF_PERFORMANCE / P_GET_CLUSTER_COVERAGE / P_GET_EXERCISE_PROGRESS | Typed report mapping, HTML/PDF/Excel-compatible export |

Eight list model classes are in QAReadModels.cs; the six-cursor composite is QAObservationDetailsModel.cs. JSON list APIs return arrays, not IO_CURSOR envelopes. JsonPropertyName explicitly preserves uppercase field names used by existing QA JavaScript. Identifiers are decimal strings; metrics are nullable decimal; dates are nullable DateTime. Missing expected columns fail the contract rather than silently manufacturing zero. Only explicitly mapped fields are exposed. CLOBs are materialized, identifiers never pass through a floating point conversion. Binary retrieval remains outside these nine read contracts.

Dedicated methods explicitly bind P_USER_ID/P_SESSION_ID and procedure-specific arguments; CommandType.StoredProcedure, BindByName, disposal and GuardAgainstDynamicSql are preserved. Private helpers handle conversion, child cursors and safe exception context only. Global IAS SystemErrorMonitor handles failures without logging session parameters.

QualityAssuranceController now renders only Dashboard, Assignment, Review, Monitoring, Reports and Compliance. Dashboard explicitly checks existing page 469. Navigation uses allowed menu page IDs without Super User shortcuts. ApiCalls access additionally requires 469, the operation path grant, and 417/418 as applicable. Role and supervisor matrix validation remains in the supplied package, not hardcoded role exemptions.

Observation list/detail APIs return authorized Razor fragments from explicit absolute view paths, preserving existing UI. Report service has typed overloads rather than dictionaries. All Workspace URLs target ApiCalls with Url.Action, retaining virtual directory support. UI selection, pagination, source identity, stale response suppression, unsaved warnings and report filters remain in place.

Restrictions: no tests/builds run; no SQL/package/object changes; no deployment. Source/workflow/evidence/compliance dependencies previously documented remain unavailable. Existing local edits to _ObservationDetail.cshtml, _SourceReview.cshtml, Page ID.xlsx, application configuration and project/publish artifacts are excluded from this refactoring commit. BO cutover remains unactivated.
