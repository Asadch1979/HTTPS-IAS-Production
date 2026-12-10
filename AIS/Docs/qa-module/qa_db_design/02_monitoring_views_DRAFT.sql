-- DRAFT ONLY. Do not execute until the new QA table contract in README is approved and created.
-- One row per exercise. The six steps are taken from the fixed master set, so missing
-- progress records are not counted as completed. N/A requires justification and approval.
CREATE OR REPLACE VIEW V_QA_EXERCISE_PROGRESS AS
WITH step_counts AS (
    SELECT q.qa_id,
           COUNT(*) AS total_steps,
           SUM(CASE WHEN pr.status_code = 'COMPLETED' THEN 1 ELSE 0 END) AS completed_steps,
           SUM(CASE WHEN pr.status_code = 'NOT_APPLICABLE'
                     AND pr.na_reason IS NOT NULL AND pr.na_approved_by IS NOT NULL
                    THEN 1 ELSE 0 END) AS na_steps
      FROM t_qa_exercise q CROSS JOIN t_qa_review_steps st
      LEFT JOIN t_qa_exercise_progress pr ON pr.qa_id = q.qa_id AND pr.step_id = st.step_id
     GROUP BY q.qa_id
), findings AS (
    SELECT qa_id, COUNT(*) AS qa_observations
      FROM t_qa_observations GROUP BY qa_id
)
SELECT q.qa_id, e.eng_id, e.entity_id, e.entity_name,
       e.audit_cluster_id, e.audit_cluster, e.period_id, e.audit_period,
       q.status_code AS exercise_status, a.assigned_to_ppno,
       a.assigned_on, q.target_date, q.initiated_on, q.completed_on,
       NVL(sc.total_steps,0) AS total_steps,
       NVL(sc.completed_steps,0) AS completed_steps,
       NVL(sc.na_steps,0) AS na_steps,
       NVL(sc.total_steps,0)-NVL(sc.na_steps,0) AS applicable_steps,
       CASE WHEN sc.total_steps > sc.na_steps THEN
          ROUND(100*sc.completed_steps/(sc.total_steps-sc.na_steps),2)
       END AS progress_pct,
       NVL(f.qa_observations,0) AS qa_observations,
       CASE WHEN q.status_code NOT IN ('COMPLETED','CANCELLED')
                  AND TRUNC(q.target_date) < TRUNC(SYSDATE) THEN 1 ELSE 0 END AS overdue_flag,
       CASE WHEN q.status_code NOT IN ('COMPLETED','CANCELLED')
                  AND TRUNC(q.target_date) < TRUNC(SYSDATE)
            THEN TRUNC(SYSDATE)-TRUNC(q.target_date) ELSE 0 END AS overdue_days
  FROM t_qa_exercise q
  JOIN V_QA_ELIGIBLE_ENGAGEMENTS e ON e.eng_id = q.eng_id
  LEFT JOIN t_qa_exercise_assignment a ON a.qa_id = q.qa_id AND a.ended_on IS NULL
  LEFT JOIN step_counts sc ON sc.qa_id = q.qa_id
  LEFT JOIN findings f ON f.qa_id = q.qa_id;

-- Grain: PP number + audit cluster + original audit period.
-- Assignment workload attributed to current assignee; completed-step and finding credits
-- attributed to actual reviewer/creator. Former staff are retained in activity records.
CREATE OR REPLACE VIEW V_QA_STAFF_PERFORMANCE AS
WITH assigned AS (
    SELECT assigned_to_ppno AS ppno, audit_cluster_id, period_id,
           COUNT(*) AS exercises_assigned,
           SUM(CASE WHEN initiated_on IS NOT NULL THEN 1 ELSE 0 END) AS exercises_initiated,
           SUM(CASE WHEN exercise_status='COMPLETED' THEN 1 ELSE 0 END) AS exercises_completed,
           SUM(CASE WHEN exercise_status<>'COMPLETED' THEN 1 ELSE 0 END) AS exercises_pending,
           SUM(overdue_flag) AS exercises_overdue,
           ROUND(AVG(CASE WHEN exercise_status='COMPLETED' AND initiated_on IS NOT NULL
                          THEN completed_on-initiated_on END),2) AS avg_completion_days
      FROM V_QA_EXERCISE_PROGRESS
     WHERE assigned_to_ppno IS NOT NULL AND exercise_status<>'CANCELLED'
     GROUP BY assigned_to_ppno,audit_cluster_id,period_id
), reviewed AS (
    SELECT p.reviewed_by_ppno AS ppno, e.audit_cluster_id,e.period_id,
           COUNT(*) AS steps_completed
      FROM t_qa_exercise_progress p JOIN V_QA_EXERCISE_PROGRESS e ON e.qa_id=p.qa_id
     WHERE p.status_code='COMPLETED' AND p.reviewed_by_ppno IS NOT NULL
       AND e.exercise_status<>'CANCELLED'
     GROUP BY p.reviewed_by_ppno,e.audit_cluster_id,e.period_id
), raised AS (
    SELECT o.raised_by_ppno AS ppno,e.audit_cluster_id,e.period_id,
           COUNT(*) AS qa_observations_raised
      FROM t_qa_observations o JOIN V_QA_EXERCISE_PROGRESS e ON e.qa_id=o.qa_id
     WHERE o.raised_by_ppno IS NOT NULL AND e.exercise_status<>'CANCELLED'
     GROUP BY o.raised_by_ppno,e.audit_cluster_id,e.period_id
), staff_keys AS (
    SELECT ppno,audit_cluster_id,period_id FROM assigned
    UNION SELECT ppno,audit_cluster_id,period_id FROM reviewed
    UNION SELECT ppno,audit_cluster_id,period_id FROM raised
), names AS (
    SELECT ppno,MAX(TRIM(employeefirstname||' '||employeelastname)) AS employee_name
      FROM v_service_employeeinfo GROUP BY ppno
)
SELECT k.ppno,n.employee_name,k.audit_cluster_id,c.audit_cluster,k.period_id,p.audit_period,
       NVL(a.exercises_assigned,0) AS exercises_assigned,
       NVL(a.exercises_initiated,0) AS exercises_initiated,
       NVL(a.exercises_completed,0) AS exercises_completed,
       NVL(a.exercises_pending,0) AS exercises_pending,
       NVL(a.exercises_overdue,0) AS exercises_overdue,
       CASE WHEN a.exercises_assigned>0 THEN ROUND(100*a.exercises_completed/a.exercises_assigned,2) END AS completion_pct,
       a.avg_completion_days,
       NVL(r.steps_completed,0) AS steps_completed,
       NVL(f.qa_observations_raised,0) AS qa_observations_raised
  FROM staff_keys k
  JOIN V_QA_AUDIT_PERIODS p ON p.audit_cluster_id=k.audit_cluster_id AND p.period_id=k.period_id
  JOIN V_QA_AUDIT_CLUSTERS c ON c.audit_cluster_id=k.audit_cluster_id
  LEFT JOIN names n ON n.ppno=k.ppno
  LEFT JOIN assigned a ON a.ppno=k.ppno AND a.audit_cluster_id=k.audit_cluster_id AND a.period_id=k.period_id
  LEFT JOIN reviewed r ON r.ppno=k.ppno AND r.audit_cluster_id=k.audit_cluster_id AND r.period_id=k.period_id
  LEFT JOIN raised f ON f.ppno=k.ppno AND f.audit_cluster_id=k.audit_cluster_id AND f.period_id=k.period_id;

-- Grain: cluster + original audit period. Count engagement once, even for repeat exercises.
CREATE OR REPLACE VIEW V_QA_CLUSTER_COVERAGE AS
WITH qa_by_eng AS (
    SELECT eng_id,
           COUNT(*) AS total_exercises,
           SUM(CASE WHEN exercise_status='COMPLETED' THEN 1 ELSE 0 END) AS completed_exercises,
           SUM(qa_observations) AS qa_observations
      FROM V_QA_EXERCISE_PROGRESS WHERE exercise_status<>'CANCELLED' GROUP BY eng_id
)
SELECT e.audit_cluster_id,e.audit_cluster,e.period_id,e.audit_period,
       COUNT(*) AS eligible_engagements,
       SUM(CASE WHEN q.total_exercises>0 THEN 1 ELSE 0 END) AS selected_engagements,
       SUM(CASE WHEN q.completed_exercises>0 THEN 1 ELSE 0 END) AS reviewed_engagements,
       SUM(CASE WHEN NVL(q.completed_exercises,0)=0 THEN 1 ELSE 0 END) AS pending_engagements,
       ROUND(100*SUM(CASE WHEN q.completed_exercises>0 THEN 1 ELSE 0 END)/COUNT(*),2) AS coverage_pct,
       SUM(NVL(q.total_exercises,0)) AS total_exercises,
       SUM(GREATEST(NVL(q.total_exercises,0)-1,0)) AS repeat_exercises,
       SUM(NVL(q.qa_observations,0)) AS qa_observations
  FROM V_QA_ELIGIBLE_ENGAGEMENTS e LEFT JOIN qa_by_eng q ON q.eng_id=e.eng_id
 GROUP BY e.audit_cluster_id,e.audit_cluster,e.period_id,e.audit_period;
