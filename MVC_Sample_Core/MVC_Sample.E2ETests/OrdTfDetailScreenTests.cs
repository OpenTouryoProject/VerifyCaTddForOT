using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static MVC_Sample.E2ETests.MessageRows;

namespace MVC_Sample.E2ETests
{
    /// <summary>
    /// 受注詳細（SC-ORD-02）と、受注一覧からの遷移・一覧状態の復元の画面のテスト（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfDetail-mvc-core-tests.md の 4 章。
    /// B層で確かめること（状況の判定・金額の丸め・削除の範囲とロールバック）は繰り返さない。
    /// </summary>
    public class OrdTfDetailScreenTests
    {
        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

        private static readonly Regex Danger = new Regex(@"\btext-danger\b");
        private static readonly Regex Info = new Regex(@"\btext-info\b");
        private static readonly Regex Empty = new Regex(@"^\s*$");

        private IBrowserContext context;
        private IPage page;
        private TestData data;

        /// <summary>確認ダイアログのメッセージの記録</summary>
        private readonly List<string> dialogs = new List<string>();

        /// <summary>確認ダイアログを承認するか（false は取り消し）</summary>
        private bool acceptDialog = true;

        [SetUp]
        public async Task SetUpAsync()
        {
            data = new TestData();
            dialogs.Clear();
            acceptDialog = true;
            context = await AppHost.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = AppHost.BaseUrl });
            page = await context.NewPageAsync();
            page.SetDefaultTimeout(5000);
            // 初回のナビゲーション（アプリの再ビルド・ビューのコンパイルの直後）は 5 秒を超えることがあるので、長く待つ
            page.SetDefaultNavigationTimeout(60000);
            page.Dialog += async (_, d) =>
            {
                dialogs.Add(d.Message);
                if (acceptDialog) await d.AcceptAsync(); else await d.DismissAsync();
            };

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

        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.ClickAsync(selector);
        }

        private async Task OpenListAsync() { await page.GotoAsync("/OrdTf"); }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/OrdTf/Detail?id=" + orderId); }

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

        // ================================================================ 受注詳細の表示（EV-ORD-201）

        [Test, Basis("EV-ORD-201"), Basis("SC-ORD-02-I01"), Basis("SC-ORD-02-I02"), Basis("SC-ORD-02-I03"), Basis("SC-ORD-02-I04"),
            Basis("SC-ORD-02-I06"), Basis("SC-ORD-02-I07"), Basis("SC-ORD-02-I08"), Basis("SC-ORD-02-I09"), Basis("SC-ORD-02-I10"),
            Basis("SC-ORD-02-I11"), Basis("SC-ORD-02-I12"), Basis("SC-ORD-02-I13"), Basis("SC-ORD-02-I14"), Basis("SC-ORD-02-I15"),
            Basis("SC-ORD-02-I16"), Basis("SC-ORD-02-I17"), Basis("SC-ORD-02-I18"), Basis("SC-ORD-02-I19"),
            Basis("SC-ORD-02-I20"), Basis("EMP-T1")]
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
            await Expect(Loc("#contents input:not([type=hidden]):not([type=submit]):not([type=button]), #contents select, #contents textarea"))
                .ToHaveCountAsync(0);
            // 商品マスタに無い明細が無ければ警告を出さない（DEC-ORD-73）
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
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

        [TestCase(null, true)]
        [TestCase("2198/03/10", false)]
        [Basis("EV-ORD-201"), Basis("ORD-T4"), Basis("SC-ORD-02-B01"), Basis("SC-ORD-02-B02"), Basis("SC-ORD-02-B06"),
            Basis("cmn-framework.md の画面共通"), Basis("決定 4"), Basis("DEC-ORD-78")]
        public async Task 詳細_メインボタンと編集の活性(string shipped, bool editEnabled)
        {
            DateTime? shippedDate = shipped == null ? (DateTime?)null : DateTime.ParseExact(shipped, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), shippedDate: shippedDate);

            await OpenDetailAsync(o);

            // メインボタンはコンテンツのフッタ部に 5 つ。削除だけ活性（出荷済は非活性。DEC-ORD-78。編集と同じ条件）
            await Expect(Loc("#contents #btnMain1")).ToHaveAccessibleNameAsync("削除");
            if (editEnabled) await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            else await Expect(Loc("#contents #btnMain1")).ToBeDisabledAsync();
            for (int i = 2; i <= 5; i++)
            {
                await Expect(Loc("#contents #btnMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#contents #btnMain" + i)).ToBeDisabledAsync();
            }
            // 編集（画面上部）・一覧へ戻る（画面下部）はフッタの外
            await Expect(Loc("#contents #btnEdit")).ToHaveAccessibleNameAsync("編集");
            if (editEnabled) await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
            else await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            await Expect(Loc("#contents #btnBack")).ToHaveAccessibleNameAsync("一覧へ戻る");
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnEdit")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons #btnBack")).ToHaveCountAsync(0);
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（規約：画面共通。#contents はフッタを含み、活性・非活性の確かめは非表示でも通るので、上の確かめでは外でも見えなくても通る）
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

        [Test, Basis("EV-ORD-201"), Basis("共通仕様 4 節（空値の表示）"), Basis("DEC-CMN-02"), Basis("DEC-CMN-03")]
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

        // ================================================================ 一覧からの遷移・一覧状態の復元（EV-ORD-106・206）

        [Test, Basis("EV-ORD-106"), Basis("SC-ORD-01-I06")]
        public async Task 一覧_受注IDを選ぶと詳細へ遷移する()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1));

            await OpenAndSearchAsync(k);
            await ClickOrderIdAsync(0);

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/OrdTf/Detail"));
            Assert.That(u.Query, Does.Contain("id=" + o));
        }

        [Test, Basis("EV-ORD-106"), Basis("EV-ORD-206"), Basis("EV-ORD-101"), Basis("画面遷移 F-2"), Basis("共通仕様 4 節（検索条件の保持）")]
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
            await FillAsync("#OrderDateFrom", "2198-01-06");
            await FillAsync("#OrderDateTo", "2198-02-14");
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
            await ClickAsync("#btnBack");

            // 戻った直後：条件・ページ・並べ替えが復元され、復元した条件で再検索される（x・y を含まない）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(e.ToString());
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("2198-01-06");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("2198-02-14");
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
            await ClickAsync("#btnBack");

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
            await ClickAsync("#btnBack");

            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectListAsync(Range(ids, 3, 1));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 3 件");
        }

        [Test, Basis("EV-ORD-101"), Basis("EV-ORD-206")]
        public async Task 一覧_詳細を直接開いて戻ると既定の一覧()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1));

            await OpenDetailAsync(o);   // このブラウザでは一覧を開いていない
            await ClickAsync("#btnBack");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateFrom")).ToHaveValueAsync("");
            await Expect(Loc("#OrderDateTo")).ToHaveValueAsync("");
            await Expect(Loc("#ShippedStatus option:checked")).ToHaveTextAsync("すべて");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync(new Regex(@"^1 / \d+ ページ$"));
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

        [Test, Basis("EV-ORD-107"), Basis("SC-ORD-01-B03"), Basis("決定 4")]
        public async Task 新規登録_一覧状態を保持して登録のURLへ遷移する()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenAndSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 3 ページ", "全 45 件");
            await Expect(Loc("#contents #btnNew")).ToHaveAccessibleNameAsync("新規登録");
            await Expect(Loc("#btnNew")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnNew")).ToHaveCountAsync(0);
            await page.ClickAsync("#btnNew");

            await Expect(page).ToHaveURLAsync(new Regex(@"/OrdTf/Edit\?"));
            Uri u = new Uri(page.Url);
            Assert.That(u.AbsolutePath, Is.EqualTo("/OrdTf/Edit"));
            Assert.That(u.Query, Does.Contain("mode=new"));
            Assert.That(u.Query, Does.Not.Contain("id="));

            await page.GotoAsync("/OrdTf/Back");
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 3 ページ", "全 45 件");
            await ExpectListAsync(Range(ids, 25, 6));
        }

        // ================================================================ 受注の削除（EV-ORD-203）

        [Test, Basis("EV-ORD-203"), Basis("共通仕様 4 節（削除の確認）")]
        public async Task 削除_確認を取り消すと何も起きない()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1));
            data.NewDetail(o, p, 10.00m, 1, 0f);
            acceptDialog = false;

            await OpenDetailAsync(o);
            await ClickAsync("#btnMain1");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.That(dialogs, Is.EqualTo(new List<string> { "受注 ID " + o + " を削除します。よろしいですか？" }));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("共通仕様 4 節（削除の確認・メッセージの区別）"), Basis("DEC-ORD-22"), Basis("規約：同時に当たるメッセージ")]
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
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            Assert.That(dialogs, Is.EqualTo(new List<string> { "受注 ID " + target + " を削除します。よろしいですか？" }));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + target + " を削除しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 3 ページ", "全 44 件");
            await ExpectListAsync(Range(ids, 24, 5));
            Assert.That(TestData.CountOrders(target), Is.EqualTo(0));
            Assert.That(TestData.CountDetails(target), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-203"), Basis("DEC-ORD-06"), Basis("DEC-ORD-02"), Basis("DEC-ORD-23"), Basis("規約：同時に当たるメッセージ")]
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
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectPageAsync("2 / 2 ページ", "全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + ids[0] + " を削除しました。"));
        }

        [Test, Basis("EV-ORD-203"), Basis("ERR-CONFLICT"), Basis("共通仕様 9.1 節"), Basis("EV-ORD-201"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_他の利用者が更新していたらERR_CONFLICTで最新を再表示する()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenDetailAsync(o);
            await Expect(Loc("#freight")).ToHaveTextAsync("5.00");
            TestData.BumpOrder(o, 99.00m);
            await ClickAsync("#btnMain1");

            // 1 回目：競合。詳細のまま、最新（送料 99.00）を再表示する
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(1));

            // 2 回目：保持する RowVersion も更新されているので削除できる
            await ClickAsync("#btnMain1");
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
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
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            // 保持された一覧状態で戻る（DEC-ORD-28）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        // ================================================================ 受注管理の直し（OrdTfRevise）
        // 仕様：docs/spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md の 3.2。

        private static readonly Regex Warning = new Regex(@"\btext-warning\b");

        [Test, Basis("EV-ORD-203"), Basis("ERR-BIZ"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("規約：同時に当たるメッセージ")]
        public async Task 削除_表示の後に出荷されていたらERR_BIZで詳細に留まる()
        {
            int p = data.NewProduct();
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1), freight: 5.00m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenDetailAsync(o);
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            TestData.SetShippedDate(o, new DateTime(2198, 3, 10));   // RowVersion は変えない
            await ClickAsync("#btnMain1");   // 確認ダイアログは承認する

            // 詳細のまま。出荷済の受注は削除できない
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow("出荷済の受注は削除できません。"));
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
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow("商品マスタに無い商品の明細があります。"));
        }

        // ================================================================ 受注管理のメッセージの重なり（OrdTfMessages）
        // 仕様：docs/spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md の 3.1・3.2。

        private const string MsgNone = "該当するデータがありません。";
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";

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

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-101"), Basis("DEC-ORD-17")]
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
            await ClickAsync("#btnMain1");   // 削除（確認は承認）

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を削除しました。"), InfoRow(MsgNone));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("1 / 1 ページ", "全 0 件");
            Assert.That(TestData.CountOrders(o), Is.EqualTo(0));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-28"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("EV-ORD-101"), Basis("DEC-ORD-17")]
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
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-78"), Basis("DEC-ORD-81"), Basis("DEC-ORD-73"), Basis("ERR-BIZ")]
        public async Task 削除_出荷済のERR_BIZと商品マスタに無い明細の警告が両方出る()
        {
            int o = NewOrderWithMissing();

            await OpenDetailAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing));
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            TestData.SetShippedDate(o, new DateTime(2198, 3, 10));   // RowVersion は変えない
            await ClickAsync("#btnMain1");   // 削除（確認は承認）

            // 詳細のまま最新（出荷済・削除と編集が非活性）。エラーが先、続いて警告
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/03/10");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow("出荷済の受注は削除できません。"), WarningRow(MsgMissing));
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
            await ClickAsync("#btnMain1");

            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), WarningRow(MsgMissing));
            Assert.That(TestData.CountOrders(o), Is.EqualTo(1));
        }

        // ================================================================ 受注管理の二重送信の防止（OrdTfDoubleSubmit）
        // 仕様：docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md の 4.3。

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

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-203")]
        public async Task 削除_送信中の2回目の送信は止める()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0], r = o[1];
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnMain1", posts);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
            Assert.That(TestData.CountOrders(r), Is.EqualTo(1));
        }

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-203")]
        public async Task 削除_承認すると送信され処理中ダイアログが出る()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0];
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await Expect(Loc("#orderList")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        [Test, Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止"), Basis("EV-ORD-203"), Basis("共通仕様 4 節（削除の確認）")]
        public async Task 削除_確認を取り消したら処理中ダイアログは出ず_その後に承認すると削除される()
        {
            int[] o = await OpenFirstOfTwoAsync();
            int t = o[0];
            List<string> cancelledPosts = DateInput.RecordPosts(page);
            acceptDialog = false;

            await page.ClickAsync("#btnMain1");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.That(dialogs, Is.EqualTo(new List<string> { "受注 ID " + t + " を削除します。よろしいですか？" }));
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            await DateInput.ExpectNoPostAsync(page, cancelledPosts);
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            Assert.That(TestData.CountOrders(t), Is.EqualTo(1));

            acceptDialog = true;
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await Expect(Loc("#orderList")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            Assert.That(posts.Count, Is.EqualTo(1));
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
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

        [Test, Basis("EV-ORD-103"), Basis("EV-ORD-206"), Basis("DEC-ORD-19"), Basis("画面遷移 F-2"), Basis("EV-ORD-106")]
        public async Task クリア_詳細から戻っても一覧はクリアした状態のまま()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);

            await OpenListAsync();
            Baseline b = await BaselineAsync();
            await SelectAsync("#CustomerID", k);
            await SearchAsync();
            await ExpectPageAsync("1 / 3 ページ", "全 45 件");
            await ClickAsync("#sortOrderID");
            await Expect(Cell(0, 0)).ToHaveTextAsync(ids[0].ToString());
            await ClickAsync("#btnPageNext");
            await ExpectPageAsync("2 / 3 ページ", "全 45 件");

            await ClearAsync();
            await ExpectBaselineAsync(b);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(b.Ids[0]);
            await ClickAsync("#btnBack");

            await ExpectInitialInputsAsync();
            await ExpectBaselineAsync(b);
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("DEC-CMN-17"), Basis("DEC-ORD-22"), Basis("EV-ORD-203"), Basis("EV-ORD-206"), Basis("EV-ORD-103")]
        public async Task クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 2, Start2198);
            int t = ids[1], r = ids[0];   // 一覧は受注日の降順なので、1 行目は ids[1]
            await OpenAndSearchAsync(k);
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + t + " を削除しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");

            await ClearAsync();

            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await ExpectInitialInputsAsync();
            await Expect(Rows).ToHaveCountAsync(20);
            await Expect(Cell(0, 0)).ToHaveTextAsync(r.ToString());
            await Expect(Loc("#pageNo")).ToHaveValueAsync("1");
            await Expect(Loc("#totalCount")).Not.ToHaveTextAsync("全 1 件");
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#OrderDateFromError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#OrderDateToError")).ToHaveTextAsync(Empty);
            Assert.That(TestData.CountOrders(t), Is.EqualTo(0));
        }

        // ================================================================ 戻ったときの知らせは、一覧での次の操作の後に消す（OrdTfTidy の B。DEC-CMN-17）
        // 仕様：docs/spec/test3-testfirst-OrdTfTidy-mvc-core-tests.md の 3 章。

        /// <summary>並べ替えの見出しのボタン（#sort + 列のキー）を押す</summary>
        private async Task SortAsync(string key)
        {
            await Expect(Loc("#sort" + key)).ToBeEnabledAsync();
            await page.ClickAsync("#sort" + key);
        }

        /// <summary>#pageNo に値を入れて Enter を押す</summary>
        private async Task GoPageAsync(string text)
        {
            await Expect(Loc("#pageNo")).ToBeVisibleAsync();
            await page.FillAsync("#pageNo", text);
            await page.PressAsync("#pageNo", "Enter");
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
            if (n > 20) await ExpectPageAsync("1 / 2 ページ", "全 " + n + " 件");   // 検索した結果の画面であること
            await ClickOrderIdAsync(0);
            await Expect(Loc("#orderId")).ToHaveTextAsync(t.ToString());
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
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

            await MarkOldPageAsync();
            await SearchAsync();
            await ExpectNewPageAsync();   // 応答の画面に替わるまで待つ（表示が操作の前と同じになる操作なので）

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
        // 仕様：docs/spec/test3-testfirst-OrdTfDetailCatchup-mvc-core-tests.md の 4 章。受注を消す仕掛けは DeleteRace（1.2・1.4）。

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、ERR-NOTFOUND で一覧へ戻った後の確かめ（CU-1・CU-2 共通）。
        /// check＝前へ：画面が保持するページ番号（hidden）を「前へ」で見る。復帰：Session に保持したページを、受注を足して詳細から復帰して見る
        /// </summary>
        private async Task ExpectLastPageReturnAsync(string k, List<int> ids, string check)
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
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
                // 手順 R：受注を 20 件足して（一覧の先頭に来る。総件数 60・3 ページ）、画面は 2 ページ目のまま詳細へ（GET。Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                await ClickOrderIdAsync(0);
                await Expect(Loc("#orderId")).ToHaveTextAsync(ids[20].ToString());
                await ClickAsync("#btnBack");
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
            TestData.DeleteOrder(ids[0]);
            await ClickOrderIdAsync(0);   // 詳細の読み込みが ERR-NOTFOUND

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
            await ClickAsync("#btnMain1");   // 確認は承認する

            await ExpectLastPageReturnAsync(k, ids, check);
        }

        /// <summary>
        /// 削除が B層で止まった後・詳細の読み直しの前に、受注が消えたときの一覧（CU-3・CU-4 共通）。
        /// K の受注 25 件の 2 ページ目の先頭（i = 5。明細 1 行）で、DeleteRace の仕掛けを組んで削除し、戻った一覧と、続けて開く詳細・一覧を確かめる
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
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            using (DeleteRace race = await DeleteRace.BeginAsync(ids[4], mode))
            {
                await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });   // 確認は承認する。応答は待たない
                await race.WaitForDeleteRequestAsync();
                await race.QueueRemovalAsync();
                await race.ReleaseAsync();
            }

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), expected);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await ExpectPageAsync("2 / 2 ページ", "全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));

            // 続けて：運んだ行が、次の詳細・戻った一覧に残らない（DEC-CMN-17）
            await OpenDetailAsync(ids[3]);
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[3].ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await ClickAsync("#btnBack");
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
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
    }
}
