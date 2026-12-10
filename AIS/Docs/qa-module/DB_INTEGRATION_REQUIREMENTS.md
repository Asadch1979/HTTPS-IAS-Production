# Pending database integration requirements

All names below are proposals, not existing procedures. No proposed procedure is called by the application. Every procedure requires P_USER_ID NUMBER and P_SESSION_ID VARCHAR2 from server session; these values must never be logged. All mutation contracts must validate active context, page/API authorization, exercise ownership, source engagement ownership, workflow state and optimistic concurrency. No implicit supervisory privilege for role 36.

| Proposed procedure | Inputs beyond identity | Outputs | Dependent function and rules |
|---|---|---|---|
| P_ASSIGN_EXERCISE | P_ENG_ID NUMBER, P_ASSIGNEE_PPNO NUMBER, P_TARGET_DATE DATE, P_REMARKS CLOB, P_REPEAT_REASON CLOB | O_QA_ID NUMBER, O_VERSION NUMBER | Assignment; verify eligible officer, prevent unauthorized duplicate active exercise |
| P_REASSIGN_EXERCISE | P_QA_ID NUMBER, P_VERSION NUMBER, P_ASSIGNEE_PPNO NUMBER, P_REASON CLOB | O_VERSION NUMBER | Supervisor only; preserve history, reject completed exercise |
| P_GET_EXERCISE | P_QA_ID NUMBER | IO_HEADER, IO_STEPS, IO_HISTORY SYS_REFCURSOR | Detail/review; header QA_ID, ENG_ID, STATUS_CODE, VERSION, assigned/raised actors and dates; steps STEP_ID, STEP_NAME, STATUS_CODE, reviewer, remarks, dates, NA_REASON, NA_APPROVED_BY; history actor, action, date, remarks |
| P_TRANSITION_EXERCISE | P_QA_ID NUMBER, P_VERSION NUMBER, P_ACTION VARCHAR2, P_REMARKS CLOB | O_VERSION NUMBER | Initiate/submit/refer/finalize/cancel; atomic history; reject self-finalization; lock submitted/completed edits |
| P_SAVE_REVIEW_STEP | P_QA_ID NUMBER, P_STEP_ID NUMBER, P_VERSION NUMBER, P_STATUS_CODE VARCHAR2, P_REMARKS CLOB, P_NA_REASON CLOB | O_VERSION NUMBER | Step progress; N/A reason and independent approval required |
| P_GET_QA_MASTERS | none | IO_CATEGORIES, IO_SEVERITIES SYS_REFCURSOR | ID, CODE, NAME, IS_ACTIVE; approved masters only |
| P_SAVE_QA_OBSERVATION | P_QA_ID NUMBER, P_QA_OBS_ID NUMBER nullable, P_VERSION NUMBER, P_STEP_ID NUMBER, P_SOURCE_TYPE VARCHAR2, P_SOURCE_ID VARCHAR2, P_CATEGORY_ID NUMBER, P_TITLE VARCHAR2, P_DETAILS CLOB, P_CRITERIA CLOB, P_IMPACT CLOB, P_RECOMMENDATION CLOB, P_SEVERITY_ID NUMBER | O_QA_OBS_ID NUMBER, O_VERSION NUMBER | Independent finding editor; validate source belongs to exercise engagement; actor derived server-side |
| P_GET_QA_OBSERVATIONS | P_QA_ID NUMBER nullable, cluster/period/officer/category/severity/status filters, P_OFFSET NUMBER, P_LIMIT NUMBER | IO_CURSOR SYS_REFCURSOR, O_TOTAL NUMBER | Finding list/analysis; QA_OBS_ID, QA_ID, ENG_ID, source, category, severity, title, actor, status, version |
| P_ADD_QA_EVIDENCE | P_QA_OBS_ID NUMBER, P_VERSION NUMBER, P_FILENAME VARCHAR2, P_MEDIA_TYPE VARCHAR2, P_CONTENT BLOB | O_EVIDENCE_ID NUMBER, O_VERSION NUMBER | Evidence upload; size/type/scanning rules and authorized download contract required |
| P_GET_QA_COMPLIANCE | P_QA_OBS_ID NUMBER, P_OFFSET NUMBER, P_LIMIT NUMBER | IO_CURSOR SYS_REFCURSOR, O_TOTAL NUMBER | Response/history/evidence identifiers, dates, due date, aging and decision actors |
| P_SAVE_QA_COMPLIANCE | P_QA_OBS_ID NUMBER, P_VERSION NUMBER, P_ACTION VARCHAR2, P_RESPONSE CLOB | O_VERSION NUMBER | Communicate/respond/accept/reject/settle; finalized findings only; cluster responder scope and independent verifier |
| P_GET_QA_REPORT | P_REPORT_CODE VARCHAR2, approved filters, P_OFFSET NUMBER, P_LIMIT NUMBER | IO_CURSOR SYS_REFCURSOR, O_TOTAL NUMBER | Ten requested reports; exact per-report columns still require owner agreement |

Additional read contracts needed for sampling, exceptions, legacy/V2 working papers, engagement risk assessment and final report: authenticated identity, P_ENG_ID NUMBER, optional typed source ID, P_OFFSET NUMBER and P_LIMIT NUMBER; IO_CURSOR and O_TOTAL. Source-specific schemas must expose existing examination results, evidence references and source IDs. Do not use a global risk register as engagement assessment. Add scoped report-PDF and evidence download authorization contracts.

Extend supplied selector output with audit nature/team lead if available. Add step history, QA finding analysis, severity KPIs, recurring deficiencies and historical reviewer attribution; missing figures must remain unavailable. Supplied reads lack pagination, officer filters and stable child-record ordering; owner must define these before large-scale use. Define report reconciliation output and export snapshot consistency.

Permission configuration: allocate new page IDs for six /QualityAssurance screen routes; resolve real role/group mappings. Register GET /QualityAssurance/Read with existing API permission framework and explicit page association. Supervisor-only pages: Assignment, Review, Monitoring; Reports by approved role. Compliance responder access requires a separate authorized contract because supplied package requires QA entity. Preserve 417/418; future read-only tabs must check their respective page grants. Do not remove BO navigation until replacement and registrations are available. No SQL registration scripts are supplied.

## Application registration and activation notes
The Read endpoint uses operation plus optional observationTab (All, Draft, Quality). Draft requires page 417, Quality requires page 418 in addition to the QA page and API grant. No page ID is allocated by application code. The existing FAD paths remain registered and operational until a separately approved cutover. All new routes must fail closed when unregistered; do not exempt them in PageIdPathHelper. API requests supply X-Requested-With and Accept application/json to use existing AJAX page-resolution behavior. Verify configured route/page associations before activation.

No source write endpoint is reachable from the QA workspace. Operational mutation APIs still need an explicit role/entity authorization audit before enabling any broader operational API grants; this implementation does not grant such permissions.

Read contract additions must include:
- Sampling: sample ID/type, population/coverage measures, examined state, examiner/remarks, unexamined reason, transaction/document references, linked OBS_ID; distinct paged detail cursors for documents and transactions.
- Exceptions: exception/report ID, loan/account reference, exposure, examination/disposal state, remarks, linked OBS_ID; scoped transaction details.
- Working papers: ID, legacy/V2 discriminator, paper type, examination items/results, remarks, conclusions and evidence IDs; source-specific detail authorization.
- Risk assessment: engagement and assessment IDs, category/risk/control, assessment result, coverage and linked OBS_ID. Never substitute global taxonomy for engagement evidence.
- Final report: section code/title/text, snapshot rows, annexure IDs, final para and source OBS_ID reconciliation, immutable report/version ID for authorized PDF download. No generate/finalize/issue side effects.

Each requires trusted identity and session, ENG_ID, optional source ID, offset/limit, total count and explicit nullable values. Owner approval of exact names/types and column ordering is required before adapters are enabled. Preserve multiple child records and stable source keys.

## Endpoint registration revision
Replace the shared GET /QualityAssurance/Read grant with individual GET paths:
Clusters, Periods, Engagements (QA browsing); Staff (supervisory assignment/monitoring); Progress (assigned officer or supervisor, enforced in package); Performance and Coverage (monitoring supervisor); Observations and Details (QA browsing); DraftObservations and DraftDetails (page 417); QualityObservations and QualityDetails (page 418). All names are under /QualityAssurance/. Each requires an explicit API path grant and configured current-page association. The common Read implementation is not an MVC action. Draft/Quality actions use server-fixed tab values. Do not grant all paths to role 36 by default.

Observed reusable sources: DBConnection.SM.GetListOfSamples, GetLoanSamples, GetLoanExceptions, GetLoanSamplesDocuments, GetLoanSamplesDocumentData, GetLoanSamplesTransactions, GetExceptionReportData and GetExceptionMonitorDetails. Their operational authorization has not yet been established as suitable for centralized QA. DBConnection.FAD.Assessment.RiskAssessmentRead calls PKG_FAD_RISK_ASSESS.P_READ with p_eng, p_id and p_version plus user, role, entity and group context; access is associated with T_FAD_RISK_ACCESS. A dedicated approved QA contract is required before exposing broader jurisdiction. No operational privilege expansion was made.
