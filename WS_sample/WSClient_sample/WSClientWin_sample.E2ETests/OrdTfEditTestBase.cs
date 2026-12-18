//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）E2E テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEditTestBase
//* クラス日本語名  ：受注詳細（登録・編集）の E2E の土台
//*
//* 作成日時        ：2026/12/15
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/15  実装役            新規作成（テスト仕様 OrdTfEditCase5 の 1.2・5.2：読み書きの補助・データの準備・送信中の 2 回目の操作の型）
//**********************************************************************************

using System;
using System.Collections.Generic;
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
    /// 受注詳細（登録・編集）の E2E の土台（テスト仕様 OrdTfEditCase5 の 1.2 の補助・4 章の前提の略称）。
    /// 31・32 回目の土台（OrdTfTestBase・OrdTfDetailTestBase）を継承する。画面の要素の名前は 2.1 の表。
    /// </summary>
    public abstract class OrdTfEditTestBase : OrdTfDetailTestBase
    {
        // ---------------------------------------------------------------- 明細（編集できる DataGridView。dgvLines。テスト仕様 OrdTfEditGridCase5 の 1.2 の読み替え）

        /// <summary>列の番号（SC-ORD-03-I16 の列の順）</summary>
        protected const int ColProduct = 0, ColUnit = 1, ColDiscount = 2, ColPrice = 3, ColQuantity = 4, ColStock = 5, ColAmount = 6, ColRemove = 7;
        private static readonly string[] LineIdPrefixes = { "ddlLineProduct", "txtLineUnitPrice", "txtLineDiscount", "lblLinePrice", "txtLineQuantity", "lblLineStock", "lblLineAmount", "cmdLineRemove" };

        /// <summary>35 の行ごとのコントロールの名前（例 txtLineQuantity2）を、表の（行・列）に読み替える。明細の名前でなければ false</summary>
        protected static bool TryLineId(string id, out int row, out int col)
        {
            row = 0; col = -1;
            for (int i = 0; i < LineIdPrefixes.Length; i++)
            {
                string p = LineIdPrefixes[i];
                if (id != null && id.StartsWith(p, StringComparison.Ordinal) && int.TryParse(id.Substring(p.Length), out row)) { col = i; return true; }
            }
            return false;
        }

        protected AutomationElement LinesGrid() { return base.C("dgvLines"); }

        protected List<AutomationElement> LineRowEls() { return Ui.EditGridRows(this.LinesGrid()); }

        /// <summary>行 row（1 始まり）の列 col のセル。無ければ「要素が無い」で失敗</summary>
        protected AutomationElement LineCellEl(int row, int col)
        {
            AutomationElement cell = null;
            Assert.That(() =>
            {
                List<AutomationElement> rows = this.LineRowEls();
                if (row < 1 || row > rows.Count) return false;
                List<AutomationElement> cells = Ui.EditGridCells(rows[row - 1]);
                if (col >= cells.Count) return false;
                cell = cells[col];
                return true;
            }, Is.True.After(10000, 100), "要素が無い：明細の行 " + row + " の列 " + col);
            return cell;
        }

        protected string LineText(int row, int col) { return Ui.CellText(this.LineCellEl(row, col)) ?? ""; }

        /// <summary>明細の名前（35 の ddlLineProduct1 など）ならセルの文字、それ以外は 31 回目の読み方</summary>
        protected new string T(string id)
        {
            int row, col;
            if (TryLineId(id, out row, out col)) return this.LineText(row, col);
            return base.T(id);
        }

        protected new AutomationElement C(string id)
        {
            int row, col;
            if (TryLineId(id, out row, out col)) return this.LineCellEl(row, col);
            return base.C(id);
        }

        /// <summary>表の下の違反の文（pnlLinesError の lblLinesError<k> のうち、空でないもの。決定 A-2）</summary>
        protected List<string> LineErrors()
        {
            AutomationElement pnl = base.C("pnlLinesError");
            return Ui.FindByPrefix(pnl, "lblLinesError").Select(e => Ui.Text(e) ?? "").Where(t => t != "").ToList();
        }

        protected void ExpectNoLineErrors() { this.Eventually(() => this.LineErrors().Count, Is.EqualTo(0), "表の下の違反が 0 件"); }

        /// <summary>利用者に近い経路で入れる（1.2 の TypeUser）：セルを Invoke → 編集コントロールの SetValue → Enter。編集が残っていても抜けない（呼び出し側が読んだ後に EscapeEdit）</summary>
        protected void TypeUser(int row, int col, string text)
        {
            AutomationElement cell = this.LineCellEl(row, col);
            AutomationElement ed = Ui.EnterEdit(this.LinesGrid(), cell, FlaUI.Core.Definitions.ControlType.Edit);
            Assert.That(ed, Is.Not.Null, "編集コントロールが出ない（セルを Invoke しても編集に入れない）：行 " + row + " 列 " + col);
            ed.Patterns.Value.Pattern.SetValue(text);
            Ui.PostReturn(Ui.Hwnd(ed));   // 待ちは呼び出し側が、終わりの状態（値・表の下の違反）を条件で待つ（固定の待ちを使わない）
        }

        /// <summary>編集が残っていれば Esc で抜ける（TypeUser の後、期待を読んだ後に呼ぶ）</summary>
        protected void EscapeEdit()
        {
            AutomationElement ed = Ui.FindEditControl(this.LinesGrid(), FlaUI.Core.Definitions.ControlType.Edit);
            if (ed == null) ed = Ui.FindEditControl(this.LinesGrid(), FlaUI.Core.Definitions.ControlType.ComboBox);
            if (ed != null) Ui.PostEscape(Ui.Hwnd(ed));
            Assert.That(() => Ui.FindEditControl(this.LinesGrid(), FlaUI.Core.Definitions.ControlType.Edit) == null && Ui.FindEditControl(this.LinesGrid(), FlaUI.Core.Definitions.ControlType.ComboBox) == null, Is.True.After(5000, 100), "編集コントロールが消えない（Esc の後）");
        }

        /// <summary>利用者に近い経路で商品を 1 つ進める（1.2 の PickUser）：商品のセルを Invoke → 編集コントロール（ComboBox）へ VK_DOWN を 1 回</summary>
        protected void PickUser(int row)
        {
            AutomationElement cell = this.LineCellEl(row, ColProduct);
            AutomationElement ed = Ui.EnterEdit(this.LinesGrid(), cell, FlaUI.Core.Definitions.ControlType.ComboBox);
            Assert.That(ed, Is.Not.Null, "編集コントロール（ComboBox）が出ない：行 " + row);
            Ui.PostKey(Ui.Hwnd(ed), 0x28);
        }

        protected const string MsgShipped = "出荷済の受注は編集できません。";
        protected const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";
        protected const string MsgCancel = "入力内容は保存されません。よろしいですか？";
        protected const string MsgDup = "この商品は既に明細に存在します。数量を変更してください。";
        protected const string MsgStock = "在庫数を超えています。";
        protected const string MsgDiscontinued = "廃番商品は指定できません。";
        protected const string MsgNoLine = "明細を 1 行以上入力してください。";
        protected const string NewLabel = "（登録時に採番）";

        protected static string MsgSaved(int id) { return "受注 ID " + id + " を保存しました。"; }
        protected static string MsgMissingName(int productId) { return "（商品マスタに無い：ID " + productId + "）"; }

        // ---------------------------------------------------------------- データ（4 章の前提の略称）

        protected sealed class Cust { public string Id, Name, Phone, Address, City, Region, Postal, Country; }
        protected sealed class Emp { public int Id; public string Last, First; public string Name { get { return this.Last + " " + this.First; } } }
        protected sealed class Prod { public int Id; public string Name; public decimal Price; public int? Stock; }
        protected sealed class Ctx { public Cust K, K2; public Emp E, E2; public int S, S2; public Prod P1, P2, P3; public string SName { get; set; } }

        protected Cust NewCust(char mark, string phone, string a, string c, string r, string p, string co)
        {
            string id = this.data.NewCustomer(mark, phone: phone, address: a, city: c, region: r, postalCode: p, country: co);
            return new Cust { Id = id, Name = this.data.CustomerNames[id], Phone = phone, Address = a, City = c, Region = r, Postal = p, Country = co };
        }

        protected Emp NewEmp(char mark)
        {
            string last = TestData.NewLastName(mark), first = TestData.NewFirstName(mark);
            return new Emp { Id = this.data.NewEmployee(last, first), Last = last, First = first };
        }

        protected Prod NewProd(char mark, decimal price, int? stock, bool discontinued = false)
        {
            int id = this.data.NewProduct(mark: mark, discontinued: discontinued, unitsInStock: stock, unitPrice: price);
            return new Prod { Id = id, Name = this.data.ProductNames[id], Price = price, Stock = stock };
        }

        /// <summary>商品マスタに無い明細用：商品を作って明細に入れ、後で DeleteMissing で消す</summary>
        protected void DeleteMissing(Prod p) { this.data.DeleteProduct(p.Id); }

        /// <summary>Ctx（K・K2・E・E2・S・S2・P1〜P3）</summary>
        protected Ctx NewCtx()
        {
            Ctx c = new Ctx();
            c.K = this.NewCust('K', "03-1111-1111", "A1", "C1", "R1", "P1", "Jp");
            c.K2 = this.NewCust('L', "03-2222-2222", "A2", "C2", "R2", "P2", "Us");
            c.E = this.NewEmp('A'); c.E2 = this.NewEmp('B');
            c.S = this.data.NewShipper(mark: 'A'); c.S2 = this.data.NewShipper(mark: 'B');
            c.P1 = this.NewProd('A', 10.00m, 100);
            c.P2 = this.NewProd('B', 20.00m, 100);
            c.P3 = this.NewProd('C', 30.00m, 100);
            return c;
        }

        /// <summary>EO（編集用の受注）：K・E・S、受注日 2197/03/05、要求納期 2197/04/01、送料 5.00、出荷先、出荷日 NULL</summary>
        protected int NewEO(Ctx c, decimal? freight = 5.00m)
        {
            return this.data.NewOrder(customerId: c.K.Id, employeeId: c.E.Id, orderDate: new DateTime(2197, 3, 5), requiredDate: new DateTime(2197, 4, 1),
                shipVia: c.S, freight: freight, shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
        }

        protected void Detail(int orderId, Prod p, decimal unit, short qty, float discount) { this.data.NewDetail(orderId, p.Id, unit, qty, discount); }

        // ---------------------------------------------------------------- 遷移（1.2）

        /// <summary>一覧の btnNew を押して、登録画面が開くまで待つ（読み込みの終わりの印は lblOrderId が空でなくなること）</summary>
        protected void OpenNew(bool call = true)
        {
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnNew"));
            this.WaitEditShown(n, call);
        }

        /// <summary>詳細の btnEdit を押して、編集画面が開くまで待つ（lblOrderId が受注 ID になる）</summary>
        protected void OpenEdit(int orderId, bool call = true)
        {
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnEdit"));
            this.WaitEditShown(n, call);
            this.Eventually(() => this.T("lblOrderId"), Is.EqualTo(Id(orderId)), "lblOrderId（編集の読み込みの終わりの印）");
        }

        private void WaitEditShown(int n, bool call)
        {
            this.UseWindow("OrdTfEdit");
            Assert.That(() => this.App.UsableWindow("OrdTfEdit") != null, Is.True.After(30000, 100), "遷移しない：OrdTfEdit の窓が出ない");
            if (call) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（登録・編集の読み込みがサーバを呼んでいない）");
            this.C("lblOrderId");
            this.Eventually(() => this.T("lblOrderId") ?? "", Is.Not.EqualTo(""), "lblOrderId（読み込みの終わりの印）");
            Assert.That(() => this.App.UsableWindow("OrdTfList") == null && this.App.UsableWindow("OrdTfDetail") == null, Is.True.After(10000, 100), "遷移元の窓が操作できる窓として残っている");
            this.App.AssertNoDialog();
        }

        /// <summary>一覧を開く → K で検索 → 詳細を開く → 編集を開く</summary>
        protected void OpenEditOf(Ctx c, int orderId)
        {
            this.OpenAndSearch(c.K.Id);
            this.OpenDetail(orderId);
            this.OpenEdit(orderId);
        }

        /// <summary>一覧を開く → 登録を開く</summary>
        protected void OpenNewScreen()
        {
            this.OpenOrdTf();
            this.OpenNew();
        }

        /// <summary>一覧が出るまで待つ（復帰の待ち。ExpectListShown と同じ）</summary>
        protected void ExpectList() { this.ExpectListShown(); }

        /// <summary>詳細が出るまで待つ（lblOrderId が非空）</summary>
        protected void ExpectDetailShown()
        {
            this.UseWindow("OrdTfDetail");
            Assert.That(() => this.App.UsableWindow("OrdTfDetail") != null, Is.True.After(30000, 100), "遷移しない：OrdTfDetail の窓が出ない");
            Assert.That(() => this.App.UsableWindow("OrdTfEdit") == null, Is.True.After(10000, 100), "編集の窓が操作できる窓として残っている");
            this.C("lblOrderId");
            this.Eventually(() => this.T("lblOrderId") ?? "", Does.Match(@"^\d+$"), "lblOrderId（詳細の読み込みの終わりの印）");
            this.App.AssertNoDialog();
        }

        // ---------------------------------------------------------------- 値・選択

        protected static decimal? Num(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            decimal d;
            return decimal.TryParse(s.Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d) ? d : (decimal?)null;
        }

        protected void ExpectNum(string id, decimal? expected) { this.Eventually(() => Num(this.T(id)), Is.EqualTo(expected), id + "（数値）"); }
        protected void ExpectText(string id, string expected) { this.Eventually(() => this.T(id) ?? "", Is.EqualTo(expected), id); }
        protected void ExpectCombo(string id, string expected)
        {
            int row, col;
            bool line = TryLineId(id, out row, out col);
            this.Eventually(() => (line ? this.T(id) : Ui.ComboSelected(this.C(id))) ?? "", Is.EqualTo(expected), id + "（選択）");
        }

        /// <summary>入力欄に文字を入れ、読んで確かめ、フォーカスを移す（値の確定。1.1）</summary>
        protected void Type(string id, string value)
        {
            int row, col;
            if (TryLineId(id, out row, out col))
            {
                Ui.CellSetValue(this.LineCellEl(row, col), value);   // SetValue の経路（確定は CellValueChanged。M8）
                Assert.That(() => this.LineText(row, col), Is.EqualTo(value).After(5000, 100), "値が入らない：" + id);
                return;
            }
            Ui.SetText(this.C(id), value);
            Assert.That(Ui.Text(this.C(id)), Is.EqualTo(value), "値が入らない：" + id);
            this.FocusAway();
        }

        protected void FocusAway() { Ui.Focus(this.C("btnAddLine")); }

        /// <summary>ドロップダウンで選ぶ（待たない）</summary>
        protected void Choose(string id, string text)
        {
            int row, col;
            if (TryLineId(id, out row, out col) && col == ColProduct)
            {
                try { Ui.CellSetValue(this.LineCellEl(row, col), text); }
                catch (Exception ex) { Assert.Fail("商品を選べない（その行の選択肢に無く、SetValue が受け付けられない）：" + id + "「" + text + "」 " + ex.GetType().Name); }
                return;
            }
            Ui.ComboSelect(this.C(id), text);
        }

        /// <summary>顧客を選ぶ（サーバを呼ぶ。完了件数の増加と、その顧客の電話になるまでを待つ）</summary>
        protected void PickCustomer(Cust k)
        {
            int n = this.Proxy.Completed;
            this.Choose("ddlCustomer", k.Name);
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（顧客の選択）");
            this.ExpectText("lblCustomerPhone", k.Phone);
            this.App.AssertNoDialog();
        }

        /// <summary>顧客を選ぶ（確認ダイアログが出うる。戻りを待たない）</summary>
        protected Task PickCustomerAsync(Cust k)
        {
            AutomationElement e = this.C("ddlCustomer");
            return Task.Run(() => { try { Ui.ComboSelect(e, k.Name); } catch (Exception) { } });
        }

        /// <summary>行 n の商品を選ぶ（サーバを呼ぶ。在庫・単価がその商品の値になるまで待つ）</summary>
        protected void PickProduct(int row, Prod p)
        {
            int n = this.Proxy.Completed;
            this.Choose("ddlLineProduct" + row, p.Name);
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（商品の選択）");
            this.ExpectText("lblLineStock" + row, p.Stock.HasValue ? p.Stock.Value.ToString(CultureInfo.InvariantCulture) : "");
            this.ExpectNum("txtLineUnitPrice" + row, p.Price);
            this.App.AssertNoDialog();
        }

        /// <summary>サーバを呼ばない選択（重複・空）：件数を待たない。呼び出し側が最終の状態を待つ</summary>
        protected void PickNoCall(string id, string text) { this.Choose(id, text); this.App.AssertNoDialog(); }

        protected int LineCount() { return this.LineRowEls().Count; }


        protected const string MsgLastLine = "明細は 1 行以上必要です。";

        /// <summary>その行の商品セルの選択肢に、表示されている同じ文字が在る（1.3 (1)：同じ文字を SetValue して例外にならず、選択も完了件数も変わらない）</summary>
        protected void ExpectOptionPresent(int row, string displayed)
        {
            int n = this.Proxy.Completed;
            AutomationElement cell = this.LineCellEl(row, ColProduct);
            Assert.DoesNotThrow(() => Ui.CellSetValue(cell, displayed), "その行の選択肢に在る（同じ文字の SetValue が受け付けられる）：行 " + row + "「" + displayed + "」");
            System.Threading.Thread.Sleep(2000);   // 固定 2 秒を 1 回（遅れて来る商品の処理を見落とさない。35 と同じ型）
            Assert.That(this.LineProductText(row), Is.EqualTo(displayed), "選択が変わった：行 " + row);
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "完了件数が増えた（同じ値の SetValue が商品の処理を起こした）：行 " + row);
        }

        /// <summary>その行の商品セルの選択肢に、その商品が無い（商品列の値の型は int。規約 36 回目の決定 6。選択肢に無い文字の SetValue は例外になり、値は入らない。M5・M17）。選択も完了件数も変わらない（固定 2 秒を 1 回待つ）</summary>
        protected void ExpectOptionAbsent(int row, string name)
        {
            int n = this.Proxy.Completed;
            string before = this.LineProductText(row);
            AutomationElement cell = this.LineCellEl(row, ColProduct);
            Assert.That(() => Ui.CellSetValue(cell, name), Throws.Exception, "選択肢に無い値の SetValue が受け付けられた（選択肢に在る）：行 " + row + "「" + name + "」");
            System.Threading.Thread.Sleep(2000);
            this.App.AssertNoDialog();
            Assert.That(this.LineProductText(row), Is.EqualTo(before), "選択が替わった：行 " + row);
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "完了件数が増えた：行 " + row);
        }

        /// <summary>行 row の単価・割引率・数量のセルが入力できる（読み取り専用でなく、Invoke で編集コントロールが出る）。価格・在庫・明細金額は読み取り専用（実クライアントの実測。M13 の置き換え）</summary>
        protected void ExpectCellsEditable(int row)
        {
            foreach (int col in new[] { ColUnit, ColDiscount, ColQuantity })
            {
                AutomationElement cell = this.LineCellEl(row, col);
                Assert.That(Ui.CellReadOnly(cell), Is.False, "入力できない（読み取り専用）：行 " + row + " 列 " + col);
                AutomationElement ed = Ui.EnterEdit(this.LinesGrid(), cell, FlaUI.Core.Definitions.ControlType.Edit);
                Assert.That(ed, Is.Not.Null, "編集コントロールが出ない（編集を止めている）：行 " + row + " 列 " + col);
                Ui.PostEscape(Ui.Hwnd(ed));
                Assert.That(() => Ui.FindEditControl(this.LinesGrid(), FlaUI.Core.Definitions.ControlType.Edit) == null, Is.True.After(5000, 100), "編集コントロールが消えない（Esc の後）");
            }
        }

        protected void ExpectCellsReadOnly(int row)
        {
            foreach (int col in new[] { ColPrice, ColStock, ColAmount })
                Assert.That(Ui.CellReadOnly(this.LineCellEl(row, col)), Is.True, "入力できてしまう（出力のラベル。読み取り専用でない）：行 " + row + " 列 " + col);
        }

                protected void ExpectLineCount(int n) { this.Eventually(() => this.LineCount(), Is.EqualTo(n), "明細の行の数"); }

        protected string LineProductText(int row) { return this.LineText(row, ColProduct); }

        protected void AddLineRow() { Ui.Invoke(this.C("btnAddLine")); this.App.AssertNoDialog(); }

        protected void RemoveLineRow(int row) { Ui.Invoke(this.LineCellEl(row, ColRemove)); this.App.AssertNoDialog(); }

        /// <summary>行 n に商品を選び、数量を入れる（数量が null なら入れない）</summary>
        protected void FillLine(int row, Prod p, int? qty = null)
        {
            this.PickProduct(row, p);
            if (qty.HasValue) this.Type("txtLineQuantity" + row, qty.Value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>行 n の値（商品の選択・単価・割引率・価格・数量・在庫・明細金額）を、待ちつきで確かめる（null は確かめない）</summary>
        protected void ExpectLine(int row, string product = null, decimal? unit = null, decimal? discount = null, string price = null,
            decimal? qty = null, string stock = null, string amount = null, bool checkUnit = true)
        {
            if (product != null) this.ExpectCombo("ddlLineProduct" + row, product);
            if (unit.HasValue) this.ExpectNum("txtLineUnitPrice" + row, unit);
            if (discount.HasValue) this.ExpectNum("txtLineDiscount" + row, discount);
            if (price != null) this.ExpectText("lblLinePrice" + row, price);
            if (qty.HasValue) this.ExpectNum("txtLineQuantity" + row, qty);
            if (stock != null) this.ExpectText("lblLineStock" + row, stock);
            if (amount != null) this.ExpectText("lblLineAmount" + row, amount);
        }

        /// <summary>項目の直下の違反（受注情報の lbl…Error の 12 件。明細の違反は表の下で読む）のうち、nonEmpty に挙げたものだけが空でなく、ほかは空であること</summary>
        protected void ExpectOnlyErrors(params string[] nonEmpty)
        {
            List<string> ids = new List<string> { "lblCustomerError", "lblEmployeeError", "lblOrderDateError", "lblRequiredDateError", "lblShipperError", "lblFreightError",
                "lblShipNameError", "lblShipAddressError", "lblShipCityError", "lblShipRegionError", "lblShipPostalCodeError", "lblShipCountryError" };
            foreach (string id in ids)
            {
                if (nonEmpty.Contains(id)) this.Eventually(() => this.T(id) ?? "", Is.Not.EqualTo(""), id + " が空");
                else this.Eventually(() => this.T(id) ?? "", Is.EqualTo(""), id + " が空でない");
            }
            this.ExpectNoLineErrors();   // 表の下の違反（決定 A-2）も 0 件
        }

        protected void ExpectTotals(string subtotal, string total)
        {
            if (subtotal != null) this.ExpectText("lblSubtotal", subtotal);
            if (total != null) this.ExpectText("lblTotal", total);
        }

        // ---------------------------------------------------------------- 保存・キャンセル

        /// <summary>保存を押し、窓が残る道の応答（完了件数の増加）を待つ</summary>
        protected void SaveStay()
        {
            int n = this.Proxy.Completed;
            Ui.Invoke(this.C("btnMain1"));
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（保存）");
            this.App.AssertNoDialog();
        }

        /// <summary>保存を押し、成功して詳細へ遷移するのを待つ。表示された受注 ID を返す</summary>
        protected int SaveToDetail()
        {
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnMain1"));
            this.ExpectDetailShown();
            Assert.That(this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1), "中継の完了件数が増えない（保存）");
            int id = int.Parse(this.T("lblOrderId"), CultureInfo.InvariantCulture);
            this.data.Track(id);
            return id;
        }

        /// <summary>キャンセルを、メッセージで押す（確認が UOC の中、つまり UIA の Invoke の中で開くので、Invoke では確認が読めない。規約 37 回目の決定 1）</summary>
        protected void CancelPress() { this.ButtonPress("btnCancel")(); }

        /// <summary>確認ダイアログ（MessageBox）に答える。text が null でなければ本文も比べる（上書きの確認は null：文言は定めない）</summary>
        protected void Confirm(bool yes, string text)
        {
            AutomationElement dlg = this.App.WaitDialog();
            if (text != null) Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(text), "確認ダイアログの本文");
            List<string> buttons = dlg.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .Select(b => b.Properties.AutomationId.ValueOrDefault ?? "").Where(x => x != "Close").OrderBy(x => x).ToList();
            Assert.That(buttons, Is.EqualTo(new List<string> { "6", "7" }), "確認ダイアログのボタン（はい = 6・いいえ = 7）");
            ClientApp.PressDialogButton(dlg, yes ? "6" : "7");
            Assert.That(() => this.App.FindDialog() == null, Is.True.After(10000, 100), "確認ダイアログが閉じない");
        }

        /// <summary>何も起きない確かめ：固定 2 秒を 1 回待つ（前後で完了件数が変わらない）</summary>
        protected void ExpectNothingHappens(Action extra = null)
        {
            int n = this.Proxy.Completed;
            Thread.Sleep(2000);
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "サーバが呼ばれた");
            this.App.AssertNoDialog();
            if (extra != null) extra();
        }

        /// <summary>入力欄の今の値をまとめた文字列（変更なし・変更ありの確かめ）</summary>
        protected string ReadForm()
        {
            List<string> v = new List<string>();
            foreach (string id in new[] { "ddlCustomer", "ddlEmployee", "ddlShipper", "txtOrderDate", "txtRequiredDate", "txtFreight",
                "txtShipName", "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry" })
                v.Add(id + "=" + (Ui.Text(this.C(id)) ?? ""));
            int lines = this.LineCount();
            for (int i = 1; i <= lines; i++)
                v.Add("L" + i + "=" + this.LineProductText(i) + "|" + this.LineText(i, ColUnit) + "|" + this.LineText(i, ColDiscount) + "|" + this.LineText(i, ColQuantity));
            return string.Join(";", v);
        }

        // ---------------------------------------------------------------- 一覧状態の確かめ

        protected void ExpectListState(Cust k, string pageInfo, string total, int? rows = null)
        {
            this.ExpectCustomer(k.Id);
            this.ExpectText("lblPageInfo", pageInfo);
            this.ExpectText("lblTotalCount", total);
            if (rows.HasValue) this.Eventually(() => this.OrderIds().Count, Is.EqualTo(rows.Value), "一覧の行数");
        }

        // ---------------------------------------------------------------- 応答を止めて受注を消す（RC。32 回目の DEL-14 と同じ型）

        /// <summary>応答を止め、press を実行し、B層が処理し終えた印（Responded +1）を待ち、止まっていること（完了件数が同じ）を確かめて whileHeld を実行し、止めを外す</summary>
        protected void PressHeldThen(Action press, Action whileHeld)
        {
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            press();
            Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が要求を処理し終えない（Responded が増えない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない（完了件数が先に増えた）");
            whileHeld();
            this.Proxy.HoldMs = 0;
        }

        // ---------------------------------------------------------------- 送信中の 2 回目（1.3）

        /// <summary>
        /// ならし → 参照（止めずに 1 往復して増分 d1）→ 本番（応答を止めて、1 回目・2 回目を押す。増分 d2）。d2 == d1 を確かめる。
        /// 増分は、press を押す直前の受信件数から最終の状態までで数える（prepare の分は数えない）。
        /// </summary>
        protected void DoubleUp(Action prepare, Action pressOnce, Func<Action> first, Func<Action> second, Action expectFinal, Action warmup = null)
        {
            prepare(); (warmup ?? pressOnce)();                       // ならし（表で決めた操作。なければ参照と同じ）
            prepare(); int a = this.Proxy.Received; pressOnce();      // 参照
            int d1 = this.Proxy.Received - a;
            prepare();
            Action f = first(), s = second();
            int b = this.Proxy.Received, nC = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            f();
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(b + 1).After(10000, 100), "1 回目の要求が中継に届かない");
            Assert.That(this.Proxy.Completed, Is.EqualTo(nC), "（前提）呼び出しの途中でない（完了件数が増えた）");
            s();
            this.Proxy.HoldMs = 0;
            expectFinal();
            Assert.That(this.Proxy.Received - b, Is.EqualTo(d1), "受信件数の増分（止めない同じ流れと同じ。最終の状態の直後）");
            int atFinal = this.Proxy.Received;
            Thread.Sleep(2000);   // 固定で 1 回だけ（遅れて来る要求を見落とさない）
            this.App.AssertNoDialog();
            Assert.That(this.Proxy.Received, Is.EqualTo(atFinal), "最終の状態の後に受信件数が増えた（増分のまま）");
        }
    }
}
