-- IAS QA Phase 1: candidate selection views, based on existing repository objects.
-- REVIEW FIRST: verify live columns and status definitions. No production execution performed.
-- Proposed eligibility: statuses 4-14 inclusive (ongoing/completed per existing monitoring source).
-- Change only after business approval. No period cutoff.
CREATE OR REPLACE VIEW V_QA_AUDIT_CLUSTERS AS
SELECT e.entity_id AS audit_cluster_id,
       e.name AS audit_cluster,
       e.type_id
  FROM t_auditee_entities e
 WHERE EXISTS (SELECT 1 FROM t_auditee_entities_maping m
                WHERE m.parent_id = 112243 AND m.entity_id = e.entity_id);

CREATE OR REPLACE VIEW V_QA_ELIGIBLE_ENGAGEMENTS AS
SELECT eg.eng_id, eg.entity_id, e.code AS entity_code,
       e.name AS entity_name, e.type_id AS entity_type_id,
       eg.auditby_id AS audit_cluster_id, c.audit_cluster,
       eg.period_id, p.description AS audit_period,
       eg.audit_startdate, eg.audit_enddate,
       eg.status AS status_id, s.status AS status_name,
       e.name || ' (' || TO_CHAR(eg.audit_startdate,'DD-MON-YYYY') ||
       ' to ' || TO_CHAR(eg.audit_enddate,'DD-MON-YYYY') || ') - ' ||
       NVL(s.status, 'Unknown status') AS display_text
  FROM t_au_plan_eng eg
  JOIN V_QA_AUDIT_CLUSTERS c ON c.audit_cluster_id = eg.auditby_id
  JOIN t_auditee_entities e ON e.entity_id = eg.entity_id
  JOIN t_au_period p ON p.auditperiodid = eg.period_id
  LEFT JOIN t_au_plan_eng_status s ON s.id = eg.status
 WHERE eg.status BETWEEN 4 AND 14;

CREATE OR REPLACE VIEW V_QA_AUDIT_PERIODS AS
SELECT audit_cluster_id, audit_cluster, period_id, audit_period,
       COUNT(DISTINCT eng_id) AS eligible_engagements
  FROM V_QA_ELIGIBLE_ENGAGEMENTS
 GROUP BY audit_cluster_id, audit_cluster, period_id, audit_period;

-- Current assignment authority: active, effective QA context. Legacy default fallback
-- only when no context-assignment rows exist for that user (conservative, confirm locally).
-- Employee posting-code equivalence to IAS entity ID has NOT been assumed.
CREATE OR REPLACE VIEW V_QA_ELIGIBLE_STAFF AS
SELECT u.ppno,
       MAX(TRIM(emp.employeefirstname || ' ' || emp.employeelastname)) AS employee_name,
       113172 AS entity_id, 36 AS role_id
  FROM t_user u
  JOIN v_service_employeeinfo emp ON emp.ppno = u.ppno
 WHERE u.isactive = 'Y'
   AND (EXISTS (
       SELECT 1 FROM t_user_context_assignment c
       JOIN t_groups g ON g.group_id = NVL(c.group_id,c.role_id)
                      AND g.role_id = c.role_id AND g.status = 'Y'
        WHERE c.user_id = u.userid AND c.ppno = u.ppno
          AND c.entity_id = 113172 AND c.role_id = 36 AND c.is_active = 'Y'
          AND (c.effective_from IS NULL OR c.effective_from <= SYSDATE)
          AND (c.effective_to IS NULL OR c.effective_to >= TRUNC(SYSDATE))
       ) OR (u.entity_id = 113172
         AND NOT EXISTS (SELECT 1 FROM t_user_context_assignment c WHERE c.user_id = u.userid)
         AND EXISTS (SELECT 1 FROM t_user_maping m JOIN t_groups g
                        ON g.group_id = m.group_id AND g.role_id = m.role_id AND g.status = 'Y'
                      WHERE m.userid = u.userid AND m.role_id = 36)))
 GROUP BY u.ppno;

-- No grants to application accounts are included. View selection alone does not authorize a user.
