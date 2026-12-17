//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）E2E テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEditSaveTests
//* クラス日本語名  ：受注詳細（登録・編集）の保存・商品マスタに無い明細の保存・キャンセルの E2E（SV・MS・CN）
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
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注詳細（登録・編集）：保存（SV。EV-ORD-308）・商品マスタに無い明細の保存（MS。DEC-ORD-76・82・83）・キャンセル（CN。EV-ORD-309）</summary>
    [TestFixture]
    public class OrdTfEditSaveTests : OrdTfEditTestBase
    {
        private static readonly string[] ShipFields = { "txtShipName", "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry" };

        /// <summary>顧客・担当者・商品 1 行を入れた登録画面の状態にする（保存の前の下ごしらえ）</summary>
        private void FillMinimalNew(Ctx c)
        {
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.FillLine(1, c.P1, 1);
        }

        // ---------------------------------------------------------------- SV：保存

        [Test]
        [Basis("EV-ORD-308"), Basis("DEC-ORD-35"), Basis("SC-ORD-02"), Basis("OD-T2"), Basis("規約：WindowsForms")]
        public void SV1_保存_登録に成功すると詳細へ遷移しDBに登録される()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.Choose("ddlShipper", this.data.ShipperNames[c.S]);
            this.Type("txtOrderDate", "2197/03/05"); this.Type("txtRequiredDate", "2197/04/01"); this.Type("txtFreight", "10");
            string[] ship = { "SN", "SA", "SC", "SR", "SP", "SK" };
            for (int i = 0; i < 6; i++) this.Type(ShipFields[i], ship[i]);
            this.FillLine(1, c.P1, 2);
            this.Type("txtLineUnitPrice1", "12.50"); this.Type("txtLineDiscount1", "0.15");
            this.AddLineRow();
            this.FillLine(2, c.P2, 1);
            int id = this.SaveToDetail();

            this.ExpectMessages(Msg(Info, MsgSaved(id)));
            this.ExpectText("lblCustomerName", c.K.Name); this.ExpectText("lblEmployeeName", c.E.Name); this.ExpectText("lblShipperName", this.data.ShipperNames[c.S]);
            this.ExpectText("lblOrderDate", "2197/03/05"); this.ExpectText("lblRequiredDate", "2197/04/01"); this.ExpectText("lblFreight", "10.00");
            string[] labels = { "lblShipName", "lblShipAddress", "lblShipCity", "lblShipRegion", "lblShipPostalCode", "lblShipCountry" };
            for (int i = 0; i < 6; i++) this.ExpectText(labels[i], ship[i]);
            List<string[]> rows = this.DetailRows();
            Assert.That(rows.Count, Is.EqualTo(2), "明細の行数");
            Assert.That(new[] { rows[0][0], rows[0][1], rows[0][2], rows[0][3], rows[0][4], rows[0][6] }, Is.EqualTo(new[] { c.P1.Name, "12.50", "15%", "10.63", "2", "21.25" }), "P1 の行");
            Assert.That(new[] { rows[1][0], rows[1][1], rows[1][2], rows[1][3], rows[1][4], rows[1][6] }, Is.EqualTo(new[] { c.P2.Name, "20.00", "0%", "20.00", "1", "20.00" }), "P2 の行");
            this.ExpectTotals("41.25", "51.25");
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(1));
            TestData.OrderRow o = TestData.GetOrder(id);
            Assert.That(o.CustomerID, Is.EqualTo(c.K.Id)); Assert.That(o.EmployeeID, Is.EqualTo(c.E.Id));
            Assert.That(o.OrderDate, Is.EqualTo(new DateTime(2197, 3, 5))); Assert.That(o.RequiredDate, Is.EqualTo(new DateTime(2197, 4, 1)));
            Assert.That(o.ShippedDate, Is.Null); Assert.That(o.ShipVia, Is.EqualTo(c.S)); Assert.That(o.Freight, Is.EqualTo(10m));
            Assert.That(new[] { o.ShipName, o.ShipAddress, o.ShipCity, o.ShipRegion, o.ShipPostalCode, o.ShipCountry }, Is.EqualTo(ship));
            Assert.That(o.RowVersion, Is.EqualTo(1));
            List<TestData.DetailRow> d = TestData.GetDetails(id);
            Assert.That(d.Count, Is.EqualTo(2));
            Assert.That(d[0].ProductID, Is.EqualTo(c.P1.Id)); Assert.That(d[0].UnitPrice, Is.EqualTo(12.50m)); Assert.That(d[0].Quantity, Is.EqualTo(2));
            Assert.That((double)d[0].Discount, Is.EqualTo(0.15).Within(0.0001)); Assert.That(d[0].RowVersion, Is.EqualTo(1));
            Assert.That(d[1].ProductID, Is.EqualTo(c.P2.Id)); Assert.That(d[1].UnitPrice, Is.EqualTo(20m)); Assert.That(d[1].Quantity, Is.EqualTo(1));
            Assert.That((double)d[1].Discount, Is.EqualTo(0).Within(0.0001)); Assert.That(d[1].RowVersion, Is.EqualTo(1));
        }

        [Test]
        [Basis("DEC-ORD-36"), Basis("DEC-ORD-01"), Basis("EV-ORD-308"), Basis("共通仕様 4 節")]
        public void SV2_保存_空の項目はNULLで保存し送料は0()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.Type("txtRequiredDate", ""); this.Choose("ddlShipper", ""); this.Type("txtFreight", "");
            foreach (string f in ShipFields) this.Type(f, "");
            this.FillLine(1, c.P1, 1);
            int id = this.SaveToDetail();

            TestData.OrderRow o = TestData.GetOrder(id);
            Assert.That(o.RequiredDate, Is.Null, "RequiredDate"); Assert.That(o.ShipVia, Is.Null, "ShipVia");
            Assert.That(o.Freight, Is.EqualTo(0m), "Freight（空のまま保存は 0）");
            Assert.That(new[] { o.ShipName, o.ShipAddress, o.ShipCity, o.ShipRegion, o.ShipPostalCode, o.ShipCountry }, Is.All.Null, "出荷先は NULL（空文字でない）");
            Assert.That(o.ShippedDate, Is.Null);
            Assert.That(TestData.GetDetails(id).Count, Is.EqualTo(1));
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("VAL-REQUIRED"), Basis("ORD-T1"), Basis("DEC-ORD-48"), Basis("DEC-CMN-05"), Basis("EV-ORD-301")]
        public void SV3_保存_必須の項目は編集でも検証される()
        {
            Prod p = this.NewProd('A', 10.00m, 100);
            int o = this.data.NewOrder(customerId: null, employeeId: null, orderDate: null);
            this.Detail(o, p, 10.00m, 1, 0f);
            this.OpenOrdTf();
            this.ClickHeader("OrderID"); this.ClickHeader("OrderID");
            this.Eventually(() => this.OrderIds().FirstOrDefault(), Is.EqualTo(Id(o)), "（前提）先頭行の受注 ID");
            this.OpenDetail(o);
            this.OpenEdit(o);
            this.ExpectCombo("ddlCustomer", ""); this.ExpectCombo("ddlEmployee", ""); this.ExpectText("txtOrderDate", "");
            int rv = TestData.GetOrder(o).RowVersion;
            this.SaveStay();

            this.ExpectText("lblOrderId", Id(o));
            this.ExpectOnlyErrors("lblCustomerError", "lblEmployeeError", "lblOrderDateError");
            this.ExpectMessages();
            TestData.OrderRow r = TestData.GetOrder(o);
            Assert.That(r.CustomerID, Is.Null); Assert.That(r.EmployeeID, Is.Null); Assert.That(r.OrderDate, Is.Null); Assert.That(r.RowVersion, Is.EqualTo(rv));
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("OD-T6"), Basis("ORD-T4"), Basis("DEC-ORD-35")]
        public void SV4_保存_編集に成功すると詳細へ遷移し更新_削除_追加が行ごとに反映される()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P2, 20.00m, 1, 0f);
            this.Detail(o, c.P1, 10.00m, 2, 0.15f);
            int rv = TestData.GetOrder(o).RowVersion;
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            this.Type("txtLineQuantity1", "3");
            this.RemoveLineRow(2);
            this.AddLineRow();
            this.FillLine(2, c.P3, 1);
            int id = this.SaveToDetail();

            Assert.That(id, Is.EqualTo(o));
            this.ExpectMessages(Msg(Info, MsgSaved(o)));
            this.ExpectText("lblShipCity", "Osaka");
            Assert.That(this.DetailRows().Select(r => r[0]).ToList(), Is.EqualTo(new List<string> { c.P1.Name, c.P3.Name }), "明細（P2 が無い）");
            TestData.OrderRow r0 = TestData.GetOrder(o);
            Assert.That(r0.ShipCity, Is.EqualTo("Osaka")); Assert.That(r0.RowVersion, Is.EqualTo(rv + 1)); Assert.That(r0.ShippedDate, Is.Null);
            List<TestData.DetailRow> d = TestData.GetDetails(o);
            Assert.That(d.Select(x => x.ProductID).ToList(), Is.EqualTo(new List<int> { c.P1.Id, c.P3.Id }), "DB の明細（P2 の削除・P3 の挿入）");
            Assert.That(d[0].Quantity, Is.EqualTo(3)); Assert.That(d[0].RowVersion, Is.EqualTo(2), "更新した行の RowVersion");
            Assert.That(d[1].Quantity, Is.EqualTo(1)); Assert.That(d[1].UnitPrice, Is.EqualTo(30m)); Assert.That(d[1].RowVersion, Is.EqualTo(1), "挿入した行の RowVersion");
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-34")]
        public void SV5_保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示し入力を捨てる()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            TestData.BumpOrder(o, 99.00m);
            this.SaveStay();

            this.ExpectText("lblOrderId", Id(o));
            this.ExpectMessages(Msg(Err, MsgConflict));
            this.ExpectNum("txtFreight", 99m);
            this.ExpectText("txtShipCity", "Chuo");
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
            this.Type("txtShipCity", "Kyoto");
            this.SaveToDetail();
            this.ExpectMessages(Msg(Info, MsgSaved(o)));
            this.ExpectText("lblShipCity", "Kyoto");
            this.ExpectText("lblFreight", "99.00");
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28")]
        public void SV6_保存_編集中に消されたらERR_NOTFOUNDで保持した一覧状態の一覧へ()
        {
            Ctx c = this.NewCtx();
            List<int> ids = this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.Detail(ids[4], c.P1, 10.00m, 1, 0f);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenDetail(ids[4]);
            this.OpenEdit(ids[4]);
            this.Type("txtShipCity", "Zzz");
            TestData.DeleteOrder(ids[4]);
            Ui.InvokeAsync(this.C("btnMain1"));

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectListState(c.K, Pg(2, 2), TotalText(24), 4);
        }

        [Test]
        [Basis("DEC-ORD-87"), Basis("ORD-T4"), Basis("ERR-CONFLICT"), Basis("EV-ORD-301"), Basis("EV-ORD-308"), Basis("規約：画面共通")]
        public void SV7_保存_出荷確定の後の保存は詳細へ戻りERR_CONFLICTと出荷済のエラーを出して書き換えない()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            TestData.ShipOrder(o);
            int rv = TestData.GetRowVersion(o);
            Ui.InvokeAsync(this.C("btnMain1"));

            this.ExpectDetailShown();
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectMessagesAnyOrder(Msg(Err, MsgConflict), Msg(Err, MsgShipped));
            TestData.OrderRow r = TestData.GetOrder(o);
            Assert.That(r.ShipCity, Is.EqualTo("Chuo")); Assert.That(r.RowVersion, Is.EqualTo(rv));
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(1));
        }

        [Test]
        [Basis("VAL-DATE"), Basis("VAL-REQUIRED"), Basis("DEC-ORD-29"), Basis("DEC-ORD-09"), Basis("DEC-ORD-30"), Basis("DEC-CMN-05")]
        [TestCase("abc")]
        [TestCase("2197-03-05")]
        [TestCase("2197/1/5")]
        [TestCase("2197/02/30")]
        [TestCase("   ")]
        public void SV8_保存_受注日の形式の違反は項目の直下に出て保存しない(string bad)
        {
            Ctx c = this.NewCtx();
            this.FillMinimalNew(c);
            this.Type("txtOrderDate", bad);
            this.SaveStay();

            this.ExpectText("lblOrderId", NewLabel);
            this.Eventually(() => this.T("lblOrderDateError"), Is.Not.EqualTo(""), "lblOrderDateError");
            this.ExpectText("lblRequiredDateError", "");
            this.ExpectMessages();
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
            this.Type("txtOrderDate", "2197/03/05");
            this.SaveToDetail();
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(1));
        }

        [Test]
        [Basis("VAL-DATE"), Basis("DEC-ORD-29"), Basis("DEC-ORD-30"), Basis("DEC-CMN-05")]
        [TestCase("abc")]
        [TestCase("   ")]
        public void SV9_保存_要求納期の形式の違反は項目の直下に出て空白だけは未指定として保存できる(string value)
        {
            Ctx c = this.NewCtx();
            this.FillMinimalNew(c);
            this.Type("txtRequiredDate", value);
            if (value == "abc")
            {
                this.SaveStay();
                this.Eventually(() => this.T("lblRequiredDateError"), Is.Not.EqualTo(""), "lblRequiredDateError");
                this.ExpectMessages();
                Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
                this.Type("txtRequiredDate", "");
                this.SaveToDetail();
                Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(1));
            }
            else
            {
                int id = this.SaveToDetail();
                Assert.That(TestData.GetOrder(id).RequiredDate, Is.Null, "RequiredDate");
            }
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("ERR-VALIDATION"), Basis("ORD-T3"), Basis("OD-T3"), Basis("DEC-CMN-04"), Basis("DEC-ORD-31"), Basis("DEC-ORD-89")]
        public void SV10_保存_検証エラーが複数なら1行ずつ出て入力と廃番の商品の選択を保つ()
        {
            Ctx c = this.NewCtx();
            Prod p = this.NewProd('D', 10.00m, 100);
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.Type("txtOrderDate", "2197/04/02"); this.Type("txtRequiredDate", "2197/04/01");
            this.FillLine(1, p, 1);
            TestData.SetDiscontinued(p.Id);
            this.SaveStay();

            this.ExpectText("lblOrderId", NewLabel);
            this.Eventually(() => this.Messages().Count, Is.EqualTo(2), "エラーの行の数（1 行にまとめない）");
            List<string> m = this.Messages();
            Assert.That(m, Does.Contain(Msg(Err, MsgDiscontinued)));
            Assert.That(m.All(x => x.StartsWith(Err + "：")), Is.True, "すべてエラー");
            Assert.That(m.Count(x => x != Msg(Err, MsgDiscontinued) && x.Length > (Err + "：").Length), Is.EqualTo(1), "もう 1 件は空でない別の文言");
            this.ExpectOnlyErrors();   // lbl…Error（受注情報 12）がすべて空・表の下の違反が 0 件
            this.ExpectCombo("ddlCustomer", c.K.Name); this.ExpectCombo("ddlEmployee", c.E.Name);
            this.ExpectText("txtOrderDate", "2197/04/02"); this.ExpectText("txtRequiredDate", "2197/04/01");
            Assert.That(this.LineProductText(1), Does.Contain(p.Name), "廃番にした P の選択が残る");
            this.ExpectOptionPresent(1, this.LineProductText(1));   // その行の選択肢に P が在る
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
        }

        [Test]
        [Basis("DEC-ORD-89"), Basis("ERR-VALIDATION"), Basis("OD-T3"), Basis("EV-ORD-308"), Basis("DEC-ORD-49")]
        [TestCase("足した行")]
        [TestCase("商品を替えた行")]
        public void SV11_保存_編集で足した行_替えた行の商品が廃番になっても選択を残す(string kind)
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            Prod target;
            int row;
            if (kind == "足した行") { this.AddLineRow(); this.FillLine(2, c.P2, 1); target = c.P2; row = 2; }
            else { this.PickProduct(1, c.P3); target = c.P3; row = 1; }
            TestData.SetDiscontinued(target.Id);
            this.SaveStay();

            this.ExpectText("lblOrderId", Id(o));
            this.ExpectMessages(Msg(Err, MsgDiscontinued));
            Assert.That(this.LineProductText(row), Does.Contain(target.Name), "その行の選択が残る");
            this.ExpectOptionPresent(row, this.LineProductText(row));   // その行の選択肢に在る
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
            Assert.That(TestData.GetDetails(o).Select(x => x.ProductID).ToList(), Is.EqualTo(new List<int> { c.P1.Id }), "DB の明細は P1 のまま");
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("ERR-VALIDATION"), Basis("VAL-REQUIRED"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("DEC-ORD-43"), Basis("DEC-ORD-30"), Basis("DEC-ORD-31"), Basis("DEC-CMN-19"), Basis("規約：WindowsForms 36 回目の決定 2")]
        public void SV12_保存_項目単位は項目の直下_関連チェックは共通メッセージ領域に出て留まり直せば保存できる()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Type("txtOrderDate", "2197/04/02"); this.Type("txtRequiredDate", "2197/04/01");
            this.Type("txtShipName", "手入力");
            this.SaveStay();

            this.ExpectText("lblOrderId", NewLabel);
            this.Eventually(() => this.T("lblEmployeeError"), Is.Not.EqualTo(""), "lblEmployeeError");
            this.Eventually(() => this.LineErrors().Count, Is.EqualTo(2), "表の下の違反（商品が空の行 1：商品と単価）");
            List<string> lineErrs = this.LineErrors();
            Assert.That(lineErrs.Count(e => e.Contains("行 1") && e.Contains("商品")), Is.EqualTo(1), "違反の文に行の番号と項目の名前（商品）");
            Assert.That(lineErrs.Count(e => e.Contains("行 1") && e.Contains("単価")), Is.EqualTo(1), "違反の文に行の番号と項目の名前（単価）");
            foreach (string e in new[] { "lblCustomerError", "lblOrderDateError", "lblRequiredDateError" }) this.ExpectText(e, "");
            this.Eventually(() => this.Messages().Count, Is.EqualTo(1), "共通メッセージ領域の行（関連チェックの 1 件）");
            string m = this.Messages()[0];
            Assert.That(m, Does.StartWith(Err + "：")); Assert.That(m.Length, Is.GreaterThan((Err + "：").Length));
            Assert.That(m, Does.Not.Contain(MsgNoLine), "商品が空の行も行に数える");
            this.ExpectText("txtShipName", "手入力"); this.ExpectText("txtOrderDate", "2197/04/02");
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
            this.Choose("ddlEmployee", c.E.Name); this.Type("txtRequiredDate", "2197/04/10"); this.FillLine(1, c.P1, 1);
            this.SaveToDetail();
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(1));
        }

        [Test]
        [Basis("VAL-LENGTH"), Basis("TableSchema Orders"), Basis("DEC-CMN-05"), Basis("DEC-ORD-30")]
        public void SV13_保存_出荷先の桁数の違反は項目の直下に出て最大の桁は保存できる()
        {
            Ctx c = this.NewCtx();
            this.FillMinimalNew(c);
            int[] max = { 40, 60, 15, 15, 10, 15 };
            for (int i = 0; i < 6; i++) this.Type(ShipFields[i], new string('a', max[i] + 1));
            this.SaveStay();

            this.ExpectText("lblOrderId", NewLabel);
            foreach (string f in ShipFields) { string e = f.Replace("txt", "lbl") + "Error"; this.Eventually(() => this.T(e), Is.Not.EqualTo(""), e); }
            this.ExpectMessages();
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
            string[] ok = new string[6];
            for (int i = 0; i < 6; i++) { ok[i] = new string((char)('b' + i), max[i]); this.Type(ShipFields[i], ok[i]); }
            int id = this.SaveToDetail();
            TestData.OrderRow o = TestData.GetOrder(id);
            Assert.That(new[] { o.ShipName, o.ShipAddress, o.ShipCity, o.ShipRegion, o.ShipPostalCode, o.ShipCountry }, Is.EqualTo(ok));
        }

        // ---------------------------------------------------------------- MS：商品マスタに無い明細の保存

        /// <summary>EO ＋ 明細 2 行（P1 と、消した Za）の受注。編集を開く（警告が出る）</summary>
        private int OpenMsEdit(Ctx c, out Prod za)
        {
            za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenEditOf(c, o);
            this.ExpectMessages(Msg(Warn, MsgMissing));
            return o;
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("VAL-EXISTS"), Basis("DEC-ORD-76")]
        public void MS1_編集_商品マスタに無い明細の数量を変えて保存できる()
        {
            Ctx c = this.NewCtx();
            Prod za;
            int o = this.OpenMsEdit(c, out za);
            this.Type("txtLineQuantity2", "2");
            this.SaveToDetail();

            Assert.That(this.DetailRows().Any(r => r[0].Contains(MsgMissingName(za.Id)) && r[4] == "2"), Is.True, "詳細に Za の行（数量 2）");
            List<TestData.DetailRow> d = TestData.GetDetails(o);
            Assert.That(d.Single(x => x.ProductID == za.Id).Quantity, Is.EqualTo(2));
            Assert.That(d.Single(x => x.ProductID == za.Id).RowVersion, Is.EqualTo(2));
            Assert.That(d.Single(x => x.ProductID == c.P1.Id).RowVersion, Is.EqualTo(1), "変えていない行は更新しない");
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        [Test]
        [Basis("EV-ORD-305"), Basis("EV-ORD-308"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82")]
        public void MS2_編集_商品マスタに無い明細の行を削除して保存できる()
        {
            Ctx c = this.NewCtx();
            Prod za;
            int o = this.OpenMsEdit(c, out za);
            this.RemoveLineRow(2);
            this.ExpectMessages();
            int id = this.SaveToDetail();
            this.ExpectMessages(Msg(Info, MsgSaved(id)));
            Assert.That(TestData.GetDetails(o).Select(x => x.ProductID).ToList(), Is.EqualTo(new List<int> { c.P1.Id }));
        }

        [Test]
        [Basis("EV-ORD-306"), Basis("EV-ORD-308"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82")]
        public void MS3_編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる()
        {
            Ctx c = this.NewCtx();
            Prod za;
            int o = this.OpenMsEdit(c, out za);
            this.PickProduct(2, c.P2);
            this.ExpectNum("txtLineUnitPrice2", 20m);
            this.ExpectMessages();
            this.SaveToDetail();
            List<TestData.DetailRow> d = TestData.GetDetails(o);
            Assert.That(d.Select(x => x.ProductID).OrderBy(x => x).ToList(), Is.EqualTo(new List<int> { c.P1.Id, c.P2.Id }.OrderBy(x => x).ToList()), "Za が無く P2 が在る");
            Assert.That(d.Single(x => x.ProductID == c.P2.Id).RowVersion, Is.EqualTo(1));
            Assert.That(d.Single(x => x.ProductID == c.P1.Id).RowVersion, Is.EqualTo(1), "P1 の行はそのまま");
        }

        [Test]
        [Basis("DEC-ORD-83"), Basis("DEC-ORD-82"), Basis("DEC-ORD-76"), Basis("EV-ORD-301")]
        public void MS4_編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻り保存できる()
        {
            Ctx c = this.NewCtx();
            Prod za;
            int o = this.OpenMsEdit(c, out za);
            string missing = this.LineProductText(2);   // 読み込み時の行の選択の文字（MsgMissingName を含む）
            Assert.That(missing, Does.Contain(MsgMissingName(za.Id)));
            this.PickProduct(2, c.P2);
            this.Type("txtLineUnitPrice2", "25");
            this.Type("txtLineQuantity2", "2");
            int n = this.Proxy.Completed;
            this.PickNoCall("ddlLineProduct2", missing);   // サーバを呼ばない選択：件数を待たず、行が読み込み時の形に戻るのを待つ
            this.Eventually(() => this.LineProductText(2), Does.Contain(MsgMissingName(za.Id)), "行 2 の選択");
            System.Threading.Thread.Sleep(2000);

            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "商品の情報を取りに行った");
            this.ExpectNum("txtLineUnitPrice2", 25m); this.ExpectNum("txtLineQuantity2", 2m); this.ExpectText("lblLineStock2", "");
            this.ExpectMessages(Msg(Warn, MsgMissing));
            this.SaveToDetail();
            List<TestData.DetailRow> d = TestData.GetDetails(o);
            TestData.DetailRow row = d.Single(x => x.ProductID == za.Id);
            Assert.That(row.UnitPrice, Is.EqualTo(25m)); Assert.That(row.Quantity, Is.EqualTo(2)); Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(d.Any(x => x.ProductID == c.P2.Id), Is.False, "P2 の行が無い");
        }

        [Test]
        [Basis("DEC-ORD-82"), Basis("DEC-ORD-73")]
        [TestCase("行の削除")]
        [TestCase("付け替え")]
        public void MS5_編集_商品マスタに無い明細が2行あるとき1行でも残る間は警告を消さず無くなったら消す(string kind)
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1), zb = this.NewProd('Z', 20.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.Detail(o, zb, 20.00m, 3, 0f);
            this.DeleteMissing(za); this.DeleteMissing(zb);
            this.OpenEditOf(c, o);
            this.ExpectMessages(Msg(Warn, MsgMissing));

            if (kind == "行の削除") this.RemoveLineRow(2); else this.PickProduct(2, c.P2);
            this.ExpectMessages(Msg(Warn, MsgMissing));   // もう 1 行（Zb）が残る
            if (kind == "行の削除") this.RemoveLineRow(2); else this.PickProduct(3, c.P3);
            this.ExpectMessages();
        }

        // ---------------------------------------------------------------- CN：キャンセル

        [Test]
        [Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("DEC-ORD-37")]
        public void CN1_キャンセル_編集で変更が無ければ確認なしで詳細へ()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.CancelPress();

            this.ExpectDetailShown();
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectMessages();
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("DEC-ORD-37"), Basis("規約：WindowsForms")]
        public void CN2_キャンセル_編集で変更があれば確認し取り消すと何もしない()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "X");
            string before = this.ReadForm();
            this.CancelPress();
            this.Confirm(false, MsgCancel);
            this.ExpectNothingHappens();

            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細が出た");
            this.ExpectText("lblOrderId", Id(o));
            Assert.That(this.ReadForm(), Is.EqualTo(before), "入力が変わった");
            this.ExpectText("txtShipCity", "X");
            this.ExpectMessages();
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
        }

        [Test]
        [Basis("EV-ORD-309")]
        public void CN3_キャンセル_編集で変更があり承認すると詳細へ戻る()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "X");
            int rv = TestData.GetOrder(o).RowVersion;
            this.CancelPress();
            this.Confirm(true, MsgCancel);

            this.ExpectDetailShown();
            this.ExpectText("lblOrderId", Id(o)); this.ExpectText("lblShipCity", "Chuo");
            this.ExpectMessages();
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo")); Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(rv));
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("DEC-ORD-37")]
        public void CN4_キャンセル_変更を元の値に戻せば確認なしで戻る()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "X");
            this.Type("txtShipCity", "Chuo");
            this.CancelPress();
            this.ExpectDetailShown();
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("画面遷移 F-2"), Basis("画面遷移 F-3"), Basis("DEC-ORD-37"), Basis("DEC-ORD-86"), Basis("DEC-ORD-20")]
        public void CN5_キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る()
        {
            Ctx c = this.NewCtx();
            this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenNew();
            this.PickCustomer(c.K2);
            this.CancelPress();
            this.Confirm(true, MsgCancel);

            this.ExpectList();
            this.ExpectListState(c.K, Pg(2, 2), TotalText(25), 5);
            this.ExpectMessages();
            Assert.That(TestData.CountOrdersOfCustomer(c.K2.Id), Is.EqualTo(0));
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("DEC-ORD-37"), Basis("DEC-ORD-86")]
        public void CN6_キャンセル_登録で変更が無ければ確認なしで保持した一覧状態の一覧へ()
        {
            Ctx c = this.NewCtx();
            this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenNew();
            this.CancelPress();

            this.ExpectList();
            this.ExpectListState(c.K, Pg(2, 2), TotalText(25));
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("DEC-ORD-37"), Basis("画面遷移 F-3")]
        public void CN7_キャンセル_明細の数量だけの変更も変更ありとして確認する()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtLineQuantity1", "3");
            this.CancelPress();
            this.Confirm(false, MsgCancel);
            this.ExpectNothingHappens();
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectNum("txtLineQuantity1", 3m);
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("DEC-ORD-37"), Basis("画面遷移 F-3")]
        public void CN8_キャンセル_既存の行を消しただけの変更も変更ありとして確認する()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, c.P2, 20.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.RemoveLineRow(2);
            this.CancelPress();
            this.Confirm(false, MsgCancel);
            this.ExpectNothingHappens();
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectLineCount(1);
        }

        [Test]
        [Basis("EV-ORD-309"), Basis("DEC-ORD-37"), Basis("EV-ORD-304"), Basis("EV-ORD-305")]
        public void CN9_キャンセル_登録で行を足して消し読み込んだ形に戻せば確認なしで戻る()
        {
            Ctx c = this.NewCtx();
            this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.OpenNew();
            this.AddLineRow();
            this.RemoveLineRow(2);
            this.CancelPress();

            this.ExpectList();
            this.ExpectCustomer(c.K.Id);
        }
    }
}
