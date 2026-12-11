using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注の削除（確認ダイアログ・完了・ERR-CONFLICT・ERR-NOTFOUND・ERR-BIZ）の E2E（DEL）</summary>
    [TestFixture]
    public class OrdTfDetailDeleteTests : OrdTfDetailTestBase
    {
        /// <summary>未出荷の受注に、存在する商品 A の明細と、消した商品 Z の明細を足す（警告が出る）</summary>
        private void AddMissingLine(int orderId)
        {
            int a = this.data.NewProduct(mark: 'A', unitsInStock: 7);
            int z = this.data.NewProduct(mark: 'Z');
            this.data.NewDetail(orderId, a, 10.00m, 2, 0f);
            this.data.NewDetail(orderId, z, 100.00m, 1, 0f);
            this.data.DeleteProduct(z);
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("共通仕様 4 節"), Basis("規約：WindowsForms")]
        public void DEL1_削除_確認を取り消すと何もしない()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k);
            this.AddMissingLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);
            List<string> before = this.Messages();
            Assert.That(before, Is.EqualTo(new List<string> { Msg(Warn, MsgMissing) }), "（前提）詳細の警告");

            this.Delete(o, false);

            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(o)), "詳細のまま");
            Assert.That(this.Messages(), Is.EqualTo(before), "Messages() が押す前と同じ");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 は活性のまま");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(2));
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("共通仕様 4 節"), Basis("DEC-ORD-22"), Basis("規約：画面共通"), Basis("規約：WindowsForms")]
        public void DEL2_削除_承認すると削除して保持された一覧状態で一覧へ戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.AddLine(ids[24]);
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, ids[24]);
            this.OpenDetail(ids[24]);
            int n = this.Proxy.Completed;

            this.Delete(ids[24], true);
            this.ExpectListShown();

            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 2).After(10000, 100), "削除の要求と一覧の再検索で完了件数が 2 以上増える");
            this.ExpectMessages(Msg(Info, MsgDeleted(ids[24])));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 3), 2, null, TotalText(44));
            this.ExpectRows(Enumerable.Range(0, 20).Select(j => ids[23 - j]));
            Assert.That(TestData.CountOrders(ids[24]), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(ids[24]), Is.EqualTo(0));
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("DEC-ORD-06"), Basis("DEC-ORD-02"), Basis("DEC-ORD-23"), Basis("DEC-ORD-22")]
        public void DEL3_削除_最後のページの最後の1件を消すと最終ページを表示する()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 41, Start2197);
            this.OpenAndSearch(k);
            this.LastPage();
            this.ExpectView(Pg(3, 3), 3, null, TotalText(41));
            this.ExpectHead(1, ids[0]);
            this.OpenDetail(ids[0]);

            this.Delete(ids[0], true);
            this.ExpectListShown();

            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectRows(Enumerable.Range(0, 20).Select(j => ids[20 - j]));
            this.ExpectMessages(Msg(Info, MsgDeleted(ids[0])));
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("共通仕様 9.1 節"), Basis("共通仕様 7 節"), Basis("EV-ORD-201"), Basis("規約：画面共通")]
        public void DEL4_削除_他の利用者が更新していたらERR_CONFLICTで最新を再表示する()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 2, Start2197);
            int t = ids[1], r = ids[0];
            this.AddLine(t);
            this.OpenAndSearch(k);
            this.OpenDetail(t);
            TestData.BumpOrder(t, 99.00m);

            this.Delete(t, true);

            this.ExpectMessages(Msg(Err, MsgConflict));
            this.Eventually(() => this.T("lblFreight"), Is.EqualTo("99.00"), "lblFreight（最新の再表示）");
            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(t)));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(t), Is.EqualTo(1));
            this.App.AssertNoDialog();

            this.Delete(t, true);
            this.ExpectListShown();

            this.ExpectMessages(Msg(Info, MsgDeleted(t)));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(1, 1), 1, null, TotalText(1));
            this.ExpectRows(new[] { r });
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-NOTFOUND"), Basis("F-2"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("規約：画面共通")]
        public void DEL5_削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, Start2197);
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectHead(5, ids[4]);
            this.OpenDetail(ids[4]);
            TestData.DeleteOrder(ids[4]);

            this.Delete(ids[4], true);
            this.ExpectListShown();

            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(24));
            this.ExpectRows(new[] { ids[3], ids[2], ids[1], ids[0] });
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-105"), Basis("DEC-ORD-28"), Basis("DEC-ORD-81"), Basis("規約：画面共通")]
        public void DEL14_削除_ERR_CONFLICTで止まり読み直しで受注が消えていたらERR_NOTFOUNDとERR_CONFLICTの2行で一覧へ戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, Start2197);
            int t = ids[4];
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectHead(5, t);
            this.OpenDetail(t);
            TestData.BumpOrder(t, 99.00m);

            this.DeleteThenRemoveWhileHeld(t);
            this.ExpectListShown();

            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細の窓が残っている");
            this.ExpectMessagesAnyOrder(Msg(Err, MsgNotFound), Msg(Err, MsgConflict));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(24));
            this.ExpectRows(new[] { ids[3], ids[2], ids[1], ids[0] });
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-105"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-28"), Basis("規約：画面共通")]
        public void DEL15_削除_出荷済のERR_BIZで止まり読み直しで受注が消えていたらERR_NOTFOUNDの1行で一覧へ戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, Start2197);
            int t = ids[4];
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectHead(5, t);
            this.OpenDetail(t);
            TestData.SetShippedDate(t, new DateTime(2197, 3, 10));   // RowVersion は変えない（出荷済の ERR-BIZ の道）

            this.DeleteThenRemoveWhileHeld(t);   // B層が削除の要求を処理し終えた後に受注を消す（Responded と完了件数の印）
            this.ExpectListShown();

            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細の窓が残っている");
            this.ExpectMessages(Msg(Err, MsgNotFound));   // 出荷済のエラーを出さない
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(24));
            this.ExpectRows(new[] { ids[3], ids[2], ids[1], ids[0] });
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-80"), Basis("規約：画面共通"), Basis("EV-ORD-206")]
        public void DEL6_削除_表示の後に出荷されていたらERR_BIZで詳細に留まる()
        {
            string k = this.NewCustomerK();
            int t = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2197, 4, 1));
            this.AddLine(t);
            int r = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 2));
            this.OpenAndSearch(k);
            this.OpenDetail(t);
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "（前提）btnMain1 が活性");
            TestData.SetShippedDate(t, new DateTime(2197, 3, 10));

            this.Delete(t, true);

            this.ExpectMessages(Msg(Err, MsgDeleteShipped));
            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(t)));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(t), Is.EqualTo(1));
            this.Eventually(() => this.DetailRows().Count, Is.EqualTo(1), "明細の行（詳細のまま）");
            this.Eventually(() => this.T("lblShippedDate"), Is.EqualTo("2197/03/10"), "lblShippedDate（最新に読み直す）");
            Assert.That(this.T("lblStatus"), Is.EqualTo("出荷済"));
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1 は非活性");
            this.App.AssertNoDialog();

            this.Back();

            this.ExpectMessages();
            this.ExpectCustomer(k);
            this.ExpectRows(new[] { r, t });
        }

        [Test]
        [Basis("規約：画面共通"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-101"), Basis("DEC-ORD-02"), Basis("DEC-ORD-23")]
        public void DEL7_削除_削除の完了と0件の知らせが両方出る()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k);
            this.AddLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);

            this.Delete(o, true);
            this.ExpectListShown();

            this.ExpectMessagesAnyOrder(Msg(Info, MsgDeleted(o)), Msg(Info, MsgNone));
            this.ExpectView(Pg(1, 1), 1, null, TotalText(0));
            this.ExpectCustomer(k);
        }

        [Test]
        [Basis("規約：画面共通"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-73"), Basis("ERR-BIZ")]
        public void DEL8_削除_出荷済のERR_BIZと商品マスタに無い明細の警告が両方出る()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2197, 4, 1));
            this.AddMissingLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);
            this.ExpectMessages(Msg(Warn, MsgMissing));
            TestData.SetShippedDate(o, new DateTime(2197, 3, 10));

            this.Delete(o, true);

            this.ExpectMessages(Msg(Err, MsgDeleteShipped), Msg(Warn, MsgMissing));
            this.Eventually(() => this.T("lblStatus"), Is.EqualTo("出荷済"), "lblStatus（最新に読み直す）");
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1 は非活性");
        }

        [Test]
        [Basis("規約：画面共通"), Basis("ERR-CONFLICT"), Basis("EV-ORD-203"), Basis("DEC-ORD-73")]
        public void DEL9_削除_ERR_CONFLICTと商品マスタに無い明細の警告が両方出る()
        {
            string k = this.NewCustomerK();
            int o = this.data.NewOrder(customerId: k, freight: 5.00m);
            this.AddMissingLine(o);
            this.OpenAndSearch(k);
            this.OpenDetail(o);
            this.ExpectMessages(Msg(Warn, MsgMissing));
            TestData.BumpOrder(o, 77.00m);

            this.Delete(o, true);

            this.ExpectMessages(Msg(Err, MsgConflict), Msg(Warn, MsgMissing));
            this.Eventually(() => this.T("lblFreight"), Is.EqualTo("77.00"), "lblFreight（最新の再表示）");
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("規約：WindowsForms"), Basis("決定 2（31 回目）")]
        public void DEL10_削除_確認でいいえの後にもう一度削除すると削除される()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 2, Start2197);
            int t = ids[1], r = ids[0];
            this.AddLine(t);
            this.OpenAndSearch(k);
            this.OpenDetail(t);

            this.Delete(t, false);
            Assert.That(this.T("lblOrderId"), Is.EqualTo(Id(t)));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));

            this.Delete(t, true);
            this.ExpectListShown();

            this.ExpectMessages(Msg(Info, MsgDeleted(t)));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
            this.ExpectRows(new[] { r });
        }

        [Test]
        [Basis("EV-ORD-203"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104")]
        public void DEL12_削除_既に消されていたとき戻る一覧でページが無くなっていたら最終ページ()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 41, Start2197);
            this.OpenAndSearch(k);
            this.LastPage();
            this.ExpectView(Pg(3, 3), 3, null, TotalText(41));
            this.ExpectHead(1, ids[0]);
            this.OpenDetail(ids[0]);
            TestData.DeleteOrder(ids[0]);

            this.Delete(ids[0], true);
            this.ExpectListShown();

            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(k);
            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectHead(20, ids[20]);
            this.PrevPage();
            this.ExpectView(Pg(1, 2), 1, null, TotalText(40));
            this.ExpectHead(20, ids[40]);
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("EV-ORD-101"), Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("DEC-ORD-28")]
        [TestCase("削除の完了")]
        [TestCase("ERR-NOTFOUND")]
        public void DEL13_削除_ERR_NOTFOUNDで戻った一覧から詳細へ行って戻ると知らせは出ない(string kind)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.OpenDetail(ids[2]);
            if (kind == "ERR-NOTFOUND") TestData.DeleteOrder(ids[2]);
            this.Delete(ids[2], true);
            this.ExpectListShown();
            string premise = kind == "削除の完了" ? Msg(Info, MsgDeleted(ids[2])) : Msg(Err, MsgNotFound);
            this.Eventually(() => this.Messages(), Is.EqualTo(new List<string> { premise }), "（前提）復帰した一覧の知らせ");
            this.ExpectView(Pg(1, 1), 1, null, TotalText(2));
            this.OpenDetail(ids[1]);

            this.Back();

            this.ExpectMessages();
            this.ExpectCustomer(k);
            this.ExpectView(Pg(1, 1), 1, null, TotalText(2));
            this.ExpectRows(new[] { ids[1], ids[0] });
        }
    }
}
