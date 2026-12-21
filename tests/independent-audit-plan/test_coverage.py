"""Run the actual coverage view on SQLite with adapters for Oracle date syntax."""
import pathlib
import sqlite3
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2] / "AIS/Docs/sql/independent-audit-plan"


class Coverage(unittest.TestCase):
    def setUp(self):
        db = self.db = sqlite3.connect(":memory:")
        db.row_factory = sqlite3.Row
        db.create_function("trunc", 2, lambda d, _: d[:4]+"-01-01" if d else None)
        db.create_function("add_months", 2, lambda d, m: str(int(d[:4])+m//12)+d[4:] if d and m else None)
        db.executescript("""
          create table ap_cycle(cycle_id,office,plan_year,cutoff,basis);
          create table t_auditee_entities(entity_id,name,type_id,risk_id,size_id,auditby_id,auditable);
          create table ap_rule(cycle_id,rule_id,stage,entity_type,risk_id,size_id,entity_id,years_gap,audit_days,staff);
          create table ap_history(entity_id,source_key,outcome,as_of_date,audit_start,audit_end,op_start,op_end,team_name);
          create table ap_override(cycle_id,entity_id,pick,original_position,reason,maker);
          insert into ap_cycle values(1,10,2027,'2026-12-31','MONTH');
          insert into t_auditee_entities values(20,'Branch',6,2,3,10,'Y'),(21,'Other',6,2,3,11,'Y'),(22,'Inactive',6,2,3,10,'N');
          insert into ap_rule values(1,7,'APPROVED',6,2,3,null,2,7,3);
        """)
        sql = (ROOT/"02_coverage.sql").read_text().split("as\nwith universe",1)[1].split(";")[0]
        sql = sql.replace("extract(year from due_date)", "cast(substr(due_date,1,4) as integer)")
        db.execute("create view ap_coverage as with universe"+sql)

    def history(self, status="COMPLETED", year=2025, cutoff="2026-12-31"):
        self.db.execute("insert into ap_history values(20,?,?,?,?,?,?,?,?)",
                        (str(year)+status,status,cutoff,f"{year}-04-01",f"{year}-04-12",
                         f"{year}-01-01",f"{year}-03-31","Team"))

    def check(self,state,pick=0,blocked=0):
        rows = self.db.execute("select * from ap_coverage").fetchall()
        self.assertEqual(len(rows),1)
        r = rows[0]
        self.assertEqual((r["entity_id"],r["coverage_state"],r["final_pick"],r["blocked"],r["person_days"]),
                         (20,state,pick,blocked,21*pick))
        return r

    def test_frequency(self):
        self.check("VERIFY",blocked=1)
        self.history(year=2024)
        self.check("OVERDUE",1)
        self.history()
        self.assertEqual(self.check("DUE",1)["due_date"],"2027-04-12")
        self.db.execute("update ap_cycle set basis='YEAR'")
        self.assertEqual(self.check("DUE",1)["due_date"],"2027-01-01")
        self.history(year=2026)
        self.check("NOT_DUE")
        self.db.execute("update ap_rule set years_gap=1")
        self.check("DUE",1)

    def test_current_work(self):
        self.history("EXCLUDED")
        self.check("VERIFY",blocked=1)
        self.history("NEVER")
        self.check("FIRST",1)
        self.history("PLANNED")
        self.check("PLANNED")
        self.history("ACTIVE")
        self.check("IN_PROGRESS")
        self.history("UNKNOWN")
        self.check("VERIFY",blocked=1)

    def test_rules(self):
        self.history()
        self.db.execute("insert into ap_rule values(1,8,'APPROVED',6,2,3,20,1,4,1)")
        self.check("CONFLICT",blocked=1)
        self.db.execute("update ap_rule set stage='DECLINED'")
        self.check("NO_RULE",blocked=1)
        self.db.execute("insert into ap_override values(1,20,0,'NO_RULE','declined',23)")
        self.check("NO_RULE")

    def test_exceptions(self):
        self.history()
        self.history(year=2026,cutoff="2027-01-01")
        self.check("DUE",1)
        self.db.execute("insert into ap_override values(1,20,0,'DUE','defer',23)")
        self.assertEqual(self.check("DUE")["auto_pick"],1)
        self.history("ACTIVE")
        self.check("IN_PROGRESS",blocked=1)

    def test_duplicate_or_disordered_history(self):
        self.history()
        self.history(year=2024)
        self.db.execute("update ap_history set op_end='2023-01-01' where audit_end='2025-04-12'")
        self.check("VERIFY",blocked=1)
        self.db.execute("update ap_history set audit_end='2025-04-12'")
        self.check("VERIFY",blocked=1)


if __name__ == "__main__":
    unittest.main()
