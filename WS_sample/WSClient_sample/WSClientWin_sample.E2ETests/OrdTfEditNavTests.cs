//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）E2E テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEditNavTests
//* クラス日本語名  ：一覧・詳細からの遷移と、保持したページが無くなっていたときの戻りの E2E（NW・ED・NF）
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
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>一覧・詳細からの遷移（NW・ED）と、保持したページが無くなっていたときの戻り（NF）</summary>
    [TestFixture]
    public class OrdTfEditNavTests : OrdTfEditTestBase
    {
        [Test]
        [Basis("EV-ORD-107"), Basis("EV-ORD-301"), Basis("32 回目の決定 4")]
        public void NW2_一覧_新規登録で登録画面が登録モードで開く()
        {
            Ctx c = this.NewCtx();
            this.OpenOrdTf();
            this.OpenNew();

            Assert.That(this.App.UsableWindow("OrdTfEdit"), Is.Not.Null, "OrdTfEdit が出ていない");
            Assert.That(this.App.UsableWindow("OrdTfList"), Is.Null, "遷移元の OrdTfList が残っている");
            this.ExpectText("lblOrderId", NewLabel);
            Assert.That(Ui.ComboItems(this.C("ddlCustomer")), Does.Contain(c.K.Name), "選択肢が構築された");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("DEC-ORD-86"), Basis("EV-ORD-107"), Basis("EV-ORD-309"), Basis("DEC-ORD-20"), Basis("画面遷移 F-2"), Basis("DEC-ORD-04")]
        public void NW3_一覧_新規登録は最後に実行した検索の条件を保持して登録のキャンセルで戻る()
        {
            Ctx c = this.NewCtx();
            List<int> ids = this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.SelectCombo("ddlCustomer", c.K2.Name);
            this.SelectEmployee(c.E2.Last, c.E2.First);
            this.SetFrom("2197/01/05");   // 検索は実行しない
            this.OpenNew();
            int n = this.Proxy.Completed;
            this.CancelPress();

            this.ExpectList();
            Assert.That(this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1), "一覧が再検索されていない");
            this.ExpectCustomer(c.K.Id);
            this.ExpectCombo("ddlEmployee", "");
            this.ExpectText("txtOrderDateFrom", "");
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectRows(DefaultPage(ids, 2));
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-202"), Basis("EV-ORD-301"), Basis("SC-ORD-02-B01")]
        public void ED2_詳細_編集で編集画面が編集モードで開く()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);

            Assert.That(this.App.UsableWindow("OrdTfEdit"), Is.Not.Null);
            Assert.That(this.App.UsableWindow("OrdTfDetail"), Is.Null, "詳細が残っている");
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectCombo("ddlCustomer", c.K.Name);
            this.ExpectCombo("ddlEmployee", c.E.Name);
        }

        [Test]
        [Basis("EV-ORD-202"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("DEC-ORD-107"), Basis("EV-ORD-201")]
        public void ED3_詳細_表示後に出荷確定されたら遷移せずエラー()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenAndSearch(c.K.Id);
            this.OpenDetail(o);
            Assert.That(this.IsEnabled("btnEdit"), Is.True, "（前提）btnEdit が活性");
            TestData.ShipOrder(o);
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnEdit"));
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（押した時点の DB を読み直す）");

            this.ExpectMessages(Msg(Err, MsgShippedFromDetail));
            this.ExpectText("lblOrderId", Id(o));
            Assert.That(this.App.UsableWindow("OrdTfEdit"), Is.Null, "編集画面が出た");
            this.ExpectText("lblShippedDate", DateTime.Today.ToString("yyyy/MM/dd"));
            this.ExpectText("lblStatus", "出荷済");
            Assert.That(this.IsEnabled("btnEdit"), Is.False, "btnEdit は非活性");
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1 は非活性");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("規約：画面共通"), Basis("EV-ORD-202"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("DEC-ORD-73"), Basis("DEC-ORD-107")]
        public void ED4_詳細_出荷済のエラーと商品マスタに無い明細の警告が両方出る()
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenAndSearch(c.K.Id);
            this.OpenDetail(o);
            this.ExpectMessages(Msg(Warn, MsgMissing));
            TestData.ShipOrder(o);
            int n = this.Proxy.Completed;
            Ui.InvokeAsync(this.C("btnEdit"));
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（押した時点の DB を読み直す）");
            Assert.That(this.App.UsableWindow("OrdTfEdit"), Is.Null, "編集画面が出た");

            this.ExpectMessages(Msg(Err, MsgShippedFromDetail), Msg(Warn, MsgMissing));
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectText("lblShippedDate", DateTime.Today.ToString("yyyy/MM/dd"));
            Assert.That(this.IsEnabled("btnEdit"), Is.False, "btnEdit は非活性");
            Assert.That(this.IsEnabled("btnMain1"), Is.False, "btnMain1 は非活性");
        }

        [Test]
        [Basis("EV-ORD-202"), Basis("EV-ORD-301"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-CMN-17")]
        public void ED5_詳細_消された受注の編集は保持した一覧状態の一覧へ戻る()
        {
            Ctx c = this.NewCtx();
            List<int> ids = this.data.NewOrdersSequence(c.K.Id, 25, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenDetail(ids[4]);
            TestData.DeleteOrder(ids[4]);
            Ui.InvokeAsync(this.C("btnEdit"));

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectListState(c.K, Pg(2, 2), TotalText(24), 4);
            this.Search();
            this.ExpectMessages();
        }

        [Test]
        [Basis("DEC-ORD-106"), Basis("EV-ORD-302"), Basis("DEC-ORD-40"), Basis("DEC-ORD-28")]
        public void NF1_顧客選択のERR_NOTFOUNDで戻るとき保持したページが無ければ最終ページ()
        {
            Ctx c = this.NewCtx();
            List<int> ids = this.data.NewOrdersSequence(c.K.Id, 21, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(21));
            this.OpenNew();
            TestData.DeleteOrder(ids[0]);
            TestData.DeleteCustomer(c.K2.Id);
            this.Choose("ddlCustomer", c.K2.Name);

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectListState(c.K, Pg(1, 1), TotalText(20));
        }

        [Test]
        [Basis("DEC-ORD-106"), Basis("EV-ORD-309"), Basis("DEC-ORD-20")]
        public void NF2_登録のキャンセルで戻るとき保持したページが無ければ最終ページ()
        {
            Ctx c = this.NewCtx();
            List<int> ids = this.data.NewOrdersSequence(c.K.Id, 21, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.NextPage();
            this.OpenNew();
            TestData.DeleteOrder(ids[0]);
            this.CancelPress();

            this.ExpectList();
            this.ExpectMessages();
            this.ExpectListState(c.K, Pg(1, 1), TotalText(20));
        }
    }
}
