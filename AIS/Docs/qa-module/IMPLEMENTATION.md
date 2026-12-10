# QA application integration status

Baseline: 982de6bb3d340999d778b5551dd2c116d3f5d639; remote main fetched successfully on 10 December 2026, with no incoming commits. This document supersedes earlier network-blocker statements in ASSESSMENT.md.

Implemented foundation: QualityAssuranceController routes for Dashboard, Assignment, Review, Monitoring, Reports and Compliance; shared Razor workspace and navigation; dependent cluster/period/engagement selection; on-demand original observation list and detail retrieval; exercise, staff, coverage and eligible-staff retrieval. DBConnection.QA binds all nine supplied procedures, uses authenticated user/session arguments and preserves every row in all six detail cursors. All text renders as text, never executable HTML. Stale responses are discarded after selection changes. No write endpoints or operational mutations are exposed.

Access remains denied until page and API registrations are configured. Department and page/API checks are application-side; role/group, supervisory authority and record ownership rely additionally on the supplied package. Draft package deployment is not assumed. Session IDs are never returned or explicitly logged by these additions.

Phase status: Phase 1 initial integration implemented. Phase 2 selection foundation only. Phase 3 selectors and observation reader implemented; five review sources pending. Phase 4 not migrated; existing BO steps and standalone routes retained. Phases 5–6 not implemented. Phase 7 summary readers only. Phase 8 route shells only. This is not the complete requested application.

Known limitations: generic cursor tables rather than final typed view models; no pagination/search, exports, observation editor, evidence interface, contextual exercise selection or full workflow forms. Supervisory screens require page grants and their data calls require package supervisory authorization. No SQL was created, modified or executed. No tests or builds were run, as requested. No application deployment performed.

## Application interface continuation
Added dedicated workflow partial covering assignment/reassignment, contextual QA exercise selection, independent QA finding fields, evidence placeholders, progress/NA justification, initiation/submission, supervisory decisions, ten report selections and compliance response/decision controls. All unavailable transactions are disabled; there are no fake save APIs and no browser persistence.

The dashboard now displays engagement particulars from the supplied cursor. Exercise selection uses QA_ID separately from ENG_ID and filters authorized progress rows to the selected engagement. Observation sub-tabs preserve all lifecycle records; Draft and Quality requests additionally enforce existing page permissions 417 and 418. They display original recommendations rather than editing them. BO migration remains conditional: existing BO entries and standalone FAD routes are deliberately retained until replacement configuration and complete retrieval are available.

Added local search and 25-row rendering pagination, stale response suppression, exercise drill-down into Review, six named review areas and five monitoring tabs. Current package retrieval itself remains unpaged; server pagination requires owner-supplied contract extensions. Staff filtering uses PP number over returned authorized rows and is not applied to cluster coverage.

Added QaInputs models as application input definitions only. They are not bound to enabled mutation routes. No tests/builds, SQL changes or production deployment performed.

Still pending: integration of five original source areas, operational report downloads, actual QA writes/history/evidence, report generation/export, missing KPI/QA finding analysis and compliance retrieval. UI controls for those features are present but unavailable. This implementation must not be represented as a fully operational QA module. Existing shared report pages include operational save/finalize controls and must not be embedded wholesale. Engagement risk assessment exists in DBConnection.FAD.Assessment with context-specific authorization; approval of QA read contracts is required before exposing its data through QA.

## Continuation: typed observation display and endpoint isolation
Added typed presentation contracts, a six-cursor observation mapper, and a dedicated Razor observation detail with the existing ParaDisplayHtml sanitizer. Multiple child records are retained without implying chronological order. Added source-area partials identifying the actual data and drill-down sections required; these remain presentation-only until authorized source contracts are approved.

The common Read method is now NonAction. Public GET routes are Clusters, Periods, Engagements, Staff, Progress, Performance, Coverage, Observations, DraftObservations, QualityObservations, Details, DraftDetails and QualityDetails. Existing per-path API checks now apply separately. Draft/Quality routes fix their own tab and enforce 417/418; client query parameters cannot change these fixed values. Register each route explicitly; old /Read permission no longer exposes all operations. No page IDs were invented. Menu permission filtering and complete page-to-operation registration still require further application work.

Added real At a Glance aggregation from authorized Progress and Coverage cursors. Coverage uses summed distinct-engagement numerators/denominators at cluster-period grain; no average of percentages, no officer filtering of denominators. Exercise metrics exclude cancellation. Severity remains individually unavailable.

Oracle NUMBER values are transported as text, CLOBs are materialized, and BLOBs are rejected from general JSON retrieval. The database command now uses the existing dynamic-SQL guard. No tests or builds were executed.

This continuation remains incomplete: source-area partials are not functional retrieval integrations; distinct draft/quality list layouts, complete typed mappings, report/export implementations, separate cluster responder interface, service adapters for missing workflows, complete contract documentation and navigation authorization remain outstanding. Do not activate as a completed module.

## Final continuation — supported read functionality
Explicit Url.Action-generated URLs now identify all thirteen real read endpoints; JavaScript does not derive routes from NonAction Read. Added separate All/Draft/Quality observation Razor presentations with lifecycle search, draft risk/status summaries and quality review columns, retaining the six-cursor sanitized detail view. Existing BO functionality is unchanged.

Monitoring duplicate buttons removed. The engagement selector is hidden on monitoring/report screens. A searchable employee selector uses the supplied Staff procedure. Progress, Performance and Coverage have explicit column selections; exercise progress indicators and existing exercise drill-downs remain. At a Glance uses aggregate numerators/denominators. Independent QA finding analysis remains dependent on an unsupplied procedure.

Added four authorized reports: Performance, Coverage, Progress, Pending (excludes completed/cancelled; includes overdue days). HTML preview, iText PDF and Excel-compatible HTML .xls export share the same server mapping and filters. Excel output follows the existing IAS HTML export convention; it is not native XLSX. Exports re-query current records; they are not immutable snapshots. Navigation now filters registered menu pages through actual view permission. See PERMISSIONS.md.

No tests/builds were run. No SQL scripts modified or executed. Changes are not production-validated. Remaining application gaps: complete typed selector/monitoring mappings, fully expanded owner-ready contracts for every source/workflow, enhanced diagnostics, complete unsaved-state handling, and actual source/write integrations. These gaps must not be represented as completed.
