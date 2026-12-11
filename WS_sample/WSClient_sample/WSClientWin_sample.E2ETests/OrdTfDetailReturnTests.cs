using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>詳細から一覧への復帰と、一覧状態の復元の E2E（R）</summary>
    [TestFixture]
    public class OrdTfDetailReturnTests : OrdTfDetailTestBase
    {
        [Test]
        [Basis("EV-ORD-106"), Basis("EV-ORD-206"), Basis("EV-ORD-101"), Basis("F-2"), Basis("共通の処理（一覧状態の保持）"), Basis("共通仕様 4 節"), Basis("DEC-ORD-20")]
        public void R1_復帰_検索条件とページと並べ替えが復元される()
        {
            string k = this.NewCustomerK();
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            int e = this.data.NewEmployee(last, first);
            string last2 = TestData.NewLastName('F'), first2 = TestData.NewFirstName('F');
            int e2 = this.data.NewEmployee(last2, first2);
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197, employeeId: e);
            this.data.NewOrder(customerId: k, employeeId: e2, orderDate: new DateTime(2197, 1, 20));
            this.data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2197, 2, 10), shippedDate: new DateTime(2197, 2, 11));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.SelectEmployee(last, first);
            this.SetFrom("2197/01/06");
            this.SetTo("2197/02/14");
            this.SelectStatus("未出荷");
            this.Search();
            this.ExpectView(Pg(1, 2), 1, null, TotalText(40));
            this.ClickHeader("OrderDate");
            this.ExpectHead(20, ids[4]);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectHead(20, ids[24]);
            this.OpenDetail(ids[24]);

            this.Back();

            this.ExpectCustomer(k);
            this.Eventually(() => Ui.ComboSelected(this.C("ddlEmployee")), Is.EqualTo(last + " " + first), "ddlEmployee");
            this.Eventually(() => this.T("txtOrderDateFrom"), Is.EqualTo("2197/01/06"), "txtOrderDateFrom");
            this.Eventually(() => this.T("txtOrderDateTo"), Is.EqualTo("2197/02/14"), "txtOrderDateTo");
            this.Eventually(() => Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("未出荷"), "ddlShippedStatus");
            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectRows(Enumerable.Range(24, 20).Select(i => ids[i]));
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("EV-ORD-101")]
        public void R2_復帰_詳細から戻ると再検索される()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 25, Start2197);
            this.OpenAndSearch(k);
            this.NextPage();
            this.ExpectView(Pg(2, 2), 2, null, TotalText(25));
            this.ExpectHead(5, ids[4]);
            this.OpenDetail(ids[4]);
            TestData.DeleteOrder(ids[0]);

            this.Back();

            this.ExpectView(Pg(2, 2), 2, null, TotalText(24));
            this.ExpectRows(new[] { ids[4], ids[3], ids[2], ids[1] });
        }

        [Test]
        [Basis("EV-ORD-106"), Basis("EV-ORD-102"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19")]
        public void R3_復帰_入力欄だけ変えて詳細へ行っても最後に検索した条件で復元される()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 1, 5));
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.SelectCustomer(l);   // 検索しない
            this.OpenDetail(ids[2]);

            this.Back();

            this.ExpectCustomer(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.ExpectView(Pg(1, 1), 1, null, TotalText(3));
        }

        [Test]
        [Basis("DEC-ORD-03"), Basis("DEC-ORD-19"), Basis("EV-ORD-102"), Basis("EV-ORD-206"), Basis("EV-ORD-101"), Basis("DEC-CMN-05")]
        public void R4_復帰_検証エラーの直後に詳細へ行っても直前に実行した検索の条件で復元される()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 1, 5));
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.SelectCustomer(l);
            this.Violate("形式");   // 開始に abc を入れて検索（サーバを呼ばない。lblOrderDateFromError に文言）
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.OpenDetail(ids[2]);

            this.Back();

            this.ExpectCustomer(k);
            this.Eventually(() => this.T("txtOrderDateFrom"), Is.EqualTo(""), "txtOrderDateFrom（abc を保持していない）");
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.ExpectView(Pg(1, 1), 1, null, TotalText(3));
            this.ExpectFieldErrors("", "");
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-104"), Basis("DEC-CMN-08"), Basis("EV-ORD-206"), Basis("F-2"), Basis("共通仕様 4 節")]
        public void R5_復帰_ページ番号の入力で移ったページが復元される()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenAndSearch(k);
            this.EnterPageNo("3");
            this.ExpectView(Pg(3, 3), 3, null, TotalText(45));
            this.ExpectHead(5, ids[4]);
            this.OpenDetail(ids[4]);

            this.Back();

            this.ExpectCustomer(k);
            this.ExpectView(Pg(3, 3), 3, null, TotalText(45));
            this.ExpectRows(new[] { ids[4], ids[3], ids[2], ids[1], ids[0] });
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-206"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-ORD-02")]
        public void R6_復帰_ページが無くなっていたら最終ページ()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 41, Start2197);
            this.OpenAndSearch(k);
            this.LastPage();
            this.ExpectView(Pg(3, 3), 3, null, TotalText(41));
            this.ExpectHead(1, ids[0]);
            this.OpenDetail(ids[0]);
            TestData.DeleteOrder(ids[0]);

            this.Back();

            this.ExpectView(Pg(2, 2), 2, null, TotalText(40));
            this.ExpectHead(20, ids[20]);
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-102"), Basis("EV-ORD-206"), Basis("DEC-ORD-04"), Basis("F-2")]
        public void R7_復帰_別の条件で検索し直した後に行くと新しい条件で復元される()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            List<int> ids = this.data.NewOrdersSequence(k, 3, Start2197);
            int lo = this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 1, 5));
            this.OpenAndSearch(k);
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.OpenDetail(ids[0]);
            this.Back();
            this.ExpectRows(new[] { ids[2], ids[1], ids[0] });
            this.SelectCustomer(l);
            this.Search();
            this.ExpectRows(new[] { lo });
            this.OpenDetail(lo);

            this.Back();

            this.ExpectCustomer(l);
            this.ExpectRows(new[] { lo });
            this.ExpectView(Pg(1, 1), 1, null, TotalText(1));
        }
    }
}
