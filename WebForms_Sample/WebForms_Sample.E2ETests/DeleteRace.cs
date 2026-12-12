//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：DeleteRace
//* クラス日本語名  ：削除の止まった後・読み直しの前に受注を消す仕掛け（E2E の補助）
//*
//* 作成日時        ：2026/12/12
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/12  実装役            新規作成（OrdTfDetailCatchup。DB のロックの待ち行列で順番を作る）
//**********************************************************************************

using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// B層が削除を止めた後（ERR-CONFLICT・出荷済の ERR-BIZ）・詳細を読み直す前に、受注を消す仕掛け。
    /// 仕様：docs/spec/test3-testfirst-OrdTfDetailCatchup-webforms-tests.md の 1.2・1.4。
    /// 接続 T0 が受注の行の書き込みロックを持ち、B層の削除の最初の UPDLOCK の読みを待たせる。
    /// 接続 T2 の DELETE を B層の後ろの待ち行列に並べ、T0 のコミットの後、B層がロールバックした直後に T2 が受注を消す。
    /// </summary>
    internal sealed class DeleteRace : IDisposable
    {
        /// <summary>T0 が行う更新の種類</summary>
        public enum Mode
        {
            /// <summary>送料と RowVersion を更新する（他の利用者の更新。ERR-CONFLICT になる）</summary>
            Conflict,
            /// <summary>出荷日だけを設定する（RowVersion は変えない。出荷済の ERR-BIZ になる）</summary>
            Shipped,
        }

        /// <summary>B層の削除の要求の待ち（UPDLOCK の読み）</summary>
        private const string WaitB = "LCK_M_U";

        /// <summary>T2 の DELETE の待ちの種類（Orders に対する実測値。段 2 の探りで確かめた）</summary>
        private const string WaitT2 = "LCK_M_X";

        /// <summary>各待ちの上限（ミリ秒）。アプリの SQL のコマンド時間切れ（30 秒）より十分短くする</summary>
        private const int LimitMs = 5000;

        private readonly int orderId;
        private SqlConnection t0;
        private SqlTransaction tx0;
        private SqlConnection t2;
        private SqlConnection mon;
        private int spid0;
        private int spid2;
        private int spidB;
        private Task<int> removal;

        private DeleteRace(int orderId) { this.orderId = orderId; }

        /// <summary>T0 を開き、受注の行を更新して書き込みロックを持ったままにする</summary>
        public static async Task<DeleteRace> BeginAsync(int orderId, Mode mode)
        {
            DeleteRace r = new DeleteRace(orderId);
            try
            {
                r.mon = TestData.OpenConnection();
                r.t0 = TestData.OpenConnection();

                object rcsi = await Scalar(r.mon, "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()");
                if (Convert.ToInt32(rcsi) != 0)
                    Assert.Fail("仕掛けを組めない：データベースが RCSI（READ_COMMITTED_SNAPSHOT）になっている（読み直しが受注の消えるのを待たない）");

                r.spid0 = Convert.ToInt32(await Scalar(r.t0, "SELECT @@SPID"));
                r.tx0 = r.t0.BeginTransaction();
                string sql = mode == Mode.Conflict
                    ? "UPDATE Orders SET Freight = 99.00, RowVersion = RowVersion + 1 WHERE OrderID = @o"
                    : "UPDATE Orders SET ShippedDate = '2198-03-10' WHERE OrderID = @o";
                using (SqlCommand cmd = new SqlCommand(sql, r.t0, r.tx0))
                {
                    cmd.Parameters.AddWithValue("@o", orderId);
                    int n = await cmd.ExecuteNonQueryAsync();
                    Assert.That(n, Is.EqualTo(1), "仕掛けを組めない：T0 が受注 " + orderId + " を更新できなかった");
                }
                return r;
            }
            catch
            {
                r.Dispose();
                throw;
            }
        }

        /// <summary>B層の削除の要求が、T0 のロックを更新ロックで待つまで待つ（その接続を覚える）</summary>
        public async Task WaitForDeleteRequestAsync()
        {
            const string sql =
                "SELECT r.session_id FROM sys.dm_exec_requests r " +
                "JOIN sys.dm_exec_sessions s ON s.session_id = r.session_id " +
                "CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t " +
                "WHERE r.blocking_session_id = @b AND r.wait_type = '" + WaitB + "' " +
                "AND s.host_process_id = @pid AND t.text LIKE '%UPDLOCK%'";
            DateTime deadline = DateTime.Now.AddMilliseconds(LimitMs);
            int count = 0;
            while (true)
            {
                count = 0;
                using (SqlCommand cmd = new SqlCommand(sql, mon))
                {
                    cmd.Parameters.AddWithValue("@b", spid0);
                    cmd.Parameters.AddWithValue("@pid", AppHost.AppProcessId);
                    using (System.Data.Common.DbDataReader rd = await cmd.ExecuteReaderAsync())
                    {
                        while (await rd.ReadAsync()) { count++; spidB = Convert.ToInt32(rd.GetValue(0)); }
                    }
                }
                if (count == 1) return;
                if (DateTime.Now > deadline) break;
                await Task.Delay(50);   // 条件の確かめの間隔だけ（固定の時間を待って受注を消さない）
            }
            Assert.Fail("B層の削除の要求が受注の行ロックの更新ロック（" + WaitB + "）で待っていない（仕掛けが働かない。" +
                "該当する要求 " + count + " 件。T0 の接続 " + spid0 + "、アプリのプロセス " + AppHost.AppProcessId + "）");
        }

        /// <summary>T2 の DELETE を送り、B層の後ろの待ち行列に並んだことを確かめる</summary>
        public async Task QueueRemovalAsync()
        {
            t2 = TestData.OpenConnection();
            spid2 = Convert.ToInt32(await Scalar(t2, "SELECT @@SPID"));
            SqlCommand del = new SqlCommand("DELETE FROM Orders WHERE OrderID = @o", t2);
            del.CommandTimeout = 60;
            del.Parameters.AddWithValue("@o", orderId);
            removal = del.ExecuteNonQueryAsync();

            DateTime deadline = DateTime.Now.AddMilliseconds(LimitMs);
            string wait = null;
            int blocking = 0;
            while (true)
            {
                using (SqlCommand cmd = new SqlCommand("SELECT wait_type, blocking_session_id FROM sys.dm_exec_requests WHERE session_id = @s", mon))
                {
                    cmd.Parameters.AddWithValue("@s", spid2);
                    using (System.Data.Common.DbDataReader rd = await cmd.ExecuteReaderAsync())
                    {
                        wait = null; blocking = 0;
                        if (await rd.ReadAsync())
                        {
                            wait = rd.IsDBNull(0) ? null : rd.GetString(0);
                            blocking = Convert.ToInt32(rd.GetValue(1));
                        }
                    }
                }
                if (wait == WaitT2 && blocking == spidB) return;
                if (DateTime.Now > deadline) break;
                await Task.Delay(50);
            }
            Assert.Fail("T2 の削除が B層の接続の後ろに並んでいない（仕掛けが働かない）。期待：待ち " + WaitT2 + "・待たせている接続 " + spidB +
                "。実際：待ち " + (wait ?? "なし") + "・待たせている接続 " + blocking);
        }

        /// <summary>T0 が明細を消してコミットする。T2 が受注を 1 行消すまで待つ</summary>
        public async Task ReleaseAsync()
        {
            using (SqlCommand cmd = new SqlCommand("DELETE FROM [Order Details] WHERE OrderID = @o", t0, tx0))
            {
                cmd.Parameters.AddWithValue("@o", orderId);
                await cmd.ExecuteNonQueryAsync();
            }
            tx0.Commit();
            tx0 = null;

            Task done = await Task.WhenAny(removal, Task.Delay(LimitMs));
            if (done != removal) Assert.Fail("T2 の削除が " + LimitMs + " ミリ秒で終わらない（B層がロックを手放していない）");
            Assert.That(await removal, Is.EqualTo(1), "T2 が受注を 1 行消せなかった（B層がロックを手放した後に受注が残っていない）");
        }

        public void Dispose()
        {
            try { if (tx0 != null) { tx0.Rollback(); tx0 = null; } } catch (Exception) { }
            try
            {
                if (removal != null && !removal.IsCompleted) removal.Wait(10000);
            }
            catch (Exception) { }
            if (t2 != null) t2.Dispose();
            if (t0 != null) t0.Dispose();
            if (mon != null) mon.Dispose();
        }

        private static async Task<object> Scalar(SqlConnection cn, string sql)
        {
            using (SqlCommand cmd = new SqlCommand(sql, cn)) return await cmd.ExecuteScalarAsync();
        }
    }
}
