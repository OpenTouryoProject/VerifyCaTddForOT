using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 出荷ステータス更新ダイアログ（SC-ORD-04）と、一覧・詳細からの呼び出しの E2E の土台（テスト仕様 OrdTfShipCase5 の 2 章・8 章）。
    /// 一覧の土台（OrdTfTestBase）・詳細の土台（OrdTfDetailTestBase）に、ダイアログを開く・読む・閉じる補助と、共通の受注（Es）を足す。
    /// </summary>
    public abstract class OrdTfShipTestBase : OrdTfDetailTestBase
    {
        protected const string ScrList = "OrdTfList", ScrDetail = "OrdTfDetail", ScrShip = "OrdTfShip";
        protected const string MsgShort = "在庫が不足しています：";
        protected const string MsgBeforeOrder = "出荷日は受注日以降を指定してください。";
        protected const string ConfirmCancelText = "出荷を取り消し、在庫を戻します。よろしいですか？";

        /// <summary>今の元画面の窓の AutomationId（OrdTfList・OrdTfDetail）。ダイアログが閉じた後に UseWindow で戻す先</summary>
        protected string parent = ScrList;

        /// <summary>E2E の共通の受注（テスト仕様 2.3）。P1 は先に作り名前の目印 M、P2 は後に作り目印 A（名前の昇順は P2、P1）</summary>
        protected sealed class Es
        {
            public string K;
            public int O, S0, S1, P1, P2;
            public string P1Name { get; set; }
            public string P2Name { get; set; }
        }

        protected static string Today() { return DateTime.Today.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture); }

        protected static string MsgUpdated(int id) { return "受注 ID " + id + " の出荷情報を更新しました。"; }
        protected static string MsgCancelled(int id) { return "受注 ID " + id + " の出荷を取り消しました。"; }

        /// <summary>
        /// Es（未出荷：P1 在庫 10・P2 在庫 5・送料 12.50）／Es 不足（P2 在庫 1）／Es 出荷済（出荷日 2198/04/05・送料 7.25・P1 在庫 7・P2 在庫 3）。
        /// 受注日 2198/03/01・要求納期 2198/12/31・配送業者 S0。明細は P1（数量 3）・P2（数量 2）。単価 10.00・割引 0
        /// </summary>
        protected Es NewEs(bool shipped = false, bool shortage = false, string k = null)
        {
            Es e = new Es();
            e.K = k ?? this.NewCustomerK();
            e.S0 = this.data.NewShipper(mark: 'S');
            e.S1 = this.data.NewShipper(mark: 'T');
            e.P1 = this.data.NewProduct(unitsInStock: shipped ? 7 : 10, mark: 'M', unitPrice: 10m);
            e.P2 = this.data.NewProduct(unitsInStock: shortage ? 1 : (shipped ? 3 : 5), mark: 'A', unitPrice: 10m);
            e.P1Name = this.data.ProductNames[e.P1];
            e.P2Name = this.data.ProductNames[e.P2];
            e.O = this.data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shippedDate: shipped ? (DateTime?)new DateTime(2198, 4, 5) : null, shipVia: e.S0, freight: shipped ? 7.25m : 12.50m,
                shipName: "TfShip", shipAddress: "TfAddr", shipCity: "TfCity", shipCountry: "TfLand");
            this.data.NewDetail(e.O, e.P1, 10.00m, 3, 0f);
            this.data.NewDetail(e.O, e.P2, 10.00m, 2, 0f);
            return e;
        }

        /// <summary>明細なしの受注（同じ顧客。ほかの受注の行として一覧に出るだけ）</summary>
        protected int NewPlainOrder(string k, DateTime? shipped = null, DateTime? orderDate = null)
        {
            return this.data.NewOrder(customerId: k, orderDate: orderDate ?? new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shippedDate: shipped, freight: 0m);
        }

        // ---------------------------------------------------------------- 開く・閉じる

        protected void OpenList(string k) { this.OpenAndSearch(k); this.parent = ScrList; }

        /// <summary>一覧の o の行の操作列（10 番目）のボタンを押す返事（位置は、サーバの呼び出しの前に読む。見出しの 10 番目と行の矩形から）</summary>
        protected Action ShipButtonPress(int o)
        {
            AutomationElement grid = this.C("dgvOrderList");
            List<AutomationElement> hs = Ui.GridHeaderElements(grid);
            Assert.That(hs.Count, Is.GreaterThanOrEqualTo(10), "要素が無い：操作列（10 番目の見出し）");
            List<AutomationElement> rows = Ui.GridRowElements(grid, hs.Count);
            int idx = this.OrderIds().IndexOf(Id(o));
            Assert.That(idx, Is.GreaterThanOrEqualTo(0), "（前提）一覧に無い受注 ID：" + o);
            Rectangle h = hs[9].BoundingRectangle, r = rows[idx].BoundingRectangle;
            Assert.That(h.IsEmpty || r.IsEmpty, Is.False, "押せない：操作列のセルの位置が読めない");
            IntPtr hwnd = Ui.Hwnd(grid);
            Point p = new Point(h.X + h.Width / 2, r.Y + r.Height / 2);
            return () => Ui.PostClick(hwnd, p);
        }

        /// <summary>一覧の o の行の操作列の文字（読めなければ null）</summary>
        protected string ShipCellText(int o)
        {
            List<string[]> rows = this.Rows();
            int idx = this.OrderIds().IndexOf(Id(o));
            if (idx < 0 || rows[idx].Length < 10) return null;
            return rows[idx][9];
        }

        /// <summary>ダイアログの窓（操作できるもの。出荷ダイアログは所有された窓なので、デスクトップ直下と、最上位の窓の子孫を探す）</summary>
        protected void WaitShipOpen(int o)
        {
            Assert.That(() => this.App.UsableWindow(ScrShip) != null, Is.True.After(30000, 100), "ダイアログが出ない：" + ScrShip + " の窓");
            this.UseWindow(ScrShip);
            this.C("lblShipOrderId");
            this.Eventually(() => this.T("lblShipOrderId"), Is.EqualTo(Id(o)), "lblShipOrderId（ダイアログの読み込みの終わりの印）");
            this.App.AssertNoDialog();
        }

        protected void OpenShipFromList(int o)
        {
            this.parent = ScrList;
            Action press = this.ShipButtonPress(o);
            int n = this.Proxy.Completed;
            press();
            this.WaitShipOpen(o);
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（ダイアログの初期表示がサーバを呼んでいない）");
        }

        /// <summary>詳細（開いてある）の btnShip を押してダイアログを開く</summary>
        protected void OpenShipFromDetail(int o)
        {
            this.parent = ScrDetail;
            Action press = this.ButtonPress("btnShip");
            int n = this.Proxy.Completed;
            press();
            this.WaitShipOpen(o);
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（ダイアログの初期表示がサーバを呼んでいない）");
        }

        /// <summary>一覧から検索 → 詳細を開く（受注 ID のリンク）</summary>
        protected void OpenDetailOf(string k, int o)
        {
            this.OpenAndSearch(k);
            this.Eventually(() => this.OrderIds().Contains(Id(o)), Is.True, "一覧に受注がある");
            this.OpenDetail(o);
            this.parent = ScrDetail;
        }

        /// <summary>ダイアログが閉じる（操作できる窓も、所有された窓の探しにも無い）。閉じたら元画面の窓に切り替える</summary>
        protected void ExpectShipClosed(bool expectParent = true, int completedBefore = -1)
        {
            Assert.That(() => this.App.UsableWindow(ScrShip) == null && this.App.Window(ScrShip) == null, Is.True.After(15000, 100), "ダイアログが閉じない：" + ScrShip);
            // 閉じた後の元画面の再読み込み（B層の呼び出し）の完了を待つ（古い画面を読んで通らないように。テスト仕様 2.3）
            if (completedBefore >= 0) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(completedBefore + 1).After(15000, 100), "元画面の再読み込みの完了件数が増えない");
            if (expectParent)
            {
                this.UseWindow(this.parent);
                Assert.That(() => this.App.UsableWindow(this.parent) != null, Is.True.After(30000, 100), "元画面が操作できる窓として出ない：" + this.parent);
            }
            this.App.AssertNoDialog();
        }

        protected void PressClose() { this.ButtonPress("btnClose")(); }

        /// <summary>ダイアログの btnMain1・btnMain2 を押す（メッセージで。確定の成功は窓が閉じるので戻りを待たない）</summary>
        protected void PressMain(string id) { this.ButtonPress(id)(); }

        // ---------------------------------------------------------------- 読み取り（ダイアログ）

        protected void Fill(string date, string viaText, string freight)
        {
            if (date != null) this.SetText("txtShippedDate", date);
            if (viaText != null) this.SelectCombo("ddlShipVia", viaText);
            if (freight != null) this.SetText("txtFreight", freight);
        }

        /// <summary>確定の入力：出荷日 2198/05/01・配送業者 S1・送料 20</summary>
        protected void FillOk(Es e) { this.Fill("2198/05/01", this.data.ShipperNames[e.S1], "20"); }

        protected List<string> ShipErrors()
        {
            return new List<string> { this.T("lblShippedDateError") ?? "", this.T("lblShipViaError") ?? "", this.T("lblFreightError") ?? "" };
        }

        protected List<string[]> StockRows()
        {
            var r = FlaUI.Core.Tools.Retry.WhileNull(() => Ui.GridRows(this.C("dgvStockList")), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            if (!r.Success) Assert.Fail("内訳の行が読めない");
            return r.Result;
        }

        protected static decimal Num(string s)
        {
            decimal d;
            Assert.That(decimal.TryParse((s ?? "").Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out d), Is.True, "数値として読めない：" + s);
            return d;
        }

        /// <summary>未出荷のモードの表示（SW-08 の共通部分）。内訳の 2 行は P2（A）、P1（M）の順</summary>
        protected void ExpectUnshippedView(Es e, string status = "未出荷")
        {
            this.Eventually(() => this.T("lblShipStatus"), Is.EqualTo(status), "lblShipStatus");
            Assert.That(this.T("lblShipRequiredDate"), Is.EqualTo("2198/12/31"), "lblShipRequiredDate");
            Assert.That(this.T("txtShippedDate"), Is.EqualTo(Today()), "txtShippedDate（今日）");
            Assert.That(Ui.ComboSelected(this.C("ddlShipVia")), Is.EqualTo(this.data.ShipperNames[e.S0]), "ddlShipVia");
            Assert.That(Num(this.T("txtFreight")), Is.EqualTo(12.5m), "txtFreight");
            Assert.That(this.T("btnMain1"), Is.EqualTo("出荷確定"), "btnMain1 のキャプション");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
            Assert.That(this.IsEnabled("btnMain2"), Is.False, "btnMain2 の活性");
        }

        // ---------------------------------------------------------------- 確認（取消）

        /// <summary>btnMain2 を押し、確認の本文とボタン（はい 6・いいえ 7 の 2 つ）を確かめ、はい／いいえを押す。閉じるのを待つ</summary>
        protected void ConfirmCancel(bool yes, Action beforeAnswer = null)
        {
            this.ButtonPress("btnMain2")();
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(ConfirmCancelText), "確認ダイアログの本文");
            List<string> buttons = dlg.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .Select(b => b.Properties.AutomationId.ValueOrDefault ?? "").Where(x => x != "Close").OrderBy(x => x).ToList();
            Assert.That(buttons, Is.EqualTo(new List<string> { "6", "7" }), "確認ダイアログのボタン（はい = 6・いいえ = 7）");
            if (beforeAnswer != null) beforeAnswer();
            ClientApp.PressDialogButton(dlg, yes ? "6" : "7");
            Assert.That(() => this.App.FindDialog() == null, Is.True.After(10000, 100), "確認ダイアログが閉じない");
        }

        // ---------------------------------------------------------------- 元画面の読み取り（ダイアログが開いている間は元画面が無効）

        /// <summary>元画面（有効かを問わない）の要素。ダイアログは元画面の子孫にいるので、ダイアログの部分木の要素は除く（最初の Window の祖先が元画面のもの。テスト仕様 2.3）</summary>
        private static AutomationElement FindOwn(Window top, string id, string ownerId)
        {
            foreach (AutomationElement c in top.FindAllDescendants(cf => cf.ByAutomationId(id)))
            {
                try
                {
                    AutomationElement p = c.Parent;
                    while (p != null && p.Properties.ControlType.ValueOrDefault != ControlType.Window) p = p.Parent;
                    if (p != null && p.Properties.AutomationId.ValueOrDefault == ownerId) return c;
                }
                catch (Exception) { }
            }
            return null;
        }

        protected AutomationElement PC(string id)
        {
            AutomationElement e = null;
            Assert.That(() => { Window w = this.App.Window(this.parent); e = w == null ? null : FindOwn(w, id, this.parent); return e != null; }, Is.True.After(10000, 100), "要素が無い（元画面）：" + id);
            return e;
        }

        /// <summary>一覧の共通メッセージ領域を（種類：文言）で。順は問わない</summary>
        protected void ExpectMessagesAny(params string[] expected) { this.ExpectMessagesAnyOrder(expected); }

        // ---------------------------------------------------------------- DB の確認

        protected static void ExpectDb(int o, DateTime? shipped, decimal? freight, int rowVersion, int? shipVia = null)
        {
            TestData.OrderRow r = TestData.GetOrder(o);
            Assert.That(r.ShippedDate, Is.EqualTo(shipped), "DB の ShippedDate");
            if (freight.HasValue) Assert.That(r.Freight, Is.EqualTo(freight.Value), "DB の Freight");
            Assert.That(r.RowVersion, Is.EqualTo(rowVersion), "DB の RowVersion");
            if (shipVia.HasValue) Assert.That(r.ShipVia, Is.EqualTo(shipVia.Value), "DB の ShipVia");
        }

        protected static void ExpectStock(Es e, int p1, int p2)
        {
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(p1), "P1 の在庫");
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(p2), "P2 の在庫");
        }

        /// <summary>固定 2 秒を 1 回待ってから、中継の受信件数を確かめる（積まれた 2 回目が後から送られるのを見落とさない）</summary>
        protected void ExpectReceived(int expected, string message)
        {
            Thread.Sleep(2000);
            Assert.That(this.Proxy.Received, Is.EqualTo(expected), message);
        }

        /// <summary>ダイアログの ACCESS ログの行（画面 screen・矢印 arrow・コントロール名 ctl）の数</summary>
        protected int LogCount(AccessMark mark, string screen, string arrow, string ctl)
        {
            return this.AccessLines(mark, screen, arrow, c => c == ctl).Count;
        }

        // ---------------------------------------------------------------- 保持したページが無くなる道（テスト仕様 OrdTfShipPageCase5 の 4 章）

        /// <summary>盤面：K の受注 41 件（Ids[i - 1] が i 番目。受注日 = 2198/01/01 + i 日）・商品 P・配送業者 S0。i = 1 に P の明細 1 行</summary>
        protected sealed class PgBoard
        {
            public string K;
            public List<int> Ids;
            public int P, S0;
        }

        /// <summary>41 件（3 ページ。最後のページは i = 1 の 1 件）。shipped なら i = 1 を出荷済にする（取消が活性）</summary>
        protected PgBoard NewPgBoard(bool shipped)
        {
            PgBoard b = new PgBoard();
            b.K = this.NewCustomerK();
            b.Ids = this.data.NewOrdersSequence(b.K, 41, new DateTime(2198, 1, 1));
            b.S0 = this.data.NewShipper(mark: 'S');
            b.P = this.data.NewProduct(unitsInStock: 10, mark: 'M', unitPrice: 10m);
            this.data.NewDetail(b.Ids[0], b.P, 10.00m, 1, 0f);
            if (shipped) TestData.SetShippedDate(b.Ids[0], new DateTime(2198, 4, 5));
            return b;
        }

        /// <summary>i 番目の受注を新しい順（i の降順）で topI から bottomI まで</summary>
        protected static List<int> PgRange(PgBoard b, int topI, int bottomI)
        {
            List<int> l = new List<int>();
            for (int i = topI; i >= bottomI; i--) l.Add(b.Ids[i - 1]);
            return l;
        }

        /// <summary>一覧を開いて K で検索 → 最後のページ（3 / 3・全 41 件・i = 1 の 1 行）。削除の前に、戻りの確かめと同じ要素を既存の画面で読む</summary>
        protected void OpenLastPage(PgBoard b)
        {
            this.OpenList(b.K);
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(41));
            this.LastPage();
            this.ExpectView(PageInfoText(3, 3), 3, null, TotalText(41));
            this.ExpectRows(new[] { b.Ids[0] });
        }

        /// <summary>確定の入力（出荷日 2198/05/01・配送業者 S0・送料は触らない）</summary>
        protected void PgFill(PgBoard b) { this.Fill("2198/05/01", this.data.ShipperNames[b.S0], null); }

        /// <summary>戻った一覧：最終ページ（2 / 2・txtPageNo 2・全 40 件）・検索条件の入力欄が K・行・メッセージ・ダイアログが残っていない</summary>
        protected void ExpectLanded(PgBoard b, IEnumerable<int> rows, params string[] messages)
        {
            this.UseWindow(ScrList);
            this.ExpectCustomer(b.K);
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(40));
            this.ExpectRows(rows);
            this.ExpectMessages(messages);
            Assert.That(() => this.App.UsableWindow(ScrShip) == null && this.App.Window(ScrShip) == null, Is.True.After(10000, 100), "ダイアログが残っていない");
        }

        /// <summary>戻った一覧の後の確かめ。「前へ」：1 ページ目（保持したページ番号が最終ページ）。「復帰」：K の受注を 20 件足し、画面の先頭行（i = 21）の詳細を開いて戻る</summary>
        protected void ExpectAfter(PgBoard b, string kind)
        {
            if (kind == "前へ")
            {
                this.PrevPage();
                this.ExpectView(PageInfoText(1, 2), 1, null, TotalText(40));
                this.ExpectRows(PgRange(b, 41, 22));
                this.ExpectMessages();
                return;
            }
            Assert.That(kind, Is.EqualTo("復帰"), "（前提）kind");
            this.data.NewOrdersSequence(b.K, 20, new DateTime(2198, 3, 1));
            this.OpenDetail(b.Ids[20]);
            this.Back();
            this.ExpectCustomer(b.K);
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(60));
            this.ExpectRows(PgRange(b, 41, 22));
            this.ExpectMessages();
        }
    }
}
