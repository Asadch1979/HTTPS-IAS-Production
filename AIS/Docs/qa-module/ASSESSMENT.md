# QA module preliminary assessment

Status: preliminary assessment only; implementation has not started.

## Source baseline
Local main and the cached origin/main resolve to 35af7f68ed4dcfb2c209f03245a71ab53d27b9dd. A fresh remote fetch must succeed before this is treated as the current remote baseline. Existing local application, publishing, configuration, generated and untracked changes are outside this assignment and must be preserved.

## Verified reuse candidates
| Area | Repository evidence | Integration requirement |
| --- | --- | --- |
| Pages 417 / 418 | FADController.Draft_report_Checking and Quality_Assurance_checking; corresponding Views/FAD views and wwwroot/js/csp scripts | Preserve page IDs; audit all mutations before reuse; retain BO steps until secure replacement passes validation |
| BO navigation | FieldAuditController routes to the two FAD checking pages | Update only after QA integration |
| Working papers | DBConnection.WorkingPaperV2.GetWorkingPaperWorkspace; PKG_WORKING_PAPER.P_GET_WORKSPACE | Dedicated scope validation; exclude Create, Save and workflow operations |
| Final report | DBConnection.FRPT.GetFieldAuditReportOverview, GetFieldAuditNarrativeSections, GetFieldAuditObservationDetails and snapshot getters | Confirm database authorization; never expose save/finalize operations |
| Risk register | FADController.risk_register; DBConnection.FAD.Risk.GetFadApprovedRegister; PKG_FAD_RISK.P_GET_REGISTER | Register getter has no engagement argument; do not present global register as engagement-specific assessment |
| Permissions | DBConnection.Permission.HasPermissionForView; IPermissionService; PageKeyPermissionFilter; SessionAuthorizationFilter | Combine page/API grants with explicit QA exercise and engagement scope |
| Object scope | Filters/ObjectScopeAuthorizationFilter | Existing generic checks do not establish authorization for newly introduced QA identifiers |

This is not yet the complete controller-to-table mapping. Sampling, exceptions, observation lifecycle, evidence, employee mappings, reporting exports and underlying Oracle contracts require further inspection.

## Proposed architecture constraints
Use QualityAssuranceController, DBConnection.QA and PKG_QA. Separate original source retrieval from QA writes. Authenticate identity using the existing session; accept no client role, entity or actor identity. Apply engagement scope using the engagement auditby_id and children of parent 112243. Do not restrict lifecycle status to 12/13.

Each exercise owns assignment history, six progress records, independent observations and workflow history. Additional response, compliance-decision and supervisory-decision records are needed. Use sequences, foreign keys, version-based optimistic concurrency and transactional history writes. Source references require type-specific engagement ownership validation rather than arbitrary table names or unconstrained IDs.

Supervisor permission must be configured independently of officer role 36. Finalization must reject the maker. Submitted/completed records must reject ordinary edits. Not Applicable requires justification and supervisory verification; a zero applicable denominator yields unavailable progress, not completion. Coverage counts distinct eligible engagements with completed exercises.

## Deployment gates and unresolved dependencies
- Complete fresh remote-main fetch and review changes against the baseline.
- Obtain current production definitions for PKG_HD.P_GET_OBSERVATION_DETAILS_FROM_ID and P_GET_OBSERVATION_DETAILS_FROM_ID_PRE_CON before preparing surgical patches. Preserve entity 113172 LEFT JOIN retrieval and operational branches.
- Verify Oracle version, live engagement/employee keys, role-to-group mapping and page/API registration conventions.
- Identify authorized supervisory roles and approve severity definitions; invent no IDs or grants.
- Confirm source-specific availability, ownership, evidence storage and report export contracts.
- Complete technical mapping before dependent implementation; no production database or application deployment is authorized.

## Phase status
Preliminary assessment: started, incomplete.
Phase 1 architecture/database: proposed constraints only; no deployment scripts yet.
Phases 2–8: not implemented.
No operational routes, permissions, database packages or dashboards have been changed. No runtime tests have been run. No deployment-ready claim is made.

## Retry assessment — 10 December 2026
The second elevated git fetch origin main failed: GitHub HTTPS port 443 could not be reached. Latest remote-main review remains blocked; cached origin/main is not evidence of remote freshness.

Additional verified mapping:
- SamplingController: list_samples, list_reports, loan_documents, loan_transactions, account_document, account_transaction, sample_monitoring. Exclude add_report and mutation endpoints from QA.
- Exceptions: SamplingController.ExceptionMonitoring(engId, report_id), loans_Exception and Account_exception. Source-level ownership validation remains required even when ENG_ID is supplied.
- WorkingPaperController: loan_case_file, voucher_checking, account_opening, fixed_assets and cash_count. WorkingPapersController also exists; map legacy and V2 sources separately.
- FieldAuditController: AR_Dashboard, BO_Dashboard, LoadBackOfficeStep, LoadSamples, LoadException, LoadWPaper, LoadNestedStepView and LoadObservation. The isReadOnly parameter on a rendering action is not proof of server-side write protection. MarkStepCompleted and SubmitJoin must not be exposed through QA.
- FieldAuditReportController and FieldAuditReportPdfController own report presentation and PDF routes. PKG_FRPT getters include P_GET_REPORT_OVERVIEW, P_GET_NARRATIVE_SECTIONS, P_GET_OBSERVATION_DETAILS, P_GET_KPI_SNAPSHOT and P_GET_PDF_STATISTICS.
- DBConnection.HD.cs calls both protected observation procedures. Repository definitions are in AIS/Docs/sql/PKG_HD.sql at approximately lines 2775 and 2832. A search for 113172 in that package produced no match: do not deploy this retained package over the production QA corrections described in the assignment.
- SessionUser distinguishes UserGroupID from UserRoleID and carries PPNumber and UserEntityID. PermissionExtensions resolves the current page through sessionHandler.GetPageId and IPermissionService.HasViewPermission; new routes require registered page resolution rather than an invented constant.

Required external inputs to unblock safe completion: a reachable remote repository (or verified current main snapshot), current DBA-reviewed definitions of the two production observation procedures, and the authorized supervisory role/group configuration. These are not permission requests to deploy. Production deployment remains excluded.
