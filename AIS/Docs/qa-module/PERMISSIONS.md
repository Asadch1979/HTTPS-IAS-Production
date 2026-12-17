# QA screen and API registration

| MVC path under QualityAssurance/ | Page grant | Access |
|---|---|---|
| Dashboard | 469 | Current officer assignments or authorized departmental scope |
| Assignment | 469 | QA officer, including a Head acting on their own worklist |
| Monitoring | 469 | Head only |
| Review, Compliance | Existing resolved page | Retain legacy registration and require 469 for QA APIs |
| Reports | Existing resolved page | Head plus 469 and selected report grants |

Keep Dashboard as the canonical 469 menu entry. Map Assignment and Monitoring as authorized routes under that page in IAS route permissions. No new IDs. Set server configuration `QualityAssurance:HeadPPNumber` only to the approved employee PP number, matching active T_QA_SUPERVISOR_ACCESS. Missing configuration denies Head access. Neither role nor group 36 confers supervision. Keep application and Oracle revocation synchronized.

Register each verb and path separately. All original audit paths require GetQAExerciseProgress and current open ownership or approved Head scope. Include GetQAAuditEngagements for sampling, exceptions and all five Working Papers. Grant no operational Working Paper endpoints. POST requires antiforgery. 

| ACTION_NAME | PAGE_ID | CONTROLLER_NAME | API_PATH | HTTP_METHOD | Role/group grant | Supervisory requirement |
|---|---|---|---|---|---|---|
| GetQAAuditClusters | 469 | ApiCalls | /ApiCalls/GetQAAuditClusters | GET | QA browse | No |
| GetQAAuditPeriods | 469 | ApiCalls | /ApiCalls/GetQAAuditPeriods | GET | QA browse | No |
| GetQAAuditEngagements | 469 | ApiCalls | /ApiCalls/GetQAAuditEngagements | GET | QA browse | No |
| GetQAEligibleStaff | 469 | ApiCalls | /ApiCalls/GetQAEligibleStaff | GET | Head only | Yes, package enforced |
| GetQAExerciseProgress | 469 | ApiCalls | /ApiCalls/GetQAExerciseProgress | GET | QA officer assigned exercises or supervisor | Package restricts officers to current assignments |
| GetQAStaffPerformance | 469 | ApiCalls | /ApiCalls/GetQAStaffPerformance | GET | Monitoring/report supervisor groups only | Yes, package enforced |
| GetQAClusterCoverage | 469 | ApiCalls | /ApiCalls/GetQAClusterCoverage | GET | Monitoring/report supervisor groups only | Yes, package enforced |
| GetQAAuditObservations | 469 | ApiCalls | /ApiCalls/GetQAAuditObservations | GET | Legacy All list, pending owner decision | No |
| GetQAObservationDetails | 469 | ApiCalls | /ApiCalls/GetQAObservationDetails | GET | Legacy All detail, pending owner decision | No |
| GetQADraftObservations | 417 | ApiCalls | /ApiCalls/GetQADraftObservations | GET | QA browse + 417 + 469 | No implicit supervisor grant |
| GetQADraftObservationDetails | 417 | ApiCalls | /ApiCalls/GetQADraftObservationDetails | GET | QA browse + 417 + 469 | No implicit supervisor grant |
| GetQAQualityObservations | 418 | ApiCalls | /ApiCalls/GetQAQualityObservations | GET | QA browse + 418 + 469 | No implicit supervisor grant |
| GetQAQualityObservationDetails | 418 | ApiCalls | /ApiCalls/GetQAQualityObservationDetails | GET | QA browse + 418 + 469 | No implicit supervisor grant |
| GetQAReport | 469 | ApiCalls | /ApiCalls/GetQAReport | GET | Approved reporting groups plus selected underlying API grant | Head only |
| GetQASamples | 469 | ApiCalls | /ApiCalls/GetQASamples | GET | QA browse + engagement grant | No implicit supervisor grant |
| GetQAExceptions | 469 | ApiCalls | /ApiCalls/GetQAExceptions | GET | QA browse + engagement grant | No implicit supervisor grant |
| GetQASampleDetails | 469 | ApiCalls | /ApiCalls/GetQASampleDetails | GET | Sample list + engagement grant | No implicit supervisor grant |
| GetQAExceptionDetails | 469 | ApiCalls | /ApiCalls/GetQAExceptionDetails | GET | Exception list + engagement grant | No implicit supervisor grant |
| GetQARecordTransactions | 469 | ApiCalls | /ApiCalls/GetQARecordTransactions | POST | Parent list + detail + engagement grant | No implicit supervisor grant |
| GetQARecordDocuments | 469 | ApiCalls | /ApiCalls/GetQARecordDocuments | POST | Parent list + detail + engagement grant | No implicit supervisor grant |
| GetQARecordDocument | 469 | ApiCalls | /ApiCalls/GetQARecordDocument | POST | Documents + parent list + detail + engagement grant | No implicit supervisor grant |
| GetQADraftEvidence | 417 | ApiCalls | /ApiCalls/GetQADraftEvidence | GET | 469 + 417 + Draft list and detail | No implicit supervisor grant |
| GetQAQualityEvidence | 418 | ApiCalls | /ApiCalls/GetQAQualityEvidence | GET | 469 + 418 + Quality list and detail | No implicit supervisor grant |
| GetQAAvailableEngagements | 469 | ApiCalls | /ApiCalls/GetQAAvailableEngagements | GET | QA self-assignment | Eligible metadata only, disabled by default |
| ClaimQAEngagement | 469 | ApiCalls | /ApiCalls/ClaimQAEngagement | POST | Reserve only, disabled (503) | Self only |
| GetQAWorkingPaperLoanCases | 469 | ApiCalls | /ApiCalls/GetQAWorkingPaperLoanCases | GET | QA browse + engagement grant | Scoped read |
| GetQAWorkingPaperVoucherChecking | 469 | ApiCalls | /ApiCalls/GetQAWorkingPaperVoucherChecking | GET | QA browse + engagement grant | Scoped read |
| GetQAWorkingPaperAccountOpening | 469 | ApiCalls | /ApiCalls/GetQAWorkingPaperAccountOpening | GET | QA browse + engagement grant | Scoped read |
| GetQAWorkingPaperFixedAssets | 469 | ApiCalls | /ApiCalls/GetQAWorkingPaperFixedAssets | GET | QA browse + engagement grant | Scoped read |
| GetQAWorkingPaperCashCounter | 469 | ApiCalls | /ApiCalls/GetQAWorkingPaperCashCounter | GET | QA browse + engagement grant | Scoped read |

 The engagement grant means GetQAAuditEngagements. The parent list and detail are the matching sample or exception actions. Checking details require their corresponding list grant. Keep the four checking actions active. The removed All tab no longer calls GetQAAuditObservations or GetQAObservationDetails. Retain both registrations and actions pending database owner approval. Do not grant operational regeneration, editing, settlement, evidence modification, submission or legacy unscoped reads to QA. See [the operational matrix](OPERATIONAL_REVIEW.md) for source page IDs, methods, inputs and required Oracle amendments.

All reads require active authenticated session, entity 113172, cached page and API grants, and valid role/group context. PKG_QA derives role and scope from P_USER_ID/P_SESSION_ID, enforces approved supervisory configuration and jurisdiction under 112243. No client identity arguments are accepted. The app directly checks cached grants to avoid legacy permission-service Super User shortcuts.

For reports, additionally grant GetQAStaffPerformance, GetQAClusterCoverage or GetQAExerciseProgress as needed; selection uses a fixed allowlist. GetQAEligibleStaff is needed for the searchable officer selector. Coverage never filters by officer. Report formats remain html/pdf/excel; Excel is HTML-compatible .xls, not native XLSX. No snapshot consistency is claimed across successive requests.

Retire old data API registrations under /QualityAssurance/ after deploying this application change; those public MVC actions are removed, not redirected. Keep all six MVC page routes and existing FAD/BO 417/418 routes intact. Workspace URLs are generated by Url.Action against ApiCalls. Do not activate missing workflow/source adapters through registrations: they are not implemented endpoints.
