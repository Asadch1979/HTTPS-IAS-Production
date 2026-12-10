-- DRAFT: read-only first release. Requires all seven views and supervisor-access contract.
-- Do not execute against production until live metadata and authorization are verified.
-- Only trusted server-side session identifiers are accepted; never log session IDs.
-- Application must separately enforce page/API permission and use a restricted DB account.
-- No grants, operational writes, commits or changes to PKG_HD are included.
CREATE OR REPLACE PACKAGE PKG_QA AUTHID DEFINER AS
  PROCEDURE P_GET_AUDIT_CLUSTERS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_AUDIT_PERIODS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_ENGAGEMENTS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_ELIGIBLE_STAFF(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_EXERCISE_PROGRESS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_STAFF_PERFORMANCE(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_CLUSTER_COVERAGE(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_OBSERVATIONS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_ENG_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR);
  PROCEDURE P_GET_OBSERVATION_DETAILS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_ENG_ID IN NUMBER, P_OBS_ID IN NUMBER,
    IO_DETAILS OUT SYS_REFCURSOR, IO_AUDITEE_RESPONSE OUT SYS_REFCURSOR,
    IO_AUDITOR_RECOM OUT SYS_REFCURSOR, IO_HEAD_RECOM OUT SYS_REFCURSOR,
    IO_QA_RECOM OUT SYS_REFCURSOR, IO_QA_GIST OUT SYS_REFCURSOR);
END PKG_QA;
/

CREATE OR REPLACE PACKAGE BODY PKG_QA AS
  -- Derive role, entity and PP number from an active server session, not client inputs.
  PROCEDURE REQUIRE_CONTEXT(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2,
                            O_PPNO OUT NUMBER, O_SUPERVISOR OUT NUMBER) AS
    v_count NUMBER;
    v_role NUMBER;
    v_group NUMBER;
  BEGIN
    SELECT COUNT(*),MAX(u.ppno),MAX(s.role_id),MAX(s.group_id)
      INTO v_count,O_PPNO,v_role,v_group
      FROM t_user u JOIN t_user_session s ON s.user_pp_number=u.ppno
     WHERE u.userid=P_USER_ID AND u.isactive='Y'
       AND s.session_id=P_SESSION_ID AND s.session_active='Y'
       AND s.logged_out_date IS NULL AND s.entity_id=113172
       AND EXISTS (SELECT 1 FROM t_groups g WHERE g.group_id=s.group_id
                    AND g.role_id=s.role_id AND g.status='Y')
       AND ((s.user_context_id IS NOT NULL AND EXISTS (
             SELECT 1 FROM t_user_context_assignment c
              WHERE c.user_context_id=s.user_context_id AND c.user_id=u.userid
                AND c.ppno=u.ppno AND c.entity_id=113172 AND c.role_id=s.role_id
                AND NVL(c.group_id,c.role_id)=s.group_id AND c.is_active='Y'
                AND (c.effective_from IS NULL OR c.effective_from<=SYSDATE)
                AND (c.effective_to IS NULL OR c.effective_to>=TRUNC(SYSDATE))))
            OR (s.user_context_id IS NULL AND u.entity_id=113172
              AND NOT EXISTS (SELECT 1 FROM t_user_context_assignment c WHERE c.user_id=u.userid)
              AND EXISTS (SELECT 1 FROM t_user_maping m WHERE m.userid=u.userid
                            AND m.role_id=s.role_id AND m.group_id=s.group_id)));
    IF v_count<>1 THEN RAISE_APPLICATION_ERROR(-20071,'Unauthorized QA context.'); END IF;
    SELECT CASE WHEN EXISTS (SELECT 1 FROM t_qa_supervisor_access x
      WHERE x.entity_id=113172 AND x.role_id=v_role AND x.group_id=v_group AND x.is_active='Y')
      THEN 1 ELSE 0 END INTO O_SUPERVISOR FROM dual;
    IF v_role<>36 AND O_SUPERVISOR<>1 THEN
      RAISE_APPLICATION_ERROR(-20071,'Unauthorized QA role.');
    END IF;
  END REQUIRE_CONTEXT;

  PROCEDURE REQUIRE_SUPERVISOR(P_FLAG NUMBER) AS
  BEGIN
    IF NVL(P_FLAG,0)<>1 THEN RAISE_APPLICATION_ERROR(-20072,'QA supervisory permission required.'); END IF;
  END REQUIRE_SUPERVISOR;

  PROCEDURE REQUIRE_ENGAGEMENT(P_ENG_ID NUMBER) AS v_count NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_count FROM V_QA_ELIGIBLE_ENGAGEMENTS e WHERE e.eng_id=P_ENG_ID;
    IF v_count<>1 THEN RAISE_APPLICATION_ERROR(-20073,'Engagement outside QA scope or not eligible.'); END IF;
  END REQUIRE_ENGAGEMENT;

  PROCEDURE P_GET_AUDIT_CLUSTERS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_AUDIT_CLUSTERS ORDER BY audit_cluster;
  END P_GET_AUDIT_CLUSTERS;

  PROCEDURE P_GET_AUDIT_PERIODS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    IF P_CLUSTER_ID IS NULL THEN RAISE_APPLICATION_ERROR(-20074,'Select an audit cluster.'); END IF;
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_AUDIT_PERIODS v WHERE v.audit_cluster_id=P_CLUSTER_ID ORDER BY period_id DESC;
  END P_GET_AUDIT_PERIODS;

  PROCEDURE P_GET_ENGAGEMENTS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    IF P_CLUSTER_ID IS NULL OR P_PERIOD_ID IS NULL THEN RAISE_APPLICATION_ERROR(-20074,'Select cluster and period.'); END IF;
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_ELIGIBLE_ENGAGEMENTS v WHERE v.audit_cluster_id=P_CLUSTER_ID AND v.period_id=P_PERIOD_ID ORDER BY entity_name,audit_startdate DESC,eng_id;
  END P_GET_ENGAGEMENTS;

  PROCEDURE P_GET_ELIGIBLE_STAFF(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    REQUIRE_SUPERVISOR(v_supervisor);
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_ELIGIBLE_STAFF ORDER BY employee_name,ppno;
  END P_GET_ELIGIBLE_STAFF;

  PROCEDURE P_GET_EXERCISE_PROGRESS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_EXERCISE_PROGRESS v
     WHERE (P_CLUSTER_ID IS NULL OR v.audit_cluster_id=P_CLUSTER_ID)
       AND (P_PERIOD_ID IS NULL OR v.period_id=P_PERIOD_ID)
       AND (v_supervisor=1 OR v.assigned_to_ppno=v_ppno) ORDER BY assigned_on DESC,qa_id;
  END P_GET_EXERCISE_PROGRESS;

  PROCEDURE P_GET_STAFF_PERFORMANCE(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    REQUIRE_SUPERVISOR(v_supervisor);
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_STAFF_PERFORMANCE v
     WHERE (P_CLUSTER_ID IS NULL OR v.audit_cluster_id=P_CLUSTER_ID)
       AND (P_PERIOD_ID IS NULL OR v.period_id=P_PERIOD_ID) ORDER BY employee_name,ppno,audit_cluster,period_id DESC;
  END P_GET_STAFF_PERFORMANCE;

  PROCEDURE P_GET_CLUSTER_COVERAGE(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_CLUSTER_ID IN NUMBER, P_PERIOD_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    REQUIRE_SUPERVISOR(v_supervisor);
    OPEN IO_CURSOR FOR SELECT * FROM V_QA_CLUSTER_COVERAGE v
     WHERE (P_CLUSTER_ID IS NULL OR v.audit_cluster_id=P_CLUSTER_ID)
       AND (P_PERIOD_ID IS NULL OR v.period_id=P_PERIOD_ID) ORDER BY audit_cluster,period_id DESC;
  END P_GET_CLUSTER_COVERAGE;

  PROCEDURE P_GET_OBSERVATIONS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_ENG_ID IN NUMBER, IO_CURSOR OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    REQUIRE_ENGAGEMENT(P_ENG_ID);
    OPEN IO_CURSOR FOR SELECT o.id AS obs_id,o.engplanid AS eng_id,o.memo_number,
      o.draft_para_no,o.final_para_no,o.status AS status_id,st.statusname AS obs_status,
      o.severity AS risk_id,r.description AS risk_name,o.amount_involved,o.no_of_instances
      FROM t_au_observation o LEFT JOIN t_au_observation_status st ON st.statusid=o.status
      LEFT JOIN t_risk r ON r.r_id=o.severity WHERE o.engplanid=P_ENG_ID
      ORDER BY o.memo_number,o.id;
  END P_GET_OBSERVATIONS;

  -- Separate child cursors avoid multiplying rows or silently choosing a latest response.
  -- Page 417 and 418 can share this contract; application must display null/missing data honestly.
  PROCEDURE P_GET_OBSERVATION_DETAILS(P_USER_ID IN NUMBER, P_SESSION_ID IN VARCHAR2, P_ENG_ID IN NUMBER, P_OBS_ID IN NUMBER,
    IO_DETAILS OUT SYS_REFCURSOR, IO_AUDITEE_RESPONSE OUT SYS_REFCURSOR,
    IO_AUDITOR_RECOM OUT SYS_REFCURSOR, IO_HEAD_RECOM OUT SYS_REFCURSOR,
    IO_QA_RECOM OUT SYS_REFCURSOR, IO_QA_GIST OUT SYS_REFCURSOR) AS
    v_ppno NUMBER; v_supervisor NUMBER; v_count NUMBER;
  BEGIN
    REQUIRE_CONTEXT(P_USER_ID,P_SESSION_ID,v_ppno,v_supervisor);
    REQUIRE_ENGAGEMENT(P_ENG_ID);
    SELECT COUNT(*) INTO v_count FROM t_au_observation o
     WHERE o.id=P_OBS_ID AND o.engplanid=P_ENG_ID;
    IF v_count<>1 THEN RAISE_APPLICATION_ERROR(-20075,'Observation does not belong to selected engagement.'); END IF;
    OPEN IO_DETAILS FOR
      SELECT o.id AS obs_id,o.engplanid,o.status AS status_id,o.memo_number,o.draft_para_no,o.final_para_no,
             o.annex AS annex_id,p.t_id,p.heading AS process,s.s_id,s.heading AS sub_process,
             o.checklistdetail_id AS d_id,d.heading AS check_list_detail,o.severity,t.headings,t.text,
             o.amount_involved,o.no_of_instances,NVL(o.reference_id,0) AS reference_id,
             CASE WHEN EXISTS (SELECT 1 FROM t_au_dsa ds WHERE ds.obs_id=o.id) THEN 'Y' ELSE 'N' END AS dsa
        FROM t_au_observation o
        LEFT JOIN t_audit_checklist_details d ON d.id=o.checklistdetail_id
        LEFT JOIN t_audit_checklist_sub s ON s.s_id=d.s_id
        LEFT JOIN t_audit_checklist p ON p.t_id=s.t_id
        LEFT JOIN t_au_observation_text t ON t.observatsion_id=o.id
       WHERE o.id=P_OBS_ID AND o.engplanid=P_ENG_ID;
    OPEN IO_AUDITEE_RESPONSE FOR SELECT ae.reply FROM t_au_observations_auditee_response ae WHERE ae.au_obs_id=P_OBS_ID
      AND EXISTS (SELECT 1 FROM t_au_observation o WHERE o.id=ae.au_obs_id AND o.engplanid=P_ENG_ID);
    OPEN IO_AUDITOR_RECOM FOR SELECT ar.recommendation FROM t_au_observations_auditor_recommendation ar WHERE ar.au_obs_id=P_OBS_ID
      AND EXISTS (SELECT 1 FROM t_au_observation o WHERE o.id=ar.au_obs_id AND o.engplanid=P_ENG_ID);
    OPEN IO_HEAD_RECOM FOR SELECT hr.audit_reply AS head_recom FROM t_au_observations_auditor_reply hr WHERE hr.au_obs_id=P_OBS_ID
      AND EXISTS (SELECT 1 FROM t_au_observation o WHERE o.id=hr.au_obs_id AND o.engplanid=P_ENG_ID);
    OPEN IO_QA_RECOM FOR SELECT fr.recommendation AS qa_recom FROM t_au_observation_final_reccomendation fr WHERE fr.obs_id=P_OBS_ID
      AND EXISTS (SELECT 1 FROM t_au_observation o WHERE o.id=fr.obs_id AND o.engplanid=P_ENG_ID);
    OPEN IO_QA_GIST FOR SELECT gg.gist AS qa_gist FROM t_au_observation_gist gg WHERE gg.obs_id=P_OBS_ID
      AND EXISTS (SELECT 1 FROM t_au_observation o WHERE o.id=gg.obs_id AND o.engplanid=P_ENG_ID);
  END P_GET_OBSERVATION_DETAILS;
END PKG_QA;
/
-- Check compilation status explicitly; no deployment or grants are part of this draft.
SELECT object_name,object_type,status FROM user_objects WHERE object_name='PKG_QA';
SELECT line,position,text FROM user_errors WHERE name='PKG_QA' ORDER BY type,sequence;
