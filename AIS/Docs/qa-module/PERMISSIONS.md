# QA API registration — architectural alignment

Dashboard page **469**, path `QualityAssurance/Dashboard`, is allocated and must remain unchanged. IDs 417/418 are retained. No additional page IDs have been allocated. Other six-screen menu registrations (Assignment, Review, Monitoring, Reports, Compliance) must use owner-approved existing/new IDs; their MVC actions enforce the resolved page grant. Do not infer GROUP_ID from ROLE_ID.

All API rows below have CONTROLLER_NAME `ApiCalls`, HTTP_METHOD as shown, API_PATH `/ApiCalls/` followed by ACTION_NAME. Register each separately in the existing API master/role mapping framework. Prefix deployment virtual directory through IAS routing, not stored hardcoded URLs. PAGE_ID is the API's primary association; 469 is also required for 417/418 actions. Required role is 36 OR a role/group explicitly configured in the QA supervisor matrix; staff/performance/coverage additionally require supervisor authorization in PKG_QA. No Super User bypass.

| ACTION_NAME | PAGE_ID | CONTROLLER_NAME | API_PATH | HTTP_METHOD | Role/group grant | Supervisory requirement |
|---|---|---|---|---|---|---|
| GetQAAuditClusters | 469 | ApiCalls | /ApiCalls/GetQAAuditClusters | GET | QA browse | No |
| GetQAAuditPeriods | 469 | ApiCalls | /ApiCalls/GetQAAuditPeriods | GET | QA browse | No |
| GetQAAuditEngagements | 469 | ApiCalls | /ApiCalls/GetQAAuditEngagements | GET | QA browse | No |
| GetQAEligibleStaff | 469 | ApiCalls | /ApiCalls/GetQAEligibleStaff | GET | Assignment/report/monitor supervisor groups only | Yes, package enforced |
| GetQAExerciseProgress | 469 | ApiCalls | /ApiCalls/GetQAExerciseProgress | GET | QA officer assigned exercises or supervisor | Package restricts officers to current assignments |
| GetQAStaffPerformance | 469 | ApiCalls | /ApiCalls/GetQAStaffPerformance | GET | Monitoring/report supervisor groups only | Yes, package enforced |
| GetQAClusterCoverage | 469 | ApiCalls | /ApiCalls/GetQAClusterCoverage | GET | Monitoring/report supervisor groups only | Yes, package enforced |
| GetQAAuditObservations | 469 | ApiCalls | /ApiCalls/GetQAAuditObservations | GET | Legacy All list, pending owner decision | No |
| GetQAObservationDetails | 469 | ApiCalls | /ApiCalls/GetQAObservationDetails | GET | Legacy All detail, pending owner decision | No |
| GetQADraftObservations | 417 | ApiCalls | /ApiCalls/GetQADraftObservations | GET | QA browse + 417 + 469 | No implicit supervisor grant |
| GetQADraftObservationDetails | 417 | ApiCalls | /ApiCalls/GetQADraftObservationDetails | GET | QA browse + 417 + 469 | No implicit supervisor grant |
| GetQAQualityObservations | 418 | ApiCalls | /ApiCalls/GetQAQualityObservations | GET | QA browse + 418 + 469 | No implicit supervisor grant |
| GetQAQualityObservationDetails | 418 | ApiCalls | /ApiCalls/GetQAQualityObservationDetails | GET | QA browse + 418 + 469 | No implicit supervisor grant |
| GetQAReport | 469 | ApiCalls | /ApiCalls/GetQAReport | GET | Approved reporting groups plus selected underlying API grant | Performance/Coverage require supervisor; Progress/Pending use exercise scope |
| GetQASamples | 469 | ApiCalls | /ApiCalls/GetQASamples | GET | QA browse + engagement grant | No implicit supervisor grant |
| GetQAExceptions | 469 | ApiCalls | /ApiCalls/GetQAExceptions | GET | QA browse + engagement grant | No implicit supervisor grant |
| GetQASampleDetails | 469 | ApiCalls | /ApiCalls/GetQASampleDetails | GET | Sample list + engagement grant | No implicit supervisor grant |
| GetQAExceptionDetails | 469 | ApiCalls | /ApiCalls/GetQAExceptionDetails | GET | Exception list + engagement grant | No implicit supervisor grant |
| GetQARecordTransactions | 469 | ApiCalls | /ApiCalls/GetQARecordTransactions | POST | Parent list + detail + engagement grant | No implicit supervisor grant |
| GetQARecordDocuments | 469 | ApiCalls | /ApiCalls/GetQARecordDocuments | POST | Parent list + detail + engagement grant | No implicit supervisor grant |
| GetQARecordDocument | 469 | ApiCalls | /ApiCalls/GetQARecordDocument | POST | Documents + parent list + detail + engagement grant | No implicit supervisor grant |
| GetQADraftEvidence | 417 | ApiCalls | /ApiCalls/GetQADraftEvidence | GET | 469 + 417 + Draft list and detail | No implicit supervisor grant |
| GetQAQualityEvidence | 418 | ApiCalls | /ApiCalls/GetQAQualityEvidence | GET | 469 + 418 + Quality list and detail | No implicit supervisor grant |

The last nine rows are new. The engagement grant means GetQAAuditEngagements. The parent list and detail are the matching sample or exception actions. Checking details require their corresponding list grant. Keep the four checking actions active. The removed All tab no longer calls GetQAAuditObservations or GetQAObservationDetails. Retain both registrations and actions pending database owner approval. Do not grant operational regeneration, editing, settlement, evidence modification, submission or legacy unscoped reads to QA. See [the operational matrix](OPERATIONAL_REVIEW.md) for source page IDs, methods, inputs and required Oracle amendments.

All reads require active authenticated session, entity 113172, cached page and API grants, and valid role/group context. PKG_QA derives role and scope from P_USER_ID/P_SESSION_ID, enforces approved supervisory configuration and jurisdiction under 112243. No client identity arguments are accepted. The app directly checks cached grants to avoid legacy permission-service Super User shortcuts.

For reports, additionally grant GetQAStaffPerformance, GetQAClusterCoverage or GetQAExerciseProgress as needed; selection uses a fixed allowlist. GetQAEligibleStaff is needed for the searchable officer selector. Coverage never filters by officer. Report formats remain html/pdf/excel; Excel is HTML-compatible .xls, not native XLSX. No snapshot consistency is claimed across successive requests.

Retire old data API registrations under /QualityAssurance/ after deploying this application change; those public MVC actions are removed, not redirected. Keep all six MVC page routes and existing FAD/BO 417/418 routes intact. Workspace URLs are generated by Url.Action against ApiCalls. Do not activate missing workflow/source adapters through registrations: they are not implemented endpoints.
