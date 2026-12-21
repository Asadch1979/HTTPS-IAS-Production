-- IAS annual audit planning | source diagnostic | Oracle 19c | one read-only SELECT.
-- Run on legacy IAS with SELECT rights, not the independent AP runtime login.
-- Export ALL rows including headings as CSV. No names, PP numbers or log text.
-- Change the three inputs here if needed. Nature 1 and status 14 are hypotheses.
-- SYSDATE is the database clock. The cutoff is inclusive through the time of execution.
-- Each section has its own grain. Do not sum across sections.
WITH cfg AS (
 SELECT SYSDATE cutoff, 2027 plan_year, 1 regular_nature FROM dual
), latest AS (
 SELECT l.e_id,l.status_id,l.remarks,
        ROW_NUMBER() OVER(PARTITION BY l.e_id ORDER BY NVL(l.last_updated_on,l.created_on) DESC,l.id DESC) rn
 FROM t_au_plan_eng_log l CROSS JOIN cfg c
 WHERE NVL(l.last_updated_on,l.created_on)<=c.cutoff
), base AS (
 SELECT e.eng_id,e.entity_id,e.period_id,e.status master_state,l.status_id log_state,
        p.nature_id,e.audit_startdate,e.audit_enddate,e.operation_startdate os,e.operation_enddate oe,
        e.team_id,e.team_name,c.cutoff,
        CASE WHEN a.entity_id IS NULL THEN 'UNMAPPED_ENTITY'
             WHEN p.id IS NULL THEN 'MISSING_PLAN'
             WHEN p.entity_id IS NULL OR p.entity_id<>e.entity_id THEN 'ENTITY_MISMATCH'
             WHEN p.nature_id IS NULL THEN 'MISSING_NATURE'
             WHEN p.nature_id<>c.regular_nature THEN 'OTHER_NATURE_REVIEW'
             WHEN l.status_id IS NULL THEN 'NO_DATED_LOG'
             WHEN UPPER(l.remarks) LIKE '%REVERS%' THEN 'REVERSAL'
             WHEN e.status IS NULL OR e.status<>l.status_id THEN 'STATUS_MISMATCH'
             WHEN l.status_id IN (1,2,3) THEN 'PLANNED'
             WHEN l.status_id IN (4,5,6,7,8,11,12,13) THEN 'ACTIVE'
             WHEN l.status_id<>14 THEN 'OTHER_STATUS'
             WHEN NVL(UPPER(TRIM(l.remarks)),'?')<>'AUDIT CONCLUDED' THEN 'NO_CONCLUSION_EVIDENCE'
             WHEN e.audit_startdate IS NULL OR e.audit_enddate IS NULL OR e.audit_startdate>e.audit_enddate
                  OR e.audit_enddate>c.cutoff THEN 'CHECK_AUDIT_DATES'
             WHEN e.operation_startdate IS NULL OR e.operation_enddate IS NULL
                  OR e.operation_startdate>e.operation_enddate OR e.operation_enddate>e.audit_enddate THEN 'CHECK_OPERATION_DATES'
             ELSE 'COMPLETED' END outcome
 FROM t_au_plan_eng e CROSS JOIN cfg c
 LEFT JOIN t_au_plan p ON p.id=e.plan_id
 LEFT JOIN t_auditee_entities a ON a.entity_id=e.entity_id
 LEFT JOIN latest l ON l.e_id=e.eng_id AND l.rn=1
 WHERE e.created_on<=c.cutoff OR e.created_on IS NULL
), completed AS (
 SELECT b.*, MAX(TRUNC(oe)) OVER(PARTITION BY entity_id ORDER BY TRUNC(os),TRUNC(oe),eng_id
       ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) prev_end,
       COUNT(*) OVER(PARTITION BY entity_id,TRUNC(audit_enddate)) same_day
 FROM base b WHERE outcome='COMPLETED'
), hist AS (
 SELECT entity_id,MAX(CASE WHEN outcome='COMPLETED' THEN audit_enddate END) last_end,
 MAX(CASE WHEN outcome='ACTIVE' THEN 1 ELSE 0 END) active_flag,
 MAX(CASE WHEN outcome='PLANNED' THEN 1 ELSE 0 END) planned_flag,
 MAX(CASE WHEN outcome NOT IN ('COMPLETED','PLANNED','ACTIVE') THEN 1 ELSE 0 END) review_flag
 FROM base GROUP BY entity_id
), pending AS (
 SELECT DISTINCT p.entity_id FROM t_au_plan p
 WHERE p.status=1 AND NOT EXISTS (SELECT 1 FROM t_au_plan_eng e WHERE e.plan_id=p.id)
), gaps AS (
 SELECT DISTINCT entity_id FROM completed WHERE same_day>1 OR TRUNC(os)<>prev_end+1
), universe AS (
 SELECT a.auditby_id,a.type_id,a.entity_id,h.last_end,
 CASE WHEN a.auditby_id IS NULL OR a.type_id IS NULL OR a.risk_id IS NULL OR a.size_id IS NULL THEN 'MISSING_CLASSIFICATION'
      WHEN h.review_flag=1 OR g.entity_id IS NOT NULL THEN 'REVIEW_HISTORY'
      WHEN h.active_flag=1 THEN 'ACTIVE'
      WHEN h.planned_flag=1 OR p.entity_id IS NOT NULL THEN 'PLANNED'
      WHEN h.last_end IS NULL THEN 'NO_VERIFIED_HISTORY'
      WHEN EXTRACT(YEAR FROM h.last_end)+2<c.plan_year THEN 'OVERDUE'
      WHEN EXTRACT(YEAR FROM h.last_end)+2=c.plan_year THEN 'DUE'
      ELSE 'NOT_DUE' END scenario
 FROM t_auditee_entities a CROSS JOIN cfg c
 LEFT JOIN hist h ON h.entity_id=a.entity_id
 LEFT JOIN pending p ON p.entity_id=a.entity_id
 LEFT JOIN gaps g ON g.entity_id=a.entity_id
 WHERE a.auditable='Y'
), report (section,group_key,detail,record_count,entity_count) AS (
 SELECT '00_INPUTS','Year '||plan_year||' / nature '||regular_nature,
 'Cutoff '||TO_CHAR(cutoff,'YYYY-MM-DD HH24:MI:SS'),CAST(NULL AS NUMBER),CAST(NULL AS NUMBER) FROM cfg
 UNION ALL SELECT '01_TYPES','Type '||autid,SUBSTR(entitytypedesc,1,150),NULL,NULL FROM t_auditee_ent_types
 UNION ALL SELECT '02_FREQUENCY','ID '||id||' / frequency '||frequency_id,
 SUBSTR(frequency_discription,1,120)||' / TIME='||f.time||' / status='||status,NULL,NULL FROM t_audit_frequency f
 UNION ALL SELECT '03_PERIOD','Period '||auditperiodid,SUBSTR(description,1,100)||' / '||TO_CHAR(start_date,'YYYY-MM-DD')
 ||' to '||TO_CHAR(end_date,'YYYY-MM-DD')||' / status='||status_id,NULL,NULL FROM t_au_period
 UNION ALL SELECT '04_STATUS','Status '||id,SUBSTR(status,1,150),NULL,NULL FROM t_au_plan_eng_status
 UNION ALL SELECT '05_NATURE','Nature '||nid,SUBSTR(description,1,150),NULL,NULL FROM t_au_old_audit_nature
 UNION ALL SELECT '06_CRITERIA','Period '||auditperiodid||' / type '||entity_typeid,
 'Frequency '||frequency_id||' / approval '||approval_status||' / submitted '||criteria_submitted,COUNT(*),NULL
 FROM t_audit_criteria GROUP BY auditperiodid,entity_typeid,frequency_id,approval_status,criteria_submitted
 UNION ALL SELECT '07_ENTITIES','Type '||type_id,'Auditable='||NVL(auditable,'?')||' / risk='||risk_id||' / size='||size_id,
 COUNT(*),COUNT(DISTINCT entity_id) FROM t_auditee_entities GROUP BY type_id,auditable,risk_id,size_id
 UNION ALL SELECT '08_ENGAGEMENTS','Period '||period_id||' / nature '||nature_id,
 'Master '||master_state||' / latest log '||log_state||' / '||outcome,COUNT(*),COUNT(DISTINCT entity_id)
 FROM base GROUP BY period_id,nature_id,master_state,log_state,outcome
 UNION ALL SELECT '09_LOGS','Status '||status_id,'Total log rows',COUNT(*),NULL
 FROM t_au_plan_eng_log GROUP BY status_id
 UNION ALL SELECT '10_QUALITY','Log','Missing timestamp',COUNT(*),NULL FROM t_au_plan_eng_log WHERE last_updated_on IS NULL AND created_on IS NULL
 UNION ALL SELECT '10_QUALITY','Log','Orphan engagement reference',COUNT(*),NULL FROM t_au_plan_eng_log l
 WHERE NOT EXISTS (SELECT 1 FROM t_au_plan_eng e WHERE e.eng_id=l.e_id)
 UNION ALL SELECT '10_QUALITY','Completed','Missing team ID or name',COUNT(*),COUNT(DISTINCT entity_id)
 FROM completed WHERE team_id IS NULL OR TRIM(team_name) IS NULL
 UNION ALL SELECT '10_QUALITY','Completed','Same entity and audit end day',COUNT(*),COUNT(DISTINCT entity_id) FROM completed WHERE same_day>1
 UNION ALL SELECT '10_QUALITY','Completed','Operations gap',COUNT(*),COUNT(DISTINCT entity_id) FROM completed WHERE TRUNC(os)>prev_end+1
 UNION ALL SELECT '10_QUALITY','Completed','Operations overlap',COUNT(*),COUNT(DISTINCT entity_id) FROM completed WHERE TRUNC(os)<=prev_end
 UNION ALL SELECT '10_QUALITY','Plan','Entities with tentative plan and no engagement, all periods',COUNT(*),COUNT(DISTINCT entity_id) FROM pending
 UNION ALL SELECT '11_TOTAL','Auditable','All offices',COUNT(*),COUNT(DISTINCT entity_id) FROM universe
 UNION ALL SELECT '12_LAST_AUDIT','Audit end year',NVL(TO_CHAR(last_end,'YYYY'),'NONE'),COUNT(*),COUNT(DISTINCT entity_id)
 FROM universe GROUP BY TO_CHAR(last_end,'YYYY')
 UNION ALL SELECT '13_TWO_YEAR_TEST','All offices',scenario,COUNT(*),COUNT(DISTINCT entity_id) FROM universe GROUP BY scenario
 UNION ALL SELECT '14_OFFICE_TEST','Office '||auditby_id||' / type '||type_id,scenario,COUNT(*),COUNT(DISTINCT entity_id)
 FROM universe GROUP BY auditby_id,type_id,scenario
)
SELECT section,group_key,detail,record_count,entity_count FROM report ORDER BY 1,2,3;
