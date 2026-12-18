using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>削除して戻った一覧での知らせ（DEL-11）と、送信中の 2 回目の操作（XD-4。窓が残る道）の E2E</summary>
    [TestFixture]
    public class OrdTfDetailMessageTests : OrdTfDetailTestBase
    {
        [Test]
        [Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-102"), Basis("EV-ORD-103"), Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        [TestCase("検索")]
        [TestCase("条件クリア")]
        [TestCase("ページ移動")]
        [TestCase("ページ番号")]
        [TestCase("並べ替え")]
        public void DEL11_削除して戻った一覧での次の操作の後に削除の完了の知らせは出ない(string op)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenAndSearch(k);
            this.OpenDetail(ids[44]);
            this.Delete(ids[44], true);
            this.ExpectListShown();
            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Info, MsgDeleted(ids[44])) }), "（前提）削除の完了の知らせ");
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(44)), "（前提）lblTotalCount");
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(Pg(1, 3)), "（前提）lblPageInfo");

            switch (op)
            {
                case "検索": this.Search(); this.ExpectView(Pg(1, 3), 1, null, TotalText(44)); break;
                case "条件クリア": this.Clear(); this.ExpectInitialInputs(); break;
                case "ページ移動": this.NextPage(); this.ExpectView(Pg(2, 3), 2, null, TotalText(44)); break;
                case "ページ番号": this.EnterPageNo("2"); this.ExpectView(Pg(2, 3), 2, null, TotalText(44)); break;
                default: this.ClickHeader("OrderDate"); this.ExpectHead(20, ids[0]); break;
            }

            this.ExpectMessages();
        }

        [Test]
        [Basis("規約：WindowsForms（31 回目の決定 2。多重クリックの抑止）"), Basis("EV-ORD-203"), Basis("ERR-CONFLICT")]
        public void XD4_削除_ERR_CONFLICTで詳細に留まる道の2回目の操作は送らない()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            int t0 = ids[2], t = ids[1];
            this.AddLine(t0);
            this.AddLine(t);
            this.OpenAndSearch(k);

            // 参照：止めずに同じ流れ（詳細に留まる）で、受信件数の増分 K を測る
            this.OpenDetail(t0);
            TestData.BumpOrder(t0, 99.00m);
            int a = this.Proxy.Received;
            this.Delete(t0, true);
            this.ExpectMessages(Msg(Err, MsgConflict));
            this.Eventually(() => this.T("lblFreight"), Is.EqualTo("99.00"), "（参照）lblFreight");
            Thread.Sleep(2000);
            int K = this.Proxy.Received - a;
            this.Back();

            // 本番：削除の要求を止めている間に、btnMain1 を 2 回目に押す
            this.OpenDetail(t);
            TestData.BumpOrder(t, 99.00m);
            Action second = this.ButtonPress("btnMain1");
            int b = this.Proxy.Received, nC = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            this.ButtonPress("btnMain1")();   // メッセージで押す（確認が UOC の中＝UIA の Invoke の中で開くので、Invoke では確認が読めない。規約 37 回目の決定 1）
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(ConfirmText(t)), "確認の本文");
            Task.Run(() => { try { ClientApp.PressDialogButton(dlg, "6"); } catch (Exception) { } });   // 「はい」。削除の要求が止まる
            Assert.That(() => this.Proxy.Received, Is.GreaterThanOrEqualTo(b + 1).After(10000, 100), "削除の要求が中継に届かない");
            Assert.That(this.Proxy.Completed, Is.EqualTo(nC), "（前提）呼び出しの途中でない（完了件数が増えた）");
            second();
            this.Proxy.HoldMs = 0;
            this.Eventually(() => { this.App.AssertNoDialog(); return this.T("lblFreight"); }, Is.EqualTo("99.00"), "lblFreight（最新の再表示。待つ間に確認ダイアログが再び出たら、そこで失敗にする）");
            Thread.Sleep(2000);   // 積まれた 2 回目が、呼び出しの後に処理されて確認が再び出る・要求が送られるのを見落とさない

            this.App.AssertNoDialog();
            this.ExpectMessages(Msg(Err, MsgConflict));
            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(t)));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));
            Assert.That(this.Proxy.Received - b, Is.EqualTo(K), "受信件数の増分（止めない同じ流れと同じ）");
        }
    }
}
