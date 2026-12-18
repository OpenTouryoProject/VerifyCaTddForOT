using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 受注詳細（照会・削除）と一覧からの遷移・復帰の E2E の土台（テスト仕様 1.1・1.2・1.4）。
    /// 31 回目の土台（OrdTfTestBase）に、詳細の読み取り・遷移・復帰・削除の確認ダイアログの補助を足す。
    /// </summary>
    public abstract class OrdTfDetailTestBase : OrdTfTestBase
    {
        protected const string MsgNotFound = "対象のデータは存在しません。";
        protected const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";
        protected const string MsgDeleteShipped = "出荷済の受注は削除できません。";
        protected const string MsgMissing = "商品マスタに無い商品の明細があります。";
        protected const string MsgLate = "納期遅延";
        protected const string Warn = "警告";

        protected static string MsgDeleted(int id) { return "受注 ID " + id + " を削除しました。"; }
        protected static string ConfirmText(int id) { return "受注 ID " + id + " を削除します。よろしいですか？"; }

        // ---------------------------------------------------------------- 一覧の準備

        protected void OpenAndSearch(string k)
        {
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
        }

        protected void ExpectCustomer(string customerId)
        {
            this.Eventually(() => Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[customerId]), "ddlCustomer");
        }

        /// <summary>受注に明細を 1 行足す（存在する商品の明細）</summary>
        protected int AddLine(int orderId)
        {
            int p = this.data.NewProduct(unitsInStock: 5);
            this.data.NewDetail(orderId, p, 10.00m, 1, 0f);
            return p;
        }

        // ---------------------------------------------------------------- 遷移（一覧 → 詳細。テスト仕様 1.2・1.4）

        /// <summary>一覧のセルを PostMessage で 1 回クリックする返事を用意する（位置はサーバの呼び出しの前に読む）。onText = セルの左端から 12 px（文字の上）、そうでなければセルの中央</summary>
        protected Action CellPress(int row, int col, bool onText)
        {
            AutomationElement grid = this.C("dgvOrderList");
            List<AutomationElement> hs = Ui.GridHeaderElements(grid);
            List<AutomationElement> rows = Ui.GridRowElements(grid, hs.Count);
            Assert.That(row, Is.LessThan(rows.Count), "（前提）一覧の行が足りない：" + row);
            Rectangle h = hs[col].BoundingRectangle;
            Rectangle r = rows[row].BoundingRectangle;
            // 受注 ID の列は右寄せ（31 回目の契約。幅 70 px。5 桁の文字は右端から約 3〜36 px）。CellContentClick は文字の上でしか起きないので、
            // 左端から 12 px・セルの中央では外れうる（段 2 の実測：12 px は外れ、中央は文字の端ぎりぎり）。右端から 15 px を押す。それ以外（T-2）の列は左寄せなので左端から 20 px
            Point p = new Point(onText ? h.X + h.Width - 15 : h.X + 20, r.Y + r.Height / 2);   // ID 以外の列は左寄せで、文字は左端から約 3 px 以降（左端から 20 px は文字の上）
            IntPtr hwnd = Ui.Hwnd(grid);
            return () => Ui.PostClick(hwnd, p);
        }

        /// <summary>受注 ID を選ぶ返事を用意する（受注 ID が一致する行の、先頭列の文字の上。決定 5）</summary>
        protected Action IdPress(int orderId)
        {
            int idx = this.OrderIds().IndexOf(Id(orderId));
            Assert.That(idx, Is.GreaterThanOrEqualTo(0), "（前提）一覧に無い受注 ID：" + orderId);
            return this.CellPress(idx, 0, true);
        }

        protected void ClickCell(int row, int col) { this.CellPress(row, col, false)(); }   // 受注 ID 以外のセルの文字の上

        /// <summary>
        /// 受注 ID を選んで、詳細へ遷移する（1.2 の遷移の待ち）。call = false は中継を通らない論理名（InProcess）のとき。
        /// expectDetail = false は、詳細が出ずに一覧へ戻る道（ERR-NOTFOUND）で、押すだけ。
        /// </summary>
        protected void OpenDetail(int orderId, bool expectDetail = true, bool call = true)
        {
            Action press = this.IdPress(orderId);
            int n = this.Proxy.Completed;
            press();
            if (!expectDetail)
            {
                if (call) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（詳細の読み込みがサーバを呼んでいない）");
                return;
            }
            this.UseWindow("OrdTfDetail");
            // 先に窓を待つ：クリックが遷移を起こさないこと（遷移しない）と、詳細がサーバを呼ばないこと（完了件数）を、落ち方で分ける
            Assert.That(() => this.App.UsableWindow("OrdTfDetail") != null, Is.True.After(30000, 100), "遷移しない：OrdTfDetail の窓が出ない");
            if (call) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（詳細の読み込みがサーバを呼んでいない）");
            this.C("lblOrderId");
            this.Eventually(() => this.T("lblOrderId"), Is.EqualTo(Id(orderId)), "lblOrderId（詳細の読み込みの終わりの印）");
            this.App.AssertNoDialog();
        }

        // ---------------------------------------------------------------- 復帰（詳細 → 一覧）

        /// <summary>一覧が操作できる窓として出て、詳細の窓が無く、一覧の最終の状態になるまで待つ（1.2 の復帰の待ち）</summary>
        protected void ExpectListShown()
        {
            this.UseWindow("OrdTfList");
            Assert.That(() => this.App.UsableWindow("OrdTfList") != null, Is.True.After(30000, 100), "復帰しない：OrdTfList の窓が出ない");
            Assert.That(() => this.App.UsableWindow("OrdTfDetail") == null, Is.True.After(10000, 100), "詳細の窓が操作できる窓として残っている");
            this.Eventually(() => this.T("lblTotalCount") ?? "", Does.Match(@"^全 \d+ 件$"), "一覧の lblTotalCount");
            this.Eventually(() => this.T("lblPageInfo") ?? "", Does.Match(@"^\d+ / \d+ ページ$"), "一覧の lblPageInfo");
            this.App.AssertNoDialog();
        }

        /// <summary>一覧へ戻るボタン。call = false は中継を通らない論理名（InProcess）のとき</summary>
        protected void Back(bool call = true)
        {
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnBack"));   // 詳細の窓が閉じる・隠れるので、戻りを待たない
            if (call) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（一覧の再検索）");
            this.ExpectListShown();
        }

        // ---------------------------------------------------------------- 削除の確認（テスト仕様 1.1）

        /// <summary>
        /// 削除を押し、確認ダイアログ（MessageBox）の本文とボタンを確かめて、はい／いいえを押す。
        /// はい：完了件数が増えるのを待つ（削除の要求）。いいえ：サーバを呼ばない（固定 2 秒を 1 回待って、完了件数が変わらない）。
        /// </summary>
        protected void Delete(int orderId, bool yes)
        {
            int n = this.Proxy.Completed;
            this.ButtonPress("btnMain1")();   // メッセージで押す（確認が UOC の中、つまり UIA の Invoke の中で開くので、Invoke で押すと閉じるまで確認が読めない。規約 37 回目の決定 1）
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(ConfirmText(orderId)), "確認ダイアログの本文");
            List<string> buttons = dlg.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .Select(b => b.Properties.AutomationId.ValueOrDefault ?? "").Where(x => x != "Close").OrderBy(x => x).ToList();   // タイトル バーの Close は数えない（実測：実クライアントの MessageBox の子孫に出る。テスト仕様 1.5）
            Assert.That(buttons, Is.EqualTo(new List<string> { "6", "7" }), "確認ダイアログのボタン（はい = 6・いいえ = 7）");
            ClientApp.PressDialogButton(dlg, yes ? "6" : "7");
            Assert.That(() => this.App.FindDialog() == null, Is.True.After(10000, 100), "確認ダイアログが閉じない");
            if (yes)
            {
                Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（削除の要求）");
            }
            else
            {
                Thread.Sleep(2000);   // 「何も起きない」の確かめ（固定で 1 回だけ。テスト仕様 1.5）
                Assert.That(this.Proxy.Completed, Is.EqualTo(n), "取り消したのに、サーバが呼ばれた");
            }
        }

        /// <summary>
        /// 削除の要求と、詳細の読み直しの間に、受注を消す（DEL-14・DEL-15。決定 8。テスト仕様 1.4）。
        /// 中継は、B層の応答を受けた後に HoldMs だけ止めて返す。確認の「はい」を押し、B層が削除の要求を処理し終えた印（Responded が +1）を
        /// 条件で待ち、応答がまだ止まっている（完了件数が増えていない）ことを Assert にしてから、受注を消す。固定の時間は待たない。
        /// </summary>
        protected void DeleteThenRemoveWhileHeld(int orderId)
        {
            int responded = this.Proxy.Responded;
            int completed = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            this.ButtonPress("btnMain1")();   // メッセージで押す（同上）
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(ConfirmText(orderId)), "確認ダイアログの本文");
            System.Threading.Tasks.Task.Run(() => { try { ClientApp.PressDialogButton(dlg, "6"); } catch (Exception) { } });   // 「はい」
            Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が削除の要求を処理し終えない（Responded が増えない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない（完了件数が先に増えた）");
            TestData.DeleteOrder(orderId);
            this.Proxy.HoldMs = 0;
        }

        // ---------------------------------------------------------------- 読み取り

        protected List<string[]> DetailRows()
        {
            var r = FlaUI.Core.Tools.Retry.WhileNull(() => Ui.GridRows(this.C("dgvDetailList")),
                TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            if (!r.Success) Assert.Fail("明細の行が読めない");
            return r.Result;
        }

        protected static readonly List<string> DetailHeaders =
            new List<string> { "商品名", "単価", "割引率", "価格", "数量", "在庫", "明細金額" };

        /// <summary>同じ種類の中の順を問わずに、共通メッセージ領域の行を比べる</summary>
        protected void ExpectMessagesAnyOrder(params string[] expected)
        {
            this.Eventually(() => this.Messages().OrderBy(x => x).ToList(), Is.EqualTo(expected.OrderBy(x => x).ToList()), "Messages()（順は問わない）");
        }

        /// <summary>elems が text に順に含まれなければ失敗。隣り合う要素の間の文字列の長さの最大を返す（D-2。区切りが空なら 0）</summary>
        protected static int MaxGap(string text, params string[] elems)
        {
            int pos = 0, max = 0;
            for (int i = 0; i < elems.Length; i++)
            {
                int idx = text.IndexOf(elems[i], pos, StringComparison.Ordinal);
                if (idx < 0) Assert.Fail("住所に要素が順に含まれない：" + elems[i] + "（住所 = " + text + "）");
                if (i > 0) max = Math.Max(max, idx - pos);
                pos = idx + elems[i].Length;
            }
            return max;
        }

        /// <summary>ExpectView の総ページ数の形が同じ「n / m ページ」</summary>
        protected static string Pg(int p, int m) { return PageInfoText(p, m); }
    }
}
