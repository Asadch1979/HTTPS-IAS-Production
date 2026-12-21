set sqlblanklines on
whenever sqlerror exit failure rollback
create or replace package pkg_ap authid definer as
 procedure dashboard(p_pp number,p_login number,p_role number,p_office number,p_year number,
   p_offices out sys_refcursor,p_cycle out sys_refcursor,p_rules out sys_refcursor,
   p_rows out sys_refcursor,p_events out sys_refcursor);
 procedure act(p_pp number,p_login number,p_role number,p_office number,p_year number,
   p_rev number,p_action varchar2,p_id number,p_note varchar2,p_cutoff date,p_basis varchar2,
   p_capacity number,p_type number,p_risk number,p_size number,p_entity number,
   p_gap number,p_days number,p_staff number,p_ok out number);
end pkg_ap;
/
show errors
create or replace package body pkg_ap as
 function duty_for(a number,b number,c number,d number) return varchar2 is
   v varchar2(8);
 begin
   select duty into v from ap_access where pp=a and login_office=b and role_id=c and office=d;
   return v;
 exception when no_data_found then raise_application_error(-20100,'No office assignment');
 end;
 procedure dashboard(p_pp number,p_login number,p_role number,p_office number,p_year number,
   p_offices out sys_refcursor,p_cycle out sys_refcursor,p_rules out sys_refcursor,
   p_rows out sys_refcursor,p_events out sys_refcursor) is
   v_id number; v_phase varchar2(12); v_rev number; v_duty varchar2(8);
 begin
   if p_office>0 then
     v_duty:=duty_for(p_pp,p_login,p_role,p_office);
     select max(cycle_id),max(phase),max(revision) into v_id,v_phase,v_rev
     from ap_cycle where office=p_office and plan_year=p_year;
   end if;
   open p_offices for select office,duty from ap_access where pp=p_pp and login_office=p_login
     and role_id=p_role order by office;
   open p_cycle for select * from ap_cycle where cycle_id=v_id;
   open p_rules for select * from ap_rule where cycle_id=v_id order by rule_id;
   if v_phase in ('SUBMITTED','PUBLISHED') then
     open p_rows for select * from ap_snapshot where cycle_id=v_id
       and submission_rev=case when v_phase='SUBMITTED' then v_rev else v_rev-1 end order by entity_name,entity_id;
   else
     open p_rows for select * from ap_coverage where cycle_id=v_id order by entity_name,entity_id;
   end if;
   open p_events for select revision,action_code,object_id,actor,
     to_char(acted_at,'YYYY-MM-DD HH24:MI TZH:TZM') stamp,note from ap_event
     where cycle_id=v_id order by revision desc;
 end;
 procedure act(p_pp number,p_login number,p_role number,p_office number,p_year number,
   p_rev number,p_action varchar2,p_id number,p_note varchar2,p_cutoff date,p_basis varchar2,
   p_capacity number,p_type number,p_risk number,p_size number,p_entity number,
   p_gap number,p_days number,p_staff number,p_ok out number) is
   v_duty varchar2(8); c ap_cycle%rowtype; r ap_rule%rowtype;
   n number; v_id number:=p_id; v_state varchar2(20); v_auto number;
   v_note varchar2(1000 char):=trim(p_note);
   procedure require_true(test boolean, msg varchar2) is
   begin
     if test is null or not test then raise_application_error(-20101,msg); end if;
   end;
 begin
   p_ok:=0;
   v_duty:=duty_for(p_pp,p_login,p_role,p_office);
   if p_action in ('APPROVE','REFER','DECLINE','RETURN','PUBLISH','REOPEN') then
     require_true(v_duty='CHECKER','Checker required');
   else
     require_true(v_duty='PLANNER','Planner required');
   end if;
   if p_action in ('REOPEN','EXCLUDE','REFER','DECLINE','WITHDRAW','RETURN','PUBLISH','OVERRIDE','RESET','REVISE','CAPACITY') then
     require_true(length(v_note)>=5,'Provide a reason');
   end if;
   if p_action='CREATE' then
     require_true(p_rev=0 and p_cutoff<=trunc(sysdate) and extract(year from p_cutoff)<=p_year,'Check assessment date');
     insert into ap_cycle(office,plan_year,cutoff,basis,capacity,maker)
       values(p_office,p_year,trunc(p_cutoff),p_basis,p_capacity,p_pp) returning cycle_id into v_id;
     select * into c from ap_cycle where cycle_id=v_id;
   else
     select * into c from ap_cycle where office=p_office and plan_year=p_year for update wait 5;
     require_true(c.revision=p_rev and c.phase<>'PUBLISHED','Stale or published plan');
     if p_action in ('RETURN','PUBLISH') then
       require_true(c.phase='SUBMITTED' and c.submitted_by<>p_pp and c.maker<>p_pp,'Independent review required');
       select count(*) into n from ap_event where cycle_id=c.cycle_id and actor=p_pp
         and action_code in ('ADD','DRAFT_GROUPS','EXCLUDE','WITHDRAW','REVISE','SUBMIT_RULE','OVERRIDE','RESET','CAPACITY','SUBMIT_PLAN');
       require_true(n=0,'A contributor cannot publish or return this plan');
       if p_action='PUBLISH' then
         select count(*) into n from (
           select c.revision submission_rev,v.* from ap_coverage v where cycle_id=c.cycle_id
           minus select * from ap_snapshot where cycle_id=c.cycle_id and submission_rev=c.revision
         );
         require_true(n=0,'Assessment changed');
         select count(*) into n from (
           select * from ap_snapshot where cycle_id=c.cycle_id and submission_rev=c.revision
           minus select c.revision submission_rev,v.* from ap_coverage v where cycle_id=c.cycle_id
         );
         require_true(n=0,'Assessment changed');
         insert into ap_publication(cycle_id,submission_rev,approved_by,decision)
           values(c.cycle_id,c.revision,p_pp,v_note);
         c.phase:='PUBLISHED';
       else
         c.phase:='OPEN';
       end if;
     else
       require_true(c.phase='OPEN','Plan is frozen');
       if p_action='CAPACITY' then
         c.capacity:=p_capacity;
       elsif p_action='DRAFT_GROUPS' then
         insert into ap_rule(cycle_id,entity_type,risk_id,size_id,years_gap,audit_days,staff,maker)
         select distinct c.cycle_id,v.entity_type,v.risk_id,v.size_id,p_gap,p_days,p_staff,p_pp
         from ap_coverage v
         where v.cycle_id=c.cycle_id and v.coverage_state='NO_RULE' and v.override_by is null
           and v.risk_id=p_risk and v.entity_type is not null and v.size_id is not null
           and not exists (select 1 from ap_rule x where x.cycle_id=c.cycle_id
             and x.entity_type=v.entity_type and x.size_id=v.size_id and x.risk_id=v.risk_id);
         require_true(sql%rowcount>0,'No new groups to draft');
         insert into ap_rule_history select c.revision+1,x.* from ap_rule x
           where x.cycle_id=c.cycle_id and not exists
             (select 1 from ap_rule_history old_rule where old_rule.rule_id=x.rule_id);
       elsif p_action='REOPEN' then
         update ap_rule set stage='REFERRED',remarks=v_note
           where cycle_id=c.cycle_id and rule_id=p_id and stage='APPROVED' and maker<>p_pp;
         require_true(sql%rowcount=1,'Rule cannot be reopened');
       elsif p_action='ADD' then
         insert into ap_rule(cycle_id,entity_type,risk_id,size_id,entity_id,years_gap,audit_days,staff,maker)
           values(c.cycle_id,p_type,p_risk,p_size,p_entity,p_gap,p_days,p_staff,p_pp)
           returning rule_id into v_id;
       elsif p_action in ('REVISE','SUBMIT_RULE','WITHDRAW','APPROVE','DECLINE','REFER') then
         select * into r from ap_rule where rule_id=p_id and cycle_id=c.cycle_id for update;
         if p_action in ('APPROVE','DECLINE','REFER') then
           require_true(r.stage='SUBMITTED' and r.maker<>p_pp,'Independent decision required');
           select count(*) into n from ap_event where cycle_id=c.cycle_id and object_id=p_id
             and actor=p_pp and action_code in ('ADD','REVISE','SUBMIT_RULE');
           require_true(n=0,'Criterion contributor cannot decide');
           r.stage:=case p_action when 'APPROVE' then 'APPROVED' when 'DECLINE' then 'DECLINED' else 'REFERRED' end;
         else
           require_true(r.stage in ('DRAFT','REFERRED'),'Rule cannot be edited');
           if p_action='WITHDRAW' then
             r.stage:='WITHDRAWN';
           elsif p_action='REVISE' then
             update ap_rule set entity_type=p_type,risk_id=p_risk,size_id=p_size,entity_id=p_entity,
               years_gap=p_gap,audit_days=p_days,staff=p_staff,maker=p_pp where rule_id=p_id;
             r.stage:='DRAFT';
           else
             r.stage:='SUBMITTED';
           end if;
         end if;
         update ap_rule set stage=r.stage,remarks=v_note where rule_id=p_id;
       elsif p_action='EXCLUDE' then
         insert into ap_override(cycle_id,entity_id,pick,original_position,reason,maker)
           select cycle_id,entity_id,0,coverage_state,v_note,p_pp from ap_coverage
           where cycle_id=c.cycle_id and entity_id=p_id and coverage_state='NO_RULE' and override_by is null;
         require_true(sql%rowcount=1,'Only unmatched entities may be excluded');
       elsif p_action in ('RESET','OVERRIDE') then
         delete from ap_override where cycle_id=c.cycle_id and entity_id=p_id;
         if p_action='OVERRIDE' then
           select coverage_state,auto_pick into v_state,v_auto from ap_coverage
             where cycle_id=c.cycle_id and entity_id=p_id;
           require_true(v_state in ('DUE','FIRST','OVERDUE','NOT_DUE'),'Resolve history or conflict first');
           insert into ap_override values(c.cycle_id,p_id,1-v_auto,v_state,v_note,p_pp);
         else
           require_true(sql%rowcount=1,'No selection to reset');
         end if;
       elsif p_action='SUBMIT_PLAN' then
         select count(*) into n from ap_rule a where a.cycle_id=c.cycle_id and a.stage='APPROVED'
           and not exists (select 1 from ap_coverage v where v.cycle_id=c.cycle_id and v.rule_id=a.rule_id);
         require_true(n=0,'Approved criterion without matching entities');
         select count(*) into n from ap_rule where cycle_id=c.cycle_id and stage in ('DRAFT','REFERRED','SUBMITTED');
         require_true(n=0,'Resolve outstanding criteria');
         insert into ap_snapshot select c.revision+1,v.* from ap_coverage v where cycle_id=c.cycle_id;
         select count(*) into n from ap_snapshot where cycle_id=c.cycle_id and submission_rev=c.revision+1
           and blocked=1;
         require_true(n=0,'Resolve coverage exceptions');
         select sum(person_days) into n from ap_snapshot where cycle_id=c.cycle_id and submission_rev=c.revision+1;
         require_true(n>0 and n<=c.capacity,'Empty or over capacity');
         c.phase:='SUBMITTED'; c.submitted_by:=p_pp;
       else
         raise_application_error(-20102,'Unknown action');
       end if;
     end if;
     c.revision:=c.revision+1;
     update ap_cycle set phase=c.phase,revision=c.revision,submitted_by=c.submitted_by,
       capacity=c.capacity where cycle_id=c.cycle_id;
   end if;
   insert into ap_event(cycle_id,revision,actor,action_code,object_id,note)
     values(c.cycle_id,c.revision,p_pp,p_action,v_id,v_note);
   if p_action in ('REOPEN','ADD','REVISE','SUBMIT_RULE','WITHDRAW','APPROVE','DECLINE','REFER') then
     insert into ap_rule_history select c.revision,r1.* from ap_rule r1 where r1.rule_id=v_id;
   end if;
   p_ok:=1;
 end;
end pkg_ap;
/
show errors
declare n number;
begin
 select count(*) into n from user_objects where object_name in ('PKG_AP','AP_COVERAGE','AP_PUBLISHED_PLAN') and status='VALID';
 if n<>4 then raise_application_error(-20199,'Check USER_ERRORS before granting access'); end if;
end;
/
