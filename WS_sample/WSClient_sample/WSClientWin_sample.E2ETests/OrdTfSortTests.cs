using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注一覧の E2E：並べ替え（W。EV-ORD-105。見出しの選択はサーバの検索）</summary>
    [TestFixture]
    public class OrdTfSortTests : OrdTfTestBase
    {
        private static readonly DateTime D0310 = new DateTime(2197, 3, 10), D0320 = new DateTime(2197, 3, 20), D0305 = new DateTime(2197, 3, 5);

        /// <summary>
        /// 「列ごとのデータ」（テスト仕様 4.6）。受注 3 件 o1・o2・o3 を、並べ替える列の値を 中・高・低にして入れる。
        /// 戻りは (o1, o2, o3)。検索の絞り込みは、列によって K か担当者 E（CustomerName）
        /// </summary>
        private List<int> NewColumnData(string key, out Action filter)
        {
            string k = this.NewCustomerK();
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            int e = this.data.NewEmployee(last, first);
            DateTime baseDate = new DateTime(2197, 3, 1);
            List<int> o = new List<int>();
            filter = () => this.SelectCustomer(k);
            switch (key)
            {
                case "OrderID":
                    for (int i = 0; i < 3; i++) o.Add(this.data.NewOrder(customerId: k, employeeId: e, orderDate: baseDate));
                    break;
                case "CustomerName":
                    {
                        char[] marks = { 'M', 'X', 'C' };
                        foreach (char m in marks) o.Add(this.data.NewOrder(customerId: this.data.NewCustomer(m), employeeId: e, orderDate: baseDate));
                        filter = () => this.SelectEmployee(last, first);
                    }
                    break;
                case "EmployeeName":
                    foreach (char m in new[] { 'M', 'X', 'C' })
                        o.Add(this.data.NewOrder(customerId: k, employeeId: this.data.NewEmployee(TestData.NewLastName(m), TestData.NewFirstName(m)), orderDate: baseDate));
                    break;
                case "OrderDate":
                    foreach (DateTime d in new[] { D0310, D0320, D0305 }) o.Add(this.data.NewOrder(customerId: k, employeeId: e, orderDate: d));
                    break;
                case "RequiredDate":
                    foreach (DateTime d in new[] { D0310, D0320, D0305 }) o.Add(this.data.NewOrder(customerId: k, employeeId: e, orderDate: baseDate, requiredDate: d));
                    break;
                case "ShippedDate":
                    foreach (DateTime d in new[] { D0310, D0320, D0305 }) o.Add(this.data.NewOrder(customerId: k, employeeId: e, orderDate: baseDate, shippedDate: d));
                    break;
                case "ShipperName":
                    foreach (char m in new[] { 'M', 'X', 'C' })
                        o.Add(this.data.NewOrder(customerId: k, employeeId: e, orderDate: baseDate, shipVia: this.data.NewShipper(mark: m)));
                    break;
                default: throw new ArgumentException(key);
            }
            return o;
        }

        [Test]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06"), Basis("DEC-ORD-15")]
        [TestCase("OrderID")]
        [TestCase("CustomerName")]
        [TestCase("EmployeeName")]
        [TestCase("OrderDate")]
        [TestCase("RequiredDate")]
        [TestCase("ShippedDate")]
        [TestCase("ShipperName")]
        public void W1_並べ替え_見出しを選ぶと昇順_もう一度で降順_もう一度で昇順(string key)
        {
            Action filter;
            List<int> o = this.NewColumnData(key, out filter);
            this.OpenOrdTf();
            filter();
            this.Search();
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(3));

            List<int> asc = key == "OrderID" ? new List<int> { o[0], o[1], o[2] } : new List<int> { o[2], o[0], o[1] };
            List<int> desc = Enumerable.Reverse(asc).ToList();
            if (key != "OrderID") desc = new List<int> { o[1], o[0], o[2] };

            this.ClickHeader(key);
            this.ExpectRows(asc);
            this.ExpectState3();
            this.ClickHeader(key);
            this.ExpectRows(desc);
            this.ExpectState3();
            this.ClickHeader(key);
            this.ExpectRows(asc);
            this.ExpectState3();
        }

        private void ExpectState3()
        {
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(3));
            this.ExpectMessages();
        }

        [Test]
        [Basis("EV-ORD-105")]
        [TestCase("受注日を1回", 1)]
        [TestCase("受注日を2回", 2)]
        public void W2_並べ替え_別の列を選ぶと昇順から始まる(string name, int times)
        {
            string k = this.NewCustomerK();
            int o1 = this.data.NewOrder(customerId: k, orderDate: D0310, requiredDate: new DateTime(2197, 4, 5));
            int o2 = this.data.NewOrder(customerId: k, orderDate: D0320, requiredDate: new DateTime(2197, 4, 10));
            int o3 = this.data.NewOrder(customerId: k, orderDate: D0305, requiredDate: new DateTime(2197, 4, 20));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectRows(new[] { o2, o1, o3 });

            this.ClickHeader("OrderDate");
            this.ExpectRows(new[] { o3, o1, o2 });
            if (times == 2)
            {
                this.ClickHeader("OrderDate");
                this.ExpectRows(new[] { o2, o1, o3 });
            }
            this.ClickHeader("RequiredDate");

            this.ExpectRows(new[] { o1, o2, o3 });
        }

        [Test]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        [TestCase("TotalAmount")]
        [TestCase("Status")]
        [TestCase("Ship")]
        public void W3_並べ替え_不可の列の見出しは処理しない(string key)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.NewRequiredData(k);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            int n0 = this.Proxy.Received;
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            Assert.That(this.Proxy.Received, Is.EqualTo(n0 + 1), "次へで中継の受信件数が 1 増える（数える仕掛けが働いている）");
            string firstBefore = this.OrderIds()[0];
            int received = this.Proxy.Received;

            this.ClickHeader(key, false);
            System.Threading.Thread.Sleep(2000);   // 「何も起きない」は終わりの印が無いので、固定で 1 回だけ待つ（テスト仕様 1.5）

            Assert.That(this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 3)));
            Assert.That(this.Rows().Count, Is.EqualTo(20));
            Assert.That(this.OrderIds()[0], Is.EqualTo(firstBefore), "先頭行");
            Assert.That(this.T("lblTotalCount"), Is.EqualTo(TotalText(45)));
            Assert.That(this.Proxy.Received, Is.EqualTo(received), "中継の受信件数（何も送られない）");
            this.App.AssertNoDialog();
        }

        [Test]
        [Basis("EV-ORD-105")]
        public void W4_並べ替え_ページは1に戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));

            this.ClickHeader("OrderDate");

            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
            this.ExpectHead(20, ids[0]);
            Assert.That(this.OrderIds()[19], Is.EqualTo(Id(ids[19])), "20 行目");
        }

        [Test]
        [Basis("EV-ORD-105"), Basis("DEC-ORD-04")]
        public void W5_並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            int o1 = this.data.NewOrder(customerId: k, orderDate: D0310);
            int o2 = this.data.NewOrder(customerId: k, orderDate: D0320);
            int o3 = this.data.NewOrder(customerId: k, orderDate: D0305);
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectRows(new[] { o2, o1, o3 });
            this.SelectCustomer(l);

            this.ClickHeader("OrderDate");

            this.ExpectRows(new[] { o3, o1, o2 });
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(3));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[l]));
        }

        /// <summary>W-6〜W-8 の準備：並べ替えを付けて検索した後の（並びの全体, 先頭の受注 ID, ページ p の行の並び）</summary>
        private sealed class SortedData
        {
            public List<int> Order;   // 並べ替えた後の 45 件の並び
            public Action Sort;       // 並べ替えの操作（検索の後に行う）
        }

        private SortedData NewSorted(string kind, string k)
        {
            SortedData s = new SortedData();
            if (kind == "受注日の昇順")
            {
                List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
                s.Order = ids;
                s.Sort = () => { this.ClickHeader("OrderDate"); this.ExpectHead(20, ids[0]); };
            }
            else
            {
                List<int> ids = this.NewRequiredData(k);
                List<int> d = RequiredDesc(ids);
                s.Order = d;
                s.Sort = () =>
                {
                    this.ClickHeader("RequiredDate"); this.ExpectHead(20, d[44]);
                    this.ClickHeader("RequiredDate"); this.ExpectRows(d.Take(20));
                };
            }
            return s;
        }

        [Test]
        [Basis("EV-ORD-102"), Basis("EV-ORD-105")]
        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        public void W6_並べ替え_検索しても並べ替えは維持される(string kind)
        {
            string k = this.NewCustomerK();
            SortedData s = this.NewSorted(kind, k);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            s.Sort();
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));

            this.Search();

            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
            this.ExpectRows(s.Order.Take(20));
        }

        [Test]
        [Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        public void W7_並べ替え_ページ切替でも維持される(string kind)
        {
            string k = this.NewCustomerK();
            SortedData s = this.NewSorted(kind, k);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            s.Sort();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.ExpectRows(s.Order.Take(20));

            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectRows(s.Order.Skip(20).Take(20));
            this.LastPage();
            this.ExpectView(PageInfoText(3, 3), 3, null, TotalText(45));
            this.ExpectRows(s.Order.Skip(40).Take(5));
            this.FirstPage();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.ExpectRows(s.Order.Take(20));
        }

        [Test]
        [Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-ORD-03"), Basis("DEC-CMN-05"), Basis("決定 1"), Basis("決定 3")]
        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        [TestCase("要求納期の降順_形式の違反")]
        public void W8_並べ替え_検証エラーの後も並べ替えを維持する(string kind)
        {
            string k = this.NewCustomerK();
            SortedData s = this.NewSorted(kind.StartsWith("受注日") ? "受注日の昇順" : "要求納期の降順", k);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            s.Sort();

            this.Violate(kind.EndsWith("形式の違反") ? "形式" : "前後関係");

            this.ExpectRows(s.Order.Take(20));
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            if (kind.EndsWith("形式の違反"))
            {
                this.ExpectMessages();
                this.ExpectFieldErrors(MsgFormat, "");
            }
            else
            {
                this.ExpectMessages(Msg(Err, MsgRelation));
            }
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, s.Order[20]);
        }
    }
}
