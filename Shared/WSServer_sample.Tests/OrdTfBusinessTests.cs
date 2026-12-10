using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touryo.Infrastructure.Business.Util;
using Touryo.Infrastructure.Public.Db;

using WSIFType_sample;
using WSServer_sample.Business;

namespace WSServer_sample.Tests
{
    /// <summary>
    /// 受注一覧 OrdTf の B層（OrdTfBusiness）のルート メソッドの単体テスト。
    /// 仕様：docs/spec/test3-testfirst-OrdTf-mvc-tests.md の 3 章。
    /// </summary>
    public class OrdTfBusinessTests
    {
        private const string MsgFormat = "受注日は yyyy/MM/dd の形式で指定してください。";
        private const string MsgRelation = "受注日の開始は終了以前を指定してください。";

        private TestData data;

        [SetUp]
        public void SetUp()
        {
            data = new TestData();
        }

        [TearDown]
        public void TearDown()
        {
            // 失敗したテストの後でも消える。親子は子から消す（TestData.CleanUp）
            data.CleanUp();
        }

        // ================================================================ 呼び出し

        /// <summary>DoBusinessLogic の境界で呼ぶ（UOC_ は直接呼ばない）</summary>
        private static OrdTfReturnValue Call(string method, Action<OrdTfParameterValue> fill)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(
                "OrdTf", "-", method, "SQL", new MyUserInfo("test", "127.0.0.1"));
            fill(pv);
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, DbEnum.IsolationLevelEnum.ReadCommitted);
        }

        /// <summary>
        /// 要素が text に順に含まれることを確かめ（含まれなければテストを失敗にする）、隣り合う要素の間の文字列（区切り）の長さの最大を返す。
        /// 区切りなしの作りでは 0 を返す。区切りの文字は定めない（DEC-ORD-18・45・65。テスト仕様 OrdTfEditFollowup 5.2・決定 1）。
        /// </summary>
        private static int MaxGap(string text, params string[] elems)
        {
            Assert.That(text, Is.Not.Null, "住所の文字列が返る");
            int pos = 0;
            int max = 0;
            for (int i = 0; i < elems.Length; i++)
            {
                int at = text.IndexOf(elems[i], pos, StringComparison.Ordinal);
                if (at < 0) Assert.Fail("要素「" + elems[i] + "」が順に含まれない：[" + text + "]");
                if (i > 0) max = Math.Max(max, at - pos);
                pos = at + elems[i].Length;
            }
            return max;
        }

        private static OrdTfReturnValue Init()
        {
            return Call("OrdTfInit", pv => { });
        }

        private static OrdTfReturnValue Search(Action<OrdTfParameterValue> fill)
        {
            return Call("OrdTfSearch", pv => { pv.PageNo = 1; fill(pv); });
        }

        private static OrdTfReturnValue SearchCustomer(string customerId)
        {
            return Search(pv => pv.CustomerID = customerId);
        }

        private static List<int> Ids(OrdTfReturnValue rv)
        {
            return rv.Rows.Select(r => r.OrderID).ToList();
        }

        private static DateTime D(int y, int m, int d, int h = 0, int mi = 0)
        {
            return new DateTime(y, m, d, h, mi, 0);
        }

        // ================================================================ 3.1 選択肢の構築

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I01")]
        public void OrdTfInit_顧客の先頭は空白の選択肢()
        {
            data.NewCustomer('A');
            data.NewCustomer('B');

            OrdTfReturnValue rv = Init();

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.CustomerOptions.Count, Is.GreaterThan(0));
            Assert.That(rv.CustomerOptions[0].Value, Is.EqualTo(""));
            Assert.That(rv.CustomerOptions[0].Text, Is.EqualTo(""));
            Assert.That(rv.CustomerOptions.Count(o => o.Value == ""), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I01")]
        public void OrdTfInit_顧客の値と表示と並び()
        {
            // CustomerID の昇順と CompanyName の昇順が逆：K1 は ID が小さく会社名が大きい
            string idSmall, idLarge;
            while (true)
            {
                string a = TestData.NewCustomerId();
                string b = TestData.NewCustomerId();
                if (a == b) continue;
                idSmall = string.CompareOrdinal(a, b) < 0 ? a : b;
                idLarge = idSmall == a ? b : a;
                break;
            }
            string k1 = data.NewCustomer('Z', idSmall);
            string k2 = data.NewCustomer('A', idLarge);

            OrdTfReturnValue rv = Init();

            List<OrdTfOption> opts = rv.CustomerOptions;
            int i1 = opts.FindIndex(o => o.Value == k1);
            int i2 = opts.FindIndex(o => o.Value == k2);
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "K1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "K2 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(data.CustomerNames[k1]));
            Assert.That(opts[i2].Text, Is.EqualTo(data.CustomerNames[k2]));
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（K2 が K1 より前）");
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I02")]
        public void OrdTfInit_担当者の先頭は空白の選択肢()
        {
            data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('A'));
            data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('B'));
            data.NewEmployee(TestData.NewLastName('Y'), TestData.NewFirstName('C'));

            OrdTfReturnValue rv = Init();

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.EmployeeOptions.Count, Is.GreaterThan(0));
            Assert.That(rv.EmployeeOptions[0].Value, Is.EqualTo(""));
            Assert.That(rv.EmployeeOptions[0].Text, Is.EqualTo(""));
            Assert.That(rv.EmployeeOptions.Count(o => o.Value == ""), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I02")]
        public void OrdTfInit_担当者の値と表示と並び()
        {
            // E1・E2 は姓が同じ（GUID も共有）、E3 の姓はそれより大きい。名は E3 < E2 < E1。ID は E1 < E2 < E3
            string guid = Guid.NewGuid().ToString("N").Substring(0, 8);
            string lastXX = "TfX" + guid;
            string lastYY = "TfY" + guid;
            string g4 = guid.Substring(0, 4);
            string f1 = "C" + g4, f2 = "B" + g4, f3 = "A" + g4;
            int e1 = data.NewEmployee(lastXX, f1);
            int e2 = data.NewEmployee(lastXX, f2);
            int e3 = data.NewEmployee(lastYY, f3);

            OrdTfReturnValue rv = Init();

            List<OrdTfOption> opts = rv.EmployeeOptions;
            int i1 = opts.FindIndex(o => o.Value == e1.ToString());
            int i2 = opts.FindIndex(o => o.Value == e2.ToString());
            int i3 = opts.FindIndex(o => o.Value == e3.ToString());
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "E1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "E2 が選択肢に含まれる");
            Assert.That(i3, Is.GreaterThanOrEqualTo(0), "E3 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(lastXX + " " + f1));
            Assert.That(opts[i2].Text, Is.EqualTo(lastXX + " " + f2));
            Assert.That(opts[i3].Text, Is.EqualTo(lastYY + " " + f3));
            Assert.That(i2, Is.LessThan(i1), "同じ姓は名の昇順（E2 が E1 より前）");
            Assert.That(i1, Is.LessThan(i3), "姓の昇順（E1 が E3 より前）");
        }

        // ================================================================ 3.2 抽出条件

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I01")]
        public void OrdTfSearch_顧客で絞る()
        {
            string a = data.NewCustomer('A');
            string b = data.NewCustomer('B');
            int a1 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1));
            int a2 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 2));
            data.NewOrder(customerId: b, orderDate: D(2199, 3, 3));

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { a1, a2 }));
            Assert.That(rv.TotalCount, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I02")]
        public void OrdTfSearch_担当者で絞る()
        {
            string a = data.NewCustomer('A');
            string b = data.NewCustomer('B');
            int e1 = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('A'));
            int e2 = data.NewEmployee(TestData.NewLastName('Y'), TestData.NewFirstName('B'));
            int o1 = data.NewOrder(customerId: a, employeeId: e1, orderDate: D(2199, 3, 1));
            int o2 = data.NewOrder(customerId: b, employeeId: e1, orderDate: D(2199, 3, 2));
            data.NewOrder(customerId: a, employeeId: e2, orderDate: D(2199, 3, 3));

            OrdTfReturnValue rv = Search(pv => pv.EmployeeID = e1);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { o1, o2 }));
            Assert.That(rv.TotalCount, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-102")]
        public void OrdTfSearch_顧客と担当者はAND()
        {
            string a = data.NewCustomer('A');
            string b = data.NewCustomer('B');
            int e1 = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('A'));
            int e2 = data.NewEmployee(TestData.NewLastName('Y'), TestData.NewFirstName('B'));
            int ae1 = data.NewOrder(customerId: a, employeeId: e1, orderDate: D(2199, 3, 1));
            data.NewOrder(customerId: a, employeeId: e2, orderDate: D(2199, 3, 2));
            data.NewOrder(customerId: b, employeeId: e1, orderDate: D(2199, 3, 3));

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.EmployeeID = e1; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { ae1 }));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I03")]
        public void OrdTfSearch_受注日の開始を含む()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 9, 23, 59));
            int o0 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            int o1 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.OrderDateFrom = "2199/03/10"; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { o0, o1 }));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I04"), Basis("DEC-ORD-07")]
        public void OrdTfSearch_受注日の終了は当日の時刻付きも含む()
        {
            string a = data.NewCustomer('A');
            int om1 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 9));
            int o0 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            int o1530 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10, 15, 30));
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.OrderDateTo = "2199/03/10"; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { om1, o0, o1530 }));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"), Basis("DEC-ORD-07")]
        public void OrdTfSearch_受注日の開始と終了が同じ日()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 9));
            int o0 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            int o1530 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10, 15, 30));
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));

            OrdTfReturnValue rv = Search(pv =>
            {
                pv.CustomerID = a; pv.OrderDateFrom = "2199/03/10"; pv.OrderDateTo = "2199/03/10";
            });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { o0, o1530 }));
        }

        [Test, Basis("EV-ORD-102"), Basis("DEC-ORD-07"), Basis("DEC-ORD-09")]
        public void OrdTfSearch_受注日の終了が上限の日付でも検索できる()
        {
            // 終了日の翌日を作って比べる実装は、9999/12/31 で DateTime の上限を超えて例外になる（その回帰）
            string a = data.NewCustomer('A');
            int o1530 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10, 15, 30));
            int o11 = data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));

            OrdTfReturnValue rv = null;
            // new Action(...) と書く（net48 の C# 7.3 では () => … が曖昧で CS0121）
            Assert.DoesNotThrow(new Action(() => { rv = Search(pv => { pv.CustomerID = a; pv.OrderDateTo = "9999/12/31"; }); }));

            Assert.That(rv, Is.Not.Null);
            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.ErrorFields, Is.Empty);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { o1530, o11 }));
        }

        /// <summary>「状況のデータ」の 8 件（顧客 A）。記号 → OrderID</summary>
        private Dictionary<char, int> StatusData(string customerId)
        {
            DateTime od = D(2199, 3, 1);
            DateTime today = DateTime.Today;
            Dictionary<char, int> m = new Dictionary<char, int>();
            m['a'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: D(2000, 1, 1), shippedDate: null);
            m['b'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: today, shippedDate: null);
            m['c'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: D(2199, 12, 31), shippedDate: null);
            m['d'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: null, shippedDate: null);
            m['e'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: D(2001, 1, 1), shippedDate: D(2001, 1, 5));
            m['f'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: D(2001, 1, 1), shippedDate: D(2001, 1, 1));
            m['g'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: D(2001, 1, 5), shippedDate: D(2001, 1, 1));
            m['h'] = data.NewOrder(customerId: customerId, orderDate: od, requiredDate: null, shippedDate: D(2001, 1, 1));
            return m;
        }

        [TestCase("すべて", "abcdefgh")]
        [TestCase("未出荷", "abcd")]
        [TestCase("出荷済", "efgh")]
        [TestCase("納期遅延", "ae")]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I05")]
        public void OrdTfSearch_出荷状況で絞る(string status, string expected)
        {
            string a = data.NewCustomer('A');
            Dictionary<char, int> m = StatusData(a);

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.ShippedStatus = status; });

            Assert.That(rv.ErrorFlag, Is.False);
            int[] expectedIds = expected.Select(c => m[c]).ToArray();
            Assert.That(Ids(rv), Is.EquivalentTo(expectedIds));
            Assert.That(rv.TotalCount, Is.EqualTo(expectedIds.Length));
        }

        [TestCase(null)]
        [TestCase("")]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I05")]
        public void OrdTfSearch_出荷状況が未指定ならすべて(string status)
        {
            string a = data.NewCustomer('A');
            Dictionary<char, int> m = StatusData(a);

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.ShippedStatus = status; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(m.Values.ToArray()));
        }

        [TestCase("   ", " ")]
        [TestCase(null, null)]
        [TestCase("", "")]
        [Basis("DEC-ORD-09"), Basis("EV-ORD-102")]
        public void OrdTfSearch_空白だけの日付は未指定(string from, string to)
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 9));
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.OrderDateFrom = from; pv.OrderDateTo = to; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Rows.Count, Is.EqualTo(3));
        }

        [TestCase(true)]
        [TestCase(false)]
        [Basis("EV-ORD-102"), Basis("ORD-T1")]
        public void OrdTfSearch_受注日がNULLの受注は日付の範囲を指定すると含まない(bool fromOnly)
        {
            string a = data.NewCustomer('A');
            int dated = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            data.NewOrder(customerId: a, orderDate: null);

            OrdTfReturnValue rv = Search(pv =>
            {
                pv.CustomerID = a;
                if (fromOnly) pv.OrderDateFrom = "2199/03/01"; else pv.OrderDateTo = "2199/03/31";
            });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(new[] { dated }));
            Assert.That(rv.TotalCount, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_条件なしは全件の先頭ページ()
        {
            // 受注を 21 件入れる（既存データに頼らない）：T = 2199/12/30（全受注で最も新しい）、ほか 20 件 = 2199/12/01〜20
            string a = data.NewCustomer('A');
            for (int day = 1; day <= 20; day++)
                data.NewOrder(customerId: a, orderDate: D(2199, 12, day));
            int t = data.NewOrder(customerId: a, orderDate: D(2199, 12, 30));

            OrdTfReturnValue rv = Search(pv => { });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Rows.Count, Is.EqualTo(20));
            Assert.That(rv.Rows[0].OrderID, Is.EqualTo(t));
            Assert.That(rv.TotalPages, Is.GreaterThanOrEqualTo(2));
            Assert.That(rv.PageNo, Is.EqualTo(1));
        }

        // ================================================================ 3.3 並び・行の内容

        [Test, Basis("SC-ORD-01-I06"), Basis("DEC-ORD-07")]
        public void OrdTfSearch_受注日の降順で同日は受注IDの降順_時刻は見ない()
        {
            string a = data.NewCustomer('A');
            int x = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10, 15, 30));
            int y = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10, 9, 0));
            int z = data.NewOrder(customerId: a, orderDate: D(2199, 3, 11));
            int w = data.NewOrder(customerId: a, orderDate: D(2199, 3, 9));

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(Ids(rv), Is.EqualTo(new[] { z, y, x, w }));
        }

        [Test, Basis("DEC-ORD-08"), Basis("ORD-T1")]
        public void OrdTfSearch_受注日がNULLの受注は末尾()
        {
            string a = data.NewCustomer('A');
            int dated = data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));
            int nul = data.NewOrder(customerId: a, orderDate: null);

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(Ids(rv), Is.EqualTo(new[] { dated, nul }));
        }

        [Test, Basis("SC-ORD-01-I06"), Basis("EV-ORD-102")]
        public void OrdTfSearch_行の内容()
        {
            string a = data.NewCustomer('A');
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e1 = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int o = data.NewOrder(customerId: a, employeeId: e1, orderDate: D(2199, 3, 10, 15, 30),
                requiredDate: D(2199, 4, 1), shippedDate: D(2199, 3, 20), shipVia: s);

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.Rows.Count, Is.EqualTo(1));
            OrdTfRow row = rv.Rows[0];
            Assert.That(row.OrderID, Is.EqualTo(o));
            Assert.That(row.CustomerName, Is.EqualTo(data.CustomerNames[a]));
            Assert.That(row.EmployeeName, Is.EqualTo(last + " " + first));
            Assert.That(row.ShipperName, Is.EqualTo(data.ShipperNames[s]));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 10, 15, 30)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 4, 1)));
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 20)));
        }

        [Test, Basis("SC-ORD-01-I06"), Basis("EV-ORD-102")]
        public void OrdTfSearch_顧客_担当者_配送業者がNULLでも行は残り名称は空()
        {
            string a = data.NewCustomer('A');
            int e1 = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('A'));
            int s = data.NewShipper();
            int o1 = data.NewOrder(customerId: null, employeeId: e1, orderDate: D(2199, 3, 1), shipVia: s);
            int o2 = data.NewOrder(customerId: a, employeeId: null, orderDate: D(2199, 3, 2), shipVia: s);
            int o3 = data.NewOrder(customerId: a, employeeId: e1, orderDate: D(2199, 3, 3), shipVia: null);

            OrdTfReturnValue byEmployee = Search(pv => pv.EmployeeID = e1);
            OrdTfReturnValue byCustomer = SearchCustomer(a);

            Assert.That(Ids(byEmployee), Is.EquivalentTo(new[] { o1, o3 }));
            OrdTfRow r1 = byEmployee.Rows.First(r => r.OrderID == o1);
            OrdTfRow r3 = byEmployee.Rows.First(r => r.OrderID == o3);
            Assert.That(r1.CustomerName, Is.Null.Or.Empty);
            Assert.That(r3.ShipperName, Is.Null.Or.Empty);

            Assert.That(Ids(byCustomer), Is.EquivalentTo(new[] { o2, o3 }));
            OrdTfRow r2 = byCustomer.Rows.First(r => r.OrderID == o2);
            Assert.That(r2.EmployeeName, Is.Null.Or.Empty);
        }

        [Test, Basis("SC-ORD-01-I06"), Basis("ORD-T1")]
        public void OrdTfSearch_日付がNULLの列はnull()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: null, requiredDate: null, shippedDate: null);

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.Rows.Count, Is.EqualTo(1));
            Assert.That(rv.Rows[0].OrderDate, Is.Null);
            Assert.That(rv.Rows[0].RequiredDate, Is.Null);
            Assert.That(rv.Rows[0].ShippedDate, Is.Null);
        }

        [Test, Basis("EV-ORD-101"), Basis("ORD-T7"), Basis("ORD-T2")]
        public void OrdTfSearch_状況の判定()
        {
            string a = data.NewCustomer('A');
            Dictionary<char, int> m = StatusData(a);

            OrdTfReturnValue rv = SearchCustomer(a);

            Dictionary<char, string> expected = new Dictionary<char, string>
            {
                { 'a', "納期遅延" }, { 'b', "未出荷" }, { 'c', "未出荷" }, { 'd', "未出荷" },
                { 'e', "納期遅延" }, { 'f', "出荷済" }, { 'g', "出荷済" }, { 'h', "出荷済" },
            };
            Assert.That(rv.Rows.Count, Is.EqualTo(8));
            foreach (KeyValuePair<char, string> kv in expected)
            {
                OrdTfRow row = rv.Rows.FirstOrDefault(r => r.OrderID == m[kv.Key]);
                Assert.That(row, Is.Not.Null, "行 " + kv.Key + " が含まれる");
                Assert.That(row.Status, Is.EqualTo(kv.Value), "行 " + kv.Key + " の状況");
            }
        }

        // ================================================================ 3.4 合計金額

        private OrdTfRow SingleRow(string customerId)
        {
            OrdTfReturnValue rv = SearchCustomer(customerId);
            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Rows.Count, Is.EqualTo(1));
            return rv.Rows[0];
        }

        [Test, Basis("EV-ORD-102"), Basis("OD-T4")]
        public void OrdTfSearch_合計金額は小計と送料の和()
        {
            string a = data.NewCustomer('A');
            int o = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: 5.50m);
            data.NewDetail(o, 1, 10.00m, 3, 0f);
            data.NewDetail(o, 2, 20.00m, 2, 0.25f);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(65.50m));
        }

        [Test, Basis("OD-T4"), Basis("EV-ORD-102")]
        public void OrdTfSearch_明細金額ごとに四捨五入して合算する()
        {
            string a = data.NewCustomer('A');
            int o = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: 10.00m);
            data.NewDetail(o, 1, 0.50m, 1, 0.15f);
            data.NewDetail(o, 2, 0.50m, 1, 0.15f);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(10.86m));
        }

        [Test, Basis("OD-T4"), Basis("EV-ORD-102")]
        public void OrdTfSearch_明細金額の丸めは数量を掛けた後()
        {
            string a = data.NewCustomer('A');
            int o = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, 1, 0.50m, 3, 0.15f);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(1.28m));
        }

        [Test, Basis("DEC-CMN-02")]
        public void OrdTfSearch_明細が無い受注の合計は送料だけ()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: 7.25m);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(7.25m));
        }

        [Test, Basis("DEC-CMN-03")]
        public void OrdTfSearch_送料がNULLなら0として足す()
        {
            string a = data.NewCustomer('A');
            int o = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: null);
            data.NewDetail(o, 1, 12.50m, 1, 0f);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(12.50m));
        }

        [Test, Basis("DEC-CMN-02"), Basis("DEC-CMN-03")]
        public void OrdTfSearch_明細も送料も無い受注の合計は0()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: null);

            Assert.That(SingleRow(a).TotalAmount, Is.EqualTo(0m));
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I07")]
        public void OrdTfSearch_明細が複数でも受注は1行()
        {
            string a = data.NewCustomer('A');
            int o = data.NewOrder(customerId: a, orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, 1, 10.00m, 1, 0f);
            data.NewDetail(o, 2, 20.00m, 1, 0f);
            data.NewDetail(o, 3, 30.00m, 1, 0f);

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.Rows.Count, Is.EqualTo(1));
            Assert.That(rv.TotalCount, Is.EqualTo(1));
            Assert.That(rv.Rows[0].TotalAmount, Is.EqualTo(60.00m));
        }

        // ================================================================ 3.5 ページング

        private static readonly DateTime SeqStart = new DateTime(2199, 1, 1);

        [TestCase(20, 1)]
        [TestCase(21, 2)]
        [TestCase(40, 2)]
        [TestCase(45, 3)]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08")]
        public void OrdTfSearch_総件数と総ページ数(int n, int pages)
        {
            string a = data.NewCustomer('A');
            data.NewOrdersSequence(a, n, SeqStart);

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.TotalCount, Is.EqualTo(n));
            Assert.That(rv.TotalPages, Is.EqualTo(pages));
        }

        [TestCase(1, 45, 26)]
        [TestCase(2, 25, 6)]
        [TestCase(3, 5, 1)]
        [Basis("EV-ORD-104"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_ページごとの20件(int pageNo, int topI, int bottomI)
        {
            string a = data.NewCustomer('A');
            string b = data.NewCustomer('B');
            List<int> aIds = data.NewOrdersSequence(a, 45, SeqStart);
            data.NewOrdersSequence(b, 3, SeqStart.AddDays(100));   // A のどれよりも新しい

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.PageNo = pageNo; });

            Assert.That(rv.ErrorFlag, Is.False);
            // i 番目の受注 = aIds[i - 1]。新しい順（i の降順）で topI から bottomI まで
            List<int> expected = new List<int>();
            for (int i = topI; i >= bottomI; i--) expected.Add(aIds[i - 1]);
            Assert.That(Ids(rv), Is.EqualTo(expected));
            Assert.That(rv.TotalCount, Is.EqualTo(45));
            Assert.That(rv.TotalPages, Is.EqualTo(3));
            Assert.That(rv.PageNo, Is.EqualTo(pageNo));
        }

        [Test, Basis("EV-ORD-101"), Basis("DEC-ORD-02")]
        public void OrdTfSearch_0件のとき()
        {
            string a = data.NewCustomer('A');

            OrdTfReturnValue rv = SearchCustomer(a);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Rows.Count, Is.EqualTo(0));
            Assert.That(rv.TotalCount, Is.EqualTo(0));
            Assert.That(rv.TotalPages, Is.EqualTo(1));
            Assert.That(rv.PageNo, Is.EqualTo(1));
        }

        [Test, Basis("DEC-ORD-06"), Basis("EV-ORD-104")]
        public void OrdTfSearch_移動先が無くなっていたら最終ページ()
        {
            string a = data.NewCustomer('A');
            List<int> aIds = data.NewOrdersSequence(a, 25, SeqStart);

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.PageNo = 3; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.PageNo, Is.EqualTo(2));
            Assert.That(rv.TotalPages, Is.EqualTo(2));
            Assert.That(Ids(rv), Is.EqualTo(new[] { aIds[4], aIds[3], aIds[2], aIds[1], aIds[0] }));
        }

        [Test, Basis("DEC-ORD-06"), Basis("DEC-ORD-02")]
        public void OrdTfSearch_0件で2ページ目を求めたら1ページ目()
        {
            string a = data.NewCustomer('A');

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = a; pv.PageNo = 2; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.PageNo, Is.EqualTo(1));
            Assert.That(rv.TotalPages, Is.EqualTo(1));
            Assert.That(rv.Rows.Count, Is.EqualTo(0));
        }

        // ================================================================ 3.6 検証

        [TestCase("abc")]
        [TestCase("2199/1/5")]
        [TestCase("2199-01-05")]
        [TestCase("2199/02/30")]
        [Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-ORD-09"), Basis("DEC-CMN-05")]
        public void OrdTfSearch_開始の形式違反(string from)
        {
            OrdTfReturnValue rv = Search(pv => pv.OrderDateFrom = from);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgFormat));
            Assert.That(rv.ErrorFields, Is.EqualTo(new[] { "OrderDateFrom" }));
        }

        [TestCase("abc")]
        [TestCase("2199/1/5")]
        [TestCase("2199-01-05")]
        [TestCase("2199/02/30")]
        [Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-ORD-09"), Basis("DEC-CMN-05")]
        public void OrdTfSearch_終了の形式違反(string to)
        {
            OrdTfReturnValue rv = Search(pv => pv.OrderDateTo = to);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgFormat));
            Assert.That(rv.ErrorFields, Is.EqualTo(new[] { "OrderDateTo" }));
        }

        [Test, Basis("DEC-CMN-05"), Basis("DEC-ORD-09")]
        public void OrdTfSearch_開始も終了も形式違反()
        {
            OrdTfReturnValue rv = Search(pv => { pv.OrderDateFrom = "abc"; pv.OrderDateTo = "2199-01-05"; });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgFormat));
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "OrderDateFrom", "OrderDateTo" }));
        }

        [Test, Basis("VAL-DATE"), Basis("EV-ORD-102"), Basis("DEC-CMN-04")]
        public void OrdTfSearch_開始が終了より後()
        {
            OrdTfReturnValue rv = Search(pv => { pv.OrderDateFrom = "2199/03/11"; pv.OrderDateTo = "2199/03/10"; });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgRelation));
            Assert.That(rv.ErrorFields, Is.Empty);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-09")]
        public void OrdTfSearch_検証に通る日付は受け付ける()
        {
            string a = data.NewCustomer('A');
            data.NewOrder(customerId: a, orderDate: D(2199, 3, 10));

            OrdTfReturnValue rv = Search(pv =>
            {
                pv.CustomerID = a; pv.OrderDateFrom = "2199/01/05"; pv.OrderDateTo = "2199/12/31";
            });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.ErrorFields, Is.Empty);
            Assert.That(rv.Rows.Count, Is.EqualTo(1));
        }

        // ================================================================ 3.7 並べ替え（EV-ORD-105。テスト仕様 8.2）

        private static readonly DateTime DMid = new DateTime(2199, 3, 10);
        private static readonly DateTime DHigh = new DateTime(2199, 3, 20);
        private static readonly DateTime DLow = new DateTime(2199, 3, 5);
        private static readonly DateTime DBase = new DateTime(2199, 3, 1);

        private static OrdTfReturnValue SortSearch(string customerId, int? employeeId, string column, bool desc, int pageNo = 1)
        {
            return Search(pv =>
            {
                pv.CustomerID = customerId;
                pv.EmployeeID = employeeId;
                pv.SortColumn = column;
                pv.SortDescending = desc;
                pv.PageNo = pageNo;
            });
        }

        /// <summary>o1 = 中、o2 = 高、o3 = 低：昇順 = (o3, o1, o2)、降順 = (o2, o1, o3)</summary>
        private static void AssertMidHighLow(OrdTfReturnValue rv, bool desc, int o1, int o2, int o3)
        {
            Assert.That(rv.ErrorFlag, Is.False);
            int[] expected = desc ? new[] { o2, o1, o3 } : new[] { o3, o1, o2 };
            Assert.That(Ids(rv), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_受注ID(bool desc)
        {
            string a = data.NewCustomer('A');
            int o1 = data.NewOrder(customerId: a, orderDate: DBase);
            int o2 = data.NewOrder(customerId: a, orderDate: DBase);
            int o3 = data.NewOrder(customerId: a, orderDate: DBase);

            OrdTfReturnValue rv = SortSearch(a, null, "OrderID", desc);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EqualTo(desc ? new[] { o3, o2, o1 } : new[] { o1, o2, o3 }));
            Assert.That(rv.TotalCount, Is.EqualTo(3));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_顧客名(bool desc)
        {
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('E'));
            string kM = data.NewCustomer('M');
            string kX = data.NewCustomer('X');
            string kC = data.NewCustomer('C');
            int o1 = data.NewOrder(customerId: kM, employeeId: e, orderDate: DBase);
            int o2 = data.NewOrder(customerId: kX, employeeId: e, orderDate: DBase);
            int o3 = data.NewOrder(customerId: kC, employeeId: e, orderDate: DBase);

            OrdTfReturnValue rv = SortSearch(null, e, "CustomerName", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_担当者名(bool desc)
        {
            string a = data.NewCustomer('A');
            int eM = data.NewEmployee(TestData.NewLastName('M'), TestData.NewFirstName('M'));
            int eX = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('X'));
            int eC = data.NewEmployee(TestData.NewLastName('C'), TestData.NewFirstName('C'));
            int o1 = data.NewOrder(customerId: a, employeeId: eM, orderDate: DBase);
            int o2 = data.NewOrder(customerId: a, employeeId: eX, orderDate: DBase);
            int o3 = data.NewOrder(customerId: a, employeeId: eC, orderDate: DBase);

            OrdTfReturnValue rv = SortSearch(a, null, "EmployeeName", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("DEC-ORD-15"), Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_担当者名は姓の順で同じ姓は名の順(bool desc)
        {
            // E1・E2・E3 は姓が同じ（目印 M。GUID も共有）で名は B・C・A。E4 の姓は小さい（目印 C）で名は Z。ID は E1 < E2 < E3 < E4
            string guid = Guid.NewGuid().ToString("N").Substring(0, 8);
            string g4 = guid.Substring(0, 4);
            string lastM = "TfM" + guid;
            string lastC = "TfC" + guid;
            string a = data.NewCustomer('A');
            int e1 = data.NewEmployee(lastM, "B" + g4);
            int e2 = data.NewEmployee(lastM, "C" + g4);
            int e3 = data.NewEmployee(lastM, "A" + g4);
            int e4 = data.NewEmployee(lastC, "Z" + g4);
            int o1 = data.NewOrder(customerId: a, employeeId: e1, orderDate: DBase);
            int o2 = data.NewOrder(customerId: a, employeeId: e2, orderDate: DBase);
            int o3 = data.NewOrder(customerId: a, employeeId: e3, orderDate: DBase);
            int o4 = data.NewOrder(customerId: a, employeeId: e4, orderDate: DBase);

            OrdTfReturnValue rv = SortSearch(a, null, "EmployeeName", desc);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EqualTo(desc ? new[] { o2, o1, o3, o4 } : new[] { o4, o3, o1, o2 }));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_受注日(bool desc)
        {
            string a = data.NewCustomer('A');
            int o1 = data.NewOrder(customerId: a, orderDate: DMid);
            int o2 = data.NewOrder(customerId: a, orderDate: DHigh);
            int o3 = data.NewOrder(customerId: a, orderDate: DLow);

            OrdTfReturnValue rv = SortSearch(a, null, "OrderDate", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_要求納期(bool desc)
        {
            string a = data.NewCustomer('A');
            int o1 = data.NewOrder(customerId: a, orderDate: DBase, requiredDate: DMid);
            int o2 = data.NewOrder(customerId: a, orderDate: DBase, requiredDate: DHigh);
            int o3 = data.NewOrder(customerId: a, orderDate: DBase, requiredDate: DLow);

            OrdTfReturnValue rv = SortSearch(a, null, "RequiredDate", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_出荷日(bool desc)
        {
            string a = data.NewCustomer('A');
            int o1 = data.NewOrder(customerId: a, orderDate: DBase, shippedDate: DMid);
            int o2 = data.NewOrder(customerId: a, orderDate: DBase, shippedDate: DHigh);
            int o3 = data.NewOrder(customerId: a, orderDate: DBase, shippedDate: DLow);

            OrdTfReturnValue rv = SortSearch(a, null, "ShippedDate", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public void OrdTfSearch_並べ替え_配送業者(bool desc)
        {
            string a = data.NewCustomer('A');
            int sM = data.NewShipper(mark: 'M');
            int sX = data.NewShipper(mark: 'X');
            int sC = data.NewShipper(mark: 'C');
            int o1 = data.NewOrder(customerId: a, orderDate: DBase, shipVia: sM);
            int o2 = data.NewOrder(customerId: a, orderDate: DBase, shipVia: sX);
            int o3 = data.NewOrder(customerId: a, orderDate: DBase, shipVia: sC);

            OrdTfReturnValue rv = SortSearch(a, null, "ShipperName", desc);

            AssertMidHighLow(rv, desc, o1, o2, o3);
        }

        [TestCase(null, false)]
        [TestCase("", true)]
        [TestCase(null, true)]
        [Basis("SC-ORD-01-I06"), Basis("EV-ORD-101")]
        public void OrdTfSearch_並べ替えの列が空なら既定の並び(string column, bool desc)
        {
            string a = data.NewCustomer('A');
            int o1 = data.NewOrder(customerId: a, orderDate: DMid);
            int o2 = data.NewOrder(customerId: a, orderDate: DHigh);
            int o3 = data.NewOrder(customerId: a, orderDate: DLow);

            OrdTfReturnValue rv = SortSearch(a, null, column, desc);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EqualTo(new[] { o2, o1, o3 }));
        }

        [Test, Basis("EV-ORD-105"), Basis("EV-ORD-102")]
        public void OrdTfSearch_並べ替えは抽出条件と併用する()
        {
            string a = data.NewCustomer('A');
            string b = data.NewCustomer('B');
            int o1 = data.NewOrder(customerId: a, orderDate: DMid);
            int o2 = data.NewOrder(customerId: a, orderDate: DHigh);
            int o3 = data.NewOrder(customerId: a, orderDate: DLow);
            data.NewOrder(customerId: b, orderDate: D(2199, 3, 15));

            OrdTfReturnValue rv = SortSearch(a, null, "OrderDate", false);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EqualTo(new[] { o3, o1, o2 }));
            Assert.That(rv.TotalCount, Is.EqualTo(3));
        }

        [TestCase(1, 1, 20)]
        [TestCase(2, 21, 40)]
        [TestCase(3, 41, 45)]
        [Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        public void OrdTfSearch_並べ替え後のページごとの20件(int pageNo, int topI, int bottomI)
        {
            string a = data.NewCustomer('A');
            // i 番目 = 受注日 SeqStart + i 日。登録は i の降順（ID は i が大きいほど小さい）
            int[] ids = new int[46];
            for (int i = 45; i >= 1; i--)
                ids[i] = data.NewOrder(customerId: a, orderDate: SeqStart.AddDays(i));

            OrdTfReturnValue rv = SortSearch(a, null, "OrderDate", false, pageNo);

            Assert.That(rv.ErrorFlag, Is.False);
            List<int> expected = new List<int>();
            for (int i = topI; i <= bottomI; i++) expected.Add(ids[i]);
            Assert.That(Ids(rv), Is.EqualTo(expected));
            Assert.That(rv.TotalCount, Is.EqualTo(45));
            Assert.That(rv.TotalPages, Is.EqualTo(3));
            Assert.That(rv.PageNo, Is.EqualTo(pageNo));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        public void OrdTfSearch_並べ替えで同じ値が続いても全ページで重ならず抜けない(bool desc)
        {
            // 顧客がすべて同じ A＝顧客名がすべて同じ値。同じ値の中の並び順は期待にしない（DEC-ORD-12）
            string a = data.NewCustomer('A');
            List<int> registered = new List<int>();
            for (int i = 1; i <= 45; i++)
                registered.Add(data.NewOrder(customerId: a, orderDate: SeqStart.AddDays(i)));

            List<int> all = new List<int>();
            int[] expectedCounts = { 20, 20, 5 };
            for (int p = 1; p <= 3; p++)
            {
                OrdTfReturnValue rv = SortSearch(a, null, "CustomerName", desc, p);
                Assert.That(rv.ErrorFlag, Is.False);
                Assert.That(rv.Rows.Count, Is.EqualTo(expectedCounts[p - 1]), "ページ " + p + " の件数");
                all.AddRange(Ids(rv));
            }

            Assert.That(all.Distinct().Count(), Is.EqualTo(45), "重複なし");
            Assert.That(all, Is.EquivalentTo(registered), "欠落なし");
        }

        // ================================================================ 受注詳細（OrdTfDetail。EV-ORD-201）・削除（OrdTfDelete。EV-ORD-203）
        // 仕様：docs/spec/test3-testfirst-OrdTfDetail-mvc-core-tests.md の 3 章。

        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";
        private const string Discontinued = "（廃番）";

        private static OrdTfReturnValue Detail(int orderId)
        {
            return Call("OrdTfDetail", pv => pv.OrderID = orderId);
        }

        private static OrdTfReturnValue Delete(int orderId, int rowVersion)
        {
            return Call("OrdTfDelete", pv => { pv.OrderID = orderId; pv.RowVersion = rowVersion; });
        }

        /// <summary>日付の指定：null、"T"（今日）、"T-1"（昨日）、"yyyy/MM/dd"。後ろに " HH:mm" を付けると時刻付き（"T 15:30"・"2001/01/01 15:30"）</summary>
        private static DateTime? Day(string s)
        {
            if (s == null) return null;
            int sp = s.IndexOf(" ");
            if (sp > 0)
            {
                DateTime day = Day(s.Substring(0, sp)).Value;
                TimeSpan t = TimeSpan.ParseExact(s.Substring(sp + 1), @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture);
                return day + t;
            }
            if (s == "T") return DateTime.Today;
            if (s == "T-1") return DateTime.Today.AddDays(-1);
            return DateTime.ParseExact(s, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- 3.1 受注詳細

        [Test]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I01"), Basis("SC-ORD-02-I02"), Basis("SC-ORD-02-I03"), Basis("SC-ORD-02-I04"), Basis("SC-ORD-02-I06"),
            Basis("SC-ORD-02-I07"), Basis("SC-ORD-02-I08"), Basis("SC-ORD-02-I09"), Basis("SC-ORD-02-I10"), Basis("EMP-T1")]
        public void OrdTfDetail_受注情報()
        {
            string k = data.NewCustomer('K', phone: "03-1234-5678");
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: D(2199, 3, 5), requiredDate: D(2199, 4, 1),
                shippedDate: D(2199, 3, 10), shipVia: s, freight: 0m);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.CustomerName, Is.EqualTo(data.CustomerNames[k]));
            Assert.That(rv.CustomerPhone, Is.EqualTo("03-1234-5678"));
            Assert.That(rv.EmployeeName, Is.EqualTo(last + " " + first));
            Assert.That(rv.ShipperName, Is.EqualTo(data.ShipperNames[s]));
            Assert.That(rv.OrderDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(rv.RequiredDate, Is.EqualTo(D(2199, 4, 1)));
            Assert.That(rv.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(rv.Status, Is.EqualTo("出荷済"));
        }

        [Test, Basis("EV-ORD-201"), Basis("SC-ORD-02-I11"), Basis("SC-ORD-02-I12"), Basis("SC-ORD-02-I13"),
            Basis("SC-ORD-02-I14"), Basis("SC-ORD-02-I15"), Basis("SC-ORD-02-I16"), Basis("ORD-T6")]
        public void OrdTfDetail_出荷先情報()
        {
            string k = data.NewCustomer('K', address: "Cust Addr", city: "Cust City", region: "Cust Reg", postalCode: "999-9999", country: "Cust Ctry");
            int o = data.NewOrder(customerId: k, orderDate: D(2199, 3, 5), shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza",
                shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.ShipName, Is.EqualTo("ShipTo Co"));
            Assert.That(rv.ShipAddress, Is.EqualTo("4-5-6 Ginza"));
            Assert.That(rv.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(rv.ShipRegion, Is.EqualTo("Tokyo"));
            Assert.That(rv.ShipPostalCode, Is.EqualTo("104-0061"));
            Assert.That(rv.ShipCountry, Is.EqualTo("Japan"));
        }

        [Test, Basis("SC-ORD-02-I05"), Basis("DEC-ORD-18")]
        public void OrdTfDetail_顧客住所は空の要素を詰めて連結する()
        {
            // 区切り文字は期待にしない（DEC-ORD-18）。要素が順に含まれ、空の要素の分の区切りが残らない（区切りの長さの最大が、全要素ありの K2 以下）
            string k0 = data.NewCustomer('K', address: "A1", city: "C1", region: null, postalCode: null, country: "Jp");
            string k1 = data.NewCustomer('K', address: "A1", city: "C1", region: null, postalCode: "", country: "Jp");
            string k2 = data.NewCustomer('K', address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            int o0 = data.NewOrder(customerId: k0, orderDate: D(2199, 3, 5));
            int o1 = data.NewOrder(customerId: k1, orderDate: D(2199, 3, 5));
            int o2 = data.NewOrder(customerId: k2, orderDate: D(2199, 3, 5));

            string a0 = Detail(o0).CustomerAddress;
            string a1 = Detail(o1).CustomerAddress;
            string a2 = Detail(o2).CustomerAddress;

            Assert.That(a0, Is.Not.Null, "K0 の住所が返る");
            Assert.That(a1, Is.Not.Null, "K1 の住所が返る");
            Assert.That(a2, Is.Not.Null, "K2 の住所が返る");
            int g0 = MaxGap(a0, "A1", "C1", "Jp");   // 順に含まれなければ失敗
            Assert.That(a1, Is.EqualTo(a0), "K1（PostalCode が空文字）は K0（NULL）と同じ");
            int g2 = MaxGap(a2, "A1", "C1", "R1", "P1", "Jp");
            Assert.That(g0, Is.LessThanOrEqualTo(g2), "空の要素の分の区切りが残っている：K0=[" + a0 + "] K2=[" + a2 + "]");
        }

        [Test, Basis("EV-ORD-201"), Basis("共通仕様 4 節（空値の表示）"), Basis("ORD-T1")]
        public void OrdTfDetail_顧客_担当者_配送業者が無いと空()
        {
            int o = data.NewOrder(freight: 0m);   // CustomerID・EmployeeID・日付・ShipVia・Ship* がすべて NULL

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.CustomerName, Is.EqualTo(""));
            Assert.That(rv.CustomerPhone, Is.EqualTo(""));
            Assert.That(rv.CustomerAddress, Is.EqualTo(""));
            Assert.That(rv.EmployeeName, Is.EqualTo(""));
            Assert.That(rv.ShipperName, Is.EqualTo(""));
            Assert.That(rv.ShipName, Is.EqualTo(""));
            Assert.That(rv.ShipAddress, Is.EqualTo(""));
            Assert.That(rv.ShipCity, Is.EqualTo(""));
            Assert.That(rv.ShipRegion, Is.EqualTo(""));
            Assert.That(rv.ShipPostalCode, Is.EqualTo(""));
            Assert.That(rv.ShipCountry, Is.EqualTo(""));
            Assert.That(rv.OrderDate, Is.Null);
            Assert.That(rv.RequiredDate, Is.Null);
            Assert.That(rv.ShippedDate, Is.Null);
        }

        [TestCase("2000/01/01", null, "納期遅延")]
        [TestCase("2199/12/31", null, "未出荷")]
        [TestCase("T", null, "未出荷")]
        [TestCase("T-1", null, "納期遅延")]
        [TestCase(null, null, "未出荷")]
        [TestCase("2199/12/31", "2001/01/01", "出荷済")]
        [TestCase("2001/01/01", "2001/01/01", "出荷済")]
        [TestCase("2001/01/01", "2001/01/02", "納期遅延")]
        [TestCase(null, "2001/01/01", "出荷済")]
        [TestCase("2001/01/01 00:00", "2001/01/01 15:30", "出荷済")]
        [TestCase("2001/01/01 15:30", "2001/01/01 10:00", "出荷済")]
        [TestCase("2001/01/01 15:30", "2001/01/02 00:00", "納期遅延")]
        [TestCase("T 15:30", null, "未出荷")]
        [TestCase("T-1 15:30", null, "納期遅延")]
        [Basis("EV-ORD-201"), Basis("ORD-T7"), Basis("ORD-T2"), Basis("DEC-ORD-27")]
        public void OrdTfDetail_状況の判定(string required, string shipped, string expected)
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: Day(required), shippedDate: Day(shipped));

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Status, Is.EqualTo(expected));
        }

        [TestCase(null, true)]
        [TestCase("2001/01/01", false)]
        [Basis("EV-ORD-201"), Basis("ORD-T4"), Basis("SC-ORD-02-B01")]
        public void OrdTfDetail_出荷済は編集不可(string shipped, bool expected)
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), shippedDate: Day(shipped));

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.CanEdit, Is.EqualTo(expected));
        }

        [Test]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I17"), Basis("SC-ORD-02-I18"), Basis("SC-ORD-02-I19"), Basis("SC-ORD-02-I20"),
            Basis("OD-T4"), Basis("共通仕様 3 節（金額の算出式）")]
        public void OrdTfDetail_明細の項目と並びと金額()
        {
            int pa = data.NewProduct(mark: 'A', unitsInStock: 5);
            int pm = data.NewProduct(mark: 'M', unitsInStock: 17);
            int px = data.NewProduct(mark: 'X', unitsInStock: 0);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 34.50m);
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);   // M・X・A の順に登録する
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 12, 0.15f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Lines.Count, Is.EqualTo(3));
            Assert.That(rv.Lines.Select(l => l.ProductName).ToList(),
                Is.EqualTo(new List<string> { data.ProductNames[pa], data.ProductNames[pm], data.ProductNames[px] }), "商品名の昇順（A・M・X）");

            OrdTfDetailLine a = rv.Lines[0], m = rv.Lines[1], x = rv.Lines[2];
            Assert.That(a.UnitPrice, Is.EqualTo(100.00m)); Assert.That(a.Discount, Is.EqualTo(0.15m)); Assert.That(a.Price, Is.EqualTo(85.00m));
            Assert.That(a.Quantity, Is.EqualTo(12)); Assert.That(a.UnitsInStock, Is.EqualTo(5)); Assert.That(a.Amount, Is.EqualTo(1020.00m));
            Assert.That(m.UnitPrice, Is.EqualTo(50.00m)); Assert.That(m.Discount, Is.EqualTo(0.25m)); Assert.That(m.Price, Is.EqualTo(37.50m));
            Assert.That(m.Quantity, Is.EqualTo(2)); Assert.That(m.UnitsInStock, Is.EqualTo(17)); Assert.That(m.Amount, Is.EqualTo(75.00m));
            Assert.That(x.UnitPrice, Is.EqualTo(20.00m)); Assert.That(x.Discount, Is.EqualTo(0.05m)); Assert.That(x.Price, Is.EqualTo(19.00m));
            Assert.That(x.Quantity, Is.EqualTo(3)); Assert.That(x.UnitsInStock, Is.EqualTo(0)); Assert.That(x.Amount, Is.EqualTo(57.00m));
            Assert.That(rv.Subtotal, Is.EqualTo(1152.00m));
            Assert.That(rv.Freight, Is.EqualTo(34.50m));
            Assert.That(rv.Total, Is.EqualTo(1186.50m));
        }

        [Test, Basis("EV-ORD-201"), Basis("SC-ORD-02-I17")]
        public void OrdTfDetail_廃番商品は商品名に付記する()
        {
            int p = data.NewProduct(mark: 'P');
            int q = data.NewProduct(mark: 'Q', discontinued: true);
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 10.00m, 1, 0f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            OrdTfDetailLine lp = rv.Lines.FirstOrDefault(l => l.ProductName.StartsWith(data.ProductNames[p]));
            OrdTfDetailLine lq = rv.Lines.FirstOrDefault(l => l.ProductName.StartsWith(data.ProductNames[q]));
            Assert.That(lp, Is.Not.Null, "P の行");
            Assert.That(lq, Is.Not.Null, "Q の行");
            Assert.That(lp.ProductName, Is.EqualTo(data.ProductNames[p]));
            Assert.That(lp.ProductName, Does.Not.Contain(Discontinued));
            Assert.That(lq.ProductName, Does.EndWith(Discontinued));
        }

        [Test, Basis("共通仕様 3 節（明細金額は小数第 3 位を四捨五入し、その値を合算）"), Basis("EV-ORD-201")]
        public void OrdTfDetail_明細金額は四捨五入して合算する()
        {
            int p1 = data.NewProduct(mark: 'P');
            int p2 = data.NewProduct(mark: 'Q');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 10.00m);
            data.NewDetail(o, p1, 0.50m, 1, 0.15f);
            data.NewDetail(o, p2, 0.50m, 1, 0.15f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            foreach (OrdTfDetailLine l in rv.Lines)
            {
                Assert.That(l.Price, Is.EqualTo(0.425m));
                Assert.That(l.Amount, Is.EqualTo(0.43m));
            }
            Assert.That(rv.Subtotal, Is.EqualTo(0.86m));
            Assert.That(rv.Total, Is.EqualTo(10.86m));
        }

        [Test, Basis("共通仕様 3 節（金額の算出式）"), Basis("EV-ORD-201")]
        public void OrdTfDetail_明細金額の丸めは数量を掛けた後()
        {
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, p, 0.50m, 3, 0.15f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(1));
            Assert.That(rv.Lines[0].Price, Is.EqualTo(0.425m));
            Assert.That(rv.Lines[0].Amount, Is.EqualTo(1.28m));
        }

        [Test, Basis("DEC-CMN-02"), Basis("EV-ORD-201")]
        public void OrdTfDetail_明細が無い受注()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 7.25m);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Lines.Count, Is.EqualTo(0));
            Assert.That(rv.Subtotal, Is.EqualTo(0m));
            Assert.That(rv.Freight, Is.EqualTo(7.25m));
            Assert.That(rv.Total, Is.EqualTo(7.25m));
        }

        [Test, Basis("DEC-CMN-03"), Basis("共通仕様 4 節（空値の表示）")]
        public void OrdTfDetail_送料がNULLなら0として足す()
        {
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: null);
            data.NewDetail(o, p, 12.50m, 1, 0f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Freight, Is.Null);
            Assert.That(rv.Subtotal, Is.EqualTo(12.50m));
            Assert.That(rv.Total, Is.EqualTo(12.50m));
        }

        [Test, Basis("EV-ORD-201"), Basis("共通仕様 9.1 節（既定 1・更新で +1）")]
        public void OrdTfDetail_行バージョン()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));

            Assert.That(Detail(o).RowVersion, Is.EqualTo(1));

            TestData.BumpOrder(o, 1.00m);
            Assert.That(Detail(o).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-201")]
        public void OrdTfDetail_ほかの受注の明細は含めない()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'M');
            int p3 = data.NewProduct(mark: 'X');
            int o1 = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            int o2 = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o1, p1, 10.00m, 1, 0f);
            data.NewDetail(o1, p2, 20.00m, 1, 0f);
            data.NewDetail(o2, p3, 300.00m, 1, 0f);

            OrdTfReturnValue rv = Detail(o1);

            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            Assert.That(rv.Lines.Any(l => l.ProductName.StartsWith(data.ProductNames[p3])), Is.False, "o2 の商品を含まない");
            Assert.That(rv.Subtotal, Is.EqualTo(30.00m));
        }

        [Test, Basis("共通仕様 4 節（空値の表示）"), Basis("SC-ORD-02-I17")]
        public void OrdTfDetail_在庫がNULLの商品()
        {
            int p = data.NewProduct(mark: 'P', unitsInStock: null);
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(1));
            Assert.That(rv.Lines[0].UnitsInStock, Is.Null);
        }

        [Test, Basis("EV-ORD-201"), Basis("DEC-ORD-24"), Basis("DEC-ORD-73"), Basis("共通仕様 6 節（DB は妥当性を保証しない）")]
        public void OrdTfDetail_商品マスタに無い明細も含める()
        {
            int exists = data.NewProduct(mark: 'A');
            int gone = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 5.00m);
            data.NewDetail(o, exists, 10.00m, 2, 0f);
            data.NewDetail(o, gone, 100.00m, 1, 0f);
            data.DeleteProduct(gone);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(rv.Lines.Count, Is.EqualTo(2), "商品マスタに無い明細も出す");
            Assert.That(rv.Lines[0].ProductName, Is.EqualTo(data.ProductNames[exists]), "存在する商品の行が先");
            Assert.That(rv.Lines[0].MissingProduct, Is.False);
            OrdTfDetailLine z = rv.Lines[1];
            Assert.That(z.ProductName, Is.EqualTo("（商品マスタに無い：ID " + gone + "）"));
            Assert.That(z.UnitPrice, Is.EqualTo(100.00m));
            Assert.That(z.Discount, Is.EqualTo(0m));
            Assert.That(z.Price, Is.EqualTo(100.00m));
            Assert.That(z.Quantity, Is.EqualTo(1));
            Assert.That(z.UnitsInStock, Is.Null);
            Assert.That(z.Amount, Is.EqualTo(100.00m));
            Assert.That(z.MissingProduct, Is.True);
            Assert.That(rv.Subtotal, Is.EqualTo(120.00m));
            Assert.That(rv.Total, Is.EqualTo(125.00m));
        }

        [Test, Basis("DEC-ORD-25"), Basis("SC-ORD-02-I17"), Basis("共通仕様 3 節（金額の算出式）")]
        public void OrdTfDetail_割引率は端数も0も10進数で返る()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, pa, 100.00m, 1, 0.125f);
            data.NewDetail(o, pm, 20.00m, 1, 0f);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            OrdTfDetailLine a = rv.Lines[0], m = rv.Lines[1];
            Assert.That(a.Discount, Is.EqualTo(0.125m)); Assert.That(a.Price, Is.EqualTo(87.50m)); Assert.That(a.Amount, Is.EqualTo(87.50m));
            Assert.That(m.Discount, Is.EqualTo(0m)); Assert.That(m.Price, Is.EqualTo(20.00m)); Assert.That(m.Amount, Is.EqualTo(20.00m));
        }

        [Test, Basis("EV-ORD-201"), Basis("ERR-NOTFOUND")]
        public void OrdTfDetail_存在しない受注はERR_NOTFOUND()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        // ---------------------------------------------------------------- 3.2 受注の削除

        [Test, Basis("EV-ORD-203"), Basis("ORD-T8")]
        public void OrdTfDelete_受注と明細が消える()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            data.NewDetail(o, p1, 10.00m, 1, 0f);
            data.NewDetail(o, p2, 20.00m, 1, 0f);

            OrdTfReturnValue rv = Delete(o, TestData.GetRowVersion(o));

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203")]
        public void OrdTfDelete_ほかの受注と明細は消えない()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'M');
            int p3 = data.NewProduct(mark: 'X');
            int o1 = data.NewOrder(orderDate: D(2199, 3, 1));
            int o2 = data.NewOrder(orderDate: D(2199, 3, 1), freight: 12.34m);
            data.NewDetail(o1, p1, 10.00m, 1, 0f);
            data.NewDetail(o1, p2, 20.00m, 1, 0f);
            data.NewDetail(o2, p3, 30.00m, 2, 0f);
            OrdTfReturnValue before = Detail(o2);

            OrdTfReturnValue rv = Delete(o1, TestData.GetRowVersion(o1));

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(TestData.CountOrders(o1), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(o1), Is.EqualTo(0));
            Assert.That(TestData.CountOrders(o2), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o2), Is.EqualTo(1));
            OrdTfReturnValue after = Detail(o2);
            Assert.That(after.Freight, Is.EqualTo(before.Freight));
            Assert.That(after.Subtotal, Is.EqualTo(before.Subtotal));
            Assert.That(after.Lines.Select(l => l.ProductName).ToList(), Is.EqualTo(before.Lines.Select(l => l.ProductName).ToList()));
        }

        [Test, Basis("EV-ORD-203"), Basis("DEC-CMN-02")]
        public void OrdTfDelete_明細が無い受注も消える()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));

            OrdTfReturnValue rv = Delete(o, TestData.GetRowVersion(o));

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("共通仕様 9.1 節")]
        public void OrdTfDelete_行バージョンが違えばERR_CONFLICTでロールバック()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 5.00m);
            data.NewDetail(o, p1, 10.00m, 1, 0f);
            data.NewDetail(o, p2, 20.00m, 1, 0f);
            TestData.BumpOrder(o, 99.00m);   // 行バージョン = 2

            OrdTfReturnValue rv = Delete(o, 1);   // 古い値

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgConflict));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(2), "明細も消えない（ロールバック）");
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            Assert.That(Detail(o).Freight, Is.EqualTo(99.00m));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-NOTFOUND"), Basis("共通仕様 9.1 節")]
        public void OrdTfDelete_存在しない受注はERR_NOTFOUND()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = Delete(o, 1);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-NOTFOUND")]
        public void OrdTfDelete_消した受注をもう一度消すとERR_NOTFOUND()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));

            OrdTfReturnValue first = Delete(o, 1);
            OrdTfReturnValue second = Delete(o, 1);

            Assert.That(first.ErrorFlag, Is.False, "1 回目");
            Assert.That(second.ErrorFlag, Is.True, "2 回目");
            Assert.That(second.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        // ================================================================ 受注詳細（登録・編集。OrdTfEditInit・OrdTfCustomer・OrdTfProduct・OrdTfSave。EV-ORD-301〜308）
        // 仕様：docs/spec/test3-testfirst-OrdTfEdit-mvc-core-tests.md の 3 章。

        private const string MsgShipped = "出荷済の受注は編集できません。";
        private const string MsgDup = "同一商品の明細が重複しています。";
        private const string MsgNoLine = "明細を 1 行以上入力してください。";
        private const string MsgDiscontinued = "廃番商品は指定できません。";

        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        private static OrdTfReturnValue EditInit(string mode, int orderId = 0)
        {
            return Call("OrdTfEditInit", pv => { pv.Mode = mode; pv.OrderID = orderId; });
        }

        private static OrdTfReturnValue CustomerInfo(string customerId)
        {
            return Call("OrdTfCustomer", pv => pv.CustomerID = customerId);
        }

        private static OrdTfReturnValue ProductInfo(int productId)
        {
            return Call("OrdTfProduct", pv => pv.ProductID = productId);
        }

        /// <summary>保存。成功して採番された受注 ID は後始末のために記録する</summary>
        private OrdTfReturnValue Save(Action<OrdTfParameterValue> fill)
        {
            OrdTfReturnValue rv = Call("OrdTfSave", fill);
            if (rv.OrderID > 0) data.Track(rv.OrderID);
            return rv;
        }

        /// <summary>保存の共通の前提（顧客 K・担当者 E・配送業者 S・商品 P1・P2。ShipName の目印）</summary>
        private sealed class Ctx
        {
            public string K;
            public int E;
            public int S;
            public int P1;
            public int P2;
            public string Mark;
        }

        private Ctx NewCtx()
        {
            Ctx c = new Ctx();
            c.K = data.NewCustomer('K', phone: "03-1234-5678", address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            c.E = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            c.S = data.NewShipper();
            c.P1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 100);
            c.P2 = data.NewProduct(mark: 'B', unitPrice: 20.00m, unitsInStock: 100);
            c.Mark = data.NewMark();
            return c;
        }

        private static OrdTfSaveLine NewLine(int productId, string price, string discount, string quantity)
        {
            OrdTfSaveLine l = new OrdTfSaveLine();
            l.ProductIDText = productId.ToString(Inv);
            l.UnitPriceText = price;
            l.DiscountText = discount;
            l.QuantityText = quantity;
            return l;
        }

        /// <summary>有効な入力 V（登録）</summary>
        private static void Valid(Ctx c, OrdTfParameterValue pv)
        {
            pv.Mode = "new";
            pv.CustomerID = c.K;
            pv.EmployeeIDText = c.E.ToString(Inv);
            pv.OrderDateText = "2199/03/05";
            pv.RequiredDateText = "2199/04/01";
            pv.ShipViaText = c.S.ToString(Inv);
            pv.FreightText = "12.50";
            pv.ShipName = c.Mark;
            pv.ShipAddress = "4-5-6 Ginza";
            pv.ShipCity = "Chuo";
            pv.ShipRegion = "Tokyo";
            pv.ShipPostalCode = "104-0061";
            pv.ShipCountry = "Japan";
            pv.SaveLines = new List<OrdTfSaveLine> { NewLine(c.P1, "10.00", "0.15", "2") };
        }

        /// <summary>有効な入力 V から、指定した項目だけを変えて保存する（登録）</summary>
        private OrdTfReturnValue SaveV(Ctx c, Action<OrdTfParameterValue> change)
        {
            return Save(pv => { Valid(c, pv); change(pv); });
        }

        /// <summary>違反があれば DB を更新しない（登録）：OrderID = 0、顧客 K の受注 0 件、目印の出荷先の受注 0 件</summary>
        private static void AssertNothingSaved(Ctx c, OrdTfReturnValue rv, string shipNameMark = null)
        {
            Assert.That(rv.OrderID, Is.EqualTo(0), "検証の違反のとき OrderID は 0");
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0), "顧客 K の受注が入っていない");
            Assert.That(TestData.CountOrdersOfShipName(shipNameMark ?? c.Mark), Is.EqualTo(0), "目印の出荷先の受注が入っていない");
        }

        /// <summary>保存に成功し、受注が入ったこと（戻り値の OrderID &gt; 0 と、GetOrder で読めること）</summary>
        private static TestData.OrderRow AssertSaved(OrdTfReturnValue rv)
        {
            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.GreaterThan(0), "戻り値の OrderID > 0");
            TestData.OrderRow row = TestData.GetOrder(rv.OrderID);
            Assert.That(row, Is.Not.Null, "受注が入っている");
            return row;
        }

        // ---------------------------------------------------------------- 3.1 OrdTfEditInit

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I02")]
        public void OrdTfEditInit_顧客の選択肢()
        {
            string idSmall, idLarge;
            while (true)
            {
                string a = TestData.NewCustomerId();
                string b = TestData.NewCustomerId();
                if (a == b) continue;
                idSmall = string.CompareOrdinal(a, b) < 0 ? a : b;
                idLarge = idSmall == a ? b : a;
                break;
            }
            string k1 = data.NewCustomer('Z', idSmall);
            string k2 = data.NewCustomer('A', idLarge);

            OrdTfReturnValue rv = EditInit("new");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<OrdTfOption> opts = rv.CustomerOptions;
            Assert.That(opts.Count, Is.GreaterThan(0));
            Assert.That(opts[0].Value, Is.EqualTo(""));
            Assert.That(opts[0].Text, Is.EqualTo(""));
            Assert.That(opts.Count(o => o.Value == ""), Is.EqualTo(1));
            int i1 = opts.FindIndex(o => o.Value == k1);
            int i2 = opts.FindIndex(o => o.Value == k2);
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "K1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "K2 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(data.CustomerNames[k1]));
            Assert.That(opts[i2].Text, Is.EqualTo(data.CustomerNames[k2]));
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（K2 が K1 より前）");
        }

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I05")]
        public void OrdTfEditInit_担当者の選択肢()
        {
            string guid = Guid.NewGuid().ToString("N").Substring(0, 8);
            string lastXX = "TfX" + guid;
            string lastYY = "TfY" + guid;
            string g4 = guid.Substring(0, 4);
            string f1 = "C" + g4, f2 = "B" + g4, f3 = "A" + g4;
            int e1 = data.NewEmployee(lastXX, f1);
            int e2 = data.NewEmployee(lastXX, f2);
            int e3 = data.NewEmployee(lastYY, f3);

            OrdTfReturnValue rv = EditInit("new");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<OrdTfOption> opts = rv.EmployeeOptions;
            Assert.That(opts.Count, Is.GreaterThan(0));
            Assert.That(opts[0].Value, Is.EqualTo(""));
            Assert.That(opts[0].Text, Is.EqualTo(""));
            Assert.That(opts.Count(o => o.Value == ""), Is.EqualTo(1));
            int i1 = opts.FindIndex(o => o.Value == e1.ToString());
            int i2 = opts.FindIndex(o => o.Value == e2.ToString());
            int i3 = opts.FindIndex(o => o.Value == e3.ToString());
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "E1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "E2 が選択肢に含まれる");
            Assert.That(i3, Is.GreaterThanOrEqualTo(0), "E3 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(lastXX + " " + f1));
            Assert.That(opts[i2].Text, Is.EqualTo(lastXX + " " + f2));
            Assert.That(opts[i3].Text, Is.EqualTo(lastYY + " " + f3));
            Assert.That(i2, Is.LessThan(i1), "同じ姓は名の昇順（E2 が E1 より前）");
            Assert.That(i1, Is.LessThan(i3), "姓の昇順（E1 が E3 より前）");
        }

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I08")]
        public void OrdTfEditInit_配送業者の選択肢()
        {
            // S1 は ID が小さく会社名が大きい（会社名の昇順と ID の昇順が逆）
            int s1 = data.NewShipper(mark: 'Z');
            int s2 = data.NewShipper(mark: 'A');

            OrdTfReturnValue rv = EditInit("new");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<OrdTfOption> opts = rv.ShipperOptions;
            Assert.That(opts.Count, Is.GreaterThan(0));
            Assert.That(opts[0].Value, Is.EqualTo(""));
            Assert.That(opts[0].Text, Is.EqualTo(""));
            Assert.That(opts.Count(o => o.Value == ""), Is.EqualTo(1));
            int i1 = opts.FindIndex(o => o.Value == s1.ToString());
            int i2 = opts.FindIndex(o => o.Value == s2.ToString());
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "S1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "S2 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(data.ShipperNames[s1]));
            Assert.That(opts[i2].Text, Is.EqualTo(data.ShipperNames[s2]));
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（S2 が S1 より前）");
        }

        [Test, Basis("EV-ORD-301"), Basis("OD-T3")]
        public void OrdTfEditInit_商品の選択肢は廃番を除く()
        {
            int p1 = data.NewProduct(mark: 'Z');   // ID が小さく商品名が大きい
            int p2 = data.NewProduct(mark: 'A');
            int q = data.NewProduct(mark: 'M', discontinued: true);

            OrdTfReturnValue rv = EditInit("new");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<OrdTfOption> opts = rv.ProductOptions;
            Assert.That(opts.Count, Is.GreaterThan(0));
            Assert.That(opts[0].Value, Is.EqualTo(""));
            Assert.That(opts[0].Text, Is.EqualTo(""));
            Assert.That(opts.Count(o => o.Value == ""), Is.EqualTo(1));
            int i1 = opts.FindIndex(o => o.Value == p1.ToString());
            int i2 = opts.FindIndex(o => o.Value == p2.ToString());
            Assert.That(i1, Is.GreaterThanOrEqualTo(0), "P1 が選択肢に含まれる");
            Assert.That(i2, Is.GreaterThanOrEqualTo(0), "P2 が選択肢に含まれる");
            Assert.That(opts[i1].Text, Is.EqualTo(data.ProductNames[p1]));
            Assert.That(opts[i2].Text, Is.EqualTo(data.ProductNames[p2]));
            Assert.That(i2, Is.LessThan(i1), "商品名の昇順（P2 が P1 より前）");
            Assert.That(opts.Any(o => o.Value == q.ToString()), Is.False, "廃番の商品 Q を含まない");
        }

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I01"), Basis("SC-ORD-03-I15"), Basis("ORD-T6"), Basis("DEC-ORD-45")]
        public void OrdTfEditInit_編集の受注情報()
        {
            string k = data.NewCustomer('K', phone: "03-1234-5678", address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            int s = data.NewShipper();
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: D(2199, 3, 5), requiredDate: D(2199, 4, 1), shipVia: s, freight: 34.50m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.EditCustomerID, Is.EqualTo(k));
            Assert.That(rv.EditEmployeeID, Is.EqualTo(e));
            Assert.That(rv.EditShipVia, Is.EqualTo(s));
            Assert.That(rv.OrderDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(rv.RequiredDate, Is.EqualTo(D(2199, 4, 1)));
            Assert.That(rv.Freight, Is.EqualTo(34.50m));
            Assert.That(rv.ShipName, Is.EqualTo("ShipTo Co"));
            Assert.That(rv.ShipAddress, Is.EqualTo("4-5-6 Ginza"));
            Assert.That(rv.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(rv.ShipRegion, Is.EqualTo("Tokyo"));
            Assert.That(rv.ShipPostalCode, Is.EqualTo("104-0061"));
            Assert.That(rv.ShipCountry, Is.EqualTo("Japan"));
            Assert.That(rv.CustomerPhone, Is.EqualTo("03-1234-5678"));
            Assert.That(rv.RowVersion, Is.EqualTo(1));
            Assert.That(rv.CustomerAddress, Is.Not.Null);
            Assert.That(rv.CustomerAddress, Does.Match(@"A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp"), "区切りは期待にしない");
        }

        [Test, Basis("EV-ORD-301"), Basis("共通仕様 9.1 節")]
        public void OrdTfEditInit_編集の行バージョン()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 5));
            TestData.BumpOrder(o, 7.00m);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-301"), Basis("ORD-T1")]
        public void OrdTfEditInit_編集で顧客_担当者_配送業者が無い()
        {
            int p = data.NewProduct(mark: 'A');
            int o = data.NewOrder(freight: 0m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o), "受注が読めている");
            Assert.That(rv.EditCustomerID, Is.Null);
            Assert.That(rv.EditEmployeeID, Is.Null);
            Assert.That(rv.EditShipVia, Is.Null);
            Assert.That(rv.CustomerPhone, Is.Null.Or.Empty);
            Assert.That(rv.CustomerAddress, Is.Null.Or.Empty);
            Assert.That(rv.OrderDate, Is.Null);
            Assert.That(rv.RequiredDate, Is.Null);
        }

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I16"), Basis("SC-ORD-03-I17"), Basis("SC-ORD-03-I18"), Basis("OD-T4"), Basis("共通仕様 3 節")]
        public void OrdTfEditInit_編集の明細の項目と並びと金額()
        {
            int pa = data.NewProduct(mark: 'A', unitsInStock: 5);
            int pm = data.NewProduct(mark: 'M', unitsInStock: 17);
            int px = data.NewProduct(mark: 'X', unitsInStock: null);
            int o = data.NewOrder(orderDate: D(2199, 3, 5), freight: 34.50m);
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 12, 0.15f);
            int o2 = data.NewOrder(orderDate: D(2199, 3, 5));
            int p2 = data.NewProduct(mark: 'Q');
            data.NewDetail(o2, p2, 1.00m, 1, 0f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(3));
            Assert.That(rv.EditLines.Select(l => l.ProductID).ToList(), Is.EqualTo(new List<int> { pa, pm, px }), "商品名の昇順 A・M・X");
            Assert.That(rv.EditLines[0].ProductName, Is.EqualTo(data.ProductNames[pa]), "付記なし");
            Assert.That(rv.EditLines[0].UnitPrice, Is.EqualTo(100.00m));
            Assert.That(rv.EditLines[0].Discount, Is.EqualTo(0.15m));
            Assert.That(rv.EditLines[0].Quantity, Is.EqualTo(12));
            Assert.That(rv.EditLines[0].UnitsInStock, Is.EqualTo(5));
            Assert.That(rv.EditLines[1].UnitPrice, Is.EqualTo(50.00m));
            Assert.That(rv.EditLines[1].Discount, Is.EqualTo(0.25m));
            Assert.That(rv.EditLines[1].Quantity, Is.EqualTo(2));
            Assert.That(rv.EditLines[1].UnitsInStock, Is.EqualTo(17));
            Assert.That(rv.EditLines[2].UnitPrice, Is.EqualTo(20.00m));
            Assert.That(rv.EditLines[2].Discount, Is.EqualTo(0.05m));
            Assert.That(rv.EditLines[2].Quantity, Is.EqualTo(3));
            Assert.That(rv.EditLines[2].UnitsInStock, Is.Null);
            Assert.That(rv.EditLines.All(l => l.RowVersion == 1), Is.True);
            Assert.That(rv.Subtotal, Is.EqualTo(1152.00m));
            Assert.That(rv.Total, Is.EqualTo(1186.50m));
        }

        [Test, Basis("共通仕様 3 節"), Basis("OD-T4"), Basis("EV-ORD-301")]
        public void OrdTfEditInit_編集の明細金額は四捨五入して合算する()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'B');
            int o = data.NewOrder(orderDate: D(2199, 3, 5), freight: 10.00m);
            data.NewDetail(o, p1, 0.50m, 1, 0.15f);
            data.NewDetail(o, p2, 0.50m, 1, 0.15f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(2));
            Assert.That(rv.EditLines.All(l => l.UnitPrice == 0.50m && l.Discount == 0.15m && l.Quantity == 1), Is.True);
            Assert.That(rv.Subtotal, Is.EqualTo(0.86m), "0.425 を四捨五入して 0.43 ずつ");
            Assert.That(rv.Total, Is.EqualTo(10.86m));
        }

        [Test, Basis("共通仕様 3 節"), Basis("OD-T4"), Basis("EV-ORD-301")]
        public void OrdTfEditInit_編集の明細金額の丸めは数量を掛けた後()
        {
            int p = data.NewProduct(mark: 'A');
            int o = data.NewOrder(orderDate: D(2199, 3, 5), freight: 0m);
            data.NewDetail(o, p, 0.50m, 3, 0.15f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(1));
            Assert.That(rv.EditLines[0].Discount, Is.EqualTo(0.15m));
            Assert.That(rv.Subtotal, Is.EqualTo(1.28m), "0.425 × 3 = 1.275 を丸める（価格を先に丸めると 1.29）");
            Assert.That(rv.Total, Is.EqualTo(1.28m));
        }

        [Test, Basis("EV-ORD-301"), Basis("DEC-CMN-03"), Basis("共通仕様 4 節")]
        public void OrdTfEditInit_編集で送料がNULLなら0として足す()
        {
            int p = data.NewProduct(mark: 'A');
            int o = data.NewOrder(orderDate: D(2199, 3, 5), freight: null);
            data.NewDetail(o, p, 12.50m, 1, 0f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.Freight, Is.Null);
            Assert.That(rv.Subtotal, Is.EqualTo(12.50m));
            Assert.That(rv.Total, Is.EqualTo(12.50m));
        }
        [Test, Basis("EV-ORD-301")]
        public void OrdTfEditInit_編集の明細の行バージョン()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 5));
            data.NewDetail(o, pa, 10.00m, 1, 0f);
            data.NewDetail(o, pm, 20.00m, 1, 0f);
            TestData.BumpDetail(o, pm);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(2));
            Assert.That(rv.EditLines.Single(l => l.ProductID == pm).RowVersion, Is.EqualTo(2));
            Assert.That(rv.EditLines.Single(l => l.ProductID == pa).RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-301"), Basis("OD-T3")]
        public void OrdTfEditInit_廃番の既存明細は残し選択肢には無い()
        {
            int p = data.NewProduct(mark: 'A');
            int q = data.NewProduct(mark: 'B', discontinued: true);
            int o = data.NewOrder(orderDate: D(2199, 3, 5));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 20.00m, 1, 0f);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(2));
            Assert.That(rv.EditLines.Single(l => l.ProductID == q).Discontinued, Is.True);
            Assert.That(rv.EditLines.Single(l => l.ProductID == p).Discontinued, Is.False);
            Assert.That(rv.ProductOptions.Any(x => x.Value == q.ToString()), Is.False, "選択肢に Q を含まない");
            Assert.That(rv.ProductOptions.Any(x => x.Value == p.ToString()), Is.True, "選択肢に P を含む");
        }

        [Test, Basis("EV-ORD-301"), Basis("ERR-NOTFOUND")]
        public void OrdTfEditInit_編集で存在しない受注()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 5));
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        [Test, Basis("EV-ORD-301"), Basis("ORD-T4"), Basis("ERR-BIZ")]
        [TestCase("2001/01/01")]
        [TestCase("T")]
        public void OrdTfEditInit_編集で出荷済は編集させない(string shipped)
        {
            int o = data.NewOrder(orderDate: D(2001, 1, 1), shippedDate: Day(shipped));

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShipped));
        }

        // ---------------------------------------------------------------- 3.2 OrdTfCustomer

        [Test, Basis("EV-ORD-302"), Basis("SC-ORD-03-I03"), Basis("SC-ORD-03-I04"), Basis("DEC-ORD-45")]
        public void OrdTfCustomer_電話と住所()
        {
            string k = data.NewCustomer('K', phone: "03-1234-5678", address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");

            OrdTfReturnValue rv = CustomerInfo(k);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.CustomerPhone, Is.EqualTo("03-1234-5678"));
            Assert.That(rv.CustomerAddress, Is.Not.Null);
            Assert.That(rv.CustomerAddress, Does.Match(@"A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp"), "区切りは期待にしない");
        }

        [Test, Basis("EV-ORD-302"), Basis("ORD-T6")]
        public void OrdTfCustomer_出荷先の既定値()
        {
            string k = data.NewCustomer('K', phone: "03-1234-5678", address: "Addr 1", city: "City 1", region: "Reg 1", postalCode: "Post 1", country: "Ctry 1");

            OrdTfReturnValue rv = CustomerInfo(k);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipName, Is.EqualTo(data.CustomerNames[k]));
            Assert.That(rv.ShipAddress, Is.EqualTo("Addr 1"));
            Assert.That(rv.ShipCity, Is.EqualTo("City 1"));
            Assert.That(rv.ShipRegion, Is.EqualTo("Reg 1"));
            Assert.That(rv.ShipPostalCode, Is.EqualTo("Post 1"));
            Assert.That(rv.ShipCountry, Is.EqualTo("Ctry 1"));
        }

        [Test, Basis("EV-ORD-302"), Basis("共通仕様 4 節"), Basis("DEC-ORD-45")]
        public void OrdTfCustomer_空の要素は空()
        {
            string k0 = data.NewCustomer('K', address: "A1", city: "C1", region: null, postalCode: "", country: "Jp");
            string k2 = data.NewCustomer('K', address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");   // 空の要素だけが違う全要素ありの基準

            OrdTfReturnValue rv = CustomerInfo(k0);
            OrdTfReturnValue rv2 = CustomerInfo(k2);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipName, Is.EqualTo(data.CustomerNames[k0]), "顧客が読めている");
            Assert.That(rv.CustomerPhone, Is.Null.Or.Empty);
            Assert.That(rv.ShipRegion, Is.Null.Or.Empty);
            Assert.That(rv.ShipPostalCode, Is.Null.Or.Empty);
            Assert.That(rv.CustomerAddress, Is.Not.Null);
            Assert.That(rv2.ErrorFlag, Is.False, rv2.ErrorMessage);
            Assert.That(rv2.CustomerAddress, Is.Not.Null);
            // 区切りの文字は期待にしない（DEC-ORD-45）。要素が順に含まれ、空の要素の分の区切りが残らない
            int g0 = MaxGap(rv.CustomerAddress, "A1", "C1", "Jp");
            int g2 = MaxGap(rv2.CustomerAddress, "A1", "C1", "R1", "P1", "Jp");
            Assert.That(g0, Is.LessThanOrEqualTo(g2), "空の要素を詰める：K0=[" + rv.CustomerAddress + "] K2=[" + rv2.CustomerAddress + "]");
        }

        [Test, Basis("EV-ORD-302"), Basis("ERR-NOTFOUND")]
        public void OrdTfCustomer_存在しない顧客()
        {
            string k = TestData.NewCustomerId();

            OrdTfReturnValue rv = CustomerInfo(k);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        // ---------------------------------------------------------------- 3.3 OrdTfProduct

        [Test, Basis("EV-ORD-306"), Basis("OD-T2")]
        public void OrdTfProduct_単価と在庫()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m, unitsInStock: 7);

            OrdTfReturnValue rv = ProductInfo(p);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ProductName, Is.EqualTo(data.ProductNames[p]));
            Assert.That(rv.UnitPrice, Is.EqualTo(12.50m));
            Assert.That(rv.UnitsInStock, Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-306"), Basis("共通仕様 4 節")]
        public void OrdTfProduct_在庫がNULL()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m, unitsInStock: null);

            OrdTfReturnValue rv = ProductInfo(p);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ProductName, Is.EqualTo(data.ProductNames[p]), "商品が読めている");
            Assert.That(rv.UnitsInStock, Is.Null);
        }

        [Test, Basis("EV-ORD-306"), Basis("ERR-NOTFOUND"), Basis("VAL-EXISTS")]
        public void OrdTfProduct_存在しない商品()
        {
            int p = data.NewProduct(mark: 'A');
            data.DeleteProduct(p);

            OrdTfReturnValue rv = ProductInfo(p);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        // ---------------------------------------------------------------- 3.4 OrdTfSave の登録

        [Test, Basis("EV-ORD-308")]
        public void OrdTfSave_登録で受注と明細が入る()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine>
            {
                NewLine(c.P1, "10.00", "0.15", "2"),
                NewLine(c.P2, "20.00", "0", "1")
            });

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.CustomerID, Is.EqualTo(c.K));
            Assert.That(row.EmployeeID, Is.EqualTo(c.E));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 4, 1)));
            Assert.That(row.ShipVia, Is.EqualTo(c.S));
            Assert.That(row.Freight, Is.EqualTo(12.50m));
            Assert.That(row.ShipName, Is.EqualTo(c.Mark));
            Assert.That(row.ShipAddress, Is.EqualTo("4-5-6 Ginza"));
            Assert.That(row.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(row.ShipRegion, Is.EqualTo("Tokyo"));
            Assert.That(row.ShipPostalCode, Is.EqualTo("104-0061"));
            Assert.That(row.ShipCountry, Is.EqualTo("Japan"));
            Assert.That(row.RowVersion, Is.EqualTo(1));
            Assert.That(rv.RowVersion, Is.EqualTo(1));
            List<TestData.DetailRow> ds = TestData.GetDetails(rv.OrderID);
            Assert.That(ds.Count, Is.EqualTo(2));
            TestData.DetailRow d1 = ds.Single(d => d.ProductID == c.P1);
            TestData.DetailRow d2 = ds.Single(d => d.ProductID == c.P2);
            Assert.That(d1.UnitPrice, Is.EqualTo(10.00m));
            Assert.That(d1.Quantity, Is.EqualTo(2));
            Assert.That(d1.Discount, Is.EqualTo(0.15m));
            Assert.That(d2.UnitPrice, Is.EqualTo(20.00m));
            Assert.That(d2.Quantity, Is.EqualTo(1));
            Assert.That(d2.Discount, Is.EqualTo(0m));
            Assert.That(d1.RowVersion, Is.EqualTo(1));
            Assert.That(d2.RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-308")]
        public void OrdTfSave_登録の出荷日はNULL()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => { });

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.ShippedDate, Is.Null);
        }

        [Test, Basis("DEC-ORD-01")]
        public void OrdTfSave_登録で送料が空なら0()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.FreightText = "");

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.Freight, Is.EqualTo(0m), "NULL でなく 0");
        }

        [Test, Basis("EV-ORD-308"), Basis("SC-ORD-03-I07"), Basis("SC-ORD-03-I08"), Basis("DEC-ORD-36")]
        public void OrdTfSave_登録で要求納期_配送業者を省略できる()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                pv.RequiredDateText = "";
                pv.ShipViaText = "";
                pv.ShipName = "";
                pv.ShipAddress = "";
                pv.ShipCity = "";
                pv.ShipRegion = "";
                pv.ShipPostalCode = "";
                pv.ShipCountry = "";
            });

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.RequiredDate, Is.Null);
            Assert.That(row.ShipVia, Is.Null);
            Assert.That(row.ShipName, Is.Null, "空の出荷先は NULL（空文字でない）");
            Assert.That(row.ShipAddress, Is.Null);
            Assert.That(row.ShipCity, Is.Null);
            Assert.That(row.ShipRegion, Is.Null);
            Assert.That(row.ShipPostalCode, Is.Null);
            Assert.That(row.ShipCountry, Is.Null);
        }

        [Test, Basis("OD-T4"), Basis("共通仕様 3 節")]
        public void OrdTfSave_登録の明細の割引は端数も入る()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(c.P1, "100.00", "0.125", "1") });

            AssertSaved(rv);
            List<TestData.DetailRow> ds = TestData.GetDetails(rv.OrderID);
            Assert.That(ds.Count, Is.EqualTo(1));
            Assert.That(ds[0].Discount, Is.EqualTo(0.125m));
            Assert.That(ds[0].UnitPrice, Is.EqualTo(100.00m));
        }

        [Test, Basis("SC-ORD-03-I16"), Basis("EV-ORD-306"), Basis("EV-ORD-307")]
        public void OrdTfSave_在庫を超える数量でも保存できる()
        {
            Ctx c = NewCtx();
            int p = data.NewProduct(mark: 'S', unitPrice: 10.00m, unitsInStock: 5);

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(p, "10.00", "0", "6") });

            AssertSaved(rv);
            List<TestData.DetailRow> ds = TestData.GetDetails(rv.OrderID);
            Assert.That(ds.Count, Is.EqualTo(1));
            Assert.That(ds[0].Quantity, Is.EqualTo(6));
        }

        [Test, Basis("EV-ORD-308")]
        public void OrdTfSave_登録でほかの受注に触れない()
        {
            Ctx c = NewCtx();
            int o2 = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), freight: 3.00m);
            data.NewDetail(o2, c.P2, 20.00m, 1, 0f);
            TestData.BumpOrder(o2, 3.00m);

            OrdTfReturnValue rv = SaveV(c, pv => { });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.GreaterThan(0));
            Assert.That(rv.OrderID, Is.Not.EqualTo(o2));
            Assert.That(TestData.GetRowVersion(o2), Is.EqualTo(2));
            Assert.That(TestData.GetOrder(o2).Freight, Is.EqualTo(3.00m));
            Assert.That(TestData.GetDetails(o2).Count, Is.EqualTo(1));
        }

        // ---------------------------------------------------------------- 3.5 OrdTfSave の検証

        [Test, Basis("VAL-REQUIRED"), Basis("ORD-T1"), Basis("DEC-CMN-05")]
        [TestCase("CustomerID")]
        [TestCase("EmployeeID")]
        [TestCase("OrderDate")]
        public void OrdTfSave_必須の欠け(string field)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                if (field == "CustomerID") pv.CustomerID = "";
                if (field == "EmployeeID") pv.EmployeeIDText = "";
                if (field == "OrderDate") pv.OrderDateText = "";
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { field }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-REQUIRED"), Basis("EV-ORD-308"), Basis("DEC-ORD-43")]
        [TestCase("ProductID")]
        [TestCase("UnitPrice")]
        [TestCase("Discount")]
        [TestCase("Quantity")]
        public void OrdTfSave_明細の必須の欠け(string field)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                OrdTfSaveLine l = NewLine(c.P1, "10.00", "0.15", "2");
                if (field == "ProductID") l.ProductIDText = "";
                if (field == "UnitPrice") l.UnitPriceText = "";
                if (field == "Discount") l.DiscountText = "";
                if (field == "Quantity") l.QuantityText = "";
                pv.SaveLines = new List<OrdTfSaveLine> { l };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0]." + field }));
            Assert.That(rv.ErrorMessages, Is.Empty, "ORD-T5 に当たらない（商品が空の行も 1 行に数える）");
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-REQUIRED"), Basis("DEC-ORD-09"), Basis("DEC-ORD-29")]
        public void OrdTfSave_受注日の空白だけは必須の欠け()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.OrderDateText = "   ");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "OrderDate" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-09"), Basis("DEC-ORD-29"), Basis("DEC-CMN-05")]
        [TestCase("abc")]
        [TestCase("2199/1/5")]
        [TestCase("2199-01-05")]
        [TestCase("2199/02/30")]
        public void OrdTfSave_受注日の形式(string text)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.OrderDateText = text);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "OrderDate" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-29")]
        [TestCase("abc")]
        [TestCase("2199/1/5")]
        [TestCase("2199-01-05")]
        [TestCase("2199/02/30")]
        public void OrdTfSave_要求納期の形式(string text)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.RequiredDateText = text);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "RequiredDate" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-09"), Basis("DEC-ORD-29")]
        public void OrdTfSave_要求納期の空白だけは未指定()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.RequiredDateText = "   ");

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.RequiredDate, Is.Null);
        }

        [Test, Basis("VAL-DATE"), Basis("TableSchema Orders（datetime）")]
        [TestCase("1753/01/01", "")]
        [TestCase("2199/03/05", "9999/12/31")]
        public void OrdTfSave_日付の範囲の端は通る(string orderDate, string requiredDate)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => { pv.OrderDateText = orderDate; pv.RequiredDateText = requiredDate; });

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.OrderDate, Is.EqualTo(DateTime.ParseExact(orderDate, "yyyy/MM/dd", Inv)));
            if (requiredDate == "") Assert.That(row.RequiredDate, Is.Null);
            else Assert.That(row.RequiredDate, Is.EqualTo(DateTime.ParseExact(requiredDate, "yyyy/MM/dd", Inv)));
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-CMN-04"), Basis("DEC-ORD-31")]
        public void OrdTfSave_受注日が要求納期より後は関連チェック()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => { pv.OrderDateText = "2199/04/02"; pv.RequiredDateText = "2199/04/01"; });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.Empty, "関連チェックは項目に紐付けない");
            Assert.That(rv.ErrorMessages.Count, Is.EqualTo(1));
            Assert.That(rv.ErrorMessages[0], Is.Not.Null.And.Not.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("ORD-T3")]
        public void OrdTfSave_受注日と要求納期が同じ日は通る()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => { pv.OrderDateText = "2199/04/01"; pv.RequiredDateText = "2199/04/01"; });

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 4, 1)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 4, 1)));
        }

        [Test, Basis("VAL-NUMERIC"), Basis("EV-ORD-303")]
        [TestCase("-0.01")]
        [TestCase("abc")]
        public void OrdTfSave_送料の違反(string text)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.FreightText = text);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Freight" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-NUMERIC")]
        public void OrdTfSave_送料0は通る()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.FreightText = "0");

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(row.Freight, Is.EqualTo(0m));
        }

        [Test, Basis("VAL-NUMERIC"), Basis("EV-ORD-308")]
        [TestCase("-0.01", false)]
        [TestCase("abc", false)]
        [TestCase("0", true)]
        public void OrdTfSave_単価の違反と0(string text, bool ok)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(c.P1, text, "0.15", "2") });

            if (ok)
            {
                AssertSaved(rv);
                Assert.That(TestData.GetDetails(rv.OrderID).Single().UnitPrice, Is.EqualTo(0m));
            }
            else
            {
                Assert.That(rv.ErrorFlag, Is.True);
                Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0].UnitPrice" }));
                Assert.That(rv.ErrorMessages, Is.Empty);
                AssertNothingSaved(c, rv);
            }
        }

        [Test, Basis("VAL-NUMERIC")]
        [TestCase("-0.01", false)]
        [TestCase("1.01", false)]
        [TestCase("abc", false)]
        [TestCase("0", true)]
        [TestCase("1", true)]
        public void OrdTfSave_割引率の違反と境界0_1(string text, bool ok)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(c.P1, "10.00", text, "2") });

            if (ok)
            {
                AssertSaved(rv);
                Assert.That(TestData.GetDetails(rv.OrderID).Single().Discount, Is.EqualTo(decimal.Parse(text, Inv)));
            }
            else
            {
                Assert.That(rv.ErrorFlag, Is.True);
                Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0].Discount" }));
                Assert.That(rv.ErrorMessages, Is.Empty);
                AssertNothingSaved(c, rv);
            }
        }

        [Test, Basis("VAL-NUMERIC")]
        [TestCase("0", false)]
        [TestCase("-1", false)]
        [TestCase("1.5", false)]
        [TestCase("abc", false)]
        [TestCase("1", true)]
        public void OrdTfSave_数量の違反と境界1(string text, bool ok)
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(c.P1, "10.00", "0.15", text) });

            if (ok)
            {
                AssertSaved(rv);
                Assert.That(TestData.GetDetails(rv.OrderID).Single().Quantity, Is.EqualTo(1));
            }
            else
            {
                Assert.That(rv.ErrorFlag, Is.True);
                Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0].Quantity" }));
                Assert.That(rv.ErrorMessages, Is.Empty);
                AssertNothingSaved(c, rv);
            }
        }

        [Test, Basis("VAL-LENGTH"), Basis("TableSchema Orders")]
        [TestCase("ShipName", 40)]
        [TestCase("ShipAddress", 60)]
        [TestCase("ShipCity", 15)]
        [TestCase("ShipRegion", 15)]
        [TestCase("ShipPostalCode", 10)]
        [TestCase("ShipCountry", 15)]
        public void OrdTfSave_出荷先の桁数(string field, int max)
        {
            // 日本語の文字を含む。ShipName は "Tf" + GUID 8 桁 + 「あ」で 40 桁・41 桁に作る（他のケース・前の実行の残りと混ざらない）
            Func<int, string> make = n =>
            {
                string head = field == "ShipName" ? "Tf" + Guid.NewGuid().ToString("N").Substring(0, 8) : "";
                return head + new string('あ', n - head.Length);
            };
            string exact = make(max);
            string over = field == "ShipName" ? exact + "あ" : make(max + 1);
            Assert.That(exact.Length, Is.EqualTo(max));
            Assert.That(over.Length, Is.EqualTo(max + 1));
            Ctx c = NewCtx();
            data.TrackShipName(field == "ShipName" ? exact : c.Mark);
            Action<OrdTfParameterValue, string> set = (pv, v) =>
            {
                if (field == "ShipName") pv.ShipName = v;
                if (field == "ShipAddress") pv.ShipAddress = v;
                if (field == "ShipCity") pv.ShipCity = v;
                if (field == "ShipRegion") pv.ShipRegion = v;
                if (field == "ShipPostalCode") pv.ShipPostalCode = v;
                if (field == "ShipCountry") pv.ShipCountry = v;
            };

            // 41 桁（桁数 + 1）は違反：何も入らない
            OrdTfReturnValue bad = SaveV(c, pv => set(pv, over));
            Assert.That(bad.ErrorFlag, Is.True);
            Assert.That(bad.ErrorFields, Is.EquivalentTo(new[] { field }));
            Assert.That(bad.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, bad, field == "ShipName" ? over : null);

            // 桁数ちょうどは通る：保存された値が同じ
            OrdTfReturnValue ok = SaveV(c, pv => set(pv, exact));
            TestData.OrderRow row = AssertSaved(ok);
            string saved = field == "ShipName" ? row.ShipName : field == "ShipAddress" ? row.ShipAddress : field == "ShipCity" ? row.ShipCity
                : field == "ShipRegion" ? row.ShipRegion : field == "ShipPostalCode" ? row.ShipPostalCode : row.ShipCountry;
            Assert.That(saved, Is.EqualTo(exact));
        }

        [Test, Basis("VAL-EXISTS"), Basis("DEC-CMN-05")]
        [TestCase("CustomerID")]
        [TestCase("EmployeeID", "2147483647")]
        [TestCase("EmployeeID", "abc")]
        [TestCase("ShipVia", "2147483647")]
        [TestCase("ShipVia", "abc")]
        [TestCase("ProductID")]
        [TestCase("ProductID", "abc")]
        public void OrdTfSave_存在しない顧客_担当者_配送業者_商品(string field, string value = null)
        {
            Ctx c = NewCtx();
            int gone = data.NewProduct(mark: 'G');
            data.DeleteProduct(gone);

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                if (field == "CustomerID") pv.CustomerID = TestData.NewCustomerId();
                if (field == "EmployeeID") pv.EmployeeIDText = value;
                if (field == "ShipVia") pv.ShipViaText = value;
                if (field == "ProductID") pv.SaveLines = new List<OrdTfSaveLine> { NewLine(gone, "10.00", "0", "1") };
                if (field == "ProductID" && value != null) pv.SaveLines[0].ProductIDText = value;
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { field == "ProductID" ? "Lines[0].ProductID" : field }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("VAL-DUP"), Basis("OD-T1"), Basis("DEC-CMN-04")]
        public void OrdTfSave_商品の重複()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine>
            {
                NewLine(c.P1, "10.00", "0", "1"),
                NewLine(c.P1, "10.00", "0", "2")
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDup));
            Assert.That(rv.ErrorFields, Is.Empty);
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("ORD-T5"), Basis("ERR-BIZ")]
        public void OrdTfSave_明細が0行()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine>());

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgNoLine));
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("OD-T3"), Basis("ERR-BIZ")]
        public void OrdTfSave_新規の廃番商品は指定できない()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);

            OrdTfReturnValue rv = SaveV(c, pv => pv.SaveLines = new List<OrdTfSaveLine> { NewLine(q, "5.00", "0", "1") });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDiscontinued));
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("OD-T3"), Basis("EV-ORD-308"), Basis("ERR-BIZ"), Basis("DEC-ORD-49")]
        public void OrdTfSave_登録でOriginalProductIDを付けても新規の廃番商品は指定できない()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                OrdTfSaveLine l = NewLine(q, "5.00", "0", "1");
                l.OriginalProductID = q;      // 細工した入力：読み込み時の行だと名乗る（登録モードに読み込み時の行は無い）
                l.OriginalUnitPrice = 5.00m;
                l.OriginalDiscount = 0m;
                l.OriginalQuantity = 1;
                pv.SaveLines = new List<OrdTfSaveLine> { l };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDiscontinued));
            AssertNothingSaved(c, rv);
        }
        [Test, Basis("EV-ORD-308"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05")]
        public void OrdTfSave_違反は全部まとめて返す()
        {
            Ctx c = NewCtx();

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                pv.CustomerID = "";
                pv.OrderDateText = "2199/04/02";
                pv.RequiredDateText = "2199/04/01";
                pv.FreightText = "-1";
                pv.SaveLines = new List<OrdTfSaveLine>
                {
                    NewLine(c.P1, "10.00", "0", "0"),
                    NewLine(c.P1, "10.00", "0", "0")
                };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Does.Contain("CustomerID"));
            Assert.That(rv.ErrorFields, Does.Contain("Freight"));
            Assert.That(rv.ErrorFields, Does.Contain("Lines[0].Quantity"));
            Assert.That(rv.ErrorFields, Does.Contain("Lines[1].Quantity"));
            Assert.That(rv.ErrorMessages.Count, Is.EqualTo(2), "重複と関連チェックの 2 件");
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDup));
            AssertNothingSaved(c, rv);
        }

        // ---------------------------------------------------------------- 3.6 OrdTfSave の編集

        private sealed class Ln
        {
            public int P;
            public decimal Price;
            public float Disc;
            public short Qty;
        }

        private static Ln L(int p, decimal price, float disc, short qty)
        {
            return new Ln { P = p, Price = price, Disc = disc, Qty = qty };
        }

        /// <summary>編集用の受注 o（K・E・S、受注日 2199/03/05、送料 5.00、出荷日 NULL）と明細を作る</summary>
        private int NewEditOrder(Ctx c, params Ln[] lines)
        {
            int o = data.NewOrder(customerId: c.K, employeeId: c.E, orderDate: D(2199, 3, 5), requiredDate: D(2199, 4, 1), shipVia: c.S, freight: 5.00m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");
            foreach (Ln l in lines) data.NewDetail(o, l.P, l.Price, l.Qty, l.Disc);
            return o;
        }

        /// <summary>読み込み時のままの行（Original* を設定）</summary>
        private static OrdTfSaveLine Same(Ln l)
        {
            OrdTfSaveLine s = NewLine(l.P, l.Price.ToString(Inv), ((decimal)l.Disc).ToString(Inv), l.Qty.ToString(Inv));
            s.OriginalProductID = l.P;
            s.OriginalUnitPrice = l.Price;
            s.OriginalDiscount = (decimal)l.Disc;
            s.OriginalQuantity = l.Qty;
            return s;
        }

        /// <summary>編集の入力（読み込んだ状態のまま）。change で一部を変える</summary>
        private OrdTfReturnValue SaveEdit(Ctx c, int orderId, int rowVersion, Ln[] loaded, Action<OrdTfParameterValue> change)
        {
            return Save(pv =>
            {
                pv.Mode = "edit";
                pv.OrderID = orderId;
                pv.RowVersion = rowVersion;
                pv.CustomerID = c.K;
                pv.EmployeeIDText = c.E.ToString(Inv);
                pv.OrderDateText = "2199/03/05";
                pv.RequiredDateText = "2199/04/01";
                pv.ShipViaText = c.S.ToString(Inv);
                pv.FreightText = "5.00";
                pv.ShipName = "ShipTo Co";
                pv.ShipAddress = "4-5-6 Ginza";
                pv.ShipCity = "Chuo";
                pv.ShipRegion = "Tokyo";
                pv.ShipPostalCode = "104-0061";
                pv.ShipCountry = "Japan";
                pv.SaveLines = loaded.Select(Same).ToList();
                pv.DeletedProductIDs = new List<int>();
                change(pv);
            });
        }

        [Test, Basis("EV-ORD-308"), Basis("共通仕様 9.1 節")]
        public void OrdTfSave_編集で受注の項目が更新される()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            int e2 = data.NewEmployee(TestData.NewLastName('G'), TestData.NewFirstName('H'));
            int s2 = data.NewShipper();

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.OrderDateText = "2199/03/06";
                pv.RequiredDateText = "2199/05/01";
                pv.EmployeeIDText = e2.ToString();
                pv.ShipViaText = s2.ToString();
                pv.FreightText = "9.25";
                pv.ShipName = "Other Co";
                pv.ShipAddress = "1-2-3 Umeda";
                pv.ShipCity = "Osaka";
                pv.ShipRegion = "Kansai";
                pv.ShipPostalCode = "530-0001";
                pv.ShipCountry = "Japan2";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.RowVersion, Is.EqualTo(2));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(row.CustomerID, Is.EqualTo(c.K));
            Assert.That(row.EmployeeID, Is.EqualTo(e2));
            Assert.That(row.ShipVia, Is.EqualTo(s2));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 6)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 5, 1)));
            Assert.That(row.Freight, Is.EqualTo(9.25m));
            Assert.That(row.ShipName, Is.EqualTo("Other Co"));
            Assert.That(row.ShipAddress, Is.EqualTo("1-2-3 Umeda"));
            Assert.That(row.ShipCity, Is.EqualTo("Osaka"));
            Assert.That(row.ShipRegion, Is.EqualTo("Kansai"));
            Assert.That(row.ShipPostalCode, Is.EqualTo("530-0001"));
            Assert.That(row.ShipCountry, Is.EqualTo("Japan2"));
            Assert.That(row.ShippedDate, Is.Null, "付随の期待：ShippedDate を NULL で SET する実装は検出しない");
        }

        [Test, Basis("DEC-ORD-36"), Basis("EV-ORD-308")]
        public void OrdTfSave_編集で空にした出荷先_要求納期_配送業者はNULLになる()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                pv.RequiredDateText = "";
                pv.ShipViaText = "";
                pv.ShipName = "";
                pv.ShipAddress = "";
                pv.ShipCity = "";
                pv.ShipRegion = "";
                pv.ShipPostalCode = "";
                pv.ShipCountry = "";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.RowVersion, Is.EqualTo(2), "保存された");
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.RequiredDate, Is.Null);
            Assert.That(row.ShipVia, Is.Null);
            Assert.That(row.ShipName, Is.Null);
            Assert.That(row.ShipAddress, Is.Null);
            Assert.That(row.ShipCity, Is.Null);
            Assert.That(row.ShipRegion, Is.Null);
            Assert.That(row.ShipPostalCode, Is.Null);
            Assert.That(row.ShipCountry, Is.Null);
        }

        [Test, Basis("EV-ORD-308")]
        public void OrdTfSave_編集でほかの受注に触れない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            int o2 = NewEditOrder(c, L(c.P2, 20.00m, 0f, 1));
            decimal before = TestData.GetOrder(o2).Freight.Value;
            int e2 = data.NewEmployee(TestData.NewLastName('G'), TestData.NewFirstName('H'));
            int s2 = data.NewShipper();

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                pv.OrderDateText = "2199/03/06";
                pv.RequiredDateText = "2199/05/01";
                pv.EmployeeIDText = e2.ToString();
                pv.ShipViaText = s2.ToString();
                pv.FreightText = "9.25";
                pv.ShipName = "Other Co";
                pv.ShipAddress = "1-2-3 Umeda";
                pv.ShipCity = "Osaka";
                pv.ShipRegion = "Kansai";
                pv.ShipPostalCode = "530-0001";
                pv.ShipCountry = "Japan2";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.RowVersion, Is.EqualTo(2), "保存された");
            Assert.That(TestData.GetRowVersion(o2), Is.EqualTo(1));
            Assert.That(TestData.GetOrder(o2).Freight, Is.EqualTo(before));
            Assert.That(TestData.GetDetails(o2).Count, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で明細を行ごとに適用する()
        {
            Ctx c = NewCtx();
            int px = data.NewProduct(mark: 'X', unitPrice: 20.00m);
            int pn = data.NewProduct(mark: 'N', unitPrice: 30.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2), x = L(px, 20.00m, 0.05f, 3);
            int o = NewEditOrder(c, a, m, x);
            TestData.BumpDetail(o, a.P);   // A の行バージョン 2（受注は変えない）。画面を開いた後の状態

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m, x }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine>
                {
                    Same(a),
                    NewLine(m.P, "50.00", "0.5", "5"),   // M：数量 2 → 5、割引 0.25 → 0.5
                    NewLine(pn, "30.00", "0", "4")       // N：足した行
                };
                pv.SaveLines[1].OriginalProductID = m.P;
                pv.SaveLines[1].OriginalUnitPrice = 50.00m;
                pv.SaveLines[1].OriginalDiscount = 0.25m;
                pv.SaveLines[1].OriginalQuantity = 2;
                pv.DeletedProductIDs = new List<int> { px };   // X：削除
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Select(d => d.ProductID).OrderBy(i => i).ToList(), Is.EqualTo(new List<int> { a.P, m.P, pn }.OrderBy(i => i).ToList()), "A・M・N");
            Assert.That(ds.Single(d => d.ProductID == a.P).RowVersion, Is.EqualTo(2), "変更の無い行に触れない（全削除・再登録でない）");
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.Quantity, Is.EqualTo(5));
            Assert.That(dm.Discount, Is.EqualTo(0.5m));
            Assert.That(dm.UnitPrice, Is.EqualTo(50.00m));
            Assert.That(dm.RowVersion, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == pn).RowVersion, Is.EqualTo(1));
            Assert.That(ds.Any(d => d.ProductID == px), Is.False, "X が無い");
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で単価だけ変えた行も更新される()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.SaveLines[0].UnitPriceText = "99.99");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.DetailRow d = TestData.GetDetails(o).Single(x => x.ProductID == a.P);
            Assert.That(d.UnitPrice, Is.EqualTo(99.99m));
            Assert.That(d.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で商品を変えた行は削除して挿入する()
        {
            Ctx c = NewCtx();
            int pn = data.NewProduct(mark: 'N', unitPrice: 30.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.SaveLines[0].ProductIDText = pn.ToString();   // A の行の商品を N に（OriginalProductID は A のまま）
                pv.SaveLines[0].UnitPriceText = "30.00";
                pv.SaveLines[0].QuantityText = "7";
                pv.SaveLines[0].DiscountText = "0";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Any(d => d.ProductID == a.P), Is.False, "A が無い");
            TestData.DetailRow dn = ds.Single(d => d.ProductID == pn);
            Assert.That(dn.UnitPrice, Is.EqualTo(30.00m));
            Assert.That(dn.Quantity, Is.EqualTo(7));
            Assert.That(dn.RowVersion, Is.EqualTo(1));
            Assert.That(ds.Single(d => d.ProductID == m.P).Quantity, Is.EqualTo(2), "M は変わらない");
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で2行の商品を入れ替える()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.SaveLines[0].ProductIDText = m.P.ToString();   // 1 行目（元 A）を M に
                pv.SaveLines[1].ProductIDText = a.P.ToString();   // 2 行目（元 M）を A に
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            TestData.DetailRow da = ds.Single(d => d.ProductID == a.P);
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(da.UnitPrice, Is.EqualTo(50.00m), "A に 2 行目の入力値");
            Assert.That(da.Quantity, Is.EqualTo(2));
            Assert.That(dm.UnitPrice, Is.EqualTo(100.00m), "M に 1 行目の入力値");
            Assert.That(dm.Quantity, Is.EqualTo(12));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で削除した行の商品を別の行に付け替える()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine> { Same(m) };
                pv.SaveLines[0].ProductIDText = a.P.ToString();   // M の行の商品を A に
                pv.DeletedProductIDs = new List<int> { a.P };     // A の行を削除
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(1));
            Assert.That(ds[0].ProductID, Is.EqualTo(a.P));
            Assert.That(ds[0].UnitPrice, Is.EqualTo(50.00m), "M の行の入力値");
            Assert.That(ds[0].Quantity, Is.EqualTo(2));
        }

        [Test, Basis("OD-T3")]
        public void OrdTfSave_編集で既存の廃番商品の行は残せる()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);
            Ln lq = L(q, 5.00m, 0f, 2), lp = L(c.P1, 10.00m, 0f, 1);
            int o = NewEditOrder(c, lq, lp);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { lq, lp }, pv => pv.SaveLines[1].QuantityText = "9");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == q).RowVersion, Is.EqualTo(1), "Q の行は変えていない");
            Assert.That(ds.Single(d => d.ProductID == c.P1).Quantity, Is.EqualTo(9));
        }

        [Test, Basis("OD-T3")]
        public void OrdTfSave_編集で既存の廃番商品の行は値を変えても保存できる()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);
            Ln lq = L(q, 5.00m, 0f, 2);
            int o = NewEditOrder(c, lq);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { lq }, pv => pv.SaveLines[0].QuantityText = "3");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.DetailRow d = TestData.GetDetails(o).Single(x => x.ProductID == q);
            Assert.That(d.Quantity, Is.EqualTo(3));
            Assert.That(d.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("OD-T3"), Basis("ERR-BIZ")]
        public void OrdTfSave_編集で新規に廃番商品は足せない()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.SaveLines.Add(NewLine(q, "5.00", "0", "1")));

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDiscontinued));
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToList(), Is.EqualTo(new List<int> { a.P }));
        }

        [Test, Basis("OD-T3"), Basis("EV-ORD-308"), Basis("ERR-BIZ"), Basis("DEC-ORD-49")]
        public void OrdTfSave_編集で読み込み時に無かった行にOriginalProductIDを付けても廃番商品は足せない()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);   // Q の明細は無い

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                OrdTfSaveLine l = NewLine(q, "5.00", "0", "1");
                l.OriginalProductID = q;      // 細工した入力：読み込み時の行だと名乗る（DB に (o, Q) の明細は無い）
                l.OriginalUnitPrice = 5.00m;
                l.OriginalDiscount = 0m;
                l.OriginalQuantity = 1;
                pv.SaveLines.Add(l);
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDiscontinued));
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToList(), Is.EqualTo(new List<int> { a.P }), "Q の行は入らない");
        }

        [Test, Basis("VAL-REQUIRED"), Basis("ORD-T1"), Basis("EV-ORD-308"), Basis("DEC-CMN-05"), Basis("DEC-ORD-48")]
        [TestCase("CustomerID")]
        [TestCase("EmployeeID")]
        [TestCase("OrderDate")]
        public void OrdTfSave_編集でも必須の欠けは違反(string field)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                if (field == "CustomerID") pv.CustomerID = "";
                if (field == "EmployeeID") pv.EmployeeIDText = "";
                if (field == "OrderDate") pv.OrderDateText = "";
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { field }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            Assert.That(rv.OrderID, Is.EqualTo(0), "検証の違反のとき OrderID は 0");
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.RowVersion, Is.EqualTo(1));
            Assert.That(row.CustomerID, Is.EqualTo(c.K));
            Assert.That(row.EmployeeID, Is.EqualTo(c.E));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(1));
        }

        [Test, Basis("VAL-REQUIRED"), Basis("VAL-EXISTS"), Basis("EV-ORD-308"), Basis("DEC-ORD-49")]
        [TestCase(null)]
        [TestCase("abc")]
        public void OrdTfSave_編集で読み込み時の行の商品を空や不正にしても検証は外れない(string text)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.SaveLines[0].ProductIDText = text);   // OriginalProductID = A のまま

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0].ProductID" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(1));
            Assert.That(ds[0].ProductID, Is.EqualTo(a.P));
            Assert.That(ds[0].Quantity, Is.EqualTo(12));
        }
        [Test, Basis("ORD-T5"), Basis("EV-ORD-308"), Basis("DEC-ORD-49")]
        [TestCase(false)]
        [TestCase(true)]
        public void OrdTfSave_編集で削除の印と同じ商品の行を残しても明細は1行以上残る(bool changeQuantity)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                if (changeQuantity) pv.SaveLines[0].QuantityText = "13";
                pv.DeletedProductIDs = new List<int> { a.P };   // 同じ商品を、残す行と削除の印の両方に指定する細工した入力
            });

            // ErrorFlag の真偽は期待にしない（エラーにして DB を変えない、または削除の印を無視して行を残す）。明細は 0 行にならない
            Assert.That(TestData.GetDetails(o).Count, Is.GreaterThanOrEqualTo(1), "明細が 0 行にならない（ORD-T5）");
            if (rv.ErrorFlag)
            {
                Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
                TestData.DetailRow d = TestData.GetDetails(o).Single();
                Assert.That(d.ProductID, Is.EqualTo(a.P));
                Assert.That(d.Quantity, Is.EqualTo(12), "保存の前と同じ");
            }
        }
        [Test, Basis("ORD-T5"), Basis("ERR-BIZ")]
        public void OrdTfSave_編集で全明細を削除はできない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine>();
                pv.DeletedProductIDs = new List<int> { a.P };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgNoLine));
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(1), "明細 A が残る");
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-CONFLICT")]
        public void OrdTfSave_編集で行バージョンが違えばERR_CONFLICTでロールバック()
        {
            Ctx c = NewCtx();
            int px = data.NewProduct(mark: 'X', unitPrice: 20.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            TestData.BumpOrder(o, 99.00m);   // 行バージョン = 2

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine> { Same(m), NewLine(px, "20.00", "0", "1") };
                pv.SaveLines[0].QuantityText = "9";   // M の数量を変える
                pv.DeletedProductIDs = new List<int> { a.P };   // A を削除
                pv.FreightText = "1.00";
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgConflict));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Select(d => d.ProductID).OrderBy(i => i).ToList(), Is.EqualTo(new List<int> { a.P, m.P }.OrderBy(i => i).ToList()), "A・M のまま（X は無い）");
            Assert.That(ds.Single(d => d.ProductID == m.P).Quantity, Is.EqualTo(2), "M の数量も元のまま（ロールバック）");
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(99.00m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-NOTFOUND"), Basis("共通仕様 9.1 節")]
        public void OrdTfSave_編集で存在しない受注はERR_NOTFOUND()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => { });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound), "CONFLICT の文言ではない");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-VALIDATION"), Basis("ERR-NOTFOUND")]
        public void OrdTfSave_編集で消された受注でも検証の違反が先に返る()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "-1");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Freight" }), "検証の違反が先（手順 1）");
            Assert.That(rv.ErrorMessage, Is.Not.EqualTo(MsgNotFound), "ERR-NOTFOUND の文言ではない");
        }
        [Test, Basis("EV-ORD-308"), Basis("ERR-VALIDATION")]
        public void OrdTfSave_編集の検証エラーでは何も更新しない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            // 入力の並びは M の行が 2 行目になるよう A・M の順
            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.FreightText = "-1";
                pv.SaveLines[1].QuantityText = "0";
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Freight", "Lines[1].Quantity" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.RowVersion, Is.EqualTo(1));
            Assert.That(row.Freight, Is.EqualTo(5.00m));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == m.P).Quantity, Is.EqualTo(2));
        }

        [Test, Basis("共通仕様 9.1 節"), Basis("ERR-CONFLICT")]
        public void OrdTfSave_編集で保存の後は古い行バージョンで保存できない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue r1 = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "6.00");
            OrdTfReturnValue r2 = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "7.00");
            OrdTfReturnValue r3 = SaveEdit(c, o, r1.RowVersion, new[] { a }, pv => pv.FreightText = "8.00");

            Assert.That(r1.ErrorFlag, Is.False, "(1) " + r1.ErrorMessage);
            Assert.That(r1.RowVersion, Is.EqualTo(2), "(1)");
            Assert.That(r2.ErrorFlag, Is.True, "(2)");
            Assert.That(r2.ErrorMessage, Is.EqualTo(MsgConflict), "(2)");
            Assert.That(r3.ErrorFlag, Is.False, "(3) " + r3.ErrorMessage);
            Assert.That(r3.RowVersion, Is.EqualTo(3), "(3)");
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で他の受注の同じ商品の明細に触れない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            int o2 = NewEditOrder(c, a);
            int pm = data.NewProduct(mark: 'M', unitPrice: 20.00m);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                pv.SaveLines[0].QuantityText = "13";
                pv.SaveLines.Add(NewLine(pm, "20.00", "0", "1"));
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetDetails(o).Single(d => d.ProductID == a.P).Quantity, Is.EqualTo(13), "o の A は更新された");
            TestData.DetailRow d2 = TestData.GetDetails(o2).Single(d => d.ProductID == a.P);
            Assert.That(d2.Quantity, Is.EqualTo(12));
            Assert.That(d2.RowVersion, Is.EqualTo(1));
        }

        // ================================================================ 出荷ステータス更新ダイアログ（OrdTfShip。EV-ORD-401〜403）
        // 仕様：docs/spec/test3-testfirst-OrdTfShip-mvc-core-tests.md の 3 章。

        private const string MsgShort = "在庫が不足しています：";
        private const string MsgNotShipped = "この受注は出荷されていません。";
        private const string MsgShipDateBeforeOrder = "出荷日は受注日以降を指定してください。";

        /// <summary>出荷の共通の前提（顧客 K・配送業者 S0・S1・商品 P1・P2）</summary>
        private sealed class ShipCtx
        {
            public string K;
            public int S0;
            public int S1;
            public int P1;
            public int P2;
            public string Mark;
        }

        private ShipCtx NewShipCtx(int p1Stock = 10, int p2Stock = 7)
        {
            ShipCtx c = new ShipCtx();
            c.K = data.NewCustomer('K');
            c.S0 = data.NewShipper(mark: 'A');
            c.S1 = data.NewShipper(mark: 'B');
            c.P1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: p1Stock);
            c.P2 = data.NewProduct(mark: 'B', unitPrice: 20.00m, unitsInStock: p2Stock);
            c.Mark = data.NewMark();
            return c;
        }

        /// <summary>Sc（未出荷）／Sh（出荷済）の受注 o。受注日 2199/03/01・要求納期 2199/12/31・配送業者 S0・送料 5.00・Ship* に値。明細は P1 数量 3・P2 数量 2</summary>
        private int NewShipOrder(ShipCtx c, bool shipped, decimal? freight = 5.00m)
        {
            int o = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31),
                shippedDate: shipped ? D(2199, 3, 5) : (DateTime?)null, shipVia: c.S0, freight: freight,
                shipName: c.Mark + "N", shipAddress: "SA", shipCity: "SC", shipRegion: "SR", shipPostalCode: "SP", shipCountry: "SY");
            data.NewDetail(o, c.P1, 10.00m, 3, 0f);
            data.NewDetail(o, c.P2, 20.00m, 2, 0f);
            return o;
        }

        private static OrdTfReturnValue ShipInit(int o)
        {
            return Call("OrdTfShipInit", pv => pv.OrderID = o);
        }

        /// <summary>V（確定の有効な入力）：RowVersion = 1・DisplayedShipped = false・出荷日 2199/03/10・配送業者 S1・送料 12.50</summary>
        private static void ValidShip(ShipCtx c, int o, OrdTfParameterValue pv)
        {
            pv.OrderID = o;
            pv.RowVersion = 1;
            pv.DisplayedShipped = false;
            pv.ShippedDateText = "2199/03/10";
            pv.ShipViaText = c.S1.ToString(Inv);
            pv.FreightText = "12.50";
        }

        private static OrdTfReturnValue ShipSave(ShipCtx c, int o, Action<OrdTfParameterValue> change = null)
        {
            return Call("OrdTfShipSave", pv =>
            {
                ValidShip(c, o, pv);
                if (change != null) change(pv);
            });
        }

        private static OrdTfReturnValue ShipCancel(int o, int rowVersion)
        {
            return Call("OrdTfShipCancel", pv => { pv.OrderID = o; pv.RowVersion = rowVersion; });
        }

        /// <summary>受注 o と商品の状態（AssertUntouched 用）</summary>
        private sealed class ShipSnap
        {
            public TestData.OrderRow Order;
            public Dictionary<int, int?> Stock = new Dictionary<int, int?>();
            public Dictionary<int, int> ProductRv = new Dictionary<int, int>();
        }

        private static ShipSnap Snap(int o, params int[] products)
        {
            ShipSnap s = new ShipSnap();
            s.Order = TestData.GetOrder(o);
            foreach (int p in products)
            {
                s.Stock[p] = TestData.GetUnitsInStock(p);
                s.ProductRv[p] = TestData.GetProductRowVersion(p);
            }
            return s;
        }

        /// <summary>呼ぶ前と同じ（出荷日・配送業者・送料・行バージョン、商品の在庫と行バージョン）</summary>
        private static void AssertUntouched(ShipSnap before, int o, params int[] products)
        {
            ShipSnap after = Snap(o, products);
            Assert.That(after.Order.ShippedDate, Is.EqualTo(before.Order.ShippedDate), "ShippedDate");
            Assert.That(after.Order.ShipVia, Is.EqualTo(before.Order.ShipVia), "ShipVia");
            Assert.That(after.Order.Freight, Is.EqualTo(before.Order.Freight), "Freight");
            Assert.That(after.Order.RowVersion, Is.EqualTo(before.Order.RowVersion), "Orders.RowVersion");
            foreach (int p in products)
            {
                Assert.That(after.Stock[p], Is.EqualTo(before.Stock[p]), "在庫 " + p);
                Assert.That(after.ProductRv[p], Is.EqualTo(before.ProductRv[p]), "Products.RowVersion " + p);
            }
        }

        // ---------------------------------------------------------------- 3.1 OrdTfShipInit（EV-ORD-401）

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I01"), Basis("SC-ORD-04-I02"), Basis("SC-ORD-04-I03"), Basis("SC-ORD-04-I04")]
        public void OrdTfShipInit_未出荷の受注情報()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.CustomerName, Is.EqualTo(data.CustomerNames[c.K]));
            Assert.That(rv.Status, Is.EqualTo("未出荷"));
            Assert.That(rv.RequiredDate, Is.EqualTo(D(2199, 12, 31)));
            Assert.That(rv.ShipIsShipped, Is.False);
        }

        [TestCase("2001/01/01", null, "納期遅延")]
        [TestCase("2199/12/31", null, "未出荷")]
        [TestCase(null, null, "未出荷")]
        [TestCase("2199/06/01", "2199/06/02", "納期遅延")]
        [TestCase("2199/06/02", "2199/06/01", "出荷済")]
        [TestCase("2199/06/01", "2199/06/01", "出荷済")]
        [TestCase(null, "2001/01/01", "出荷済")]
        [TestCase("T", null, "未出荷")]
        [TestCase("T-1", null, "納期遅延")]
        [TestCase("2001/01/01 00:00", "2001/01/01 15:30", "出荷済")]
        [TestCase("2001/01/01 15:30", "2001/01/01 10:00", "出荷済")]
        [TestCase("2001/01/01 15:30", "2001/01/02 00:00", "納期遅延")]
        [TestCase("T 15:30", null, "未出荷")]
        [TestCase("T-1 15:30", null, "納期遅延")]
        [Basis("EV-ORD-401"), Basis("状況の判定"), Basis("ORD-T7"), Basis("SC-ORD-04-I03"), Basis("DEC-ORD-27")]
        public void OrdTfShipInit_状況の判定(string required, string shipped, string expected)
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: Day(required), shippedDate: Day(shipped));

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.Status, Is.EqualTo(expected));
            Assert.That(rv.ShipIsShipped, Is.EqualTo(shipped != null));
        }

        [Test, Basis("EV-ORD-401"), Basis("ORD-T1"), Basis("共通仕様 4 節（空値）")]
        public void OrdTfShipInit_顧客が無い受注も表示できる()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31));

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.Status, Is.EqualTo("未出荷"));
            Assert.That(rv.CustomerName, Is.Null.Or.Empty);
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I05")]
        public void OrdTfShipInit_未出荷の出荷日は当日()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipDate, Is.EqualTo(DateTime.Today));
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07")]
        public void OrdTfShipInit_未出荷の配送業者と送料は受注の値()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false, 12.50m);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipViaID, Is.EqualTo(c.S0));
            Assert.That(rv.Freight, Is.EqualTo(12.50m));
        }

        [Test, Basis("EV-ORD-401")]
        public void OrdTfShipInit_未出荷で配送業者が未設定なら未選択()
        {
            int p = data.NewProduct(unitsInStock: 5);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31));
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.ShipIsShipped, Is.False);
            Assert.That(rv.ShipViaID, Is.Null);
        }

        [Test, Basis("EV-ORD-401"), Basis("共通仕様 4 節（NULL は空）")]
        public void OrdTfShipInit_送料がNULLなら空()
        {
            int p = data.NewProduct(unitsInStock: 5);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31), freight: null);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.ShipIsShipped, Is.False);
            Assert.That(rv.Freight, Is.Null);
        }

        private static OrdTfShipStockLine StockLineOf(OrdTfReturnValue rv, string productName)
        {
            return rv.StockLines.Single(l => l.ProductName == productName);
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I08")]
        public void OrdTfShipInit_内訳の項目と強調()
        {
            ShipCtx c = NewShipCtx(10, 1);
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.StockLines.Count, Is.EqualTo(2));
            OrdTfShipStockLine a = StockLineOf(rv, data.ProductNames[c.P1]);
            OrdTfShipStockLine b = StockLineOf(rv, data.ProductNames[c.P2]);
            Assert.That(a.Quantity, Is.EqualTo(3));
            Assert.That(a.UnitsInStock, Is.EqualTo(10));
            Assert.That(a.Short, Is.False);
            Assert.That(b.Quantity, Is.EqualTo(2));
            Assert.That(b.UnitsInStock, Is.EqualTo(1));
            Assert.That(b.Short, Is.True);
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I08")]
        public void OrdTfShipInit_内訳の強調の境界()
        {
            int a = data.NewProduct(mark: 'A', unitsInStock: 3);
            int b = data.NewProduct(mark: 'B', unitsInStock: 3);
            int c = data.NewProduct(mark: 'C', unitsInStock: 3);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31));
            data.NewDetail(o, a, 10.00m, 3, 0f);
            data.NewDetail(o, b, 10.00m, 4, 0f);
            data.NewDetail(o, c, 10.00m, 2, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.StockLines.Count, Is.EqualTo(3));
            Assert.That(StockLineOf(rv, data.ProductNames[a]).Short, Is.False, "ちょうどは強調しない");
            Assert.That(StockLineOf(rv, data.ProductNames[b]).Short, Is.True);
            Assert.That(StockLineOf(rv, data.ProductNames[c]).Short, Is.False);
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I08")]
        public void OrdTfShipInit_内訳は当該受注の明細だけ()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            int r = data.NewProduct(mark: 'R', unitsInStock: 4);
            int o2 = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1));
            data.NewDetail(o2, r, 10.00m, 1, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.StockLines.Count, Is.EqualTo(2));
            Assert.That(rv.StockLines.Any(l => l.ProductName == data.ProductNames[r]), Is.False);
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I08"), Basis("共通仕様 4 節（NULL は空）"), Basis("DEC-ORD-62")]
        public void OrdTfShipInit_内訳の在庫がNULLなら空()
        {
            int p = data.NewProduct(mark: 'P', unitsInStock: null);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31));
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.StockLines.Count, Is.EqualTo(1));
            Assert.That(rv.StockLines[0].UnitsInStock, Is.Null);
        }

        [Test, Basis("EV-ORD-401"), Basis("DEC-ORD-77"), Basis("DEC-ORD-73")]
        public void OrdTfShipInit_商品マスタに無い明細は内訳に出す()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            data.NewDetail(o, z, 10.00m, 5, 0f);
            data.DeleteProduct(z);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.StockLines.Count, Is.EqualTo(3), "P1・P2・Z");
            OrdTfShipStockLine zl = StockLineOf(rv, "（商品マスタに無い：ID " + z + "）");
            Assert.That(zl.Quantity, Is.EqualTo(5));
            Assert.That(zl.UnitsInStock, Is.Null);
            Assert.That(zl.Short, Is.False, "強調しない");
            Assert.That(StockLineOf(rv, data.ProductNames[c.P1]).Quantity, Is.EqualTo(3));
            Assert.That(StockLineOf(rv, data.ProductNames[c.P2]).Quantity, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07")]
        public void OrdTfShipInit_出荷済の表示()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true, 7.25m);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipIsShipped, Is.True);
            Assert.That(rv.ShipDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(rv.ShipViaID, Is.EqualTo(c.S0));
            Assert.That(rv.Freight, Is.EqualTo(7.25m));
            Assert.That(rv.Status, Is.EqualTo("出荷済"));
            Assert.That(rv.StockLines, Is.Empty);
        }

        [Test, Basis("EV-ORD-401")]
        public void OrdTfShipInit_出荷済で配送業者が未設定なら未選択()
        {
            int p = data.NewProduct(unitsInStock: 5);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31), shippedDate: D(2199, 3, 5));
            data.NewDetail(o, p, 10.00m, 1, 0f);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.ShipIsShipped, Is.True);
            Assert.That(rv.ShipViaID, Is.Null);
        }

        [Test, Basis("EV-ORD-401"), Basis("選択肢の構築"), Basis("SC-ORD-04-I06")]
        public void OrdTfShipInit_配送業者の選択肢()
        {
            // ShipperID の昇順と会社名の昇順が逆：s1 は ID が小さく会社名が大きい
            int s1 = data.NewShipper(mark: 'Z');
            int s2 = data.NewShipper(mark: 'A');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31));

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            List<OrdTfOption> opts = rv.ShipperOptions;
            Assert.That(opts.Count, Is.GreaterThan(0));
            Assert.That(opts[0].Value, Is.EqualTo(""));
            Assert.That(opts[0].Text, Is.EqualTo(""));
            Assert.That(opts.Count(x => x.Value == ""), Is.EqualTo(1));
            int i1 = opts.FindIndex(x => x.Value == s1.ToString(Inv));
            int i2 = opts.FindIndex(x => x.Value == s2.ToString(Inv));
            Assert.That(i1, Is.GreaterThanOrEqualTo(0));
            Assert.That(i2, Is.GreaterThanOrEqualTo(0));
            Assert.That(opts[i1].Text, Is.EqualTo(data.ShipperNames[s1]));
            Assert.That(opts[i2].Text, Is.EqualTo(data.ShipperNames[s2]));
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（s2 が s1 より前）");
        }

        [Test, Basis("EV-ORD-401"), Basis("共通仕様 9.1")]
        public void OrdTfShipInit_行バージョン()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue before = ShipInit(o);
            TestData.BumpOrder(o, 99m);
            OrdTfReturnValue after = ShipInit(o);

            Assert.That(before.RowVersion, Is.EqualTo(1));
            Assert.That(after.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND")]
        public void OrdTfShipInit_存在しない受注()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        // ---------------------------------------------------------------- 3.2 OrdTfShipSave（EV-ORD-402）

        [Test, Basis("EV-ORD-402"), Basis("ORD-T2")]
        public void OrdTfShipSave_確定で出荷情報が更新される()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(row.ShipVia, Is.EqualTo(c.S1));
            Assert.That(row.Freight, Is.EqualTo(12.50m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(row.CustomerID, Is.EqualTo(c.K));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 1)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 12, 31)));
            Assert.That(row.ShipName, Is.EqualTo(c.Mark + "N"));
            Assert.That(row.ShipAddress, Is.EqualTo("SA"));
            Assert.That(row.ShipCity, Is.EqualTo("SC"));
            Assert.That(row.ShipRegion, Is.EqualTo("SR"));
            Assert.That(row.ShipPostalCode, Is.EqualTo("SP"));
            Assert.That(row.ShipCountry, Is.EqualTo("SY"));
        }

        [Test, Basis("EV-ORD-402"), Basis("OD-T5"), Basis("PRD-T5")]
        public void OrdTfShipSave_確定で在庫が引き落とされる()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("EV-ORD-402"), Basis("PRD-T5")]
        public void OrdTfShipSave_在庫がちょうど0になる()
        {
            ShipCtx c = NewShipCtx(3, 2);
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(0));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(0));
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 10)));
        }

        [Test, Basis("EV-ORD-402"), Basis("PRD-T5"), Basis("ERR-BIZ")]
        public void OrdTfShipSave_在庫が1足りない()
        {
            ShipCtx c = NewShipCtx(2, 7);
            int o = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31), shipVia: c.S0);
            data.NewDetail(o, c.P1, 10.00m, 3, 0f);
            ShipSnap before = Snap(o, c.P1);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShort + data.ProductNames[c.P1]));
            AssertUntouched(before, o, c.P1);
        }

        [Test, Basis("EV-ORD-402"), Basis("共通仕様 7 節（ロールバック）")]
        public void OrdTfShipSave_在庫不足は何も更新しない()
        {
            ShipCtx c = NewShipCtx(10, 1);
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShort + data.ProductNames[c.P2]));
            Assert.That(rv.ErrorMessage, Does.Not.Contain(data.ProductNames[c.P1]));
            AssertUntouched(before, o, c.P1, c.P2);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10), "足りる商品も引かない");
        }

        [Test, Basis("EV-ORD-402"), Basis("DEC-ORD-61")]
        public void OrdTfShipSave_在庫が不足する商品が複数なら全商品名を列挙する()
        {
            ShipCtx c = NewShipCtx(1, 0);
            int p3 = data.NewProduct(mark: 'C', unitsInStock: 9);
            int o = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31), shipVia: c.S0);
            data.NewDetail(o, c.P1, 10.00m, 2, 0f);
            data.NewDetail(o, c.P2, 10.00m, 1, 0f);
            data.NewDetail(o, p3, 10.00m, 1, 0f);
            ShipSnap before = Snap(o, c.P1, c.P2, p3);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Does.StartWith(MsgShort));
            Assert.That(rv.ErrorMessage, Does.Contain(data.ProductNames[c.P1]));
            Assert.That(rv.ErrorMessage, Does.Contain(data.ProductNames[c.P2]));
            Assert.That(rv.ErrorMessage, Does.Not.Contain(data.ProductNames[p3]));
            AssertUntouched(before, o, c.P1, c.P2, p3);
        }

        [Test, Basis("EV-ORD-402")]
        public void OrdTfShipSave_確定でほかの受注と商品に触れない()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            int o2 = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), freight: 1.00m);
            data.NewDetail(o2, c.P1, 10.00m, 1, 0f);
            TestData.BumpOrder(o2, 1.00m);
            int r = data.NewProduct(mark: 'R', unitsInStock: 4);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row2 = TestData.GetOrder(o2);
            Assert.That(row2.ShippedDate, Is.Null);
            Assert.That(row2.RowVersion, Is.EqualTo(2));
            Assert.That(row2.Freight, Is.EqualTo(1.00m));
            Assert.That(TestData.GetDetails(o2).Count, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(r), Is.EqualTo(4));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7), "o2 の数量を引かない");
        }

        [Test, Basis("EV-ORD-402"), Basis("DEC-ORD-77")]
        public void OrdTfShipSave_商品マスタに無い明細があっても確定できる()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            data.NewDetail(o, z, 10.00m, 5, 0f);
            data.DeleteProduct(z);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("DEC-ORD-01")]
        public void OrdTfShipSave_確定で送料が空なら0()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.FreightText = "");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).Freight, Is.EqualTo(0m));
        }

        [Test, Basis("VAL-NUMERIC"), Basis("EV-ORD-402")]
        public void OrdTfShipSave_送料0は通る()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.FreightText = "0");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(0m));
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3")]
        public void OrdTfShipSave_出荷日が受注日と同じ日は通る()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = "2199/03/01");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 1)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-ORD-58")]
        public void OrdTfShipSave_出荷日の上端は通る()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = "9999/12/31");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(new DateTime(9999, 12, 31)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-ORD-57")]
        public void OrdTfShipSave_出荷日が受注日より前()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = "2199/02/28");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EqualTo(new[] { "ShippedDate" }));
            Assert.That(rv.ErrorFieldMessages.Count, Is.EqualTo(1));
            Assert.That(rv.ErrorFieldMessages[0], Is.EqualTo(MsgShipDateBeforeOrder));
            Assert.That(rv.ErrorMessages, Is.Empty);
            AssertUntouched(before, o, c.P1, c.P2);
        }

        private void AssertShipViolation(ShipCtx c, int o, OrdTfReturnValue rv, ShipSnap before, params string[] fields)
        {
            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields.OrderBy(x => x).ToList(), Is.EqualTo(fields.OrderBy(x => x).ToList()));
            AssertUntouched(before, o, c.P1, c.P2);
        }

        [TestCase(null)]
        [TestCase("")]
        [Basis("VAL-REQUIRED"), Basis("EV-ORD-402")]
        public void OrdTfShipSave_出荷日が空(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = text);

            AssertShipViolation(c, o, rv, before, "ShippedDate");
            Assert.That(rv.ErrorFieldMessages[0], Is.Not.Null.And.Not.Empty);
        }

        [Test, Basis("VAL-REQUIRED"), Basis("DEC-ORD-56")]
        public void OrdTfShipSave_出荷日が空白だけ()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = "  ");

            AssertShipViolation(c, o, rv, before, "ShippedDate");
        }

        [TestCase("abc")]
        [TestCase("2199/13/01")]
        [TestCase("2199/02/30")]
        [Basis("VAL-DATE")]
        public void OrdTfShipSave_出荷日が日付でない(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = text);

            AssertShipViolation(c, o, rv, before, "ShippedDate");
        }

        [TestCase("2199-03-10")]
        [TestCase("2199/3/10")]
        [Basis("VAL-DATE"), Basis("共通仕様 4 節（yyyy/MM/dd）"), Basis("DEC-ORD-56")]
        public void OrdTfShipSave_出荷日の形式(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = text);

            AssertShipViolation(c, o, rv, before, "ShippedDate");
        }

        [TestCase(null)]
        [TestCase("")]
        [Basis("VAL-REQUIRED")]
        public void OrdTfShipSave_配送業者の未選択(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShipViaText = text);

            AssertShipViolation(c, o, rv, before, "ShipVia");
        }

        [TestCase("2147483647")]
        [TestCase("abc")]
        [Basis("VAL-EXISTS")]
        public void OrdTfShipSave_存在しない配送業者(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShipViaText = text);

            AssertShipViolation(c, o, rv, before, "ShipVia");
        }

        [TestCase("-0.01")]
        [TestCase("abc")]
        [Basis("VAL-NUMERIC")]
        public void OrdTfShipSave_送料の不正(string text)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.FreightText = text);

            AssertShipViolation(c, o, rv, before, "Freight");
        }

        [Test, Basis("EV-ORD-402"), Basis("共通仕様 6 節（全項目をまとめて検証）")]
        public void OrdTfShipSave_違反はまとめて返す()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => { pv.ShippedDateText = "abc"; pv.ShipViaText = ""; pv.FreightText = "-1"; });

            AssertShipViolation(c, o, rv, before, "ShippedDate", "ShipVia", "Freight");
        }

        [TestCase("deleted")]
        [TestCase("bumped")]
        [Basis("EV-ORD-402")]
        public void OrdTfShipSave_検証が先(string kind)
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            if (kind == "deleted") TestData.DeleteOrder(o); else TestData.BumpOrder(o, 99m);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.ShippedDateText = "");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EqualTo(new[] { "ShippedDate" }));
            Assert.That(rv.ErrorMessage, Is.Not.EqualTo(MsgNotFound));
            Assert.That(rv.ErrorMessage, Is.Not.EqualTo(MsgConflict));
            if (kind == "bumped")
            {
                TestData.OrderRow row = TestData.GetOrder(o);
                Assert.That(row.Freight, Is.EqualTo(99.00m));
                Assert.That(row.RowVersion, Is.EqualTo(2));
                Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            }
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("共通仕様 9.1")]
        public void OrdTfShipSave_行バージョンが違うと競合()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            TestData.BumpOrder(o, 99m);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgConflict));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(99.00m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(row.ShippedDate, Is.Null);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-NOTFOUND")]
        public void OrdTfShipSave_消された受注()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-402"), Basis("共通仕様 9.1")]
        public void OrdTfShipSave_同じ行バージョンの2回目は競合で在庫は1回しか引かれない()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue r1 = ShipSave(c, o);
            OrdTfReturnValue r2 = ShipSave(c, o);

            Assert.That(r1.ErrorFlag, Is.False, r1.ErrorMessage);
            Assert.That(r2.ErrorFlag, Is.True);
            Assert.That(r2.ErrorMessage, Is.EqualTo(MsgConflict));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        private static void ShipUpdateInput(ShipCtx c, int o, OrdTfParameterValue pv)
        {
            pv.OrderID = o;
            pv.RowVersion = 1;
            pv.DisplayedShipped = true;
            pv.ShippedDateText = "2199/03/12";
            pv.ShipViaText = c.S1.ToString(Inv);
            pv.FreightText = "20.00";
        }

        [Test, Basis("EV-ORD-402")]
        public void OrdTfShipSave_出荷済は情報だけ更新し在庫は変えない()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = Call("OrdTfShipSave", pv => ShipUpdateInput(c, o, pv));

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 12)));
            Assert.That(row.ShipVia, Is.EqualTo(c.S1));
            Assert.That(row.Freight, Is.EqualTo(20.00m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
            Assert.That(TestData.GetProductRowVersion(c.P1), Is.EqualTo(1));
            Assert.That(TestData.GetProductRowVersion(c.P2), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-402")]
        public void OrdTfShipSave_出荷済の更新は在庫が数量に足りなくても通る()
        {
            ShipCtx c = NewShipCtx(0, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = Call("OrdTfShipSave", pv => ShipUpdateInput(c, o, pv));

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 12)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-402"), Basis("VAL-DATE")]
        public void OrdTfShipSave_出荷済の更新でも検証する()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = Call("OrdTfShipSave", pv => { ShipUpdateInput(c, o, pv); pv.ShippedDateText = "2199/02/28"; });

            AssertShipViolation(c, o, rv, before, "ShippedDate");
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 5)));
        }

        [TestCase("bumped")]
        [TestCase("deleted")]
        [Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("ERR-NOTFOUND"), Basis("共通仕様 9.1")]
        public void OrdTfShipSave_出荷済の更新で行バージョンが違うと競合_消されたらNOTFOUND(string kind)
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            if (kind == "deleted") TestData.DeleteOrder(o); else TestData.BumpOrder(o, 99m);

            OrdTfReturnValue rv = Call("OrdTfShipSave", pv => ShipUpdateInput(c, o, pv));

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(kind == "deleted" ? MsgNotFound : MsgConflict));
            if (kind == "bumped")
            {
                TestData.OrderRow row = TestData.GetOrder(o);
                Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 5)));
                Assert.That(row.ShipVia, Is.EqualTo(c.S0));
                Assert.That(row.Freight, Is.EqualTo(99.00m));
                Assert.That(row.RowVersion, Is.EqualTo(2));
            }
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("DEC-ORD-60"), Basis("EV-ORD-402"), Basis("OD-T5")]
        public void OrdTfShipSave_表示時点が未出荷と主張されてもDBが出荷済なら在庫を引かない()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = Call("OrdTfShipSave", pv => { ShipUpdateInput(c, o, pv); pv.DisplayedShipped = false; });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 12)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7), "二重に引かない");
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5), "二重に引かない");
        }

        [Test, Basis("DEC-ORD-60"), Basis("EV-ORD-402"), Basis("OD-T5"), Basis("PRD-T5")]
        public void OrdTfShipSave_表示時点が出荷済と主張されてもDBが未出荷なら在庫を引き落とす()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.DisplayedShipped = true);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7), "引き落としを省かせない");
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5), "引き落としを省かせない");
        }

        [Test, Basis("DEC-ORD-60"), Basis("EV-ORD-402"), Basis("PRD-T5")]
        public void OrdTfShipSave_出荷済と主張してもDBが未出荷で在庫が足りなければ不足()
        {
            ShipCtx c = NewShipCtx(10, 1);
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.DisplayedShipped = true);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShort + data.ProductNames[c.P2]));
            AssertUntouched(before, o, c.P1, c.P2);
        }

        [Test, Basis("DEC-ORD-59"), Basis("共通仕様 9.1"), Basis("EV-ORD-402")]
        public void OrdTfShipSave_確定で在庫を更新した商品の行バージョンが進む()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            int r = data.NewProduct(mark: 'R', unitsInStock: 4);

            OrdTfReturnValue rv = ShipSave(c, o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetProductRowVersion(c.P1), Is.EqualTo(2));
            Assert.That(TestData.GetProductRowVersion(c.P2), Is.EqualTo(2));
            Assert.That(TestData.GetProductRowVersion(r), Is.EqualTo(1));
        }

        // ---------------------------------------------------------------- 3.3 OrdTfShipCancel（EV-ORD-403）

        [Test, Basis("EV-ORD-403")]
        public void OrdTfShipCancel_出荷日が未設定に戻る()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShippedDate, Is.Null);
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(row.ShipVia, Is.EqualTo(c.S0), "変更しない");
            Assert.That(row.Freight, Is.EqualTo(5.00m), "変更しない");
            Assert.That(row.CustomerID, Is.EqualTo(c.K));
            Assert.That(row.OrderDate, Is.EqualTo(D(2199, 3, 1)));
            Assert.That(row.RequiredDate, Is.EqualTo(D(2199, 12, 31)));
            Assert.That(row.ShipName, Is.EqualTo(c.Mark + "N"));
            Assert.That(row.ShipAddress, Is.EqualTo("SA"));
            Assert.That(row.ShipCity, Is.EqualTo("SC"));
            Assert.That(row.ShipRegion, Is.EqualTo("SR"));
            Assert.That(row.ShipPostalCode, Is.EqualTo("SP"));
            Assert.That(row.ShipCountry, Is.EqualTo("SY"));
        }

        [Test, Basis("EV-ORD-403"), Basis("OD-T5")]
        public void OrdTfShipCancel_在庫が戻る()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-403"), Basis("OD-T5")]
        public void OrdTfShipCancel_在庫は数量を加算して戻す()
        {
            ShipCtx c = NewShipCtx(20, 4);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(23));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(6));
        }

        [Test, Basis("EV-ORD-403")]
        public void OrdTfShipCancel_ほかの受注と商品に触れない()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            int o2 = data.NewOrder(customerId: c.K, orderDate: D(2199, 3, 1), freight: 1.00m);
            data.NewDetail(o2, c.P1, 10.00m, 1, 0f);
            TestData.BumpOrder(o2, 1.00m);
            int r = data.NewProduct(mark: 'R', unitsInStock: 4);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row2 = TestData.GetOrder(o2);
            Assert.That(row2.RowVersion, Is.EqualTo(2));
            Assert.That(row2.ShippedDate, Is.Null);
            Assert.That(TestData.GetDetails(o2).Count, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(r), Is.EqualTo(4));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10), "o2 の数量を足さない");
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-BIZ")]
        public void OrdTfShipCancel_未出荷の受注はERR_BIZ()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotShipped));
            AssertUntouched(before, o, c.P1, c.P2);
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-CONFLICT")]
        public void OrdTfShipCancel_行バージョンが違うと競合()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            TestData.BumpOrder(o, 99m);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgConflict));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 5)));
            Assert.That(row.Freight, Is.EqualTo(99.00m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-NOTFOUND")]
        public void OrdTfShipCancel_消された受注()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("EV-ORD-403"), Basis("共通仕様 9.1")]
        public void OrdTfShipCancel_同じ行バージョンの2回目は競合で在庫は1回しか戻らない()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);

            OrdTfReturnValue r1 = ShipCancel(o, 1);
            OrdTfReturnValue r2 = ShipCancel(o, 1);

            Assert.That(r1.ErrorFlag, Is.False, r1.ErrorMessage);
            Assert.That(r2.ErrorFlag, Is.True);
            Assert.That(r2.ErrorMessage, Is.EqualTo(MsgConflict));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(7));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("DEC-ORD-59"), Basis("共通仕様 9.1"), Basis("EV-ORD-403")]
        public void OrdTfShipCancel_取消で在庫を戻した商品の行バージョンが進む()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            int r = data.NewProduct(mark: 'R', unitsInStock: 4);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetProductRowVersion(c.P1), Is.EqualTo(2));
            Assert.That(TestData.GetProductRowVersion(c.P2), Is.EqualTo(2));
            Assert.That(TestData.GetProductRowVersion(r), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("OD-T5"), Basis("PRD-T5"), Basis("共通仕様 9.1")]
        public void OrdTfShipCancel_確定と取消の往復で在庫は元に戻る()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue s1 = ShipSave(c, o);
            int p1a = TestData.GetUnitsInStock(c.P1).GetValueOrDefault(-1);
            int p2a = TestData.GetUnitsInStock(c.P2).GetValueOrDefault(-1);
            int rv1 = TestData.GetOrder(o).RowVersion;
            OrdTfReturnValue cn = ShipCancel(o, 2);
            int p1b = TestData.GetUnitsInStock(c.P1).GetValueOrDefault(-1);
            int p2b = TestData.GetUnitsInStock(c.P2).GetValueOrDefault(-1);
            DateTime? shippedAfterCancel = TestData.GetOrder(o).ShippedDate;
            int rv2 = TestData.GetOrder(o).RowVersion;
            OrdTfReturnValue s2 = ShipSave(c, o, pv => pv.RowVersion = 3);
            int p1c = TestData.GetUnitsInStock(c.P1).GetValueOrDefault(-1);
            int p2c = TestData.GetUnitsInStock(c.P2).GetValueOrDefault(-1);
            TestData.OrderRow end = TestData.GetOrder(o);

            Assert.That(s1.ErrorFlag, Is.False, "(1) " + s1.ErrorMessage);
            Assert.That(cn.ErrorFlag, Is.False, "(2) " + cn.ErrorMessage);
            Assert.That(s2.ErrorFlag, Is.False, "(3) " + s2.ErrorMessage);
            Assert.That(new[] { p1a, p1b, p1c }, Is.EqualTo(new[] { 7, 10, 7 }));
            Assert.That(new[] { p2a, p2b, p2c }, Is.EqualTo(new[] { 5, 7, 5 }));
            Assert.That(shippedAfterCancel, Is.Null);
            Assert.That(end.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(new[] { rv1, rv2, end.RowVersion }, Is.EqualTo(new[] { 2, 3, 4 }));
        }

        // ================================================================ 受注帳票プレビュー（OrdTfReport。EV-ORD-501）
        // 仕様：docs/spec/test3-testfirst-OrdTfReport-mvc-core-tests.md の 3 章。

        private static OrdTfReturnValue Report(int orderId, DateTime? issueDate = null)
        {
            return Call("OrdTfReport", pv => { pv.OrderID = orderId; pv.IssueDate = issueDate; });
        }

        [Test]
        [Basis("EV-ORD-501"), Basis("SC-ORD-05-I04"), Basis("SC-ORD-05-I06"), Basis("SC-ORD-05-I07"), Basis("SC-ORD-05-I08"),
            Basis("SC-ORD-05-I09"), Basis("EMP-T1")]
        public void OrdTfReport_受注情報()
        {
            string k = data.NewCustomer('K');
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: D(2199, 3, 5, 15, 30), shippedDate: D(2199, 3, 10),
                shipVia: s, freight: 0m);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.OrderDate, Is.EqualTo(D(2199, 3, 5, 15, 30)));
            Assert.That(rv.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(rv.EmployeeName, Is.EqualTo(last + " " + first));
            Assert.That(rv.ShipperName, Is.EqualTo(data.ShipperNames[s]));
        }

        [Test, Basis("EV-ORD-501"), Basis("SC-ORD-05-I05"), Basis("ORD-T6")]
        public void OrdTfReport_宛先は出荷先情報で顧客の住所ではない()
        {
            string k = data.NewCustomer('K', address: "CustStreet", city: "CustCity", region: "CustRegion",
                postalCode: "000-0000", country: "CustLand");
            int o = data.NewOrder(customerId: k, orderDate: D(2199, 3, 5), shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza",
                shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.ShipToText, Is.Not.Null, "宛先が返る");
            // 区切りは期待にしない。出荷先の 6 項目がこの順に並ぶ
            Assert.That(rv.ShipToText, Does.Match(@"ShipTo Co[\s\S]*4-5-6 Ginza[\s\S]*Chuo[\s\S]*Tokyo[\s\S]*104-0061[\s\S]*Japan"));
            foreach (string cust in new[] { "CustStreet", "CustCity", "CustRegion", "000-0000", "CustLand" })
            {
                Assert.That(rv.ShipToText, Does.Not.Contain(cust), "顧客マスタの住所を使わない：" + cust);
            }
        }

        [Test, Basis("EV-ORD-501"), Basis("共通仕様 4 節（空値の表示）"), Basis("ORD-T1")]
        public void OrdTfReport_担当者_配送業者_日付が無いと空()
        {
            int o = data.NewOrder(freight: 0m);   // EmployeeID・OrderDate・ShippedDate・ShipVia が NULL

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.EmployeeName, Is.EqualTo(""));
            Assert.That(rv.ShipperName, Is.EqualTo(""));
            Assert.That(rv.OrderDate, Is.Null);
            Assert.That(rv.ShippedDate, Is.Null);
        }

        [Test]
        [Basis("EV-ORD-501"), Basis("SC-ORD-05-I10"), Basis("SC-ORD-05-I11"), Basis("SC-ORD-05-I12"), Basis("SC-ORD-05-I13"),
            Basis("OD-T4"), Basis("共通仕様 3 節（金額の算出式）")]
        public void OrdTfReport_明細の項目と並びと金額()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int px = data.NewProduct(mark: 'X');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 34.50m);
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);   // M・X・A の順に登録する
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 12, 0.15f);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.Lines.Count, Is.EqualTo(3));
            Assert.That(rv.Lines.Select(l => l.ProductName).ToList(),
                Is.EqualTo(new List<string> { data.ProductNames[pa], data.ProductNames[pm], data.ProductNames[px] }), "商品名の昇順（A・M・X）");

            OrdTfDetailLine a = rv.Lines[0], m = rv.Lines[1], x = rv.Lines[2];
            Assert.That(a.UnitPrice, Is.EqualTo(100.00m)); Assert.That(a.Discount, Is.EqualTo(0.15m)); Assert.That(a.Price, Is.EqualTo(85.00m));
            Assert.That(a.Quantity, Is.EqualTo(12)); Assert.That(a.Amount, Is.EqualTo(1020.00m));
            Assert.That(m.UnitPrice, Is.EqualTo(50.00m)); Assert.That(m.Discount, Is.EqualTo(0.25m)); Assert.That(m.Price, Is.EqualTo(37.50m));
            Assert.That(m.Quantity, Is.EqualTo(2)); Assert.That(m.Amount, Is.EqualTo(75.00m));
            Assert.That(x.UnitPrice, Is.EqualTo(20.00m)); Assert.That(x.Discount, Is.EqualTo(0.05m)); Assert.That(x.Price, Is.EqualTo(19.00m));
            Assert.That(x.Quantity, Is.EqualTo(3)); Assert.That(x.Amount, Is.EqualTo(57.00m));
            Assert.That(rv.Subtotal, Is.EqualTo(1152.00m));
            Assert.That(rv.Freight, Is.EqualTo(34.50m));
            Assert.That(rv.Total, Is.EqualTo(1186.50m));
        }

        [Test, Basis("共通仕様 3 節（明細金額は小数第 3 位を四捨五入し、その値を合算）"), Basis("EV-ORD-501")]
        public void OrdTfReport_明細金額は四捨五入して合算する()
        {
            int p1 = data.NewProduct(mark: 'P');
            int p2 = data.NewProduct(mark: 'Q');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 10.00m);
            data.NewDetail(o, p1, 0.50m, 1, 0.15f);
            data.NewDetail(o, p2, 0.50m, 1, 0.15f);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            foreach (OrdTfDetailLine l in rv.Lines)
            {
                Assert.That(l.Price, Is.EqualTo(0.425m));
                Assert.That(l.Amount, Is.EqualTo(0.43m));
            }
            Assert.That(rv.Subtotal, Is.EqualTo(0.86m));
            Assert.That(rv.Total, Is.EqualTo(10.86m));
        }

        [Test, Basis("共通仕様 3 節（金額の算出式）"), Basis("EV-ORD-501")]
        public void OrdTfReport_明細金額の丸めは数量を掛けた後()
        {
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, p, 0.50m, 3, 0.15f);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.Lines.Count, Is.EqualTo(1));
            Assert.That(rv.Lines[0].Price, Is.EqualTo(0.425m));
            Assert.That(rv.Lines[0].Amount, Is.EqualTo(1.28m));
        }

        [Test, Basis("DEC-CMN-02"), Basis("EV-ORD-501")]
        public void OrdTfReport_明細が無い受注()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 7.25m);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.OrderID, Is.EqualTo(o));
            Assert.That(rv.Lines.Count, Is.EqualTo(0));
            Assert.That(rv.Subtotal, Is.EqualTo(0m));
            Assert.That(rv.Freight, Is.EqualTo(7.25m));
            Assert.That(rv.Total, Is.EqualTo(7.25m));
        }

        [Test, Basis("DEC-CMN-03"), Basis("共通仕様 4 節（空値の表示）")]
        public void OrdTfReport_送料がNULLなら0として足す()
        {
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: null);
            data.NewDetail(o, p, 12.50m, 1, 0f);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.Freight, Is.Null);
            Assert.That(rv.Subtotal, Is.EqualTo(12.50m));
            Assert.That(rv.Total, Is.EqualTo(12.50m));
        }

        [Test, Basis("EV-ORD-501")]
        public void OrdTfReport_ほかの受注の明細は含めない()
        {
            int p1 = data.NewProduct(mark: 'A');
            int p2 = data.NewProduct(mark: 'M');
            int p3 = data.NewProduct(mark: 'X');
            int o1 = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            int o2 = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o1, p1, 10.00m, 1, 0f);
            data.NewDetail(o1, p2, 20.00m, 1, 0f);
            data.NewDetail(o2, p3, 300.00m, 1, 0f);

            OrdTfReturnValue rv = Report(o1);

            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            Assert.That(rv.Lines.Any(l => l.ProductName.StartsWith(data.ProductNames[p3])), Is.False, "o2 の商品を含まない");
            Assert.That(rv.Subtotal, Is.EqualTo(30.00m));
        }

        [Test, Basis("EV-ORD-501"), Basis("ERR-NOTFOUND")]
        public void OrdTfReport_存在しない受注はERR_NOTFOUND()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            TestData.DeleteOrder(o);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgNotFound));
        }

        [Test, Basis("EV-ORD-501"), Basis("SC-ORD-05-I03"), Basis("SC-ORD-05-I14")]
        public void OrdTfReport_発行日は当日()
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));

            DateTime before = DateTime.Today;
            OrdTfReturnValue rv = Report(o);   // IssueDate は指定しない
            DateTime after = DateTime.Today;

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.IssueDate, Is.EqualTo(before).Or.EqualTo(after), "発行日は当日（日付をまたいだときだけ両方を許す）");
            DateTime expectedDue = new DateTime(rv.IssueDate.Year, rv.IssueDate.Month, 1).AddMonths(2).AddDays(-1);
            Assert.That(rv.DueDate, Is.EqualTo(expectedDue), "支払期限は発行日の翌月末日");
        }

        [TestCase("2199/01/31", "2199/02/28")]   // 31 日 → 28 日の月へ（平年）
        [TestCase("2199/12/31", "2200/01/31")]   // 年またぎ
        [TestCase("2200/01/31", "2200/02/28")]   // 2200 年は 100 の倍数で 400 の倍数でない＝平年
        [TestCase("2204/01/31", "2204/02/29")]   // 閏年
        [TestCase("2199/03/31", "2199/04/30")]   // 31 日 → 30 日の月へ
        [TestCase("2199/11/30", "2199/12/31")]   // 30 日の月 → 31 日の月
        [TestCase("2199/06/01", "2199/07/31")]   // 月初
        [Basis("SC-ORD-05-I14"), Basis("EV-ORD-501")]
        public void OrdTfReport_支払期限は発行日の翌月末日(string issue, string expectedDue)
        {
            int o = data.NewOrder(orderDate: D(2199, 3, 1));

            OrdTfReturnValue rv = Report(o, Day(issue));

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.IssueDate, Is.EqualTo(Day(issue).Value));
            Assert.That(rv.DueDate, Is.EqualTo(Day(expectedDue).Value));
        }

        [Test, Basis("EV-ORD-501"), Basis("共通仕様 9.1 節（既定 1・更新で +1）")]
        public void OrdTfReport_読むだけで受注_明細を更新しない()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), shippedDate: D(2199, 3, 10), freight: 5.00m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, pa, 10.00m, 2, 0.10f);
            data.NewDetail(o, pm, 20.00m, 1, 0f);
            TestData.OrderRow orderBefore = TestData.GetOrder(o);
            List<TestData.DetailRow> detailsBefore = TestData.GetDetails(o);
            decimal expectedTotal = 9.00m * 2 + 20.00m + 5.00m;   // 単価 10.00 × (1 − 0.10) = 9.00 を 2 個、20.00 を 1 個、送料 5.00

            OrdTfReturnValue r1 = Report(o);
            OrdTfReturnValue r2 = Report(o);

            Assert.That(r1.ErrorFlag, Is.False, r1.ErrorMessage);
            Assert.That(r1.OrderID, Is.EqualTo(o));
            Assert.That(r1.Total, Is.EqualTo(expectedTotal));
            Assert.That(r2.ErrorFlag, Is.False, r2.ErrorMessage);
            Assert.That(r2.OrderID, Is.EqualTo(o));
            Assert.That(r2.Total, Is.EqualTo(expectedTotal));

            TestData.OrderRow orderAfter = TestData.GetOrder(o);
            List<TestData.DetailRow> detailsAfter = TestData.GetDetails(o);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(2));
            Assert.That(orderAfter.Freight, Is.EqualTo(orderBefore.Freight));
            Assert.That(orderAfter.ShippedDate, Is.EqualTo(orderBefore.ShippedDate));
            Assert.That(orderAfter.ShipName, Is.EqualTo(orderBefore.ShipName));
            Assert.That(orderAfter.ShipAddress, Is.EqualTo(orderBefore.ShipAddress));
            Assert.That(orderAfter.ShipCity, Is.EqualTo(orderBefore.ShipCity));
            Assert.That(orderAfter.ShipRegion, Is.EqualTo(orderBefore.ShipRegion));
            Assert.That(orderAfter.ShipPostalCode, Is.EqualTo(orderBefore.ShipPostalCode));
            Assert.That(orderAfter.ShipCountry, Is.EqualTo(orderBefore.ShipCountry));
            Assert.That(detailsAfter.Count, Is.EqualTo(detailsBefore.Count));
            for (int i = 0; i < detailsBefore.Count; i++)
            {
                Assert.That(detailsAfter[i].ProductID, Is.EqualTo(detailsBefore[i].ProductID));
                Assert.That(detailsAfter[i].UnitPrice, Is.EqualTo(detailsBefore[i].UnitPrice));
                Assert.That(detailsAfter[i].Quantity, Is.EqualTo(detailsBefore[i].Quantity));
                Assert.That(detailsAfter[i].Discount, Is.EqualTo(detailsBefore[i].Discount));
                Assert.That(detailsAfter[i].RowVersion, Is.EqualTo(detailsBefore[i].RowVersion));
            }
        }

        [Test, Basis("EV-ORD-501"), Basis("SC-ORD-05-I05"), Basis("DEC-ORD-65")]
        public void OrdTfReport_宛先は空の要素を詰めて連結する()
        {
            // 区切り文字は期待にしない（DEC-ORD-65）。要素が順に含まれ、空の要素の分の区切りが残らない（区切りの長さの最大が、全要素ありの o2 以下）
            int o0 = data.NewOrder(orderDate: D(2199, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: null, shipPostalCode: null, shipCountry: "Jp");
            int o1 = data.NewOrder(orderDate: D(2199, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: null, shipPostalCode: "", shipCountry: "Jp");
            int o2 = data.NewOrder(orderDate: D(2199, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: "R1", shipPostalCode: "P1", shipCountry: "Jp");
            int o3 = data.NewOrder(orderDate: D(2199, 3, 5));   // Ship* がすべて NULL

            string t0 = Report(o0).ShipToText;
            string t1 = Report(o1).ShipToText;
            string t2 = Report(o2).ShipToText;
            string t3 = Report(o3).ShipToText;

            Assert.That(t0, Is.Not.Null, "o0 の宛先が返る");
            Assert.That(t1, Is.Not.Null, "o1 の宛先が返る");
            Assert.That(t2, Is.Not.Null, "o2 の宛先が返る");
            int g0 = MaxGap(t0, "S1", "A1", "C1", "Jp");   // 順に含まれなければ失敗
            Assert.That(t1, Is.EqualTo(t0), "o1（ShipPostalCode が空文字）は o0（NULL）と同じ");
            int g2 = MaxGap(t2, "S1", "A1", "C1", "R1", "P1", "Jp");
            Assert.That(g0, Is.LessThanOrEqualTo(g2), "空の要素の分の区切りが残っている：o0=[" + t0 + "] o2=[" + t2 + "]");
            Assert.That(t3, Is.EqualTo(""), "o3（Ship* がすべて NULL）は空文字");
        }

        [Test, Basis("EV-ORD-501"), Basis("DEC-ORD-66"), Basis("DEC-ORD-74")]
        public void OrdTfReport_商品マスタに無い明細も含める()
        {
            int exists = data.NewProduct(mark: 'A');
            int gone = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 5.00m);
            data.NewDetail(o, exists, 10.00m, 2, 0f);
            data.NewDetail(o, gone, 100.00m, 1, 0f);
            data.DeleteProduct(gone);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.Lines.Count, Is.EqualTo(2), "商品マスタに無い明細も出す");
            Assert.That(rv.Lines[0].ProductName, Is.EqualTo(data.ProductNames[exists]));
            OrdTfDetailLine z = rv.Lines[1];
            Assert.That(z.ProductName, Is.EqualTo(gone.ToString()), "商品名の欄は商品 ID だけ（注記を付けない）");
            Assert.That(z.UnitPrice, Is.EqualTo(100.00m));
            Assert.That(z.Quantity, Is.EqualTo(1));
            Assert.That(z.Amount, Is.EqualTo(100.00m));
            Assert.That(rv.Subtotal, Is.EqualTo(120.00m));
            Assert.That(rv.Total, Is.EqualTo(125.00m));
        }

        [Test, Basis("SC-ORD-05-I10"), Basis("DEC-ORD-67")]
        public void OrdTfReport_廃番商品の商品名に付記しない()
        {
            int p = data.NewProduct(mark: 'P');
            int q = data.NewProduct(mark: 'Q', discontinued: true);
            int o = data.NewOrder(orderDate: D(2199, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 10.00m, 1, 0f);

            OrdTfReturnValue rv = Report(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.Lines.Count, Is.EqualTo(2));
            Assert.That(rv.Lines[0].ProductName, Is.EqualTo(data.ProductNames[p]));
            Assert.That(rv.Lines[1].ProductName, Is.EqualTo(data.ProductNames[q]), "廃番の商品名に「（廃番）」を付記しない");
        }

        // ================================================================ 受注管理の直し（OrdTfRevise）
        // 仕様：docs/spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md の 3.1。

        private static string MissingName(int productId)
        {
            return "（商品マスタに無い：ID " + productId + "）";
        }

        /// <summary>
        /// 並びのケース用の商品：Za・Zb（消す商品。Za &lt; Zb）を先に作り、次に M、A の順に作る
        /// （ProductID の順と名前の順を逆にする）。Za・Zb は呼び出し側が明細を入れた後に消す
        /// </summary>
        private void NewSortProducts(out int za, out int zb, out int pm, out int pa)
        {
            za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            pm = data.NewProduct(mark: 'M', unitsInStock: 50);
            pa = data.NewProduct(mark: 'A', unitsInStock: 50);
        }

        [Test, Basis("EV-ORD-201"), Basis("DEC-ORD-75")]
        public void OrdTfDetail_商品マスタに無い明細は商品名のある明細の後に商品IDの昇順()
        {
            int za, zb, pm, pa;
            NewSortProducts(out za, out zb, out pm, out pa);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), freight: 0m);
            data.NewDetail(o, pm, 10.00m, 1, 0f);   // M・Zb・A・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 1, 0f);
            data.NewDetail(o, pa, 30.00m, 1, 0f);
            data.NewDetail(o, za, 40.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            OrdTfReturnValue rv = Detail(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.Lines.Select(l => l.ProductName).ToArray(), Is.EqualTo(new[]
            {
                data.ProductNames[pa], data.ProductNames[pm], MissingName(za), MissingName(zb)
            }));
        }

        [Test, Basis("EV-ORD-201"), Basis("EV-ORD-501"), Basis("EV-ORD-101"), Basis("DEC-ORD-24"), Basis("DEC-ORD-66"),
            Basis("共通仕様 3 節（明細金額は小数第 3 位を四捨五入し、その値を合算）")]
        public void OrdTfDetail_商品マスタに無い明細の金額は詳細_帳票_一覧の合計で同じになり丸めも同じ()
        {
            string k = data.NewCustomer('A');
            int exists = data.NewProduct(mark: 'A');
            int gone = data.NewProduct(mark: 'M');
            int o = data.NewOrder(customerId: k, orderDate: D(2199, 3, 1), freight: 10.00m);
            data.NewDetail(o, exists, 20.00m, 1, 0f);
            data.NewDetail(o, gone, 0.50m, 3, 0.15f);
            data.DeleteProduct(gone);
            decimal goneAmount = Math.Round(0.50m * (1m - 0.15m) * 3, 2, MidpointRounding.AwayFromZero);
            decimal subtotal = 20.00m + goneAmount;
            decimal total = subtotal + 10.00m;

            OrdTfReturnValue detail = Detail(o);
            OrdTfReturnValue report = Report(o);
            OrdTfReturnValue list = SearchCustomer(k);

            Assert.That(goneAmount, Is.EqualTo(1.28m), "テストの期待値の確認（0.425 × 3 = 1.275 の四捨五入）");
            Assert.That(list.Rows.Single().TotalAmount, Is.EqualTo(total), "受注一覧の合計金額");
            Assert.That(detail.ErrorFlag, Is.False, detail.ErrorMessage);
            Assert.That(detail.Lines.Count(l => l.MissingProduct), Is.EqualTo(1), "商品マスタに無い明細を出す");
            Assert.That(detail.Lines.Single(l => l.MissingProduct).Amount, Is.EqualTo(goneAmount));
            Assert.That(detail.Subtotal, Is.EqualTo(subtotal));
            Assert.That(detail.Total, Is.EqualTo(total));
            Assert.That(report.ErrorFlag, Is.False, report.ErrorMessage);
            Assert.That(report.Subtotal, Is.EqualTo(subtotal));
            Assert.That(report.Total, Is.EqualTo(total));
        }

        [TestCase("2001/01/01")]
        [TestCase("T")]
        [Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("DEC-ORD-78")]
        public void OrdTfDelete_出荷済の受注は削除できない(string shipped)
        {
            int p = data.NewProduct(mark: 'A');
            int q = data.NewProduct(mark: 'M');
            int o = data.NewOrder(orderDate: D(2001, 1, 1), shippedDate: Day(shipped), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 20.00m, 2, 0f);
            int rowVersion = TestData.GetRowVersion(o);
            Assert.That(rowVersion, Is.EqualTo(1));
            OrdTfReturnValue before = Detail(o);

            OrdTfReturnValue rv = Delete(o, rowVersion);

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo("出荷済の受注は削除できません。"));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(2), "明細も消えない（ロールバック）");
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            OrdTfReturnValue after = Detail(o);
            Assert.That(after.Lines.Count, Is.EqualTo(before.Lines.Count));
            Assert.That(after.Freight, Is.EqualTo(before.Freight));
            Assert.That(after.Total, Is.EqualTo(before.Total));
        }

        [Test, Basis("EV-ORD-301"), Basis("DEC-ORD-76"), Basis("DEC-ORD-24"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75")]
        public void OrdTfEditInit_商品マスタに無い明細も明細に出して小計に含め並びは商品IDの昇順()
        {
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitsInStock: 50);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 4, 1), freight: 5.00m);
            data.NewDetail(o, pa, 10.00m, 2, 0f);   // A・Zb・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 3, 0f);
            data.NewDetail(o, za, 100.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            OrdTfReturnValue rv = EditInit("edit", o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.EditLines.Count, Is.EqualTo(3));
            Assert.That(rv.EditLines.Select(l => l.ProductID).ToArray(), Is.EqualTo(new[] { pa, za, zb }));
            Assert.That(rv.EditLines[0].MissingProduct, Is.False);
            OrdTfEditLine lza = rv.EditLines[1], lzb = rv.EditLines[2];
            Assert.That(lza.MissingProduct, Is.True);
            Assert.That(lzb.MissingProduct, Is.True);
            Assert.That(lza.Discontinued, Is.False);
            Assert.That(lza.ProductName, Is.EqualTo(MissingName(za)));
            Assert.That(lzb.ProductName, Is.EqualTo(MissingName(zb)));
            Assert.That(lza.UnitsInStock, Is.Null);
            Assert.That(lza.UnitPrice, Is.EqualTo(100.00m));
            Assert.That(lza.Discount, Is.EqualTo(0m));
            Assert.That(lza.Quantity, Is.EqualTo(1));
            Assert.That(lza.RowVersion, Is.EqualTo(1));
            Assert.That(lzb.UnitPrice, Is.EqualTo(20.00m));
            Assert.That(lzb.Quantity, Is.EqualTo(3));
            Assert.That(rv.Subtotal, Is.EqualTo(180.00m), "20 + 100 + 60");
            Assert.That(rv.Total, Is.EqualTo(185.00m));
            Assert.That(rv.ProductOptions.Any(p => p.Value == za.ToString() || p.Value == zb.ToString()), Is.False);
        }

        /// <summary>編集の保存の前提：o（明細 A と、消した商品 Z）。Z の行の Ln を返す</summary>
        private int NewEditOrderWithMissing(Ctx c, out Ln a, out Ln lz, out int z)
        {
            a = L(c.P1, 100.00m, 0.15f, 12);
            z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            lz = L(z, 50.00m, 0f, 2);
            int o = NewEditOrder(c, a, lz);
            data.DeleteProduct(z);
            return o;
        }

        private static OrdTfSaveLine WithQty(Ln l, string qty)
        {
            OrdTfSaveLine s = Same(l);
            s.QuantityText = qty;
            return s;
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("EV-ORD-308"), Basis("VAL-EXISTS"), Basis("DEC-ORD-76"), Basis("OD-T6")]
        public void OrdTfSave_編集で商品マスタに無い明細を残して保存できる(bool changeZ)
        {
            Ctx c = NewCtx();
            Ln a, lz; int z;
            int o = NewEditOrderWithMissing(c, out a, out lz, out z);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, lz }, pv =>
                pv.SaveLines = new List<OrdTfSaveLine> { WithQty(a, "13"), changeZ ? WithQty(lz, "5") : Same(lz) });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage + string.Join(",", rv.ErrorFields));
            Assert.That(rv.ErrorFields, Is.Empty);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            TestData.DetailRow da = ds.Single(d => d.ProductID == a.P);
            TestData.DetailRow dz = ds.Single(d => d.ProductID == z);
            Assert.That(da.Quantity, Is.EqualTo(13));
            Assert.That(da.RowVersion, Is.EqualTo(2));
            if (changeZ)
            {
                Assert.That(dz.Quantity, Is.EqualTo(5));
                Assert.That(dz.RowVersion, Is.EqualTo(2));
            }
            else
            {
                Assert.That(dz.Quantity, Is.EqualTo(2));
                Assert.That(dz.RowVersion, Is.EqualTo(1), "変えない行に触れない");
            }
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("DEC-ORD-76")]
        public void OrdTfSave_編集で商品マスタに無い明細を削除できる()
        {
            Ctx c = NewCtx();
            Ln a, lz; int z;
            int o = NewEditOrderWithMissing(c, out a, out lz, out z);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, lz }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a) };
                pv.DeletedProductIDs = new List<int> { z };
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage + string.Join(",", rv.ErrorFields));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Select(d => d.ProductID).ToArray(), Is.EqualTo(new[] { a.P }));
        }

        [Test, Basis("EV-ORD-308"), Basis("DEC-ORD-76")]
        public void OrdTfSave_編集で商品マスタに無い明細の行の商品を存在する商品に付け替えられる()
        {
            Ctx c = NewCtx();
            Ln a, lz; int z;
            int o = NewEditOrderWithMissing(c, out a, out lz, out z);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, lz }, pv =>
            {
                OrdTfSaveLine moved = Same(lz);
                moved.ProductIDText = c.P2.ToString(Inv);   // OriginalProductID = Z のまま
                moved.UnitPriceText = "15.00";
                moved.QuantityText = "1";
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), moved };
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage + string.Join(",", rv.ErrorFields));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Select(d => d.ProductID).OrderBy(x => x).ToArray(), Is.EqualTo(new[] { a.P, c.P2 }.OrderBy(x => x).ToArray()));
            TestData.DetailRow n = ds.Single(d => d.ProductID == c.P2);
            Assert.That(n.UnitPrice, Is.EqualTo(15.00m));
            Assert.That(n.Quantity, Is.EqualTo(1));
            Assert.That(n.RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("VAL-EXISTS"), Basis("EV-ORD-308"), Basis("DEC-ORD-76")]
        public void OrdTfSave_編集で商品マスタに無い明細の行の商品を存在しない別の商品に変えるとVAL_EXISTS()
        {
            Ctx c = NewCtx();
            Ln a, lz; int z;
            int o = NewEditOrderWithMissing(c, out a, out lz, out z);
            int z2 = data.NewProduct(mark: 'Z');
            data.DeleteProduct(z2);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, lz }, pv =>
            {
                OrdTfSaveLine moved = Same(lz);
                moved.ProductIDText = z2.ToString(Inv);   // OriginalProductID = Z のまま
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), moved };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[1].ProductID" }));
            Assert.That(rv.ErrorMessages, Is.Empty);
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).OrderBy(x => x).ToArray(),
                Is.EqualTo(new[] { a.P, z }.OrderBy(x => x).ToArray()));
        }

        [Test, Basis("VAL-EXISTS"), Basis("EV-ORD-308"), Basis("DEC-ORD-76")]
        public void OrdTfSave_編集で新しい行に商品マスタに無い商品を指定するとVAL_EXISTS()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            int z = data.NewProduct(mark: 'Z');
            data.DeleteProduct(z);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), NewLine(z, "10.00", "0", "1") });   // OriginalProductID = null

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[1].ProductID" }));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToArray(), Is.EqualTo(new[] { a.P }));
        }

        [Test, Basis("VAL-EXISTS"), Basis("EV-ORD-308"), Basis("DEC-ORD-76"), Basis("DEC-ORD-49")]
        public void OrdTfSave_編集で読み込み時の行だと名乗ってもDBに無ければ商品マスタに無い商品はVAL_EXISTS()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);   // o には Z の明細が無い
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            Ln lz = L(z, 50.00m, 0f, 2);
            int o2 = NewEditOrder(c, lz);   // 別の受注 o2 に Z の明細がある（ProductID だけで引く実装を除く）
            data.DeleteProduct(z);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), Same(lz) });   // OriginalProductID = Z を名乗る

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[1].ProductID" }));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToArray(), Is.EqualTo(new[] { a.P }));
            Assert.That(TestData.GetDetails(o2).Select(d => d.ProductID).ToArray(), Is.EqualTo(new[] { z }));
        }

        [Test, Basis("VAL-EXISTS"), Basis("EV-ORD-308"), Basis("DEC-ORD-76")]
        public void OrdTfSave_登録でOriginalProductIDを付けても存在しない商品はVAL_EXISTS()
        {
            Ctx c = NewCtx();
            int z = data.NewProduct(mark: 'Z');
            data.DeleteProduct(z);

            OrdTfReturnValue rv = SaveV(c, pv =>
            {
                OrdTfSaveLine l = NewLine(z, "10.00", "0", "1");
                l.OriginalProductID = z;
                l.OriginalUnitPrice = 10.00m;
                l.OriginalDiscount = 0m;
                l.OriginalQuantity = 1;
                pv.SaveLines = new List<OrdTfSaveLine> { l };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Lines[0].ProductID" }));
            AssertNothingSaved(c, rv);
        }

        [Test, Basis("EV-ORD-401"), Basis("DEC-ORD-75"), Basis("DEC-ORD-77")]
        public void OrdTfShipInit_内訳は商品名の昇順で商品マスタに無い明細は最後に商品IDの昇順()
        {
            int za, zb, pm, pa;
            NewSortProducts(out za, out zb, out pm, out pa);
            int o = data.NewOrder(orderDate: D(2199, 3, 1), requiredDate: D(2199, 12, 31), freight: 0m);
            data.NewDetail(o, pm, 10.00m, 1, 0f);   // M・Zb・A・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 2, 0f);
            data.NewDetail(o, pa, 30.00m, 1, 0f);
            data.NewDetail(o, za, 40.00m, 3, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            OrdTfReturnValue rv = ShipInit(o);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.StockLines.Select(l => l.ProductName).ToArray(), Is.EqualTo(new[]
            {
                data.ProductNames[pa], data.ProductNames[pm], MissingName(za), MissingName(zb)
            }));
            Assert.That(rv.StockLines[2].UnitsInStock, Is.Null);
            Assert.That(rv.StockLines[2].Short, Is.False);
            Assert.That(rv.StockLines[3].UnitsInStock, Is.Null);
            Assert.That(rv.StockLines[3].Short, Is.False);
        }

        [Test, Basis("EV-ORD-403"), Basis("DEC-ORD-77")]
        public void OrdTfShipCancel_商品マスタに無い明細があっても取り消せ在庫は変えない()
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, true);
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            data.NewDetail(o, z, 10.00m, 4, 0f);
            data.DeleteProduct(z);

            OrdTfReturnValue rv = ShipCancel(o, 1);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShippedDate, Is.Null);
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(7));
        }

        /// <summary>状況のデータ（日付の単位で比べる）：i〜m。顧客 A に入れる</summary>
        private Dictionary<char, int> DateUnitStatusData(string customerId)
        {
            Dictionary<char, int> m = new Dictionary<char, int>();
            Func<string, string, int> add = (req, shp) =>
                data.NewOrder(customerId: customerId, orderDate: D(2199, 3, 1), requiredDate: Day(req), shippedDate: Day(shp));
            m['i'] = add("2001/01/01 00:00", "2001/01/01 15:30");
            m['j'] = add("2001/01/01 15:30", "2001/01/02 00:00");
            m['k'] = add("2001/01/01 15:30", "2001/01/01 10:00");
            m['l'] = add("T 15:30", null);
            m['m'] = add("T-1 15:30", null);
            return m;
        }

        [Test, Basis("EV-ORD-101"), Basis("ORD-T7"), Basis("DEC-ORD-27")]
        public void OrdTfSearch_状況の判定は日付の単位で比べる()
        {
            string k = data.NewCustomer('A');
            Dictionary<char, int> m = DateUnitStatusData(k);

            OrdTfReturnValue rv = SearchCustomer(k);

            Assert.That(rv.ErrorFlag, Is.False);
            Func<char, string> status = ch => rv.Rows.Single(r => r.OrderID == m[ch]).Status;
            Assert.That(status('i'), Is.EqualTo("出荷済"));
            Assert.That(status('j'), Is.EqualTo("納期遅延"));
            Assert.That(status('k'), Is.EqualTo("出荷済"));
            Assert.That(status('l'), Is.EqualTo("未出荷"));
            Assert.That(status('m'), Is.EqualTo("納期遅延"));
        }

        [TestCase("納期遅延", "jm")]
        [TestCase("出荷済", "ijk")]
        [TestCase("未出荷", "lm")]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I05"), Basis("DEC-ORD-27")]
        public void OrdTfSearch_出荷状況の納期遅延は日付の単位で比べる(string status, string expectedKeys)
        {
            string k = data.NewCustomer('A');
            Dictionary<char, int> m = DateUnitStatusData(k);

            OrdTfReturnValue rv = Search(pv => { pv.CustomerID = k; pv.ShippedStatus = status; });

            Assert.That(rv.ErrorFlag, Is.False);
            Assert.That(Ids(rv), Is.EquivalentTo(expectedKeys.Select(ch => m[ch])));
            Assert.That(rv.TotalCount, Is.EqualTo(expectedKeys.Length), "TotalCount（OrdTfCount.xml の条件）も同じ");
        }

        [Test, Basis("DEC-ORD-83"), Basis("DEC-ORD-76"), Basis("EV-ORD-308")]
        public void OrdTfSave_編集で商品マスタに無い明細の単価と割引率と数量を変えて保存できる()
        {
            Ctx c = NewCtx();
            Ln a, lz; int z;
            int o = NewEditOrderWithMissing(c, out a, out lz, out z);   // Z：50.00・割引 0・数量 2

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, lz }, pv =>
            {
                OrdTfSaveLine s = Same(lz);   // OriginalProductID = Z・ProductIDText = Z のまま
                s.UnitPriceText = "15.00";
                s.DiscountText = "0.25";
                s.QuantityText = "5";
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), s };
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage + string.Join(",", rv.ErrorFields));
            Assert.That(rv.ErrorFields, Is.Empty);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            TestData.DetailRow dz = ds.Single(d => d.ProductID == z);
            Assert.That(dz.UnitPrice, Is.EqualTo(15.00m));
            Assert.That(dz.Discount, Is.EqualTo(0.25m));
            Assert.That(dz.Quantity, Is.EqualTo(5));
            Assert.That(dz.RowVersion, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == a.P).RowVersion, Is.EqualTo(1), "A は変えない");
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        // ================================================================ 受注管理の D 層を自動生成の Dao に置き換える回の守り（OrdTfGenDao）
        // 仕様：docs/spec/test3-testfirst-OrdTfGenDao-tests.md の 3 章。置き換える前の今の作りで通る（振る舞いを変えない回）。

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で明細の行バージョンが進んでいても明細を更新できる()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            TestData.BumpDetail(o, m.P);   // M の明細の行バージョン 2（受注は 1 のまま。他の利用者が明細だけを更新した状態）

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv => pv.SaveLines[1].QuantityText = "5");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(rv.RowVersion, Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.Quantity, Is.EqualTo(5));
            Assert.That(dm.RowVersion, Is.EqualTo(3), "2 + 1");
            TestData.DetailRow da = ds.Single(d => d.ProductID == a.P);
            Assert.That(da.Quantity, Is.EqualTo(12));
            Assert.That(da.RowVersion, Is.EqualTo(1), "変えていない行に触れない");
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("共通仕様 3 節"), Basis("OD-T6")]
        public void OrdTfSave_編集で明細の割引率だけ変えた行も更新される()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.SaveLines[0].DiscountText = "0.125");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.DetailRow d = TestData.GetDetails(o).Single(x => x.ProductID == a.P);
            Assert.That(d.Discount, Is.EqualTo(0.125m));
            Assert.That(d.UnitPrice, Is.EqualTo(100.00m));
            Assert.That(d.Quantity, Is.EqualTo(12));
            Assert.That(d.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("OD-T3"), Basis("EV-ORD-308"), Basis("DEC-ORD-49"), Basis("ERR-BIZ")]
        public void OrdTfSave_編集で別の受注にしか無い廃番商品を読み込み時の行だと名乗っても足せない()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitPrice: 5.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            Ln lq = L(q, 5.00m, 0f, 1);
            int o = NewEditOrder(c, a);       // o に Q の明細は無い
            int o2 = NewEditOrder(c, lq);     // 別の受注 o2 にだけ Q の明細がある

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                OrdTfSaveLine l = NewLine(q, "5.00", "0", "1");
                l.OriginalProductID = q;      // 細工した入力：読み込み時の行だと名乗る（DB に (o, Q) の明細は無い）
                l.OriginalUnitPrice = 5.00m;
                l.OriginalDiscount = 0m;
                l.OriginalQuantity = 1;
                pv.SaveLines.Add(l);
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDiscontinued));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToList(), Is.EqualTo(new List<int> { a.P }), "Q の行は入らない");
            Assert.That(TestData.GetDetails(o2).Select(d => d.ProductID).ToList(), Is.EqualTo(new List<int> { q }), "o2 は変わらない");
        }

        [Test, Basis("EV-ORD-308"), Basis("DEC-ORD-100")]
        public void OrdTfSave_編集で出荷済の受注に保存を求めても出荷日は変わらない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = data.NewOrder(customerId: c.K, employeeId: c.E, orderDate: D(2199, 3, 5), requiredDate: D(2199, 4, 1), shippedDate: D(2199, 3, 6),
                shipVia: c.S, freight: 5.00m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, a.P, a.Price, a.Qty, a.Disc);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "9.25");

            Assert.That(rv.ErrorFlag, Is.True, "DEC-ORD-100：ERR-BIZ で止める");
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShipped));
            Assert.That(TestData.GetOrder(o).ShippedDate, Is.EqualTo(D(2199, 3, 6)));
        }

        // ---------------------------------------------------------------- OrdTfComplete：出荷済の受注の編集の保存（DEC-ORD-100）

        /// <summary>出荷日 shipped（Day の書き方）の受注を入れる（顧客 K・担当者 E・配送業者 S・送料 5.00・出荷先に値）</summary>
        private int NewShippedOrder(Ctx c, string shipped)
        {
            return data.NewOrder(customerId: c.K, employeeId: c.E, orderDate: D(2199, 3, 5), requiredDate: D(2199, 4, 1), shippedDate: Day(shipped),
                shipVia: c.S, freight: 5.00m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo", shipPostalCode: "104-0061", shipCountry: "Japan");
        }

        /// <summary>受注の全列が同じ</summary>
        private static void AssertSameOrder(TestData.OrderRow e, TestData.OrderRow a, string what)
        {
            Assert.That(a, Is.Not.Null, what);
            Assert.That(a.CustomerID, Is.EqualTo(e.CustomerID), what + " CustomerID");
            Assert.That(a.EmployeeID, Is.EqualTo(e.EmployeeID), what + " EmployeeID");
            Assert.That(a.OrderDate, Is.EqualTo(e.OrderDate), what + " OrderDate");
            Assert.That(a.RequiredDate, Is.EqualTo(e.RequiredDate), what + " RequiredDate");
            Assert.That(a.ShippedDate, Is.EqualTo(e.ShippedDate), what + " ShippedDate");
            Assert.That(a.ShipVia, Is.EqualTo(e.ShipVia), what + " ShipVia");
            Assert.That(a.Freight, Is.EqualTo(e.Freight), what + " Freight");
            Assert.That(a.ShipName, Is.EqualTo(e.ShipName), what + " ShipName");
            Assert.That(a.ShipAddress, Is.EqualTo(e.ShipAddress), what + " ShipAddress");
            Assert.That(a.ShipCity, Is.EqualTo(e.ShipCity), what + " ShipCity");
            Assert.That(a.ShipRegion, Is.EqualTo(e.ShipRegion), what + " ShipRegion");
            Assert.That(a.ShipPostalCode, Is.EqualTo(e.ShipPostalCode), what + " ShipPostalCode");
            Assert.That(a.ShipCountry, Is.EqualTo(e.ShipCountry), what + " ShipCountry");
            Assert.That(a.RowVersion, Is.EqualTo(e.RowVersion), what + " RowVersion");
        }

        /// <summary>明細が同じ（行の集合と、各行の単価・数量・割引率・RowVersion）</summary>
        private static void AssertSameDetails(List<TestData.DetailRow> e, List<TestData.DetailRow> a, string what)
        {
            Assert.That(a.Select(d => d.ProductID).OrderBy(i => i).ToList(), Is.EqualTo(e.Select(d => d.ProductID).OrderBy(i => i).ToList()), what + " 明細の商品");
            foreach (TestData.DetailRow x in e)
            {
                TestData.DetailRow y = a.Single(d => d.ProductID == x.ProductID);
                Assert.That(y.UnitPrice, Is.EqualTo(x.UnitPrice), what + " 単価 " + x.ProductID);
                Assert.That(y.Quantity, Is.EqualTo(x.Quantity), what + " 数量 " + x.ProductID);
                Assert.That(y.Discount, Is.EqualTo(x.Discount), what + " 割引率 " + x.ProductID);
                Assert.That(y.RowVersion, Is.EqualTo(x.RowVersion), what + " 明細の RowVersion " + x.ProductID);
            }
        }

        [TestCase("2199/03/06")]
        [TestCase("T")]
        [Basis("DEC-ORD-100"), Basis("EV-ORD-308"), Basis("ORD-T4"), Basis("ERR-BIZ")]
        public void OrdTfSave_編集で出荷済の受注はERR_BIZで止まり受注と明細は何も更新されない(string shipped)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int px = data.NewProduct(mark: 'X', unitPrice: 20.00m);
            string k2 = data.NewCustomer('K');
            int o = NewShippedOrder(c, shipped);
            data.NewDetail(o, a.P, a.Price, a.Qty, a.Disc);
            data.NewDetail(o, m.P, m.Price, m.Qty, m.Disc);
            TestData.OrderRow row0 = TestData.GetOrder(o);
            List<TestData.DetailRow> ds0 = TestData.GetDetails(o);
            Assert.That(row0.RowVersion, Is.EqualTo(1), "前提");
            Assert.That(row0.ShippedDate, Is.Not.Null, "前提：出荷済");

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.CustomerID = k2;
                pv.FreightText = "9.25";
                pv.ShipName = "Changed Co";
                pv.SaveLines = new List<OrdTfSaveLine> { WithQty(m, "9"), NewLine(px, "20.00", "0", "1") };
                pv.DeletedProductIDs = new List<int> { a.P };
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgShipped));
            AssertSameOrder(row0, TestData.GetOrder(o), "受注");
            AssertSameDetails(ds0, TestData.GetDetails(o), "明細");
        }

        [Test, Basis("DEC-ORD-87"), Basis("DEC-ORD-100"), Basis("ERR-CONFLICT"), Basis("EV-ORD-308"), Basis("ORD-T4")]
        public void OrdTfSave_編集で出荷済で行バージョンも古ければERR_CONFLICT()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            TestData.ShipOrder(o);   // 他の利用者の出荷確定（出荷日＝今日・RowVersion 2）
            TestData.OrderRow row0 = TestData.GetOrder(o);
            List<TestData.DetailRow> ds0 = TestData.GetDetails(o);
            Assert.That(row0.RowVersion, Is.EqualTo(2), "前提");

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "9.25");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessage, Is.EqualTo(MsgConflict), "出荷済の文言ではない");
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(5.00m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            Assert.That(row.ShippedDate, Is.EqualTo(DateTime.Today));
            AssertSameOrder(row0, row, "受注");
            AssertSameDetails(ds0, TestData.GetDetails(o), "明細");
        }

        [Test, Basis("DEC-ORD-100"), Basis("ORD-T4")]
        public void OrdTfSave_編集で同じ顧客の別の受注が出荷済でも未出荷の受注は保存できる()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            int o2 = NewShippedOrder(c, "2199/03/06");   // 同じ顧客・担当者・配送業者の出荷済の受注
            data.NewDetail(o2, a.P, a.Price, a.Qty, a.Disc);
            TestData.OrderRow row2 = TestData.GetOrder(o2);
            List<TestData.DetailRow> ds2 = TestData.GetDetails(o2);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "9.25");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(9.25m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            AssertSameOrder(row2, TestData.GetOrder(o2), "o2");
            AssertSameDetails(ds2, TestData.GetDetails(o2), "o2 の明細");
        }

        [Test, Basis("EV-ORD-308"), Basis("DEC-ORD-100"), Basis("ERR-VALIDATION")]
        public void OrdTfSave_編集で出荷済の受注でも検証の違反が先に返る()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewShippedOrder(c, "2199/03/06");
            data.NewDetail(o, a.P, a.Price, a.Qty, a.Disc);
            TestData.OrderRow row0 = TestData.GetOrder(o);
            List<TestData.DetailRow> ds0 = TestData.GetDetails(o);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.FreightText = "-1");

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorFields, Is.EquivalentTo(new[] { "Freight" }), "検証の違反が先（手順 1）");
            Assert.That(rv.ErrorMessage, Is.Not.EqualTo(MsgShipped), "出荷済の文言ではない");
            AssertSameOrder(row0, TestData.GetOrder(o), "受注");
            AssertSameDetails(ds0, TestData.GetDetails(o), "明細");
        }

        [Test, Basis("DEC-ORD-100"), Basis("EV-ORD-308")]
        public void OrdTfSave_登録は出荷済の受注のIDが付いていても新しい受注が入る()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o2 = NewShippedOrder(c, "2199/03/06");
            data.NewDetail(o2, a.P, a.Price, a.Qty, a.Disc);
            TestData.OrderRow row2 = TestData.GetOrder(o2);
            List<TestData.DetailRow> ds2 = TestData.GetDetails(o2);

            OrdTfReturnValue rv = SaveV(c, pv => pv.OrderID = o2);   // 登録（Mode = "new"）に受注 ID を付ける

            TestData.OrderRow row = AssertSaved(rv);
            Assert.That(rv.OrderID, Is.Not.EqualTo(o2), "新しい受注");
            Assert.That(row.ShippedDate, Is.Null);
            Assert.That(row.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(rv.OrderID).Count, Is.EqualTo(1));
            AssertSameOrder(row2, TestData.GetOrder(o2), "o2");
            AssertSameDetails(ds2, TestData.GetDetails(o2), "o2 の明細");
        }

        [Test, Basis("VAL-NUMERIC"), Basis("EV-ORD-308")]
        public void OrdTfSave_編集で送料_単価_割引率を0にして保存できる()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                pv.FreightText = "0";
                pv.SaveLines[0].UnitPriceText = "0";
                pv.SaveLines[0].DiscountText = "0";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(0m));
            Assert.That(row.RowVersion, Is.EqualTo(2));
            TestData.DetailRow d = TestData.GetDetails(o).Single(x => x.ProductID == a.P);
            Assert.That(d.UnitPrice, Is.EqualTo(0m));
            Assert.That(d.Discount, Is.EqualTo(0m));
            Assert.That(d.Quantity, Is.EqualTo(12));
            Assert.That(d.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308")]
        public void OrdTfSave_編集で顧客を変えると受注の顧客が更新される()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);
            string k2 = data.NewCustomer('L');

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv => pv.CustomerID = k2);

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.CustomerID, Is.EqualTo(k2));
            Assert.That(row.RowVersion, Is.EqualTo(2));
        }

        // ================================================================ OrdTfTidy4（テスト仕様 docs/spec/test3-testfirst-OrdTfTidy4-tests.md）

        /// <summary>A：編集の保存の重複で、DB に残る既存の明細も数える（A-1）。形 1：A だけの受注に A を名乗らない新しい行／形 2：A・M の受注で [M, 名乗らない A]／形 3：[A, 名乗りを取られた M の行]</summary>
        [Test, Basis("VAL-DUP"), Basis("OD-T1"), Basis("EV-ORD-308"), Basis("DEC-ORD-49"), Basis("DEC-CMN-04")]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void OrdTfSave_編集で読み込み時の行と名乗らない同じ商品の新しい行は重複の違反(int shape)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = shape == 1 ? NewEditOrder(c, a) : NewEditOrder(c, a, m);
            Ln[] loaded = shape == 1 ? new[] { a } : new[] { a, m };
            TestData.OrderRow rowBefore = TestData.GetOrder(o);
            List<TestData.DetailRow> dsBefore = TestData.GetDetails(o);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, loaded, pv =>
            {
                if (shape == 1) pv.SaveLines = new List<OrdTfSaveLine> { NewLine(a.P, "30.00", "0", "7") };
                else if (shape == 2) pv.SaveLines = new List<OrdTfSaveLine> { Same(m), NewLine(a.P, "30.00", "0", "7") };
                else
                {
                    OrdTfSaveLine second = NewLine(m.P, "30.00", "0", "7");
                    second.OriginalProductID = a.P;   // 1 行目（A のまま）が先に A の名乗りを取るので、この名乗りは認められない
                    pv.SaveLines = new List<OrdTfSaveLine> { Same(a), second };
                }
            });

            Assert.That(rv.ErrorFlag, Is.True);
            Assert.That(rv.ErrorMessages, Does.Contain(MsgDup));
            Assert.That(rv.ErrorFields, Is.Empty);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(1));
            AssertSameOrder(rowBefore, TestData.GetOrder(o), "受注");
            AssertSameDetails(dsBefore, TestData.GetDetails(o), "明細");
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6"), Basis("OD-T1"), Basis("DEC-ORD-49")]
        public void OrdTfSave_編集で削除の印を付けた商品の新しい行は通る()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            TestData.DetailRow mBefore = TestData.GetDetails(o).Single(d => d.ProductID == m.P);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                pv.SaveLines = new List<OrdTfSaveLine> { Same(m), NewLine(a.P, "30.00", "0", "7") };
                pv.DeletedProductIDs = new List<int> { a.P };
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            TestData.DetailRow da = ds.Single(d => d.ProductID == a.P);
            Assert.That(da.UnitPrice, Is.EqualTo(30.00m), "A は新しい行の値");
            Assert.That(da.Discount, Is.EqualTo(0m));
            Assert.That(da.Quantity, Is.EqualTo(7));
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.UnitPrice, Is.EqualTo(mBefore.UnitPrice), "M は読み込んだまま");
            Assert.That(dm.Discount, Is.EqualTo(mBefore.Discount));
            Assert.That(dm.Quantity, Is.EqualTo(mBefore.Quantity));
            Assert.That(dm.RowVersion, Is.EqualTo(mBefore.RowVersion));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T1"), Basis("DEC-ORD-49")]
        [TestCase(false)]
        [TestCase(true)]
        public void OrdTfSave_編集で読み込み時の行と名乗って送る行は重複にならない(bool changeQuantityOfA)
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            TestData.DetailRow mBefore = TestData.GetDetails(o).Single(d => d.ProductID == m.P);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
            {
                if (changeQuantityOfA) pv.SaveLines[0].QuantityText = "13";
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == a.P).Quantity, Is.EqualTo(changeQuantityOfA ? 13 : 12));
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.UnitPrice, Is.EqualTo(mBefore.UnitPrice));
            Assert.That(dm.Discount, Is.EqualTo(mBefore.Discount));
            Assert.That(dm.Quantity, Is.EqualTo(mBefore.Quantity));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6"), Basis("OD-T1"), Basis("DEC-ORD-49")]
        public void OrdTfSave_編集で商品を変えた行の変更前の商品の新しい行は通る()
        {
            Ctx c = NewCtx();
            int pn = data.NewProduct(mark: 'N', unitPrice: 30.00m);
            Ln a = L(c.P1, 100.00m, 0.15f, 12);
            int o = NewEditOrder(c, a);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
            {
                OrdTfSaveLine changed = Same(a);
                changed.ProductIDText = pn.ToString(Inv);   // OriginalProductID は A のまま（商品を A から N に変えた行）
                pv.SaveLines = new List<OrdTfSaveLine> { changed, NewLine(a.P, "30.00", "0", "7") };
            });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            TestData.DetailRow dn = ds.Single(d => d.ProductID == pn);
            Assert.That(dn.UnitPrice, Is.EqualTo(100.00m));
            Assert.That(dn.Discount, Is.EqualTo(0.15m));
            Assert.That(dn.Quantity, Is.EqualTo(12));
            TestData.DetailRow da = ds.Single(d => d.ProductID == a.P);
            Assert.That(da.UnitPrice, Is.EqualTo(30.00m), "A は新しい行の値");
            Assert.That(da.Discount, Is.EqualTo(0m));
            Assert.That(da.Quantity, Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T1")]
        public void OrdTfSave_編集でほかの受注にしか無い商品の新しい行は重複でない()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a);
            int o2 = NewEditOrder(c, m);   // 別の受注 o2 に M の明細がある
            TestData.OrderRow row2 = TestData.GetOrder(o2);
            List<TestData.DetailRow> ds2 = TestData.GetDetails(o2);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a }, pv =>
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a), NewLine(m.P, "30.00", "0", "7") });

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == a.P).Quantity, Is.EqualTo(12), "A は読み込んだまま");
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.UnitPrice, Is.EqualTo(30.00m));
            Assert.That(dm.Discount, Is.EqualTo(0m));
            Assert.That(dm.Quantity, Is.EqualTo(7));
            AssertSameOrder(row2, TestData.GetOrder(o2), "o2");
            AssertSameDetails(ds2, TestData.GetDetails(o2), "o2 の明細");
        }

        [Test, Basis("EV-ORD-308"), Basis("OD-T6")]
        public void OrdTfSave_編集で送られなかった既存の明細は削除の印が無ければ残る()
        {
            Ctx c = NewCtx();
            Ln a = L(c.P1, 100.00m, 0.15f, 12), m = L(c.P2, 50.00m, 0.25f, 2);
            int o = NewEditOrder(c, a, m);
            TestData.DetailRow mBefore = TestData.GetDetails(o).Single(d => d.ProductID == m.P);

            OrdTfReturnValue rv = SaveEdit(c, o, 1, new[] { a, m }, pv =>
                pv.SaveLines = new List<OrdTfSaveLine> { Same(a) });   // 削除の印は無し。M は送らない

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            Assert.That(TestData.GetRowVersion(o), Is.EqualTo(2));
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Count, Is.EqualTo(2));
            Assert.That(ds.Single(d => d.ProductID == a.P).Quantity, Is.EqualTo(12), "A は読み込んだまま");
            TestData.DetailRow dm = ds.Single(d => d.ProductID == m.P);
            Assert.That(dm.UnitPrice, Is.EqualTo(mBefore.UnitPrice), "M は呼ぶ前と同じ値で残る");
            Assert.That(dm.Discount, Is.EqualTo(mBefore.Discount));
            Assert.That(dm.Quantity, Is.EqualTo(mBefore.Quantity));
            Assert.That(dm.RowVersion, Is.EqualTo(mBefore.RowVersion));
        }

        // B：出荷の確定の送料の上限（DEC-ORD-103。整数 922337203685477 を超えたら違反）

        [Test, Basis("DEC-ORD-103"), Basis("VAL-NUMERIC"), Basis("EV-ORD-402")]
        public void OrdTfShipSave_送料が上限ちょうどは通る()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);

            OrdTfReturnValue rv = ShipSave(c, o, pv => pv.FreightText = "922337203685477");

            Assert.That(rv.ErrorFlag, Is.False, rv.ErrorMessage);
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.Freight, Is.EqualTo(922337203685477m));
            Assert.That(row.ShippedDate, Is.EqualTo(D(2199, 3, 10)));
            Assert.That(row.ShipVia, Is.EqualTo(c.S1));
            Assert.That(TestData.GetUnitsInStock(c.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(c.P2), Is.EqualTo(5));
        }

        [Test, Basis("DEC-ORD-103"), Basis("VAL-NUMERIC"), Basis("EV-ORD-402")]
        [TestCase("922337203685477.5", false)]
        [TestCase("922337203685478", false)]
        [TestCase("922337203685478", true)]
        [TestCase("1000000000000000000", false)]
        public void OrdTfShipSave_送料が上限を超えると違反(string text, bool shipped)
        {
            ShipCtx c = NewShipCtx(7, 5);
            int o = NewShipOrder(c, shipped);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = shipped
                ? Call("OrdTfShipSave", pv => { ShipUpdateInput(c, o, pv); pv.FreightText = text; })
                : ShipSave(c, o, pv => pv.FreightText = text);

            AssertShipViolation(c, o, rv, before, "Freight");
            Assert.That(rv.ErrorFieldMessages[0], Is.Not.Null.And.Not.Empty);
        }

        [Test, Basis("DEC-ORD-103"), Basis("VAL-NUMERIC"), Basis("VAL-DATE"), Basis("EV-ORD-402"), Basis("共通仕様 6 節（全項目をまとめて検証）")]
        public void OrdTfShipSave_送料の上限超えと出荷日の不正はまとめて返す()
        {
            ShipCtx c = NewShipCtx();
            int o = NewShipOrder(c, false);
            ShipSnap before = Snap(o, c.P1, c.P2);

            OrdTfReturnValue rv = ShipSave(c, o, pv => { pv.ShippedDateText = "abc"; pv.FreightText = "922337203685478"; });

            AssertShipViolation(c, o, rv, before, "ShippedDate", "Freight");
        }
    }
}
