using AIS.Models;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;

namespace AIS.Controllers
{
    public partial class DBConnection
    {
        // Caller must enforce page/API permission. PKG_QA enforces session and data scope.
        public Dictionary<string, List<Dictionary<string, object>>> ReadQa(
            SessionUser user, string operation, long? cluster, long? period, long? engagement, long? observation)
        {
            if (user == null || user.UserEntityID != 113172 || string.IsNullOrWhiteSpace(user.SessionId))
                throw new UnauthorizedAccessException();
            var procedures = new Dictionary<string, string> {
                {"Clusters", "P_GET_AUDIT_CLUSTERS"}, {"Periods", "P_GET_AUDIT_PERIODS"},
                {"Engagements", "P_GET_ENGAGEMENTS"}, {"Staff", "P_GET_ELIGIBLE_STAFF"},
                {"Progress", "P_GET_EXERCISE_PROGRESS"}, {"Performance", "P_GET_STAFF_PERFORMANCE"},
                {"Coverage", "P_GET_CLUSTER_COVERAGE"}, {"Observations", "P_GET_OBSERVATIONS"},
                {"Details", "P_GET_OBSERVATION_DETAILS"}
            };
            if (!procedures.TryGetValue(operation, out var procedure)) throw new ArgumentException("Unknown QA operation.");
            try {
            using var connection = DatabaseConnection();
            using var command = connection.CreateCommand();
            command.BindByName = true;
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = "PKG_QA." + procedure;
            GuardAgainstDynamicSql(command);
            command.Parameters.Add("P_USER_ID", OracleDbType.Int32).Value = user.ID;
            command.Parameters.Add("P_SESSION_ID", OracleDbType.Varchar2).Value = user.SessionId;
            void Number(string name, long? value) => command.Parameters.Add(name, OracleDbType.Int64).Value = (object)value ?? DBNull.Value;
            if (operation == "Periods" || operation == "Engagements" || operation == "Progress" || operation == "Performance" || operation == "Coverage") Number("P_CLUSTER_ID", cluster);
            if (operation == "Engagements" || operation == "Progress" || operation == "Performance" || operation == "Coverage") Number("P_PERIOD_ID", period);
            if (operation == "Observations" || operation == "Details") Number("P_ENG_ID", engagement);
            if (operation == "Details") Number("P_OBS_ID", observation);
            var cursors = operation == "Details"
                ? new[] { "IO_DETAILS", "IO_AUDITEE_RESPONSE", "IO_AUDITOR_RECOM", "IO_HEAD_RECOM", "IO_QA_RECOM", "IO_QA_GIST" }
                : new[] { "IO_CURSOR" };
            foreach (var cursor in cursors) command.Parameters.Add(cursor, OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            var result = new Dictionary<string, List<Dictionary<string, object>>>();
            using var reader = command.ExecuteReader();
            for (int index = 0; index < cursors.Length; index++)
            {
                var rows = new List<Dictionary<string, object>>();
                result[cursors[index]] = rows;
                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();
                    for (int column = 0; column < reader.FieldCount; column++)
                                            {
                        var name = reader.GetName(column);
                        if (reader.IsDBNull(column)) { row[name] = null; continue; }
                        // NUMBER is transported as decimal text; never round identifiers through JS double.
                        if (reader.GetDataTypeName(column).Equals("Decimal", StringComparison.OrdinalIgnoreCase) || reader.GetDataTypeName(column).Equals("NUMBER", StringComparison.OrdinalIgnoreCase))
                            row[name] = reader.GetOracleDecimal(column).ToString();
                        else if (reader.GetDataTypeName(column).Equals("CLOB", StringComparison.OrdinalIgnoreCase))
                        { using var lob = reader.GetOracleClob(column); row[name] = lob.Value; }
                        else if (reader.GetDataTypeName(column).Equals("BLOB", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Binary QA evidence requires an authorized download endpoint.");
                        else row[name] = reader.GetValue(column);
                    }
                    rows.Add(row);
                }
                if (index < cursors.Length - 1 && !reader.NextResult()) throw new InvalidOperationException("Incomplete QA cursor contract.");
            }
            return result;
            }
            catch (OracleException exception)
            {
                // Global SystemErrorNotificationMiddleware records safe technical context and trace.
                // Do not attach Oracle arguments or the raw exception: these may contain session data.
                throw new InvalidOperationException($"DBConnection.ReadQa PKG_QA.{procedure} failed; Oracle code={exception.Number}; cluster={cluster}; period={period}; engagement={engagement}; observation={observation}. Identity/session arguments omitted. Verify package deployment, cursor contract and authorized scope.");
            }
        }
    }
}


