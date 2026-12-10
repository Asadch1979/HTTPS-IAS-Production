-- Read-only metadata and population checks. Run before any CREATE statements.
SELECT object_name, object_type, status FROM user_objects
 WHERE object_name LIKE 'T_QA%' OR object_name LIKE 'V_QA%' OR object_name LIKE 'PKG_QA%'
 ORDER BY object_type,object_name;
SELECT table_name,column_id,column_name,data_type,data_length,data_precision,data_scale,nullable
 FROM user_tab_columns WHERE table_name IN
 ('T_AU_PLAN_ENG','T_AUDITEE_ENTITIES','T_AUDITEE_ENTITIES_MAPING','T_AU_PERIOD',
  'T_AU_PLAN_ENG_STATUS','T_USER','T_USER_MAPING','T_USER_SESSION','T_GROUPS',
  'T_USER_CONTEXT_ASSIGNMENT','V_SERVICE_EMPLOYEEINFO','T_AU_OBSERVATION',
  'T_AU_OBSERVATION_TEXT','T_AU_OBSERVATION_STATUS','T_AU_OBSERVATIONS_AUDITEE_RESPONSE',
  'T_AU_OBSERVATIONS_AUDITOR_RECOMMENDATION','T_AU_OBSERVATIONS_AUDITOR_REPLY',
  'T_AU_OBSERVATION_FINAL_RECCOMENDATION','T_AU_OBSERVATION_GIST')
 ORDER BY table_name,column_id;
SELECT c.table_name,c.constraint_name,c.constraint_type,cc.column_name,cc.position,c.status,c.validated
 FROM user_constraints c JOIN user_cons_columns cc ON c.constraint_name=cc.constraint_name AND c.table_name=cc.table_name
 WHERE c.constraint_type IN ('P','U') AND c.table_name IN ('T_AU_PLAN_ENG','T_USER','T_AUDITEE_ENTITIES','T_AU_PERIOD','T_AU_PLAN_ENG_STATUS','T_AU_OBSERVATION')
 ORDER BY c.table_name,c.constraint_name,cc.position;
SELECT id,status FROM t_au_plan_eng_status ORDER BY id;
SELECT g.group_id,g.role_id,g.description,g.status FROM t_groups g WHERE g.role_id=36 OR g.status='Y' ORDER BY g.role_id,g.group_id;
SELECT eg.auditby_id,eg.period_id,eg.status,COUNT(DISTINCT eg.eng_id) AS engagements
 FROM t_au_plan_eng eg WHERE EXISTS (SELECT 1 FROM t_auditee_entities_maping m WHERE m.parent_id=112243 AND m.entity_id=eg.auditby_id)
 GROUP BY eg.auditby_id,eg.period_id,eg.status ORDER BY eg.auditby_id,eg.period_id,eg.status;
SELECT c.role_id,NVL(c.group_id,c.role_id) AS group_id,COUNT(DISTINCT c.ppno) AS staff_count
 FROM t_user_context_assignment c JOIN t_user u ON u.userid=c.user_id AND u.ppno=c.ppno
 WHERE c.entity_id=113172 AND c.is_active='Y' AND u.isactive='Y'
 AND (c.effective_from IS NULL OR c.effective_from<=SYSDATE)
 AND (c.effective_to IS NULL OR c.effective_to>=TRUNC(SYSDATE))
 GROUP BY c.role_id,NVL(c.group_id,c.role_id) ORDER BY c.role_id,group_id;
