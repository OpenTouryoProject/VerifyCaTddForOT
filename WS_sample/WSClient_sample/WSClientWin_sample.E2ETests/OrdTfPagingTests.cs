using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注一覧の E2E：ページ番号の入力（P。DEC-CMN-08・13・15）</summary>
    [TestFixture]
    public class OrdTfPagingTests : OrdTfTestBase
    {
        /// <summary>顧客 K に受注 45 件を入れ、受注一覧を開いて K で検索する（1 / 3 ページ）</summary>
        private List<int> Prepare45(out string k)
        {
            k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
            return ids;
        }

        [Test]
        [Basis("DEC-CMN-08")]
        public void P1_ページ番号_今のページ番号を出し先頭_前_番号_次_末尾の順に並ぶ()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            Assert.That(this.PageNo(), Is.EqualTo("1"), "最初の表示の txtPageNo");
            this.SelectCustomer(k);
            this.Search();
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", null);

            string[] order = { "btnPageFirst", "btnPagePrev", "txtPageNo", "btnPageNext", "btnPageLast" };
            List<System.Drawing.Rectangle> r = order.Select(id => this.C(id).BoundingRectangle).ToList();
            for (int i = 1; i < r.Count; i++)
                Assert.That(r[i].Left, Is.GreaterThan(r[i - 1].Left), order[i] + " が " + order[i - 1] + " の右にある");
            for (int i = 1; i < r.Count; i++)
                Assert.That(Math.Abs(r[i].Top - r[0].Top), Is.LessThanOrEqualTo(10), order[i] + " の上下の位置");
            Assert.That(this.PageNo(), Is.EqualTo("2"));
            Assert.That(this.T("lblPageInfo"), Is.EqualTo(PageInfoText(2, 3)));
        }

        [Test]
        [Basis("DEC-CMN-08"), Basis("EV-ORD-104")]
        [TestCase("3")]
        [TestCase("2")]
        public void P2_ページ番号_入力してEnterでそのページへ移る(string value)
        {
            string k;
            List<int> ids = this.Prepare45(out k);

            this.EnterPageNo(value);

            if (value == "3")
            {
                this.ExpectView(PageInfoText(3, 3), 3, null, TotalText(45));
                this.ExpectHead(5, ids[4]);
            }
            else
            {
                this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
                this.ExpectHead(20, ids[24]);
            }
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-06")]
        [TestCase("99", true)]
        [TestCase("0", false)]
        [TestCase("-5", false)]
        [TestCase("99999999999", true)]
        [TestCase("-99999999999", false)]
        [TestCase("99999999999999999999", true)]
        [TestCase("-99999999999999999999", false)]
        public void P3_ページ番号_範囲外は先頭か最終ページに詰める(string value, bool toLast)
        {
            string k;
            List<int> ids = this.Prepare45(out k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));

            this.EnterPageNo(value);

            if (toLast)
            {
                this.ExpectView(PageInfoText(3, 3), 3, null, TotalText(45));
                this.ExpectHead(5, ids[4]);
            }
            else
            {
                this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
                this.ExpectHead(20, ids[44]);
            }
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("DEC-CMN-08"), Basis("EV-ORD-104")]
        [TestCase("abc")]
        [TestCase("1.5")]
        [TestCase("")]
        public void P4_ページ番号_整数でない値は移らず今のページ番号に戻る(string value)
        {
            string k;
            List<int> ids = this.Prepare45(out k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));

            int received = this.Proxy.Received, completed = this.Proxy.Completed;
            this.EnterPageNo(value, false);

            this.Eventually(() => this.PageNo(), Is.EqualTo("2"), "txtPageNo（今のページ番号に戻る）");
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, ids[24]);
            Assert.That(this.Messages(), Is.Empty, "Messages()");
            // 移らないときは、サーバを呼び直さない（DEC-CMN-08・EV-ORD-104 手順 1）。呼び出しが後から送られるのを見落とさないよう、固定で 1 回だけ 2 秒待つ（W-3 と同じ形）
            System.Threading.Thread.Sleep(2000);
            Assert.That(this.Proxy.Received, Is.EqualTo(received), "受信件数（移らないときは呼ばない）");
            Assert.That(this.Proxy.Completed, Is.EqualTo(completed), "完了件数（移らないときは呼ばない）");
        }

        [Test]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-04"), Basis("EV-ORD-105")]
        public void P5_ページ番号_入力欄だけ変えても最後に検索した条件と並びで移る()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            List<int> ids = this.NewRequiredData(k);
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            List<int> d = RequiredDesc(ids);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.ClickHeader("RequiredDate");
            this.ExpectHead(20, d[44]);
            this.ClickHeader("RequiredDate");
            this.ExpectRows(d.Take(20));
            this.SelectCustomer(l);

            this.EnterPageNo("2");

            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectRows(d.Skip(20).Take(20));
            Assert.That(this.Rows().Select(r => r[1]).Distinct().ToList(), Is.EqualTo(new List<string> { this.data.CustomerNames[k] }), "一覧の顧客名（K だけ）");
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[l]));
        }

        [Test]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-03"), Basis("EV-ORD-104"), Basis("EV-ORD-102"), Basis("DEC-CMN-05"), Basis("決定 3")]
        [TestCase("前後関係の違反")]
        [TestCase("形式の違反")]
        public void P6_ページ番号_検証エラーの後も直前の検索条件で移る(string kind)
        {
            string k;
            List<int> ids = this.Prepare45(out k);

            this.Violate(kind == "前後関係の違反" ? "前後関係" : "形式");

            this.ExpectHead(20, ids[44]);
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.EnterPageNo("2");
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, ids[24]);
        }

        [Test]
        [Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("EV-ORD-104"), Basis("DEC-ORD-02")]
        public void P7_ページ番号_移動先が無くなっていたら最終ページ()
        {
            string k;
            List<int> ids = this.Prepare45(out k);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            this.data.DeleteOrders(ids.GetRange(0, 30));

            this.EnterPageNo("3");

            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(15));
            this.ExpectRows(Enumerable.Reverse(ids.Skip(30)).ToList());
        }

        [Test]
        [Basis("DEC-CMN-13"), Basis("SC-ORD-01-B05")]
        [TestCase("0件")]
        [TestCase("1ページ")]
        public void P8_ページ番号_ページが1つ以下でも入力欄は活性(string kind)
        {
            string k = this.NewCustomerK();
            if (kind == "1ページ") this.data.NewOrdersSequence(k, 2, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);

            this.Search();

            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(kind == "0件" ? 0 : 2));
            Assert.That(this.IsEnabled("txtPageNo"), Is.True, "txtPageNo の活性");
        }

        [Test]
        [Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("DEC-ORD-02"), Basis("DEC-ORD-17"), Basis("決定 1")]
        public void P9_ページ番号_0件でEnterしても該当なしの知らせを出す()
        {
            string k = this.NewCustomerK();
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));

            this.EnterPageNo("5", false);

            this.Eventually(() => this.PageNo(), Is.EqualTo("1"), "txtPageNo（1 ページ目に詰める）");
            this.ExpectMessages(Msg(Info, MsgNone));
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(0));
            Assert.That(this.Rows().Count, Is.EqualTo(0));
        }

        [Test]
        [Basis("DEC-CMN-13"), Basis("DEC-CMN-08")]
        [TestCase("99")]
        [TestCase("0")]
        public void P10_ページ番号_1ページで範囲外を入れても1ページ目のまま(string value)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 2, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(2));

            this.EnterPageNo(value, false);

            this.Eventually(() => this.PageNo(), Is.EqualTo("1"), "txtPageNo（入れた値から変わる）");
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(2));
            this.ExpectRows(new[] { ids[1], ids[0] });
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("DEC-CMN-15"), Basis("DEC-CMN-08"), Basis("DEC-CMN-13"), Basis("DEC-ORD-17"), Basis("DEC-ORD-02"), Basis("決定 1")]
        [TestCase("abc")]
        [TestCase("")]
        public void P11_ページ番号_0件で空と整数でない値を入れてもEnter後に該当なしの知らせが残る(string value)
        {
            string k = this.NewCustomerK();
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectMessages(Msg(Info, MsgNone));
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(0));

            this.EnterPageNo(value, false);

            this.Eventually(() => this.PageNo(), Is.EqualTo("1"), "txtPageNo（abc や空から戻る）");
            this.ExpectMessages(Msg(Info, MsgNone));
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(0));
        }
    }
}
