using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static MVC_Sample.E2ETests.MessageRows;

namespace MVC_Sample.E2ETests
{
    /// <summary>
    /// 受注一覧（SC-ORD-01）の画面のテスト（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）。
    /// 仕様：docs/spec/test3-testfirst-OrdTf-mvc-core-tests.md の 4 章。
    /// B層で確かめること（抽出条件・並び・金額の計算・状況の判定）は繰り返さない。
    /// </summary>
    public class OrdTfScreenTests
    {
        private const string MsgFormat = "受注日は yyyy/MM/dd の形式で指定してください。";
        private const string MsgRelation = "受注日の開始は終了以前を指定してください。";
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

        private static readonly Regex Danger = new Regex(@"\btext-danger\b");
        private static readonly Regex Info = new Regex(@"\btext-info\b");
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
            // 初回のナビゲーション（アプリの再ビルド・ビューのコンパイルの直後）は 5 秒を超えることがあるので、長く待つ
            page.SetDefaultNavigationTimeout(60000);

            // ログイン（/Home/Login。利用者名を入れれば通る）
            await page.GotoAsync("/Home/Login");
            await page.FillAsync("#UserName", "e2e");
            await page.ClickAsync("input[name=normal]");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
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
            await page.ClickAsync(selector);
        }

        private async Task OpenAsync()
        {
            await page.GotoAsync("/OrdTf");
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

        [Test, Basis("EV-ORD-101"), Basis("SC-ORD-01-B01"), Basis("SC-ORD-01-B05"), Basis("cmn-framework.md の画面共通")]
        public async Task 初期表示_ボタン()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);   // 21 件以上あるので次ページが存在する

            await OpenAsync();

            // メインボタンはコンテンツのフッタ部に 5 つ。検索だけ活性
            // キャプションは要素の種類（button・input）に頼らず、アクセシブル名で確かめる
            await Expect(Loc("#contents #btnMain1")).ToHaveAccessibleNameAsync("検索");
            await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            for (int i = 2; i <= 5; i++)
            {
                await Expect(Loc("#contents #btnMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            }
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（規約：画面共通。#contents はフッタを含み、活性・非活性の確かめは非表示でも通るので、上の確かめでは外でも見えなくても通る）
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
            await FillAsync("#OrderDateFrom", "2198-05-15");
            await FillAsync("#OrderDateTo", "2198-05-20");
            await SelectAsync("#ShippedStatus", "未出荷");
            await SearchAsync();

            await ExpectListAsync(new[] { hit });
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            // 5 つの入力欄が操作後も入力のまま
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(e1.ToString());
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198-05-15");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198-05-20");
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
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectPagerAsync(false, false, false, false);
        }

        // ================================================================ 受注管理のメッセージの重なり（OrdTfMessages）
        // 仕様：docs/spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md の 3.4。

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-10"), Basis("DEC-CMN-04"), Basis("EV-ORD-101"), Basis("DEC-ORD-03"), Basis("DEC-ORD-17")]
        public async Task 検索_検証エラーと0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客（読むだけ）

            await OpenAndSearchAsync(k);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await FillAsync("#OrderDateFrom", "2198-03-11");
            await FillAsync("#OrderDateTo", "2198-03-10");
            await SearchAsync();

            // 関連チェックのエラーが先、続いて 0 件の情報（一覧は直前のまま 0 件）
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation), InfoRow(MsgNone));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Rows).ToHaveCountAsync(0);
        }

        // ================================================================ 検索：検証（VAL-DATE・ERR-VALIDATION）

        [Test, Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-ORD-09"), Basis("DEC-CMN-05")]
        public async Task 検索_日付の形式違反は該当項目の直下だけ()
        {
            await OpenAsync();
            await DateInput.TypePartialAsync(page, "#OrderDateFrom");   // 入力途中の値（型が date なので abc は入れられない）
            await FillAsync("#OrderDateTo", "");
            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(await DateInput.IsBadInputAsync(page, "#OrderDateFrom"), Is.True, "入力途中のまま");
        }

        [Test, Basis("DEC-CMN-05"), Basis("DEC-ORD-09")]
        public async Task 検索_終了の形式違反と両方の違反()
        {
            await OpenAsync();
            // (1) 終了だけ（入力途中の値）
            await DateInput.TypePartialAsync(page, "#OrderDateTo");
            await SearchAsync();
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);

            // (2) 開始も違反（入力途中の値）
            await DateInput.TypePartialAsync(page, "#OrderDateFrom");
            await SearchAsync();
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("VAL-DATE"), Basis("EV-ORD-102"), Basis("DEC-CMN-04"), Basis("規約：同時に当たるメッセージ")]
        public async Task 検索_開始が終了より後は共通メッセージ領域()
        {
            await OpenAsync();
            await FillAsync("#OrderDateFrom", "2198-03-11");
            await FillAsync("#OrderDateTo", "2198-03-10");
            await SearchAsync();

            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198-03-11");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198-03-10");
        }

        /// <summary>違反を入れて検索し、違反の表示が出るまで待つ（画面が更新される前に確かめないため）</summary>
        private async Task ViolateAndSearchAsync(string kind)
        {
            if (kind == "format")
            {
                await DateInput.TypePartialAsync(page, "#OrderDateFrom");   // 入力途中の値
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }
            else
            {
                await FillAsync("#OrderDateFrom", "2198-03-11");
                await FillAsync("#OrderDateTo", "2198-03-10");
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
                Assert.That(await DateInput.IsBadInputAsync(page, "#OrderDateFrom"), Is.True, "入力途中のまま");
            }
            else
            {
                await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198-03-11");
                await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198-03-10");
            }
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

        // ================================================================ 並べ替え（EV-ORD-105。テスト仕様 8.4）

        private static readonly DateTime SMid = new DateTime(2198, 3, 10);
        private static readonly DateTime SHigh = new DateTime(2198, 3, 20);
        private static readonly DateTime SLow = new DateTime(2198, 3, 5);
        private static readonly DateTime SBase = new DateTime(2198, 3, 1);

        /// <summary>並べ替えの見出しの操作を押す（#sort + 列のキー）。画面に無ければ Expect で落ちる</summary>
        private async Task SortAsync(string column)
        {
            await ClickAsync("#sort" + column);
        }

        /// <summary>画面の更新（ポストバック）が終わるまで待つ。「変わらないこと」を確かめる前に使う</summary>
        private async Task SettleAsync()
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private sealed class SortData
        {
            public string K;     // 選ぶ顧客（null なら選ばない）
            public int? E;       // 選ぶ担当者（顧客名の列だけ）
            public int O1, O2, O3;
        }

        /// <summary>列ごとのデータ：o1 = 中、o2 = 高、o3 = 低（受注 ID の列だけ値が登録順）。ほかの列は同じ値（受注日 2198/03/01）</summary>
        private SortData MakeSortData(string column)
        {
            SortData d = new SortData();
            if (column == "CustomerName")
            {
                int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('E'));
                string kM = data.NewCustomer('M');
                string kX = data.NewCustomer('X');
                string kC = data.NewCustomer('C');
                d.E = e;
                d.O1 = data.NewOrder(customerId: kM, employeeId: e, orderDate: SBase);
                d.O2 = data.NewOrder(customerId: kX, employeeId: e, orderDate: SBase);
                d.O3 = data.NewOrder(customerId: kC, employeeId: e, orderDate: SBase);
                return d;
            }

            string k = data.NewCustomer('K');
            d.K = k;
            switch (column)
            {
                case "EmployeeName":
                    int eM = data.NewEmployee(TestData.NewLastName('M'), TestData.NewFirstName('M'));
                    int eX = data.NewEmployee(TestData.NewLastName('X'), TestData.NewFirstName('X'));
                    int eC = data.NewEmployee(TestData.NewLastName('C'), TestData.NewFirstName('C'));
                    d.O1 = data.NewOrder(customerId: k, employeeId: eM, orderDate: SBase);
                    d.O2 = data.NewOrder(customerId: k, employeeId: eX, orderDate: SBase);
                    d.O3 = data.NewOrder(customerId: k, employeeId: eC, orderDate: SBase);
                    break;
                case "OrderDate":
                    d.O1 = data.NewOrder(customerId: k, orderDate: SMid);
                    d.O2 = data.NewOrder(customerId: k, orderDate: SHigh);
                    d.O3 = data.NewOrder(customerId: k, orderDate: SLow);
                    break;
                case "RequiredDate":
                    d.O1 = data.NewOrder(customerId: k, orderDate: SBase, requiredDate: SMid);
                    d.O2 = data.NewOrder(customerId: k, orderDate: SBase, requiredDate: SHigh);
                    d.O3 = data.NewOrder(customerId: k, orderDate: SBase, requiredDate: SLow);
                    break;
                case "ShippedDate":
                    d.O1 = data.NewOrder(customerId: k, orderDate: SBase, shippedDate: SMid);
                    d.O2 = data.NewOrder(customerId: k, orderDate: SBase, shippedDate: SHigh);
                    d.O3 = data.NewOrder(customerId: k, orderDate: SBase, shippedDate: SLow);
                    break;
                case "ShipperName":
                    int sM = data.NewShipper(mark: 'M');
                    int sX = data.NewShipper(mark: 'X');
                    int sC = data.NewShipper(mark: 'C');
                    d.O1 = data.NewOrder(customerId: k, orderDate: SBase, shipVia: sM);
                    d.O2 = data.NewOrder(customerId: k, orderDate: SBase, shipVia: sX);
                    d.O3 = data.NewOrder(customerId: k, orderDate: SBase, shipVia: sC);
                    break;
                default:   // OrderID
                    d.O1 = data.NewOrder(customerId: k, orderDate: SBase);
                    d.O2 = data.NewOrder(customerId: k, orderDate: SBase);
                    d.O3 = data.NewOrder(customerId: k, orderDate: SBase);
                    break;
            }
            return d;
        }

        /// <summary>顧客（顧客名の列だけ担当者）を選んで検索する</summary>
        private async Task OpenAndSearchAsync(SortData d)
        {
            if (d.E.HasValue)
            {
                await OpenAsync();
                await SelectAsync("#EmployeeID", d.E.Value.ToString());
                await SearchAsync();
            }
            else
            {
                await OpenAndSearchAsync(d.K);
            }
        }

        private static List<int> Asc(string column, SortData d)
        {
            // 受注 ID の列だけ値が登録順
            return column == "OrderID"
                ? new List<int> { d.O1, d.O2, d.O3 }
                : new List<int> { d.O3, d.O1, d.O2 };
        }

        private static List<int> Desc(string column, SortData d)
        {
            List<int> r = Asc(column, d);
            r.Reverse();
            return r;
        }

        private async Task ExpectSortedListAsync(List<int> ids)
        {
            await ExpectListAsync(ids);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        /// <summary>i 番目（1 から）の受注を i の昇順で fromI から toI まで</summary>
        private static List<int> AscRange(List<int> ids, int fromI, int toI)
        {
            List<int> r = new List<int>();
            for (int i = fromI; i <= toI; i++) r.Add(ids[i - 1]);
            return r;
        }

        [TestCase("OrderID")]
        [TestCase("CustomerName")]
        [TestCase("EmployeeName")]
        [TestCase("OrderDate")]
        [TestCase("RequiredDate")]
        [TestCase("ShippedDate")]
        [TestCase("ShipperName")]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public async Task 並べ替え_見出しを選ぶと昇順_もう一度で降順_もう一度で昇順(string column)
        {
            SortData d = MakeSortData(column);
            await OpenAndSearchAsync(d);

            await SortAsync(column);
            await ExpectSortedListAsync(Asc(column, d));

            await SortAsync(column);
            await ExpectSortedListAsync(Desc(column, d));

            await SortAsync(column);
            await ExpectSortedListAsync(Asc(column, d));
        }

        [TestCase(1)]
        [TestCase(2)]
        [Basis("EV-ORD-105")]
        public async Task 並べ替え_別の列を選ぶと昇順から始まる(int dateClicks)
        {
            string k = data.NewCustomer('K');
            int o1 = data.NewOrder(customerId: k, orderDate: SMid, requiredDate: new DateTime(2198, 4, 5));
            int o2 = data.NewOrder(customerId: k, orderDate: SHigh, requiredDate: new DateTime(2198, 4, 10));
            int o3 = data.NewOrder(customerId: k, orderDate: SLow, requiredDate: new DateTime(2198, 4, 20));

            await OpenAndSearchAsync(k);
            for (int i = 0; i < dateClicks; i++) await SortAsync("OrderDate");
            await ExpectListAsync(dateClicks == 1 ? new[] { o3, o1, o2 } : new[] { o2, o1, o3 });

            await SortAsync("RequiredDate");

            await ExpectListAsync(new[] { o1, o2, o3 });   // 昇順から始まる
        }

        [TestCase(7, "合計金額")]
        [TestCase(8, "状況")]
        [Basis("EV-ORD-105"), Basis("SC-ORD-01-I06")]
        public async Task 並べ替え_不可の列の見出しは処理しない(int colIndex, string caption)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            // 構造：並べ替え可の 7 列の th が button を 1 つずつ持ち、不可の 2 列の th は button・a・input を持たない
            ILocator ths = Loc("#orderList thead th");
            for (int i = 0; i < 7; i++)
                await Expect(ths.Nth(i).Locator("button")).ToHaveCountAsync(1);
            await Expect(ths.Nth(7).Locator("button, a, input")).ToHaveCountAsync(0);
            await Expect(ths.Nth(8).Locator("button, a, input")).ToHaveCountAsync(0);

            await Expect(ths.Nth(colIndex)).ToHaveTextAsync(caption);
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, 0);   // 待たせずに通し、POST の件数だけ数える
            await ths.Nth(colIndex).ClickAsync();
            await SettleAsync();
            Assert.That(posts.Count, Is.EqualTo(0), "不可の列の見出しを押して何かが送られている（POST の件数）");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[24].ToString());   // i = 25（既定の並び）
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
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
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());    // i = 1（受注日の昇順）
            await Expect(Cell(19, 0)).ToHaveTextAsync(ids[19].ToString());   // i = 20
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-105"), Basis("DEC-ORD-04")]
        public async Task 並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            int o1 = data.NewOrder(customerId: k, orderDate: SMid);
            int o2 = data.NewOrder(customerId: k, orderDate: SHigh);
            int o3 = data.NewOrder(customerId: k, orderDate: SLow);
            data.NewOrder(customerId: l, orderDate: SBase);

            await OpenAndSearchAsync(k);
            await SelectAsync("#CustomerID", l);   // 検索はしない

            await SortAsync("OrderDate");

            await ExpectListAsync(new[] { o3, o1, o2 });
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
        }

        [Test, Basis("EV-ORD-102"), Basis("EV-ORD-105")]
        public async Task 並べ替え_検索しても並べ替えは維持される()
        {
            string k = data.NewCustomer('K');
            int o1 = data.NewOrder(customerId: k, orderDate: SMid);
            int o2 = data.NewOrder(customerId: k, orderDate: SHigh);
            int o3 = data.NewOrder(customerId: k, orderDate: SLow);

            await OpenAndSearchAsync(k);
            await SortAsync("OrderDate");
            await ExpectListAsync(new[] { o3, o1, o2 });

            await SearchAsync();
            await SettleAsync();

            await ExpectListAsync(new[] { o3, o1, o2 });   // 既定の並び (o2, o1, o3) に戻らない
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
        }

        [Test, Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        public async Task 並べ替え_ページ切替でも維持される()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await SortAsync("OrderDate");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());   // i = 1
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[20].ToString());   // i = 21
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageLast");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(Rows).ToHaveCountAsync(5);
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[40].ToString());   // i = 41
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageFirst");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());   // i = 1
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-ORD-03")]
        public async Task 並べ替え_検証エラーの後も並べ替えを維持する()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await SortAsync("OrderDate");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());

            await DateInput.TypePartialAsync(page, "#OrderDateFrom");   // 入力途中の値
            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());   // i = 1（昇順のまま）

            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[20].ToString());   // i = 21
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-ORD-17"), Basis("EV-ORD-101"), Basis("EV-ORD-102"), Basis("DEC-ORD-02"), Basis("EV-ORD-105"), Basis("規約：同時に当たるメッセージ")]
        public async Task 並べ替え_0件でも該当なしのメッセージを出す()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await SortAsync("OrderDate");
            await SettleAsync();

            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
        }

        // ================================================================ 受注管理の直し（OrdTfRevise）
        // 仕様：docs/spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md の 3.2。

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 一覧_日付の入力欄はdate型()
        {
            await OpenAsync();

            await Expect(Loc("#OrderDateFrom")).ToHaveAttributeAsync("type", "date");
            await Expect(Loc("#OrderDateTo")).ToHaveAttributeAsync("type", "date");
        }

        [Test, Basis("規約：日付の入力（変換は yyyy-MM-dd に厳密に合う値だけ。1.1）"), Basis("DEC-ORD-09"), Basis("VAL-DATE")]
        public async Task 検索_5桁の年の日付は形式の違反として扱う()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(2);

            // 5 桁の年。FillAsync が受け付けなければ、値を直接設定して input・change を発火する
            await Expect(Loc("#OrderDateFrom")).ToBeVisibleAsync();
            try { await page.FillAsync("#OrderDateFrom", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await page.EvalOnSelectorAsync("#OrderDateFrom",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await page.InputValueAsync("#OrderDateFrom"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");

            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);   // 変換されずに B層が形式の違反にする
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Rows).ToHaveCountAsync(2);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
        }

        // ================================================================ 送信の止め方（規約：送信を止めたら送信の処理を呼ばない）
        // 仕様：docs/spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md

        private async Task SearchByAsync(string via, string enterSelector, bool noWait)
        {
            if (via == "button")
            {
                await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
                await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = noWait });
            }
            else
            {
                await Expect(Loc(enterSelector)).ToBeVisibleAsync();
                await page.PressAsync(enterSelector, "Enter", new PagePressOptions { NoWaitAfter = noWait });
            }
        }

        [TestCase("#OrderDateFrom", "button")]
        [TestCase("#OrderDateTo", "button")]
        [TestCase("#OrderDateFrom", "enter")]
        [TestCase("#OrderDateTo", "enter")]
        [Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09")]
        public async Task 検索_形式違反で止めたら処理中ダイアログは出ない(string field, string via)
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);
            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await DateInput.TypePartialAsync(page, field);
            List<string> posts = DateInput.RecordPosts(page);

            await SearchByAsync(via, field, false);

            bool from = field == "#OrderDateFrom";
            await Expect(Loc(from ? "#OrderDateFromError" : "#OrderDateToError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc(from ? "#OrderDateToError" : "#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            await DateInput.ExpectNoPostAsync(page, posts);
            Assert.That(await DateInput.IsBadInputAsync(page, field), Is.True, "入力途中のまま");
        }

        [Test, Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("VAL-DATE"), Basis("DEC-ORD-09")]
        public async Task 検索_5桁の年の形式違反で止めたら処理中ダイアログは出ない()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);
            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await Expect(Loc("#OrderDateFrom")).ToBeVisibleAsync();
            try { await page.FillAsync("#OrderDateFrom", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await page.EvalOnSelectorAsync("#OrderDateFrom",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await page.InputValueAsync("#OrderDateFrom"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");

            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
        }

        [TestCase("fix", "button")]
        [TestCase("empty", "button")]
        [TestCase("fix", "enter")]
        [TestCase("empty", "enter")]
        [Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("VAL-DATE"), Basis("ERR-VALIDATION"), Basis("EV-ORD-102"), Basis("DEC-CMN-05")]
        public async Task 検索_形式違反で止めた後に直して検索すると送信され結果が出る(string how, string via)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await DateInput.TypePartialAsync(page, "#OrderDateFrom");
            await SearchAsync();
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);   // 止めた後の状態（ダイアログとマスクが無い）を、直す操作の前に確かめる

            List<string> posts = DateInput.RecordPosts(page);
            await FillAsync("#OrderDateFrom", how == "fix" ? "2000-01-01" : "");
            await SearchByAsync(via, "#OrderDateFrom", false);

            await ExpectListAsync(Range(ids, 2, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts.Count, Is.EqualTo(1), "検索が送られている（POST：" + string.Join(", ", posts) + "）");
        }

        [TestCase("button")]
        [TestCase("enter")]
        [Basis("規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）"), Basis("EV-ORD-102")]
        public async Task 検索_正しい入力は送信され処理中ダイアログが出る(string via)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            await FillAsync("#OrderDateFrom", "2000-01-01");
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await SearchByAsync(via, "#OrderDateFrom", true);

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await ExpectListAsync(Range(ids, 2, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("規約：送信を止めないときは送信の処理を呼ぶ"), Basis("EV-ORD-104")]
        public async Task ページ移動_正しい操作は送信され処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(20);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#btnPageNext")).ToBeEnabledAsync();
            await page.ClickAsync("#btnPageNext", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(1);
        }

        [Test, Basis("規約：送信を止めないときは送信の処理を呼ぶ"), Basis("EV-ORD-105")]
        public async Task 並べ替え_正しい操作は送信され処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(2);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#sortOrderID")).ToBeEnabledAsync();
            await page.ClickAsync("#sortOrderID", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await Expect(Loc("#orderList th:has(#sortOrderID)")).ToHaveAttributeAsync("aria-sort", "ascending");
            await ExpectListAsync(new List<int> { ids[0], ids[1] });
        }

        // ================================================================ ページ番号の入力（DEC-CMN-08）

        private async Task EnterPageNoAsync(string text)
        {
            await Expect(Loc("#pageNo")).ToBeVisibleAsync();
            await page.FillAsync("#pageNo", text);
            await page.PressAsync("#pageNo", "Enter");
        }

        [Test, Basis("DEC-CMN-08")]
        public async Task ページ番号_今のページ番号を出し先頭_前_番号_次_末尾の順に並ぶ()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 45, Start2198);
            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
            string[] order = await page.EvalOnSelectorAllAsync<string[]>(
                "#btnPageFirst, #btnPagePrev, #pageNo, #btnPageNext, #btnPageLast", "els => els.map(e => e.id)");
            Assert.That(order, Is.EqualTo(new[] { "btnPageFirst", "btnPagePrev", "pageNo", "btnPageNext", "btnPageLast" }), "DOM の並び");
            await ExpectPagerAsync(true, true, true, true);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
        }

        [TestCase("3", "3 / 3 ページ", 5, 5)]
        [TestCase("2", "2 / 3 ページ", 20, 25)]
        [Basis("DEC-CMN-08"), Basis("EV-ORD-104")]
        public async Task ページ番号_入力してEnterでそのページへ移る(string input, string pageInfo, int rowCount, int topI)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            await EnterPageNoAsync(input);

            await Expect(Loc("#pageInfo")).ToHaveTextAsync(pageInfo);
            await ExpectListAsync(Range(ids, topI, topI - rowCount + 1));
            await Expect(Loc("#pageNo")).ToHaveValueAsync(input);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [TestCase("99", "3 / 3 ページ", "3")]
        [TestCase("0", "1 / 3 ページ", "1")]
        [TestCase("-5", "1 / 3 ページ", "1")]
        [TestCase("99999999999", "3 / 3 ページ", "3")]
        [TestCase("-99999999999", "1 / 3 ページ", "1")]
        [TestCase("99999999999999999999", "3 / 3 ページ", "3")]
        [TestCase("-99999999999999999999", "1 / 3 ページ", "1")]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-06")]
        public async Task ページ番号_範囲外は先頭か最終ページに詰める(string input, string pageInfo, string pageNo)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            await EnterPageNoAsync(input);

            await Expect(Loc("#pageInfo")).ToHaveTextAsync(pageInfo);
            if (pageInfo.StartsWith("3")) await ExpectListAsync(Range(ids, 5, 1));
            else await ExpectListAsync(Range(ids, 45, 26));
            await Expect(Loc("#pageNo")).ToHaveValueAsync(pageNo);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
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

            await EnterPageNoAsync(input);
            await SettleAsync();

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-CMN-08"), Basis("EV-ORD-104"), Basis("DEC-ORD-04")]
        public async Task ページ番号_入力欄だけ変えても最後に検索した条件と並びで移る()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            data.NewOrdersSequence(l, 1, Start2198);
            await OpenAndSearchAsync(k);
            await SortAsync("OrderDate");   // 昇順
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());
            await SelectAsync("#CustomerID", l);   // 検索はしない

            await EnterPageNoAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[20].ToString());   // i = 21（昇順の 2 ページ目）
            for (int i = 0; i < 20; i++)
                await Expect(Cell(i, 1)).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        // ================================================================ 受注管理の二重送信の防止（OrdTfDoubleSubmit）
        // 仕様：docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md の 4.1・4.2。

        [TestCase("検索ボタン")]
        [TestCase("検索のEnter")]
        [TestCase("次へ")]
        [TestCase("並べ替え")]
        [TestCase("ページ番号のEnter")]
        [Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"),
            Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08")]
        public async Task 送信_送信中の2回目の送信は止める(string target)
        {
            string k = data.NewCustomer('K');
            bool twoPages = target == "次へ" || target == "ページ番号のEnter";
            List<int> ids = data.NewOrdersSequence(k, twoPages ? 21 : 2, Start2198);

            await OpenAsync();
            await SelectAsync("#CustomerID", k);
            if (twoPages || target == "並べ替え")
            {
                await SearchAsync();
                if (twoPages)
                {
                    await Expect(Rows).ToHaveCountAsync(20);
                    await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
                }
                else
                {
                    await ExpectListAsync(Range(ids, 2, 1));   // 押す前：2 行・既定の並び（受注日の降順）
                }
            }
            if (target == "検索のEnter") await FillAsync("#OrderDateFrom", "2000-01-01");
            if (target == "ページ番号のEnter") await FillAsync("#pageNo", "2");

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);
            switch (target)
            {
                case "検索ボタン": await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnMain1", posts); break;
                case "検索のEnter": await SubmitGuard.PressTwiceWhileSendingAsync(page, "#OrderDateFrom", "Enter", posts); break;
                case "次へ": await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnPageNext", posts); break;
                case "並べ替え": await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#sortOrderID", posts); break;
                default: await SubmitGuard.PressTwiceWhileSendingAsync(page, "#pageNo", "Enter", posts); break;
            }

            LocatorAssertionsToHaveCountOptions slow = new LocatorAssertionsToHaveCountOptions { Timeout = 10000 };
            if (twoPages)
            {
                await Expect(Rows).ToHaveCountAsync(1, slow);
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            }
            else
            {
                await Expect(Rows).ToHaveCountAsync(2, slow);
                if (target == "並べ替え")
                {
                    // 押す前から 2 行あるので、応答（3500 ms 遅らせている）で 1 行目が替わるのを 10 秒で待ってから、並びを確かめる
                    await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 10000 });
                    await ExpectListAsync(new[] { ids[0], ids[1] });   // 受注 ID の昇順
                }
                else await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            }
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
        }

        [TestCase("#OrderDateFrom")]
        [TestCase("#OrderDateTo")]
        [Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-11"), Basis("DEC-CMN-05"), Basis("DEC-ORD-09"), Basis("VAL-DATE"),
            Basis("EV-ORD-101"), Basis("DEC-ORD-03")]
        public async Task 検索_項目の違反と0件の知らせが両方出る(string field)
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            bool from = field == "#OrderDateFrom";
            string target = from ? "#OrderDateFromError" : "#OrderDateToError";
            string other = from ? "#OrderDateToError" : "#OrderDateFromError";

            // (1) 0 件
            await OpenAndSearchAsync(k);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));

            // (2) 項目の違反（入力途中の値）：領域は 0 件の知らせだけ、違反は項目の直下。送信は止まる
            await DateInput.TypePartialAsync(page, field);
            List<string> posts = DateInput.RecordPosts(page);
            await SearchAsync();
            await Expect(Loc(target)).ToHaveTextAsync(MsgFormat);
            await Expect(Loc(other)).ToHaveTextAsync(Empty);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectPagerAsync(false, false, false, false);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            Assert.That(await DateInput.IsBadInputAsync(page, field), Is.True, "入力途中のまま");
            await DateInput.ExpectNoPostAsync(page, posts);

            // (3) 空にして検索：送られ（止められていない）、0 件の知らせは当たり続ける
            await FillAsync(field, "");
            List<string> posts2 = DateInput.RecordPosts(page);
            await SearchAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            posts2 = EventRecord.Snapshot(posts2);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts2.Count, Is.EqualTo(1), "検索が送られている（POST：" + string.Join(", ", posts2) + "）");
        }

        // ================================================================ 受注一覧の 10 回目の決定への追随（OrdTfListCase2Catchup）
        // 仕様：docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md の 3 章。

        /// <summary>要求納期データ：i 番目の要求納期 = 2198/03/01 + ((7 × i + 3) mod 45) 日（0〜44 の並べ替えなので 45 件とも別の日）</summary>
        private static DateTime ReqDate(int i) { return new DateTime(2198, 3, 1).AddDays((7 * i + 3) % 45); }

        /// <summary>顧客 k に受注 45 件（i 番目の受注日 = 2198/01/01 + i 日、要求納期 = ReqDate(i)）を i の順に入れ、受注 ID（i 番目 = ids[i - 1]）を返す</summary>
        private List<int> NewRequiredDateData(string k)
        {
            List<int> ids = new List<int>();
            for (int i = 1; i <= 45; i++)
                ids.Add(data.NewOrder(customerId: k, orderDate: Start2198.AddDays(i), requiredDate: ReqDate(i)));
            return ids;
        }

        /// <summary>受注 ID を要求納期の降順に並べた列 D（テストが入れた日付から計算する）</summary>
        private static List<int> DescByRequired(List<int> ids)
        {
            return Enumerable.Range(1, 45).OrderByDescending(i => ReqDate(i)).Select(i => ids[i - 1]).ToList();
        }

        /// <summary>ページ p（1 始まり）の行 = D[(p - 1) × 20 ..]（20 行。3 ページ目は 5 行）</summary>
        private static List<int> PageOf(List<int> d, int p)
        {
            return d.Skip((p - 1) * 20).Take(20).ToList();
        }

        /// <summary>要求納期の見出しを 2 回押して降順 D にする（1 回目の昇順 A の先頭 = D の末尾を待ってから 2 回目を押す）</summary>
        private async Task SortRequiredDescAsync(List<int> d)
        {
            await SortAsync("RequiredDate");
            await Expect(Cell(0, 0)).ToHaveTextAsync(d[44].ToString());
            await SortAsync("RequiredDate");
            await Expect(Cell(0, 0)).ToHaveTextAsync(d[0].ToString());
        }

        private async Task FillFiveDigitYearAsync()
        {
            await Expect(Loc("#OrderDateFrom")).ToBeVisibleAsync();
            try { await page.FillAsync("#OrderDateFrom", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await page.EvalOnSelectorAsync("#OrderDateFrom",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await page.InputValueAsync("#OrderDateFrom"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");
        }

        /// <summary>#pageNo に値を入れ、POST を遅らせて Enter（NoWaitAfter）。処理中ダイアログが出ること</summary>
        private async Task EnterPageNoHeldAsync(string text)
        {
            await Expect(Loc("#pageNo")).ToBeVisibleAsync();
            await page.FillAsync("#pageNo", text);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);
            await page.PressAsync("#pageNo", "Enter", new PagePressOptions { NoWaitAfter = true });
            await SubmitGuard.ExpectProgressDialogAsync(dialog);
        }

        // ---------------------------------------------------------------- 3.2 並べ替え（要求納期の降順）

        [Test, Basis("EV-ORD-102"), Basis("EV-ORD-105")]
        public async Task 並べ替え_要求納期の降順は検索しても維持される()
        {
            string k = data.NewCustomer('K');
            List<int> d = DescByRequired(NewRequiredDateData(k));

            await OpenAndSearchAsync(k);
            await SortRequiredDescAsync(d);

            await SearchAsync();
            await SettleAsync();

            await ExpectListAsync(PageOf(d, 1));   // 昇順 A（先頭 i = 6）にも既定の並び（先頭 i = 45）にも戻らない
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-104"), Basis("EV-ORD-105")]
        public async Task 並べ替え_要求納期の降順はページ切替でも維持される()
        {
            string k = data.NewCustomer('K');
            List<int> d = DescByRequired(NewRequiredDateData(k));

            await OpenAndSearchAsync(k);
            await SortRequiredDescAsync(d);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await ExpectListAsync(PageOf(d, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(PageOf(d, 2));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageLast");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await ExpectListAsync(PageOf(d, 3));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync("#btnPageFirst");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await ExpectListAsync(PageOf(d, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("EV-ORD-102"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-ORD-03")]
        public async Task 並べ替え_要求納期の降順は検証エラーの後も維持される()
        {
            string k = data.NewCustomer('K');
            List<int> d = DescByRequired(NewRequiredDateData(k));

            await OpenAndSearchAsync(k);
            await SortRequiredDescAsync(d);

            await DateInput.TypePartialAsync(page, "#OrderDateFrom");   // 入力途中の値
            await SearchAsync();

            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await ExpectListAsync(PageOf(d, 1));

            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(Cell(0, 0)).ToHaveTextAsync(d[20].ToString());
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        // ---------------------------------------------------------------- 3.3 ページ番号の入力

        [Test, Basis("DEC-CMN-08")]
        public async Task ページ番号_最初の表示では1()
        {
            await OpenAsync();

            await Expect(Loc("#pageNo")).ToBeEnabledAsync();
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
        }

        [Test, Basis("DEC-CMN-08"), Basis("EV-ORD-104"), Basis("DEC-ORD-04"), Basis("EV-ORD-105")]
        public async Task ページ番号_入力欄だけ変えても要求納期の降順で移る()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            List<int> d = DescByRequired(NewRequiredDateData(k));
            data.NewOrdersSequence(l, 1, Start2198);

            await OpenAndSearchAsync(k);
            await SortRequiredDescAsync(d);
            await SelectAsync("#CustomerID", l);   // 検索はしない

            await EnterPageNoAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(PageOf(d, 2));
            for (int i = 0; i < 20; i++)
                await Expect(Cell(i, 1)).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(l);
        }

        [TestCase("format")]
        [TestCase("relation")]
        [TestCase("5桁の年")]
        [Basis("DEC-CMN-08"), Basis("DEC-ORD-03"), Basis("DEC-ORD-04"), Basis("EV-ORD-104"), Basis("EV-ORD-102")]
        public async Task ページ番号_検証エラーの後も直前の検索条件で移る(string kind)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            if (kind == "5桁の年")
            {
                await FillFiveDigitYearAsync();
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }
            else
            {
                await ViolateAndSearchAsync(kind);
            }

            await ExpectListAsync(Range(ids, 45, 26));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await EnterPageNoAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ExpectListAsync(Range(ids, 25, 6));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
        }

        [Test, Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("EV-ORD-104")]
        public async Task ページ番号_移動先が無くなっていたら最終ページ()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");

            // テストが DB から K の受注を 30 件消す（15 件残す）。画面は古いままで、#pageNo に 3 は範囲内
            data.DeleteOrders(ids.GetRange(0, 30));

            await EnterPageNoAsync("3");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectListAsync(Range(ids, 45, 31));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 15 件");
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await ExpectPagerAsync(false, false, false, false);
        }

        [TestCase("末尾")]
        [TestCase("前へ")]
        [TestCase("先頭")]
        [Basis("DEC-CMN-08"), Basis("DEC-CMN-12"), Basis("DEC-ORD-03"), Basis("DEC-ORD-04"), Basis("EV-ORD-104"),
            Basis("スキル opentouryo-layer-p-mvc：直前の条件で動く送信の送信元に formnovalidate（jQuery Validation に止められ、ダイアログが残る）")]
        public async Task ページ移動_5桁の年が残っていても先頭と前へと末尾は直前の検索条件で移る(string button)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            // 前へ・先頭は 3 ページ目から押す（先頭と前へは 2 ページ目からだと結果が同じ）。末尾は 1 ページ目から押す
            if (button != "末尾")
            {
                await ClickAsync("#btnPageLast");
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            }

            await FillFiveDigitYearAsync();
            await SearchAsync();

            // エラーの直後：直前の表示のまま（DEC-ORD-03）
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            if (button == "末尾")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await ExpectListAsync(Range(ids, 45, 26));
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
                await ExpectListAsync(Range(ids, 5, 1));
            }
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            await ClickAsync(button == "末尾" ? "#btnPageLast" : button == "前へ" ? "#btnPagePrev" : "#btnPageFirst");

            // 押した後：直前の検索条件で移り、前の検索のエラーが消える。入力欄は入れた値のまま
            if (button == "末尾")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
                await ExpectListAsync(Range(ids, 5, 1));
            }
            else if (button == "前へ")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await ExpectListAsync(Range(ids, 25, 6));
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await ExpectListAsync(Range(ids, 45, 26));
            }
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("12345-01-02");
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
        }

        // ---------------------------------------------------------------- 3.4 二重送信の防止

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-104"), Basis("DEC-CMN-08")]
        public async Task 送信_ページ番号のEnterで処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");

            await EnterPageNoHeldAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(1);
        }

        [TestCase("abc")]
        [TestCase("")]
        [Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("DEC-CMN-08"),
            Basis("submit-guard.md：確かめること 1"), Basis("submit-guard.md：確かめること 2")]
        public async Task 送信_ページ番号の空と整数でない値は処理中ダイアログが出ず_その後に移れる(string input)
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);
            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");

            await EnterPageNoAsync(input);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // 入れた値から今のページ番号に戻る

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(20);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await SubmitGuard.ExpectNoProgressDialogAsync(page);

            await ClickAsync("#btnPageNext");   // その後の操作（送信済みの印が残っていない）
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Rows).ToHaveCountAsync(1);
        }

        // ---------------------------------------------------------------- 3.5 前の検索のエラーの持ち越しと、ページが 1 つ以下のときのページ番号

        [TestCase("関連チェック_次へ")]
        [TestCase("関連チェック_並べ替え")]
        [TestCase("関連チェック_ページ番号")]
        [TestCase("項目の違反_次へ")]
        [TestCase("項目の違反_並べ替え")]
        [TestCase("項目の違反_ページ番号")]
        [TestCase("5桁の年_次へ")]
        [TestCase("5桁の年_並べ替え")]
        [TestCase("5桁の年_ページ番号")]
        [Basis("DEC-CMN-12"), Basis("DEC-CMN-14"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("EV-ORD-104"), Basis("EV-ORD-105"), Basis("DEC-CMN-08"),
            Basis("規約：送信を止めたら送信の処理を呼ばない")]
        public async Task メッセージ_前の検索のエラーは次の操作の後に消える(string key)
        {
            string vio = key.Split('_')[0];
            string op = key.Split('_')[1];
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");

            if (vio == "関連チェック")
            {
                await FillAsync("#OrderDateFrom", "2198-03-11");
                await FillAsync("#OrderDateTo", "2198-03-10");
                await SearchAsync();
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation));
            }
            else if (vio == "項目の違反")
            {
                await DateInput.TypePartialAsync(page, "#OrderDateFrom");
                List<string> posts = DateInput.RecordPosts(page);
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
                await DateInput.ExpectNoPostAsync(page, posts);   // 入力途中の値の送信は止まる（規約）
            }
            else
            {
                await FillFiveDigitYearAsync();
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }

            if (op == "次へ") await ClickAsync("#btnPageNext");
            else if (op == "並べ替え") await SortAsync("OrderDate");
            else await EnterPageNoAsync("2");

            // 一覧は直前の検索条件で動く
            if (op == "並べ替え")
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());
            }
            else
            {
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(Cell(0, 0)).ToHaveTextAsync(ids[24].ToString());
            }
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 45 件");

            // 前のエラーは共通メッセージ領域にも項目の直下にも出ない
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            // 入力欄：サーバが受け取れる値は入れた値のまま。入力途中の値は確かめない（DEC-CMN-14）
            if (vio == "関連チェック")
            {
                await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198-03-11");
                await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198-03-10");
            }
            else if (vio == "5桁の年")
            {
                await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("12345-01-02");
            }
        }

        [Test, Basis("DEC-CMN-12"), Basis("DEC-ORD-17"), Basis("DEC-CMN-10")]
        public async Task メッセージ_0件の知らせは並べ替えの後も出し続け_前の検索のエラーは消える()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await FillAsync("#OrderDateFrom", "2198-03-11");
            await FillAsync("#OrderDateTo", "2198-03-10");
            await SearchAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation), InfoRow(MsgNone));

            await SortAsync("OrderDate");

            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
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

            await ExpectPagerAsync(false, false, false, false);   // 検索の応答が出るまで待つ（最初の表示は次ページが在る）
            await Expect(Loc("#pageNo")).ToBeEnabledAsync();
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
        }

        [Test, Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("DEC-ORD-02"), Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"),
            Basis("submit-guard.md：確かめること 3")]
        public async Task ページ番号_0件でEnterしても該当なしの知らせを出す()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));

            await EnterPageNoHeldAsync("5");

            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Rows).ToHaveCountAsync(0);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // 入力 5 を受けて 1 ページ目に詰めた
        }

        [TestCase("2")]
        [TestCase("99")]
        [TestCase("0")]
        [Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"),
            Basis("submit-guard.md：確かめること 3")]
        public async Task ページ番号_1ページで範囲外を入れても1ページ目のまま(string input)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);

            await OpenAndSearchAsync(k);
            await ExpectListAsync(Range(ids, 2, 1));

            await EnterPageNoHeldAsync(input);

            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await ExpectListAsync(Range(ids, 2, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [TestCase("abc")]
        [TestCase("")]
        [Basis("DEC-CMN-15"), Basis("DEC-CMN-13"), Basis("DEC-CMN-08"), Basis("DEC-ORD-02"), Basis("規約：送信を止めたら送信の処理を呼ばない"),
            Basis("submit-guard.md：確かめること 1")]
        public async Task ページ番号_0件で空と整数でない値をEnterしても該当なしの知らせを出す(string input)
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客

            await OpenAndSearchAsync(k);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));

            await EnterPageNoAsync(input);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");   // 入れた値から 1 に戻る

            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 1 ページ");
            await Expect(Rows).ToHaveCountAsync(0);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
        }

        // ================================================================ 受注管理の残り：検索条件のクリア（OrdTfComplete）
        // 仕様：docs/spec/test3-testfirst-OrdTfComplete-mvc-core-tests.md の 2 章。

        /// <summary>基準 b：条件なしの初期表示の 20 行の受注 ID の並び・総件数・ページ情報の文字</summary>
        private sealed class Baseline
        {
            public List<string> Ids = new List<string>();
            public string Total;
            public string PageInfo;
        }

        private async Task<Baseline> BaselineAsync()
        {
            await Expect(Rows).ToHaveCountAsync(20);
            Baseline b = new Baseline();
            for (int i = 0; i < 20; i++) b.Ids.Add((await Cell(i, 0).InnerTextAsync()).Trim());
            b.Total = (await Loc("#totalCount").InnerTextAsync()).Trim();
            b.PageInfo = (await Loc("#pageInfo").InnerTextAsync()).Trim();
            return b;
        }

        /// <summary>一覧が基準 b と同じ（総件数・ページ情報・20 行の並び・ページ番号の入力欄が 1）</summary>
        private async Task ExpectBaselineAsync(Baseline b, int timeoutMs = 5000)
        {
            await Expect(Loc("#totalCount")).ToHaveTextAsync(b.Total, new LocatorAssertionsToHaveTextOptions { Timeout = timeoutMs });
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(b.PageInfo, new LocatorAssertionsToHaveTextOptions { Timeout = timeoutMs });
            await Expect(Rows).ToHaveCountAsync(20, new LocatorAssertionsToHaveCountOptions { Timeout = timeoutMs });
            for (int i = 0; i < 20; i++)
                await Expect(Cell(i, 0)).ToHaveTextAsync(b.Ids[i]);
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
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

        /// <summary>古い画面に印を付ける（押した後に、印の無い画面＝応答の画面を待つため）</summary>
        private async Task MarkOldPageAsync()
        {
            await page.EvaluateAsync("() => document.documentElement.dataset.beforeClear = '1'");
        }

        /// <summary>印の無い画面（押した後の応答の画面）に替わるのを待つ</summary>
        private async Task ExpectNewPageAsync(int timeoutMs = 5000)
        {
            await Expect(Loc("html[data-before-clear]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = timeoutMs });
        }

        /// <summary>条件クリアを押し、応答の画面に替わるまで待つ</summary>
        private async Task ClearAsync()
        {
            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
            await MarkOldPageAsync();
            await page.ClickAsync("#btnClear");
            await ExpectNewPageAsync();
        }

        /// <summary>条件クリアのボタンの確かめ（1 つ・アクセシブル名・見える・活性。layout なら領域の配置とメインボタンに含まれないことも）</summary>
        private async Task ExpectClearButtonAsync(bool layout)
        {
            await Expect(Loc("#btnClear")).ToHaveCountAsync(1);
            await Expect(Loc("#btnClear")).ToHaveAccessibleNameAsync("条件クリア");
            await Expect(Loc("#btnClear")).ToBeVisibleAsync();
            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
            if (!layout) return;
            await Expect(Loc("#searchArea #btnClear")).ToHaveCountAsync(1);
            foreach (string id in new[] { "#CustomerID", "#EmployeeID", "#OrderDateFrom", "#OrderDateTo", "#ShippedStatus" })
                await Expect(Loc("#searchArea " + id)).ToHaveCountAsync(1);
            await Expect(Loc("#searchArea #orderList")).ToHaveCountAsync(0);
            await Expect(Loc("#searchArea #pageInfo")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons #btnClear")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons [id^='btnMain']")).ToHaveCountAsync(5);
        }

        [Test, Basis("SC-ORD-01-B02"), Basis("EV-ORD-103"), Basis("規約：画面共通（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う）"),
            Basis("DEC-CMN-10"), Basis("EV-ORD-101")]
        public async Task クリア_ボタンの配置と表示名と活性()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客（読むだけ）

            await OpenAsync();
            await ExpectClearButtonAsync(true);

            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
            await ExpectClearButtonAsync(false);

            await FillAsync("#OrderDateFrom", "2198-03-11");
            await FillAsync("#OrderDateTo", "2198-03-10");
            await SearchAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation), InfoRow(MsgNone));
            await ExpectClearButtonAsync(false);
        }

        [Test, Basis("EV-ORD-103"), Basis("SC-ORD-01-I01"), Basis("SC-ORD-01-I02"), Basis("SC-ORD-01-I03"), Basis("SC-ORD-01-I04"), Basis("SC-ORD-01-I05"),
            Basis("EV-ORD-102"), Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-I07"), Basis("SC-ORD-01-I08"), Basis("EV-ORD-104"), Basis("DEC-ORD-04")]
        public async Task クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる()
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('L'), TestData.NewFirstName('F'));
            data.NewOrdersSequence(k, 45, Start2198, employeeId: e);

            await OpenAsync();
            Baseline b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#EmployeeID", e.ToString());
            await FillAsync("#OrderDateFrom", "2198-01-02");
            await FillAsync("#OrderDateTo", "2198-02-05");
            await SelectAsync("#ShippedStatus", "未出荷");
            await SearchAsync();
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 35 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");

            await ClearAsync();

            await ExpectInitialInputsAsync();
            await ExpectBaselineAsync(b);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);

            await ClickAsync("#btnPageNext");

            string m = Regex.Match(b.PageInfo, @"^1 / (\d+) ページ$").Groups[1].Value;
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / " + m + " ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync(b.Total);
        }

        [Test, Basis("EV-ORD-103"), Basis("EV-ORD-102"), Basis("SC-ORD-01-I06")]
        public async Task クリア_並べ替えとページが既定に戻りその後の検索も既定の並び()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 21, Start2198);

            await OpenAsync();
            Baseline b = await BaselineAsync();
            await SortAsync("OrderID");
            await Expect(Cell(0, 0)).Not.ToHaveTextAsync(b.Ids[0]);
            await ClickAsync("#btnPageNext");
            string m = Regex.Match(b.PageInfo, @"^1 / (\d+) ページ$").Groups[1].Value;
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / " + m + " ページ");

            await ClearAsync();
            await ExpectBaselineAsync(b);

            // 検索（条件は無いまま）。応答の画面に替わるまで待つ（クリアの後の画面が既に b と同じなので、古い画面で通らないように）
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await MarkOldPageAsync();
            await page.ClickAsync("#btnMain1");
            await ExpectNewPageAsync();
            await ExpectBaselineAsync(b);
        }

        [TestCase("0件")]
        [TestCase("関連チェック")]
        [TestCase("項目の違反")]
        [TestCase("5桁の年")]
        [Basis("EV-ORD-103"), Basis("SC-ORD-01-B02"), Basis("EV-ORD-101"), Basis("DEC-CMN-12"), Basis("DEC-CMN-16"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"),
            Basis("DEC-ORD-03"), Basis("DEC-ORD-09"), Basis("VAL-DATE"), Basis("規約：画面共通（日付の入力項目：入力を捨てる送信は止めない）")]
        public async Task クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る(string kind)
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            string l = data.NewCustomer('L');
            data.NewOrdersSequence(l, 1, Start2198);

            await OpenAsync();
            Baseline b = await BaselineAsync();

            if (kind == "0件")
            {
                await SelectAsync("#CustomerID", k);
                await SearchAsync();
                await ExpectRowsAsync(Loc("#messageArea"), InfoRow(MsgNone));
                await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            }
            else if (kind == "関連チェック")
            {
                await FillAsync("#OrderDateFrom", "2198-03-11");
                await FillAsync("#OrderDateTo", "2198-03-10");
                await SearchAsync();
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgRelation));
            }
            else
            {
                if (kind == "項目の違反") await DateInput.TypePartialAsync(page, "#OrderDateFrom");
                else await FillFiveDigitYearAsync();
                await SearchAsync();
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(MsgFormat);
            }

            await ClearAsync();

            if (kind == "0件")
            {
                await ExpectBaselineAsync(b);
                await ExpectInitialInputsAsync();
            }
            else if (kind == "関連チェック")
            {
                await ExpectInitialInputsAsync();
                await ExpectBaselineAsync(b);
            }
            else
            {
                await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
                await ExpectInitialInputsAsync();
                await ExpectBaselineAsync(b);
                if (kind == "項目の違反")
                    Assert.That(await DateInput.IsBadInputAsync(page, "#OrderDateFrom"), Is.False, "クリアの応答の画面で入力途中のままになっている");
            }
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-103")]
        public async Task 送信_条件クリアの送信中の2回目の送信は止める()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);

            await OpenAsync();
            Baseline b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(2);
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
            await MarkOldPageAsync();
            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnClear", posts);

            await ExpectNewPageAsync(10000);
            await ExpectBaselineAsync(b, 10000);
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
        }

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-103")]
        public async Task 送信_条件クリアの送信で処理中ダイアログが出る()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 2, Start2198);

            await OpenAsync();
            Baseline b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await Expect(Rows).ToHaveCountAsync(2);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#btnClear")).ToBeEnabledAsync();
            await MarkOldPageAsync();
            await page.ClickAsync("#btnClear", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await ExpectNewPageAsync(10000);
            await ExpectBaselineAsync(b, 10000);
        }
    }
}
