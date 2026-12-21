-- Each loader session supplies :cutoff and :expected_rows after reconciling the file.
-- No automatic corrections, overwrites or mixing of extracts.
whenever sqlerror exit failure rollback
declare
 n number;
begin
 lock table ap_history_stage in exclusive mode nowait;
 lock table ap_history in exclusive mode nowait;
 select count(*) into n from ap_history where as_of_date=trunc(:cutoff);
 if n>0 then raise_application_error(-20110,'Cutoff already loaded'); end if;
 select count(*) into n from ap_history_stage;
 if :expected_rows is null or n=0 or n<>:expected_rows then
   raise_application_error(-20111,'Check source count');
 end if;
 insert into ap_history select s.* from ap_history_stage s where as_of_date=trunc(:cutoff)
 and exists (select 1 from t_auditee_entities e where e.entity_id=s.entity_id);
 if sql%rowcount<>n then raise_application_error(-20112,'Invalid date or unmapped entity'); end if;
 delete from ap_history_stage;
 commit;
end;
/
