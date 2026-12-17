using AIS.Models;
using AIS.Models.QualityAssurance;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
namespace AIS.Controllers
{
    public partial class DBConnection
    {
        private SessionUser RequireQAUser()
        {
            var user = sessionHandler.GetUserOrThrow();
            if (sessionHandler.IsSessionRevoked(user) || user.UserEntityID != 113172 || user.ID <= 0 || user.UserRoleID <= 0 || user.UserGroupID <= 0 || string.IsNullOrWhiteSpace(user.SessionId) || user.IsActive == "N")
                throw new UnauthorizedAccessException();
            return user;
        }
        private static string QAText(OracleDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            if (reader.IsDBNull(ordinal)) return null;
            var type = reader.GetDataTypeName(ordinal);
            if (type.Equals("CLOB", StringComparison.OrdinalIgnoreCase))
            { using var lob = reader.GetOracleClob(ordinal); return lob.Value; }
            if (type.Equals("NUMBER", StringComparison.OrdinalIgnoreCase) || type.Equals("Decimal", StringComparison.OrdinalIgnoreCase))
                return reader.GetOracleDecimal(ordinal).ToString();
            return Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }
        private static decimal? QANumber(OracleDataReader reader, string column)
            => reader.IsDBNull(reader.GetOrdinal(column)) ? null : reader.GetDecimal(reader.GetOrdinal(column));
        private static DateTime? QADate(OracleDataReader reader, string column)
            => reader.IsDBNull(reader.GetOrdinal(column)) ? null : reader.GetDateTime(reader.GetOrdinal(column));
        private T ExecuteQARead<T>(string procedure, Func<T> execute)
        {
            try { return execute(); }
            catch (OracleException exception)
            {
                // Global SystemErrorMonitor records only safe package/code context, never session arguments.
                throw new InvalidOperationException($"DBConnection QA retrieval {procedure} failed; Oracle code={exception.Number}. Identity/session omitted. Verify deployed contract and authorized scope.");
            }
        }
        public List<QAAuditClusterModel> GetQAAuditClusters()
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_AUDIT_CLUSTERS", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_AUDIT_CLUSTERS";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAAuditClusterModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAAuditClusterModel
                    {
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER")
                    });
                return rows;
            });
        }

        public List<QAAuditPeriodModel> GetQAAuditPeriods(long? cluster)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_AUDIT_PERIODS", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_AUDIT_PERIODS";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_CLUSTER_ID", OracleDbType.Int64).Value = (object)cluster ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAAuditPeriodModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAAuditPeriodModel
                    {
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER"),
                        PERIOD_ID = QAText(reader, "PERIOD_ID"),
                        AUDIT_PERIOD = QAText(reader, "AUDIT_PERIOD"),
                        ELIGIBLE_ENGAGEMENTS = QANumber(reader, "ELIGIBLE_ENGAGEMENTS")
                    });
                return rows;
            });
        }

        public List<QAAuditEngagementModel> GetQAAuditEngagements(long? cluster, long? period)
            => ReadQAEngagements(cluster, period, false);

        public List<QAAuditEngagementModel> GetQAAvailableEngagements(long? cluster, long? period)
            => ReadQAEngagements(cluster, period, true);

        private List<QAAuditEngagementModel> ReadQAEngagements(long? cluster, long? period, bool available)
        {
            var procedure = available ? "PKG_QA.P_GET_AVAILABLE_ENGAGEMENTS" : "PKG_QA.P_GET_ENGAGEMENTS";
            var user = RequireQAUser();
            return ExecuteQARead(procedure, () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = procedure;
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_CLUSTER_ID", OracleDbType.Int64).Value = (object)cluster ?? DBNull.Value;
                command.Parameters.Add("P_PERIOD_ID", OracleDbType.Int64).Value = (object)period ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAAuditEngagementModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAAuditEngagementModel
                    {
                        ENG_ID = QAText(reader, "ENG_ID"),
                        ENTITY_ID = QAText(reader, "ENTITY_ID"),
                        ENTITY_NAME = QAText(reader, "ENTITY_NAME"),
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER"),
                        PERIOD_ID = QAText(reader, "PERIOD_ID"),
                        AUDIT_PERIOD = QAText(reader, "AUDIT_PERIOD"),
                        AUDIT_STARTDATE = QADate(reader, "AUDIT_STARTDATE"),
                        AUDIT_ENDDATE = QADate(reader, "AUDIT_ENDDATE"),
                        STATUS_ID = QAText(reader, "STATUS_ID"),
                        STATUS_NAME = QAText(reader, "STATUS_NAME"),
                        DISPLAY_TEXT = QAText(reader, "DISPLAY_TEXT")
                    });
                return rows;
            });
        }

        public List<QAEligibleStaffModel> GetQAEligibleStaff()
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_ELIGIBLE_STAFF", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_ELIGIBLE_STAFF";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAEligibleStaffModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAEligibleStaffModel
                    {
                        PPNO = QAText(reader, "PPNO"),
                        EMPLOYEE_NAME = QAText(reader, "EMPLOYEE_NAME")
                    });
                return rows;
            });
        }

        public List<QAExerciseProgressModel> GetQAExerciseProgress(long? cluster, long? period)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_EXERCISE_PROGRESS", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_EXERCISE_PROGRESS";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_CLUSTER_ID", OracleDbType.Int64).Value = (object)cluster ?? DBNull.Value;
                command.Parameters.Add("P_PERIOD_ID", OracleDbType.Int64).Value = (object)period ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAExerciseProgressModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAExerciseProgressModel
                    {
                        QA_ID = QAText(reader, "QA_ID"),
                        ENG_ID = QAText(reader, "ENG_ID"),
                        ENTITY_ID = QAText(reader, "ENTITY_ID"),
                        ENTITY_NAME = QAText(reader, "ENTITY_NAME"),
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER"),
                        PERIOD_ID = QAText(reader, "PERIOD_ID"),
                        AUDIT_PERIOD = QAText(reader, "AUDIT_PERIOD"),
                        EXERCISE_STATUS = QAText(reader, "EXERCISE_STATUS"),
                        ASSIGNED_TO_PPNO = QAText(reader, "ASSIGNED_TO_PPNO"),
                        ASSIGNED_ON = QADate(reader, "ASSIGNED_ON"),
                        TARGET_DATE = QADate(reader, "TARGET_DATE"),
                        INITIATED_ON = QADate(reader, "INITIATED_ON"),
                        COMPLETED_ON = QADate(reader, "COMPLETED_ON"),
                        TOTAL_STEPS = QANumber(reader, "TOTAL_STEPS"),
                        COMPLETED_STEPS = QANumber(reader, "COMPLETED_STEPS"),
                        NA_STEPS = QANumber(reader, "NA_STEPS"),
                        APPLICABLE_STEPS = QANumber(reader, "APPLICABLE_STEPS"),
                        PROGRESS_PCT = QANumber(reader, "PROGRESS_PCT"),
                        QA_OBSERVATIONS = QANumber(reader, "QA_OBSERVATIONS"),
                        OVERDUE_FLAG = QANumber(reader, "OVERDUE_FLAG"),
                        OVERDUE_DAYS = QANumber(reader, "OVERDUE_DAYS")
                    });
                return rows;
            });
        }

        public List<QAStaffPerformanceModel> GetQAStaffPerformance(long? cluster, long? period)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_STAFF_PERFORMANCE", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_STAFF_PERFORMANCE";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_CLUSTER_ID", OracleDbType.Int64).Value = (object)cluster ?? DBNull.Value;
                command.Parameters.Add("P_PERIOD_ID", OracleDbType.Int64).Value = (object)period ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAStaffPerformanceModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAStaffPerformanceModel
                    {
                        PPNO = QAText(reader, "PPNO"),
                        EMPLOYEE_NAME = QAText(reader, "EMPLOYEE_NAME"),
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER"),
                        PERIOD_ID = QAText(reader, "PERIOD_ID"),
                        AUDIT_PERIOD = QAText(reader, "AUDIT_PERIOD"),
                        EXERCISES_ASSIGNED = QANumber(reader, "EXERCISES_ASSIGNED"),
                        EXERCISES_INITIATED = QANumber(reader, "EXERCISES_INITIATED"),
                        EXERCISES_COMPLETED = QANumber(reader, "EXERCISES_COMPLETED"),
                        EXERCISES_PENDING = QANumber(reader, "EXERCISES_PENDING"),
                        EXERCISES_OVERDUE = QANumber(reader, "EXERCISES_OVERDUE"),
                        COMPLETION_PCT = QANumber(reader, "COMPLETION_PCT"),
                        AVG_COMPLETION_DAYS = QANumber(reader, "AVG_COMPLETION_DAYS"),
                        STEPS_COMPLETED = QANumber(reader, "STEPS_COMPLETED"),
                        QA_OBSERVATIONS_RAISED = QANumber(reader, "QA_OBSERVATIONS_RAISED")
                    });
                return rows;
            });
        }

        public List<QAClusterCoverageModel> GetQAClusterCoverage(long? cluster, long? period)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_CLUSTER_COVERAGE", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_CLUSTER_COVERAGE";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_CLUSTER_ID", OracleDbType.Int64).Value = (object)cluster ?? DBNull.Value;
                command.Parameters.Add("P_PERIOD_ID", OracleDbType.Int64).Value = (object)period ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAClusterCoverageModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAClusterCoverageModel
                    {
                        AUDIT_CLUSTER_ID = QAText(reader, "AUDIT_CLUSTER_ID"),
                        AUDIT_CLUSTER = QAText(reader, "AUDIT_CLUSTER"),
                        PERIOD_ID = QAText(reader, "PERIOD_ID"),
                        AUDIT_PERIOD = QAText(reader, "AUDIT_PERIOD"),
                        ELIGIBLE_ENGAGEMENTS = QANumber(reader, "ELIGIBLE_ENGAGEMENTS"),
                        SELECTED_ENGAGEMENTS = QANumber(reader, "SELECTED_ENGAGEMENTS"),
                        REVIEWED_ENGAGEMENTS = QANumber(reader, "REVIEWED_ENGAGEMENTS"),
                        PENDING_ENGAGEMENTS = QANumber(reader, "PENDING_ENGAGEMENTS"),
                        COVERAGE_PCT = QANumber(reader, "COVERAGE_PCT"),
                        TOTAL_EXERCISES = QANumber(reader, "TOTAL_EXERCISES"),
                        REPEAT_EXERCISES = QANumber(reader, "REPEAT_EXERCISES"),
                        QA_OBSERVATIONS = QANumber(reader, "QA_OBSERVATIONS")
                    });
                return rows;
            });
        }

        public List<QAAuditObservationModel> GetQAAuditObservations(long? engagement)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_OBSERVATIONS", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_OBSERVATIONS";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_ENG_ID", OracleDbType.Int64).Value = (object)engagement ?? DBNull.Value;
                command.Parameters.Add("IO_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var rows = new List<QAAuditObservationModel>();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(new QAAuditObservationModel
                    {
                        OBS_ID = QAText(reader, "OBS_ID"),
                        ENG_ID = QAText(reader, "ENG_ID"),
                        MEMO_NUMBER = QAText(reader, "MEMO_NUMBER"),
                        DRAFT_PARA_NO = QAText(reader, "DRAFT_PARA_NO"),
                        FINAL_PARA_NO = QAText(reader, "FINAL_PARA_NO"),
                        STATUS_ID = QAText(reader, "STATUS_ID"),
                        OBS_STATUS = QAText(reader, "OBS_STATUS"),
                        RISK_ID = QAText(reader, "RISK_ID"),
                        RISK_NAME = QAText(reader, "RISK_NAME"),
                        AMOUNT_INVOLVED = QANumber(reader, "AMOUNT_INVOLVED"),
                        NO_OF_INSTANCES = QANumber(reader, "NO_OF_INSTANCES")
                    });
                return rows;
            });
        }

        public QAObservationDetailsModel GetQAObservationDetails(long engagement, long observation)
        {
            var user = RequireQAUser();
            return ExecuteQARead("PKG_QA.P_GET_OBSERVATION_DETAILS", () =>
            {
                using var connection = DatabaseConnection();
                using var command = connection.CreateCommand();
                command.BindByName = true;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PKG_QA.P_GET_OBSERVATION_DETAILS";
                GuardAgainstDynamicSql(command);
                command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
                command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
                command.Parameters.Add("P_ENG_ID", OracleDbType.Int64).Value = engagement;
                command.Parameters.Add("P_OBS_ID", OracleDbType.Int64).Value = observation;
                command.Parameters.Add("IO_DETAILS", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                command.Parameters.Add("IO_AUDITEE_RESPONSE", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                command.Parameters.Add("IO_AUDITOR_RECOM", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                command.Parameters.Add("IO_HEAD_RECOM", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                command.Parameters.Add("IO_QA_RECOM", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                command.Parameters.Add("IO_QA_GIST", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var result = new QAObservationDetailsModel();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    result.Originals.Add(new QaOriginalObservation
                    {
                        Id = QAText(reader, "OBS_ID"), Heading = QAText(reader, "HEADINGS"),
                        SanitizedHtml = AIS.Services.ParaDisplayHtml.Sanitize(QAText(reader, "TEXT")),
                        Process = QAText(reader, "PROCESS"), SubProcess = QAText(reader, "SUB_PROCESS"),
                        Checklist = QAText(reader, "CHECK_LIST_DETAIL"),
                        Annexure = QAText(reader, "ANNEX_ID") is string annex ? "Annexure ID " + annex : "Not recorded",
                        Risk = QAText(reader, "SEVERITY") is string risk ? "Risk ID " + risk : "Not recorded",
                        Memo = QAText(reader, "MEMO_NUMBER"), DraftPara = QAText(reader, "DRAFT_PARA_NO"),
                        FinalPara = QAText(reader, "FINAL_PARA_NO"), Amount = QAText(reader, "AMOUNT_INVOLVED"),
                        Instances = QAText(reader, "NO_OF_INSTANCES")
                    });
                ReadQAChildren(reader, "REPLY", result.AuditeeResponses);
                ReadQAChildren(reader, "RECOMMENDATION", result.AuditorRecommendations);
                ReadQAChildren(reader, "HEAD_RECOM", result.HeadComments);
                ReadQAChildren(reader, "QA_RECOM", result.QualityRecommendations);
                ReadQAChildren(reader, "QA_GIST", result.QualityGists);
                return result;
            });
        }
        private static void ReadQAChildren(OracleDataReader reader, string column, List<string> values)
        {
            if (!reader.NextResult()) throw new InvalidOperationException("PKG_QA.P_GET_OBSERVATION_DETAILS returned an incomplete cursor contract.");
            while (reader.Read()) values.Add(QAText(reader, column));
        }
    }
}
