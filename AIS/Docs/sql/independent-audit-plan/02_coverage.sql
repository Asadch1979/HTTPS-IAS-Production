set sqlblanklines on
whenever sqlerror exit failure rollback
create or replace view ap_coverage as
with universe as (
 select c.cycle_id,c.plan_year,c.cutoff,c.basis,e.entity_id,e.name entity_name,
        e.type_id entity_type,e.risk_id,e.size_id
 from ap_cycle c join t_auditee_entities e on e.auditby_id=c.office
 where e.auditable='Y'
), matches as (
 select u.cycle_id,u.entity_id,count(r.rule_id) match_count,min(r.rule_id) rule_id
 from universe u left join ap_rule r on r.cycle_id=u.cycle_id and r.stage='APPROVED'
  and r.entity_type=u.entity_type and r.risk_id=u.risk_id and r.size_id=u.size_id
  and (r.entity_id is null or r.entity_id=u.entity_id)
 group by u.cycle_id,u.entity_id
), history_flags as (
 select u.cycle_id,u.entity_id,
 max(case when h.outcome='UNKNOWN' then 1 else 0 end) unresolved,
 max(case when h.outcome='ACTIVE' then 1 else 0 end) ongoing,
 max(case when h.outcome='PLANNED' then 1 else 0 end) planned,
 max(case when h.outcome='NEVER' then 1 else 0 end) first_visit
 from universe u left join ap_history h on h.entity_id=u.entity_id and h.as_of_date=u.cutoff
 group by u.cycle_id,u.entity_id
), ranked as (
 select u.cycle_id,h.*,
 row_number() over(partition by u.cycle_id,h.entity_id order by h.audit_end desc,h.source_key desc) rn,
 max(h.op_end) over(partition by u.cycle_id,h.entity_id) latest_op,
 count(*) over(partition by u.cycle_id,h.entity_id,h.audit_end) ties
 from universe u join ap_history h on h.entity_id=u.entity_id and h.as_of_date=u.cutoff
 where h.outcome='COMPLETED'
), facts as (
 select u.*,m.match_count,r.rule_id,r.years_gap,r.audit_days,r.staff,
 h.source_key,h.audit_start,h.audit_end,h.op_start,h.op_end,h.team_name,
 f.unresolved,f.ongoing,f.planned,f.first_visit,h.latest_op,h.ties,
 case when u.basis='YEAR' then add_months(trunc(h.audit_end,'YYYY'),12*r.years_gap)
      else add_months(h.audit_end,12*r.years_gap) end due_date
 from universe u join matches m on m.cycle_id=u.cycle_id and m.entity_id=u.entity_id
 join history_flags f on f.cycle_id=u.cycle_id and f.entity_id=u.entity_id
 left join ap_rule r on r.rule_id=m.rule_id and m.match_count=1
 left join ranked h on h.cycle_id=u.cycle_id and h.entity_id=u.entity_id and h.rn=1
), classified as (
 select f.*,
 case when match_count=0 then 'NO_RULE'
      when match_count>1 then 'CONFLICT'
      when unresolved=1 or ties>1 or latest_op>op_end or (first_visit=1 and audit_end is not null) then 'VERIFY'
      when ongoing=1 then 'IN_PROGRESS'
      when planned=1 then 'PLANNED'
      when first_visit=1 then 'FIRST'
      when audit_end is null then 'VERIFY'
      when extract(year from due_date)<plan_year then 'OVERDUE'
      when extract(year from due_date)=plan_year then 'DUE'
      else 'NOT_DUE' end coverage_state
 from facts f
), proposed as (
 select c.*,case when coverage_state in ('DUE','OVERDUE','FIRST') then 1 else 0 end auto_pick
 from classified c
)
select p.cycle_id,p.entity_id,p.entity_name,p.entity_type,p.risk_id,p.size_id,p.rule_id,
 p.years_gap,p.audit_days,p.staff,p.source_key,p.audit_start,p.audit_end,p.op_start,p.op_end,
 p.team_name,p.due_date,p.coverage_state,p.auto_pick,
 coalesce(o.pick,p.auto_pick) final_pick,o.reason,o.maker override_by,
 case when p.coverage_state in ('VERIFY','CONFLICT') or (p.coverage_state='NO_RULE' and o.entity_id is null) or
    (o.entity_id is not null and o.original_position<>p.coverage_state) then 1 else 0 end blocked,
 coalesce(o.pick,p.auto_pick)*coalesce(p.audit_days*p.staff,0) person_days
from proposed p left join ap_override o on o.cycle_id=p.cycle_id and o.entity_id=p.entity_id;

-- Freeze every assessed entity, including exclusions, on each submission.
create table ap_snapshot as select cast(null as number) submission_rev,v.* from ap_coverage v where 1=0;
alter table ap_snapshot add primary key(cycle_id,submission_rev,entity_id);
create table ap_publication (
 cycle_id number primary key references ap_cycle, submission_rev number not null,
 approved_by number not null, approved_at timestamp with time zone default systimestamp,
 decision varchar2(1000 char) not null
);
create or replace view ap_published_plan as
 select s.*,p.approved_by,p.approved_at from ap_publication p
 join ap_snapshot s on s.cycle_id=p.cycle_id and s.submission_rev=p.submission_rev
 where s.final_pick=1;
