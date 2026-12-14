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
        protected void ExpectCombo(string id, string expected) { this.Eventually(() => Ui.ComboSelected(this.C(id)) ?? "", Is.EqualTo(expected), id + "（選択）"); }

        /// <summary>入力欄に文字を入れ、読んで確かめ、フォーカスを移す（値の確定。1.1）</summary>
        protected void Type(string id, string value)
        {
            Ui.SetText(this.C(id), value);
            Assert.That(Ui.Text(this.C(id)), Is.EqualTo(value), "値が入らない：" + id);
            this.FocusAway();
        }

        protected void FocusAway() { Ui.Focus(this.C("btnAddLine")); }

        /// <summary>ドロップダウンで選ぶ（待たない）</summary>
        protected void Choose(string id, string text) { Ui.ComboSelect(this.C(id), text); }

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

        protected int LineCount()
        {
            int i = 0;
            while (Ui.Find(this.Win, "ddlLineProduct" + (i + 1)) != null) i++;
            return i;
        }

        protected void ExpectLineCount(int n) { this.Eventually(() => this.LineCount(), Is.EqualTo(n), "明細の行の数"); }

        protected string LineProductText(int row) { return Ui.ComboSelected(this.C("ddlLineProduct" + row)) ?? ""; }

        protected void AddLineRow() { Ui.Invoke(this.C("btnAddLine")); this.App.AssertNoDialog(); }

        protected void RemoveLineRow(int row) { Ui.Invoke(this.C("cmdLineRemove" + row)); this.App.AssertNoDialog(); }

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

        /// <summary>項目の直下の違反（2.1 の lbl…Error の全部：受注情報 12 と明細の行の 4）のうち、nonEmpty に挙げたものだけが空でなく、ほかは空であること</summary>
        protected void ExpectOnlyErrors(params string[] nonEmpty)
        {
            List<string> ids = new List<string> { "lblCustomerError", "lblEmployeeError", "lblOrderDateError", "lblRequiredDateError", "lblShipperError", "lblFreightError",
                "lblShipNameError", "lblShipAddressError", "lblShipCityError", "lblShipRegionError", "lblShipPostalCodeError", "lblShipCountryError" };
            for (int i = 1; i <= this.LineCount(); i++)
                ids.AddRange(new[] { "lblLineProductError" + i, "lblLineUnitPriceError" + i, "lblLineDiscountError" + i, "lblLineQuantityError" + i });
            foreach (string id in ids)
            {
                if (nonEmpty.Contains(id)) this.Eventually(() => this.T(id) ?? "", Is.Not.EqualTo(""), id + " が空");
                else this.Eventually(() => this.T(id) ?? "", Is.EqualTo(""), id + " が空でない");
            }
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

        /// <summary>キャンセルを押す（確認が出うる。戻りを待たない）</summary>
        protected void CancelPress() { Ui.InvokeAsync(this.C("btnCancel")); }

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
            for (int i = 1; i <= this.LineCount(); i++)
                v.Add("L" + i + "=" + this.LineProductText(i) + "|" + this.T("txtLineUnitPrice" + i) + "|" + this.T("txtLineDiscount" + i) + "|" + this.T("txtLineQuantity" + i));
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
