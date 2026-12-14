//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）E2E テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEditScreenTests
//* クラス日本語名  ：受注詳細（登録・編集）の表示・顧客選択・送料・明細の E2E（EI・CU・FR・LN）
//*
//* 作成日時        ：2026/12/15
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/15  実装役            新規作成（テスト仕様 OrdTfEditCase5 の 4 章。段 2：Red）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注詳細（登録・編集）：読み込み（EI。EV-ORD-301）・顧客選択（CU。EV-ORD-302）・送料（FR。EV-ORD-303）・明細（LN。EV-ORD-304〜307）</summary>
    [TestFixture]
    public class OrdTfEditScreenTests : OrdTfEditTestBase
    {
        // ---------------------------------------------------------------- EI：読み込み

        [Test]
        [Basis("EV-ORD-301"), Basis("SC-ORD-03-I01"), Basis("SC-ORD-03-I06"), Basis("SC-ORD-03-I09"), Basis("SC-ORD-03-I16"), Basis("SC-ORD-03-I17"), Basis("SC-ORD-03-I18"), Basis("SC-ORD-03-B01"), Basis("SC-ORD-03-B02"), Basis("SC-ORD-03-B03"), Basis("SC-ORD-03-B04"),
         Basis("DEC-ORD-39"), Basis("DEC-ORD-88"), Basis("共通仕様 4 節"), Basis("規約：画面共通")]
        public void EI1_登録_初期表示()
        {
            this.NewCtx();
            DateTime before = DateTime.Today;
            this.OpenNewScreen();
            DateTime after = DateTime.Today;

            this.ExpectText("lblOrderId", NewLabel);
            Assert.That(new[] { before.ToString("yyyy/MM/dd"), after.ToString("yyyy/MM/dd") }, Does.Contain(this.T("txtOrderDate")), "txtOrderDate（当日）");
            this.ExpectNum("txtFreight", 0m);
            foreach (string id in new[] { "ddlCustomer", "ddlEmployee", "ddlShipper" }) this.ExpectCombo(id, "");
            foreach (string id in new[] { "txtRequiredDate", "txtShipName", "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry", "lblCustomerPhone", "lblCustomerAddress" })
                this.ExpectText(id, "");
            this.ExpectLineCount(1);
            this.ExpectLine(1, product: "", discount: 0m, qty: 1m, price: "", stock: "", amount: "");
            this.ExpectText("txtLineUnitPrice1", "");
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.False, "cmdLineRemove1 は非活性");
            this.ExpectTotals("0.00", "0.00");
            Assert.That(this.IsEnabled("btnAddLine"), Is.True, "btnAddLine の活性");
            AutomationElement footer = this.C("pnlFooter");
            Assert.That(Ui.FindByPrefix(footer, "btnMain").Count, Is.EqualTo(5), "フッタのメインボタンの数");
            Assert.That(this.T("btnMain1"), Is.EqualTo("保存"), "btnMain1 のキャプション");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
            for (int i = 2; i <= 5; i++) Assert.That(this.IsEnabled("btnMain" + i), Is.False, "btnMain" + i + " の活性");
            Assert.That(this.IsEnabled("btnCancel"), Is.True, "btnCancel の活性");
            Assert.That(Ui.FindByPrefix(footer, "btnCancel").Count, Is.EqualTo(0), "btnCancel はフッタの外");
            int line1Top = this.C("ddlLineProduct1").BoundingRectangle.Top;
            Assert.That(this.C("btnAddLine").BoundingRectangle.Bottom, Is.LessThanOrEqualTo(line1Top), "btnAddLine は明細の行より上（B01）");
            Assert.That(this.C("btnCancel").BoundingRectangle.Top, Is.GreaterThanOrEqualTo(this.C("ddlLineProduct1").BoundingRectangle.Bottom), "btnCancel は明細の行より下（B04）");
            foreach (string id in new[] { "capCustomer", "capEmployee", "capOrderDate", "capLineProduct", "capLineUnitPrice", "capLineDiscount", "capLineQuantity" })
                Assert.That(this.T(id), Does.EndWith("＊"), id + " の末尾が＊");
            Assert.That(this.T("capRequiredDate"), Does.Not.EndWith("＊"), "capRequiredDate の末尾は＊でない");
            foreach (string id in new[] { "lblCustomerError", "lblEmployeeError", "lblOrderDateError", "lblRequiredDateError", "lblShipperError", "lblFreightError",
                "lblShipNameError", "lblShipAddressError", "lblShipCityError", "lblShipRegionError", "lblShipPostalCodeError", "lblShipCountryError",
                "lblLineProductError1", "lblLineUnitPriceError1", "lblLineDiscountError1", "lblLineQuantityError1" })
                this.ExpectText(id, "");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("OD-T3"), Basis("SC-ORD-03-I02"), Basis("SC-ORD-03-I05"), Basis("SC-ORD-03-I08"), Basis("SC-ORD-03-I16")]
        public void EI2_登録_選択肢()
        {
            Ctx c = this.NewCtx();
            Prod q = this.NewProd('D', 10.00m, 100, discontinued: true);
            this.OpenNewScreen();
            this.AddLineRow();
            this.ExpectLineCount(2);

            List<string> cust = Ui.ComboItems(this.C("ddlCustomer"));
            Assert.That(cust.First(), Is.EqualTo(""), "ddlCustomer の先頭");
            Assert.That(cust, Does.Contain(c.K.Name).And.Contain(c.K2.Name));
            Assert.That(cust.IndexOf(c.K.Name), Is.LessThan(cust.IndexOf(c.K2.Name)), "K が K2 より前");
            List<string> emp = Ui.ComboItems(this.C("ddlEmployee"));
            Assert.That(emp.First(), Is.EqualTo(""), "ddlEmployee の先頭");
            Assert.That(emp, Does.Contain(c.E.Name).And.Contain(c.E2.Name));
            Assert.That(emp.IndexOf(c.E.Name), Is.LessThan(emp.IndexOf(c.E2.Name)), "E が E2 より前");
            List<string> shp = Ui.ComboItems(this.C("ddlShipper"));
            Assert.That(shp.First(), Is.EqualTo(""), "ddlShipper の先頭");
            string s1 = this.data.ShipperNames[c.S], s2 = this.data.ShipperNames[c.S2];
            Assert.That(shp, Does.Contain(s1).And.Contain(s2));
            Assert.That(shp.IndexOf(s1), Is.LessThan(shp.IndexOf(s2)), "S が S2 より前");
            foreach (int row in new[] { 1, 2 })
            {
                List<string> prod = Ui.ComboItems(this.C("ddlLineProduct" + row));
                Assert.That(prod.First(), Is.EqualTo(""), "ddlLineProduct" + row + " の先頭");
                Assert.That(prod, Does.Contain(c.P1.Name).And.Contain(c.P2.Name).And.Contain(c.P3.Name));
                Assert.That(prod.IndexOf(c.P1.Name), Is.LessThan(prod.IndexOf(c.P2.Name)));
                Assert.That(prod.IndexOf(c.P2.Name), Is.LessThan(prod.IndexOf(c.P3.Name)));
                Assert.That(prod, Does.Not.Contain(q.Name), "廃番の商品が選択肢にある");
            }
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("SC-ORD-03-I01"), Basis("SC-ORD-03-I18"), Basis("DEC-ORD-45"), Basis("規約：画面共通")]
        public void EI3_編集_読み込み()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P2, 20.00m, 1, 0f);
            this.Detail(o, c.P1, 10.00m, 2, 0.15f);
            this.OpenEditOf(c, o);

            this.ExpectText("lblOrderId", Id(o));
            this.ExpectCombo("ddlCustomer", c.K.Name);
            this.ExpectText("lblCustomerPhone", "03-1111-1111");
            string addr = this.T("lblCustomerAddress");
            MaxGap(addr, "A1", "C1", "R1", "P1", "Jp");
            this.ExpectCombo("ddlEmployee", c.E.Name);
            this.ExpectCombo("ddlShipper", this.data.ShipperNames[c.S]);
            this.ExpectText("txtOrderDate", "2197/03/05");
            this.ExpectText("txtRequiredDate", "2197/04/01");
            this.ExpectNum("txtFreight", 5m);
            this.ExpectText("txtShipName", "ShipTo Co"); this.ExpectText("txtShipAddress", "4-5-6 Ginza"); this.ExpectText("txtShipCity", "Chuo");
            this.ExpectText("txtShipRegion", "Tokyo"); this.ExpectText("txtShipPostalCode", "104-0061"); this.ExpectText("txtShipCountry", "Japan");
            this.ExpectLineCount(2);
            this.ExpectLine(1, product: c.P1.Name, unit: 10m, discount: 0.15m, price: "8.50", qty: 2m, stock: "100", amount: "17.00");
            this.ExpectLine(2, product: c.P2.Name, unit: 20m, discount: 0m, price: "20.00", qty: 1m, stock: "100", amount: "20.00");
            Assert.That(this.IsEnabled("cmdLineRemove1") && this.IsEnabled("cmdLineRemove2"), Is.True, "cmdLineRemove が活性");
            this.ExpectTotals("37.00", "42.00");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
            Assert.That(this.T("btnMain1"), Is.EqualTo("保存"));
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("OD-T3"), Basis("DEC-ORD-41")]
        public void EI4_編集_廃番の既存明細は選択状態で残り他の行の選択肢には無い()
        {
            Ctx c = this.NewCtx();
            Prod q = this.NewProd('D', 10.00m, 100, discontinued: true);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, q, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.AddLineRow();
            this.ExpectLineCount(3);

            this.ExpectCombo("ddlLineProduct1", c.P1.Name);
            Assert.That(this.LineProductText(2), Does.Contain(q.Name), "行 2 の選択");
            Assert.That(Ui.ComboItems(this.C("ddlLineProduct2")), Has.Some.Contain(q.Name), "行 2 の選択肢に Q が在る");
            Assert.That(Ui.ComboItems(this.C("ddlLineProduct1")).Any(s => s.Contains(q.Name)), Is.False, "行 1 の選択肢に Q が在る");
            Assert.That(Ui.ComboItems(this.C("ddlLineProduct3")).Any(s => s.Contains(q.Name)), Is.False, "行 3 の選択肢に Q が在る");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("DEC-ORD-24"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("DEC-ORD-76"), Basis("規約：画面共通")]
        public void EI5_編集_商品マスタに無い明細は付記し選択状態で残り小計に含め警告を出す()
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1), zb = this.NewProd('Z', 20.00m, 1);
            Prod a = this.NewProd('A', 10.00m, 7);
            int o = this.NewEO(c);
            this.Detail(o, a, 10.00m, 2, 0f);
            this.Detail(o, zb, 20.00m, 3, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za); this.DeleteMissing(zb);
            this.OpenEditOf(c, o);

            this.ExpectLineCount(3);
            this.ExpectCombo("ddlLineProduct1", a.Name);
            this.ExpectText("lblLineStock1", "7");
            foreach (var pair in new[] { Tuple.Create(2, za), Tuple.Create(3, zb) })
            {
                string expected = MsgMissingName(pair.Item2.Id);
                Assert.That(this.LineProductText(pair.Item1), Does.Contain(expected).And.Not.Contain("（廃番）"), "行 " + pair.Item1 + " の選択");
                Assert.That(Ui.ComboItems(this.C("ddlLineProduct" + pair.Item1)), Has.Some.Contain(expected), "その行の選択肢");
                this.ExpectText("lblLineStock" + pair.Item1, "");
                foreach (string f in new[] { "txtLineUnitPrice", "txtLineDiscount", "txtLineQuantity" })
                    Assert.That(this.IsEnabled(f + pair.Item1), Is.True, f + pair.Item1 + " の活性");
            }
            for (int i = 1; i <= 3; i++) Assert.That(this.IsEnabled("cmdLineRemove" + i), Is.True, "cmdLineRemove" + i);
            this.ExpectTotals("180.00", "185.00");
            this.ExpectMessages(Msg(Warn, MsgMissing));
        }

        [Test]
        [Basis("DEC-ORD-90"), Basis("DEC-CMN-02"), Basis("ORD-T5"), Basis("DEC-ORD-43"), Basis("EV-ORD-301"), Basis("SC-ORD-03-I16")]
        public void EI6_編集_明細が0件の受注は空行を1行出す()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.OpenEditOf(c, o);

            this.ExpectLineCount(1);
            this.ExpectLine(1, product: "", discount: 0m, qty: 1m);
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.False, "cmdLineRemove1 は非活性");
            this.ExpectTotals("0.00", "5.00");
            Assert.That(this.IsEnabled("btnMain1"), Is.True);
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("共通仕様 4 節"), Basis("DEC-CMN-03")]
        public void EI7_編集_NULLの項目は空で送料NULLは0として合計に足す()
        {
            Ctx c = this.NewCtx();
            int o = this.data.NewOrder(customerId: c.K.Id, employeeId: c.E.Id, orderDate: new DateTime(2197, 3, 5), requiredDate: null, shipVia: null, freight: null);
            this.Detail(o, c.P1, 10.00m, 2, 0f);
            this.OpenEditOf(c, o);

            this.ExpectCombo("ddlShipper", "");
            foreach (string id in new[] { "txtRequiredDate", "txtShipName", "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry" })
                this.ExpectText(id, "");
            this.ExpectTotals("20.00", "20.00");
            this.App.AssertNoDialog();
            this.ExpectMessages();
        }

        // ---------------------------------------------------------------- CU：顧客選択

        [Test]
        [Basis("EV-ORD-302"), Basis("ORD-T6"), Basis("DEC-ORD-45"), Basis("DEC-ORD-18")]
        public void CU1_顧客選択_顧客情報と出荷先の既定値()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);

            this.ExpectText("lblCustomerPhone", "03-1111-1111");
            MaxGap(this.T("lblCustomerAddress"), "A1", "C1", "R1", "P1", "Jp");
            this.ExpectText("txtShipName", c.K.Name);
            this.ExpectText("txtShipAddress", "A1"); this.ExpectText("txtShipCity", "C1"); this.ExpectText("txtShipRegion", "R1");
            this.ExpectText("txtShipPostalCode", "P1"); this.ExpectText("txtShipCountry", "Jp");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302"), Basis("DEC-ORD-32")]
        public void CU2_顧客選択_自動設定のままなら確認なしで上書き()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.PickCustomer(c.K2);

            this.ExpectText("txtShipName", c.K2.Name);
            this.ExpectText("txtShipAddress", "A2"); this.ExpectText("txtShipCity", "C2"); this.ExpectText("txtShipRegion", "R2");
            this.ExpectText("txtShipPostalCode", "P2"); this.ExpectText("txtShipCountry", "Us");
            this.ExpectText("lblCustomerPhone", "03-2222-2222");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302"), Basis("DEC-ORD-32"), Basis("EV-ORD-308")]
        public void CU3_顧客選択_保存の検証エラーの後も自動設定のままなら確認なしで上書き()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.SaveStay();
            this.Eventually(() => this.T("lblEmployeeError"), Is.Not.EqualTo(""), "（前提）lblEmployeeError");
            this.PickCustomer(c.K2);

            this.ExpectText("txtShipName", c.K2.Name);
            this.ExpectText("txtShipCity", "C2");
            Assert.That(this.T("lblEmployeeError"), Is.Not.EqualTo(""), "lblEmployeeError が空になった");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302"), Basis("DEC-ORD-32"), Basis("DEC-ORD-33")]
        public void CU4_顧客選択_手入力があれば確認して承認なら上書き()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.Type("txtShipName", "手入力");
            this.PickCustomerAsync(c.K);
            this.Confirm(true, null);
            this.ExpectText("txtShipName", c.K.Name);
            this.ExpectText("txtShipAddress", "A1");
            this.ExpectText("lblCustomerPhone", "03-1111-1111");
            MaxGap(this.T("lblCustomerAddress"), "A1", "C1", "R1", "P1", "Jp");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302")]
        public void CU5_顧客選択_手入力があれば確認して取り消しなら上書きしない()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.Type("txtShipName", "手入力");
            this.PickCustomerAsync(c.K);
            this.Confirm(false, null);
            this.ExpectText("lblCustomerPhone", "03-1111-1111");
            MaxGap(this.T("lblCustomerAddress"), "A1", "C1", "R1", "P1", "Jp");
            this.ExpectText("txtShipName", "手入力");
            foreach (string id in new[] { "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry" }) this.ExpectText(id, "");
            this.ExpectCombo("ddlCustomer", c.K.Name);
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302")]
        public void CU6_顧客選択_空に戻すと顧客情報だけ消える()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.PickNoCall("ddlCustomer", "");   // サーバを呼ばない選択：件数を待たず、電話・住所が空になるのを待つ
            this.ExpectText("lblCustomerPhone", "");
            this.ExpectText("lblCustomerAddress", "");
            this.ExpectText("txtShipName", c.K.Name);
            this.ExpectText("txtShipCountry", "Jp");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302")]
        public void CU7_顧客選択_編集では出荷先を変えない()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.PickCustomer(c.K2);

            this.ExpectText("lblCustomerPhone", "03-2222-2222");
            this.ExpectText("txtShipName", "ShipTo Co"); this.ExpectText("txtShipAddress", "4-5-6 Ginza"); this.ExpectText("txtShipCity", "Chuo");
            this.ExpectText("txtShipRegion", "Tokyo"); this.ExpectText("txtShipPostalCode", "104-0061"); this.ExpectText("txtShipCountry", "Japan");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-302"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("DEC-ORD-28"), Basis("画面遷移 F-4"), Basis("DEC-CMN-17")]
        public void CU8_顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで保持した一覧状態の一覧へ()
        {
            Ctx c = this.NewCtx();
            this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenNew();
            TestData.DeleteCustomer(c.K2.Id);
            this.Choose("ddlCustomer", c.K2.Name);

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectListState(c.K, Pg(2, 2), TotalText(25), 5);
            this.Search();
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-302"), Basis("DEC-ORD-32")]
        public void CU9_顧客選択_手で変えた出荷先を自動で入った値に戻したら確認なしで上書き()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Type("txtShipCity", "X");
            this.Type("txtShipCity", "C1");
            this.PickCustomer(c.K2);

            this.ExpectText("txtShipCity", "C2");
            this.ExpectText("txtShipName", c.K2.Name);
            this.ExpectText("lblCustomerPhone", "03-2222-2222");
            this.App.AssertNoDialog();
        }

        // ---------------------------------------------------------------- FR：送料

        [Test]
        [Basis("EV-ORD-303"), Basis("共通仕様 3 節")]
        public void FR1_送料_変更で合計が変わる()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.ExpectTotals("20.00", "20.00");
            this.Type("txtFreight", "10");
            this.ExpectTotals("20.00", "30.00");
            this.Type("txtFreight", "0");
            this.ExpectTotals("20.00", "20.00");
            this.ExpectText("lblFreightError", "");
        }

        [Test]
        [Basis("EV-ORD-303"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        [TestCase("-1")]
        [TestCase("abc")]
        public void FR2_送料_不正値は項目の直下にエラーを出して合計を変えない(string bad)
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.Type("txtFreight", "10");
            this.ExpectTotals(null, "30.00");

            this.Type("txtFreight", bad);
            this.Eventually(() => this.T("lblFreightError"), Is.Not.EqualTo(""), "lblFreightError");
            this.ExpectNothingHappens();   // サーバを呼ばない（DB アクセスは行わない）
            this.ExpectTotals(null, "30.00");
            this.ExpectMessages();
            this.Type("txtFreight", "10");
            this.ExpectText("lblFreightError", "");
            this.ExpectTotals(null, "30.00");
        }

        // ---------------------------------------------------------------- LN：明細

        [Test]
        [Basis("EV-ORD-304"), Basis("DEC-ORD-39"), Basis("SC-ORD-03-B01")]
        public void LN1_明細行追加_空行が足され既存の入力は残る()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.AddLineRow();

            this.ExpectLineCount(2);
            this.ExpectLine(1, product: c.P1.Name, unit: 10m, discount: 0m, price: "10.00", qty: 2m, stock: "100", amount: "20.00");
            this.ExpectLine(2, product: "", discount: 0m, qty: 1m, price: "", stock: "", amount: "");
            this.ExpectText("txtLineUnitPrice2", "");
            Assert.That(this.IsEnabled("cmdLineRemove1") && this.IsEnabled("cmdLineRemove2"), Is.True);
            this.ExpectTotals("20.00", null);
        }

        [Test]
        [Basis("EV-ORD-305"), Basis("SC-ORD-03-B02")]
        public void LN2_明細行削除_行が減り金額が再計算され番号が詰まる()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.AddLineRow();
            this.FillLine(2, c.P2, 1);
            this.ExpectTotals("40.00", null);
            this.RemoveLineRow(1);

            this.ExpectLineCount(1);
            this.ExpectLine(1, product: c.P2.Name, unit: 20m, qty: 1m, amount: "20.00");
            this.ExpectTotals("20.00", "20.00");
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.False, "cmdLineRemove1 は非活性");
        }

        [Test]
        [Basis("SC-ORD-03-B02"), Basis("EV-ORD-305")]
        public void LN3_行削除_明細が1行のときは非活性で2行以上のとき活性()
        {
            this.NewCtx();
            this.OpenNewScreen();
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.False, "1 行のとき cmdLineRemove1");
            this.AddLineRow();
            this.ExpectLineCount(2);
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.True, "2 行のとき cmdLineRemove1");
            Assert.That(this.IsEnabled("cmdLineRemove2"), Is.True, "2 行のとき cmdLineRemove2");
            this.RemoveLineRow(2);
            this.ExpectLineCount(1);
            Assert.That(this.IsEnabled("cmdLineRemove1"), Is.False, "1 行に戻ったとき cmdLineRemove1");
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("OD-T2"), Basis("共通仕様 3 節")]
        public void LN4_商品選択_単価と在庫と金額が反映される()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickProduct(1, c.P1);

            this.ExpectLine(1, unit: 10m, discount: 0m, qty: 1m, price: "10.00", stock: "100", amount: "10.00");
            this.ExpectTotals("10.00", "10.00");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("共通仕様 4 節"), Basis("DEC-ORD-44")]
        public void LN5_商品選択_在庫がNULLの商品は在庫を空にし警告に数えない()
        {
            this.NewCtx();
            Prod n = this.NewProd('N', 15.00m, null);
            this.OpenNewScreen();
            this.PickProduct(1, n);
            this.Type("txtLineQuantity1", "999");

            this.ExpectText("lblLineStock1", "");
            this.ExpectText("lblLineAmount1", "14,985.00");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("OD-T1"), Basis("ERR-BIZ"), Basis("DEC-ORD-84")]
        public void LN6_商品選択_重複は元に戻してエラーを出す()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.AddLineRow();
            this.PickNoCall("ddlLineProduct2", c.P1.Name);   // サーバを呼ばない選択：件数を待たず、選択が空に戻りエラーの行が出るのを待つ

            this.ExpectCombo("ddlLineProduct2", "");
            this.ExpectText("txtLineUnitPrice2", ""); this.ExpectText("lblLinePrice2", ""); this.ExpectText("lblLineStock2", ""); this.ExpectText("lblLineAmount2", "");
            this.ExpectLine(1, product: c.P1.Name, qty: 2m);
            this.ExpectMessages(Msg(Err, MsgDup));
            this.ExpectTotals("20.00", null);
        }

        [Test]
        [Basis("EV-ORD-306")]
        public void LN7_商品選択_空に戻すと行の値が消える()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.FillLine(1, c.P1, 2);
            this.PickNoCall("ddlLineProduct1", "");   // サーバを呼ばない選択：件数を待たず、行の値が空になるのを待つ

            this.ExpectText("txtLineUnitPrice1", ""); this.ExpectText("lblLineStock1", ""); this.ExpectText("lblLinePrice1", ""); this.ExpectText("lblLineAmount1", "");
            this.ExpectNum("txtLineQuantity1", 2m);
            this.ExpectTotals("0.00", "0.00");
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("DEC-ORD-28")]
        public void LN8_商品選択_他の利用者が消した商品はERR_NOTFOUNDで保持した一覧状態の一覧へ()
        {
            Ctx c = this.NewCtx();
            Prod x = this.NewProd('X', 10.00m, 10);
            this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenNew();
            this.data.DeleteProduct(x.Id);
            this.Choose("ddlLineProduct1", x.Name);

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectListState(c.K, Pg(2, 2), TotalText(25), 5);
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("EV-ORD-307"), Basis("DEC-ORD-44"), Basis("共通仕様 4 節")]
        public void LN9_在庫超過_警告が出て入力は妨げない()
        {
            this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5);
            this.OpenNewScreen();
            this.PickProduct(1, a5);
            this.ExpectMessages();
            this.Type("txtLineQuantity1", "6");

            this.ExpectMessages(Msg(Warn, MsgStock));
            this.ExpectText("lblLineAmount1", "60.00");
            Assert.That(this.IsEnabled("btnMain1"), Is.True);
        }

        [Test]
        [Basis("EV-ORD-307"), Basis("共通仕様 3 節"), Basis("DEC-ORD-46")]
        public void LN10_明細の再計算_単価_割引率_数量の変更と価格の丸め()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickProduct(1, c.P1);
            this.Type("txtLineUnitPrice1", "100");
            this.ExpectLine(1, price: "100.00", amount: "100.00");
            this.Type("txtLineDiscount1", "0.15");
            this.ExpectLine(1, price: "85.00", amount: "85.00");
            this.Type("txtLineQuantity1", "3");
            this.ExpectLine(1, amount: "255.00");
            this.ExpectTotals("255.00", null);
            this.Type("txtLineUnitPrice1", "0.50");
            this.ExpectLine(1, price: "0.43", amount: "1.28");
            this.ExpectTotals("1.28", null);
        }

        [Test]
        [Basis("EV-ORD-307"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05"), Basis("OD-T4")]
        [TestCase("txtLineUnitPrice1", "-1", "lblLineUnitPriceError1", "10")]
        [TestCase("txtLineDiscount1", "1.5", "lblLineDiscountError1", "0")]
        [TestCase("txtLineQuantity1", "0", "lblLineQuantityError1", "1")]
        public void LN11_明細の再計算_不正値は項目の直下にエラーを出して再計算しない(string field, string bad, string errorLabel, string good)
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickProduct(1, c.P1);
            this.ExpectLine(1, amount: "10.00");
            this.Type(field, bad);

            this.ExpectOnlyErrors(errorLabel);   // その項目だけが空でなく、ほかの lbl…Error は空
            this.ExpectLine(1, price: "10.00", amount: "10.00");
            this.ExpectTotals("10.00", "10.00");
            this.ExpectMessages();
            this.Type(field, good);
            this.ExpectText(errorLabel, "");
        }
    }
}
