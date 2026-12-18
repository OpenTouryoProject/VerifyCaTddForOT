using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// B層を呼ぶ標準のイベントを隠しボタン経由に直す回の E2E（ケース 5。テスト仕様 OrdTfHiddenBtnCase5 の 5 章：HB 系）。
    /// 直したこと自体（B層の呼び出しが、フレームワークの結線を通って ACCESS ログに残る・UOC の中で行われる）を、ACCESS ログで確かめる。
    /// 隠しボタンの名前は契約にしない（接頭辞 btn だけ。見えるボタンの名前を除いて数える。テスト仕様 1.3）。
    /// </summary>
    [TestFixture]
    public class OrdTfHiddenBtnTests : OrdTfEditTestBase
    {
        private const string ScrList = "OrdTfList", ScrEdit = "OrdTfEdit", ScrDetail = "OrdTfDetail";

        // ---------------------------------------------------------------- HB1〜HB5：成功の道

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-105")]
        public void HB1_見出しの押下のB層の呼び出しがアクセスログに残る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            AccessMark mark = this.AccessLogMark();

            this.ClickHeader("OrderDate");

            this.ExpectRows(new[] { ids[0], ids[1], ids[2] });
            this.ExpectHiddenButtonRows(mark, "OrdTfList");
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-106")]
        public void HB2_受注IDの押下のB層の呼び出しがアクセスログに残る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            AccessMark mark = this.AccessLogMark();

            this.OpenDetail(ids[1]);

            this.ExpectHiddenButtonRows(mark, "OrdTfList");   // 呼び出しは一覧の画面の中
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-104"), Basis("DEC-CMN-08")]
        public void HB3_ページ番号のEnterのB層の呼び出しがアクセスログに残る()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            AccessMark mark = this.AccessLogMark();

            this.EnterPageNo("2");

            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHiddenButtonRows(mark, "OrdTfList");
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-302")]
        public void HB4_顧客の選択のB層の呼び出しがアクセスログに残る()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            AccessMark mark = this.AccessLogMark();

            this.PickCustomer(c.K);

            this.ExpectHiddenButtonRows(mark, "OrdTfEdit");
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-306")]
        public void HB5_商品の選択のB層の呼び出しがアクセスログに残る()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            AccessMark mark = this.AccessLogMark();

            this.PickProduct(1, c.P1);

            this.ExpectHiddenButtonRows(mark, "OrdTfEdit");
        }

        // ---------------------------------------------------------------- HB10・HB11：削除・キャンセルの B層の呼び出しが UOC の中で行われる（D-1 は案 2）

        /// <summary>確認ダイアログを待ち、本文を確かめて「はい」を押す（押す返事を待たない：押した後に B層が同期で呼ばれ、UIA が待たされることがある）</summary>
        private void ConfirmYesAsync(string text)
        {
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(text), "確認ダイアログの本文");
            Task.Run(() => { try { ClientApp.PressDialogButton(dlg, "6"); } catch (Exception) { } });
        }

        [Test]
        [Basis("規約：WindowsForms 37 回目の決定 1"), Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-203")]
        public void HB10_削除のB層の呼び出しがUOCの中で行われる()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 1, Start2197);
            this.OpenAndSearch(k);
            this.OpenDetail(ids[0]);
            AccessMark mark = this.AccessLogMark();
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            try
            {
                Ui.InvokeAsync(this.C("btnMain1"));
                this.ConfirmYesAsync(ConfirmText(ids[0]));
                Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が削除の要求を処理し終えない（Responded が増えない）");
                Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない（完了件数が先に増えた）");

                Assert.That(this.AccessLines(mark, ScrDetail, "<-----", c => c == "btnMain1").Count, Is.EqualTo(0),
                    "応答が止まっている間に、削除の終了の行（<-----,OrdTfDetail,btnMain1）がもう出ている（B層の呼び出しが UOC の戻りの後）");
            }
            finally { this.Proxy.HoldMs = 0; }

            Assert.That(() => this.AccessLines(mark, ScrDetail, "<-----", c => c == "btnMain1").Count(e => e.Numeric), Is.GreaterThanOrEqualTo(1).After(15000, 100),
                "応答の後に、削除の終了の行が出ない");
            this.ExpectListShown();
            Assert.That(TestData.CountOrders(ids[0]), Is.EqualTo(0), "削除された");
        }

        [Test]
        [Basis("規約：WindowsForms 37 回目の決定 1"), Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-309")]
        public void HB11_キャンセルの編集の道のB層の呼び出しがUOCの中で行われる()
        {
            Ctx c = this.NewCtx();
            int o = this.NewEO(c);
            this.Detail(o, c.P1, 10.00m, 1, 0f);
            this.OpenEditOf(c, o);
            this.Type("txtShipCity", "X");
            AccessMark mark = this.AccessLogMark();
            int responded = this.Proxy.Responded, completed = this.Proxy.Completed;
            this.Proxy.HoldMs = 3500;
            try
            {
                this.CancelPress();
                this.ConfirmYesAsync(MsgCancel);
                Assert.That(() => this.Proxy.Responded, Is.EqualTo(responded + 1).After(10000, 100), "B層が詳細の読み直しを処理し終えない（Responded が増えない）");
                Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "（前提）応答が止まっていない（完了件数が先に増えた）");

                Assert.That(this.AccessLines(mark, ScrEdit, "<-----", x => x == "btnCancel").Count, Is.EqualTo(0),
                    "応答が止まっている間に、キャンセルの終了の行（<-----,OrdTfEdit,btnCancel）がもう出ている（B層の呼び出しが UOC の戻りの後）");
            }
            finally { this.Proxy.HoldMs = 0; }

            Assert.That(() => this.AccessLines(mark, ScrEdit, "<-----", x => x == "btnCancel").Count(e => e.Numeric), Is.GreaterThanOrEqualTo(1).After(15000, 100),
                "応答の後に、キャンセルの終了の行が出ない");
            this.ExpectDetailShown();
        }

        // ---------------------------------------------------------------- HB8・HB9・HB12：失敗の道（失敗の注入。ダイアログ・クライアントの動きは期待にしない：DEC-CMN-07）

        /// <summary>出たダイアログ（ThreadException の MessageBox）を、手順として閉じる。出なくても失敗にしない（期待にしない）</summary>
        private void CloseErrorDialogIfAny()
        {
            AutomationElement dlg = null;
            FlaUI.Core.Tools.Retry.WhileFalse(() => (dlg = this.App.FindDialog()) != null, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            if (dlg != null)
            {
                // ダイアログの出方・文言・ボタンは期待にしない（DEC-CMN-07）。手順として、閉じるだけ（Close 以外の最初のボタンを押す。Assert は使わない）
                try
                {
                    List<AutomationElement> bs = dlg.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Where(b => (b.Properties.AutomationId.ValueOrDefault ?? "") != "Close").ToList();
                    TestContext.Progress.WriteLine("（測り）失敗の後のダイアログ：ボタン = " + string.Join(",", bs.Select(b => b.Properties.AutomationId.ValueOrDefault ?? "")) + "／本文の長さ = " + (ClientApp.DialogText(dlg) ?? "").Length);
                    if (bs.Count > 0) bs[0].Patterns.Invoke.Pattern.Invoke();
                }
                catch (Exception) { }
                FlaUI.Core.Tools.Retry.WhileFalse(() => this.App.FindDialog() == null, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            }
        }

        private void ExpectErrorRow(AccessMark mark, string screen, Func<string, bool> ctl)
        {
            Assert.That(() => this.AccessLines(mark, screen, "<-----", ctl).Count(e => e.IsError), Is.GreaterThanOrEqualTo(1).After(10000, 100),
                "ACCESS ログに [ERROR] の終了の行（<-----," + screen + ",btn…）が出ない（例外が UOC_ABEND を通っていない）");
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 7")]
        public void HB8_B層の呼び出しの失敗がUOC_ABENDを通る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            Action press = this.HeaderPress("OrderDate");
            AccessMark mark = this.AccessLogMark();
            int n = this.Proxy.Completed;

            this.Proxy.FailNext = 1;
            press();
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "失敗の要求が中継に届かない");
            this.CloseErrorDialogIfAny();

            this.ExpectErrorRow(mark, ScrList, IsHiddenButton);
        }

        [Test]
        [Basis("規約：WindowsForms 36 回目の決定 4"), Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-306")]
        public void HB9_商品の選択が失敗しても表の操作が戻る()
        {
            Ctx c = this.NewCtx();
            this.OpenNewScreen();
            AccessMark mark = this.AccessLogMark();
            int n = this.Proxy.Completed;

            this.Proxy.FailNext = 1;
            this.Choose("ddlLineProduct1", c.P1.Name);
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "失敗の要求が中継に届かない");
            this.CloseErrorDialogIfAny();

            this.Eventually(() => Ui.Enabled(this.C("btnAddLine")) == true, Is.True, "btnAddLine（失敗の後に活性に戻る）");
            this.PickProduct(1, c.P2);   // 失敗の後に、古い行・商品の識別を残さない：P2 の単価・在庫になる（PickProduct が確かめる）
            this.ExpectErrorRow(mark, ScrEdit, IsHiddenButton);
        }

        [Test]
        [Basis("規約：WindowsForms 37 回目の決定 1"), Basis("規約：WindowsForms 36 回目の決定 7"), Basis("EV-ORD-203")]
        public void HB12_削除の失敗がUOCの中でUOC_ABENDを通る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 1, Start2197);
            this.OpenAndSearch(k);
            this.OpenDetail(ids[0]);
            AccessMark mark = this.AccessLogMark();
            int n = this.Proxy.Completed;

            Ui.InvokeAsync(this.C("btnMain1"));
            AutomationElement dlg = this.App.WaitDialog();
            Assert.That(ClientApp.DialogText(dlg), Is.EqualTo(ConfirmText(ids[0])), "確認ダイアログの本文");
            this.Proxy.FailNext = 1;
            Task.Run(() => { try { ClientApp.PressDialogButton(dlg, "6"); } catch (Exception) { } });
            Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "失敗の要求が中継に届かない");
            this.CloseErrorDialogIfAny();

            this.ExpectErrorRow(mark, ScrDetail, c => c == "btnMain1");
        }
    }
}
