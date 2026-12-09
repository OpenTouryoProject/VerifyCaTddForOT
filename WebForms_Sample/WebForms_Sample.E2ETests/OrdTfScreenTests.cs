using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 受注一覧（SC-ORD-01）の画面のテスト（WebForms_Sample ＝ net48 ASP.NET Web Forms）。
    /// 仕様：docs/spec/test3-testfirst-OrdTf-webforms-tests.md（NorthwindDbSampleSpec@0b7e58a）の 4 章。
    /// B層で確かめること（抽出条件・並び・金額の計算・状況の判定）は繰り返さない。
    /// </summary>
    public class OrdTfScreenTests
    {
        private const string MsgFormat = "受注日は yyyy/MM/dd の形式で指定してください。";
        private const string MsgRelation = "受注日の開始は終了以前を指定してください。";
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

        private static readonly Regex RowDanger = new Regex(@"\btable-danger\b");
        private static readonly Regex Empty = new Regex(@"^\s*$");

        private IBrowserContext context;
        private IPage page;
        private TestData data;

        [SetUp]
        public async Task SetUpAsync()
        {
            data = new TestData();
            context = await AppHost.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = AppHost.BaseUrl });
            page = await context.NewPageAsync();
            page.SetDefaultTimeout(5000);
            // Web Forms は初回のアクセスで .aspx・マスタページを動的にコンパイルするので、ナビゲーションは長く待つ
            page.SetDefaultNavigationTimeout(60000);

            // ログイン（/Aspx/start/login.aspx。利用者名を入れれば通る。サーバ コントロールの id には接頭辞が付くので末尾一致で指す）
            await page.GotoAsync("/Aspx/start/login.aspx");
            await Expect(Loc("[id$='txtUserID']")).ToBeVisibleAsync();
            await page.FillAsync("[id$='txtUserID']", "e2e");
            await page.ClickAsync("[id$='btnButton1']");
            // 認証後は defaultUrl（Aspx/Start/menu.aspx）へ移る。大文字小文字は区別しない
            await page.WaitForURLAsync(new Regex(@"/Aspx/start/menu\.aspx", RegexOptions.IgnoreCase));
        }

        [TearDown]
        public async Task TearDownAsync()
        {
            if (context != null) await context.CloseAsync();   // ブラウザを閉じてからデータを消す
            context = null; page = null;
            if (data != null) { TestData d = data; data = null; d.CleanUp(); }
        }

        // ================================================================ 操作の部品
        // 要素が無いときに、操作が 30 秒待って TimeoutException になるのではなく、Expect で落ちるように、操作の前に Expect で待つ。

        private ILocator Loc(string selector) { return page.Locator(selector); }

        private ILocator Rows { get { return page.Locator("#orderList tbody tr"); } }

        private ILocator Cell(int row, int col) { return Rows.Nth(row).Locator("td").Nth(col); }

        private async Task SelectAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.SelectOptionAsync(selector, value);
        }

        private async Task FillAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.FillAsync(selector, value);
        }

        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            // 押した後のポストバックの完了まで待つ（待たないと、押す前の画面に対する Expect が古い画面で通る）
            // 待ち時間は、ナビゲーションの 60 秒を明示で渡す（既定は SetDefaultTimeout の 5 秒に従うため）
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync(selector), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.Load);
        }

        private async Task OpenAsync()
        {
            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx");
        }

        /// <summary>検索（#btnMain1）</summary>
        private async Task SearchAsync()
        {
            await ClickAsync("#btnMain1");
        }

        /// <summary>顧客を選んで検索する</summary>
        private async Task OpenAndSearchAsync(string customerId)
        {
            await OpenAsync();
            await SelectAsync("#CustomerID", customerId);
            await SearchAsync();
        }

        private async Task ExpectPagerAsync(bool first, bool prev, bool next, bool last)
        {
            await ExpectEnabledAsync("#btnPageFirst", first);
            await ExpectEnabledAsync("#btnPagePrev", prev);
            await ExpectEnabledAsync("#btnPageNext", next);
            await ExpectEnabledAsync("#btnPageLast", last);
        }

        private async Task ExpectEnabledAsync(string selector, bool enabled)
        {
            if (enabled) await Expect(Loc(selector)).ToBeEnabledAsync();
            else await Expect(Loc(selector)).ToBeDisabledAsync();
        }

        private async Task ExpectListAsync(IList<int> ids)
        {
            await Expect(Rows).ToHaveCountAsync(ids.Count);
            for (int i = 0; i < ids.Count; i++)
                await Expect(Cell(i, 0)).ToHaveTextAsync(ids[i].ToString());
        }

        /// <summary>i 番目（1 から）の受注 = ids[i - 1]。新しい順（i の降順）で topI から bottomI まで</summary>
        private static List<int> Range(List<int> ids, int topI, int bottomI)
        {
            List<int> r = new List<int>();
            for (int i = topI; i >= bottomI; i--) r.Add(ids[i - 1]);
            return r;
        }

        // ================================================================ 初期表示（EV-ORD-101）

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"),
            Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05")]
        public async Task 初期表示_選択肢と既定の条件()
        {
            string k = data.NewCustomer('K');
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);

            await OpenAsync();

            // 顧客・担当者：先頭が空白の選択肢で、テストが入れた行を含む
            await Expect(Loc("#CustomerID option").First).ToHaveAttributeAsync("value", "");
            await Expect(Loc("#CustomerID option").First).ToHaveTextAsync(Empty);
            await Expect(Loc("#CustomerID option[value='" + k + "']")).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Loc("#EmployeeID option").First).ToHaveAttributeAsync("value", "");
            await Expect(Loc("#EmployeeID option").First).ToHaveTextAsync(Empty);
            await Expect(Loc("#EmployeeID option[value='" + e + "']")).ToHaveTextAsync(last + " " + first);
            // 受注日は空
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            // 出荷状況：固定の 4 つ（この順）、選択は「すべて」
            await Expect(Loc("#ShippedStatus option")).ToHaveTextAsync(new[] { "すべて", "未出荷", "出荷済", "納期遅延" });
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08")]
        public async Task 初期表示_一覧とページ情報()
        {
            // テストが受注を 21 件入れる（2198 年。既存データの件数には頼らない）
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);

            await OpenAsync();

            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#totalCount")).ToHaveTextAsync(new Regex(@"^全 \d+ 件$"));
            string totalText = await Loc("#totalCount").InnerTextAsync();
            int total = int.Parse(Regex.Match(totalText, @"\d+").Value);
            Assert.That(total, Is.GreaterThanOrEqualTo(21), "テストが入れた 21 件以上がある");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
            await Expect(Loc("#orderList thead th")).ToHaveTextAsync(new[]
            {
                "受注 ID", "顧客名", "担当者名", "受注日", "要求納期", "出荷日", "配送業者", "合計金額", "状況", "操作",
            });
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-B01"), Basis("SC-ORD-01-B05"), Basis("規約：画面共通")]
        public async Task 初期表示_ボタン()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);   // 21 件以上あるので次ページが存在する

            await OpenAsync();

            // メインボタンはコンテンツのフッタ部に 5 つ。検索だけ活性
            // キャプションは要素の種類（button・input）に頼らず、アクセシブル名で確かめる
            await Expect(Loc("#contents #btnMain1")).ToBeVisibleAsync();
            await Expect(Loc("#contents #btnMain1")).ToHaveAccessibleNameAsync("検索");
            await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            for (int i = 2; i <= 5; i++)
            {
                await Expect(Loc("#contents #btnMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            }
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（規約：画面共通。#contents はフッタを含むので、上の確かめでは外でも通る）
            for (int i = 1; i <= 5; i++)
                await Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync();
            // 1 ページ目：先頭・前は非活性、次・末尾は活性
            await ExpectPagerAsync(false, false, true, true);
        }

        // ================================================================ 検索（EV-ORD-102）

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"), Basis("OD-T4")]
        public async Task 検索_顧客で絞った一覧の表示()
        {
            string k = data.NewCustomer('K');
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int newer = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5, 15, 30, 0),
                requiredDate: new DateTime(2198, 4, 1), shippedDate: null, shipVia: s, freight: 34.50m);
            data.NewDetail(newer, 1, 100.00m, 12, 0f);
            int older = data.NewOrder(customerId: k, employeeId: null, orderDate: new DateTime(2198, 3, 1),
                requiredDate: null, shippedDate: null, shipVia: null, freight: 0m);

            await OpenAndSearchAsync(k);

            await Expect(Rows).ToHaveCountAsync(2);
            await Expect(Cell(0, 0)).ToHaveTextAsync(newer.ToString());
            await Expect(Cell(0, 1)).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Cell(0, 2)).ToHaveTextAsync(last + " " + first);
            await Expect(Cell(0, 3)).ToHaveTextAsync("2198/03/05");
            await Expect(Cell(0, 4)).ToHaveTextAsync("2198/04/01");
            await Expect(Cell(0, 5)).ToHaveTextAsync(Empty);
            await Expect(Cell(0, 6)).ToHaveTextAsync(data.ShipperNames[s]);
            await Expect(Cell(0, 7)).ToHaveTextAsync("1,234.50");
            await Expect(Cell(0, 8)).ToHaveTextAsync("未出荷");
            await Expect(Cell(1, 0)).ToHaveTextAsync(older.ToString());
            await Expect(Cell(1, 2)).ToHaveTextAsync(Empty);
            await Expect(Cell(1, 4)).ToHaveTextAsync(Empty);
            await Expect(Cell(1, 5)).ToHaveTextAsync(Empty);
            await Expect(Cell(1, 6)).ToHaveTextAsync(Empty);
            await Expect(Cell(1, 7)).ToHaveTextAsync("0.00");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await ExpectPagerAsync(false, false, false, false);
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"),
            Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05")]
        public async Task 検索_すべての条件の指定()
        {
            string k = data.NewCustomer('K');
            int e1 = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('A'));
            int e2 = data.NewEmployee(TestData.NewLastName('Y'), TestData.NewFirstName('B'));
            data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2198, 5, 10));
            int hit = data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2198, 5, 20));
            data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2198, 5, 20), shippedDate: new DateTime(2198, 5, 25));
            data.NewOrder(customerId: k, employeeId: e2, orderDate: new DateTime(2198, 5, 20));
            data.NewOrder(customerId: k, employeeId: e1, orderDate: new DateTime(2198, 6, 1));

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#EmployeeID", e1.ToString());
            await FillAsync("#OrderDateFrom", "2198/05/15");
            await FillAsync("#OrderDateTo", "2198/05/20");
            await SelectAsync("#ShippedStatus", "未出荷");
            await SearchAsync();

            await ExpectListAsync(new[] { hit });
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            // 5 つの入力欄が操作後も入力のまま
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(e1.ToString());
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/05/15");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198/05/20");
            await Expect(Loc("#ShippedStatus")).ToHaveValueAsync("未出荷");
        }

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-I06")]
        public async Task 検索_納期遅延の行は強調()
        {
            string k = data.NewCustomer('K');
            int late = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2),
                requiredDate: new DateTime(2000, 1, 1), shippedDate: null);
            int done = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1),
                requiredDate: new DateTime(2199, 12, 31), shippedDate: new DateTime(2001, 1, 1));

            await OpenAndSearchAsync(k);

            await Expect(Rows).ToHaveCountAsync(2);
            await Expect(Cell(0, 0)).ToHaveTextAsync(late.ToString());
            await Expect(Cell(0, 8)).ToHaveTextAsync("納期遅延");
            await Expect(Rows.Nth(0)).ToHaveClassAsync(RowDanger);
            await Expect(Cell(1, 0)).ToHaveTextAsync(done.ToString());
            await Expect(Cell(1, 8)).ToHaveTextAsync("出荷済");
            await Expect(Rows.Nth(1)).Not.ToHaveClassAsync(RowDanger);
        }

        [Test, Basis("EV-ORD-102"), Basis("SC-ORD-01-I05")]
        public async Task 検索_出荷状況の選択が一覧に効く()
        {
            string k = data.NewCustomer('K');
            int late = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2),
                requiredDate: new DateTime(2000, 1, 1), shippedDate: null);
            data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1),
                requiredDate: new DateTime(2199, 12, 31), shippedDate: new DateTime(2001, 1, 1));

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#ShippedStatus", "納期遅延");
            await SearchAsync();

            await ExpectListAsync(new[] { late });
            await Expect(Cell(0, 8)).ToHaveTextAsync("納期遅延");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
        }

        [Test, Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-02"), Basis("規約：同時に当たるメッセージ")]
        public async Task 検索_0件の知らせ_エラーにしない()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);

            await Expect(Rows).ToHaveCountAsync(0);
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectPagerAsync(false, false, false, false);
        }

        // ================================================================ 検索：検証（VAL-DATE・ERR-VALIDATION）

        [Test, Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-ORD-09"), Basis("DEC-CMN-05")]
        public async Task 検索_日付の形式違反は該当項目の直下だけ()
        {
            await OpenAsync();
            await FillAsync("#OrderDateFrom", "abc");
            await FillAsync("#OrderDateTo", "");
            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("abc");
        }

        [Test, Basis("DEC-CMN-05"), Basis("DEC-ORD-09")]
        public async Task 検索_終了の形式違反と両方の違反()
        {
            await OpenAsync();
            // (1) 終了だけ
            await FillAsync("#OrderDateTo", "2198-01-05");
            await SearchAsync();
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);

            // (2) 開始も違反
            await FillAsync("#OrderDateFrom", "2198/1/5");
            await SearchAsync();
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("VAL-DATE"), Basis("EV-ORD-102"), Basis("DEC-CMN-04"), Basis("規約：同時に当たるメッセージ")]
        public async Task 検索_開始が終了より後は共通メッセージ領域()
        {
            await OpenAsync();
            await FillAsync("#OrderDateFrom", "2198/03/11");
            await FillAsync("#OrderDateTo", "2198/03/10");
            await SearchAsync();

            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.ErrorRow(MsgRelation));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/03/11");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198/03/10");
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-10"), Basis("DEC-CMN-04"), Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-03")]
        public async Task 検索_検証エラーと0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            string l = data.NewCustomer('L');   // 受注が 1 件ある顧客
            data.NewOrdersSequence(l, 1, Start2198);
            ILocator area = Loc("#messageArea");

            // (1) K で検索（0 件）
            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));

            // (2) 開始 > 終了：エラーが先、続いて 0 件の知らせ（直前の一覧は 0 件のまま）
            await FillAsync("#OrderDateFrom", "2198/03/11");
            await FillAsync("#OrderDateTo", "2198/03/10");
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(area, MessageRows.ErrorRow(MsgRelation), MessageRows.InfoRow(MsgNone));
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectPagerAsync(false, false, false, false);
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/03/11");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198/03/10");

            // (3) 日付を空にして検索：0 件の知らせだけ（エラーの行は残らない）
            await FillAsync("#OrderDateFrom", "");
            await FillAsync("#OrderDateTo", "");
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));

            // (4) もう一度 (2) の状態（エラーと情報の 2 行）にしてから、日付を空にして L に替えて検索：一覧が 0 件でなくなるので、行はすべて消える
            await FillAsync("#OrderDateFrom", "2198/03/11");
            await FillAsync("#OrderDateTo", "2198/03/10");
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(area, MessageRows.ErrorRow(MsgRelation), MessageRows.InfoRow(MsgNone));
            await FillAsync("#OrderDateFrom", "");
            await FillAsync("#OrderDateTo", "");
            await SelectAsync("#CustomerID", l);
            await SearchAsync();
            await MessageRows.ExpectNoRowsAsync(area);
            await Expect(Rows).ToHaveCountAsync(1);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-11"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("EV-ORD-101"), Basis("DEC-ORD-03")]
        public async Task 検索_項目の違反と0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            ILocator area = Loc("#messageArea");

            // (1) K で検索（0 件）
            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));

            // (2) 開始に abc：違反は項目の直下だけ。共通メッセージ領域は 0 件の知らせだけ（エラーの行は無い）
            await FillAsync("#OrderDateFrom", "abc");
            await SearchAsync();
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);   // 画面が更新されるのを待つ
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectPagerAsync(false, false, false, false);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("abc");
        }

        /// <summary>違反を入れて検索し、違反の表示が出るまで待つ（画面が更新される前に確かめないため）</summary>
        private async Task ViolateAndSearchAsync(string kind)
        {
            if (kind == "format")
            {
                await FillAsync("#OrderDateFrom", "abc");
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }
            else
            {
                await FillAsync("#OrderDateFrom", "2198/03/11");
                await FillAsync("#OrderDateTo", "2198/03/10");
                await SearchAsync();
                await Expect(Loc("#messageArea")).ToHaveTextAsync(MsgRelation);
            }
        }

        [TestCase("format")]
        [TestCase("relation")]
        [Basis("DEC-ORD-03"), Basis("ERR-VALIDATION"), Basis("EV-ORD-102")]
        public async Task 検索_検証エラーでは直前の一覧を残す(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            List<int> expected = Range(ids, 2, 1);

            await OpenAndSearchAsync(k);
            await ExpectListAsync(expected);

            await ViolateAndSearchAsync(kind);

            await ExpectListAsync(expected);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            if (kind == "format")
            {
                await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("abc");
            }
            else
            {
                await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/03/11");
                await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198/03/10");
            }
        }

        // ================================================================ 二重送信の防止（規約「WebForms」：FxDoubleTransmissionCheck が on で、基底クラスが return Fx_OnSubmit(); を付ける）

        [TestCase("検索ボタン")]
        [TestCase("次へ")]
        [Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-102"), Basis("EV-ORD-104")]
        public async Task 送信_送信中の2回目の送信は止める(string target)
        {
            string k = data.NewCustomer('K');
            bool next = target == "次へ";
            data.NewOrdersSequence(k, next ? 21 : 2, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            string button = next ? "#btnPageNext" : "#btnMain1";
            if (next)
            {
                await SearchAsync();
                await Expect(Rows).ToHaveCountAsync(20);
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            }

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);
            await Expect(Loc(button)).ToBeEnabledAsync();
            await Loc(button).EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");   // 画面の外・端の位置は、画面の下端の要素（段落）に隠れてマウスで押せない
            LocatorBoundingBoxResult box = await Loc(button).BoundingBoxAsync();
            await page.ClickAsync(button, new PageClickOptions { NoWaitAfter = true });
            // 1 回目の POST が出た（応答は止めてある）後で、応答を待たずに 2 回目を押す。
            // 出る前に押すと、ブラウザが予定中の送信を置き換えるだけで、2 回目の送信にならない。
            // Playwright の ClickAsync・EvaluateAsync は、進行中の画面の移動の完了を待つ（応答が届いた後の新しい画面を押してしまう）ので、
            // 押す前に画面の中へ出して取っておいたボタンの位置を、マウスで押す（入力の操作は移動を待たない。画面の外の位置は押せないので、先に画面の中へスクロールする）
            DateTime deadline = DateTime.Now.AddSeconds(3);
            while (posts.Count < 1 && DateTime.Now < deadline) await Task.Delay(50);   // 1 回目の POST が出るまでの待ち合わせ（固定の待ちではない）
            Assert.That(posts.Count, Is.EqualTo(1), "1 回目の送信の POST が出ていない");
            await page.Mouse.ClickAsync(box.X + box.Width / 2, box.Y + box.Height / 2);

            LocatorAssertionsToHaveCountOptions slow = new LocatorAssertionsToHaveCountOptions { Timeout = 10000 };
            if (next)
            {
                await Expect(Rows).ToHaveCountAsync(1, slow);
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            }
            else
            {
                await Expect(Rows).ToHaveCountAsync(2, slow);
                await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            }
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
        }

        [Test, Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-102")]
        public async Task 検索_送信すると処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> watch = await SubmitGuard.WatchProgressDialogAsync(page);
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(watch);
            await Expect(Rows).ToHaveCountAsync(2, new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
        }

        // ================================================================ ページ切替（EV-ORD-104）

        [Test, Basis("EV-ORD-104"), Basis("SC-ORD-01-B05"), Basis("DEC-ORD-05")]
        public async Task ページ切替_先頭_前_次_末尾()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectListAsync(Range(ids, 45, 26));
            await ExpectPagerAsync(false, false, true, true);

            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectListAsync(Range(ids, 25, 6));
            await ExpectPagerAsync(true, true, true, true);

            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectListAsync(Range(ids, 5, 1));
            await ExpectPagerAsync(true, true, false, false);

            await ClickAsync("#btnPagePrev");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageLast");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageFirst");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-102")]
        public async Task ページ切替_検索するとページは1に戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await SearchAsync();

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[44].ToString());
        }

        [Test, Basis("DEC-ORD-04"), Basis("EV-ORD-104")]
        public async Task ページ切替_入力欄だけ変えても最後に検索した条件で移る()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            data.NewOrdersSequence(k, 45, Start2198);
            data.NewOrdersSequence(l, 1, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await SelectAsync("#CustomerID", l);   // 検索はしない

            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            for (int i = 0; i < 20; i++)
                await Expect(Cell(i, 1)).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [TestCase("format")]
        [TestCase("relation")]
        [Basis("DEC-ORD-03"), Basis("EV-ORD-104"), Basis("EV-ORD-102")]
        public async Task ページ切替_検証エラーの後も直前の検索条件で移る(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            await ViolateAndSearchAsync(kind);

            // エラーの直後は直前の一覧のまま
            await ExpectListAsync(Range(ids, 45, 26));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-ORD-06"), Basis("EV-ORD-104"), Basis("DEC-ORD-02")]
        public async Task ページ切替_移動先が無くなっていたら最終ページ()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            // テストが DB から K の受注を 30 件消す（15 件残す）。画面は古いままで、次へは活性
            data.DeleteOrders(ids.GetRange(0, 30));
            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Rows).ToHaveCountAsync(15);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 15 件");
            await ExpectPagerAsync(false, false, false, false);
        }

        // ================================================================ 受注一覧の最新の仕様への追随（OrdTfListCase13）
        // 仕様：docs/spec/test3-testfirst-OrdTfListCase13-webforms-tests.md（NorthwindDbSampleSpec@e88277a）の 3.2〜3.5。

        /// <summary>並べ替えの見出しの操作（#sort + 列のキー）を押す。要素が無いときは Expect で落ちる。押した後にポストバックの完了まで待つ（今の ClickAsync）</summary>
        private async Task SortAsync(string key)
        {
            await ClickAsync("#sort" + key);
        }

        /// <summary>#pageNo に値を入れて Enter を押す</summary>
        private async Task GoPageAsync(string text)
        {
            await Expect(Loc("#pageNo")).ToBeVisibleAsync();
            await page.FillAsync("#pageNo", text);
            await page.PressAsync("#pageNo", "Enter");
        }

        /// <summary>画面が読み直されるまで待つ（操作の前後で表示が同じになる操作の確かめで、古い画面を見て通らないため）</summary>
        private async Task ReloadedAsync(Func<Task> action)
        {
            await page.EvaluateAsync("() => { window.__e2eMarker = 1; }");
            await action();
            await page.WaitForFunctionAsync("() => !window.__e2eMarker");
        }

        /// <summary>i 番目（1 から）の受注を、i の昇順で fromI から toI まで</summary>
        private static List<int> IdsAsc(List<int> ids, int fromI, int toI)
        {
            List<int> r = new List<int>();
            for (int i = fromI; i <= toI; i++) r.Add(ids[i - 1]);
            return r;
        }

        /// <summary>並び order の p ページ目（1 始まり。20 件ずつ）</summary>
        private static List<int> PageOf(List<int> order, int p)
        {
            return order.Skip((p - 1) * 20).Take(20).ToList();
        }

        /// <summary>p ページ目の一覧・ページ情報・総件数を確かめる</summary>
        private async Task ExpectPageAsync(List<int> order, int p, int pages)
        {
            await ExpectListAsync(PageOf(order, p));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(p + " / " + pages + " ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 " + order.Count + " 件");
        }

        // ---------------------------------------------------------------- 並べ替えのデータ

        private sealed class SortData
        {
            public string Customer;   // 絞り込みの顧客（null なら担当者で絞る）
            public string Employee;
            public List<int> Ids = new List<int>();   // o1・o2・o3
        }

        /// <summary>列ごとのデータ（受注 3 件 o1・o2・o3。並べ替える列の値が 中・高・低）</summary>
        private SortData MakeSortData(string column)
        {
            SortData d = new SortData();
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('E'));
            DateTime[] v = { new DateTime(2198, 3, 10), new DateTime(2198, 3, 20), new DateTime(2198, 3, 5) };
            char[] marks = { 'M', 'X', 'C' };
            DateTime baseDate = new DateTime(2198, 3, 1);
            if (column == "CustomerName") d.Employee = e.ToString(); else d.Customer = k;

            for (int i = 0; i < 3; i++)
            {
                string cust = k; int emp = e; DateTime od = baseDate;
                DateTime? rd = null, sd = null; int? ship = null;
                switch (column)
                {
                    case "CustomerName": cust = data.NewCustomer(marks[i]); break;
                    case "EmployeeName": emp = data.NewEmployee(TestData.NewLastName(marks[i]), TestData.NewFirstName(marks[i])); break;
                    case "OrderDate": od = v[i]; break;
                    case "RequiredDate": rd = v[i]; break;
                    case "ShippedDate": sd = v[i]; break;
                    case "ShipperName": ship = data.NewShipper(mark: marks[i]); break;
                }
                d.Ids.Add(data.NewOrder(customerId: cust, employeeId: emp, orderDate: od, requiredDate: rd, shippedDate: sd, shipVia: ship));
            }
            return d;
        }

        private static List<int> Asc(string column, List<int> o)
        {
            return column == "OrderID" ? new List<int> { o[0], o[1], o[2] } : new List<int> { o[2], o[0], o[1] };
        }

        private static List<int> Desc(string column, List<int> o)
        {
            return column == "OrderID" ? new List<int> { o[2], o[1], o[0] } : new List<int> { o[1], o[0], o[2] };
        }

        private async Task ExpectSortedAsync(List<int> ids)
        {
            await ExpectListAsync(ids);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        /// <summary>「要求納期データ」（顧客 K の 45 件。要求納期 = 2198/03/01 + ((7 × i + 3) mod 45) 日）</summary>
        private sealed class ReqData
        {
            public List<int> Ids = new List<int>();    // i 番目（1 から）の受注 ID
            public List<int> Desc = new List<int>();   // 要求納期の降順（D）
            public List<int> Asc = new List<int>();    // 要求納期の昇順（A）
        }

        private ReqData MakeReqData(string k)
        {
            ReqData d = new ReqData();
            Dictionary<int, int> r = new Dictionary<int, int>();
            for (int i = 1; i <= 45; i++)
            {
                int days = (7 * i + 3) % 45;
                int id = data.NewOrder(customerId: k, orderDate: Start2198.AddDays(i), requiredDate: new DateTime(2198, 3, 1).AddDays(days));
                d.Ids.Add(id);
                r[id] = days;
            }
            d.Asc = d.Ids.OrderBy(id => r[id]).ToList();
            d.Desc = d.Ids.OrderByDescending(id => r[id]).ToList();
            return d;
        }

        /// <summary>要求納期の見出しを押して降順 D にする（昇順 A を経由する。各操作の後に確かめる）</summary>
        private async Task SortRequiredDescAsync(ReqData d)
        {
            await SortAsync("RequiredDate");
            await ExpectListAsync(PageOf(d.Asc, 1));
            await SortAsync("RequiredDate");
            await ExpectListAsync(PageOf(d.Desc, 1));
        }

        // ---------------------------------------------------------------- 並べ替え（EV-ORD-105）

        [TestCase("OrderID")]
        [TestCase("CustomerName")]
        [TestCase("EmployeeName")]
        [TestCase("OrderDate")]
        [TestCase("RequiredDate")]
        [TestCase("ShippedDate")]
        [TestCase("ShipperName")]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06"), Basis("DEC-ORD-15")]
        public async Task 並べ替え_見出しを選ぶと昇順_もう一度で降順_もう一度で昇順(string column)
        {
            SortData d = MakeSortData(column);

            await OpenAsync();
            if (d.Customer != null) await SelectAsync("#CustomerID", d.Customer);
            else await SelectAsync("#EmployeeID", d.Employee);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(3);

            await SortAsync(column);
            await ExpectSortedAsync(Asc(column, d.Ids));
            await SortAsync(column);
            await ExpectSortedAsync(Desc(column, d.Ids));
            await SortAsync(column);
            await ExpectSortedAsync(Asc(column, d.Ids));
        }

        [TestCase(1)]
        [TestCase(2)]
        [Basis("EV-ORD-105")]
        public async Task 並べ替え_別の列を選ぶと昇順から始まる(int dateClicks)
        {
            string k = data.NewCustomer('K');
            DateTime[] od = { new DateTime(2198, 3, 10), new DateTime(2198, 3, 20), new DateTime(2198, 3, 5) };
            DateTime[] rd = { new DateTime(2198, 4, 5), new DateTime(2198, 4, 10), new DateTime(2198, 4, 20) };
            List<int> o = new List<int>();
            for (int i = 0; i < 3; i++) o.Add(data.NewOrder(customerId: k, orderDate: od[i], requiredDate: rd[i]));

            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(3);

            await SortAsync("OrderDate");
            await ExpectListAsync(new List<int> { o[2], o[0], o[1] });
            if (dateClicks == 2)
            {
                await SortAsync("OrderDate");
                await ExpectListAsync(new List<int> { o[1], o[0], o[2] });
            }
            await SortAsync("RequiredDate");
            await ExpectListAsync(new List<int> { o[0], o[1], o[2] });   // 列が変わったら昇順から
        }

        [TestCase("合計金額", 7)]
        [TestCase("状況", 8)]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public async Task 並べ替え_不可の列の見出しは処理しない(string name, int thIndex)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            // 構造：並べ替え可の 7 列の th はクリックできる要素（button・a・input）を 1 つずつ持ち、合計金額・状況の th は button・a・input を持たない
            ILocator ths = Loc("#orderList thead th");
            for (int i = 0; i < 7; i++) await Expect(ths.Nth(i).Locator("button, a, input")).ToHaveCountAsync(1);
            await Expect(ths.Nth(7).Locator("button, a, input")).ToHaveCountAsync(0);
            await Expect(ths.Nth(8).Locator("button, a, input")).ToHaveCountAsync(0);

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, 0);   // 待たせずに通し、件数だけ数える
            await Expect(ths.Nth(thIndex)).ToHaveTextAsync(name);   // 押す th が、その列の見出しであること
            await ths.Nth(thIndex).ClickAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            Assert.That(posts.Count, Is.EqualTo(0), "何も送られない（POST の件数）");
        }

        [Test, Basis("EV-ORD-105")]
        public async Task 並べ替え_ページは1に戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await SortAsync("OrderDate");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await ExpectListAsync(IdsAsc(ids, 1, 20));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-105"), Basis("DEC-ORD-04")]
        public async Task 並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            DateTime[] od = { new DateTime(2198, 3, 10), new DateTime(2198, 3, 20), new DateTime(2198, 3, 5) };
            List<int> o = new List<int>();
            for (int i = 0; i < 3; i++) o.Add(data.NewOrder(customerId: k, orderDate: od[i]));
            data.NewOrder(customerId: l, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ExpectListAsync(new List<int> { o[1], o[0], o[2] });
            await SelectAsync("#CustomerID", l);   // 検索しない

            await SortAsync("OrderDate");

            await ExpectListAsync(new List<int> { o[2], o[0], o[1] });   // K の 3 行（L の行を含まない）
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(l);
        }

        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        [Basis("EV-ORD-102"), Basis("EV-ORD-105")]
        public async Task 並べ替え_検索しても並べ替えは維持される(string kind)
        {
            string k = data.NewCustomer('K');
            if (kind == "受注日の昇順")
            {
                DateTime[] od = { new DateTime(2198, 3, 10), new DateTime(2198, 3, 20), new DateTime(2198, 3, 5) };
                List<int> o = new List<int>();
                for (int i = 0; i < 3; i++) o.Add(data.NewOrder(customerId: k, orderDate: od[i]));

                await OpenAndSearchAsync(k);
                await SortAsync("OrderDate");
                await ExpectListAsync(new List<int> { o[2], o[0], o[1] });

                await ReloadedAsync(SearchAsync);

                await ExpectListAsync(new List<int> { o[2], o[0], o[1] });   // 既定の並びに戻らない
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            }
            else
            {
                ReqData d = MakeReqData(k);
                await OpenAndSearchAsync(k);
                await SortRequiredDescAsync(d);

                await ReloadedAsync(SearchAsync);

                await ExpectPageAsync(d.Desc, 1, 3);   // 昇順 A にも既定の並びにも戻らない
            }
        }

        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        [Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        public async Task 並べ替え_ページ切替でも維持される(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> order;
            if (kind == "受注日の昇順")
            {
                List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
                await OpenAndSearchAsync(k);
                await SortAsync("OrderDate");
                order = IdsAsc(ids, 1, 45);
            }
            else
            {
                ReqData d = MakeReqData(k);
                await OpenAndSearchAsync(k);
                await SortRequiredDescAsync(d);
                order = d.Desc;
            }
            await ExpectPageAsync(order, 1, 3);

            await ClickAsync("#btnPageNext");
            await ExpectPageAsync(order, 2, 3);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync(order, 3, 3);
            await ClickAsync("#btnPageFirst");
            await ExpectPageAsync(order, 1, 3);
        }

        [TestCase("受注日の昇順")]
        [TestCase("要求納期の降順")]
        [Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-ORD-03")]
        public async Task 並べ替え_検証エラーの後も並べ替えを維持する(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> order;
            if (kind == "受注日の昇順")
            {
                List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
                await OpenAndSearchAsync(k);
                await SortAsync("OrderDate");
                order = IdsAsc(ids, 1, 45);
            }
            else
            {
                ReqData d = MakeReqData(k);
                await OpenAndSearchAsync(k);
                await SortRequiredDescAsync(d);
                order = d.Desc;
            }
            await ExpectPageAsync(order, 1, 3);

            await FillAsync("#OrderDateFrom", "abc");
            await SearchAsync();
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await ExpectPageAsync(order, 1, 3);   // エラーの直後も、一覧・並びはそのまま

            await ClickAsync("#btnPageNext");
            await ExpectPageAsync(order, 2, 3);   // 並べ替えのまま
        }

        [Test, Basis("DEC-ORD-17"), Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-02"), Basis("EV-ORD-105")]
        public async Task 並べ替え_0件でも該当なしの知らせを出す()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));

            await ReloadedAsync(() => SortAsync("OrderDate"));

            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
        }

        // ---------------------------------------------------------------- ページ番号の入力（DEC-CMN-08）

        [Test, Basis("DEC-CMN-08")]
        public async Task ページ番号_今のページ番号を出し先頭_前_番号_次_末尾の順に並ぶ()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 45, Start2198);

            await OpenAsync();
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // 最初の表示
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
            string[] order = await page.EvalOnSelectorAllAsync<string[]>(
                "#btnPageFirst, #btnPagePrev, #pageNo, #btnPageNext, #btnPageLast", "els => els.map(e => e.id)");
            Assert.That(order, Is.EqualTo(new[] { "btnPageFirst", "btnPagePrev", "pageNo", "btnPageNext", "btnPageLast" }), "DOM の並び");
            string[] sibs = await Loc("#pageNo").EvaluateAsync<string[]>(
                "e => [e.previousElementSibling ? e.previousElementSibling.id : '', e.nextElementSibling ? e.nextElementSibling.id : '']");
            Assert.That(sibs, Is.EqualTo(new[] { "btnPagePrev", "btnPageNext" }), "#pageNo の直前・直後");
            await ExpectPagerAsync(true, true, true, true);
        }

        [TestCase("3")]
        [TestCase("2")]
        [Basis("DEC-CMN-08"), Basis("EV-ORD-104")]
        public async Task ページ番号_入力してEnterでそのページへ移る(string input)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            await GoPageAsync(input);

            if (input == "3")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
                await ExpectListAsync(Range(ids, 5, 1));
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await ExpectListAsync(Range(ids, 25, 6));
            }
            await Expect(Loc("#pageNo")).ToHaveValueAsync(input);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [TestCase("99", true)]
        [TestCase("0", false)]
        [TestCase("-5", false)]
        [TestCase("99999999999", true)]
        [TestCase("-99999999999", false)]
        [TestCase("99999999999999999999", true)]
        [TestCase("-99999999999999999999", false)]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-06")]
        public async Task ページ番号_範囲外は先頭か最終ページに詰める(string input, bool last)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await GoPageAsync(input);

            if (last)
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
                await ExpectListAsync(Range(ids, 5, 1));
                await Expect(Loc("#pageNo")).ToHaveValueAsync("3");
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await ExpectListAsync(Range(ids, 45, 26));
                await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            }
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [TestCase("abc")]
        [TestCase("1.5")]
        [TestCase("")]
        [Basis("DEC-CMN-08")]
        public async Task ページ番号_整数でない値は移らず今のページ番号に戻る(string input)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await GoPageAsync(input);

            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");   // 今のページ番号に戻る
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-CMN-08"), Basis("EV-ORD-104"), Basis("DEC-ORD-04"), Basis("EV-ORD-105")]
        public async Task ページ番号_入力欄だけ変えても最後に検索した条件と並びで移る()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            ReqData d = MakeReqData(k);
            data.NewOrder(customerId: l, orderDate: Start2198.AddDays(1));

            await OpenAndSearchAsync(k);
            await SortRequiredDescAsync(d);
            await SelectAsync("#CustomerID", l);   // 検索しない

            await GoPageAsync("2");

            await ExpectPageAsync(d.Desc, 2, 3);
            for (int i = 0; i < 20; i++) await Expect(Cell(i, 1)).ToHaveTextAsync(data.CustomerNames[k]);   // L の行を含まない
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(l);
        }

        [TestCase("format")]
        [TestCase("relation")]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-03"), Basis("EV-ORD-104"), Basis("EV-ORD-102")]
        public async Task ページ番号_検証エラーの後も直前の検索条件で移る(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ViolateAndSearchAsync(kind);

            await ExpectListAsync(Range(ids, 45, 26));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await GoPageAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("EV-ORD-104"), Basis("DEC-ORD-02")]
        public async Task ページ番号_移動先が無くなっていたら最終ページ()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            // テストが DB から K の受注を 30 件消す（15 件残す）。画面は古いままで、#pageNo の 3 は範囲内
            data.DeleteOrders(ids.GetRange(0, 30));
            await GoPageAsync("3");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectListAsync(Range(ids, 45, 31));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 15 件");
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await ExpectPagerAsync(false, false, false, false);
        }

        // ---------------------------------------------------------------- 二重送信の防止（並べ替え・ページ番号の入力）

        [TestCase("並べ替え")]
        [TestCase("ページ番号のEnter")]
        [Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-105"), Basis("EV-ORD-104"), Basis("DEC-CMN-08")]
        public async Task 送信_並べ替えとページ番号の送信中の2回目の送信は止める(string target)
        {
            string k = data.NewCustomer('K');
            bool sort = target == "並べ替え";
            List<int> ids = data.NewOrdersSequence(k, sort ? 2 : 21, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            if (sort)
            {
                await ExpectListAsync(Range(ids, 2, 1));   // 押す前：既定の並び（受注日の降順）
            }
            else
            {
                await Expect(Rows).ToHaveCountAsync(20);
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
                await FillAsync("#pageNo", "2");
            }

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);
            if (sort) await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#sortOrderDate", posts);
            else await SubmitGuard.PressTwiceWhileSendingAsync(page, "#pageNo", "Enter", posts);

            if (sort)
            {
                // 押す前から 2 行あるので、行数でなく 1 行目の替わりで待つ
                await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 10000 });
                await ExpectListAsync(new List<int> { ids[0], ids[1] });   // 受注日の昇順
            }
            else
            {
                await Expect(Rows).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            }
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
        }

        [TestCase("並べ替え")]
        [TestCase("ページ番号のEnter")]
        [Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-105"), Basis("EV-ORD-104"), Basis("DEC-CMN-08")]
        public async Task 送信_並べ替えとページ番号の送信で処理中ダイアログが出る(string target)
        {
            string k = data.NewCustomer('K');
            bool sort = target == "並べ替え";
            List<int> ids = data.NewOrdersSequence(k, sort ? 2 : 21, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            if (sort) await ExpectListAsync(Range(ids, 2, 1));
            else
            {
                await Expect(Rows).ToHaveCountAsync(20);
                await FillAsync("#pageNo", "2");
            }

            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> watch = await SubmitGuard.WatchProgressDialogAsync(page);
            if (sort)
            {
                await Expect(Loc("#sortOrderDate")).ToBeEnabledAsync();
                await page.ClickAsync("#sortOrderDate", new PageClickOptions { NoWaitAfter = true });
            }
            else
            {
                await page.PressAsync("#pageNo", "Enter", new PagePressOptions { NoWaitAfter = true });
            }

            await SubmitGuard.ExpectProgressDialogAsync(watch);
            if (sort)
            {
                await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 10000 });
                await ExpectListAsync(new List<int> { ids[0], ids[1] });
            }
            else
            {
                await Expect(Rows).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            }
        }

        [TestCase("abc")]
        [TestCase("")]
        [Basis("規約：画面共通（送信を止める script の検証は Fx_OnSubmit より先、止めたときは呼ばない）"),
            Basis("規約：WebForms 二重送信の防止"), Basis("DEC-CMN-08"),
            Basis("references/submit-guard.md の「確かめること」1・2")]
        public async Task 送信_ページ番号の空と整数でない値は止めても処理中ダイアログは出ず_その後に移れる(string input)
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");

            await GoPageAsync(input);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));

            // その後の操作：次へが送られる（送信済みの印が残っていない）
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(1);
        }

        // ---------------------------------------------------------------- 前の検索のエラーの持ち越しと、ページが 1 つ以下のページ番号（DEC-CMN-12・13）

        [TestCase("関連チェック", "次へ")]
        [TestCase("関連チェック", "並べ替え")]
        [TestCase("関連チェック", "ページ番号")]
        [TestCase("項目の違反", "次へ")]
        [TestCase("項目の違反", "並べ替え")]
        [TestCase("項目の違反", "ページ番号")]
        [Basis("DEC-CMN-12"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-CMN-08")]
        public async Task メッセージ_前の検索のエラーは次の操作の後に消える(string violation, string operation)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            bool relation = violation == "関連チェック";

            await OpenAndSearchAsync(k);
            if (relation)
            {
                await FillAsync("#OrderDateFrom", "2198/03/11");
                await FillAsync("#OrderDateTo", "2198/03/10");
                await SearchAsync();
                await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.ErrorRow(MsgRelation));
            }
            else
            {
                await FillAsync("#OrderDateFrom", "abc");
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }

            if (operation == "次へ") await ClickAsync("#btnPageNext");
            else if (operation == "並べ替え") await SortAsync("OrderDate");
            else await GoPageAsync("2");

            // 一覧が直前の検索条件で動いた（画面が読み直された）ことを確かめてから、エラーが消えたことを確かめる
            if (operation == "並べ替え")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await ExpectListAsync(IdsAsc(ids, 1, 20));
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await ExpectListAsync(Range(ids, 25, 6));
            }
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            if (relation) await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/03/11");
            else await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("abc");
        }

        [Test, Basis("DEC-CMN-12"), Basis("DEC-ORD-17"), Basis("DEC-CMN-10")]
        public async Task メッセージ_0件の知らせは並べ替えの後も出し続け_前の検索のエラーは消える()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            ILocator area = Loc("#messageArea");

            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));
            await FillAsync("#OrderDateFrom", "2198/03/11");
            await FillAsync("#OrderDateTo", "2198/03/10");
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(area, MessageRows.ErrorRow(MsgRelation), MessageRows.InfoRow(MsgNone));

            await SortAsync("OrderDate");

            await MessageRows.ExpectRowsAsync(area, MessageRows.InfoRow(MsgNone));   // エラーの行は消え、0 件の知らせは残る
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
        }

        [TestCase("0件")]
        [TestCase("1ページ")]
        [Basis("DEC-CMN-13"), Basis("SC-ORD-01-B05")]
        public async Task ページ番号_ページが1つ以下でも入力欄は活性(string kind)
        {
            string k = data.NewCustomer('K');
            if (kind == "1ページ") data.NewOrdersSequence(k, 2, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(kind == "0件" ? 0 : 2);

            await Expect(Loc("#pageNo")).ToBeEnabledAsync();
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await ExpectPagerAsync(false, false, false, false);
        }

        [Test, Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("DEC-ORD-02")]
        public async Task ページ番号_0件でEnterしても該当なしの知らせを出す()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));

            await ReloadedAsync(() => GoPageAsync("5"));   // 0 件の Enter は画面を出し直す（DEC-CMN-13）

            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // 範囲外の 5 を受けて 1 ページ目に詰めた
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Rows).ToHaveCountAsync(0);
        }

        [TestCase("99")]
        [TestCase("0")]
        [Basis("DEC-CMN-13"), Basis("DEC-CMN-08")]
        public async Task ページ番号_1ページで範囲外を入れても1ページ目のまま(string input)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);

            await OpenAndSearchAsync(k);
            await ExpectListAsync(Range(ids, 2, 1));

            await GoPageAsync(input);

            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectListAsync(Range(ids, 2, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [TestCase("abc")]
        [TestCase("")]
        [Basis("DEC-CMN-15"), Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("DEC-ORD-02"),
            Basis("規約：画面共通（送信を止める script の検証は Fx_OnSubmit より先、止めたときは呼ばない）"),
            Basis("規約：Web Forms の二重送信の防止（FxDoubleTransmissionCheck on。止めたときは呼ばない）"),
            Basis("references/submit-guard.md の「確かめること」1・2"), Basis("EV-ORD-101"), Basis("DEC-ORD-17")]
        public async Task ページ番号_0件で空と整数でない値をEnterしても該当なしの知らせを出す(string input)
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            string l = data.NewCustomer('L');   // 受注が 1 件ある顧客（その後の操作のため）
            List<int> lIds = data.NewOrdersSequence(l, 1, Start2198);

            await OpenAndSearchAsync(k);
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));

            await GoPageAsync(input);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // abc／空から 1 に変わるのを待つ
            await SubmitGuard.ExpectNoProgressDialogAsync(page);

            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));   // エラーの行は無い。0 件の知らせは残る
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Rows).ToHaveCountAsync(0);

            // その後の操作：L の検索が送られる（送信済みの印が残っていない）
            await SelectAsync("#CustomerID", l);
            await SearchAsync();
            await ExpectListAsync(lIds);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        // ================================================================ 受注詳細・新規登録への遷移（EV-ORD-106・107。OrdTfDetailCase13）
        // 仕様：docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md（NorthwindDbSampleSpec@de77dfc）の 4.2。

        private static readonly Regex DetailUrl = new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?", RegexOptions.IgnoreCase);
        private static readonly Regex EditUrl = new Regex(@"/Aspx/OrdTf/OrdTfEdit\.aspx\?", RegexOptions.IgnoreCase);

        /// <summary>一覧への復帰の URL（受注登録の画面が無いので、遷移の後に直接開く）</summary>
        private async Task OpenBackAsync()
        {
            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx?back=1");
        }

        /// <summary>一覧の行の受注 ID（1 列目のセルの &lt;a&gt;）を選び、詳細の URL へ移るのを待つ</summary>
        private async Task ClickOrderIdAsync(int row)
        {
            ILocator link = Cell(row, 0).Locator("a");
            await Expect(link).ToBeVisibleAsync();
            await link.ClickAsync();
            await Expect(page).ToHaveURLAsync(DetailUrl, new PageAssertionsToHaveURLOptions { Timeout = 60000 });
        }

        [Test, Basis("EV-ORD-106"), Basis("SC-ORD-01-I06")]
        public async Task 一覧_受注IDを選ぶと詳細へ遷移する()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await Expect(Cell(0, 0).Locator("a")).ToHaveTextAsync(o.ToString());
            await ClickOrderIdAsync(0);

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfDetail.aspx").IgnoreCase);
            Assert.That(u.Query, Does.Match(@"(^|[?&])id=" + o + "($|&)"));
        }

        [Test, Basis("EV-ORD-107"), Basis("SC-ORD-01-B03"), Basis("規約：画面共通"), Basis("EV-ORD-206")]
        public async Task 新規登録_一覧状態を保持して登録のURLへ遷移する()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAsync();
            await Expect(Loc("#contents #btnNew")).ToBeVisibleAsync();
            await Expect(Loc("#contents #btnNew")).ToHaveAccessibleNameAsync("新規登録");
            await Expect(Loc("#btnNew")).ToBeEnabledAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await Expect(Loc("#btnNew")).ToBeVisibleAsync();
            await Expect(Loc("#btnNew")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnNew")).ToHaveCountAsync(0);
            // 一覧の上部（#orderList より前。文書の順）
            Assert.That(await page.EvaluateAsync<bool>(
                "() => !!(document.querySelector('#btnNew').compareDocumentPosition(document.querySelector('#orderList')) & Node.DOCUMENT_POSITION_FOLLOWING)"),
                Is.True, "#btnNew が #orderList より前にない（一覧の上部）");
            await Expect(Loc("#contents #btnMain1")).ToHaveAccessibleNameAsync("検索");
            await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            for (int i = 2; i <= 5; i++)
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            await page.ClickAsync("#btnNew");

            await Expect(page).ToHaveURLAsync(EditUrl, new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfEdit.aspx").IgnoreCase);
            Assert.That(u.Query, Does.Contain("mode=new"));
            Assert.That(u.Query, Does.Not.Contain("id="));

            await OpenBackAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
        }

        [Test, Basis("EV-ORD-104"), Basis("DEC-CMN-08"), Basis("EV-ORD-206"), Basis("画面遷移 F-2"), Basis("共通仕様 4 節（検索条件の保持）")]
        public async Task 一覧_ページ番号の入力で移ったページが詳細から戻ると復元される()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await GoPageAsync("3");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await ExpectListAsync(Range(ids, 5, 1));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await page.ClickAsync("#btnBack");

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k, new LocatorAssertionsToHaveValueOptions { Timeout = 60000 });
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectListAsync(Range(ids, 5, 1));
            await Expect(Loc("#pageNo")).ToHaveValueAsync("3");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("DEC-ORD-86"), Basis("EV-ORD-107"), Basis("EV-ORD-206"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19")]
        public async Task 新規登録_入力欄だけ変えても最後に検索した条件で復元される()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            List<int> ids = data.NewOrdersSequence(k, 3, Start2198);
            data.NewOrder(customerId: l, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await SelectAsync("#CustomerID", l);   // 検索しない
            await Expect(Loc("#btnNew")).ToBeEnabledAsync();
            await page.ClickAsync("#btnNew");
            await Expect(page).ToHaveURLAsync(EditUrl, new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            Assert.That(new Uri(page.Url).Query, Does.Contain("mode=new"));

            await OpenBackAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        // ================================================================ 検索条件のクリア（EV-ORD-103。OrdTfComplete）
        // 仕様：docs/spec/test3-testfirst-OrdTfComplete-webforms-tests.md の 2 章。

        /// <summary>条件なしの初期表示（基準 b）：20 行の受注 ID・総件数の文字・ページ情報の文字</summary>
        private sealed class ListBase
        {
            public List<int> Ids;
            public string Total;
            public string PageInfo;
            /// <summary>総ページ数 M（「1 / M ページ」から）</summary>
            public int Pages;
        }

        /// <summary>条件クリア（#btnClear）。押した後に POST の応答と読み込みの完了まで待つ（今の ClickAsync）</summary>
        private async Task ClearAsync()
        {
            await ClickAsync("#btnClear");
        }

        /// <summary>開いた直後の一覧（条件なしの 1 ページ目）を基準 b として読む</summary>
        private async Task<ListBase> BaselineAsync()
        {
            await Expect(Rows).ToHaveCountAsync(20);
            ListBase b = new ListBase { Ids = new List<int>() };
            for (int i = 0; i < 20; i++) b.Ids.Add(int.Parse(await Cell(i, 0).InnerTextAsync()));
            b.Total = (await Loc("#totalCount").InnerTextAsync()).Trim();
            b.PageInfo = (await Loc("#pageInfo").InnerTextAsync()).Trim();
            Match m = Regex.Match(b.PageInfo, @"^1 / (\d+) ページ$");
            Assert.That(m.Success, Is.True, "基準のページ情報が「1 / M ページ」でない：" + b.PageInfo);
            b.Pages = int.Parse(m.Groups[1].Value);
            return b;
        }

        /// <summary>5 つの入力が初期（顧客・担当者・日付が空、出荷状況「すべて」）</summary>
        private async Task ExpectInitialInputsAsync()
        {
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
        }

        /// <summary>一覧が基準 b と同じ（総件数・ページ情報・20 行の並び・#pageNo = 1）</summary>
        private async Task ExpectBaselineAsync(ListBase b)
        {
            await Expect(Loc("#totalCount")).ToHaveTextAsync(b.Total);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(b.PageInfo);
            await ExpectListAsync(b.Ids);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
        }

        /// <summary>#btnClear が 1 つあり、アクセシブル名が「条件クリア」、見えて、活性（SC-ORD-01-B02 活性「常時」）</summary>
        private async Task ExpectClearButtonAsync()
        {
            await Expect(Loc("#btnClear")).ToHaveCountAsync(1);
            await Expect(Loc("#btnClear")).ToBeVisibleAsync();
            await Expect(Loc("#btnClear")).ToHaveAccessibleNameAsync("条件クリア");
            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
        }

        [Test, Basis("SC-ORD-01-B02"), Basis("EV-ORD-103"), Basis("規約：画面共通"), Basis("DEC-CMN-10"), Basis("EV-ORD-101")]
        public async Task クリア_ボタンの配置と表示名と活性()
        {
            string k = data.NewCustomer('K');   // 受注 0 件

            await OpenAsync();
            await ExpectClearButtonAsync();
            // 配置（初期の状態で）：検索条件の領域の中。結果は領域に含まない。メインボタン（フッタの 5 つ）に含まれない
            await Expect(Loc("#searchArea #btnClear")).ToHaveCountAsync(1);
            foreach (string id in new[] { "CustomerID", "EmployeeID", "OrderDateFrom", "OrderDateTo", "ShippedStatus" })
                await Expect(Loc("#searchArea #" + id)).ToHaveCountAsync(1);
            await Expect(Loc("#searchArea #orderList")).ToHaveCountAsync(0);
            await Expect(Loc("#searchArea #pageInfo")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons #btnClear")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons [id^='btnMain']")).ToHaveCountAsync(5);

            // 0 件の後
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));
            await ExpectClearButtonAsync();

            // 検証エラーの後
            await FillAsync("#OrderDateFrom", "2198/03/11");
            await FillAsync("#OrderDateTo", "2198/03/10");
            await SearchAsync();
            await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.ErrorRow(MsgRelation), MessageRows.InfoRow(MsgNone));   // 直前の一覧が 0 件なので、エラー → 0 件の知らせの順で両方出る（DEC-CMN-10）
            await ExpectClearButtonAsync();
        }

        [Test, Basis("EV-ORD-103"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"),
            Basis("SC-ORD-01-I05"), Basis("EV-ORD-102"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"),
            Basis("EV-ORD-104"), Basis("DEC-ORD-04")]
        public async Task クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる()
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('L'), TestData.NewFirstName('F'));
            data.NewOrdersSequence(k, 45, Start2198, employeeId: e);

            await OpenAsync();
            ListBase b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#EmployeeID", e.ToString());
            await FillAsync("#OrderDateFrom", "2198/01/02");
            await FillAsync("#OrderDateTo", "2198/02/05");   // 35 番目の受注日
            await SelectAsync("#ShippedStatus", "未出荷");
            await SearchAsync();
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 35 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            await FillAsync("#pageNo", "2");   // Enter は押さない

            await ClearAsync();

            await ExpectBaselineAsync(b);   // 待ち方：総件数が「全 35 件」でなくなるのを待つ（Expect の再試行）
            await ExpectInitialInputsAsync();
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);

            // 保持された条件も「条件なし」：次のページ移動は条件なしで動く
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / " + b.Pages + " ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync(b.Total);
        }

        [Test, Basis("EV-ORD-103"), Basis("EV-ORD-102"), Basis("SC-ORD-01-I06")]
        public async Task クリア_並べ替えとページが既定に戻りその後の検索も既定の並び()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);

            await OpenAsync();
            ListBase b = await BaselineAsync();
            await SortAsync("OrderID");   // 昇順
            await Expect(Cell(0, 0)).Not.ToHaveTextAsync(b.Ids[0].ToString());
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / " + b.Pages + " ページ");

            await ClearAsync();
            await ExpectBaselineAsync(b);

            await SearchAsync();   // 条件は無いまま
            await ExpectBaselineAsync(b);
        }

        [TestCase("0件")]
        [TestCase("関連チェック")]
        [TestCase("項目の違反")]
        [Basis("EV-ORD-103"), Basis("SC-ORD-01-B02"), Basis("EV-ORD-101"), Basis("DEC-CMN-12"), Basis("DEC-CMN-16"), Basis("DEC-CMN-04"),
            Basis("DEC-CMN-05"), Basis("DEC-ORD-03"), Basis("DEC-ORD-09")]
        public async Task クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る(string kind)
        {
            string k = data.NewCustomer('K');   // 受注 0 件
            string l = data.NewCustomer('L');
            data.NewOrdersSequence(l, 1, Start2198);   // 基準 b が 0 件でないことの保証

            await OpenAsync();
            ListBase b = await BaselineAsync();
            if (kind == "0件")
            {
                await SelectAsync("#CustomerID", k);
                await SearchAsync();
                await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.InfoRow(MsgNone));
                await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            }
            else if (kind == "関連チェック")
            {
                await FillAsync("#OrderDateFrom", "2198/03/11");
                await FillAsync("#OrderDateTo", "2198/03/10");
                await SearchAsync();
                await MessageRows.ExpectRowsAsync(Loc("#messageArea"), MessageRows.ErrorRow(MsgRelation));
            }
            else
            {
                await FillAsync("#OrderDateFrom", "abc");
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }

            await ClearAsync();

            // 検証エラーの後は一覧が b のまま残る（DEC-ORD-03）ので、一覧ではクリアの応答に替わったことが分からない。
            // 先に、入れた値が消えて入力が初期になるのを待つ（"0件" は一覧が b になるのを待つ）
            if (kind == "0件")
            {
                await ExpectBaselineAsync(b);
                await ExpectInitialInputsAsync();
            }
            else
            {
                await ExpectInitialInputsAsync();
                await ExpectBaselineAsync(b);
            }
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-103"), Basis("EV-ORD-206"), Basis("DEC-ORD-19"), Basis("画面遷移 F-2"), Basis("EV-ORD-106")]
        public async Task クリア_詳細から戻っても一覧はクリアした状態のまま()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 45, Start2198);

            await OpenAsync();
            ListBase b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await SortAsync("OrderID");
            await GoPageAsync("2");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ClearAsync();
            await ExpectBaselineAsync(b);

            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(b.Ids[0].ToString());
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await page.ClickAsync("#btnBack");

            // 戻った一覧：クリアした状態（条件なし・既定の並び・1 ページ目）
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(b.PageInfo, new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await ExpectInitialInputsAsync();
            await ExpectBaselineAsync(b);
            await MessageRows.ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-103")]
        public async Task 送信_条件クリアの送信中の2回目の送信は止める()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);

            await OpenAsync();
            ListBase b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(2);

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);
            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnClear", posts);

            await Expect(Rows).ToHaveCountAsync(20, new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
            await ExpectBaselineAsync(b);
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
        }

        [Test, Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-103")]
        public async Task 送信_条件クリアの送信で処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);

            await OpenAsync();
            ListBase b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(2);

            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> watch = await SubmitGuard.WatchProgressDialogAsync(page);
            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
            await page.ClickAsync("#btnClear", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(watch);
            await Expect(Rows).ToHaveCountAsync(20, new LocatorAssertionsToHaveCountOptions { Timeout = 10000 });
            await ExpectBaselineAsync(b);
        }
    }
}
