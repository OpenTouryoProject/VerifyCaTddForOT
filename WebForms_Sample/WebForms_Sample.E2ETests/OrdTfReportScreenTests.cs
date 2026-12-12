//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfReportScreenTests
//* クラス日本語名  ：受注帳票プレビューと、帳票を挟んだ画面遷移の画面のテスト（E2E）
//*
//* 作成日時        ：2026/12/07
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/07  実装役            新規作成（OrdTfReportCase13 ケース 3。RC-1〜RC-11・14〜25）
//*  2026/12/09  実装役            コメントの仕様の版を消した（OrdTfTidy。TESTING.md 37 行）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static WebForms_Sample.E2ETests.MessageRows;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 受注帳票プレビュー（SC-ORD-05）と、帳票を挟んだ詳細・一覧との行き来の画面のテスト（WebForms_Sample ＝ net48 ASP.NET Web Forms）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfReportCase13-webforms-tests.md の 3 章。
    /// 詳細からの遷移（RC-12・RC-13）は OrdTfDetailScreenTests に置く。
    /// B層で確かめること（金額の丸め・支払期限の月末・読むだけで更新しないこと）は繰り返さない。
    /// </summary>
    public class OrdTfReportScreenTests
    {
        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";
        private const string MsgShippedEdit = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

        private static readonly Regex Empty = new Regex(@"^\s*$");

        /// <summary>宛先の連結：出荷先の 6 項目がこの順に含まれる（区切り・前後の文字列は期待にしない。DEC-ORD-65）</summary>
        private static readonly Regex ShipToPattern =
            new Regex(@"ShipTo Co([\s\S]*)4-5-6 Ginza([\s\S]*)Chuo([\s\S]*)Tokyo([\s\S]*)104-0061([\s\S]*)Japan");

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
            // 押した後の画面の移り（ポストバック → ログイン → menu.aspx へのリダイレクト）は、操作の待ち（5 秒）でなくナビゲーションの待ち（60 秒）で待つ（LoginWait.cs）
            await LoginWait.ClickAndWaitForMenuAsync(page, "[id$='btnButton1']");
        }

        [TearDown]
        public async Task TearDownAsync()
        {
            if (context != null) await context.CloseAsync();   // ブラウザを閉じてからデータを消す
            context = null; page = null;
            if (data != null) { TestData d = data; data = null; d.CleanUp(); }
        }

        // ================================================================ 操作の部品
        // 要素が無いときに、操作が待ち続けて TimeoutException になるのではなく、Expect で落ちるように、操作の前に Expect で待つ。

        private ILocator Loc(string selector) { return page.Locator(selector); }

        private ILocator Rows { get { return page.Locator("#orderList tbody tr"); } }

        private ILocator Cell(int row, int col) { return Rows.Nth(row).Locator("td").Nth(col); }

        private ILocator LineRows { get { return page.Locator("#reportLines tbody tr"); } }

        private ILocator LineCell(int row, int col) { return LineRows.Nth(row).Locator("td").Nth(col); }

        private async Task SelectAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.SelectOptionAsync(selector, value);
        }

        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.ClickAsync(selector);
        }

        private async Task OpenListAsync() { await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx"); }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/Aspx/OrdTf/OrdTfDetail.aspx?id=" + orderId); }

        private async Task OpenReportAsync(int orderId, string type) { await page.GotoAsync("/Aspx/OrdTf/OrdTfReport.aspx?id=" + orderId + "&type=" + type); }

        /// <summary>画面の移動が済んだ後の画面で確かめる（初回のコンパイルを待つため、待ちは長い）</summary>
        private static readonly LocatorAssertionsToBeVisibleOptions Long = new LocatorAssertionsToBeVisibleOptions { Timeout = 60000 };

        private static readonly PageAssertionsToHaveURLOptions LongUrl = new PageAssertionsToHaveURLOptions { Timeout = 60000 };

        private static readonly Regex ReportUrl = new Regex(@"/Aspx/OrdTf/OrdTfReport\.aspx\?", RegexOptions.IgnoreCase);

        private static readonly Regex DetailUrl = new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?", RegexOptions.IgnoreCase);

        /// <summary>
        /// 帳票の要求の確かめ（テスト仕様 3.7「帳票の要求」）：記録した要求に、GET・パス /Aspx/OrdTf/OrdTfReport.aspx（大文字小文字は区別しない）・
        /// クエリ id = 受注 ID・type = 種別 のものがあること（詳細で読み直して一覧へ戻す作りでは出ない）
        /// </summary>
        private static void AssertReportRequest(List<KeyValuePair<string, string>> recorded, int orderId, string type)
        {
            List<KeyValuePair<string, string>> requests = EventRecord.Snapshot(recorded);   // 読む前に写す（足す側はイベントのスレッド）
            bool found = false;
            foreach (KeyValuePair<string, string> r in requests)
            {
                if (r.Key != "GET") continue;
                Uri u = new Uri(r.Value);
                if (!string.Equals(u.AbsolutePath, "/Aspx/OrdTf/OrdTfReport.aspx", StringComparison.OrdinalIgnoreCase)) continue;
                if (!Regex.IsMatch(u.Query, @"(^|[?&])id=" + orderId + @"($|&)")) continue;
                if (!Regex.IsMatch(u.Query, @"(^|[?&])type=" + type + @"($|&)")) continue;
                found = true;
            }
            Assert.That(found, Is.True, "帳票の URL（OrdTfReport.aspx?id=" + orderId + "&type=" + type + "）への GET が出ていない。記録：[" +
                string.Join(" | ", requests.ConvertAll(x => x.Key + " " + x.Value)) + "]");
        }

        /// <summary>要求の記録を始める（ネットワークが落ち着いてから）</summary>
        private async Task<List<KeyValuePair<string, string>>> StartRecordingAsync()
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            List<KeyValuePair<string, string>> recorded = new List<KeyValuePair<string, string>>();
            page.Request += (_, req) => EventRecord.Add(recorded, new KeyValuePair<string, string>(req.Method, req.Url));   // イベントのスレッドから足す（読む側は Snapshot で写してから数える）
            return recorded;
        }

        /// <summary>
        /// ポストバックを起こす操作（#btnEdit）。押す前に文書に印を付け、POST の応答の後、印が消える（新しい文書に替わる）のを待つ
        /// （詳細の既存のケースと同じ形）
        /// </summary>
        private async Task ClickEditAsync()
        {
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
            await page.EvaluateAsync("() => { window.__pbOld = true; }");
            try
            {
                await page.RunAndWaitForResponseAsync(() => page.ClickAsync("#btnEdit"), r => r.Request.Method == "POST",
                    new PageRunAndWaitForResponseOptions { Timeout = 15000 });
            }
            catch (TimeoutException)
            {
                Assert.Fail("#btnEdit を押してもポストバックしない（POST の応答が無い。EV-ORD-202）");
            }
            await page.WaitForFunctionAsync("() => !window.__pbOld", null, new PageWaitForFunctionOptions { Timeout = 60000 });
        }

        /// <summary>文書の順で first が second より前にあること（second が first の子孫のときは、CONTAINED_BY と FOLLOWING が両方立つので、包含の関係が無いことも求める）</summary>
        private async Task ExpectBeforeAsync(string first, string second)
        {
            await Expect(Loc(first)).ToHaveCountAsync(1);
            await Expect(Loc(second)).ToHaveCountAsync(1);
            bool ok = await page.EvaluateAsync<bool>(
                "([a, b]) => { const p = document.querySelector(a).compareDocumentPosition(document.querySelector(b)); " +
                "return !!(p & Node.DOCUMENT_POSITION_FOLLOWING) && !(p & (Node.DOCUMENT_POSITION_CONTAINS | Node.DOCUMENT_POSITION_CONTAINED_BY)); }",
                new[] { first, second });
            Assert.That(ok, Is.True, first + " が " + second + " より前にない（文書の順）");
        }

        /// <summary>顧客を選んで検索する</summary>
        private async Task OpenAndSearchAsync(string customerId)
        {
            await OpenListAsync();
            await SelectAsync("#CustomerID", customerId);
            await ClickAsync("#btnMain1");
        }

        /// <summary>一覧の行の受注 ID（1 列目のセルの &lt;a&gt;）を選ぶ</summary>
        private async Task ClickOrderIdAsync(int row)
        {
            ILocator link = Cell(row, 0).Locator("a");
            await Expect(link).ToBeVisibleAsync();
            await link.ClickAsync();
            // 見えない送信元のポストバックの後の Redirect。アドレスが詳細になるのを待つ
            await Expect(page).ToHaveURLAsync(DetailUrl, LongUrl);
        }

        private async Task ExpectListAsync(IList<int> ids)
        {
            await Expect(Rows).ToHaveCountAsync(ids.Count);
            for (int i = 0; i < ids.Count; i++)
                await Expect(Cell(i, 0)).ToHaveTextAsync(ids[i].ToString());
        }

        private async Task ExpectPageAsync(string pageInfo, string totalCount)
        {
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(pageInfo);
            await Expect(Loc("#totalCount")).ToHaveTextAsync(totalCount);
        }

        /// <summary>i 番目（1 から）の受注 = ids[i - 1]。新しい順（i の降順）で topI から bottomI まで</summary>
        private static List<int> Range(List<int> ids, int topI, int bottomI)
        {
            List<int> r = new List<int>();
            for (int i = topI; i >= bottomI; i--) r.Add(ids[i - 1]);
            return r;
        }

        /// <summary>既定の一覧（保持した一覧状態を使わない）が表示されていること</summary>
        private async Task ExpectDefaultListAsync()
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
        }

        /// <summary>帳票から戻った詳細が表示されたこと（詳細と帳票で #btnBack の id が同じなので、詳細に替わったことを待つ）</summary>
        private async Task ExpectDetailShownAsync(int orderId)
        {
            await Expect(page).ToHaveURLAsync(DetailUrl, LongUrl);
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(orderId.ToString());
            await Expect(Loc("#btnBack")).ToHaveAccessibleNameAsync("一覧へ戻る");
        }

        private static string TodayText() { return DateTime.Today.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture); }

        /// <summary>翌月末（今日の月の翌月の末日）</summary>
        private static string DueText()
        {
            DateTime t = DateTime.Today;
            return new DateTime(t.Year, t.Month, 1).AddMonths(2).AddDays(-1).ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        }

        /// <summary>データ R（テスト仕様 3 章の冒頭）：受注 1 件と明細 3 行</summary>
        private sealed class DataR
        {
            public int OrderId;
            public string Last, First;
            public int ShipperId;
            public int ProductA, ProductM, ProductX;
        }

        private DataR NewDataR()
        {
            DataR r = new DataR();
            string k = data.NewCustomer('K', address: "CustStreet", city: "CustCity", country: "CustLand");
            r.Last = TestData.NewLastName('L');
            r.First = TestData.NewFirstName('F');
            int e = data.NewEmployee(r.Last, r.First);
            r.ShipperId = data.NewShipper();
            r.ProductA = data.NewProduct(mark: 'A');
            r.ProductM = data.NewProduct(mark: 'M');
            r.ProductX = data.NewProduct(mark: 'X');
            r.OrderId = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5, 15, 30, 0),
                requiredDate: new DateTime(2198, 4, 1), shippedDate: new DateTime(2198, 3, 10, 9, 45, 0), shipVia: r.ShipperId, freight: 34.50m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(r.OrderId, r.ProductM, 50.00m, 2, 0.25f);   // M・X・A の順に登録する
            data.NewDetail(r.OrderId, r.ProductX, 20.00m, 3, 0.05f);
            data.NewDetail(r.OrderId, r.ProductA, 100.00m, 12, 0.15f);
            return r;
        }

        /// <summary>データ R の明細（A・M・X の順）と小計・送料・合計を確かめる</summary>
        private async Task ExpectLinesAsync(DataR r)
        {
            await Expect(Loc("#reportLines thead th")).ToHaveTextAsync(new[]
            {
                "商品名", "単価", "割引率", "価格", "数量", "明細金額",
            });
            await Expect(LineRows).ToHaveCountAsync(3);
            await Expect(LineRows.Nth(0).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[r.ProductA], "100.00", "15%", "85.00", "12", "1,020.00" });
            await Expect(LineRows.Nth(1).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[r.ProductM], "50.00", "25%", "37.50", "2", "75.00" });
            await Expect(LineRows.Nth(2).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[r.ProductX], "20.00", "5%", "19.00", "3", "57.00" });
            await Expect(Loc("#subtotal")).ToHaveTextAsync("1,152.00");
            await Expect(Loc("#freight")).ToHaveTextAsync("34.50");
            await Expect(Loc("#total")).ToHaveTextAsync("1,186.50");
        }

        // ================================================================ 受注帳票プレビューの表示（EV-ORD-501）

        [Test, Basis("EV-ORD-501"), Basis("SC-ORD-05-I01"), Basis("SC-ORD-05-I02"), Basis("SC-ORD-05-I03"), Basis("SC-ORD-05-I04"),
            Basis("SC-ORD-05-I05"), Basis("SC-ORD-05-I06"), Basis("SC-ORD-05-I07"), Basis("SC-ORD-05-I08"), Basis("SC-ORD-05-I09"),
            Basis("SC-ORD-05-I10"), Basis("SC-ORD-05-I11"), Basis("SC-ORD-05-I12"), Basis("SC-ORD-05-I13"), Basis("EMP-T1"),
            Basis("DEC-ORD-65"), Basis("DEC-ORD-68"), Basis("DEC-ORD-97"), Basis("共通仕様 3 節（金額の算出式）"), Basis("共通仕様 4 節（日付・空値の表示）")]
        public async Task 帳票_納品書の表示()
        {
            DataR r = NewDataR();

            await OpenReportAsync(r.OrderId, "delivery");

            await Expect(Loc("#reportTypeLabel")).ToBeVisibleAsync();
            await Expect(Loc("#reportTypeLabel")).ToHaveTextAsync("帳票種別＊");
            await Expect(Loc("#reportType")).ToHaveValueAsync("delivery");
            await Expect(Loc("#reportType option:checked")).ToHaveTextAsync("納品書");
            await Expect(Loc("#reportType option")).ToHaveTextAsync(new[] { "納品書", "請求書" });
            await Expect(Loc("#reportType option").Nth(0)).ToHaveAttributeAsync("value", "delivery");
            await Expect(Loc("#reportType option").Nth(1)).ToHaveAttributeAsync("value", "invoice");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#issueDate")).ToHaveTextAsync(TodayText());
            await Expect(Loc("#orderId")).ToHaveTextAsync(r.OrderId.ToString());
            await Expect(Loc("#shipTo")).ToHaveTextAsync(ShipToPattern);
            await Expect(Loc("#shipTo")).Not.ToContainTextAsync("CustStreet");
            await Expect(Loc("#shipTo")).Not.ToContainTextAsync("CustCity");
            await Expect(Loc("#shipTo")).Not.ToContainTextAsync("CustLand");
            await Expect(Loc("#orderDate")).ToHaveTextAsync("2198/03/05");
            await Expect(Loc("#rowShippedDate")).ToBeVisibleAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/03/10");
            await Expect(Loc("#rowShipper")).ToBeVisibleAsync();
            await Expect(Loc("#shipperName")).ToHaveTextAsync(data.ShipperNames[r.ShipperId]);
            await Expect(Loc("#rowDueDate")).ToBeHiddenAsync();
            await Expect(Loc("#employeeName")).ToHaveTextAsync(r.Last + " " + r.First);
            await ExpectLinesAsync(r);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-501"), Basis("SC-ORD-05-I01"), Basis("SC-ORD-05-I02"), Basis("SC-ORD-05-I03"), Basis("SC-ORD-05-I14"),
            Basis("DEC-ORD-65"), Basis("DEC-ORD-68"), Basis("DEC-ORD-97")]
        public async Task 帳票_請求書の表示()
        {
            DataR r = NewDataR();

            await OpenReportAsync(r.OrderId, "invoice");

            await Expect(Loc("#reportTypeLabel")).ToBeVisibleAsync();
            await Expect(Loc("#reportTypeLabel")).ToHaveTextAsync("帳票種別＊");
            await Expect(Loc("#reportType")).ToHaveValueAsync("invoice");
            await Expect(Loc("#reportType option:checked")).ToHaveTextAsync("請求書");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("請求書");
            await Expect(Loc("#issueDate")).ToHaveTextAsync(TodayText());
            await Expect(Loc("#rowDueDate")).ToBeVisibleAsync();
            await Expect(Loc("#dueDate")).ToHaveTextAsync(DueText());
            await Expect(Loc("#rowShippedDate")).ToBeHiddenAsync();
            await Expect(Loc("#rowShipper")).ToBeHiddenAsync();
            // 納品書のときと同じ値
            await Expect(Loc("#orderId")).ToHaveTextAsync(r.OrderId.ToString());
            await Expect(Loc("#shipTo")).ToHaveTextAsync(ShipToPattern);
            await Expect(Loc("#orderDate")).ToHaveTextAsync("2198/03/05");
            await Expect(Loc("#employeeName")).ToHaveTextAsync(r.Last + " " + r.First);
            await ExpectLinesAsync(r);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-501"), Basis("共通仕様 4 節（空値の表示）"), Basis("DEC-CMN-02"), Basis("DEC-CMN-03"), Basis("ORD-T1")]
        public async Task 帳票_NULLは空欄で金額は0()
        {
            int o = data.NewOrder(freight: null);   // CustomerID・EmployeeID・日付・ShipVia・Ship*・送料がすべて NULL、明細なし

            await OpenReportAsync(o, "delivery");

            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#orderDate")).ToHaveTextAsync(Empty);
            await Expect(Loc("#employeeName")).ToHaveTextAsync(Empty);
            await Expect(Loc("#freight")).ToHaveTextAsync(Empty);
            // 納品書は出荷日・配送業者の項目を表示し、値が空
            await Expect(Loc("#rowShippedDate")).ToBeVisibleAsync();
            await Expect(Loc("#rowShipper")).ToBeVisibleAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipperName")).ToHaveTextAsync(Empty);
            await Expect(LineRows).ToHaveCountAsync(0);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("0.00");
            await Expect(Loc("#total")).ToHaveTextAsync("0.00");
        }

        [TestCase("delivery")]
        [TestCase("invoice")]
        [Basis("EV-ORD-501"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-4"), Basis("DEC-ORD-70"), Basis("DEC-ORD-20"), Basis("EV-ORD-101"),
            Basis("規約：同時に当たるメッセージ")]
        public async Task 帳票_存在しない受注は一覧へ戻りエラーを表示する(string type)
        {
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 5));
            TestData.DeleteOrder(o);   // 存在しない受注 ID
            data.NewOrder(orderDate: new DateTime(2198, 12, 31));   // 残す受注（既定の一覧に必ず出る＝0 件の知らせは出ない）

            await OpenReportAsync(o, type);   // このブラウザでは一覧を開いていない

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#reportTitle")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await ExpectDefaultListAsync();
        }

        [TestCase("#btnDelivery", "delivery")]
        [TestCase("#btnInvoice", "invoice")]
        [Basis("EV-ORD-204"), Basis("EV-ORD-501"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-2"), Basis("画面遷移 F-4"), Basis("DEC-ORD-70"),
            Basis("DEC-ORD-19"), Basis("規約：同時に当たるメッセージ")]
        public async Task 帳票_存在しない受注で保持された一覧状態で一覧へ戻る(string button, string type)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ExpectListAsync(Range(ids, 5, 1));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            TestData.DeleteOrder(ids[4]);
            await Expect(Loc(button)).ToBeEnabledAsync();
            List<KeyValuePair<string, string>> requests = await StartRecordingAsync();
            await page.ClickAsync(button);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            AssertReportRequest(requests, ids[4], type);   // 帳票へ移った（詳細で読み直して一覧へ戻したのではない。EV-ORD-204）
            await Expect(Loc("#reportTitle")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            // 保持された一覧状態で戻る（DEC-ORD-70）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("SC-ORD-05-I10"), Basis("DEC-ORD-68"), Basis("DEC-ORD-69")]
        public async Task 帳票_割引率と価格の表示()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int px = data.NewProduct(mark: 'X');
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, pa, 0.50m, 3, 0.15f);
            data.NewDetail(o, pm, 100.00m, 1, 0.125f);
            data.NewDetail(o, px, 20.00m, 1, 0f);

            await OpenReportAsync(o, "delivery");

            await Expect(LineRows).ToHaveCountAsync(3);
            // 価格 0.425 は小数第 3 位で四捨五入して 0.43（切り捨て・偶数丸めなら 0.42）
            await Expect(LineCell(0, 2)).ToHaveTextAsync("15%");
            await Expect(LineCell(0, 3)).ToHaveTextAsync("0.43");
            await Expect(LineCell(0, 5)).ToHaveTextAsync("1.28");
            await Expect(LineCell(1, 2)).ToHaveTextAsync("12.5%");
            await Expect(LineCell(1, 3)).ToHaveTextAsync("87.50");
            await Expect(LineCell(2, 2)).ToHaveTextAsync("0%");
            await Expect(LineCell(2, 3)).ToHaveTextAsync("20.00");
        }

        [Test, Basis("SC-ORD-05-I10"), Basis("DEC-ORD-67")]
        public async Task 帳票_廃番商品の商品名()
        {
            int p = data.NewProduct(mark: 'P');
            int q = data.NewProduct(mark: 'Q', discontinued: true);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 10.00m, 1, 0f);

            await OpenReportAsync(o, "delivery");

            await Expect(LineRows).ToHaveCountAsync(2);
            await Expect(LineCell(0, 0)).ToHaveTextAsync(data.ProductNames[p]);
            await Expect(LineCell(1, 0)).ToHaveTextAsync(data.ProductNames[q]);   // 完全一致＝「（廃番）」を付記しない
        }

        [Test, Basis("SC-ORD-05-I05"), Basis("EV-ORD-501"), Basis("DEC-ORD-65")]
        public async Task 帳票_宛先は空の要素を詰めて連結する()
        {
            int o0 = data.NewOrder(orderDate: new DateTime(2198, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: null, shipPostalCode: null, shipCountry: "Jp");
            int o1 = data.NewOrder(orderDate: new DateTime(2198, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: null, shipPostalCode: "", shipCountry: "Jp");
            int o2 = data.NewOrder(orderDate: new DateTime(2198, 3, 5), shipName: "S1", shipAddress: "A1", shipCity: "C1",
                shipRegion: "R1", shipPostalCode: "P1", shipCountry: "Jp");   // 空の要素だけが違う全要素ありの基準
            int o3 = data.NewOrder(orderDate: new DateTime(2198, 3, 5));   // Ship* がすべて NULL

            await OpenReportAsync(o0, "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#shipTo")).ToContainTextAsync("Jp");   // 表示を待つ
            string t0 = await Loc("#shipTo").TextContentAsync();   // 空白が畳まれない DOM の文字
            await OpenReportAsync(o1, "delivery");
            await Expect(Loc("#shipTo")).ToContainTextAsync("Jp");
            string t1 = await Loc("#shipTo").TextContentAsync();
            await OpenReportAsync(o2, "delivery");
            await Expect(Loc("#shipTo")).ToContainTextAsync("Jp");
            string t2 = await Loc("#shipTo").TextContentAsync();

            // 区切り文字は期待にしない（DEC-ORD-65）。要素が順に含まれ、空の要素の分の区切りが残らない（区切りの長さの最大が、全要素ありの o2 以下）
            int g0 = AddressGap.MaxGap(t0, "S1", "A1", "C1", "Jp");
            int g1 = AddressGap.MaxGap(t1, "S1", "A1", "C1", "Jp");
            int g2 = AddressGap.MaxGap(t2, "S1", "A1", "C1", "R1", "P1", "Jp");
            Assert.That(g0, Is.LessThanOrEqualTo(g2), "空の要素の分の区切りが残っている（NULL）：o0=[" + t0 + "] o2=[" + t2 + "]");
            Assert.That(g1, Is.LessThanOrEqualTo(g2), "空の要素の分の区切りが残っている（空文字）：o1=[" + t1 + "] o2=[" + t2 + "]");

            await OpenReportAsync(o3, "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#shipTo")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-501"), Basis("DEC-ORD-66"), Basis("DEC-ORD-74"), Basis("DEC-ORD-75"), Basis("規約：同時に当たるメッセージ")]
        public async Task 帳票_商品マスタに無い明細は商品IDだけを出し注記も警告も出さない()
        {
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A');
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), freight: 5.00m);
            data.NewDetail(o, pa, 10.00m, 2, 0f);   // A・Zb・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 3, 0f);
            data.NewDetail(o, za, 100.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            await OpenReportAsync(o, "delivery");

            await Expect(LineRows).ToHaveCountAsync(3);
            await Expect(LineCell(0, 0)).ToHaveTextAsync(data.ProductNames[pa]);
            await Expect(LineCell(1, 0)).ToHaveTextAsync(za.ToString());   // 商品 ID だけ（注記を付けない）
            await Expect(LineCell(2, 0)).ToHaveTextAsync(zb.ToString());
            await Expect(Loc("#reportLines")).Not.ToContainTextAsync("商品マスタに無い");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("180.00");
            await Expect(Loc("#total")).ToHaveTextAsync("185.00");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);   // 警告を出さない
        }

        [Test, Basis("対象の仕様 OrdTfReportCase13「画面の出力」（仕様の ID は無い。OrdTfEditCase13 の決定 2 と同じ読み）"),
            Basis("QUALITY.md 4 節（Web のセキュリティ）")]
        public async Task 帳票_DBの文字列はエンコードして出す()
        {
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            string shipperName = "<i>Sh</i>&amp;" + suffix;
            string productName = "<u>P</u>&amp;" + suffix;
            string last = "<b>E</b>&amp;", first = "<i>F</i>";   // nvarchar(20)・(10) に収まる
            int s = data.NewShipper(name: shipperName);
            int e = data.NewEmployee(last, first);
            int p = data.NewProduct(name: productName);
            int o = data.NewOrder(employeeId: e, orderDate: new DateTime(2198, 3, 5), shipVia: s, freight: 5.00m,
                shipName: "<s>x</s>&amp;", shipAddress: "<em>a</em>", shipCity: "c", shipRegion: "r", shipPostalCode: "p", shipCountry: "j");
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenReportAsync(o, "delivery");

            await Expect(Loc("#shipTo")).ToContainTextAsync("<s>x</s>&amp;");   // 文字のまま（&amp; が & にならない＝1 回だけエンコード）
            await Expect(Loc("#shipTo")).ToContainTextAsync("<em>a</em>");
            await Expect(Loc("#shipTo s")).ToHaveCountAsync(0);
            await Expect(Loc("#shipTo em")).ToHaveCountAsync(0);
            await Expect(Loc("#shipperName")).ToHaveTextAsync(shipperName);
            await Expect(Loc("#shipperName i")).ToHaveCountAsync(0);
            await Expect(Loc("#employeeName")).ToHaveTextAsync(last + " " + first);
            await Expect(Loc("#employeeName b")).ToHaveCountAsync(0);
            await Expect(Loc("#employeeName i")).ToHaveCountAsync(0);
            await Expect(LineCell(0, 0)).ToHaveTextAsync(productName);
            await Expect(Loc("#reportLines u")).ToHaveCountAsync(0);
        }

        // ================================================================ 帳票種別の切替（EV-ORD-502）

        [Test, Basis("EV-ORD-502"), Basis("SC-ORD-05-I01"), Basis("SC-ORD-05-I02"), Basis("SC-ORD-05-I07"), Basis("SC-ORD-05-I08"),
            Basis("SC-ORD-05-I14")]
        public async Task 帳票_種別を切り替えるとDBを読み直さずに表示が変わる()
        {
            DataR r = NewDataR();
            await OpenReportAsync(r.OrderId, "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#freight")).ToHaveTextAsync("34.50");
            TestData.BumpOrder(r.OrderId, 99.00m);   // 他の利用者の更新。読み直せば送料が 99.00 になる
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // 請求書へ（クライアントだけの作りでもポストバックの作りでも通る。サーバへの要求の数は期待にしない）
            await SelectAsync("#reportType", "invoice");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("請求書");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Expect(Loc("#rowDueDate")).ToBeVisibleAsync();
            await Expect(Loc("#dueDate")).ToHaveTextAsync(DueText());
            await Expect(Loc("#rowShippedDate")).ToBeHiddenAsync();
            await Expect(Loc("#rowShipper")).ToBeHiddenAsync();
            await Expect(Loc("#freight")).ToHaveTextAsync("34.50");   // 99.00 でない＝DB を読み直していない
            await Expect(Loc("#reportType")).ToHaveValueAsync("invoice");
            Assert.That(new Uri(page.Url).AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfReport.aspx").IgnoreCase);

            // 納品書へ戻す
            await SelectAsync("#reportType", "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Expect(Loc("#rowShippedDate")).ToBeVisibleAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/03/10");
            await Expect(Loc("#rowShipper")).ToBeVisibleAsync();
            await Expect(Loc("#shipperName")).ToHaveTextAsync(data.ShipperNames[r.ShipperId]);
            await Expect(Loc("#rowDueDate")).ToBeHiddenAsync();
            await Expect(Loc("#freight")).ToHaveTextAsync("34.50");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 印刷（EV-ORD-503）

        [Test, Basis("EV-ORD-503"), Basis("SC-ORD-05-B01")]
        public async Task 印刷_ボタンはブラウザの印刷機能を呼ぶ()
        {
            DataR r = NewDataR();
            // ページが読み込まれる前に window.print を、呼び出し回数を数える関数に差し替える
            await page.AddInitScriptAsync("window.__printCount = 0; window.print = function () { window.__printCount++; };");
            await OpenReportAsync(r.OrderId, "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await Expect(Loc("#btnPrint")).ToHaveAccessibleNameAsync("印刷");
            await Expect(Loc("#btnPrint")).ToBeVisibleAsync();
            await Expect(Loc("#btnPrint")).ToBeEnabledAsync();
            await ExpectBeforeAsync("#btnPrint", "#reportLines");   // 画面上部（SC-ORD-05-B01）
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            List<string> recorded = new List<string>();
            page.Request += (_, req) => EventRecord.Add(recorded, req.Method + " " + req.Url);   // イベントのスレッドから足す（読む側は Snapshot で写してから数える）
            await page.ClickAsync("#btnPrint");

            await page.WaitForFunctionAsync("() => window.__printCount >= 1");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.That(await page.EvaluateAsync<int>("() => window.__printCount"), Is.EqualTo(1), "window.print が 1 回呼ばれた");
            List<string> requests = EventRecord.Snapshot(recorded);
            Assert.That(requests, Is.Empty, "サーバへの要求が 0 件");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
        }

        [TestCase("delivery")]
        [TestCase("invoice")]
        [Basis("EV-ORD-503"), Basis("SC-ORD-05-I01"), Basis("SC-ORD-05-B01"), Basis("SC-ORD-05-B02"), Basis("DEC-ORD-97"), Basis("共通のヘッダ・メニュー")]
        public async Task 印刷_印刷メディアでは操作用の要素を除く(string type)
        {
            DataR r = NewDataR();
            await OpenReportAsync(r.OrderId, type);
            await Expect(Loc("#reportTitle")).ToBeVisibleAsync();
            string[] operations = { "#reportType", "#reportTypeLabel", "#btnPrint", "#btnBack", ".page-header", ".nav-side-menu" };
            string[] body = { "#reportTitle", "#orderId", "#reportLines", "#total" };

            // （1）画面のメディア：すべて見える
            foreach (string s in operations) await Expect(Loc(s)).ToBeVisibleAsync();

            // （2）印刷メディア：操作用の要素が除かれ、帳票の本体は残る
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });
            foreach (string s in operations) await Expect(Loc(s)).ToBeHiddenAsync();
            foreach (string s in body) await Expect(Loc(s)).ToBeVisibleAsync();

            // （3）画面のメディアに戻せば再び見える（除くのは印刷のときだけ）
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Screen });
            foreach (string s in operations) await Expect(Loc(s)).ToBeVisibleAsync();
        }

        [Test, Basis("EV-ORD-503"), Basis("DEC-ORD-64")]
        public async Task 印刷_フッタのボタンも除く()
        {
            DataR r = NewDataR();
            await OpenReportAsync(r.OrderId, "delivery");
            await Expect(Loc("#reportTitle")).ToBeVisibleAsync();
            await Expect(Loc("#footer-buttons")).ToBeVisibleAsync();

            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });

            await Expect(Loc("#footer-buttons")).ToBeHiddenAsync();
        }

        /// <summary>印刷メディアに切り替えて、種別による表示（と操作用の要素が除かれること）を確かめ、画面のメディアに戻す</summary>
        private async Task ExpectPrintAsync(bool invoice)
        {
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });
            await Expect(Loc("#reportTitle")).ToHaveTextAsync(invoice ? "請求書" : "納品書");
            if (invoice)
            {
                await Expect(Loc("#rowDueDate")).ToBeVisibleAsync();
                await Expect(Loc("#dueDate")).ToHaveTextAsync(DueText());
                await Expect(Loc("#rowShippedDate")).ToBeHiddenAsync();
                await Expect(Loc("#rowShipper")).ToBeHiddenAsync();
            }
            else
            {
                await Expect(Loc("#rowShippedDate")).ToBeVisibleAsync();
                await Expect(Loc("#rowShipper")).ToBeVisibleAsync();
                await Expect(Loc("#rowDueDate")).ToBeHiddenAsync();
            }
            await Expect(Loc("#reportType")).ToBeHiddenAsync();
            await Expect(Loc("#reportTypeLabel")).ToBeHiddenAsync();
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Screen });
        }

        [Test, Basis("EV-ORD-503"), Basis("EV-ORD-501"), Basis("EV-ORD-502"), Basis("SC-ORD-05-I07"), Basis("SC-ORD-05-I08"), Basis("SC-ORD-05-I14"),
            Basis("DEC-ORD-97")]
        public async Task 印刷_切り替えた後の表示内容で印刷される()
        {
            DataR r = NewDataR();
            await OpenReportAsync(r.OrderId, "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");

            await ExpectPrintAsync(false);   // （A）
            await SelectAsync("#reportType", "invoice");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("請求書");   // 切替の結果を待ってから印刷メディアにする
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await ExpectPrintAsync(true);    // （B）
            await SelectAsync("#reportType", "delivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await ExpectPrintAsync(false);   // （C）
        }

        // ================================================================ メインボタン

        [Test, Basis("規約：画面共通（サーバの機能トランザクションを起動しないボタンはメインボタンに含めない。フッタの 5 つがすべて disable になる画面もある）")]
        public async Task 帳票_メインボタン()
        {
            DataR r = NewDataR();

            await OpenReportAsync(r.OrderId, "delivery");

            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書");
            // フッタの 5 つはすべて非活性（キャプションは期待にしない）
            for (int i = 1; i <= 5; i++)
            {
                await Expect(Loc("#contents #btnMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            }
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（#contents はフッタを含み、非活性の確かめは非表示でも通るので、上の確かめだけでは外でも通る）
            for (int i = 1; i <= 5; i++)
                await Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync();
            // 印刷・戻るは画面上部（フッタの外）
            await Expect(Loc("#contents #btnPrint")).ToBeVisibleAsync();
            await Expect(Loc("#footer-buttons #btnPrint")).ToHaveCountAsync(0);
            await Expect(Loc("#contents #btnBack")).ToBeVisibleAsync();
            await Expect(Loc("#footer-buttons #btnBack")).ToHaveCountAsync(0);
        }

        // ================================================================ 受注詳細への復帰（EV-ORD-504）

        [TestCase("delivery")]
        [TestCase("invoice")]
        [Basis("EV-ORD-504"), Basis("SC-ORD-05-I04"), Basis("SC-ORD-05-B02"), Basis("画面遷移（SC-ORD-05 → SC-ORD-02：受注 ID）")]
        public async Task 戻る_受注詳細へ復帰する(string type)
        {
            DataR r = NewDataR();
            await OpenReportAsync(r.OrderId, type);
            await Expect(Loc("#reportTitle")).ToBeVisibleAsync();
            await Expect(Loc("#btnBack")).ToHaveAccessibleNameAsync("戻る");
            await Expect(Loc("#btnBack")).ToBeVisibleAsync();
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await Expect(Loc("#contents #btnBack")).ToBeVisibleAsync();
            await Expect(Loc("#footer-buttons #btnBack")).ToHaveCountAsync(0);
            await ExpectBeforeAsync("#btnBack", "#reportLines");   // 画面上部（SC-ORD-05-B02）

            await page.ClickAsync("#btnBack");

            await Expect(page).ToHaveURLAsync(DetailUrl, LongUrl);
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(r.OrderId.ToString());
            await Expect(Loc("#reportTitle")).ToHaveCountAsync(0);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfDetail.aspx").IgnoreCase);
            Assert.That(u.Query, Does.Contain("id=" + r.OrderId));
        }

        [Test, Basis("EV-ORD-504"), Basis("EV-ORD-206"), Basis("画面遷移 F-2"), Basis("DEC-ORD-19"), Basis("EventSpec「一覧状態の保持」")]
        public async Task 戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ExpectListAsync(Range(ids, 5, 1));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await ClickAsync("#btnDelivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書", new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await ClickAsync("#btnBack");   // 帳票の「戻る」
            // 詳細が表示されたことを待つ（詳細と帳票で #btnBack の id が同じ）
            await Expect(page).ToHaveURLAsync(DetailUrl, LongUrl);
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#btnBack")).ToHaveAccessibleNameAsync("一覧へ戻る");
            await ClickAsync("#btnBack");   // 詳細の「一覧へ戻る」

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k, new LocatorAssertionsToHaveValueOptions { Timeout = 60000 });
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ExpectListAsync(Range(ids, 5, 1));
        }

        // ================================================================ 画面をまたぐ扱い（古いメッセージが残らない）

        [Test, Basis("EV-ORD-202"), Basis("ERR-BIZ"), Basis("EV-ORD-504"), Basis("EV-ORD-201"), Basis("SC-ORD-05"),
            Basis("規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み）")]
        public async Task 横断_帳票を挟んでも詳細に古いエラーが残らない()
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);
            await OpenDetailAsync(o);
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();

            TestData.ShipOrder(o);   // 他の利用者の出荷確定
            await ClickEditAsync();   // ポストバック。エラーは同じ応答の #messageArea に出る
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedEdit));
            await ClickAsync("#btnDelivery");

            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書", new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await page.ClickAsync("#btnBack");

            // 詳細に替わったことを待ってから確かめる（帳票の領域も空なので、替わったことを待たずに確かめると、帳票のままでも通る）
            await ExpectDetailShownAsync(o);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();   // 出荷済（EV-ORD-201 手順 8）
        }

        [Test, Basis("DEC-ORD-73"), Basis("DEC-ORD-74"), Basis("EV-ORD-504"), Basis("規約：画面共通（同じ文言は重ねて出さない）")]
        public async Task 横断_帳票を挟んでも詳細の警告は1行だけで帳票には出ない()
        {
            int p = data.NewProduct(mark: 'P');
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 2, 0f);
            data.NewDetail(o, z, 100.00m, 1, 0f);
            data.DeleteProduct(z);   // 商品マスタに無い明細にする

            await OpenDetailAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));
            await ClickAsync("#btnInvoice");

            await Expect(Loc("#reportTitle")).ToHaveTextAsync("請求書", new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await Expect(LineRows).ToHaveCountAsync(2);
            await Expect(LineCell(1, 0)).ToHaveTextAsync(z.ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));   // 警告を出さない
            await page.ClickAsync("#btnBack");

            await ExpectDetailShownAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));   // 消えず、重ならない
        }

        [Test, Basis("EV-ORD-204"), Basis("EV-ORD-501"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-70"), Basis("DEC-ORD-19"), Basis("EV-ORD-206"),
            Basis("規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み）")]
        public async Task 横断_帳票のERR_NOTFOUNDの後に次の画面へエラーが残らない()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            TestData.DeleteOrder(ids[4]);
            await Expect(Loc("#btnDelivery")).ToBeEnabledAsync();
            List<KeyValuePair<string, string>> requests = await StartRecordingAsync();
            await page.ClickAsync("#btnDelivery");

            // 一覧へ戻り、エラーは 1 行だけ
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            AssertReportRequest(requests, ids[4], "delivery");   // 帳票へ移った（EV-ORD-204）
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");

            // 別の受注（i = 4）の詳細・帳票にエラーが残らない
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[3].ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await ClickAsync("#btnDelivery");
            await Expect(Loc("#reportTitle")).ToHaveTextAsync("納品書", new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await page.ClickAsync("#btnBack");
            await ExpectDetailShownAsync(ids[3]);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await ClickAsync("#btnBack");

            // 最後の一覧：エラーが残っていない・保持された一覧状態のまま
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("EV-ORD-204"), Basis("EV-ORD-501"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-2"), Basis("画面遷移 F-4"), Basis("DEC-ORD-70"), Basis("DEC-ORD-96"),
            Basis("DEC-ORD-23"), Basis("DEC-ORD-06")]
        public async Task 横断_帳票のERR_NOTFOUNDで保持したページが無くなっていたら最終ページで戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync("3 / 3 ページ", "全 41 件");
            await ExpectListAsync(new List<int> { ids[0] });
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            TestData.DeleteOrder(ids[0]);   // 最終ページの 1 件を、他の利用者が消す
            await Expect(Loc("#btnDelivery")).ToBeEnabledAsync();
            List<KeyValuePair<string, string>> requests = await StartRecordingAsync();
            await page.ClickAsync("#btnDelivery");

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            AssertReportRequest(requests, ids[0], "delivery");   // 帳票へ移った（EV-ORD-204）
            await Expect(Loc("#reportTitle")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            // 保持しているページ番号も最終ページ（DEC-ORD-96）：「前へ」で 1 ページ目になる（消えた 3 のままなら 2 ページ目になる）
            await ClickAsync("#btnPagePrev");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
        }

        [Test, Basis("規約：画面共通（同時に当たるメッセージをすべて出す）"), Basis("EV-ORD-204"), Basis("EV-ORD-501"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-70"),
            Basis("EV-ORD-101"), Basis("DEC-ORD-02"), Basis("DEC-ORD-17")]
        public async Task 横断_帳票のERR_NOTFOUNDと0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            int x = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ExpectListAsync(new List<int> { x });
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(x.ToString());
            TestData.DeleteOrder(x);
            await Expect(Loc("#btnDelivery")).ToBeEnabledAsync();
            List<KeyValuePair<string, string>> requests = await StartRecordingAsync();
            await page.ClickAsync("#btnDelivery");

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            AssertReportRequest(requests, x, "delivery");   // 帳票へ移った（EV-ORD-204）
            await Expect(Loc("#reportTitle")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound), InfoRow(MsgNone));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 0 件");
        }
    }
}
