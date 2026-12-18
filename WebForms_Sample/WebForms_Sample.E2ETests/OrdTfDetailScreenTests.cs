//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfDetailScreenTests
//* クラス日本語名  ：受注詳細（照会・削除）と一覧からの遷移・復帰の画面のテスト（E2E）
//*
//* 作成日時        ：2026/12/04
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/04  実装役            新規作成
//*  2026/12/07  実装役            詳細の「納品書」「請求書」のケース（RC-12・RC-13。OrdTfReportCase13 ケース 3）を足した
//*  2026/12/09  実装役            削除して戻った一覧でクリアすると削除の完了の知らせは出ない（CL-8。DEC-CMN-17。OrdTfComplete）を足した
//*  2026/12/09  実装役            次の操作の後に削除の完了の知らせが消えるケースを足し、コメントの仕様の版を消した（OrdTfTidy。DEC-CMN-17）
//*  2026/12/12  実装役            CU-1〜CU-4（詳細・削除の ERR-NOTFOUND でページが無くなる道〔DEC-ORD-104〕と、削除が止まり読み直しの前に受注が消える道〔DEC-ORD-105〕。OrdTfDetailCatchup）を足した
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static WebForms_Sample.E2ETests.MessageRows;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 受注詳細（SC-ORD-02）と、受注一覧からの遷移・一覧状態の復元の画面のテスト（WebForms_Sample ＝ net48 ASP.NET Web Forms）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md の 4.1。
    /// B層で確かめること（状況の判定・金額の丸め・削除の範囲とロールバック）は繰り返さない。
    /// 削除の確認は OpenTouryo の YES/NO 確認ダイアログ（擬似ダイアログ。window.confirm でない）。
    /// </summary>
    public class OrdTfDetailScreenTests
    {
        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";
        private const string MsgShipped = "出荷済の受注は削除できません。";
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";
        private const string MsgNone = "該当するデータがありません。";
        private const string MsgLate = "納期遅延";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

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

        private ILocator DetailRows { get { return page.Locator("#detailList tbody tr"); } }

        private ILocator DetailCell(int row, int col) { return DetailRows.Nth(row).Locator("td").Nth(col); }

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

        /// <summary>押した後のポストバックの完了まで待つ（待たないと、押す前の画面に対する Expect が古い画面で通る）</summary>
        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync(selector), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.Load);
        }

        private const string ListUrl = "/Aspx/OrdTf/OrdTf.aspx";

        private async Task OpenListAsync() { await page.GotoAsync(ListUrl); }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/Aspx/OrdTf/OrdTfDetail.aspx?id=" + orderId); }

        /// <summary>一覧への復帰の URL（EV-ORD-206。受注登録の画面が無いので、遷移の後に直接開くのに使う）</summary>
        private async Task OpenListBackAsync() { await page.GotoAsync(ListUrl + "?back=1"); }

        /// <summary>画面の移動が済んだ後の画面で確かめる（初回のコンパイルを待つため、待ちは長い）</summary>
        private static readonly LocatorAssertionsToBeVisibleOptions Long = new LocatorAssertionsToBeVisibleOptions { Timeout = 60000 };

        /// <summary>「一覧へ戻る」（#btnBack。リンクでもボタンでもよい）を押して、一覧が出るのを待つ</summary>
        private async Task BackAsync()
        {
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await page.ClickAsync("#btnBack");
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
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

        // ---------------------------------------------------------------- 削除の確認ダイアログ（OpenTouryo の YES/NO 擬似ダイアログ。テスト仕様 1.2・1.4）

        private ILocator ConfirmDialog { get { return page.Locator("#AjaxYesNoPseudoDialog"); } }

        private IFrameLocator ConfirmFrame { get { return page.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame"); } }

        /// <summary>削除（#btnMain1）を押し、ポストバックの応答を待ち、確認ダイアログが出るのを待つ</summary>
        private async Task AskDeleteAsync()
        {
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync("#btnMain1"), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await Expect(ConfirmDialog).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        }

        private async Task ExpectConfirmMessageAsync(int orderId)
        {
            await Expect(ConfirmFrame.Locator("#lblmessage")).ToHaveTextAsync("受注 ID " + orderId + " を削除します。よろしいですか？");
        }

        /// <summary>確認ダイアログの「はい」（#btnYes）か「いいえ」（#btnNo）を押す。どちらもフォームを送信するので、その応答を待つ</summary>
        private async Task AnswerAsync(bool yes)
        {
            ILocator button = ConfirmFrame.Locator(yes ? "#btnYes" : "#btnNo");
            await Expect(button).ToBeVisibleAsync();
            await page.RunAndWaitForResponseAsync(() => button.ClickAsync(), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        /// <summary>削除 → 確認 → はい／いいえ</summary>
        private async Task DeleteAsync(bool yes = true)
        {
            await AskDeleteAsync();
            await AnswerAsync(yes);
        }

        private async Task SearchAsync() { await ClickAsync("#btnMain1"); }

        /// <summary>顧客を選んで検索する</summary>
        private async Task OpenAndSearchAsync(string customerId)
        {
            await OpenListAsync();
            await SelectAsync("#CustomerID", customerId);
            await SearchAsync();
        }

        /// <summary>一覧の行の受注 ID（1 列目のセルの &lt;a&gt;）を選ぶ</summary>
        private async Task ClickOrderIdAsync(int row)
        {
            ILocator link = Cell(row, 0).Locator("a");
            await Expect(link).ToBeVisibleAsync();
            await link.ClickAsync();
            // 見えない送信元のポストバックの後の Redirect。アドレスが詳細になるのを待つ
            await Expect(page).ToHaveURLAsync(new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?", RegexOptions.IgnoreCase),
                new PageAssertionsToHaveURLOptions { Timeout = 60000 });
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

        /// <summary>i の昇順で fromI から toI まで</summary>
        private static List<int> RangeAsc(List<int> ids, int fromI, int toI)
        {
            List<int> r = new List<int>();
            for (int i = fromI; i <= toI; i++) r.Add(ids[i - 1]);
            return r;
        }

        /// <summary>既定の一覧（保持した一覧状態を使わない）が表示されていること</summary>
        private async Task ExpectDefaultListAsync()
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
        }

        // ================================================================ 受注詳細の表示（EV-ORD-201）

        [Test, Basis("EV-ORD-201"), Basis("SC-ORD-02-I01"), Basis("SC-ORD-02-I02"), Basis("SC-ORD-02-I03"), Basis("SC-ORD-02-I04"),
            Basis("SC-ORD-02-I06"), Basis("SC-ORD-02-I07"), Basis("SC-ORD-02-I08"), Basis("SC-ORD-02-I09"), Basis("SC-ORD-02-I10"),
            Basis("SC-ORD-02-I11"), Basis("SC-ORD-02-I12"), Basis("SC-ORD-02-I13"), Basis("SC-ORD-02-I14"), Basis("SC-ORD-02-I15"),
            Basis("SC-ORD-02-I16"), Basis("SC-ORD-02-I17"), Basis("SC-ORD-02-I18"), Basis("SC-ORD-02-I19"),
            Basis("SC-ORD-02-I20"), Basis("EMP-T1"), Basis("共通仕様 3 節（金額の表示）"), Basis("共通仕様 4 節（日付・空値の表示）"), Basis("DEC-ORD-73")]
        public async Task 詳細_受注情報と明細と金額の表示()
        {
            string k = data.NewCustomer('K', phone: "03-1234-5678");
            string last = TestData.NewLastName('L');
            string first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int pa = data.NewProduct(mark: 'A', unitsInStock: 5);
            int pm = data.NewProduct(mark: 'M', unitsInStock: 17);
            int px = data.NewProduct(mark: 'X', unitsInStock: 0);
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5, 15, 30, 0),
                requiredDate: new DateTime(2198, 4, 1), shippedDate: null, shipVia: s, freight: 34.50m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);   // M・X・A の順に登録する
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 12, 0.15f);

            await OpenDetailAsync(o);

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#customerName")).ToHaveTextAsync(data.CustomerNames[k]);
            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1234-5678");
            await Expect(Loc("#employeeName")).ToHaveTextAsync(last + " " + first);
            await Expect(Loc("#orderDate")).ToHaveTextAsync("2198/03/05");
            await Expect(Loc("#requiredDate")).ToHaveTextAsync("2198/04/01");
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipperName")).ToHaveTextAsync(data.ShipperNames[s]);
            await Expect(Loc("#shipName")).ToHaveTextAsync("ShipTo Co");
            await Expect(Loc("#shipAddress")).ToHaveTextAsync("4-5-6 Ginza");
            await Expect(Loc("#shipCity")).ToHaveTextAsync("Chuo");
            await Expect(Loc("#shipRegion")).ToHaveTextAsync("Tokyo");
            await Expect(Loc("#shipPostalCode")).ToHaveTextAsync("104-0061");
            await Expect(Loc("#shipCountry")).ToHaveTextAsync("Japan");

            await Expect(Loc("#detailList thead th")).ToHaveTextAsync(new[]
            {
                "商品名", "単価", "割引率", "価格", "数量", "在庫", "明細金額",
            });
            await Expect(DetailRows).ToHaveCountAsync(3);
            await Expect(DetailRows.Nth(0).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[pa], "100.00", "15%", "85.00", "12", "5", "1,020.00" });
            await Expect(DetailRows.Nth(1).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[pm], "50.00", "25%", "37.50", "2", "17", "75.00" });
            await Expect(DetailRows.Nth(2).Locator("td")).ToHaveTextAsync(new[]
                { data.ProductNames[px], "20.00", "5%", "19.00", "3", "0", "57.00" });
            await Expect(Loc("#subtotal")).ToHaveTextAsync("1,152.00");
            await Expect(Loc("#freight")).ToHaveTextAsync("34.50");
            await Expect(Loc("#total")).ToHaveTextAsync("1,186.50");
            await Expect(Loc("#total")).ToHaveClassAsync(new Regex(@"\bfw-bold\b"));

            // 照会モード：入力欄を置かない
            await Expect(Loc("#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea"))
                .ToHaveCountAsync(0);
            // 商品マスタに無い明細が無ければ警告を出さない（DEC-ORD-73）
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("SC-ORD-02-I05"), Basis("DEC-ORD-18")]
        public async Task 詳細_顧客住所は空の要素を詰めて連結する()
        {
            string k = data.NewCustomer('K', address: "A1", city: "C1", region: null, postalCode: "", country: "Jp");
            string k2 = data.NewCustomer('K', address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");   // 空の要素だけが違う全要素ありの基準
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 5));
            int o2 = data.NewOrder(customerId: k2, orderDate: new DateTime(2198, 3, 5));

            await OpenDetailAsync(o);
            await Expect(Loc("#customerAddress")).ToContainTextAsync("Jp");   // 表示を待つ
            string a0 = await Loc("#customerAddress").TextContentAsync();   // 空白が畳まれない DOM の文字
            await OpenDetailAsync(o2);
            await Expect(Loc("#customerAddress")).ToContainTextAsync("Jp");
            string a2 = await Loc("#customerAddress").TextContentAsync();

            // 区切り文字は期待にしない（DEC-ORD-18）。要素が順に含まれ、空の要素の分の区切りが残らない（区切りの長さの最大が、全要素ありの K2 以下）
            int g0 = AddressGap.MaxGap(a0, "A1", "C1", "Jp");
            int g2 = AddressGap.MaxGap(a2, "A1", "C1", "R1", "P1", "Jp");
            Assert.That(g0, Is.LessThanOrEqualTo(g2), "空の要素の分の区切りが残っている：K=[" + a0 + "] K2=[" + a2 + "]");
        }

        [TestCase(null, "未出荷", true)]
        [TestCase("2198/03/10", "出荷済", false)]
        [TestCase("2198/04/02", MsgLate, false)]
        [Basis("EV-ORD-201"), Basis("SC-ORD-02-I02"), Basis("ORD-T7"), Basis("ORD-T4"), Basis("SC-ORD-02-B01"), Basis("SC-ORD-02-B02"),
            Basis("SC-ORD-02-B06"), Basis("規約：画面共通"), Basis("DEC-ORD-78")]
        public async Task 詳細_メインボタンと編集と削除の活性と状況(string shipped, string status, bool editEnabled)
        {
            DateTime? shippedDate = shipped == null ? (DateTime?)null : DateTime.ParseExact(shipped, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), shippedDate: shippedDate);

            await OpenDetailAsync(o);

            await Expect(Loc("#status")).ToHaveTextAsync(status);
            // メインボタンはコンテンツのフッタ部に 5 つ。削除だけ活性（出荷済は非活性。DEC-ORD-78。編集と同じ条件）
            await Expect(Loc("#contents #btnMain1")).ToHaveAccessibleNameAsync("削除");
            if (editEnabled) await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            else await Expect(Loc("#contents #btnMain1")).ToBeDisabledAsync();
            await Expect(Loc("#contents #btnMain1")).ToBeVisibleAsync();
            for (int i = 2; i <= 5; i++)
            {
                await Expect(Loc("#contents #btnMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            }
            // 編集（画面上部）・一覧へ戻る（画面下部）はフッタの外
            await Expect(Loc("#contents #btnEdit")).ToBeVisibleAsync();
            await Expect(Loc("#contents #btnBack")).ToBeVisibleAsync();
            await Expect(Loc("#contents #btnEdit")).ToHaveAccessibleNameAsync("編集");
            if (editEnabled) await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
            else await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            await Expect(Loc("#contents #btnBack")).ToHaveAccessibleNameAsync("一覧へ戻る");
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnEdit")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons #btnBack")).ToHaveCountAsync(0);
            // 編集は明細一覧より前（画面上部）、一覧へ戻るは明細一覧より後（画面下部）
            await ExpectBeforeAsync("#btnEdit", "#detailList");
            await ExpectBeforeAsync("#detailList", "#btnBack");
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（規約：画面共通。#contents はフッタを含むので、上の確かめでは外でも通る）
            for (int i = 1; i <= 5; i++)
                await Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync();
        }

        [Test, Basis("EV-ORD-201"), Basis("SC-ORD-02-I17"), Basis("共通仕様 4 節（空値の表示）")]
        public async Task 詳細_廃番商品は商品名に付記し_在庫がNULLなら空()
        {
            int p = data.NewProduct(mark: 'P', unitsInStock: 5);
            int q = data.NewProduct(mark: 'Q', discontinued: true, unitsInStock: null);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 10.00m, 1, 0f);

            await OpenDetailAsync(o);

            await Expect(DetailRows).ToHaveCountAsync(2);
            await Expect(DetailCell(0, 0)).ToHaveTextAsync(data.ProductNames[p]);
            await Expect(DetailCell(0, 0)).Not.ToContainTextAsync("（廃番）");
            await Expect(DetailCell(0, 5)).ToHaveTextAsync("5");
            await Expect(DetailCell(1, 0)).ToContainTextAsync(data.ProductNames[q]);
            await Expect(DetailCell(1, 0)).ToContainTextAsync("（廃番）");
            await Expect(DetailCell(1, 5)).ToHaveTextAsync(Empty);
        }

        [Test, Basis("DEC-ORD-25"), Basis("DEC-ORD-26"), Basis("SC-ORD-02-I17"), Basis("共通仕様 3 節（画面表示は小数 2 桁）")]
        public async Task 詳細_割引率と価格の表示()
        {
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int px = data.NewProduct(mark: 'X');
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, pa, 0.50m, 3, 0.15f);
            data.NewDetail(o, pm, 100.00m, 1, 0.125f);
            data.NewDetail(o, px, 20.00m, 1, 0f);

            await OpenDetailAsync(o);

            await Expect(DetailRows).ToHaveCountAsync(3);
            // 価格 0.425 は小数第 3 位で四捨五入して 0.43（切り捨て・偶数丸めなら 0.42）
            await Expect(DetailCell(0, 2)).ToHaveTextAsync("15%");
            await Expect(DetailCell(0, 3)).ToHaveTextAsync("0.43");
            await Expect(DetailCell(0, 6)).ToHaveTextAsync("1.28");
            await Expect(DetailCell(1, 2)).ToHaveTextAsync("12.5%");
            await Expect(DetailCell(1, 3)).ToHaveTextAsync("87.50");
            await Expect(DetailCell(2, 2)).ToHaveTextAsync("0%");
            await Expect(DetailCell(2, 3)).ToHaveTextAsync("20.00");
        }

        [Test, Basis("EV-ORD-201"), Basis("共通仕様 4 節（空値の表示）"), Basis("DEC-CMN-02"), Basis("DEC-CMN-03"), Basis("ORD-T7")]
        public async Task 詳細_NULLは空欄で金額は0()
        {
            int o = data.NewOrder(freight: null);   // CustomerID・EmployeeID・日付・ShipVia・Ship*・送料がすべて NULL

            await OpenDetailAsync(o);

            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            foreach (string id in new[] { "#customerName", "#customerPhone", "#customerAddress", "#employeeName", "#orderDate",
                "#requiredDate", "#shippedDate", "#shipperName", "#shipName", "#shipAddress", "#shipCity", "#shipRegion",
                "#shipPostalCode", "#shipCountry", "#freight" })
            {
                await Expect(Loc(id)).ToHaveTextAsync(Empty);
            }
            await Expect(DetailRows).ToHaveCountAsync(0);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("0.00");
            await Expect(Loc("#total")).ToHaveTextAsync("0.00");
        }

        [Test, Basis("EV-ORD-201"), Basis("DEC-ORD-24"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("規約：同時に当たるメッセージ")]
        public async Task 詳細_商品マスタに無い明細は付記して小計に含め警告を出す()
        {
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitsInStock: 7);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), freight: 5.00m);
            data.NewDetail(o, pa, 10.00m, 2, 0f);   // A・Zb・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 3, 0f);
            data.NewDetail(o, za, 100.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            await OpenDetailAsync(o);

            await Expect(DetailRows).ToHaveCountAsync(3);
            await Expect(DetailCell(0, 0)).ToHaveTextAsync(data.ProductNames[pa]);
            await Expect(DetailCell(0, 5)).ToHaveTextAsync("7");
            await Expect(DetailCell(1, 0)).ToHaveTextAsync("（商品マスタに無い：ID " + za + "）");
            await Expect(DetailCell(1, 0)).Not.ToContainTextAsync("（廃番）");
            await Expect(DetailCell(1, 5)).ToHaveTextAsync(Empty);
            await Expect(DetailCell(2, 0)).ToHaveTextAsync("（商品マスタに無い：ID " + zb + "）");
            await Expect(DetailCell(2, 5)).ToHaveTextAsync(Empty);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("180.00");
            await Expect(Loc("#total")).ToHaveTextAsync("185.00");
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));
        }

        [Test, Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-2"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("規約：同時に当たるメッセージ")]
        public async Task 詳細_存在しない受注は一覧へ戻りエラーを表示する()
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
            await page.ReloadAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            // 保持された一覧状態で戻る（DEC-ORD-28）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-4"), Basis("EV-ORD-101"), Basis("DEC-ORD-20"), Basis("DEC-ORD-28")]
        public async Task 詳細_存在しない受注を直接開くと既定の一覧にエラーを表示する()
        {
            int x = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            TestData.DeleteOrder(x);   // 存在しない受注 ID
            data.NewOrder(orderDate: new DateTime(2198, 12, 31));   // 残す受注（既定の一覧に必ず出る＝0 件の知らせは出ない）

            await OpenDetailAsync(x);   // このブラウザでは一覧を開いていない

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await ExpectDefaultListAsync();
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-28"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("EV-ORD-101"), Basis("DEC-ORD-17"), Basis("DEC-ORD-02"), Basis("EV-ORD-102")]
        public async Task 詳細_ERR_NOTFOUNDと0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注の無い顧客
            int x = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            TestData.DeleteOrder(x);   // 存在しない受注 ID

            await OpenAndSearchAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 0 件");
            await OpenDetailAsync(x);

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound), InfoRow(MsgNone));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 0 件");
        }

        // ================================================================ 一覧からの遷移・一覧状態の復元（EV-ORD-106・206）

        [Test, Basis("EV-ORD-106"), Basis("EV-ORD-206"), Basis("EV-ORD-101"), Basis("画面遷移 F-2"), Basis("EventSpec「一覧状態の保持」"), Basis("共通仕様 4 節（検索条件の保持）")]
        public async Task 一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される()
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('L'), TestData.NewFirstName('F'));
            int e2 = data.NewEmployee(TestData.NewLastName('M'), TestData.NewFirstName('G'));
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198, employeeId: e);
            // 範囲（i = 5〜44）の中の、担当者・出荷状況の条件で除かれる 2 件
            data.NewOrder(customerId: k, employeeId: e2, orderDate: new DateTime(2198, 1, 20));
            data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 2, 10), shippedDate: new DateTime(2198, 2, 11));

            await OpenListAsync();
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#EmployeeID", e.ToString());
            await FillAsync("#OrderDateFrom", "2198/01/06");
            await FillAsync("#OrderDateTo", "2198/02/14");
            await SelectAsync("#ShippedStatus", "未出荷");
            await SearchAsync();
            await ExpectPageAsync("1 / 2 ページ", "全 40 件");
            await ClickAsync("#sortOrderDate");
            await ExpectListAsync(RangeAsc(ids, 5, 24));
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(RangeAsc(ids, 25, 44));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[24].ToString());
            await BackAsync();

            // 戻った直後：条件・ページ・並べ替えが復元され、復元した条件で再検索される（x・y を含まない）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(e.ToString());
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198/01/06");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198/02/14");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("未出荷");
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(RangeAsc(ids, 25, 44));
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);

            await ClickAsync("#btnPageFirst");
            await ExpectPageAsync("1 / 2 ページ", "全 40 件");
            await ExpectListAsync(RangeAsc(ids, 5, 24));   // 並べ替え（受注日の昇順）も保持
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-206"), Basis("EV-ORD-101")]
        public async Task 一覧_詳細から戻ると再検索される()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ExpectListAsync(Range(ids, 5, 1));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            TestData.DeleteOrder(ids[0]);   // i = 1 を、他の利用者が消す
            await BackAsync();

            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 5, 2));
        }

        [Test, Basis("EV-ORD-106"), Basis("EV-ORD-102"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19")]
        public async Task 一覧_入力欄だけ変えて詳細へ行っても最後に検索した条件で復元される()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            List<int> ids = data.NewOrdersSequence(k, 3, Start2198);
            data.NewOrder(customerId: l, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await SelectAsync("#CustomerID", l);   // 検索しない
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[2].ToString());
            await BackAsync();

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
        }

        [Test, Basis("DEC-ORD-03"), Basis("DEC-ORD-19"), Basis("EV-ORD-102"), Basis("EventSpec「一覧状態の保持」"), Basis("EV-ORD-206"), Basis("EV-ORD-101")]
        public async Task 一覧_検証エラーの直後に詳細へ行っても直前に実行した検索の条件で復元される()
        {
            string k = data.NewCustomer('K');
            string l = data.NewCustomer('L');
            List<int> ids = data.NewOrdersSequence(k, 3, Start2198);
            data.NewOrder(customerId: l, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await SelectAsync("#CustomerID", l);
            await FillAsync("#OrderDateFrom", "abc");
            await SearchAsync();   // 形式の違反で検索を中断する（一覧は K の 3 行のまま）
            await Expect(Loc("#OrderDateFromError")).Not.ToHaveTextAsync(Empty);
            await ExpectListAsync(Range(ids, 3, 1));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[2].ToString());
            await BackAsync();

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await ExpectListAsync(Range(ids, 3, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-101"), Basis("EV-ORD-206"), Basis("DEC-ORD-20")]
        public async Task 一覧_詳細を直接開いて戻ると既定の一覧()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1));

            await OpenDetailAsync(o);   // このブラウザでは一覧を開いていない
            await BackAsync();

            await ExpectDefaultListAsync();
        }

        [Test, Basis("EV-ORD-101"), Basis("DEC-ORD-20")]
        public async Task 一覧_復帰以外で直接開くと保持した状態は使わない()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 3, Start2198);

            await OpenAndSearchAsync(k);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToBeVisibleAsync();
            await OpenListAsync();   // メニューからと同じ。#btnBack を使わない

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
        }

        [Test, Basis("EV-ORD-206"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-ORD-02")]
        public async Task 一覧_詳細から戻るとページが無くなっていたら最終ページ()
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
            await BackAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 受注の削除（EV-ORD-203）

        [Test, Basis("EV-ORD-203"), Basis("共通仕様 4 節（削除の確認）"), Basis("規約：WebForms 確認ダイアログ")]
        public async Task 削除_確認を取り消すと何も起きない()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenDetailAsync(o);
            await AskDeleteAsync();
            await ExpectConfirmMessageAsync(o);
            await AnswerAsync(false);   // 「いいえ」もフォームを送信する（確認ダイアログの後処理）。何もしない

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(ConfirmDialog).ToHaveCountAsync(0);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("共通仕様 4 節（削除の確認・メッセージの区別）"), Basis("DEC-ORD-22"), Basis("規約：同時に当たるメッセージ"), Basis("規約：WebForms 確認ダイアログ")]
        public async Task 削除_承認すると削除して保持された一覧状態で一覧へ戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            int p = data.NewProduct();
            data.NewDetail(ids[24], p, 10.00m, 1, 0f);   // 25 番目の受注に明細 1 行
            int target = ids[24];

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 3 ページ", "全 45 件");
            await ExpectListAsync(Range(ids, 25, 6));
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(target.ToString());
            await AskDeleteAsync();
            await ExpectConfirmMessageAsync(target);
            await AnswerAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + target + " を削除しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 3 ページ", "全 44 件");
            await ExpectListAsync(Range(ids, 24, 5));
            Assert.That(TestData.CountOrders(target), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(target), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203"), Basis("DEC-ORD-06"), Basis("DEC-ORD-02"), Basis("DEC-ORD-23"), Basis("DEC-ORD-22")]
        public async Task 削除_最後のページの最後の1件を消すと最終ページを表示する()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync("3 / 3 ページ", "全 41 件");
            await ExpectListAsync(new List<int> { ids[0] });
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            await DeleteAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + ids[0] + " を削除しました。"));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("共通仕様 9.1 節"), Basis("共通仕様 7 節（最新を再表示）"), Basis("EV-ORD-201"),
            Basis("EV-ORD-101"), Basis("DEC-ORD-20"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_他の利用者が更新していたらERR_CONFLICTで最新を再表示する()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewOrder(orderDate: new DateTime(2198, 12, 31));   // 残す受注（既定の一覧に必ず出る＝0 件の知らせは出ない）

            await OpenDetailAsync(o);
            await Expect(Loc("#freight")).ToHaveTextAsync("5.00");
            TestData.BumpOrder(o, 99.00m);
            await DeleteAsync();

            // 1 回目：競合。詳細のまま、最新（送料 99.00）を再表示する
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(1));

            // 2 回目：保持する RowVersion も更新されているので削除できる
            await DeleteAsync();
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を削除しました。"));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-2"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            TestData.DeleteOrder(ids[4]);
            await DeleteAsync();   // 確認を出す 1 回目は DB を読まない。「はい」で DB を見て ERR-NOTFOUND

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            // 保持された一覧状態で戻る（DEC-ORD-28）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-80"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_表示の後に出荷されていたらERR_BIZで詳細に留まる()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenDetailAsync(o);
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            TestData.SetShippedDate(o, new DateTime(2198, 3, 10));   // RowVersion は変えない
            await DeleteAsync();   // 確認ダイアログは承認する

            // 詳細のまま。出荷済の受注は削除できない
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#detailList")).ToBeVisibleAsync();
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(1));
            // 詳細が最新に読み直される（DEC-ORD-81）：出荷日あり・削除と編集が非活性
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/03/10");
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
        }

        // ================================================================ メッセージの重なり

        /// <summary>存在する商品 A の明細と、消した商品 Z の明細（商品マスタに無い）のある受注を作る</summary>
        private int NewOrderWithMissing()
        {
            int pa = data.NewProduct(mark: 'A', unitsInStock: 7);
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
            data.NewDetail(o, pa, 10.00m, 2, 0f);
            data.NewDetail(o, z, 100.00m, 1, 0f);
            data.DeleteProduct(z);
            return o;
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-101"), Basis("DEC-ORD-17"), Basis("DEC-ORD-02"), Basis("DEC-ORD-23")]
        public async Task 削除_削除の完了と0件の知らせが両方出る()
        {
            string k = data.NewCustomer('K');   // 受注が 1 件だけの顧客
            int p = data.NewProduct();
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenAndSearchAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 1 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await DeleteAsync();   // 削除（確認は承認）

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を削除しました。"), InfoRow(MsgNone));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 0 件");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-73"), Basis("ERR-BIZ")]
        public async Task 削除_出荷済のERR_BIZと商品マスタに無い明細の警告が両方出る()
        {
            int o = NewOrderWithMissing();

            await OpenDetailAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            TestData.SetShippedDate(o, new DateTime(2198, 3, 10));   // RowVersion は変えない
            await DeleteAsync();   // 削除（確認は承認）

            // 詳細のまま最新（出荷済・削除と編集が非活性）。エラーが先、続いて警告
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/03/10");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped), WarningRow(MsgMissing));
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("ERR-CONFLICT"), Basis("EV-ORD-203"), Basis("DEC-ORD-73")]
        public async Task 削除_ERR_CONFLICTと商品マスタに無い明細の警告が両方出る()
        {
            int o = NewOrderWithMissing();

            await OpenDetailAsync(o);
            await Expect(Loc("#freight")).ToHaveTextAsync("5.00");
            TestData.BumpOrder(o, 99.00m);
            await DeleteAsync();

            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), WarningRow(MsgMissing));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
        }

        // ================================================================ 二重送信の防止（規約「WebForms」：FxDoubleTransmissionCheck が on で、基底クラスがフォームの onSubmit に return Fx_OnSubmit(); を付ける）

        /// <summary>顧客 K の受注 2 件のうち、一覧の 1 行目（新しい方）の詳細を開く。削除する受注 t と残る受注 r を返す</summary>
        private async Task<int[]> OpenFirstOfTwoAsync()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            int t = ids[1], r = ids[0];   // 一覧は受注日の降順なので、1 行目は ids[1]
            await OpenAndSearchAsync(k);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            return new[] { t, r };
        }

        [Test, Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-203")]
        public async Task 削除_送信中の2回目の送信は止める()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0], r = o[1];
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnMain1", posts);

            // 確認を出す送信の応答が届くと、確認ダイアログが 1 つ出る。その時点で、POST は 1 件（2 回目は止められた）
            await Expect(ConfirmDialog).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectConfirmMessageAsync(t);
            await Expect(ConfirmDialog).ToHaveCountAsync(1);
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");

            await AnswerAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            Assert.That(posts.Count, Is.EqualTo(2), "POST の合計は、確認を出す 1 件と「はい」の 1 件");
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
            Assert.That(TestData.CountOrders(r), Is.EqualTo(1));
        }

        [Test, Basis("規約：WebForms 二重送信の防止（送信を止めないときは送信の処理を呼ぶ）"), Basis("EV-ORD-203")]
        public async Task 削除_押すと処理中ダイアログが出る()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0];
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await Expect(ConfirmDialog).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await AnswerAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203"), Basis("規約：WebForms 二重送信の防止（送信済みの印を残さない）"), Basis("規約：WebForms 確認ダイアログ")]
        public async Task 削除_確認でいいえの後に_もう一度削除すると削除される()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0];

            await DeleteAsync(false);   // 「いいえ」
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            await Expect(ConfirmDialog).ToHaveCountAsync(0);
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));

            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, 0);   // POST を数える（待たない）
            await DeleteAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            Assert.That(posts.Count, Is.EqualTo(2), "確認を出す 1 件と「はい」の 1 件（前の操作の送信済みの印で止められていない）");
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        // ================================================================ 詳細の「編集」（EV-ORD-202。OrdTfEditCase13 の C-26〜C-28・C-73）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCase13-webforms-tests.md の 4.3・4.11。

        private const string MsgShippedEdit = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";

        /// <summary>
        /// ポストバックを起こす操作（#btnEdit）。押す前に文書に印を付け、POST の応答の後、印が消える（新しい文書に替わる）のを待つ
        /// （応答の時点では前のページが残ることがあり、「遷移しない」「〜のまま」の期待が古い画面で先に通るのを防ぐ。仕様 1.4）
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

        /// <summary>未出荷の受注 1 件（顧客 K・担当者 E）を作る</summary>
        private int NewEditableOrder(out string k)
        {
            k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            return data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
        }

        [Test, Basis("EV-ORD-202"), Basis("SC-ORD-02-B01")]
        public async Task 詳細の編集_編集画面へ遷移する()
        {
            string k;
            int o = NewEditableOrder(out k);
            await OpenDetailAsync(o);

            await ClickEditAsync();

            await Expect(page).ToHaveURLAsync(new Regex(@"/Aspx/OrdTf/OrdTfEdit\.aspx\?(?=.*\bmode=edit\b)(?=.*\bid=" + o + @"\b)", RegexOptions.IgnoreCase),
                new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
        }

        [Test, Basis("EV-ORD-202"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-107"), Basis("DEC-ORD-78"), Basis("EV-ORD-201"), Basis("ORD-T7")]
        public async Task 詳細の編集_表示後に出荷確定されたら遷移せずエラー()
        {
            string k;
            int o = NewEditableOrder(out k);
            await OpenDetailAsync(o);
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();

            TestData.ShipOrder(o);
            await ClickEditAsync();

            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedEdit));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(DateTime.Today.ToString("yyyy/MM/dd"));   // DEC-ORD-107：詳細を最新に表示し直す（出荷日）
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");   // ORD-T7
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();   // EV-ORD-201 手順 8
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();   // DEC-ORD-78：出荷済は削除できない（削除は非活性）
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("EV-ORD-202"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("DEC-ORD-73"), Basis("DEC-ORD-107"), Basis("DEC-ORD-78")]
        public async Task 詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る()
        {
            int o = NewOrderWithMissing();
            await OpenDetailAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();

            TestData.ShipOrder(o);
            await ClickEditAsync();

            await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(DateTime.Today.ToString("yyyy/MM/dd"));   // DEC-ORD-107：詳細を最新に表示し直す（出荷日）
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();   // EV-ORD-201 手順 8
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();   // DEC-ORD-78：出荷済は削除できない（削除は非活性）
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedEdit), WarningRow(MsgMissing));
        }

        [Test, Basis("EV-ORD-202"), Basis("EV-ORD-301"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("ERR-NOTFOUND")]
        public async Task 詳細の編集_消された受注は一覧へ()
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198, employeeId: e);
            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();

            TestData.DeleteOrder(ids[4]);
            await ClickEditAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
        }

        // ================================================================ 詳細の「納品書」「請求書」（EV-ORD-204。OrdTfReportCase13 ケース 3 の RC-12・RC-13）
        // 仕様：docs/spec/test3-testfirst-OrdTfReportCase13-webforms-tests.md の 3.3。

        [TestCase(null)]
        [TestCase("2198/03/10")]
        [Basis("EV-ORD-204"), Basis("SC-ORD-02-B04"), Basis("SC-ORD-02-B05"), Basis("規約：画面共通")]
        public async Task 詳細_帳票ボタンは常時活性(string shipped)
        {
            DateTime? shippedDate = shipped == null ? (DateTime?)null : DateTime.ParseExact(shipped, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            int p = data.NewProduct(mark: 'P');
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), shippedDate: shippedDate);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenDetailAsync(o);

            await Expect(Loc("#contents #btnDelivery")).ToHaveAccessibleNameAsync("納品書");
            await Expect(Loc("#contents #btnInvoice")).ToHaveAccessibleNameAsync("請求書");
            foreach (string b in new[] { "#btnDelivery", "#btnInvoice" })
            {
                await Expect(Loc("#contents " + b)).ToBeVisibleAsync();
                await Expect(Loc(b)).ToBeEnabledAsync();
                await Expect(Loc("#footer-buttons " + b)).ToHaveCountAsync(0);
                await ExpectBeforeAsync(b, "#detailList");   // 画面上部（明細一覧より前）
            }
            await Expect(Loc("#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea"))
                .ToHaveCountAsync(0);
        }

        [TestCase("delivery", "#btnDelivery", "納品書")]
        [TestCase("invoice", "#btnInvoice", "請求書")]
        [Basis("EV-ORD-204"), Basis("画面遷移（SC-ORD-02 → SC-ORD-05：受注 ID、帳票種別）")]
        public async Task 詳細_帳票ボタンで帳票へ遷移する(string type, string button, string title)
        {
            string k = data.NewCustomer('K', address: "CustStreet", city: "CustCity", country: "CustLand");
            int e = data.NewEmployee(TestData.NewLastName('L'), TestData.NewFirstName('F'));
            int s = data.NewShipper();
            int pa = data.NewProduct(mark: 'A');
            int pm = data.NewProduct(mark: 'M');
            int px = data.NewProduct(mark: 'X');
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5, 15, 30, 0),
                requiredDate: new DateTime(2198, 4, 1), shippedDate: new DateTime(2198, 3, 10, 9, 45, 0), shipVia: s, freight: 34.50m,
                shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 12, 0.15f);
            await OpenDetailAsync(o);
            await Expect(Loc(button)).ToBeEnabledAsync();

            await page.ClickAsync(button);

            await Expect(page).ToHaveURLAsync(new Regex(@"/Aspx/OrdTf/OrdTfReport\.aspx\?", RegexOptions.IgnoreCase),
                new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfReport.aspx").IgnoreCase);
            Assert.That(u.Query, Does.Match(@"(^|[?&])id=" + o + "($|&)"));
            Assert.That(u.Query, Does.Match(@"(^|[?&])type=" + type + "($|&)"));
            await Expect(Loc("#reportTitle")).ToHaveTextAsync(title, new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await Expect(Loc("#reportType")).ToHaveValueAsync(type);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
        }

        // ================================================================ 検索条件のクリア（EV-ORD-103。OrdTfComplete。DEC-CMN-17）
        // 仕様：docs/spec/test3-testfirst-OrdTfComplete-webforms-tests.md の CL-8。

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-103")]
        public async Task クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);   // ids[1] が新しい（1 行目）
            int target = ids[1];

            await OpenAndSearchAsync(k);
            await Expect(Rows).ToHaveCountAsync(2);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(target.ToString());
            await AskDeleteAsync();
            await ExpectConfirmMessageAsync(target);
            await AnswerAsync(true);

            // 戻った一覧：削除の完了の知らせ・検索条件 K・全 1 件
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + target + " を削除しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");

            await ClickAsync("#btnClear");

            // 先に、検索条件が空に戻る（クリアの応答の画面に替わった）のを待つ。削除の完了の知らせはクリアの前から出ているので、画面が替わる前に不在を確かめない
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
            // 条件なしの 1 ページ目（20 行。総件数は「全 1 件」でない。1 行目は残った K の受注）
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#totalCount")).Not.ToHaveTextAsync("全 1 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            Assert.That(TestData.CountOrders(target), Is.EqualTo(0));
        }

        // ================================================================ 戻ったときの知らせは、一覧での次の操作の後に消す（OrdTfTidy の B。DEC-CMN-17）
        // 仕様：docs/spec/test3-testfirst-OrdTfTidy-webforms-tests.md の 3 章。

        /// <summary>並べ替えの見出しの操作（#sort + 列のキー）を押す。押した後にポストバックの完了まで待つ（ClickAsync）</summary>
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

        /// <summary>
        /// 顧客 K の受注 n 件のうち、一覧の 1 行目（最も新しい）を詳細から削除して一覧へ戻り、削除の完了の知らせが出ていることを確かめる。
        /// 受注 ID（作った順）を返す。削除したのは ids[n - 1]。
        /// </summary>
        private async Task<List<int>> DeleteFirstAndBackAsync(int n, Action<string> onCustomer = null)
        {
            string k = data.NewCustomer('K');
            if (onCustomer != null) onCustomer(k);
            List<int> ids = data.NewOrdersSequence(k, n, Start2198);
            int t = ids[n - 1];
            await OpenAndSearchAsync(k);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            await AskDeleteAsync();
            await ExpectConfirmMessageAsync(t);
            await AnswerAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 " + (n - 1) + " 件");
            if (n > 20) await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            return ids;
        }

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-102")]
        public async Task 次の操作_削除して戻った一覧で検索すると削除の完了の知らせは出ない()
        {
            string k = null;
            await DeleteFirstAndBackAsync(22, c => k = c);

            await ReloadedAsync(async () => await ClickAsync("#btnMain1"));

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 21 件");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-104")]
        public async Task 次の操作_削除して戻った一覧でページ移動すると削除の完了の知らせは出ない()
        {
            string k = null;
            List<int> ids = await DeleteFirstAndBackAsync(22, c => k = c);

            await ClickAsync("#btnPageNext");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await ExpectListAsync(new List<int> { ids[0] });
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 21 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-104"), Basis("DEC-CMN-08")]
        public async Task 次の操作_削除して戻った一覧でページ番号を入力すると削除の完了の知らせは出ない()
        {
            string k = null;
            List<int> ids = await DeleteFirstAndBackAsync(22, c => k = c);

            await GoPageAsync("2");

            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await ExpectListAsync(new List<int> { ids[0] });
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 21 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-105")]
        public async Task 次の操作_削除して戻った一覧で並べ替えると削除の完了の知らせは出ない()
        {
            string k = null;
            List<int> ids = await DeleteFirstAndBackAsync(22, c => k = c);

            await SortAsync("OrderID");

            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());   // 受注 ID の昇順の先頭（操作の前は ids[20]）
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 21 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        // ================================================================ 詳細を DEC-ORD-104・105 に合わせる（OrdTfDetailCatchup。CU-1〜CU-4）
        // 仕様：docs/spec/test3-testfirst-OrdTfDetailCatchup-webforms-tests.md の 4 章。受注を消す仕掛けは DeleteRace（1.2・1.4）。

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、ERR-NOTFOUND で一覧へ戻った後の確かめ（CU-1・CU-2 共通）。
        /// check＝前へ：画面が保持するページ番号（ViewState）を「前へ」で見る。復帰：Session に保持したページを、受注を足して詳細から復帰して見る
        /// </summary>
        private async Task ExpectLastPageReturnAsync(string k, List<int> ids, string check)
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");

            if (check == "前へ")
            {
                await ClickAsync("#btnPagePrev");
                await ExpectPageAsync("1 / 2 ページ", "全 40 件");
                await ExpectListAsync(Range(ids, 41, 22));
                await ExpectNoRowsAsync(Loc("#messageArea"));
            }
            else
            {
                // 手順 R：受注を 20 件足して（一覧の先頭に来る。総件数 60・3 ページ）、画面は 2 ページ目のまま詳細へ（Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                await ClickOrderIdAsync(0);
                await Expect(Loc("#orderId")).ToHaveTextAsync(ids[20].ToString());
                await BackAsync();
                await ExpectPageAsync("2 / 3 ページ", "全 60 件");
                await ExpectListAsync(Range(ids, 41, 22));
                await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(Loc("#messageArea"));
            }
        }

        [Test, Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync("3 / 3 ページ", "全 41 件");
            await ExpectListAsync(new List<int> { ids[0] });
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            TestData.DeleteOrder(ids[0]);
            await page.ReloadAsync();   // 詳細の読み込みが ERR-NOTFOUND

            await ExpectLastPageReturnAsync(k, ids, check);
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-NOTFOUND"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 削除_ERR_NOTFOUNDでページが無くなっていたら最終ページ(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync("3 / 3 ページ", "全 41 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            TestData.DeleteOrder(ids[0]);
            await DeleteAsync();   // 確認を出す 1 回目は DB を読まない。「はい」で DB を見て ERR-NOTFOUND

            await ExpectLastPageReturnAsync(k, ids, check);
        }

        /// <summary>
        /// 削除が B層で止まった後・詳細の読み直しの前に、受注が消えたときの一覧（CU-3・CU-4 共通）。
        /// K の受注 25 件の 2 ページ目の先頭（i = 5。明細 1 行）で、確認を出した後に DeleteRace の仕掛けを組んで「はい」を押し、戻った一覧と、続けて開く詳細・一覧を確かめる
        /// </summary>
        private async Task DeleteVanishedAsync(DeleteRace.Mode mode, params MsgRow[] expected)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);
            int p = data.NewProduct();
            data.NewDetail(ids[4], p, 10.00m, 1, 0f);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 2 ページ", "全 25 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await AskDeleteAsync();   // 確認ダイアログが出る（DB は読まない）

            using (DeleteRace race = await DeleteRace.BeginAsync(ids[4], mode))
            {
                ILocator yes = ConfirmFrame.Locator("#btnYes");
                await Expect(yes).ToBeVisibleAsync();
                await yes.ClickAsync(new LocatorClickOptions { NoWaitAfter = true });   // 「はい」。応答は待たない
                await race.WaitForDeleteRequestAsync();
                await race.QueueRemovalAsync();
                await race.ReleaseAsync();
            }

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), expected);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));

            // 続けて：運んだ行が、次の詳細・戻った一覧に残らない（DEC-CMN-17）
            await OpenDetailAsync(ids[3]);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[3].ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await BackAsync();
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-105"), Basis("DEC-ORD-28"), Basis("DEC-ORD-81"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_ERR_CONFLICTで止まり読み直しで受注が消えていたらERR_NOTFOUNDとERR_CONFLICTの2行で一覧へ戻る()
        {
            await DeleteVanishedAsync(DeleteRace.Mode.Conflict, ErrorRow(MsgNotFound), ErrorRow(MsgConflict));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-105"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-28"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_出荷済のERR_BIZで止まり読み直しで受注が消えていたらERR_NOTFOUNDの1行で一覧へ戻る()
        {
            await DeleteVanishedAsync(DeleteRace.Mode.Shipped, ErrorRow(MsgNotFound));
        }

        // ================================================================ 詳細の編集を DEC-ORD-106 に合わせる（OrdTfEditCatchup。EC-5）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCatchup-webforms-tests.md の 4.3。EC-8・EC-9 は上の既存の 2 ケースに足した

        [Test, Basis("EV-ORD-202"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 詳細の編集_ERR_NOTFOUNDでページが無くなっていたら最終ページ(string check)
        {
            string k = data.NewCustomer('K');
            int e = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198, employeeId: e);
            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await ExpectPageAsync("3 / 3 ページ", "全 41 件");
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[0]);

            await ClickEditAsync();   // 編集への遷移が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(k, ids, check);
        }
    }
}
