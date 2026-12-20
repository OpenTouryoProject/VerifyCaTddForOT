using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>出荷ステータス更新ダイアログの E2E：取消（SW-39〜SW-45。EV-ORD-403）。確認は UOC の中で出るので、ボタンは PostMessage で押す。テスト仕様 3.4</summary>
    [TestFixture]
    public class OrdTfShipCancelTests : OrdTfShipTestBase
    {
        [Test]
        [Basis("EV-ORD-403"), Basis("OD-T5"), Basis("DEC-ORD-55"), Basis("規約：WindowsForms 37 回目の決定 1")]
        public void SW39_取消_確認して承認すると未出荷に戻る()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgCancelled(e.O)));
            this.Eventually(() => this.Rows()[0].Take(9).ToList(),
                Is.EqualTo(new List<string> { Id(e.O), this.data.CustomerNames[e.K], "", "2198/03/01", "2198/12/31", "", this.data.ShipperNames[e.S0], "57.25", "未出荷" }), "o の行（出荷日が空・配送業者は変えない・状況は未出荷）");
            this.Eventually(() => this.Rows()[0][9], Is.EqualTo("出荷更新"), "o の行の操作列の文字（出荷日が無い行）");
            ExpectDb(e.O, null, 7.25m, 2, e.S0);
            ExpectStock(e, 10, 5);
        }

        [Test]
        [Basis("EV-ORD-403")]
        public void SW40_取消_確認でいいえなら何もしない()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            int n = this.Proxy.Completed;

            this.ConfirmCancel(false);

            Thread.Sleep(2000);   // 「何も起きない」の確かめ（固定 1 回）
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "いいえなのにサーバが呼ばれた");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            Assert.That(this.Messages(), Is.Empty, "ダイアログの共通メッセージ領域が空");
            Assert.That(Ui.FindByPrefix(this.PC("pnlMessageArea"), "msg").Count, Is.EqualTo(0), "元画面の共通メッセージ領域が空");
            ExpectDb(e.O, new DateTime(2198, 4, 5), null, 1);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("DEC-ORD-78")]
        public void SW41_取消_詳細から取り消すと詳細が最新になる()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgCancelled(e.O)));
            this.Eventually(() => this.T("lblShippedDate"), Is.EqualTo(""), "lblShippedDate が空");
            Assert.That(this.T("lblStatus"), Is.EqualTo("未出荷"), "lblStatus");
            Assert.That(this.IsEnabled("btnEdit"), Is.True, "btnEdit が活性");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1（削除）が活性");
        }

        [Test]
        [Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-203"), Basis("DEC-ORD-78"), Basis("DEC-ORD-22")]
        public void SW42_取消_詳細から取り消した後の削除は競合しない()
        {
            Es e = this.NewEs(shipped: true);
            int o2 = this.NewPlainOrder(e.K, new DateTime(2198, 4, 5), new DateTime(2198, 3, 2));   // 削除の後の一覧が 0 件にならないように、同じ顧客の別の受注を置く（DEC-CMN-10 の 0 件の知らせを出さない）
            this.OpenDetailOf(e.K, e.O);
            this.OpenShipFromDetail(e.O);
            this.ConfirmCancel(true);
            this.ExpectShipClosed();
            this.Eventually(() => this.IsEnabled("btnMain1"), Is.True, "（前提）削除が活性");

            this.Delete(e.O, true);

            this.ExpectListShown();
            this.ExpectMessages(Msg(Info, MsgDeleted(e.O)));
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(0), "DB に o が無い");
            this.ExpectRows(new[] { o2 });
        }

        [Test]
        [Basis("EV-ORD-403"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53")]
        public void SW43_取消_競合は最新を再表示する()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.BumpOrder(e.O, 99m);

            this.ConfirmCancel(true);

            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { Msg(Err, MsgConflict) }), "競合のエラー 1 行");
            this.Eventually(() => Num(this.T("txtFreight")), Is.EqualTo(99m), "txtFreight（最新）");
            Assert.That(this.IsEnabled("btnMain2"), Is.True, "btnMain2 が活性（出荷済のまま）");
            Assert.That(this.App.UsableWindow(ScrShip), Is.Not.Null, "ダイアログが残る");
            ExpectDb(e.O, new DateTime(2198, 4, 5), 99m, 2);
            ExpectStock(e, 7, 3);
        }

        [Test]
        [Basis("EV-ORD-403"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52")]
        public void SW44_取消_消されていたら一覧へERR_NOTFOUND()
        {
            Es e = this.NewEs(shipped: true);
            int o2 = this.NewPlainOrder(e.K, new DateTime(2198, 4, 5), new DateTime(2198, 3, 2));
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            TestData.DeleteOrder(e.O);

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(e.K);
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(1)), "全 1 件");
            this.ExpectRows(new[] { o2 });
        }

        [Test]
        [Basis("EV-ORD-403")]
        public void SW45_取消_入力欄の値を見ない()
        {
            Es e = this.NewEs(shipped: true);
            this.OpenList(e.K);
            this.OpenShipFromList(e.O);
            this.Fill("abc", null, "-1");

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            this.ExpectMessages(Msg(Info, MsgCancelled(e.O)));
            ExpectDb(e.O, null, 7.25m, 2);
            ExpectStock(e, 10, 5);
        }

        // ---------------------------------------------------------------- 保持したページが無くなる道（テスト仕様 OrdTfShipPageCase5。PG-5・PG-6・PG-10）

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-403"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG5_取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(true);
            this.OpenLastPage(b);
            this.OpenShipFromList(b.Ids[0]);
            TestData.DeleteOrder(b.Ids[0]);

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG6_取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(true);
            this.OpenLastPage(b);
            this.OpenDetail(b.Ids[0]);
            this.OpenShipFromDetail(b.Ids[0]);
            TestData.DeleteOrder(b.Ids[0]);

            this.ConfirmCancel(true);

            this.ExpectShipClosed(expectParent: false);
            this.ExpectListShown();
            this.parent = ScrList;
            this.ExpectLanded(b, PgRange(b, 21, 2), Msg(Err, MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(10), "P の在庫");
            this.ExpectAfter(b, kind);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("F-2"), Basis("EV-ORD-104"), Basis("EV-ORD-403"), Basis("EV-ORD-108"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-113"), Basis("DEC-ORD-55"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ", Category = "Prev")]
        [TestCase("復帰", Category = "Return")]
        public void PG10_取消_成功の後の一覧の再検索で保持したページが無くなっていたら最終ページ(string kind)
        {
            PgBoard b = this.NewPgBoard(true);
            this.OpenLastPage(b);
            this.OpenShipFromList(b.Ids[0]);
            TestData.DeleteOrder(b.Ids[1]);   // 対象でない受注（i = 2）を消して、保持したページ（3）を無くす
            int r0 = this.Proxy.Received;

            this.ConfirmCancel(true);

            this.ExpectShipClosed();
            List<int> rows = PgRange(b, 21, 3);
            rows.Add(b.Ids[0]);
            this.ExpectLanded(b, rows, Msg(Info, MsgCancelled(b.Ids[0])));
            ExpectDb(b.Ids[0], null, null, 2);
            Assert.That(TestData.GetUnitsInStock(b.P), Is.EqualTo(11), "P の在庫");
            this.ExpectReceived(r0 + 2, "中継の受信件数（取消の要求と再検索の要求）");
            this.ExpectAfter(b, kind);
        }
    }
}
