using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>出荷ステータス更新ダイアログの E2E：確定（SW-20〜SW-38。EV-ORD-402）。テスト仕様 3.3</summary>
    [TestFixture]
    public class OrdTfShipSaveTests : OrdTfShipTestBase
    {
        private static readonly DateTime May1 = new DateTime(2198, 5, 1);

        [Test]
        [Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("OD-T5"), Basis("DEC-ORD-55")]
        public void SW20_確定_未出荷から確定して一覧へ戻る()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.FillOk(e);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();   // 確認のダイアログは出ない（AssertNoDialog が見る）
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            this.Eventually(() => this.Rows().Select(r => r.Take(9).ToList()).ToList()[0],
                Is.EqualTo(new List<string> { Id(e.O), this.data.CustomerNames[e.K], "", "2198/03/01", "2198/12/31", "2198/05/01", this.data.ShipperNames[e.S1], "70.00", "出荷済" }), "o の行");
            this.Eventually(() => this.Rows()[0][9], Is.EqualTo("出荷変更"), "o の行の操作列の文字（出荷日がある行）");
            ExpectDb(e.O, May1, 20.00m, 2, e.S1);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("DEC-ORD-78"), Basis("規約：画面共通")]
        public void SW21_確定_詳細から確定すると詳細が最新になる()
        {
            Es e = this.NewEs();
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            this.FillOk(e);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(e.O)), "詳細のまま");
            this.Eventually(() => this.T("lblShippedDate"), Is.EqualTo("2198/05/01"), "lblShippedDate");
            Assert.That(this.T("lblShipperName"), Is.EqualTo(this.data.ShipperNames[e.S1]), "lblShipperName");
            Assert.That(Num(this.T("lblFreight")), Is.EqualTo(20m), "lblFreight");
            Assert.That(this.T("lblStatus"), Is.EqualTo("出荷済"), "lblStatus");
            Assert.That(this.IsEnabled("btnEdit"), Is.False, "btnEdit");
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1（削除。DEC-ORD-78）");
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("ERR-VALIDATION"), Basis("VAL-REQUIRED"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        public void SW22_確定_検証エラーはダイアログに留まり項目の直下に出る()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("", "", "-1");

            this.PressMain("btnMain1");

            this.Eventually(() => this.ShipErrors().All(x => x != ""), Is.True, "3 つの lbl…Error がどれも空でない");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            Assert.That(this.Messages(), Is.Empty, "ダイアログの共通メッセージ領域が空（項目単位は出さない）");
            Assert.That(this.T("txtFreight"), Is.EqualTo("-1"), "入力が保持される");
            Assert.That(Ui.FindByPrefix(this.PC("pnlMessageArea"), "msg").Count, Is.EqualTo(0), "元画面の共通メッセージ領域が空");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("VAL-NUMERIC"), Basis("DEC-CMN-05"), Basis("DEC-ORD-56"), Basis("DEC-ORD-103")]
        [TestCase("-1")]
        [TestCase("abc")]
        [TestCase("922337203685478")]
        public void SW23_確定_送料の不正値(string freight)
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", null, freight);

            this.PressMain("btnMain1");

            this.Eventually(() => this.ShipErrors()[2], Is.Not.EqualTo(""), "lblFreightError");
            Assert.That(this.ShipErrors().Take(2).ToList(), Is.EqualTo(new List<string> { "", "" }), "ほかの項目の違反は空");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
        }

        [Test]
        [Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-ORD-57")]
        public void SW24_確定_出荷日が受注日より前は出荷日の直下()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/02/28", null, null);

            this.PressMain("btnMain1");

            this.Eventually(() => this.ShipErrors()[0], Is.EqualTo(MsgBeforeOrder), "lblShippedDateError");
            Assert.That(this.ShipErrors().Skip(1).ToList(), Is.EqualTo(new List<string> { "", "" }), "ほかの項目の違反は空");
            Assert.That(this.Messages(), Is.Empty, "ダイアログの共通メッセージ領域が空");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("VAL-DATE"), Basis("VAL-REQUIRED"), Basis("共通仕様 4 節"), Basis("DEC-ORD-56"), Basis("規約：WindowsForms 31 回目の決定 3")]
        [TestCase("2198-05-01")]
        [TestCase("2198/5/1")]
        [TestCase("2198/02/30")]
        [TestCase("  ")]
        public void SW25_確定_出荷日の形式の違反(string date)
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill(date, null, null);

            this.PressMain("btnMain1");

            this.Eventually(() => this.ShipErrors()[0], Is.Not.EqualTo(""), "lblShippedDateError");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("VAL-DATE"), Basis("DEC-ORD-58"), Basis("DEC-ORD-56")]
        public void SW26_確定_出荷日の上端は通る()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("9999/12/31", this.data.ShipperNames[e.S1], null);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            ExpectDb(e.O, new DateTime(9999, 12, 31), null, 2);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-402")]
        public void SW27_確定_検証エラーの後に直せば確定できる()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("", null, null);
            this.PressMain("btnMain1");
            this.Eventually(() => this.ShipErrors()[0], Is.Not.EqualTo(""), "1 回目：lblShippedDateError");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "1 回目：ダイアログが残る");

            this.Fill("2198/05/01", null, null);
            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            ExpectDb(e.O, May1, null, 2);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("ERR-VALIDATION"), Basis("共通仕様 4 節"), Basis("DEC-CMN-05")]
        public void SW28_確定_直した項目のエラーは消える()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("", null, "-1");
            this.PressMain("btnMain1");
            this.Eventually(() => this.ShipErrors().Select(x => x != "").ToList(), Is.EqualTo(new List<bool> { true, false, true }), "2 つの違反");

            this.Fill("2198/05/01", null, null);
            this.PressMain("btnMain1");

            this.Eventually(() => this.ShipErrors().Select(x => x != "").ToList(), Is.EqualTo(new List<bool> { false, false, true }), "直した出荷日の違反が消え、送料の違反は残る");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("PRD-T5"), Basis("ERR-BIZ"), Basis("DEC-ORD-54"), Basis("DEC-ORD-61"), Basis("規約：画面共通")]
        public void SW29_確定_在庫不足はダイアログに留まりエラーを出す()
        {
            Es e = this.NewEs(shortage: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", null, null);

            this.PressMain("btnMain1");

            this.Eventually(() => this.Messages().Count, Is.EqualTo(1), "ダイアログの共通メッセージ領域がエラー 1 行");
            string m = this.Messages()[0];
            Assert.That(m, Does.StartWith(Err + "：" + MsgShort), "在庫不足のエラー");
            Assert.That(m, Does.Contain(e.P2Name), "不足の商品名");
            Assert.That(m, Does.Not.Contain(e.P1Name), "不足でない商品名を含まない");
            Assert.That(this.T("txtShippedDate"), Is.EqualTo("2198/05/01"), "入力が保持される");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            Assert.That(Ui.FindByPrefix(this.PC("pnlMessageArea"), "msg").Count, Is.EqualTo(0), "元画面の共通メッセージ領域が空");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 1);

            TestData.SetUnitsInStock(e.P2, 5);
            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("共通仕様 7 節"), Basis("DEC-ORD-53")]
        public void SW30_確定_競合は最新を再表示する()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.BumpOrder(e.O, 99m);
            this.Fill("2198/05/01", null, "20");

            this.PressMain("btnMain1");

            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgConflict) }), "ダイアログの共通メッセージ領域（競合のエラー 1 行）");
            this.Eventually(() => Num(this.T("txtFreight")), Is.EqualTo(99m), "txtFreight（最新）");
            Assert.That(this.T("txtShippedDate"), Is.EqualTo(Today()), "入力した日付を捨てる");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, 99m, 2);
            ExpectStock(e, 10, 5);

            this.Fill("2198/05/01", null, null);
            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            ExpectDb(e.O, May1, 99m, 3);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53"), Basis("DEC-ORD-60"), Basis("OD-T5")]
        public void SW31_確定_他の利用者が先に出荷確定したら出荷済として再表示する()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.ShipOrder(e.O);
            this.Fill("2198/05/01", null, null);

            this.PressMain("btnMain1");

            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgConflict) }), "競合のエラー 1 行");
            this.Eventually(() => this.T("lblShipStatus"), Is.EqualTo("出荷済"), "lblShipStatus");
            Assert.That(this.T("btnMain1"), Is.EqualTo("出荷情報を更新"), "btnMain1");
            Assert.That(this.IsEnabled("btnMain2"), Is.True, "btnMain2 の活性");
            Assert.That(Ui.Find(this.Win, "dgvStockList"), Is.Null, "dgvStockList が見えない");
            ExpectStock(e, 10, 5);
            Assert.That(TestData.GetRowVersion(e.O), Is.EqualTo(2), "RowVersion");
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53"), Basis("DEC-ORD-60"), Basis("OD-T5")]
        [TestCase("確定")]
        [TestCase("取消")]
        public void SW32_確定と取消_他の利用者が先に出荷を取り消したら未出荷として再表示し在庫を二重に動かさない(string kind)
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.UnshipOrder(e.O);

            if (kind == "確定") { this.Fill("2198/05/01", null, null); this.PressMain("btnMain1"); }
            else this.ConfirmCancel(true);

            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgConflict) }), "競合のエラー 1 行");
            this.Eventually(() => this.T("lblShipStatus"), Is.EqualTo("未出荷"), "lblShipStatus（未出荷のモードで再表示）");
            Assert.That(this.T("btnMain1"), Is.EqualTo("出荷確定"), "btnMain1");
            Assert.That(this.IsEnabled("btnMain2"), Is.False, "btnMain2 の活性");
            Assert.That(this.StockRows().Count, Is.EqualTo(2), "dgvStockList が 2 行");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 2);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：画面共通")]
        public void SW33_確定_消されていたら一覧へERR_NOTFOUND()
        {
            Es e = this.NewEs();
            int o2 = this.NewPlainOrder(e.K, orderDate: new DateTime(2198, 3, 2));
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.DeleteOrder(e.O);
            this.Fill("2198/05/01", null, null);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(e.K);
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(1)), "全 1 件");
            this.ExpectRows(new[] { o2 });
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("SC-ORD-04-B01"), Basis("DEC-CMN-02")]
        public void SW34_確定_出荷済の情報を更新する()
        {
            Es e = this.NewEs(shipped: true);
            int n = this.NewPlainOrder(e.K, orderDate: new DateTime(2198, 3, 2));
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            Assert.That(this.T("btnMain1"), Is.EqualTo("出荷情報を更新"), "（前提）出荷済のモード");
            this.Fill("2198/04/10", this.data.ShipperNames[e.S1], "30");

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            this.Eventually(() => this.OrderIds(), Is.EqualTo(Ids(new[] { n, e.O })), "一覧に明細なしの受注 n の行もある");
            Assert.That(this.Rows()[0][7], Is.EqualTo("0.00"), "n の合計金額");
            ExpectDb(e.O, new DateTime(2198, 4, 10), 30.00m, 2, e.S1);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-108"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-23")]
        public void SW35_確定_一覧状態を保って一覧へ戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, new DateTime(2198, 1, 1));
            int p = this.data.NewProduct(unitsInStock: 10, mark: 'M', unitPrice: 10m);
            int s0 = this.data.NewShipper(mark: 'S');
            this.OpenList(k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(25));
            int target = int.Parse(this.OrderIds()[0]);
            this.data.NewDetail(target, p, 10.00m, 1, 0f);
            this.OpenShipFromList(target);
            this.Fill("2198/05/01", this.data.ShipperNames[s0], null);
            int c0 = this.Proxy.Completed;

            this.PressMain("btnMain1");

            this.ExpectShipClosed(completedBefore: c0 + 1);   // 確定の要求の分（+1）に加えて、元画面の再検索の完了を待つ
            this.Eventually(() => this.Rows().First(r => r[0] == Id(target))[5], Is.EqualTo("2198/05/01"), "確定した行の出荷日（変わる値を先に確かめる）");
            this.ExpectCustomer(k);
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 2)), "lblPageInfo");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(25)), "全 25 件");
            this.Eventually(() => this.Rows().Count, Is.EqualTo(5), "一覧 5 行");
            Assert.That(this.Rows().First(r => r[0] == Id(target))[5], Is.EqualTo("2198/05/01"), "確定した行の出荷日");
            Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(9), "P の在庫");
        }

        [Test]
        [Basis("DEC-CMN-10"), Basis("DEC-ORD-55"), Basis("DEC-ORD-51"), Basis("EV-ORD-101"), Basis("規約：画面共通")]
        public void SW36_確定_一覧から確定すると完了と0件の知らせが両方出る()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.SelectStatus("未出荷");
            this.Search();
            this.ExpectRows(new[] { e.O });
            this.OpenShipFromList(e.O);
            this.FillOk(e);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectMessagesAnyOrder(Msg(Info, MsgUpdated(e.O)), Msg(Info, MsgNone));
            Assert.That(Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("未出荷"), "ddlShippedStatus");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(0)), "全 0 件");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Not.Null, "DB：ShippedDate");
        }

        [Test]
        [Basis("DEC-ORD-55"), Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("DEC-ORD-77"), Basis("DEC-ORD-73"), Basis("規約：画面共通")]
        public void SW37_確定_詳細から確定すると警告と完了の情報が両方出る()
        {
            Es e = this.NewEs();
            int z = this.data.NewProduct(unitsInStock: 5);
            this.data.NewDetail(e.O, z, 100.00m, 1, 0f);
            this.data.DeleteProduct(z);
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            this.FillOk(e);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.Eventually(() => this.T("lblStatus"), Is.EqualTo("出荷済"), "詳細のまま lblStatus");
            this.ExpectMessages(Msg(Warn, MsgMissing), Msg(Info, MsgUpdated(e.O)));
        }

        [Test]
        [Basis("DEC-ORD-01"), Basis("SC-ORD-04-I07")]
        public void SW38_確定_送料が空なら0で確定する()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", this.data.ShipperNames[e.S1], "");

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            ExpectDb(e.O, May1, 0m, 2);
            this.Eventually(() => this.Rows()[0][7], Is.EqualTo("50.00"), "o の行の合計金額");
        }

        // ---------------------------------------------------------------- 保持したページが無くなる道（テスト仕様 OrdTfShipPageCase5。PG-3・PG-4・PG-9）

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-402"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG3_確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            this.OpenShipFromList(b.Ids[0]);
            this.PgFill(b);
            TestData.DeleteOrder(b.Ids[0]);

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG4_確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            this.OpenDetail(b.Ids[0]);
            this.OpenShipFromDetail(b.Ids[0]);
            this.PgFill(b);
            TestData.DeleteOrder(b.Ids[0]);

            this.PressMain("btnMain1");

            this.ExpectShipClosed(expectParent: false);
            this.ExpectListShown();
            this.parent = ScrList;
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-113"), Basis("DEC-ORD-55"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG9_確定_成功の後の一覧の再検索で保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            this.OpenShipFromList(b.Ids[0]);
            this.PgFill(b);
            TestData.DeleteOrder(b.Ids[1]);   // 対象でない受注（i = 2）を消して、保持したページ（3）を無くす
            int r0 = this.Proxy.Received;

            this.PressMain("btnMain1");

            this.ExpectShipClosed();
            List<int> rows = PgRange(b, 21, 3);
            rows.Add(b.Ids[0]);
            this.ExpectLanded(b, rows, Msg(Info, MsgUpdated(b.Ids[0])));
            ExpectDb(b.Ids[0], new DateTime(2198, 5, 1), null, 2, b.S0);
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(9), "P の在庫");
            this.ExpectReceived(r0 + 2, "中継の受信件数（確定の要求と再検索の要求）");
            this.ExpectAfter(b, kind);
        }
    }
}
