using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 出荷ステータス更新ダイアログの E2E：閉じる・再読み込み（SW-46〜SW-55・SW-63・SW-66）、多重クリック・結線・失敗（SW-56〜SW-60・SW-64・SW-65）、
    /// キー（SW-61・SW-62）。テスト仕様 3.5〜3.7
    /// </summary>
    [TestFixture]
    public class OrdTfShipCloseTests : OrdTfShipTestBase
    {
        // ---------------------------------------------------------------- 3.5 閉じる

        [Test]
        [Basis("EV-ORD-404"), Basis("EV-ORD-108"), Basis("F-5"), Basis("DEC-CMN-17")]
        public void SW46_閉じる_一覧は変更がなくても再読み込みする()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            Assert.That(Ui.GridRows(this.PC("dgvOrderList"))[0][7], Is.EqualTo("62.50"), "（前提）o の行の合計金額");
            TestData.BumpOrder(e.O, 99m);

            this.PressClose();

            this.ExpectShipClosed();   // 確認は出ない
            this.Eventually(() => this.Rows()[0][7], Is.EqualTo("149.00"), "o の行の合計金額（再読み込みされた）");
            this.ExpectMessages();
            ExpectDb(e.O, null, 99m, 2);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("DEC-ORD-78")]
        public void SW47_閉じる_詳細は再読み込みする()
        {
            Es e = this.NewEs();
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            TestData.ShipOrder(e.O);

            this.PressClose();

            this.ExpectShipClosed();
            this.Eventually(() => this.T("lblShippedDate"), Is.EqualTo(Today()), "lblShippedDate");
            Assert.That(this.T("lblStatus"), Is.Not.EqualTo("未出荷"), "lblStatus");
            Assert.That(this.IsEnabled("btnEdit"), Is.False, "btnEdit");
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1（削除）");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-203"), Basis("DEC-ORD-22")]
        public void SW48_閉じる_詳細の再読み込みの後の削除は競合しない()
        {
            Es e = this.NewEs();
            int o2 = this.NewPlainOrder(e.K, null, new DateTime(2198, 3, 2));   // 削除の後の一覧が 0 件にならないように、同じ顧客の別の受注を置く（DEC-CMN-10 の 0 件の知らせを出さない）
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            TestData.BumpOrder(e.O, 99m);

            this.PressClose();

            this.ExpectShipClosed();
            this.Eventually(() => this.T("lblFreight"), Is.EqualTo("99.00"), "lblFreight（最新）");
            this.Delete(e.O, true);
            this.ExpectListShown();
            this.ExpectMessages(Msg(Info, MsgDeleted(e.O)));
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(0), "DB に o が無い");
            this.ExpectRows(new[] { o2 });
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19")]
        public void SW49_閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 25, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.ClickHeader("OrderID");
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(25));
            List<string> before = this.OrderIds();
            Assert.That(before.Count, Is.EqualTo(5), "（前提）2 ページ目は 5 行");
            this.SetFrom("2198/02/01");   // 検索は実行しない
            this.OpenShipFromList(int.Parse(before[0]));
            int c0 = this.Proxy.Completed;

            this.PressClose();

            this.ExpectShipClosed(completedBefore: c0);
            this.ExpectCustomer(k);
            this.Eventually(() => this.OrderIds(), Is.EqualTo(before), "一覧 5 行の受注 ID の並び");
            Assert.That(this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 2)), "lblPageInfo");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(25)), "全 25 件");
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("2198/02/01"), "入力欄は触らない");
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("DEC-ORD-51"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06")]
        public void SW50_閉じる_保持したページが無くなっていたら最終ページ()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 21, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(21));
            int target = int.Parse(this.OrderIds()[0]);
            this.OpenShipFromList(target);
            TestData.DeleteOrder(target);

            this.PressClose();

            this.ExpectShipClosed();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(1, 1)), "lblPageInfo");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(20)), "全 20 件");
            Assert.That(this.Rows().Count, Is.EqualTo(20), "一覧 20 行");
            Assert.That(this.PageNo(), Is.EqualTo("1"), "txtPageNo");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-108"), Basis("EV-ORD-404"), Basis("DEC-ORD-51")]
        public void SW51_閉じる_出荷状況で絞った一覧は同じ条件で再検索する()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.SelectStatus("未出荷");
            this.Search();
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.OpenShipFromList(ids[0]);
            TestData.ShipOrder(ids[0]);

            this.PressClose();

            this.ExpectShipClosed();
            this.ExpectRows(new[] { ids[2], ids[1] });
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(2)), "全 2 件");
            Assert.That(Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("未出荷"), "ddlShippedStatus");
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07"), Basis("EV-ORD-401")]
        public void SW52_閉じる_入力は破棄され開き直すと初期値()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", null, "-1");
            this.PressMain("btnMain1");
            this.Eventually(() => this.ShipErrors()[2], Is.Not.EqualTo(""), "lblFreightError");
            this.Fill(null, null, "99");
            this.PressClose();
            this.ExpectShipClosed();
            this.ExpectRows(new[] { e.O });

            this.OpenShipFromList(e.O);

            ExpectDb(e.O, null, 12.50m, 1);
            ExpectStock(e, 10, 5);
            Assert.That(this.T("txtShippedDate"), Is.EqualTo(Today()), "txtShippedDate");
            Assert.That(Num(this.T("txtFreight")), Is.EqualTo(12.5m), "txtFreight");
            Assert.That(this.ShipErrors(), Is.EqualTo(new List<string> { "", "", "" }), "前の回のエラーが残らない");
            Assert.That(this.Messages(), Is.Empty, "ダイアログの共通メッセージ領域が空");
        }

        [Test]
        [Basis("F-5"), Basis("EV-ORD-404"), Basis("規約：WindowsForms 38 回目の決定 2")]
        public void SW53_閉じる_窓のバツで閉じても同じ()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.BumpOrder(e.O, 99m);
            Window w = this.App.UsableWindow(ScrShip);
            Assert.That(w, Is.Not.Null, "（前提）ダイアログ");

            Task.Run(() => { try { w.Close(); } catch (Exception) { } });

            this.ExpectShipClosed();   // 確認のダイアログは出ない（AssertNoDialog）
            this.Eventually(() => this.Rows()[0][7], Is.EqualTo("149.00"), "o の行の合計金額（再読み込みされた）");
            Assert.That(this.App.UsableWindow(ScrList), Is.Not.Null, "クライアントが残り、元画面が操作できる");
            ExpectDb(e.O, null, 99m, 2);
        }

        [Test]
        [Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104"), Basis("DEC-ORD-23"), Basis("規約：画面共通")]
        public void SW54_閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 21, new DateTime(2198, 1, 1));
            this.OpenList(k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 2), 2, null, TotalText(21));
            int o = int.Parse(this.OrderIds()[0]);
            this.OpenDetail(o);
            this.OpenShipFromDetail(o);
            TestData.DeleteOrder(o);

            this.PressClose();

            this.ExpectShipClosed(expectParent: false);   // 詳細は一覧へ切り替わる道（DEC-ORD-28）。詳細の窓は残らない
            this.ExpectListShown();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(k);
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(1, 1)), "lblPageInfo（ページが無くなったので最終ページ）");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(20)), "全 20 件");
            Assert.That(this.Rows().Count, Is.EqualTo(20), "一覧 20 行");
        }

        [Test]
        [Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("規約：画面共通")]
        [TestCase("確定")]
        [TestCase("取消")]
        public void SW55_確定と取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない(string kind)
        {
            Es e = this.NewEs(shipped: kind == "取消");
            int o2 = this.NewPlainOrder(e.K, kind == "取消" ? (DateTime?)new DateTime(2198, 4, 5) : null, new DateTime(2198, 3, 2));
            this.OpenList(e.K);
            this.OpenDetail(e.O);
            this.OpenShipFromDetail(e.O);
            if (kind == "確定") this.FillOk(e);
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;

            if (kind == "確定") { this.Proxy.HoldMs = 3500; this.PressMain("btnMain1"); }
            else this.ConfirmCancel(true, () => { this.Proxy.HoldMs = 3500; });
            Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が要求を処理し終えない（Responded が増えない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない");
            TestData.DeleteOrder(e.O);
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed(expectParent: false);   // 詳細は一覧へ切り替わる道（DEC-ORD-91）
            this.ExpectListShown();
            this.ExpectMessages(Msg(Err, MsgNotFound), Msg(Info, kind == "確定" ? MsgUpdated(e.O) : MsgCancelled(e.O)));
            this.ExpectCustomer(e.K);
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(1)), "全 1 件");
            this.OpenDetail(o2);
            this.ExpectMessages();   // 古い完了が残らない（o2 の詳細）
            this.Back();
            this.ExpectMessages();   // 一覧へ戻った後も空
        }

        [Test]
        [Basis("DEC-CMN-17"), Basis("DEC-ORD-55"), Basis("EV-ORD-108"), Basis("EV-ORD-102")]
        [TestCase("検索")]
        [TestCase("別のダイアログ")]
        public void SW63_確定_完了の知らせは一覧の次の操作の後に残らない(string kind)
        {
            Es e = this.NewEs();
            int o2 = this.NewPlainOrder(e.K, null, new DateTime(2198, 3, 2));
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.FillOk(e);
            this.PressMain("btnMain1");
            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));

            if (kind == "検索") this.Search();
            else { this.OpenShipFromList(o2); this.PressClose(); this.ExpectShipClosed(); }

            this.ExpectMessages();
            ExpectDb(e.O, May1(), 20.00m, 2);
        }

        private static DateTime May1() { return new DateTime(2198, 5, 1); }

        [Test]
        [Basis("DEC-CMN-20"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("DEC-ORD-55")]
        public void SW66_閉じる_詳細の完了の知らせは次の操作の後に残らない()
        {
            Es e = this.NewEs();
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            this.FillOk(e);
            this.PressMain("btnMain1");
            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            this.OpenShipFromDetail(e.O);

            this.PressClose();

            this.ExpectShipClosed();
            this.ExpectMessages();
            Assert.That(this.T("lblShippedDate"), Is.EqualTo("2198/05/01"), "再読み込みはされている");
            Assert.That(this.T("lblStatus"), Is.EqualTo("出荷済"), "lblStatus");
        }

        // ---------------------------------------------------------------- 3.7 キー（規約 38 回目の決定 1）

        [Test]
        [Basis("規約：WindowsForms 38 回目の決定 1"), Basis("F-5"), Basis("EV-ORD-404")]
        public void SW61_閉じる_Escで閉じても閉じると同じ()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.BumpOrder(e.O, 99m);
            AutomationElement freight = this.C("txtFreight");
            Ui.Focus(freight);

            Ui.PostEscape(Ui.Hwnd(freight));

            this.ExpectShipClosed();   // 確認は出ない
            this.Eventually(() => this.Rows()[0][7], Is.EqualTo("149.00"), "o の行の合計金額（再読み込み）");
            ExpectDb(e.O, null, 99m, 2);
        }

        [Test]
        [Basis("規約：WindowsForms 38 回目の決定 1"), Basis("EV-ORD-402")]
        public void SW62_出荷_Enterで確定しない()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", null, null);
            int n = this.Proxy.Received;

            IntPtr h1 = Ui.Hwnd(this.C("txtShippedDate")), h2 = Ui.Hwnd(this.C("txtFreight"));   // 1 回目の Enter でダイアログが閉じても探し直さないように、先に読む
            Ui.PostEnter(h1);
            Ui.PostEnter(h2);

            this.ExpectReceived(n, "サーバが呼ばれない（Enter で確定しない）");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 5);
        }

        // ---------------------------------------------------------------- 3.6 多重クリック

        [Test]
        [Basis("DEC-ORD-85"), Basis("規約：WindowsForms 31 回目の決定 2"), Basis("EV-ORD-402"), Basis("DEC-ORD-54")]
        public void SW56_出荷_確定の送信中の2回目の押下は送らない_ダイアログが残る道()
        {
            Es e = this.NewEs(shortage: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("2198/05/01", null, null);
            AccessMark mark = this.AccessLogMark();
            Action press = this.ButtonPress("btnMain1");
            this.WaitProxyIdle();
            int n = this.Proxy.Received;

            this.Proxy.HoldMs = 3500;
            press();
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "1 回目の要求が中継に届かない");
            press();
            Thread.Sleep(2000);
            Assert.That(this.Proxy.Received, Is.EqualTo(n + 1), "保留中の 2 回目が送られた（受信件数）");
            this.Proxy.HoldMs = 0;

            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "応答が返らない");
            this.Eventually(() => this.Messages().Count, Is.EqualTo(1), "ダイアログの共通メッセージ領域が在庫不足のエラー 1 行");
            Assert.That(this.Messages()[0], Does.StartWith(Err + "：" + MsgShort).And.Contain(e.P2Name), "在庫不足のエラー");
            this.ExpectReceived(n + 1, "受信件数 n + 1（再検索は無い）");
            Assert.That(() => this.LogCount(mark, ScrShip, "<-----", "btnMain1") == this.LogCount(mark, ScrShip, "----->", "btnMain1"), Is.True.After(10000, 100), "積まれた押下の処理が終わらない（btnMain1 の ----> と <----- の数が合わない）");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, null, null, 1);
            ExpectStock(e, 10, 1);
        }

        [Test]
        [Basis("DEC-ORD-85"), Basis("規約：WindowsForms 31 回目の決定 2"), Basis("規約：WindowsForms 37 回目の決定 1"), Basis("EV-ORD-403"), Basis("DEC-ORD-53")]
        public void SW57_出荷_取消の送信中の2回目の押下は送らない_ダイアログが残る道()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.BumpOrder(e.O, 99m);   // 取消は ERR-CONFLICT で止まり、ダイアログが残る
            AccessMark mark = this.AccessLogMark();
            Action again = this.ButtonPress("btnMain2");
            this.WaitProxyIdle();
            int n = this.Proxy.Received;

            this.ConfirmCancel(true, () => { this.Proxy.HoldMs = 3500; });
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "取消の要求が中継に届かない");
            again();
            Thread.Sleep(1500);
            this.App.AssertNoDialog();   // 確認が 2 つ目は出ない
            this.Proxy.HoldMs = 0;

            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgConflict) }), "競合のエラー 1 行");
            this.ExpectReceived(n + 2, "受信件数 n + 2（取消 1 件と競合の再表示 1 件。M9 で確定）");
            this.App.AssertNoDialog();   // 止めを解いて固定 2 秒を待った後も、積まれた 2 回目の確認が出ない
            Assert.That(() => this.LogCount(mark, ScrShip, "<-----", "btnMain2") == this.LogCount(mark, ScrShip, "----->", "btnMain2"), Is.True.After(10000, 100), "積まれた押下の処理が終わらない（btnMain2 の ----> と <----- の数が合わない）");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, new DateTime(2198, 4, 5), 99m, 2);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("DEC-ORD-85"), Basis("EV-ORD-402"), Basis("OD-T5")]
        public void SW64_出荷_確定が成功する道で完了が1行_在庫を二重に引かない()
        {
            Es e = this.NewEs();
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.FillOk(e);
            AccessMark mark = this.AccessLogMark();
            Action press = this.ButtonPress("btnMain1");
            this.WaitProxyIdle();
            int n = this.Proxy.Received;

            this.Proxy.HoldMs = 3500;
            press();
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "1 回目の要求が中継に届かない");
            press();
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgUpdated(e.O)));
            this.ExpectReceived(n + 2, "受信件数 n + 2（確定 1 件と一覧の再検索 1 件。M9 で確定）");
            Assert.That(() => this.LogCount(mark, ScrShip, "<-----", "btnMain1") == this.LogCount(mark, ScrShip, "----->", "btnMain1"), Is.True.After(10000, 100), "積まれた押下の処理が終わらない（btnMain1 の ----> と <----- の数が合わない）");
            ExpectDb(e.O, May1(), 20.00m, 2);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("DEC-ORD-85"), Basis("規約：WindowsForms 37 回目の決定 1"), Basis("EV-ORD-403"), Basis("OD-T5")]
        public void SW65_出荷_取消が成功する道で完了が1行_在庫を二重に戻さない()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            AccessMark mark = this.AccessLogMark();
            Action again = this.ButtonPress("btnMain2");
            this.WaitProxyIdle();
            int n = this.Proxy.Received;

            this.ConfirmCancel(true, () => { this.Proxy.HoldMs = 3500; });
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "取消の要求が中継に届かない");
            again();
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgCancelled(e.O)));
            this.ExpectReceived(n + 2, "受信件数 n + 2（取消 1 件と一覧の再検索 1 件。M9 で確定）");
            Assert.That(() => this.LogCount(mark, ScrShip, "<-----", "btnMain2") == this.LogCount(mark, ScrShip, "----->", "btnMain2"), Is.True.After(10000, 100), "積まれた押下の処理が終わらない（btnMain2 の ----> と <----- の数が合わない）");
            ExpectDb(e.O, null, 7.25m, 2);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("規約：WindowsForms 31 回目の決定 2"), Basis("EV-ORD-108"), Basis("EV-ORD-205")]
        [TestCase("一覧の行のボタン")]
        [TestCase("詳細のbtnShip")]
        public void SW58_出荷_出荷更新ボタンの送信中の2回目は送らない(string kind)
        {
            Es e = this.NewEs();
            Action press;
            if (kind == "一覧の行のボタン") { this.OpenList(e.K); this.ExpectRows(new[] { e.O }); press = this.ShipButtonPress(e.O); this.parent = ScrList; }
            else { this.OpenDetailOf(e.K, e.O); press = this.ButtonPress("btnShip"); }
            this.WaitProxyIdle();
            int n = this.Proxy.Received;

            this.Proxy.HoldMs = 3500;
            press();
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "1 回目の要求が中継に届かない");
            press();
            Thread.Sleep(2000);
            Assert.That(this.Proxy.Received, Is.EqualTo(n + 1), "保留中の 2 回目が送られた（受信件数）");
            this.Proxy.HoldMs = 0;

            this.WaitShipOpen(e.O);
            Assert.That(this.App.Auto.GetDesktop().FindAllDescendants(cf => cf.ByProcessId(this.App.Pid).And(cf.ByAutomationId(ScrShip))).Length, Is.EqualTo(1), "窓 OrdTfShip は 1 つだけ");
            this.ExpectReceived(n + 1, "受信件数 n + 1（初期表示の 1 件。閉じる前に確かめる）");
        }

        // ---------------------------------------------------------------- 結線・失敗

        /// <summary>中継に残っている要求が無い（受信件数と完了件数が等しい）のを待つ</summary>
        private void WaitProxyIdle()
        {
            Assert.That(() => this.Proxy.Received == this.Proxy.Completed, Is.True.After(10000, 100), "中継に要求が残っている");
        }

        /// <summary>見えるボタンでない btn… の行で、開始（-----&gt;）に対して終了（&lt;-----）がまだ無いものの数（呼び出し中の UOC）</summary>
        private int OpenUocCount(AccessMark mark, string screen, Func<string, bool> ctl)
        {
            int starts = this.AccessLines(mark, screen, "----->", ctl).Count;
            int ends = this.AccessLines(mark, screen, "<-----", ctl).Count;
            return starts - ends;
        }

        private void CloseErrorDialogIfAny()
        {
            AutomationElement dlg = null;
            FlaUI.Core.Tools.Retry.WhileFalse(() => (dlg = this.App.FindDialog()) != null, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            if (dlg != null)
            {
                try
                {
                    List<AutomationElement> bs = dlg.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Where(b => (b.Properties.AutomationId.ValueOrDefault ?? "") != "Close").ToList();
                    if (bs.Count > 0) bs[0].Patterns.Invoke.Pattern.Invoke();
                }
                catch (Exception) { }
                FlaUI.Core.Tools.Retry.WhileFalse(() => this.App.FindDialog() == null, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            }
        }

        /// <summary>失敗の後にダイアログが残っていたら、手順として閉じる（残るかは期待にしない：DEC-CMN-07）</summary>
        private void CloseShipIfAny()
        {
            try
            {
                Window w = this.App.UsableWindow(ScrShip);
                if (w != null) { Task.Run(() => { try { w.Close(); } catch (Exception) { } }); Thread.Sleep(1500); }
            }
            catch (Exception) { }
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("規約：WindowsForms 37 回目の決定 1"), Basis("規約：WindowsForms 38 回目の決定 2"), Basis("EV-ORD-108"), Basis("EV-ORD-205"), Basis("EV-ORD-402"), Basis("EV-ORD-403")]
        [TestCase("一覧の行のボタン")]
        [TestCase("詳細のbtnShip")]
        [TestCase("確定")]
        [TestCase("取消")]
        [TestCase("ダイアログの初期表示")]
        public void SW59_出荷_B層の呼び出しが結線を通る(string kind)
        {
            bool cancel = kind == "取消";
            Es e = this.NewEs(shipped: cancel);
            if (kind == "詳細のbtnShip") { this.OpenDetailOf(e.K, e.O); }
            else this.OpenList(e.K);

            if (kind == "ダイアログの初期表示")
            {
                // 成功の道では基盤が Form_Load を 1 行だけ出す（組でない）ので、失敗を入れて、ダイアログ自身の UOC の Form_Load の [ERROR] で見る（M10）
                this.ExpectRows(new[] { e.O });
                Action p = this.ShipButtonPress(e.O);
                AccessMark m0 = this.AccessLogMark();
                this.WaitProxyIdle();
                int c0 = this.Proxy.Completed;
                this.Proxy.FailNext = 1;
                p();
                Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(c0 + 1).After(10000, 100), "失敗の要求が中継に届かない");
                this.CloseErrorDialogIfAny();
                this.CloseShipIfAny();
                Assert.That(() => this.FormLoadErrors(m0, ScrShip), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに OrdTfShip の Form_Load の [ERROR] の <----- が出ない（初期表示がダイアログ自身の UOC でない）");
                return;
            }

            AccessMark mark = this.AccessLogMark();
            if (kind == "一覧の行のボタン")
            {
                this.OpenShipFromList(e.O);
                this.PressClose();
                this.ExpectShipClosed();
                this.ExpectHiddenButtonRows(mark, ScrList);
                return;
            }
            if (kind == "詳細のbtnShip")
            {
                this.OpenShipFromDetail(e.O);
                this.PressClose();
                this.ExpectShipClosed();
                Assert.That(() => this.AccessLines(mark, ScrDetail, "<-----", c => c == "btnShip").Count(x => x.Numeric), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに OrdTfDetail の btnShip の <-----（成功の形）が出ない");
                return;
            }

            // 確定・取消：ダイアログのボタンの組と、閉じた後の再検索が元画面の UOC の中で行われること
            AccessMark mOpen = this.AccessLogMark();   // 呼び出し中の UOC を数える目印は、ダイアログを開く前に取る（開いた UOC の -----> がここより後に出る）
            this.OpenShipFromList(e.O);
            if (!cancel) this.FillOk(e);
            AccessMark m1 = this.AccessLogMark();
            string ctl = cancel ? "btnMain2" : "btnMain1";
            Func<string, bool> parentCtl = IsHiddenButton;
            this.WaitProxyIdle();
            int n = this.Proxy.Received;
            if (cancel) this.ConfirmCancel(true, () => { this.Proxy.HoldMs = 3500; });
            else { this.Proxy.HoldMs = 3500; this.PressMain("btnMain1"); }
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 2).After(15000, 100), "閉じた後の再検索の要求が中継に届かない");
            Assert.That(this.OpenUocCount(mOpen, ScrList, parentCtl), Is.GreaterThanOrEqualTo(1), "再検索の要求の最中に、元画面の btn… の UOC が呼び出し中でない（再検索が UOC の外）");
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed();
            Assert.That(() => this.OpenUocCount(mOpen, ScrList, parentCtl), Is.LessThanOrEqualTo(0).After(15000, 100), "元画面の UOC が終わらない");
            Assert.That(() => this.AccessLines(m1, ScrShip, "<-----", c => c == ctl).Count(x => x.Numeric), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに OrdTfShip の " + ctl + " の <-----（成功の形）が出ない");
            Assert.That(this.LogCount(m1, ScrShip, "----->", ctl), Is.GreaterThanOrEqualTo(1), "ACCESS ログに OrdTfShip の " + ctl + " の ----->");
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("規約：WindowsForms 31 回目の決定 2"), Basis("規約：WindowsForms 36 回目の決定 4"), Basis("規約：WindowsForms 37 回目の決定 1"), Basis("DEC-CMN-07")]
        [TestCase("一覧の行のボタン")]
        [TestCase("詳細のbtnShip")]
        [TestCase("確定")]
        [TestCase("取消")]
        [TestCase("元画面の再検索の失敗")]
        [TestCase("詳細の最新化の失敗")]
        public void SW60_出荷_B層の呼び出しが失敗する(string kind)
        {
            if (kind == "元画面の再検索の失敗" || kind == "詳細の最新化の失敗")
            {
                // ダイアログは普通に開き、閉じた後の元画面の B層（一覧の再検索・詳細の最新化）を失敗させる。元画面の UOC の RunGuarded の中で失敗するので、
                // 失敗の後に同じボタンを押すとダイアログが開く（多重の旗が戻る。規約 31 回目の決定 2）。失敗の後の画面の出方は期待にしない（DEC-CMN-07）
                bool det = kind == "詳細の最新化の失敗";
                Es e2 = this.NewEs();
                if (det) { this.OpenDetailOf(e2.K, e2.O); this.OpenShipFromDetail(e2.O); }
                else { this.OpenList(e2.K); this.OpenShipFromList(e2.O); }
                AccessMark mk = this.AccessLogMark();
                this.WaitProxyIdle();
                int cn = this.Proxy.Completed;
                this.Proxy.FailNext = 1;
                this.PressClose();
                Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(cn + 1).After(10000, 100), "失敗の要求が中継に届かない");
                this.CloseErrorDialogIfAny();
                Assert.That(() => this.App.UsableWindow(ScrShip) == null && this.App.Window(ScrShip) == null, Is.True.After(15000, 100), "ダイアログが閉じる");
                Assert.That(() => det ? this.AccessLines(mk, ScrDetail, "<-----", c => c == "btnShip").Count(x => x.IsError) : this.AccessLines(mk, ScrList, "<-----", IsHiddenButton).Count(x => x.IsError), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに元画面の [ERROR] の終了の行が出ない（UOC_ABEND を通っていない）");
                this.parent = det ? ScrDetail : ScrList;
                this.UseWindow(this.parent);
                // 失敗の後に元画面が残るかは期待にしない（DEC-CMN-07）。残っていれば、同じボタンを押すとダイアログが開く（多重の旗が戻っている）
                bool parentUp = FlaUI.Core.Tools.Retry.WhileFalse(() => this.App.UsableWindow(this.parent) != null, TimeSpan.FromSeconds(15), TimeSpan.FromMilliseconds(100)).Success;
                if (parentUp)
                {
                    Action again = det ? this.ButtonPress("btnShip") : this.ShipButtonPress(e2.O);
                    again();
                    this.WaitShipOpen(e2.O);
                }
                return;
            }

            bool cancel = kind == "取消";
            Es e = this.NewEs(shipped: cancel);
            if (kind == "詳細のbtnShip") this.OpenDetailOf(e.K, e.O);
            else this.OpenList(e.K);

            if (kind == "一覧の行のボタン" || kind == "詳細のbtnShip")
            {
                if (kind == "一覧の行のボタン") this.ExpectRows(new[] { e.O });
                Func<Action> mk = () => kind == "一覧の行のボタン" ? this.ShipButtonPress(e.O) : this.ButtonPress("btnShip");
                Action press = mk();
                AccessMark mark = this.AccessLogMark();
                this.WaitProxyIdle();
                int n = this.Proxy.Completed;
                this.Proxy.FailNext = 1;
                press();
                Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "失敗の要求が中継に届かない");
                this.CloseErrorDialogIfAny();
                this.CloseShipIfAny();
                Assert.That(() => this.FormLoadErrors(mark, ScrShip), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに OrdTfShip の Form_Load の [ERROR] の <----- が出ない");
                this.UseWindow(kind == "一覧の行のボタン" ? ScrList : ScrDetail);
                this.parent = kind == "一覧の行のボタン" ? ScrList : ScrDetail;
                Assert.That(() => this.App.UsableWindow(this.parent) != null, Is.True.After(15000, 100), "元画面が操作できる");

                Action again = mk();
                again();   // 失敗の後に同じボタンを押すと、ダイアログが開く（多重の旗が戻る。同じ o が開く）
                this.WaitShipOpen(e.O);
                return;
            }

            this.OpenShipFromList(e.O);
            if (!cancel) this.Fill("2198/05/01", null, null);
            AccessMark m1 = this.AccessLogMark();
            string ctl = cancel ? "btnMain2" : "btnMain1";
            this.WaitProxyIdle();
            int c1 = this.Proxy.Completed;
            if (cancel)
            {
                // 確認ダイアログを閉じる補助（ConfirmCancel）を使わない：失敗で出る ThreadException のダイアログと衝突する（前例 OrdTfHiddenBtnTests の HB12。DEC-CMN-07）
                this.ButtonPress("btnMain2")();
                AutomationElement cdlg = this.App.WaitDialog();
                Assert.That(ClientApp.DialogText(cdlg), Is.EqualTo(ConfirmCancelText), "確認ダイアログの本文");
                this.Proxy.FailNext = 1;
                Task.Run(() => { try { ClientApp.PressDialogButton(cdlg, "6"); } catch (Exception) { } });
            }
            else { this.Proxy.FailNext = 1; this.PressMain("btnMain1"); }
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(c1 + 1).After(10000, 100), "失敗の要求が中継に届かない");
            this.CloseErrorDialogIfAny();
            Assert.That(() => this.AccessLines(m1, ScrShip, "<-----", c => c == ctl).Count(x => x.IsError), Is.GreaterThanOrEqualTo(1).After(10000, 100), "ACCESS ログに [ERROR] の終了の行（<-----,OrdTfShip," + ctl + "）が出ない（UOC_ABEND を通っていない）");
            // ダイアログが残っていれば（残るかは期待にしない：DEC-CMN-07）、失敗の後の再押下が動く（多重の旗が戻っている）
            if (this.App.UsableWindow(ScrShip) != null)
            {
                this.Proxy.FailNext = 0;
                if (cancel)
                {
                    this.ButtonPress("btnMain2")();
                    AutomationElement d2 = this.App.WaitDialog();
                    Assert.That(ClientApp.DialogText(d2), Is.EqualTo(ConfirmCancelText), "失敗の後の再押下で確認が出る");
                    ClientApp.PressDialogButton(d2, "7");
                    Assert.That(() => this.App.FindDialog() == null, Is.True.After(10000, 100), "確認ダイアログが閉じない");
                }
                else
                {
                    this.Fill("", null, null);   // 出荷日を空にして、検証で止まる（DB を変えずに、要求が送られることだけ見る）
                    int rcv = this.Proxy.Received;
                    this.PressMain("btnMain1");
                    Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(rcv + 1).After(10000, 100), "失敗の後の再押下が要求を送らない（多重の旗が戻っていない）");
                }
            }
            this.CloseShipIfAny();
            if (cancel) { ExpectDb(e.O, new DateTime(2198, 4, 5), 7.25m, 1); ExpectStock(e, 7, 3); }
            else { ExpectDb(e.O, null, null, 1); ExpectStock(e, 10, 5); }
        }

        // ---------------------------------------------------------------- 保持したページが無くなる道（テスト仕様 OrdTfShipPageCase5。PG-7・PG-8）

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-104"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：画面共通（同時に当たるメッセージ）")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG7_確定_成功の後の詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(false);
            this.OpenLastPage(b);
            this.OpenDetail(b.Ids[0]);
            this.OpenShipFromDetail(b.Ids[0]);
            this.PgFill(b);
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;

            this.Proxy.HoldMs = 3500;
            this.PressMain("btnMain1");
            Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が要求を処理し終えない（Responded が増えない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない");
            TestData.DeleteOrder(b.Ids[0]);
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed(expectParent: false);   // 詳細は一覧へ切り替わる道（DEC-ORD-91）
            this.ExpectListShown();
            this.parent = ScrList;
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound), Msg(Info, MsgUpdated(b.Ids[0])));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(9), "P の在庫（確定の引落）");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-104"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：画面共通（同時に当たるメッセージ）")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG8_取消_成功の後の詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(true);
            this.OpenLastPage(b);
            this.OpenDetail(b.Ids[0]);
            this.OpenShipFromDetail(b.Ids[0]);
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;

            this.ConfirmCancel(true, () => { this.Proxy.HoldMs = 3500; });
            Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が要求を処理し終えない（Responded が増えない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない");
            TestData.DeleteOrder(b.Ids[0]);
            this.Proxy.HoldMs = 0;

            this.ExpectShipClosed(expectParent: false);
            this.ExpectListShown();
            this.parent = ScrList;
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound), Msg(Info, MsgCancelled(b.Ids[0])));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(11), "P の在庫（取消の戻し）");
            this.ExpectAfter(b, kind);
        }
    }
}
