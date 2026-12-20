using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 出荷ステータス更新ダイアログの E2E：呼び出し元（SW-04・05・07）と表示（SW-08〜SW-19。EV-ORD-401）。
    /// テスト仕様 docs/spec/test3-testfirst-OrdTfShipCase5-winforms-tests.md の 3.1・3.2。
    /// </summary>
    [TestFixture]
    public class OrdTfShipScreenTests : OrdTfShipTestBase
    {
        // ---------------------------------------------------------------- 3.1 呼び出し元

        [Test]
        [Basis("EV-ORD-108")]
        public void SW04_一覧_出荷更新は行ごとに対象が違う()
        {
            string k = this.NewCustomerK();
            int a = this.NewPlainOrder(k, orderDate: new DateTime(2198, 3, 1));
            int b = this.NewPlainOrder(k, orderDate: new DateTime(2198, 3, 2));
            this.OpenList(k);
            this.ExpectRows(new[] { b, a });

            this.OpenShipFromList(b);

            Assert.That(this.T("lblShipOrderId"), Is.EqualTo(Id(b)), "lblShipOrderId（a ではない）");
            this.PressClose();
            this.ExpectShipClosed();
        }

        [Test]
        [Basis("EV-ORD-108"), Basis("F-5"), Basis("規約：WindowsForms 38 回目の決定 2")]
        public void SW05_一覧_出荷更新でダイアログが元画面の上に重なる()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.ExpectRows(new[] { e.O });

            this.OpenShipFromList(e.O);

            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが操作できる窓として出る");
            Window list = this.App.Window(ScrList);
            Assert.That(list, Is.Not.Null, "元画面（OrdTfList）の窓が残る");
            Assert.That(list.IsEnabled, Is.False, "元画面が無効（モーダル）");
            Assert.That(Ui.GridRows(this.PC("dgvOrderList")).Select(r => r[0]).ToList(), Is.EqualTo(new List<string> { Id(e.O) }), "元画面の一覧の行が残る");
            Assert.That(Ui.Text(this.PC("btnMain1")), Is.EqualTo("検索"), "元画面の btnMain1");
            for (int i = 2; i <= 5; i++) Assert.That(Ui.Enabled(this.PC("btnMain" + i)), Is.False, "元画面の btnMain" + i + " の活性");
            Assert.That(Ui.FindByPrefix(this.PC("pnlMessageArea"), "msg").Count, Is.EqualTo(0), "元画面の共通メッセージ領域が空");
            AutomationElement footer = this.C("pnlFooter");
            Assert.That(Ui.FindByPrefix(footer, "btnMain").Count, Is.EqualTo(5), "ダイアログのフッタのメインボタンの数");
            Assert.That(Ui.Find(footer, "btnClose"), Is.Null, "btnClose はフッタの外");
            Assert.That(this.C("btnClose"), Is.Not.Null, "btnClose");
            this.PressClose();
            this.ExpectShipClosed();
        }

        [Test]
        [Basis("EV-ORD-205"), Basis("F-5"), Basis("規約：WindowsForms 38 回目の決定 2")]
        public void SW07_詳細_出荷更新でダイアログが元画面の上に重なる()
        {
            Es e = this.NewEs();
            this.OpenDetailOf(e.K, e.O);

            this.OpenShipFromDetail(e.O);

            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが操作できる窓として出る");
            Window detail = this.App.Window(ScrDetail);
            Assert.That(detail, Is.Not.Null, "元画面（OrdTfDetail）の窓が残る");
            Assert.That(detail.IsEnabled, Is.False, "元画面が無効（モーダル）");
            Assert.That(Ui.Text(this.PC("lblOrderId")), Is.EqualTo(Id(e.O)), "元画面の lblOrderId");
            Assert.That(Ui.GridRows(this.PC("dgvDetailList")).Count, Is.EqualTo(2), "元画面の明細の行");
            Assert.That(Ui.Text(this.PC("btnMain1")), Is.EqualTo("削除"), "元画面の btnMain1");
            Assert.That(Ui.FindByPrefix(this.PC("pnlMessageArea"), "msg").Count, Is.EqualTo(0), "元画面の共通メッセージ領域が空");
            this.PressClose();
            this.ExpectShipClosed();
        }

        // ---------------------------------------------------------------- 3.2 表示

        [Test]
        [Basis("EV-ORD-401"), Basis("SC-ORD-04-I01"), Basis("SC-ORD-04-I02"), Basis("SC-ORD-04-I03"), Basis("SC-ORD-04-I04"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07"), Basis("SC-ORD-04-I08"), Basis("SC-ORD-04-B01"), Basis("SC-ORD-04-B02"), Basis("SC-ORD-04-B03"), Basis("規約：WindowsForms 31 回目の決定 3"), Basis("DEC-ORD-75")]
        public void SW08_表示_未出荷()
        {
            Es e = this.NewEs(shortage: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);

            Assert.That(this.T("lblShipOrderId"), Is.EqualTo(Id(e.O)), "lblShipOrderId");
            Assert.That(this.T("lblShipCustomerName"), Is.EqualTo(this.data.CustomerNames[e.K]), "lblShipCustomerName");
            this.ExpectUnshippedView(e);
            List<string[]> stock = this.StockRows();
            Assert.That(stock.Select(r => r[0]).ToList(), Is.EqualTo(new List<string> { e.P2Name, e.P1Name }), "内訳の並び（商品名の昇順：A、M）");
            Assert.That(stock[0].Skip(1).ToList(), Is.EqualTo(new List<string> { "2", "1" }), "P2 の数量・現在庫数");
            Assert.That(stock[1].Skip(1).ToList(), Is.EqualTo(new List<string> { "3", "10" }), "P1 の数量・現在庫数");
            for (int i = 3; i <= 5; i++) Assert.That(this.IsEnabled("btnMain" + i), Is.False, "btnMain" + i + " の活性");
            Assert.That(this.IsEnabled("btnClose"), Is.True, "btnClose の活性");
            Assert.That(this.Messages(), Is.Empty, "ダイアログの共通メッセージ領域");
            Assert.That(this.ShipErrors(), Is.EqualTo(new List<string> { "", "", "" }), "3 つの lbl…Error");
        }

        [Test]
        [Basis("EV-ORD-401")]
        public void SW09_表示_未出荷で配送業者が未設定なら未選択()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shipVia: null);
            this.AddLine(o);
            this.OpenList(k);
            this.OpenShipFromList(o);

            Assert.That(Ui.ComboSelected(this.C("ddlShipVia")), Is.EqualTo(""), "ddlShipVia（先頭の空白）");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("SC-ORD-04-I06")]
        public void SW10_表示_配送業者の選択肢()
        {
            string k = this.NewCustomerK();
            int s1 = this.data.NewShipper(mark: 'Z');
            int s2 = this.data.NewShipper(mark: 'A');
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shipVia: s1);
            this.AddLine(o);
            this.OpenList(k);
            this.OpenShipFromList(o);

            List<string> items = Ui.ComboItems(this.C("ddlShipVia"));
            Assert.That(items.First(), Is.EqualTo(""), "先頭が空白");
            Assert.That(items.Count(x => x == ""), Is.EqualTo(1), "空白は 1 件だけ");
            int i1 = items.IndexOf(this.data.ShipperNames[s1]), i2 = items.IndexOf(this.data.ShipperNames[s2]);
            Assert.That(i1, Is.GreaterThan(0), "s1 がある");
            Assert.That(i2, Is.GreaterThan(0), "s2 がある");
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（s2 が s1 より前）");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07"), Basis("SC-ORD-04-I08"), Basis("SC-ORD-04-B01"), Basis("SC-ORD-04-B02")]
        public void SW11_表示_出荷済()
        {
            string k = this.NewCustomerK();
            int s0 = this.data.NewShipper(mark: 'S');
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1),
                shippedDate: new DateTime(2198, 4, 5), shipVia: s0, freight: 7.25m);
            this.AddLine(o);
            this.OpenList(k);
            this.OpenShipFromList(o);

            Assert.That(this.T("lblShipStatus"), Is.EqualTo("納期遅延"), "lblShipStatus");
            Assert.That(this.T("txtShippedDate"), Is.EqualTo("2198/04/05"), "txtShippedDate");
            Assert.That(Ui.ComboSelected(this.C("ddlShipVia")), Is.EqualTo(this.data.ShipperNames[s0]), "ddlShipVia");
            Assert.That(Num(this.T("txtFreight")), Is.EqualTo(7.25m), "txtFreight");
            Assert.That(Ui.Find(this.Win, "dgvStockList"), Is.Null, "dgvStockList が見えない（出荷済）");
            Assert.That(this.T("btnMain1"), Is.EqualTo("出荷情報を更新"), "btnMain1 のキャプション");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
            Assert.That(this.T("btnMain2"), Is.EqualTo("出荷取消"), "btnMain2 のキャプション");
            Assert.That(this.IsEnabled("btnMain2"), Is.True, "btnMain2 の活性");
            for (int i = 3; i <= 5; i++) Assert.That(this.IsEnabled("btnMain" + i), Is.False, "btnMain" + i + " の活性");
            Assert.That(this.IsEnabled("btnClose"), Is.True, "btnClose の活性");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("ORD-T7")]
        public void SW12_表示_出荷済で納期内は出荷済()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shippedDate: new DateTime(2198, 3, 5));
            this.AddLine(o);
            this.OpenList(k);
            this.OpenShipFromList(o);

            Assert.That(this.T("lblShipStatus"), Is.EqualTo("出荷済"), "lblShipStatus");
        }

        [Test]
        [Basis("EV-ORD-205"), Basis("EV-ORD-401")]
        public void SW13_表示_詳細から開いても同じ内容()
        {
            Es e = this.NewEs(shortage: true);
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);

            Assert.That(this.T("lblShipOrderId"), Is.EqualTo(Id(e.O)), "lblShipOrderId");
            this.ExpectUnshippedView(e);
            Assert.That(this.StockRows().Select(r => r[0]).ToList(), Is.EqualTo(new List<string> { e.P2Name, e.P1Name }), "内訳が 2 行で P2・P1 の順");
        }

        [Test]
        [Basis("共通仕様 4 節"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07")]
        public void SW14_表示_必須の印()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);

            Assert.That(this.T("lblShippedDateCaption"), Is.EqualTo("出荷日＊"), "lblShippedDateCaption");
            Assert.That(this.T("lblShipViaCaption"), Is.EqualTo("配送業者＊"), "lblShipViaCaption");
            Assert.That(this.T("lblFreightCaption"), Is.EqualTo("送料"), "lblFreightCaption（＊なし）");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("DEC-ORD-77"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("DEC-ORD-79")]
        public void SW15_表示_商品マスタに無い明細は内訳に出て並びはDEC_ORD_75()
        {
            string k = this.NewCustomerK();
            int s0 = this.data.NewShipper(mark: 'S');
            int za = this.data.NewProduct(unitsInStock: 5, name: "TfZa" + Guid.NewGuid().ToString("N").Substring(0, 8));
            int zb = this.data.NewProduct(unitsInStock: 5, name: "TfZb" + Guid.NewGuid().ToString("N").Substring(0, 8));
            int p1 = this.data.NewProduct(unitsInStock: 10, mark: 'M', unitPrice: 10m);   // za・zb より後に作る（ProductID の順だけで並べる作りを落とす。DEC-ORD-75）
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shipVia: s0, freight: 12.50m);
            this.data.NewDetail(o, p1, 10.00m, 3, 0f);
            this.data.NewDetail(o, zb, 10.00m, 2, 0f);
            this.data.NewDetail(o, za, 10.00m, 5, 0f);
            this.data.DeleteProduct(za);
            this.data.DeleteProduct(zb);
            this.OpenList(k);
            this.OpenShipFromList(o);

            List<string[]> rows = this.StockRows();
            Assert.That(rows.Count, Is.EqualTo(3), "内訳の行数");
            Assert.That(rows[0][0], Is.EqualTo(this.data.ProductNames[p1]), "1 行目は商品名のある明細");
            Assert.That(rows[1][0], Is.EqualTo("（商品マスタに無い：ID " + za + "）"), "2 行目（ProductID の昇順。za が先）");
            Assert.That(rows[2][0], Is.EqualTo("（商品マスタに無い：ID " + zb + "）"), "3 行目");
            Assert.That(new[] { rows[1][1], rows[2][1] }, Is.EqualTo(new[] { "5", "2" }), "数量");
            Assert.That(new[] { rows[1][2], rows[2][2] }, Is.EqualTo(new[] { "", "" }), "現在庫数が空");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("SC-ORD-04-I08"), Basis("規約：WindowsForms 31 回目の決定 4")]
        public void SW16_表示_在庫が不足する行は強調する()
        {
            Es e = this.NewEs(shortage: true);
            this.OpenList(e.K);
            // 相対の比べ方（規約 31 回目の決定 4。色の値は決め打ちしない）：ダイアログを開く前に、元画面の一覧の、強調していない行（o は未出荷で納期内）の色を写し取っておく
            this.ExpectRows(new[] { e.O });
            Ui.BringToFront(this.Win);
            Color refColor;
            {
                AutomationElement lg = this.C("dgvOrderList");
                List<AutomationElement> lh = Ui.GridHeaderElements(lg);
                AutomationElement lr = Ui.GridRowElements(lg, lh.Count)[0];
                Assert.That(Ui.AnySelected(lr), Is.False, "（前提）一覧に選択行がある");
                using (Bitmap lb = Ui.CaptureControl(lg))
                {
                    Point lo = Ui.ClientOrigin(lg);
                    Rectangle lc = lh[1].BoundingRectangle, lrr = lr.BoundingRectangle;
                    refColor = Ui.MostCommonColor(lb, new Rectangle(lc.X - lo.X + 2, lrr.Y - lo.Y + 2, Math.Max(4, lc.Width - 4), Math.Max(4, lrr.Height - 4)));
                }
            }
            this.OpenShipFromList(e.O);

            Ui.BringToFront(this.Win);
            AutomationElement grid = this.C("dgvStockList");
            List<AutomationElement> hs = Ui.GridHeaderElements(grid);
            List<AutomationElement> rows = Ui.GridRowElements(grid, hs.Count);
            Assert.That(rows.Count, Is.EqualTo(2), "（前提）行の要素");
            foreach (AutomationElement r in rows) Assert.That(Ui.AnySelected(r), Is.False, "（前提）選択行がある");
            Rectangle hr = hs[0].BoundingRectangle;
            using (Bitmap bmp = Ui.CaptureControl(grid))
            {
                Point o = Ui.ClientOrigin(grid);
                Func<int, Color> color = i =>
                {
                    Rectangle rr = rows[i].BoundingRectangle;
                    return Ui.MostCommonColor(bmp, new Rectangle(hr.X - o.X + 2, rr.Y - o.Y + 2, Math.Max(4, hr.Width - 4), Math.Max(4, rr.Height - 4)));
                };
                // 行 0 = P2（在庫 1・数量 2＝不足）、行 1 = P1（足りる）
                Assert.That(color(0), Is.Not.EqualTo(color(1)), "不足の行の色が足りる行と同じ");
                // 不足でない行は強調しない：足りる行（P1）の色が、表の背景（強調しない行の色）と同じ
                Assert.That(color(1).ToArgb(), Is.EqualTo(refColor.ToArgb()), "不足でない行は強調しない（元画面の一覧の強調していない行と同じ色。相対）");
            }
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：画面共通")]
        public void SW17_表示_消された受注は一覧へERR_NOTFOUND_一覧から()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(25));
            int target = int.Parse(this.OrderIds()[0]);
            Assert.That(target, Is.EqualTo(ids[4]), "（前提）2 ページ目の先頭は i = 5");
            Action press = this.ShipButtonPress(target);
            TestData.DeleteOrder(target);

            press();

            this.UseWindow(ScrList);
            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgNotFound) }), "Messages()（エラー 1 行）");
            this.ExpectCustomer(k);
            Assert.That(this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 2)), "保持した一覧状態：ページ");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(24)), "全 24 件");
            Assert.That(this.Rows().Count, Is.EqualTo(4), "一覧 4 行");
            Assert.That(() => this.App.UsableWindow(ScrShip) == null && this.App.Window(ScrShip) == null, Is.True.After(10000, 100), "ダイアログが残っていない");
        }

        [Test]
        [Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("規約：画面共通")]
        public void SW18_表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(25));
            int target = int.Parse(this.OrderIds()[0]);
            this.OpenDetail(target);
            this.parent = ScrDetail;
            Action press = this.ButtonPress("btnShip");
            TestData.DeleteOrder(target);

            press();

            this.ExpectListShown();
            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgNotFound) }), "Messages()（エラー 1 行）");
            this.ExpectCustomer(k);
            Assert.That(this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 2)), "保持した一覧状態：ページ");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(24)), "全 24 件");
            Assert.That(this.Rows().Count, Is.EqualTo(4), "一覧 4 行");
            Assert.That(() => this.App.UsableWindow(ScrShip) == null && this.App.Window(ScrShip) == null, Is.True.After(10000, 100), "ダイアログが残っていない");
        }

        [Test]
        [Basis("規約：WindowsForms 32 回目の決定 7"), Basis("規約：WindowsForms 38 回目の決定 2")]
        public void SW19_表示_サービス論理名を引き継ぐ()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.ExpectRows(new[] { e.O });
            Action press = this.ShipButtonPress(e.O);
            int m = this.Proxy.Completed;

            press();
            this.WaitShipOpen(e.O);

            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(m + 1).After(15000, 100), "ダイアログの初期表示が中継を通る（ordTfInProcess で呼ぶ作りを落とす）");
            Assert.That(Ui.ComboSelected(this.C("ddlTransmission")), Is.EqualTo(Ui.ComboSelected(this.PC("ddlTransmission"))), "ddlTransmission の選択が元画面と同じ");
            int n = this.Proxy.Received;
            this.FillOk(e);
            this.PressMain("btnMain1");
            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            Assert.That(() => this.Proxy.Received, Is.EqualTo(n + 2).After(10000, 100), "受信件数が n + 2（確定 1 件と一覧の再検索 1 件。どちらも中継を通る。件数は M9 で確定）");
        }

        // ---------------------------------------------------------------- 保持したページが無くなる道（テスト仕様 OrdTfShipPageCase5。PG-1・PG-2）

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG1_表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            Action press = this.ShipButtonPress(b.Ids[0]);
            TestData.DeleteOrder(b.Ids[0]);

            press();

            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-401"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG2_表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            this.OpenDetail(b.Ids[0]);
            this.parent = ScrDetail;
            Action press = this.ButtonPress("btnShip");
            TestData.DeleteOrder(b.Ids[0]);

            press();

            this.ExpectListShown();
            this.parent = ScrList;
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }
    }
}
