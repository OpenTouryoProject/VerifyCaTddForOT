using System;
using System.Collections.Generic;
using System.Linq;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注一覧の E2E：条件クリア（CL）・メッセージの重なりと持ち越し（N）・送信中の 2 回目の操作（X）</summary>
    [TestFixture]
    public class OrdTfClearMessageTests : OrdTfTestBase
    {
        // ---------------------------------------------------------------- CL：条件クリア

        private void ExpectClearButton()
        {
            AutomationElement b = this.C("btnClear");
            Assert.That(Ui.Text(b), Is.EqualTo("条件クリア"), "btnClear のキャプション");
            Assert.That(Ui.Enabled(b), Is.True, "btnClear の活性");
        }

        [Test]
        [Basis("SC-ORD-01-B02"), Basis("EV-ORD-103"), Basis("規約：画面共通"), Basis("DEC-CMN-10"), Basis("決定 1")]
        public void CL1_クリア_ボタンの配置と表示名と活性()
        {
            string k = this.NewCustomerK();
            this.OpenOrdTf();

            this.ExpectClearButton();
            AutomationElement search = this.C("pnlSearch");
            foreach (string id in new[] { "btnClear", "ddlCustomer", "ddlEmployee", "txtOrderDateFrom", "txtOrderDateTo", "ddlShippedStatus" })
                Assert.That(Ui.FindByPrefix(search, id).Count, Is.EqualTo(1), "pnlSearch の中の " + id);
            Assert.That(Ui.Find(search, "dgvOrderList"), Is.Null, "pnlSearch の中に dgvOrderList がある");
            Assert.That(Ui.Find(search, "lblPageInfo"), Is.Null, "pnlSearch の中に lblPageInfo がある");
            AutomationElement footer = this.C("pnlFooter");
            Assert.That(Ui.Find(footer, "btnClear"), Is.Null, "pnlFooter の中に btnClear がある");
            Assert.That(Ui.FindByPrefix(footer, "btnMain").Count, Is.EqualTo(5), "pnlFooter の btnMain の数");

            this.SelectCustomer(k);
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));
            this.ExpectClearButton();

            this.SetFrom("2197/03/11");
            this.SetTo("2197/03/10");
            this.Search(false);
            this.ExpectMessages(Msg(Err, MsgRelation), Msg(Info, MsgNone));
            this.ExpectClearButton();
        }

        [Test]
        [Basis("EV-ORD-103"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05"), Basis("EV-ORD-102"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"), Basis("EV-ORD-104"), Basis("DEC-ORD-04")]
        public void CL2_クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる()
        {
            string k = this.NewCustomerK();
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            int e = this.data.NewEmployee(last, first);
            this.data.NewOrdersSequence(k, 45, Start2197, employeeId: e);
            this.OpenOrdTf();
            Baseline b = this.ReadBaseline();
            int m = TotalPagesOf(b);

            this.SelectCustomer(k);
            this.SelectEmployee(last, first);
            this.SetFrom("2197/01/01");
            this.SetTo("2197/12/31");
            this.SelectStatus("未出荷");
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));

            this.Clear();
            this.Eventually(() => this.T("lblTotalCount"), Is.Not.EqualTo(TotalText(45)), "lblTotalCount（全 45 件でなくなる）");

            this.ExpectInitialInputs();
            this.ExpectBaseline(b);
            this.ExpectMessages();
            this.ExpectFieldErrors("", "");

            this.NextPage();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, m)), "lblPageInfo");
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(b.Total), "lblTotalCount");
        }

        [Test]
        [Basis("EV-ORD-103"), Basis("EV-ORD-102"), Basis("SC-ORD-01-I06")]
        public void CL3_クリア_並べ替えとページが既定に戻りその後の検索も既定の並び()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 21, Start2197);
            this.OpenOrdTf();
            Baseline b = this.ReadBaseline();
            int m = TotalPagesOf(b);
            // 基準 b の 2 ページ目の並びを、画面から読んでおく（読んだ後に先頭へ戻る）
            this.NextPage();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, m)), "lblPageInfo");
            this.Eventually(() => this.OrderIds(), Is.Not.EqualTo(b.Ids), "2 ページ目の一覧");
            List<string> b2 = this.OrderIds();
            this.FirstPage();
            this.ExpectBaseline(b);

            this.ClickHeader("OrderID");
            this.Eventually(() => this.OrderIds().FirstOrDefault(), Is.Not.EqualTo(b.Ids[0]), "1 行目の受注 ID（昇順になる）");
            this.NextPage();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, m)), "lblPageInfo");

            this.Clear();
            this.ExpectBaseline(b);

            this.NextPage();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, m)), "lblPageInfo");
            this.Eventually(() => this.OrderIds(), Is.EqualTo(b2), "2 ページ目の並び");

            this.Search();
            this.ExpectBaseline(b);
        }

        [Test]
        [Basis("EV-ORD-103"), Basis("SC-ORD-01-B02"), Basis("EV-ORD-101"), Basis("DEC-CMN-12"), Basis("DEC-CMN-16"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("DEC-ORD-03"), Basis("決定 1"), Basis("決定 3")]
        [TestCase("0件")]
        [TestCase("関連チェック")]
        [TestCase("項目の違反")]
        public void CL4_クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る(string kind)
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            this.OpenOrdTf();
            Baseline b = this.ReadBaseline();

            if (kind == "0件")
            {
                this.SelectCustomer(k);
                this.Search();
                this.ExpectMessages(Msg(Info, MsgNone));
                this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(0));
            }
            else if (kind == "関連チェック")
            {
                this.SetFrom("2197/03/11");
                this.SetTo("2197/03/10");
                this.Search(false);
                this.ExpectMessages(Msg(Err, MsgRelation));
            }
            else
            {
                this.SetFrom("abc");
                this.SetTo("2197-01-05");
                this.Search(false);
                this.ExpectFieldErrors(MsgFormat, MsgFormat);
                Assert.That(this.Messages(), Is.Empty, "Messages()");
            }

            this.Clear();

            this.ExpectInitialInputs();
            this.ExpectBaseline(b);
            this.ExpectMessages();
            this.ExpectFieldErrors("", "");
        }

        // ---------------------------------------------------------------- N：メッセージの重なり

        [Test]
        [Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-10"), Basis("DEC-CMN-04"), Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-03"), Basis("決定 1")]
        public void N1_検索_検証エラーと0件の知らせが両方出る()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            this.OpenOrdTf();
            this.SelectCustomer(k);

            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));

            this.SetFrom("2197/03/11");
            this.SetTo("2197/03/10");
            this.Search(false);
            this.ExpectMessages(Msg(Err, MsgRelation), Msg(Info, MsgNone));
            Assert.That(this.Rows().Count, Is.EqualTo(0));
            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(0));
            this.ExpectFieldErrors("", "");
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("2197/03/11"));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo("2197/03/10"));

            this.SetFrom("");
            this.SetTo("");
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));

            this.SetFrom("2197/03/11");
            this.SetTo("2197/03/10");
            this.Search(false);
            this.ExpectMessages(Msg(Err, MsgRelation), Msg(Info, MsgNone));
            this.SetFrom("");
            this.SetTo("");
            this.SelectCustomer(l);
            this.Search();
            this.ExpectMessages();
            this.Eventually(() => this.Rows().Count, Is.EqualTo(1), "一覧の行数");
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(1));
        }

        [Test]
        [Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-11"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("EV-ORD-101"), Basis("DEC-ORD-03"), Basis("決定 1"), Basis("決定 3")]
        public void N2_検索_項目の違反と0件の知らせが両方出る()
        {
            string k = this.NewCustomerK();
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));

            this.SetFrom("abc");
            this.Search(false);

            this.Eventually(() => this.FieldError(true), Is.EqualTo(MsgFormat), "lblOrderDateFromError");
            this.ExpectMessages(Msg(Info, MsgNone));
            Assert.That(this.FieldError(false), Is.EqualTo(""));
            Assert.That(this.Rows().Count, Is.EqualTo(0));
            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(0));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("abc"));
        }

        [Test]
        [Basis("DEC-CMN-12"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-CMN-08"), Basis("決定 1"), Basis("決定 3")]
        [TestCase("関連チェック_次へ")]
        [TestCase("関連チェック_並べ替え")]
        [TestCase("関連チェック_ページ番号")]
        [TestCase("項目の違反_次へ")]
        [TestCase("項目の違反_並べ替え")]
        [TestCase("項目の違反_ページ番号")]
        public void N3_メッセージ_前の検索のエラーは次の操作の後に消える(string kind)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            bool relation = kind.StartsWith("関連チェック");
            string op = kind.Substring(kind.IndexOf('_') + 1);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.Violate(relation ? "前後関係" : "両方");
            if (!relation) Assert.That(this.Messages(), Is.Empty, "Messages()");

            if (op == "次へ") this.NextPage();
            else if (op == "並べ替え") this.ClickHeader("OrderDate");
            else this.EnterPageNo("2");

            if (op == "並べ替え")
            {
                this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
                this.ExpectHead(20, ids[0]);
            }
            else
            {
                this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
                this.ExpectHead(20, ids[24]);
            }
            this.ExpectMessages();
            this.ExpectFieldErrors("", "");
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo(relation ? "2197/03/11" : "abc"));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo(relation ? "2197/03/10" : "2197-01-05"));
        }

        [Test]
        [Basis("DEC-CMN-12"), Basis("DEC-ORD-17"), Basis("DEC-CMN-10"), Basis("EV-ORD-105"), Basis("決定 1")]
        public void N4_メッセージ_0件の知らせは並べ替えの後も出し続け_前の検索のエラーは消える()
        {
            string k = this.NewCustomerK();
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));
            this.SetFrom("2197/03/11");
            this.SetTo("2197/03/10");
            this.Search(false);
            this.ExpectMessages(Msg(Err, MsgRelation), Msg(Info, MsgNone));

            this.ClickHeader("OrderDate");

            this.ExpectMessages(Msg(Info, MsgNone));
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(0));
        }

        // ---------------------------------------------------------------- X：送信中の 2 回目の操作（決定 2）

        /// <summary>
        /// 中継の応答を 3500 ms 止め、1 回目を押して要求が届くのを待ち、同じ操作をもう 1 回押す（テスト仕様 1.5）。
        /// 押すのはウィンドウ メッセージ：UI スレッドが塞がっていても積まれ、非活性のコントロールには届かない（1.8 の実測）。
        /// 戻りは、止める前の受信件数 n。
        /// </summary>
        private int PressTwiceWhileHeld(Action press)
        {
            int n = this.Proxy.Received;
            this.Proxy.HoldMs = 3500;
            press();
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "1 回目の要求が中継に届かない");
            press();
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "応答が返らない");
            this.Proxy.HoldMs = 0;
            return n;
        }

        /// <summary>最終の状態を待った後、固定で 1 回だけ 2 秒待ち、送信が 1 件だけであることを確かめる</summary>
        private void ExpectSingleRequest(int n)
        {
            System.Threading.Thread.Sleep(2000);   // 積まれた 2 回目が呼び出しの後に処理されて送られるのを見落とさない（テスト仕様 1.5）
            Assert.That(this.Proxy.Received, Is.EqualTo(n + 1), "受信件数（送信は 1 件）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(n + 1), "完了件数（送信は 1 件）");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("決定 2"), Basis("DEC-ORD-85"), Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("EV-ORD-103"), Basis("DEC-CMN-08")]
        [TestCase("検索")]
        [TestCase("次へ")]
        [TestCase("見出し")]
        [TestCase("条件クリア")]
        [TestCase("ページ番号")]
        public void X1_送信_送信中の2回目の操作は止める(string kind)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            Baseline b = kind == "条件クリア" ? this.ReadBaseline() : null;
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            if (kind == "検索")
            {
                this.NextPage();
                this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            }

            Action press;
            switch (kind)
            {
                case "検索": press = this.ButtonPress("btnMain1"); break;
                case "次へ": press = this.ButtonPress("btnPageNext"); break;
                case "見出し": press = this.HeaderPress("OrderDate"); break;
                case "条件クリア": press = this.ButtonPress("btnClear"); break;
                default: press = this.EnterPress("2"); break;
            }
            int n = this.PressTwiceWhileHeld(press);

            switch (kind)
            {
                case "検索": this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45)); this.ExpectHead(20, ids[44]); break;
                case "次へ": this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45)); this.ExpectHead(20, ids[24]); break;
                case "見出し": this.ExpectHead(20, ids[0]); break;
                case "条件クリア": this.ExpectBaseline(b); break;
                default: this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45)); this.ExpectHead(20, ids[24]); break;
            }
            this.ExpectSingleRequest(n);
        }

        [Test]
        [Basis("決定 2"), Basis("EV-ORD-104")]
        public void X2_送信_止めた後の次の操作は送られる()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            int n = this.PressTwiceWhileHeld(this.ButtonPress("btnMain1"));
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.ExpectSingleRequest(n);

            this.NextPage();

            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, ids[24]);
            Assert.That(this.Proxy.Received, Is.EqualTo(n + 2), "受信件数（止めた後の次の操作が 1 件増える）");
        }
    }
}
