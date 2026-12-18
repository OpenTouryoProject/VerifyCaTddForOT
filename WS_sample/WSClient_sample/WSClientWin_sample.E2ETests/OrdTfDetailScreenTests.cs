using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注詳細の E2E：表示（D）・一覧から詳細への遷移（T）・論理名の引き継ぎ（DDL）</summary>
    [TestFixture]
    public class OrdTfDetailScreenTests : OrdTfDetailTestBase
    {
        // ---------------------------------------------------------------- D：受注詳細の表示

        [Test]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I01"), Basis("SC-ORD-02-I02"), Basis("SC-ORD-02-I03"), Basis("SC-ORD-02-I04"), Basis("SC-ORD-02-I06"), Basis("SC-ORD-02-I07"), Basis("SC-ORD-02-I08"), Basis("SC-ORD-02-I09"), Basis("SC-ORD-02-I10"), Basis("SC-ORD-02-I11"), Basis("SC-ORD-02-I12"), Basis("SC-ORD-02-I13"), Basis("SC-ORD-02-I14"), Basis("SC-ORD-02-I15"), Basis("SC-ORD-02-I16"), Basis("SC-ORD-02-I17"), Basis("SC-ORD-02-I18"), Basis("SC-ORD-02-I19"), Basis("SC-ORD-02-I20"), Basis("EMP-T1"), Basis("共通仕様 3 節"), Basis("共通仕様 4 節"), Basis("DEC-ORD-25")]
        public void D1_詳細_受注情報と明細と金額の表示()
        {
            string k = this.data.NewCustomer('K', phone: "03-1234-5678");
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            int e = this.data.NewEmployee(last, first);
            int s = this.data.NewShipper(mark: 'S');
            int o = this.data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2197, 3, 5, 15, 30, 0), requiredDate: new DateTime(2197, 4, 1),
                shipVia: s, freight: 34.50m, shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            int pM = this.data.NewProduct(mark: 'M', unitsInStock: 17);
            int pX = this.data.NewProduct(mark: 'X', unitsInStock: 0);
            int pA = this.data.NewProduct(mark: 'A', unitsInStock: 5);
            this.data.NewDetail(o, pM, 50.00m, 2, 0.25f);
            this.data.NewDetail(o, pX, 20.00m, 3, 0.05f);
            this.data.NewDetail(o, pA, 100.00m, 12, 0.15f);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            Assert.That(this.T("lblStatus"), Is.EqualTo("未出荷"));
            Assert.That(this.T("lblCustomerName"), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(this.T("lblCustomerPhone"), Is.EqualTo("03-1234-5678"));
            Assert.That(this.T("lblEmployeeName"), Is.EqualTo(last + " " + first));
            Assert.That(this.T("lblOrderDate"), Is.EqualTo("2197/03/05"));
            Assert.That(this.T("lblRequiredDate"), Is.EqualTo("2197/04/01"));
            Assert.That(this.T("lblShippedDate"), Is.EqualTo(""));
            Assert.That(this.T("lblShipperName"), Is.EqualTo(this.data.ShipperNames[s]));
            Assert.That(this.T("lblShipName"), Is.EqualTo("ShipTo Co"));
            Assert.That(this.T("lblShipAddress"), Is.EqualTo("4-5-6 Ginza"));
            Assert.That(this.T("lblShipCity"), Is.EqualTo("Chuo"));
            Assert.That(this.T("lblShipRegion"), Is.EqualTo("Tokyo"));
            Assert.That(this.T("lblShipPostalCode"), Is.EqualTo("104-0061"));
            Assert.That(this.T("lblShipCountry"), Is.EqualTo("Japan"));
            Assert.That(Ui.GridHeaders(this.C("dgvDetailList")), Is.EqualTo(DetailHeaders), "明細の見出し");
            this.Eventually(() => this.DetailRows().Count, Is.EqualTo(3), "明細の行数");
            List<string[]> rows = this.DetailRows();
            Assert.That(rows[0], Is.EqualTo(new[] { this.data.ProductNames[pA], "100.00", "15%", "85.00", "12", "5", "1,020.00" }), "明細 A");
            Assert.That(rows[1], Is.EqualTo(new[] { this.data.ProductNames[pM], "50.00", "25%", "37.50", "2", "17", "75.00" }), "明細 M");
            Assert.That(rows[2], Is.EqualTo(new[] { this.data.ProductNames[pX], "20.00", "5%", "19.00", "3", "0", "57.00" }), "明細 X");
            Assert.That(this.T("lblSubtotal"), Is.EqualTo("1,152.00"));
            Assert.That(this.T("lblFreight"), Is.EqualTo("34.50"));
            Assert.That(this.T("lblTotal"), Is.EqualTo("1,186.50"));
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("SC-ORD-02-I05"), Basis("DEC-ORD-18")]
        public void D2_詳細_顧客住所は空の要素を詰めて連結する()
        {
            string k = this.data.NewCustomer('K', address: "A1", city: "C1", region: null, postalCode: "", country: "Jp");
            string k2 = this.data.NewCustomer('K', address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            int o = this.data.NewOrder(customerId: k);
            int o2 = this.data.NewOrder(customerId: k2);
            this.OpenAndSearch(k);
            this.OpenDetail(o);
            string a0 = this.T("lblCustomerAddress");
            this.Back();
            this.SelectCustomer(k2);
            this.Search();
            this.OpenDetail(o2);
            string a2 = this.T("lblCustomerAddress");

            int gap0 = MaxGap(a0, "A1", "C1", "Jp");
            int gap2 = MaxGap(a2, "A1", "C1", "R1", "P1", "Jp");
            Assert.That(gap0, Is.LessThanOrEqualTo(gap2), "空の要素の分の区切りが残っている（K：" + a0 + " / K2：" + a2 + "）");
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I02"), Basis("ORD-T7"), Basis("DEC-ORD-78"), Basis("SC-ORD-02-B02"), Basis("SC-ORD-02-B06"), Basis("規約：画面共通"), Basis("DEC-ORD-27"), Basis("SC-ORD-02-B01"), Basis("ORD-T4")]
        [TestCase("NULL", "未出荷", true)]
        [TestCase("2197/03/10", "出荷済", false)]
        [TestCase("2197/04/02", "納期遅延", false)]
        public void D3_詳細_メインボタンと削除の活性と状況(string shipped, string status, bool deletable)
        {
            string k = this.NewCustomerK();
            DateTime? sd = shipped == "NULL" ? (DateTime?)null : DateTime.ParseExact(shipped, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2197, 4, 1), shippedDate: sd);
            this.AddLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            Assert.That(this.T("lblStatus"), Is.EqualTo(status));
            AutomationElement footer = this.C("pnlFooter");
            Assert.That(Ui.FindByPrefix(footer, "btnMain").Count, Is.EqualTo(5), "フッタのメインボタンの数");
            Assert.That(this.T("btnMain1"), Is.EqualTo("削除"), "btnMain1 のキャプション");
            Assert.That(this.IsEnabled("btnMain1"), Is.EqualTo(deletable), "btnMain1 の活性");
            for (int i = 2; i <= 5; i++) Assert.That(this.IsEnabled("btnMain" + i), Is.False, "btnMain" + i + " の活性");
            Assert.That(this.T("btnBack"), Is.EqualTo("一覧へ戻る"), "btnBack のキャプション");
            Assert.That(this.IsEnabled("btnBack"), Is.True, "btnBack の活性");
            Assert.That(this.C("btnBack").BoundingRectangle.Top, Is.GreaterThanOrEqualTo(this.C("dgvDetailList").BoundingRectangle.Bottom), "btnBack は dgvDetailList より下");
            Assert.That(Ui.FindByPrefix(footer, "btnBack").Count, Is.EqualTo(0), "btnBack はフッタの外");
            // ED-1（OrdTfEditCase5）：編集ボタンの配置と活性。出荷日 NULL のときだけ活性（ORD-T4。納期遅延を含む出荷済は非活性）。遷移だけのボタンなのでフッタの外・画面上部
            Assert.That(this.T("btnEdit"), Is.EqualTo("編集"), "btnEdit のキャプション");
            Assert.That(this.IsEnabled("btnEdit"), Is.EqualTo(deletable), "btnEdit の活性");
            Assert.That(Ui.FindByPrefix(footer, "btnEdit").Count, Is.EqualTo(0), "btnEdit はフッタの外");
            Assert.That(this.C("btnEdit").BoundingRectangle.Bottom, Is.LessThanOrEqualTo(this.C("dgvDetailList").BoundingRectangle.Top), "btnEdit は dgvDetailList より上（画面上部）");
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I17"), Basis("共通仕様 4 節")]
        public void D4_詳細_廃番商品は商品名に付記し在庫がNULLなら空()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k);
            int p = this.data.NewProduct(mark: 'P', unitsInStock: 5);
            int q = this.data.NewProduct(mark: 'Q', discontinued: true, unitsInStock: null);
            this.data.NewDetail(o, p, 10.00m, 1, 0f);
            this.data.NewDetail(o, q, 10.00m, 1, 0f);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            this.Eventually(() => this.DetailRows().Count, Is.EqualTo(2), "明細の行数");
            List<string[]> rows = this.DetailRows();
            Assert.That(rows[0][0], Is.EqualTo(this.data.ProductNames[p]), "1 行目の商品名");
            Assert.That(rows[0][0], Does.Not.Contain("（廃番）"));
            Assert.That(rows[0][5], Is.EqualTo("5"), "1 行目の在庫");
            Assert.That(rows[1][0], Does.Contain(this.data.ProductNames[q]));
            Assert.That(rows[1][0], Does.Contain("（廃番）"));
            Assert.That(rows[1][5], Is.EqualTo(""), "2 行目の在庫（NULL は空）");
        }

        [Test]
        [Basis("DEC-ORD-25"), Basis("DEC-ORD-26"), Basis("SC-ORD-02-I17"), Basis("SC-ORD-02-I18"), Basis("共通仕様 3 節")]
        public void D5_詳細_割引率と価格の表示()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, freight: 0m);
            int a = this.data.NewProduct(mark: 'A'), m = this.data.NewProduct(mark: 'M'), x = this.data.NewProduct(mark: 'X');
            this.data.NewDetail(o, a, 0.50m, 3, 0.15f);
            this.data.NewDetail(o, m, 100.00m, 1, 0.125f);
            this.data.NewDetail(o, x, 20.00m, 1, 0f);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            this.Eventually(() => this.DetailRows().Count, Is.EqualTo(3), "明細の行数");
            List<string[]> rows = this.DetailRows();
            Assert.That(rows[0][2], Is.EqualTo("15%"));
            Assert.That(rows[0][3], Is.EqualTo("0.43"), "価格（0.425 を四捨五入）");
            Assert.That(rows[0][6], Is.EqualTo("1.28"), "明細金額（0.425 × 3 = 1.275 を丸める）");
            Assert.That(rows[1][2], Is.EqualTo("12.5%"));
            Assert.That(rows[1][3], Is.EqualTo("87.50"));
            Assert.That(rows[1][6], Is.EqualTo("87.50"));
            Assert.That(rows[2][2], Is.EqualTo("0%"));
            Assert.That(rows[2][3], Is.EqualTo("20.00"));
            Assert.That(rows[2][6], Is.EqualTo("20.00"));
            Assert.That(this.T("lblSubtotal"), Is.EqualTo("108.78"), "小計（丸めた明細金額の合計）");
            Assert.That(this.T("lblFreight"), Is.EqualTo("0.00"));
            Assert.That(this.T("lblTotal"), Is.EqualTo("108.78"));
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("共通仕様 4 節"), Basis("DEC-CMN-02"), Basis("DEC-CMN-03"), Basis("ORD-T7")]
        public void D6_詳細_NULLは空欄で金額は0()
        {
            int o = this.data.NewOrder(customerId: null, freight: null);
            this.OpenOrdTf();
            this.ClickHeader("OrderID");
            this.ClickHeader("OrderID");
            this.Eventually(() => this.OrderIds().FirstOrDefault(), Is.EqualTo(Id(o)), "（前提）先頭行の受注 ID（受注 ID の降順）");
            this.OpenDetail(o);

            foreach (string id in new[] { "lblCustomerName", "lblCustomerPhone", "lblCustomerAddress", "lblEmployeeName", "lblOrderDate", "lblRequiredDate",
                "lblShippedDate", "lblShipperName", "lblShipName", "lblShipAddress", "lblShipCity", "lblShipRegion", "lblShipPostalCode", "lblShipCountry", "lblFreight" })
                Assert.That(this.T(id), Is.EqualTo(""), id);
            Assert.That(this.T("lblStatus"), Is.EqualTo("未出荷"));
            Assert.That(this.DetailRows().Count, Is.EqualTo(0));
            Assert.That(this.T("lblSubtotal"), Is.EqualTo("0.00"));
            Assert.That(this.T("lblTotal"), Is.EqualTo("0.00"));
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("DEC-ORD-24"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("規約：画面共通")]
        public void D7_詳細_商品マスタに無い明細は付記して小計に含め警告を出す()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, freight: 5.00m);
            int za = this.data.NewProduct(mark: 'Z'), zb = this.data.NewProduct(mark: 'Z');
            int a = this.data.NewProduct(mark: 'A', unitsInStock: 7);
            this.data.NewDetail(o, a, 10.00m, 2, 0f);
            this.data.NewDetail(o, zb, 20.00m, 3, 0f);
            this.data.NewDetail(o, za, 100.00m, 1, 0f);
            this.data.DeleteProduct(za);
            this.data.DeleteProduct(zb);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            this.Eventually(() => this.DetailRows().Count, Is.EqualTo(3), "明細の行数");
            List<string[]> rows = this.DetailRows();
            Assert.That(rows[0][0], Is.EqualTo(this.data.ProductNames[a]));
            Assert.That(rows[0][5], Is.EqualTo("7"));
            Assert.That(rows[1][0], Is.EqualTo("（商品マスタに無い：ID " + za + "）"), "Za の商品名");
            Assert.That(rows[1][5], Is.EqualTo(""), "Za の在庫");
            Assert.That(rows[2][0], Is.EqualTo("（商品マスタに無い：ID " + zb + "）"), "Zb の商品名");
            Assert.That(rows[2][5], Is.EqualTo(""), "Zb の在庫");
            Assert.That(rows[1][0], Does.Not.Contain("（廃番）"));
            Assert.That(this.T("lblSubtotal"), Is.EqualTo("180.00"));
            Assert.That(this.T("lblTotal"), Is.EqualTo("185.00"));
            this.ExpectMessages(Msg(Warn, MsgMissing));
        }

        [Test]
        [Basis("規約：WindowsForms"), Basis("規約：画面共通")]
        public void D8_詳細_基底フォームの部品()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            this.C("pnlFooter");
            this.C("pnlMessageArea");
            Assert.That(this.IsEnabled("ddlTransmission"), Is.True, "ddlTransmission の活性");
            Assert.That(Ui.ComboSelected(this.C("ddlTransmission")), Is.EqualTo("ASP.NET WebAPI呼出（E2E 中継）"), "ddlTransmission の選択");
            Assert.That(Ui.ComboItems(this.C("ddlTransmission")), Does.Contain("ASP.NET WebAPI呼出（E2E 中継）"));
        }

        // ---------------------------------------------------------------- T：一覧から詳細への遷移

        [Test]
        [Basis("EV-ORD-106"), Basis("SC-ORD-01-I06"), Basis("画面遷移（SC-ORD-01 → SC-ORD-02）"), Basis("EV-ORD-201"), Basis("決定 4")]
        public void T1_遷移_受注IDを選ぶと詳細へ遷移する()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            Assert.That(this.Rows()[1][0], Is.EqualTo(Id(ids[1])), "（前提）2 行目の受注 ID");

            this.OpenDetail(ids[1]);

            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(ids[1])), "選んだ行の受注 ID（1 行目・3 行目でない）");
            Assert.That(this.T("lblCustomerName"), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(this.App.UsableWindow("OrdTfList"), Is.Null, "操作できる OrdTfList の窓が残っている");
        }

        [Test]
        [Basis("EV-ORD-106"), Basis("決定 5")]
        public void T2_遷移_受注ID以外のセルを選んでも遷移しない()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            int received = this.Proxy.Received;

            this.ClickCell(0, 1);
            Thread.Sleep(2000);   // 「何も起きない」の確かめ（固定で 1 回。テスト仕様 1.5）
            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "顧客名のセルの選択で詳細が出た");
            this.ClickCell(0, 3);
            Thread.Sleep(2000);

            Assert.That(this.Proxy.Received, Is.EqualTo(received), "受信件数が変わった");
            Assert.That(this.OrderIds(), Is.EqualTo(Ids(new[] { ids[2], ids[1], ids[0] })), "一覧が変わった");
            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細が出た");
            Assert.That(this.App.UsableWindow("OrdTfList"), Is.Not.Null, "OrdTfList が操作できる窓でない");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("EV-ORD-106"), Basis("ERR-NOTFOUND"), Basis("F-2"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-19"), Basis("規約：画面共通")]
        public void T3_遷移_一覧に出た後で消された受注を選ぶと一覧へ戻りエラーを表示する()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            List<int> ids = this.data.NewOrdersSequence(k, 25, Start2197);
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectHead(5, ids[4]);
            this.SelectCustomer(l);   // 検索しない（入力欄の今の値が、保持した状態〔K〕と違う前提にする）
            TestData.DeleteOrder(ids[4]);

            this.OpenDetail(ids[4], expectDetail: false);
            this.ExpectListShown();

            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細が出た");
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(24));
            this.ExpectRows(new[] { ids[3], ids[2], ids[1], ids[0] });
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104")]
        public void T4_遷移_一覧へ戻るときページが無くなっていたら最終ページ()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 41, Start2197);
            this.OpenAndSearch(k);
            this.LastPage();
            this.ExpectView(Pg(3, 3), 3, null, TotalText(41));
            this.ExpectHead(1, ids[0]);
            TestData.DeleteOrder(ids[0]);

            this.OpenDetail(ids[0], expectDetail: false);
            this.ExpectListShown();

            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectHead(20, ids[20]);
            this.PrevPage();
            this.ExpectView(Pg(1, 2), 1, null, TotalText(40));
            this.ExpectHead(20, ids[40]);
        }

        // ---------------------------------------------------------------- DDL：論理名の引き継ぎ

        [Test]
        [Basis("規約：WindowsForms"), Basis("決定 7")]
        public void DDL1_ドロップダウン_一覧で選んだ論理名が詳細と復帰後の一覧で保たれる()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k);
            this.OpenAndSearch(k);
            this.SelectCombo("ddlTransmission", "InProcess呼出（受注一覧）");
            int n = this.Proxy.Completed;

            this.OpenDetail(o, call: false);   // InProcess：サーバ（中継）を通らないので、完了件数を待たない
            Thread.Sleep(2000);
            Assert.That(Ui.ComboSelected(this.C("ddlTransmission")), Is.EqualTo("InProcess呼出（受注一覧）"), "詳細の ddlTransmission");
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "詳細の読み込みが中継を通った");

            this.Back(call: false);
            Thread.Sleep(2000);
            Assert.That(Ui.ComboSelected(this.C("ddlTransmission")), Is.EqualTo("InProcess呼出（受注一覧）"), "復帰後の一覧の ddlTransmission");
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "復帰が中継を通った");
        }

        // ---------------------------------------------------------------- SW-06：詳細の出荷更新ボタン（OrdTfShipCase5）

        [Test]
        [Basis("SC-ORD-02-B03"), Basis("EV-ORD-205")]
        [TestCase(false)]
        [TestCase(true)]
        public void SW06_詳細_出荷更新ボタン(bool shipped)
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shippedDate: shipped ? (DateTime?)new DateTime(2198, 4, 5) : null);
            this.AddLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            Assert.That(this.T("btnShip"), Is.EqualTo("出荷更新"), "btnShip のキャプション");
            Assert.That(this.IsEnabled("btnShip"), Is.True, "btnShip の活性（常時。出荷済でも）");
            Assert.That(Ui.FindByPrefix(this.C("pnlFooter"), "btnShip").Count, Is.EqualTo(0), "btnShip はフッタの外");
            Assert.That(this.C("btnShip").BoundingRectangle.Bottom, Is.LessThanOrEqualTo(this.C("dgvDetailList").BoundingRectangle.Top), "btnShip は dgvDetailList より上（画面上部）");
            Assert.That(this.IsEnabled("btnEdit"), Is.EqualTo(!shipped), "btnEdit の活性は出荷日の有無のまま");
            Assert.That(this.IsEnabled("btnMain1"), Is.EqualTo(!shipped), "btnMain1（削除）の活性は出荷日の有無のまま");
        }
    }
}
