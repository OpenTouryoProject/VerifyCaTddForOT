//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）E2E テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEditMessageTests
//* クラス日本語名  ：受注詳細（登録・編集）の同時に当たるメッセージ・戻りで消えていたとき・多重クリック・論理名の E2E（WR・RC・XD・DDL）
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
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 受注詳細（登録・編集）：同時に当たるメッセージ（WR）・保存・編集の戻りで受注が消えていたとき（RC）・送信中の 2 回目の操作（XD）・論理名の引き継ぎ（DDL）。
    /// </summary>
    [TestFixture]
    public class OrdTfEditMessageTests : OrdTfEditTestBase
    {
        // ---------------------------------------------------------------- WR：同時に当たるメッセージ

        [Test]
        [Basis("DEC-ORD-44")]
        [TestCase("数量の変更")]
        [TestCase("商品の選択")]
        [TestCase("行の削除")]
        public void WR1_在庫超過_超える行が残る間は警告を消さない(string kind)
        {
            Ctx c = this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5), b5 = this.NewProd('B', 10.00m, 5);
            this.OpenNewScreen();
            this.FillLine(1, a5, 6);
            this.AddLineRow();
            this.FillLine(2, b5, 6);
            this.ExpectMessages(Msg(Warn, MsgStock));   // 2 行が超えても 1 行

            if (kind == "数量の変更")
            {
                this.Type("txtLineQuantity1", "1");
                this.ExpectMessages(Msg(Warn, MsgStock));
                this.Type("txtLineQuantity2", "1");
            }
            else if (kind == "商品の選択")
            {
                this.PickProduct(1, c.P1);
                this.ExpectMessages(Msg(Warn, MsgStock));
                this.PickProduct(2, c.P2);
            }
            else
            {
                this.AddLineRow();
                this.FillLine(3, c.P1, 1);
                this.RemoveLineRow(1);
                this.ExpectMessages(Msg(Warn, MsgStock));
                this.RemoveLineRow(1);
            }
            this.ExpectMessages();
        }

        [Test]
        [Basis("DEC-ORD-44"), Basis("EV-ORD-301")]
        public void WR2_在庫超過_編集の読み込みで既存の明細が超えていれば警告を出す()
        {
            Ctx c = this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5);
            int o = this.NewEO(c);
            this.Detail(o, a5, 10.00m, 6, 0f);
            this.OpenEditOf(c, o);
            this.ExpectMessages(Msg(Warn, MsgStock));
        }

        [Test]
        [Basis("DEC-ORD-44")]
        public void WR3_在庫超過_在庫が空の行は超える行に数えない()
        {
            this.NewCtx();
            Prod n = this.NewProd('N', 15.00m, null), a5 = this.NewProd('A', 10.00m, 5);
            this.OpenNewScreen();
            this.FillLine(1, n, 999);
            this.ExpectMessages();
            this.AddLineRow();
            this.FillLine(2, a5, 6);
            this.ExpectMessages(Msg(Warn, MsgStock));
            this.Type("txtLineQuantity2", "1");
            this.ExpectMessages();
        }

        [Test]
        [Basis("DEC-ORD-84"), Basis("OD-T1"), Basis("EV-ORD-306"), Basis("DEC-ORD-44"), Basis("規約：画面共通")]
        public void WR4_商品選択_重複のエラーと在庫超過の警告が両方出る()
        {
            this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5);
            this.OpenNewScreen();
            this.FillLine(1, a5, 6);
            this.ExpectMessages(Msg(Warn, MsgStock));
            this.AddLineRow();
            this.PickNoCall("ddlLineProduct2", a5.Name);   // サーバを呼ばない選択：件数を待たず、エラーの行を待つ

            this.ExpectMessages(Msg(Err, MsgDup), Msg(Warn, MsgStock));
            this.ExpectCombo("ddlLineProduct2", "");
        }

        [Test]
        [Basis("DEC-ORD-84"), Basis("OD-T1"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82")]
        public void WR5_商品選択_重複のエラーと商品マスタに無い明細の警告が両方出る()
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenEditOf(c, o);
            this.ExpectMessages(Msg(Warn, MsgMissing));
            this.AddLineRow();
            this.PickNoCall("ddlLineProduct3", c.P1.Name);   // サーバを呼ばない選択

            this.ExpectMessages(Msg(Err, MsgDup), Msg(Warn, MsgMissing));
        }

        [Test]
        [Basis("規約：画面共通"), Basis("DEC-ORD-44"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82")]
        public void WR6_警告_在庫超過と商品マスタに無い明細が両方出て解消で消える()
        {
            Ctx c = this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5), za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, a5, 10.00m, 6, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenEditOf(c, o);

            this.ExpectMessagesAnyOrder(Msg(Warn, MsgStock), Msg(Warn, MsgMissing));
            this.RemoveLineRow(2);
            this.ExpectMessages(Msg(Warn, MsgStock));
            this.Type("txtLineQuantity1", "1");
            this.ExpectMessages();
        }

        [Test]
        [Basis("規約：画面共通"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-34"), Basis("DEC-ORD-73"), Basis("DEC-ORD-76")]
        public void WR7_保存_ERR_CONFLICTの後の編集で警告も出てサーバのエラーの行は消えない()
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            TestData.BumpOrder(o, 99.00m);
            this.SaveStay();

            this.ExpectMessages(Msg(Err, MsgConflict), Msg(Warn, MsgMissing));
            this.RemoveLineRow(2);
            this.ExpectMessages(Msg(Err, MsgConflict));
        }

        [Test]
        [Basis("規約：画面共通"), Basis("DEC-ORD-35"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82"), Basis("EV-ORD-308")]
        public void WR8_保存_完了の情報と商品マスタに無い明細の警告が詳細で両方出る()
        {
            Ctx c = this.NewCtx();
            Prod za = this.NewProd('Y', 100.00m, 1);
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.Detail(o, za, 100.00m, 1, 0f);
            this.DeleteMissing(za);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Kyoto");
            this.SaveToDetail();

            this.ExpectMessages(Msg(Warn, MsgMissing), Msg(Info, MsgSaved(o)));
        }

        [Test]
        [Basis("規約：画面共通"), Basis("ERR-VALIDATION"), Basis("DEC-CMN-04"), Basis("DEC-ORD-31"), Basis("DEC-ORD-44")]
        public void WR9_保存_検証エラーの後に在庫超過の警告も出てエラーは1行()
        {
            Ctx c = this.NewCtx();
            Prod a5 = this.NewProd('A', 10.00m, 5);
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.Type("txtOrderDate", "2197/04/02"); this.Type("txtRequiredDate", "2197/04/01");
            this.FillLine(1, a5, 6);
            this.SaveStay();

            this.ExpectText("lblOrderId", NewLabel);
            this.Eventually(() => this.Messages().Count, Is.EqualTo(2), "共通メッセージ領域の行（エラー 1 行・警告 1 行）");
            List<string> m = this.Messages();
            Assert.That(m[0], Does.StartWith(Err + "：")); Assert.That(m[0].Length, Is.GreaterThan((Err + "：").Length));
            Assert.That(m[1], Is.EqualTo(Msg(Warn, MsgStock)));
            this.ExpectText("lblOrderDateError", ""); this.ExpectText("lblRequiredDateError", "");
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
        }

        // ---------------------------------------------------------------- RC：戻りで受注が消えていたとき

        private int OtherOrderOfK(Ctx c)
        {
            return this.data.NewOrder(customerId: c.K.Id, employeeId: c.E.Id, orderDate: Start2197.AddDays(1));
        }

        [Test]
        [Basis("DEC-ORD-92"), Basis("EV-ORD-308"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("規約：画面共通")]
        public void RC1_保存の成功の後_詳細の表示で消えていたら一覧へエラーと完了の2行()
        {
            Ctx c = this.NewCtx();
            this.OtherOrderOfK(c);
            this.OpenAndSearch(c.K.Id);
            this.OpenNew();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.FillLine(1, c.P1, 1);
            int newId = 0;
            this.PressHeldThen(() => Ui.InvokeAsync(this.C("btnMain1")), () =>
            {
                newId = TestData.OrderIdsOf(c.K.Id).Max();
                this.data.Track(newId);
                TestData.DeleteOrder(newId);
            });

            this.ExpectList();
            this.ExpectMessagesAnyOrder(Msg(Err, MsgNotFound), Msg(Info, MsgSaved(newId)));
            this.ExpectCustomer(c.K.Id);
            this.ExpectText("lblTotalCount", TotalText(1));
        }

        [Test]
        [Basis("DEC-ORD-93"), Basis("EV-ORD-308"), Basis("EV-ORD-301"), Basis("ERR-CONFLICT"), Basis("ERR-NOTFOUND")]
        public void RC2_編集の保存が競合し_再表示の前に消えていたら一覧へエラー2行()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OtherOrderOfK(c);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            TestData.BumpOrder(o, 99.00m);
            this.PressHeldThen(() => Ui.InvokeAsync(this.C("btnMain1")), () => TestData.DeleteOrder(o));

            this.ExpectList();
            this.ExpectMessagesAnyOrder(Msg(Err, MsgNotFound), Msg(Err, MsgConflict));
            this.ExpectCustomer(c.K.Id);
            this.ExpectText("lblTotalCount", TotalText(1));
        }

        [Test]
        [Basis("DEC-ORD-100"), Basis("DEC-ORD-101"), Basis("EV-ORD-301"), Basis("ERR-BIZ"), Basis("ORD-T4")]
        public void RC4_出荷済のために編集の保存が止まったら詳細へエラー1行で戻り書き換えない()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            int rv = TestData.GetRowVersion(o);
            TestData.SetShippedDate(o, new DateTime(2197, 3, 10));
            Ui.InvokeAsync(this.C("btnMain1"));

            this.ExpectDetailShown();
            this.ExpectText("lblOrderId", Id(o));
            this.ExpectMessages(Msg(Err, MsgShipped));
            TestData.OrderRow r = TestData.GetOrder(o);
            Assert.That(r.ShipCity, Is.EqualTo("Chuo")); Assert.That(r.RowVersion, Is.EqualTo(rv));
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(1));
        }

        [Test]
        [Basis("DEC-ORD-102"), Basis("DEC-ORD-100"), Basis("DEC-ORD-101"), Basis("ERR-BIZ"), Basis("ERR-NOTFOUND")]
        public void RC5_出荷済で保存が止まり詳細へ戻したが消えていたら一覧へエラー1行()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OtherOrderOfK(c);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "Osaka");
            TestData.SetShippedDate(o, new DateTime(2197, 3, 10));
            this.PressHeldThen(() => Ui.InvokeAsync(this.C("btnMain1")), () => TestData.DeleteOrder(o));

            this.ExpectList();
            this.ExpectMessages(Msg(Err, MsgNotFound));
            this.ExpectCustomer(c.K.Id);
            this.ExpectText("lblTotalCount", TotalText(1));
        }

        // ---------------------------------------------------------------- XD：送信中の 2 回目の操作

        [Test]
        [Basis("規約：WindowsForms"), Basis("EV-ORD-308"), Basis("OD-T3")]
        public void XD1_保存_送信中の2回目は止めて要求を1回にする_サーバだけが分かる違反で留まる道()
        {
            Ctx c = this.NewCtx();
            Prod p = this.NewProd('D', 10.00m, 100);
            this.OpenNewScreen();
            this.PickCustomer(c.K);
            this.Choose("ddlEmployee", c.E.Name);
            this.FillLine(1, p, 1);
            TestData.SetDiscontinued(p.Id);

            this.DoubleUp(() => { }, () => { this.SaveStay(); },
                () => this.ButtonPress("btnMain1"), () => this.ButtonPress("btnMain1"),
                () => { this.ExpectMessages(Msg(Err, MsgDiscontinued)); });
            Assert.That(TestData.CountOrdersOfCustomer(c.K.Id), Is.EqualTo(0));
        }

        [Test]
        [Basis("規約：WindowsForms"), Basis("EV-ORD-302"), Basis("決定 3")]
        public void XD2_顧客選択_送信中の2回目の選択は捨て_表示は1回目の顧客のまま()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            List<string> items = Ui.ComboItems(this.C("ddlCustomer"));
            Assert.That(items.IndexOf(c.K.Name), Is.LessThan(items.Count - 1), "（前提）K の次に選択肢が在る");

            this.DoubleUp(() => { this.PickNoCall("ddlCustomer", ""); this.ExpectText("lblCustomerPhone", ""); }, () => this.PickCustomer(c.K),
                () => { AutomationElement e = this.C("ddlCustomer"); return () => { Task.Run(() => { try { Ui.ComboSelect(e, c.K.Name); } catch (Exception) { } }); }; },
                () => { IntPtr h = Ui.Hwnd(this.C("ddlCustomer")); return () => Ui.PostKey(h, 0x28); },
                () =>
                {
                    this.ExpectText("lblCustomerPhone", "03-1111-1111");
                    this.ExpectCombo("ddlCustomer", c.K.Name);
                    this.ExpectText("txtShipName", c.K.Name);
                }, () => this.PickCustomer(c.K2));
        }

        [Test]
        [Basis("規約：WindowsForms"), Basis("EV-ORD-306"), Basis("決定 3")]
        public void XD3_商品選択_送信中の2回目の選択は捨て_表示は1回目の商品のまま()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            List<string> items = Ui.ComboItems(this.C("ddlLineProduct1"));
            Assert.That(items.IndexOf(c.P1.Name), Is.LessThan(items.Count - 1), "（前提）P1 の次に選択肢が在る");

            this.DoubleUp(() => { this.PickNoCall("ddlLineProduct1", ""); this.ExpectText("lblLineStock1", ""); }, () => this.PickProduct(1, c.P1),
                () => { AutomationElement e = this.C("ddlLineProduct1"); return () => { Task.Run(() => { try { Ui.ComboSelect(e, c.P1.Name); } catch (Exception) { } }); }; },
                () => { IntPtr h = Ui.Hwnd(this.C("ddlLineProduct1")); return () => Ui.PostKey(h, 0x28); },
                () =>
                {
                    this.ExpectCombo("ddlLineProduct1", c.P1.Name);
                    this.ExpectNum("txtLineUnitPrice1", 10m);
                    this.ExpectText("lblLineStock1", "100");
                }, () => this.PickProduct(1, c.P2));
        }

        [Test]
        [Basis("規約：WindowsForms"), Basis("EV-ORD-202")]
        public void XD4_詳細の編集_送信中の2回目は止めて要求を1回にする_出荷済で詳細に留まる道()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenAndSearch(c.K.Id);
            this.OpenDetail(o);
            int round = 0;

            // 1 往復の前半（テスト仕様 XD-4）：2 回目からは UnshipOrder → 一覧へ戻る → K で検索 → EO の詳細を開く（btnEdit が活性）。最後に ShipOrder
            Action prepare = () =>
            {
                if (round++ > 0)
                {
                    TestData.UnshipOrder(o);
                    this.Back();
                    this.SelectCustomer(c.K.Id);
                    this.Search();
                    this.OpenDetail(o);
                    Assert.That(this.IsEnabled("btnEdit"), Is.True, "（前提）btnEdit が活性");
                }
                TestData.ShipOrder(o);
            };
            this.DoubleUp(prepare,
                () =>
                {
                    int n = this.Proxy.Completed;
                    Ui.Invoke(this.C("btnEdit"));
                    Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(15000, 100), "中継の完了件数が増えない（編集の押下）");
                    this.ExpectMessages(Msg(Err, MsgShippedFromDetail));
                },
                () => this.ButtonPress("btnEdit"), () => this.ButtonPress("btnEdit"),
                () => { this.ExpectMessages(Msg(Err, MsgShippedFromDetail)); this.ExpectText("lblOrderId", Id(o)); });
        }

        // ---------------------------------------------------------------- DDL：論理名の引き継ぎ

        [Test]
        [Basis("規約：WindowsForms"), Basis("32 回目の決定 7")]
        public void DDL2_ドロップダウン_一覧で選んだ論理名が登録画面_復帰後の一覧で保たれる()
        {
            Ctx c = this.NewCtx();
            this.data.NewOrdersSequence(c.K.Id, 1, Start2197, c.E.Id);
            this.OpenAndSearch(c.K.Id);
            this.Choose("ddlTransmission", "InProcess呼出（受注一覧）");
            this.ExpectCombo("ddlTransmission", "InProcess呼出（受注一覧）");
            int n = this.Proxy.Completed;
            this.OpenNew(call: false);
            System.Threading.Thread.Sleep(2000);

            this.ExpectCombo("ddlTransmission", "InProcess呼出（受注一覧）");
            Assert.That(Ui.ComboItems(this.C("ddlCustomer")), Does.Contain(c.K.Name), "InProcess でも読み込めた");
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "登録画面の読み込みが中継を通った");
            this.CancelPress();
            this.ExpectList();
            System.Threading.Thread.Sleep(2000);
            this.ExpectCombo("ddlTransmission", "InProcess呼出（受注一覧）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(n), "戻りの再検索が中継を通った");
        }
    }
}
