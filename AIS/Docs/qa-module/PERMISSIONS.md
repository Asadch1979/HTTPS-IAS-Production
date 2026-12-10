# QA permission matrix

No new page IDs are allocated here. Resolve IDs from approved database menu registrations and real role/group mappings. Every API requires an authenticated active QA entity context, page association and its own method/path grant. Package checks remain mandatory.

| Page | Page ID | Page path | API paths (under /QualityAssurance/) | Method | Permission / eligible role | Supervisor |
|---|---|---|---|---|---|---|
| Dashboard | Owner allocation | /QualityAssurance/Dashboard | Clusters, Periods, Engagements, Observations, Details, Progress | GET | QA browsing; role 36 or approved supervisor; progress limited to assignee by package | No |
| Draft checking | 417 | Existing /FAD/Draft_report_Checking retained | DraftObservations, DraftDetails | GET | QA browsing plus page 417 and specific API grants | As configured |
| Quality checking | 418 | Existing /FAD/Quality_Assurance_checking retained | QualityObservations, QualityDetails | GET | QA browsing plus page 418 and specific API grants | As configured |
| Assignment | Owner allocation | /QualityAssurance/Assignment | Clusters, Periods, Engagements, Staff, Progress | GET | Approved assignment supervisor role/group | Yes; Staff package enforced |
| Review | Owner allocation | /QualityAssurance/Review | Clusters, Periods, Engagements, Progress, observation APIs as separately granted | GET | Approved review supervisor role/group | Yes |
| Monitoring | Owner allocation | /QualityAssurance/Monitoring | Clusters, Periods, Staff, Progress, Performance, Coverage | GET | Approved monitoring supervisor role/group | Yes; Staff/Performance/Coverage package enforced |
| Reports | Owner allocation | /QualityAssurance/Reports | Clusters, Periods, Report plus underlying Progress/Performance/Coverage grants | GET | Approved reporting scope; Report checks underlying API permission | Required by underlying procedure |
| Compliance | Owner allocation | /QualityAssurance/Compliance | No enabled write APIs | GET page | Approved QA compliance role/group | Decisions pending contract |

Navigation is generated from actual menu registrations that also pass HasViewPermission. Unknown registrations produce no navigation links. Do not give ordinary officers supervisory page registrations. Read is NonAction and must not be registered. Report formats are html/pdf/excel; exports re-read authorized data with identical filters, so later database changes can alter results between viewing and downloading. Atomic snapshot export requires an additional database snapshot contract.

Page 417/418 QA presentation is implemented with fixed server tab selection, dedicated views and sanitized detail sections. Cutover has not been activated: BO entries and FAD standalone routes remain intact. Database owner must approve page-path/API associations before activating replacement navigation. Missing list title, evidence, responsible-official and pre-concluding status columns remain explicit contract gaps.

Final corrections: Reports uses GET Staff for searchable officer selection; grant only to approved reporting supervisors since the supplied procedure requires that authority. Report requires its own API grant plus underlying read permission. Coverage never applies officer filtering. All paths are explicitly generated; no public common read endpoint exists. Proposed APIs in DB_INTEGRATION_REQUIREMENTS.md remain handoff names, not activated routes/grants. Existing global error monitoring handles safe QA database failures. Page 417/418 registrations and BO cutover remain unchanged.
