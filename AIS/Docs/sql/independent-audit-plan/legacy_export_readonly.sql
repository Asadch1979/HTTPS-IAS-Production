set sqlblanklines on
-- Optional OFFLINE source-side export. Run separately under a read-only account.
-- Set :cutoff to the reporting date. Confirm regular nature ID before use.
-- Review UNKNOWN rows, equivalent coverage, cancellations and history gaps.
-- No cross-schema link or runtime grant is needed.
with ranked_log as (
 select l.e_id,l.status_id,l.remarks,nvl(l.last_updated_on,l.created_on) event_time,
 row_number() over(partition by l.e_id order by nvl(l.last_updated_on,l.created_on) desc,l.id desc) rn
 from t_au_plan_eng_log l where nvl(l.last_updated_on,l.created_on)<trunc(:cutoff)+1
)
select 'IAS-ENG-'||e.eng_id source_key,e.entity_id,
 case
 when p.nature_id is null or p.nature_id<>1 or p.entity_id<>e.entity_id or p.entity_id is null
   or l.status_id is null or upper(l.remarks) like '%REVERS%' then 'UNKNOWN'
 when l.status_id=14 and upper(trim(l.remarks))='AUDIT CONCLUDED'
   and e.audit_startdate<=e.audit_enddate and e.audit_enddate<trunc(:cutoff)+1
   and e.operation_startdate<=e.operation_enddate and e.operation_enddate<=e.audit_enddate
   then 'COMPLETED'
 when l.status_id in (4,5,6,7,8,11,12,13) then 'ACTIVE'
 when l.status_id in (1,2,3) then 'PLANNED'
 else 'UNKNOWN' end outcome,
 trunc(:cutoff) as_of_date,trunc(e.audit_startdate) audit_start,trunc(e.audit_enddate) audit_end,
 trunc(e.operation_startdate) op_start,trunc(e.operation_enddate) op_end,e.team_name,
 'IAS engagement '||e.eng_id||', status '||nvl(to_char(l.status_id),'unverified')
 ||', log '||to_char(l.event_time,'YYYY-MM-DD HH24:MI:SS') evidence
from t_au_plan_eng e left join ranked_log l on l.e_id=e.eng_id and l.rn=1
left join t_au_plan p on p.id=e.plan_id
where e.created_on<trunc(:cutoff)+1 or e.created_on is null
union all
select 'IAS-PLAN-'||p.id,p.entity_id,'PLANNED',trunc(:cutoff),null,null,null,null,null,
 'Verify tentative plan '||p.id||' existed at cutoff and still requires coverage'
from t_au_plan p where p.status=1 and not exists
 (select 1 from t_au_plan_eng e where e.plan_id=p.id);
