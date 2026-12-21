-- SQL*Plus, disposable empty Oracle schema ONLY. Run from this directory.
-- No grants or synonyms pointing to the real entity master.
whenever sqlerror exit failure rollback
set serveroutput on
create table t_auditee_entities(entity_id number primary key,name varchar2(80),type_id number,
 risk_id number,size_id number,auditby_id number,auditable char(1));
@@../../AIS/Docs/sql/independent-audit-plan/01_schema.sql
@@../../AIS/Docs/sql/independent-audit-plan/02_coverage.sql
@@../../AIS/Docs/sql/independent-audit-plan/03_package.sql
insert into t_auditee_entities values(20,'Test',6,2,3,10,'Y');
insert into ap_access values(1,10,5,10,'PLANNER');
insert into ap_access values(2,99,3,10,'CHECKER');
insert into ap_history values('example',20,'COMPLETED',date '2020-12-31',
 date '2019-03-01',date '2019-03-10',date '2018-01-01',date '2019-02-28','A','Verified');
declare
 id1 number; id2 number; n number;
 procedure run_action(actor number,rev number,op varchar2,target number default null) is
   ok number;
 begin
   pkg_ap.act(actor,case actor when 1 then 10 else 99 end,case actor when 1 then 5 else 3 end,
     10,2021,rev,op,target,'Smoke test',date '2020-12-31','MONTH',100,6,2,3,null,2,7,3,ok);
   if nvl(ok,0)<>1 then raise_application_error(-20200,'Unconfirmed'); end if;
 end;
 procedure must_fail(actor number,rev number,op varchar2,target number default null) is
 begin
   savepoint rejected;
   run_action(actor,rev,op,target);
   raise_application_error(-20201,'Unexpected acceptance of '||op);
 exception when others then
   rollback to rejected;
   if sqlcode<>-20101 then raise; end if;
 end;
begin
 run_action(1,0,'CREATE');
 run_action(1,1,'DRAFT_GROUPS');
 select rule_id into id1 from ap_rule;
 run_action(1,2,'SUBMIT_RULE',id1);
 must_fail(1,3,'APPROVE',id1);
 run_action(2,3,'REFER',id1);
 run_action(1,4,'WITHDRAW',id1);
 run_action(1,5,'ADD');
 select max(rule_id) into id2 from ap_rule;
 run_action(1,6,'SUBMIT_RULE',id2);
 run_action(2,7,'APPROVE',id2);
 must_fail(1,7,'SUBMIT_PLAN');
 run_action(1,8,'SUBMIT_PLAN');
 update t_auditee_entities set risk_id=3;
 must_fail(2,9,'PUBLISH');
 update t_auditee_entities set risk_id=2;
 run_action(2,9,'PUBLISH');
 must_fail(2,10,'PUBLISH');
 select count(*) into n from ap_published_plan where entity_id=20 and person_days=21;
 if n<>1 then raise_application_error(-20202,'Wrong coverage'); end if;
 dbms_output.put_line('PASS: workflow and stale data checks');
end;
/
rollback;
