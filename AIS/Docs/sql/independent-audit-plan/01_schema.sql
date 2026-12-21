set sqlblanklines on
-- Oracle 19c. Install in a dedicated planning owner, with direct SELECT
-- on the approved entity projection T_AUDITEE_ENTITIES (local synonym).
whenever sqlerror exit failure rollback
create table ap_access (
  pp number not null, login_office number not null, role_id number not null,
  office number not null, duty varchar2(8) not null check(duty in ('PLANNER','CHECKER')),
  primary key(pp,login_office,role_id,office)
);
create table ap_cycle (
  cycle_id number generated always as identity primary key,
  office number not null, plan_year number(4) not null check(plan_year between 2000 and 2199),
  cutoff date not null, basis varchar2(10) not null check(basis in ('YEAR','MONTH')),
  capacity number(9) not null check(capacity>=0),
  phase varchar2(12) default 'OPEN' not null check(phase in ('OPEN','SUBMITTED','PUBLISHED')),
  revision number default 1 not null, maker number not null, submitted_by number,
  unique(office,plan_year)
);
create table ap_rule (
  rule_id number generated always as identity primary key,
  cycle_id number not null references ap_cycle, entity_type number not null,
  risk_id number not null, size_id number not null, entity_id number,
  years_gap number(1) not null check(years_gap between 1 and 3),
  audit_days number(3) not null check(audit_days>0),
  staff number(3) not null check(staff>0),
  stage varchar2(12) default 'DRAFT' not null
    check(stage in ('DRAFT','SUBMITTED','REFERRED','APPROVED','DECLINED','WITHDRAWN')),
  maker number not null, remarks varchar2(1000 char)
);
create index ap_rule_cycle on ap_rule(cycle_id,stage,entity_type,risk_id,size_id);
-- Only verified regular completions count. An unresolved record blocks automatic selection.
create table ap_history (
  source_key varchar2(80) not null, entity_id number not null,
  outcome varchar2(12) not null check(outcome in
    ('COMPLETED','ACTIVE','PLANNED','UNKNOWN','EXCLUDED','NEVER')),
  as_of_date date not null, audit_start date, audit_end date,
  op_start date, op_end date, team_name varchar2(500 char),
  evidence varchar2(1000 char) not null, primary key(as_of_date,source_key),
  check(outcome <> 'COMPLETED' or (audit_start is not null and audit_end is not null
    and op_start is not null and op_end is not null and audit_start<=audit_end
    and audit_end<=as_of_date and op_start<=op_end and op_end<=audit_end))
);
create index ap_hist_entity on ap_history(entity_id,as_of_date,outcome);
create table ap_override (
  cycle_id number references ap_cycle, entity_id number, pick number(1) not null check(pick in (0,1)),
  original_position varchar2(20) not null, reason varchar2(1000 char) not null, maker number not null,
  primary key(cycle_id,entity_id)
);
create table ap_event (
  event_id number generated always as identity primary key, cycle_id number not null references ap_cycle,
  revision number not null, actor number not null, acted_at timestamp with time zone default systimestamp,
  action_code varchar2(24) not null, object_id number, note varchar2(1000 char),
  unique(cycle_id,revision)
);
create table ap_rule_history as select cast(null as number) revision,r.* from ap_rule r where 1=0;
alter table ap_rule_history add primary key(cycle_id,revision,rule_id);
-- DBA-only landing table for reviewed source exports, never exposed to the web account.
create table ap_history_stage as select * from ap_history where 1=0;
