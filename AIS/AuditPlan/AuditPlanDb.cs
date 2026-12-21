using System;
using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace AIS.AuditPlan;

public sealed class PlanInput
{
    public int Office { get; set; }
    public int Year { get; set; }
    public int Revision { get; set; }
    public string Decision { get; set; }
    public int? Target { get; set; }
    public string Note { get; set; }
    public DateTime? Cutoff { get; set; }
    public string Basis { get; set; }
    public int? Capacity { get; set; }
    public int? EntityType { get; set; }
    public int? Risk { get; set; }
    public int? Size { get; set; }
    public int? Entity { get; set; }
    public int? Gap { get; set; }
    public int? Days { get; set; }
    public int? Staff { get; set; }
}

public sealed record Assessment(int Office, int Year, DataSet Data);

// Dedicated login. Never fall back to the IAS application connection.
public sealed class AuditPlanDb(string connectionString, int pp, int loginOffice, int role)
{
    private static void Param(OracleCommand cmd, string key, object value,
                              OracleDbType type = OracleDbType.Int32)
    {
        cmd.Parameters.Add("p_" + key, type).Value = value ?? DBNull.Value;
    }

    private OracleCommand Command(OracleConnection connection, string method, int office, int year)
    {
        var cmd = connection.CreateCommand();
        cmd.BindByName = true;
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.CommandText = "PKG_AP." + method;
        Param(cmd, "pp", pp);
        Param(cmd, "login", loginOffice);
        Param(cmd, "role", role);
        Param(cmd, "office", office);
        Param(cmd, "year", year);
        return cmd;
    }

    public Assessment Read(int office, int year)
    {
        using var connection = new OracleConnection(connectionString);
        connection.Open();
        using var tx = connection.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = Command(connection, "DASHBOARD", office, year);
        foreach (var name in new[] { "offices", "cycle", "rules", "rows", "events" })
            cmd.Parameters.Add("p_" + name, OracleDbType.RefCursor).Direction = ParameterDirection.Output;
        using var adapter = new OracleDataAdapter(cmd);
        var data = new DataSet();
        adapter.Fill(data);
        tx.Commit();
        return new Assessment(office, year, data);
    }

    public void Apply(PlanInput input)
    {
        using var connection = new OracleConnection(connectionString);
        connection.Open();
        using var tx = connection.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = Command(connection, "ACT", input.Office, input.Year);
        Param(cmd, "rev", input.Revision);
        Param(cmd, "action", input.Decision, OracleDbType.Varchar2);
        Param(cmd, "id", input.Target);
        Param(cmd, "note", input.Note, OracleDbType.Varchar2);
        Param(cmd, "cutoff", input.Cutoff, OracleDbType.Date);
        Param(cmd, "basis", input.Basis, OracleDbType.Varchar2);
        Param(cmd, "capacity", input.Capacity);
        Param(cmd, "type", input.EntityType);
        Param(cmd, "risk", input.Risk);
        Param(cmd, "size", input.Size);
        Param(cmd, "entity", input.Entity);
        Param(cmd, "gap", input.Gap);
        Param(cmd, "days", input.Days);
        Param(cmd, "staff", input.Staff);
        var ok = cmd.Parameters.Add("p_ok", OracleDbType.Int32);
        ok.Direction = ParameterDirection.Output;
        cmd.ExecuteNonQuery();
        if (ok.Value?.ToString() != "1")
            throw new InvalidOperationException("Unconfirmed planning action.");
        tx.Commit();
    }
}
