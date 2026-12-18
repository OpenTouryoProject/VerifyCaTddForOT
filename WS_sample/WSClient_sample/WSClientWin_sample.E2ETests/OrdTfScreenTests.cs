using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>受注一覧の E2E：起動（E）・初期表示（I）・検索（Q）・ページ移動のボタン（G）</summary>
    [TestFixture]
    public class OrdTfScreenTests : OrdTfTestBase
    {
        // ---------------------------------------------------------------- E：起動

        [Test]
        [Basis("規約：WindowsForms")]
        [TestCase("受注一覧")]
        [TestCase("サンプル画面")]
        public void E1_起動_選択ダイアログで選んだ画面が開く(string choice)
        {
            Window dlg = this.StartToSelectDialog();
            AutomationElement ord = null, sample = null;
            Assert.That(() => (ord = Ui.Find(dlg, "btnSelectOrdTf")) != null, Is.True.After(10000, 100), "要素が無い：btnSelectOrdTf");
            Assert.That(() => (sample = Ui.Find(dlg, "btnSelectForm1")) != null, Is.True.After(10000, 100), "要素が無い：btnSelectForm1");
            Ui.InvokeAsync(choice == "受注一覧" ? ord : sample);

            if (choice == "受注一覧")
            {
                Window w = this.App.WaitWindow("OrdTfList");
                Assert.That(w.Name, Is.EqualTo("受注一覧"), "窓のタイトル");
                Assert.That(this.App.Window("Form1"), Is.Null, "Form1 が開いている");
            }
            else
            {
                this.App.WaitWindow("Form1");
                Assert.That(this.App.Window("OrdTfList"), Is.Null, "OrdTfList が開いている");
            }
        }

        // ---------------------------------------------------------------- I：初期表示

        [Test]
        [Basis("EV-ORD-101"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05")]
        public void I1_初期表示_選択肢と既定の条件()
        {
            string k = this.NewCustomerK();
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            this.data.NewEmployee(last, first);
            this.OpenOrdTf();

            Assert.That(Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("すべて"));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(""));
            Assert.That(Ui.ComboSelected(this.C("ddlEmployee")), Is.EqualTo(""));
            List<string> customers = Ui.ComboItems(this.C("ddlCustomer"));
            Assert.That(customers.Count, Is.GreaterThan(0), "ddlCustomer の選択肢");
            Assert.That(customers[0], Is.EqualTo(""), "ddlCustomer の先頭の選択肢");
            Assert.That(customers, Does.Contain(this.data.CustomerNames[k]));
            List<string> employees = Ui.ComboItems(this.C("ddlEmployee"));
            Assert.That(employees.Count, Is.GreaterThan(0), "ddlEmployee の選択肢");
            Assert.That(employees[0], Is.EqualTo(""), "ddlEmployee の先頭の選択肢");
            Assert.That(employees, Does.Contain(last + " " + first));
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo(""));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo(""));
            Assert.That(this.T("lblOrderDateFromError"), Is.EqualTo(""));
            Assert.That(this.T("lblOrderDateToError"), Is.EqualTo(""));
            Assert.That(Ui.ComboItems(this.C("ddlShippedStatus")), Is.EqualTo(new List<string> { "すべて", "未出荷", "出荷済", "納期遅延" }));
        }

        [Test]
        [Basis("EV-ORD-101"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"), Basis("共通仕様 4 節"), Basis("DEC-CMN-08"), Basis("DEC-ORD-20")]
        public void I2_初期表示_一覧とページ情報()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 21, Start2197);
            this.OpenOrdTf();

            this.Eventually(() => this.Rows().Count, Is.EqualTo(20), "dgvOrderList の行数");
            AutomationElement grid = this.C("dgvOrderList");
            Assert.That(Ui.GridHeaders(grid).Take(9).ToList(),
                Is.EqualTo(new List<string> { "受注 ID", "顧客名", "担当者名", "受注日", "要求納期", "出荷日", "配送業者", "合計金額", "状況" }), "列見出し");
            string total = this.T("lblTotalCount");
            Match tm = Regex.Match(total, @"^全 (\d+) 件$");
            Assert.That(tm.Success, Is.True, "lblTotalCount：" + total);
            Assert.That(int.Parse(tm.Groups[1].Value), Is.GreaterThanOrEqualTo(21), "lblTotalCount");
            Assert.That(this.T("lblPageInfo"), Does.Match(@"^1 / \d+ ページ$"), "lblPageInfo");
            Assert.That(this.PageNo(), Is.EqualTo("1"), "txtPageNo");
            List<AutomationElement> rowEls = Ui.GridRowElements(grid, Ui.GridHeaderElements(grid).Count);
            Assert.That(rowEls.Count, Is.GreaterThan(0), "行の要素");
            Assert.That(Ui.AnyCellEditable(rowEls[0]), Is.False, "セルが編集できる");

            // 既定の並び：受注日の降順（同じ日は受注 ID の降順）。受注日が NULL の行は末尾（空になる）
            List<string[]> rows = this.Rows();
            for (int i = 1; i < rows.Count; i++)
            {
                string pd = rows[i - 1][3], cd = rows[i][3];
                if (cd == "") continue;              // NULL は末尾（以降はすべて NULL であること）
                Assert.That(pd, Is.Not.EqualTo(""), "受注日が NULL の行の後に、受注日のある行がある（行 " + i + "）");
                int c = string.CompareOrdinal(pd, cd);
                Assert.That(c, Is.GreaterThanOrEqualTo(0), "受注日が降順でない（行 " + i + "）：" + pd + " → " + cd);
                if (c == 0)
                    Assert.That(int.Parse(rows[i - 1][0]), Is.GreaterThan(int.Parse(rows[i][0])), "同じ受注日で受注 ID が降順でない（行 " + i + "）");
            }
            for (int i = 1; i < rows.Count; i++)
                if (rows[i - 1][3] == "") Assert.That(rows[i][3], Is.EqualTo(""), "NULL の後に NULL でない行（行 " + i + "）");
        }

        [Test]
        [Basis("規約：画面共通"), Basis("SC-ORD-01-B01"), Basis("SC-ORD-01-B05"), Basis("DEC-CMN-13")]
        public void I3_初期表示_ボタン()
        {
            string k = this.NewCustomerK();
            this.data.NewOrdersSequence(k, 21, Start2197);
            this.OpenOrdTf();

            List<AutomationElement> mains = Ui.FindByPrefix(this.C("pnlFooter"), "btnMain");
            Assert.That(mains.Count, Is.EqualTo(5), "pnlFooter の btnMain の数");
            Assert.That(this.IsEnabled("btnMain1"), Is.True, "btnMain1 の活性");
            Assert.That(this.T("btnMain1"), Is.EqualTo("検索"), "btnMain1 のキャプション");
            foreach (string id in new[] { "btnMain2", "btnMain3", "btnMain4", "btnMain5" })
                Assert.That(this.IsEnabled(id), Is.False, id + " の活性");
            this.Eventually(() => this.Pager(), Is.EqualTo("0011"), "ページ移動のボタンの活性（先頭・前・次・末尾）");
            Assert.That(this.IsEnabled("txtPageNo"), Is.True, "txtPageNo の活性");
        }

        [Test]
        [Basis("規約：WindowsForms")]
        public void I4_初期表示_サービス論理名のドロップダウン()
        {
            this.OpenOrdTf();

            AutomationElement ddl = this.C("ddlTransmission");
            Assert.That(Ui.Enabled(ddl), Is.True, "ddlTransmission の活性");
            Assert.That(Ui.ComboSelected(ddl), Is.EqualTo("ASP.NET WebAPI呼出（E2E 中継）"), "選択項目");
            Assert.That(Ui.ComboItems(ddl), Does.Contain("ASP.NET WebAPI呼出（E2E 中継）"));
            this.Eventually(() => this.Rows().Count, Is.EqualTo(20), "dgvOrderList の行数");
            Assert.That(Ui.FindByPrefix(this.C("pnlFooter"), "ddlTransmission").Count, Is.EqualTo(0), "ddlTransmission が pnlFooter の中にある");
        }

        // ---------------------------------------------------------------- Q：検索

        [Test]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"), Basis("共通仕様 3 節"), Basis("共通仕様 4 節")]
        public void Q1_検索_顧客で絞った一覧の表示()
        {
            string k = this.NewCustomerK();
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('E');
            int e = this.data.NewEmployee(last, first);
            int s = this.data.NewShipper(mark: 'S');
            int p = this.data.NewProduct();
            int newer = this.data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2197, 3, 5, 15, 30, 0),
                requiredDate: new DateTime(2197, 4, 1), shippedDate: null, shipVia: s, freight: 34.50m);
            this.data.NewDetail(newer, p, 100.00m, 12, 0f);
            int older = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), freight: 0m);
            this.OpenOrdTf();

            this.SelectCustomer(k);
            this.Search();

            this.ExpectRows(new[] { newer, older });
            List<string[]> rows = this.Rows();
            Assert.That(rows[0].Take(9).ToArray(), Is.EqualTo(new[] { Id(newer), this.data.CustomerNames[k], last + " " + first, "2197/03/05", "2197/04/01", "", this.data.ShipperNames[s], "1,234.50", "未出荷" }), "先頭行");
            Assert.That(rows[0].Length, Is.GreaterThanOrEqualTo(10), "先頭行に操作列（10 番目のセル）がある（SC-ORD-01-I06 列 10。OrdTfShipCase5 の SW-01。読めなければ 38-1）");
            Assert.That(rows[0][9], Is.EqualTo("出荷更新"), "先頭行の操作列の文字（未出荷の行）");
            Assert.That(new[] { rows[1][2], rows[1][4], rows[1][5], rows[1][6], rows[1][7] }, Is.EqualTo(new[] { "", "", "", "", "0.00" }), "2 行目（担当者名・要求納期・出荷日・配送業者・合計金額）");
            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(2));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05")]
        public void Q2_検索_すべての条件の指定()
        {
            string k = this.NewCustomerK();
            string l1 = TestData.NewLastName('A'), f1 = TestData.NewFirstName('A');
            string l2 = TestData.NewLastName('B'), f2 = TestData.NewFirstName('B');
            int e1 = this.data.NewEmployee(l1, f1);
            int e2 = this.data.NewEmployee(l2, f2);
            DateTime req = new DateTime(2199, 12, 31);
            this.data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2197, 5, 10), requiredDate: req);
            this.data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2197, 5, 20), requiredDate: req);
            this.data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2197, 5, 20), requiredDate: req, shippedDate: new DateTime(2197, 5, 25));
            this.data.NewOrder(customerId: k, employeeId: e2, orderDate: new DateTime(2197, 5, 20), requiredDate: req);
            this.data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2197, 6, 1), requiredDate: req);
            // 期待の 1 行：(E1, 2197/05/20, 未出荷) = 2 件目
            this.OpenOrdTf();

            this.SelectCustomer(k);
            this.SelectEmployee(l1, f1);
            this.SetFrom("2197/05/15");
            this.SetTo("2197/05/20");
            this.SelectStatus("未出荷");
            this.Search();

            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(1)), "lblTotalCount");
            Assert.That(this.Rows().Count, Is.EqualTo(1), "一覧の行数");
            string[] row = this.Rows()[0];
            Assert.That(new[] { row[3], row[8], row[2] }, Is.EqualTo(new[] { "2197/05/20", "未出荷", l1 + " " + f1 }), "行の（受注日・状況・担当者名）");
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[k]));
            Assert.That(Ui.ComboSelected(this.C("ddlEmployee")), Is.EqualTo(l1 + " " + f1));
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("2197/05/15"));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo("2197/05/20"));
            Assert.That(Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("未出荷"));
        }

        [Test]
        [Basis("EV-ORD-102"), Basis("SC-ORD-01-I05")]
        public void Q3_検索_出荷状況の選択が一覧に効く()
        {
            string k = this.NewCustomerK();
            this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2000, 1, 1));
            this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 2), requiredDate: new DateTime(2199, 12, 31), shippedDate: new DateTime(2001, 1, 1));
            this.OpenOrdTf();

            this.SelectCustomer(k);
            this.SelectStatus("納期遅延");
            this.Search();

            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(TotalText(1)), "lblTotalCount");
            Assert.That(this.Rows().Select(r => r[8]).ToList(), Is.EqualTo(new List<string> { "納期遅延" }), "状況の列");
        }

        [Test]
        [Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-02"), Basis("DEC-CMN-10"), Basis("共通仕様 4 節"), Basis("決定 1")]
        public void Q4_検索_0件の知らせ_エラーにしない()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            this.OpenOrdTf();

            this.SelectCustomer(l);
            this.Search();
            this.Eventually(() => this.Rows().Count, Is.EqualTo(1), "L の検索の一覧");
            this.SelectCustomer(k);
            this.Search();

            this.ExpectMessages(Msg(Info, MsgNone));
            this.Eventually(() => this.Rows().Count, Is.EqualTo(0), "一覧の行数");
            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(0));
            Assert.That(this.IsEnabled("txtPageNo"), Is.True, "txtPageNo の活性");
        }

        [Test]
        [Basis("VAL-DATE"), Basis("EV-ORD-102"), Basis("DEC-CMN-04"), Basis("共通仕様 4 節"), Basis("決定 1")]
        public void Q5_検索_開始が終了より後は共通メッセージ領域()
        {
            this.OpenOrdTf();

            this.SetFrom("2197/03/11");
            this.SetTo("2197/03/10");
            this.Search(false);

            this.ExpectMessages(Msg(Err, MsgRelation));
            Assert.That(this.FieldError(true), Is.EqualTo(""));
            Assert.That(this.FieldError(false), Is.EqualTo(""));
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("2197/03/11"));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo("2197/03/10"));
        }

        [Test]
        [Basis("DEC-ORD-03"), Basis("ERR-VALIDATION"), Basis("EV-ORD-102"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("決定 1"), Basis("決定 3")]
        [TestCase("前後関係の違反")]
        [TestCase("形式の違反")]
        public void Q6_検索_検証エラーでは直前の一覧を残す(string kind)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 2, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            List<int> expected = new List<int> { ids[1], ids[0] };
            this.ExpectRows(expected);

            this.Violate(kind == "前後関係の違反" ? "前後関係" : "形式");

            this.ExpectRows(expected);
            this.ExpectView(PageInfoText(1, 1), 1, null, TotalText(2));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[k]));
            if (kind == "前後関係の違反")
            {
                this.ExpectMessages(Msg(Err, MsgRelation));
                this.ExpectFieldErrors("", "");
                Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("2197/03/11"));
                Assert.That(this.T("txtOrderDateTo"), Is.EqualTo("2197/03/10"));
            }
            else
            {
                this.ExpectMessages();
                this.ExpectFieldErrors(MsgFormat, "");
                Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo("abc"));
                Assert.That(this.T("txtOrderDateTo"), Is.EqualTo(""));
            }
        }

        [Test]
        [Basis("EV-ORD-101"), Basis("SC-ORD-01-I06"), Basis("共通仕様の状況の判定")]
        public void Q7_検索_状況の文言()
        {
            string k = this.NewCustomerK();
            int late = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2000, 1, 1));
            int done = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 2), requiredDate: new DateTime(2199, 12, 31), shippedDate: new DateTime(2001, 1, 1));
            this.OpenOrdTf();

            this.SelectCustomer(k);
            this.Search();

            this.Eventually(() => this.Rows().Count, Is.EqualTo(2), "一覧の行数");
            Dictionary<string, string> status = this.Rows().ToDictionary(r => r[0], r => r[8]);
            Assert.That(status[Id(late)], Is.EqualTo("納期遅延"));
            Assert.That(status[Id(done)], Is.EqualTo("出荷済"));
        }

        [Test]
        [Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-ORD-09"), Basis("DEC-CMN-05"), Basis("決定 3")]
        [TestCase("開始")]
        [TestCase("終了")]
        public void Q8_検索_日付の形式違反は該当項目の直下だけ(string side)
        {
            this.OpenOrdTf();

            if (side == "開始") this.SetFrom("abc"); else this.SetTo("2197-01-05");
            this.Search(false);

            if (side == "開始") this.ExpectFieldErrors(MsgFormat, ""); else this.ExpectFieldErrors("", MsgFormat);
            Assert.That(this.Messages(), Is.Empty, "Messages()");
            Assert.That(this.T("txtOrderDateFrom"), Is.EqualTo(side == "開始" ? "abc" : ""));
            Assert.That(this.T("txtOrderDateTo"), Is.EqualTo(side == "開始" ? "" : "2197-01-05"));
        }

        [Test]
        [Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("決定 3")]
        public void Q9_検索_開始も終了も形式違反()
        {
            this.OpenOrdTf();

            this.SetTo("2197-01-05");
            this.Search(false);
            this.Eventually(() => this.FieldError(false), Is.EqualTo(MsgFormat), "lblOrderDateToError");
            Assert.That(this.FieldError(true), Is.EqualTo(""));
            Assert.That(this.Messages(), Is.Empty, "Messages()");

            this.SetFrom("2197/1/5");
            this.Search(false);
            this.ExpectFieldErrors(MsgFormat, MsgFormat);
            Assert.That(this.Messages(), Is.Empty, "Messages()");
        }

        [Test]
        [Basis("EV-ORD-101"), Basis("SC-ORD-01-I06"), Basis("決定 4")]
        public void Q10_検索_納期遅延の行だけ強調される()
        {
            string k = this.NewCustomerK();
            int late = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 1), requiredDate: new DateTime(2000, 1, 1));
            int open = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 2), requiredDate: new DateTime(2199, 12, 31));
            int done = this.data.NewOrder(customerId: k, orderDate: new DateTime(2197, 3, 3), requiredDate: new DateTime(2199, 12, 31), shippedDate: new DateTime(2001, 1, 1));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.Eventually(() => this.Rows().Count, Is.EqualTo(3), "一覧の行数");

            // 写し取る前に：窓を前面にし、選択行が無いこと・隠れていないことを確かめる（前提の失敗は強調の失敗と区別する）
            Ui.BringToFront(this.Win);
            AutomationElement grid = this.C("dgvOrderList");
            List<AutomationElement> rowEls = Ui.GridRowElements(grid, Ui.GridHeaderElements(grid).Count);
            List<string[]> rows = this.Rows();
            Assert.That(rowEls.Count, Is.EqualTo(3), "（前提）行の要素");
            for (int i = 0; i < rowEls.Count; i++)
                Assert.That(Ui.AnySelected(rowEls[i]), Is.False, "（前提）選択行がある（行 " + i + "）");
            Rectangle hr = Ui.GridHeaderElements(grid)[8].BoundingRectangle;
            Dictionary<string, Rectangle> cell = new Dictionary<string, Rectangle>();
            for (int i = 0; i < 3; i++)
            {
                Rectangle rr = rowEls[i].BoundingRectangle;
                cell[rows[i][8]] = new Rectangle(hr.X, rr.Y, Math.Min(hr.Width, 60), rr.Height);
                Point center = new Point(hr.X + Math.Min(hr.Width, 60) / 2, rr.Y + rr.Height / 2);
                Assert.That(this.IsOwnGrid(center, grid), Is.True, "（前提）状況のセルがほかの窓に隠れている（行 " + i + "）");
            }
            Assert.That(cell.Keys.OrderBy(x => x).ToList(), Is.EqualTo(new List<string> { "出荷済", "未出荷", "納期遅延" }.OrderBy(x => x).ToList()), "（前提）状況の文言");

            using (Bitmap bmp = Ui.CaptureControl(grid))
            {
                Point o = Ui.ClientOrigin(grid);
                Func<string, Color> color = st =>
                {
                    Rectangle r = cell[st];
                    return Ui.MostCommonColor(bmp, new Rectangle(r.X - o.X + 2, r.Y - o.Y + 2, Math.Max(4, r.Width - 4), Math.Max(4, r.Height - 4)));
                };
                Color cLate = color("納期遅延"), cOpen = color("未出荷"), cDone = color("出荷済");
                Assert.That(cLate, Is.Not.EqualTo(cOpen), "納期遅延の行の色が未出荷の行と同じ");
                Assert.That(cLate, Is.Not.EqualTo(cDone), "納期遅延の行の色が出荷済の行と同じ");
                Assert.That(cOpen, Is.EqualTo(cDone), "遅延でない行どうしの色が違う（遅延でない行は強調しない）");
            }
        }

        /// <summary>画面上の点にある窓が、クライアントの dgvOrderList（かその子）か（ほかの窓に隠れていないか。WindowFromPoint。1.8）</summary>
        private bool IsOwnGrid(Point p, AutomationElement grid)
        {
            return Ui.IsOwnControlAt(p, grid, this.App.Pid);
        }

        // ---------------------------------------------------------------- G：ページ移動のボタン

        [Test]
        [Basis("EV-ORD-104"), Basis("SC-ORD-01-B05"), Basis("共通仕様 4 節")]
        public void G1_ページ切替_先頭_前_次_末尾()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);

            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45)); this.ExpectHead(20, ids[44]);
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45)); this.ExpectHead(20, ids[24]);
            this.NextPage();
            this.ExpectView(PageInfoText(3, 3), 3, "1100", TotalText(45)); this.ExpectHead(5, ids[4]);
            this.PrevPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            this.LastPage();
            this.ExpectView(PageInfoText(3, 3), 3, "1100", TotalText(45));
            this.FirstPage();
            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
        }

        [Test]
        [Basis("EV-ORD-102")]
        public void G2_ページ切替_検索するとページは1に戻る()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));

            this.Search();

            this.ExpectView(PageInfoText(1, 3), 1, "0011", TotalText(45));
            this.ExpectHead(20, ids[44]);
        }

        [Test]
        [Basis("DEC-ORD-04"), Basis("EV-ORD-104")]
        public void G3_ページ切替_入力欄だけ変えても最後に検索した条件で移る()
        {
            string k = this.NewCustomerK();
            string l = this.data.NewCustomer('L');
            this.data.NewOrdersSequence(k, 45, Start2197);
            this.data.NewOrder(customerId: l, orderDate: new DateTime(2197, 3, 1));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(PageInfoText(1, 3)), "lblPageInfo");
            this.SelectCustomer(l);

            this.NextPage();

            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.Eventually(() => this.Rows().Select(r => r[1]).Distinct().ToList(),
                Is.EqualTo(new List<string> { this.data.CustomerNames[k] }), "一覧の顧客名（K だけ）");
            Assert.That(this.Rows().Count, Is.EqualTo(20));
            Assert.That(Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(this.data.CustomerNames[l]));
        }

        [Test]
        [Basis("DEC-ORD-03"), Basis("EV-ORD-104"), Basis("EV-ORD-102"), Basis("DEC-CMN-05"), Basis("決定 3")]
        [TestCase("前後関係の違反")]
        [TestCase("形式の違反")]
        public void G4_ページ切替_検証エラーの後も直前の検索条件で移る(string kind)
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));

            this.Violate(kind == "前後関係の違反" ? "前後関係" : "形式");

            this.ExpectHead(20, ids[44]);
            this.ExpectView(PageInfoText(1, 3), 1, null, TotalText(45));
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, null, TotalText(45));
            this.ExpectHead(20, ids[24]);
        }

        [Test]
        [Basis("DEC-ORD-06"), Basis("EV-ORD-104"), Basis("DEC-ORD-02")]
        public void G5_ページ切替_移動先が無くなっていたら最終ページ()
        {
            string k = this.NewCustomerK();
            List<int> ids = this.data.NewOrdersSequence(k, 45, Start2197);
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();
            this.NextPage();
            this.ExpectView(PageInfoText(2, 3), 2, "1111", TotalText(45));
            this.data.DeleteOrders(ids.GetRange(0, 30));

            this.NextPage();

            this.ExpectView(PageInfoText(1, 1), 1, "0000", TotalText(15));
            this.ExpectRows(Enumerable.Reverse(ids.Skip(30)).ToList());
        }

        [Test]
        [Basis("SC-ORD-01-B03"), Basis("規約：画面共通")]
        public void NW1_一覧_新規登録のボタン()
        {
            string k = this.NewCustomerK();   // 一覧を開く前に作る（選択肢に入れるため）
            this.OpenOrdTf();
            this.AssertNewButton();
            this.SelectCustomer(k);
            this.Search();
            this.AssertNewButton();
        }

        /// <summary>btnNew：キャプション・活性・フッタの外・一覧より上。フッタのメインボタンは 5 つのまま（検索だけ活性）</summary>
        private void AssertNewButton()
        {
            Assert.That(this.T("btnNew"), Is.EqualTo("新規登録"), "btnNew のキャプション");
            Assert.That(this.IsEnabled("btnNew"), Is.True, "btnNew の活性");
            Assert.That(Ui.FindByPrefix(this.C("pnlFooter"), "btnNew").Count, Is.EqualTo(0), "btnNew はフッタの外");
            Assert.That(this.C("btnNew").BoundingRectangle.Bottom, Is.LessThanOrEqualTo(this.C("dgvOrderList").BoundingRectangle.Top), "btnNew は dgvOrderList より上");
            Assert.That(Ui.FindByPrefix(this.C("pnlFooter"), "btnMain").Count, Is.EqualTo(5), "pnlFooter の btnMain の数");
            Assert.That(this.T("btnMain1"), Is.EqualTo("検索")); Assert.That(this.IsEnabled("btnMain1"), Is.True);
            foreach (string id in new[] { "btnMain2", "btnMain3", "btnMain4", "btnMain5" }) Assert.That(this.IsEnabled(id), Is.False, id + " の活性");
        }

        // ---------------------------------------------------------------- SW-01・SW-02：操作列（OrdTfShipCase5）

        [Test]
        [Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-B04"), Basis("EV-ORD-108")]
        public void SW01_一覧_操作列と出荷更新ボタン()
        {
            string k = this.NewCustomerK();
            int a = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));
            int b = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2001, 1, 1));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();

            this.ExpectRows(new[] { a, b });
            AutomationElement grid = this.C("dgvOrderList");
            List<string> heads = Ui.GridHeaders(grid);
            Assert.That(heads.Count, Is.GreaterThanOrEqualTo(10), "見出しの数");
            Assert.That(heads.Take(10).ToList(), Is.EqualTo(new List<string> { "受注 ID", "顧客名", "担当者名", "受注日", "要求納期", "出荷日", "配送業者", "合計金額", "状況", "操作" }), "列見出し");
            List<string[]> rows = this.Rows();
            Assert.That(rows.Count, Is.EqualTo(2), "一覧の行数");
            foreach (string[] r in rows)
            {
                Assert.That(r.Length, Is.GreaterThanOrEqualTo(10), "操作列のセルがある");
                Assert.That(r[9], Is.EqualTo("出荷更新"), "操作列の文字（未出荷の行）");
            }
            Assert.That(rows.Select(r => r[8]).ToList(), Is.EqualTo(new List<string> { "未出荷", "納期遅延" }), "状況の列（変わらない）");
        }

        [Test]
        [Basis("SC-ORD-01-B04"), Basis("ORD-T2"), Basis("DEC-ORD-50")]
        public void SW02_一覧_出荷済の行は出荷変更()
        {
            string k = this.NewCustomerK();
            int c = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31), shippedDate: new DateTime(2198, 3, 5));
            int d = this.data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 3, 1), shippedDate: new DateTime(2198, 3, 5));
            this.OpenOrdTf();
            this.SelectCustomer(k);
            this.Search();

            this.ExpectRows(new[] { c, d });
            List<string[]> rows = this.Rows();
            Assert.That(rows.Select(r => r[8]).ToList(), Is.EqualTo(new List<string> { "出荷済", "納期遅延" }), "状況の列（d は出荷が遅れた納期遅延）");
            foreach (string[] r in rows)
            {
                Assert.That(r.Length, Is.GreaterThanOrEqualTo(10), "操作列のセルがある");
                Assert.That(r[9], Is.EqualTo("出荷変更"), "操作列の文字（出荷日がある行。納期遅延でも）");
            }
        }
    }
}
