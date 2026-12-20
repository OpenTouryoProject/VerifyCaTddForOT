//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfShipScreenTests
//* クラス日本語名  ：出荷ステータス更新ダイアログ（SC-ORD-04）の画面のテスト（E2E）
//*
//* 作成日時        ：2026/12/06
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/06  実装役            新規作成
//*  2026/12/07  実装役            確定・取消の仕掛けの例外の扱い（OrdTfShipHook）
//*  2026/12/08  実装役            仕掛けの部品を HookGuard にまとめた（OrdTfCleanup）
//*  2026/12/09  実装役            コメントの仕様の版を消した（OrdTfTidy。TESTING.md 37 行）
//*  2026/12/20  実装役            確定・取消の ERR-NOTFOUND で保持したページが残る形を足した（OrdTfShipNotFoundKept。KP-1〜KP-4）
//*  2026/12/21  実装役            確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で保持したページが残る形を足した（OrdTfShipReloadKept。RK-1・RK-2）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static MVC_Sample.E2ETests.ListPageReturn;
using static MVC_Sample.E2ETests.MessageRows;

namespace MVC_Sample.E2ETests
{
    /// <summary>
    /// 出荷ステータス更新ダイアログ（SC-ORD-04。一覧の B04・詳細の B03 から開く）の画面のテスト（MVC_Sample ＝ net48 ASP.NET MVC 5）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfShipCase13-mvc-tests.md の 4 章。
    /// B層で確かめること（検証の全項目・在庫の加減算の値の細部・複数の不足の列挙・版数）は繰り返さない。
    /// </summary>
    public class OrdTfShipScreenTests
    {
        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";
        private const string MsgShort = "在庫が不足しています：";
        private const string MsgCancelConfirm = "出荷を取り消し、在庫を戻します。よろしいですか？";
        private const string MsgBeforeOrder = "出荷日は受注日以降を指定してください。";
        private const string MsgNone = "該当するデータがありません。";
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);
        private static readonly DateTime Shipped0405 = new DateTime(2198, 4, 5);

        private static readonly Regex Danger = new Regex(@"\btext-danger\b");
        private static readonly Regex RowDanger = new Regex(@"\btable-danger\b");
        private static readonly Regex Empty = new Regex(@"^\s*$");
        private static readonly Regex NonEmpty = new Regex(@"\S");

        private IBrowserContext context;
        private IPage page;
        private TestData data;

        /// <summary>確認ダイアログのメッセージの記録</summary>
        private readonly List<string> dialogs = new List<string>();

        /// <summary>確認ダイアログを承認するか（false は取り消し）</summary>
        private bool acceptDialog = true;

        /// <summary>SH-54 の route：最初の POST だけを捕まえるための印</summary>
        private int routed;

        /// <summary>仕掛け（route）の中で起きた例外の控え（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>
        private readonly HookGuard hook = new HookGuard();

        [SetUp]
        public async Task SetUpAsync()
        {
            data = new TestData();
            dialogs.Clear();
            acceptDialog = true;
            routed = 0;
            hook.Reset();
            context = await AppHost.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = AppHost.BaseUrl });
            page = await context.NewPageAsync();
            page.SetDefaultTimeout(5000);
            // 初回のビューのコンパイル（再ビルドの直後）で、ナビゲーションは 5 秒を超えるので、長く待つ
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
            if (hook.Error != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hook.Error);
        }

        // ================================================================ 操作の部品
        // 要素が無いときに、操作が待ち続けて TimeoutException になるのではなく、Expect で落ちるように、操作の前に Expect で待つ。

        private ILocator Loc(string selector) { return page.Locator(selector); }

        private ILocator ListRows { get { return page.Locator("#orderList tbody tr"); } }

        private ILocator ListCell(int row, int col) { return ListRows.Nth(row).Locator("td").Nth(col); }

        /// <summary>受注 ID のリンクがある一覧の行</summary>
        private ILocator RowOf(int orderId)
        {
            return ListRows.Filter(new LocatorFilterOptions { Has = page.Locator("td:first-child a:text-is('" + orderId + "')") });
        }

        private ILocator StockRows { get { return page.Locator("#shipStockList tbody tr"); } }

        private ILocator StockRowOf(string productName)
        {
            return StockRows.Filter(new LocatorFilterOptions { HasText = productName });
        }

        private static string Today { get { return DateTime.Today.ToString("yyyy/MM/dd"); } }
        /// <summary>日付の入力欄（type="date"）の値の形（yyyy-MM-dd）</summary>
        private static string TodayIso { get { return DateTime.Today.ToString("yyyy-MM-dd"); } }

        private async Task SelectAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.SelectOptionAsync(selector, value);
        }

        /// <summary>入力して確定する（change を発火させる）</summary>
        private async Task SetAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.FillAsync(selector, value);
            await page.Locator(selector).BlurAsync();
        }

        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.ClickAsync(selector);
        }

        /// <summary>数値の入力欄の値（12.5 と 12.50 のどちらでもよい）に当たる正規表現</summary>
        private static Regex NumRe(decimal v)
        {
            string s = v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return s.Contains(".") ? new Regex("^" + Regex.Escape(s) + "0*$") : new Regex("^" + Regex.Escape(s) + @"(\.0+)?$");
        }

        /// <summary>顧客を選んで一覧を検索する</summary>
        private async Task ListSearchAsync(string customerId)
        {
            await page.GotoAsync("/OrdTf");
            await SelectAsync("#CustomerID", customerId);
            await ClickAsync("#btnMain1");
        }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/OrdTf/Detail?id=" + orderId); }

        /// <summary>一覧（顧客 K を検索）の o の行の出荷更新を押し、ダイアログが見えるのを待つ</summary>
        private async Task OpenFromListAsync(string customerId, int orderId)
        {
            await ListSearchAsync(customerId);
            await OpenRowDialogAsync(orderId);
        }

        private async Task OpenRowDialogAsync(int orderId)
        {
            ILocator btn = RowOf(orderId).Locator("button.btn-ship");
            await Expect(btn).ToBeEnabledAsync();
            await btn.ClickAsync();
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
        }

        /// <summary>詳細の出荷更新を押し、ダイアログが見えるのを待つ</summary>
        private async Task OpenFromDetailAsync(int orderId)
        {
            await OpenDetailAsync(orderId);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
        }

        /// <summary>出荷日（yyyy-MM-dd）・配送業者（null は変えない）・送料（null は変えない）を入れる。date が null なら変えない</summary>
        private async Task FillShipAsync(string date, int? shipVia, string freight)
        {
            if (date != null) await SetAsync("#shipShippedDate", date);
            if (shipVia.HasValue) await SelectAsync("#shipShipVia", shipVia.Value.ToString());
            if (freight != null) await SetAsync("#shipFreight", freight);
        }

        /// <summary>E2E の共通の受注 Es（受注日 2198/03/01・要求納期 2198/12/31・配送業者 S0・送料 12.50・明細 P1 数量 3・P2 数量 2）</summary>
        private sealed class Es
        {
            public string K;
            public int S0;
            public int S1;
            public int P1;
            public int P2;
            public int O;
        }

        private Es NewEs(int p1Stock = 10, int p2Stock = 5, DateTime? shippedDate = null, decimal freight = 12.50m)
        {
            Es e = new Es();
            e.K = data.NewCustomer('K');
            e.S0 = data.NewShipper(mark: 'A');
            e.S1 = data.NewShipper(mark: 'B');
            e.P1 = data.NewProduct(mark: 'A', unitsInStock: p1Stock);
            e.P2 = data.NewProduct(mark: 'B', unitsInStock: p2Stock);
            e.O = NewEsOrder(e, shippedDate, freight);
            return e;
        }

        private int NewEsOrder(Es e, DateTime? shippedDate, decimal freight)
        {
            int o = data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shippedDate: shippedDate, shipVia: e.S0, freight: freight,
                shipName: "N", shipAddress: "A", shipCity: "C", shipRegion: "R", shipPostalCode: "P", shipCountry: "Y");
            data.NewDetail(o, e.P1, 10.00m, 3, 0f);
            data.NewDetail(o, e.P2, 10.00m, 2, 0f);
            return o;
        }

        private async Task ExpectDialogClosedAsync()
        {
            await Expect(Loc("#shipDialog")).ToBeHiddenAsync();
        }

        /// <summary>元画面の共通メッセージ領域が、完了の情報 1 行だけ</summary>
        private async Task ExpectListMessageAsync(int orderId, string tail)
        {
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + orderId + " " + tail));
        }

        /// <summary>first が second より文書の順で前にある（どちらも 1 つ）</summary>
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

        // ================================================================ 4.1 一覧の B04・詳細の B03（EV-ORD-108・205）

        [Test, Basis("SC-ORD-01-I06"), Basis("SC-ORD-01-B04"), Basis("EV-ORD-108")]
        public async Task 一覧_操作列と出荷更新ボタン()
        {
            string k = data.NewCustomer('K');
            int a = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));
            int b = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2001, 1, 1));

            await ListSearchAsync(k);

            await Expect(Loc("#orderList thead th")).ToHaveCountAsync(10);
            await Expect(Loc("#orderList thead th").Nth(9)).ToHaveTextAsync("操作");
            await Expect(Loc("#orderList thead th").Nth(9).Locator("button, a, input")).ToHaveCountAsync(0);
            foreach (int o in new[] { a, b })
            {
                ILocator btn = RowOf(o).Locator("td").Nth(9).Locator("button.btn-ship");
                await Expect(btn).ToHaveCountAsync(1);
                await Expect(btn).ToHaveAttributeAsync("type", "button");
                await Expect(btn).ToHaveTextAsync("出荷更新");
                await Expect(btn).ToBeEnabledAsync();
            }
        }

        [Test, Basis("SC-ORD-01-B04"), Basis("ORD-T2"), Basis("DEC-ORD-50")]
        public async Task 一覧_出荷済の行は出荷変更()
        {
            string k = data.NewCustomer('K');
            int c = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shippedDate: new DateTime(2198, 3, 5));
            int d = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 3, 1), shippedDate: new DateTime(2198, 3, 5));

            await ListSearchAsync(k);

            foreach (int o in new[] { c, d })
            {
                ILocator btn = RowOf(o).Locator("button.btn-ship");
                await Expect(btn).ToHaveCountAsync(1);
                await Expect(btn).ToHaveTextAsync("出荷変更");
                await Expect(btn).ToBeEnabledAsync();
            }
        }

        [Test, Basis("EV-ORD-108")]
        public async Task 一覧_出荷更新は行ごとに対象が違う()
        {
            string k = data.NewCustomer('K');
            int a = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));
            int b = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));

            await ListSearchAsync(k);
            await OpenRowDialogAsync(b);

            await Expect(Loc("#shipOrderId")).ToHaveTextAsync(b.ToString());
            await Expect(Loc("#shipOrderId")).Not.ToHaveTextAsync(a.ToString());
        }

        [Test, Basis("EV-ORD-108"), Basis("F-5"), Basis("規約：画面共通")]
        public async Task 一覧_出荷更新で元画面の上に重ねて表示される()
        {
            Es e = NewEs();

            await ListSearchAsync(e.K);
            await Expect(RowOf(e.O)).ToBeVisibleAsync();   // 検索の結果の画面を待つ
            string pathBefore = new Uri(page.Url).AbsolutePath;   // 検索の後のパス。開いても変わらない
            await OpenRowDialogAsync(e.O);

            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(new Uri(page.Url).AbsolutePath, Is.EqualTo(pathBefore), "開く前と同じ URL");
            await Expect(Loc("#orderList")).ToHaveCountAsync(1);
            await Expect(RowOf(e.O)).ToBeVisibleAsync();
            await Expect(Loc("#btnMain1")).ToHaveAccessibleNameAsync("検索");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            for (int i = 2; i <= 5; i++) await Expect(Loc("#btnMain" + i)).ToBeDisabledAsync();
            foreach (string id in new[] { "#shipMain1", "#shipMain2", "#shipMain3", "#shipMain4", "#shipMain5", "#btnShipClose" })
            {
                await Expect(Loc("#footer-buttons " + id)).ToHaveCountAsync(0);
                await Expect(Loc("#shipDialog " + id)).ToHaveCountAsync(1);
            }
            for (int i = 3; i <= 5; i++)
            {
                await Expect(Loc("#shipMain" + i)).ToBeVisibleAsync();
                await Expect(Loc("#shipMain" + i)).ToBeDisabledAsync();
            }
            // 1・2 は見える（2 は未出荷なので非活性でも見える。ToBeDisabledAsync は非表示でも通る）
            for (int i = 1; i <= 2; i++)
                await Expect(Loc("#shipDialog #shipMain" + i)).ToBeVisibleAsync();
        }

        [TestCase(false)]
        [TestCase(true)]
        [Basis("SC-ORD-02-B03"), Basis("EV-ORD-205")]
        public async Task 詳細_出荷更新ボタン(bool shipped)
        {
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shippedDate: shipped ? new DateTime(2198, 4, 5) : (DateTime?)null);

            await OpenDetailAsync(o);

            await Expect(Loc("#contents #btnShip")).ToHaveAccessibleNameAsync("出荷更新");
            await Expect(Loc("#btnShip")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnShip")).ToHaveCountAsync(0);
            await ExpectBeforeAsync("#btnShip", "#detailList");
            if (shipped) await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            else await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
        }

        [Test, Basis("EV-ORD-205"), Basis("F-5"), Basis("規約：画面共通")]
        public async Task 詳細_出荷更新で元画面の上に重ねて表示される()
        {
            Es e = NewEs();

            await OpenFromDetailAsync(e.O);

            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(new Uri(page.Url).AbsolutePath, Is.EqualTo("/OrdTf/Detail"));
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(Loc("#detailList")).ToHaveCountAsync(1);
            await Expect(Loc("#btnMain1")).ToHaveAccessibleNameAsync("削除");
            foreach (string id in new[] { "#shipMain1", "#shipMain2", "#shipMain3", "#shipMain4", "#shipMain5", "#btnShipClose" })
            {
                await Expect(Loc("#footer-buttons " + id)).ToHaveCountAsync(0);
                await Expect(Loc("#shipDialog " + id)).ToHaveCountAsync(1);
            }
        }

        // ================================================================ 4.2 表示（EV-ORD-401）

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I01"), Basis("SC-ORD-04-I08"), Basis("SC-ORD-04-B01"), Basis("規約：画面共通")]
        public async Task 表示_未出荷()
        {
            Es e = NewEs(10, 1);

            await OpenFromListAsync(e.K, e.O);

            await Expect(Loc("#shipOrderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(Loc("#shipCustomerName")).ToHaveTextAsync(data.CustomerNames[e.K]);
            await Expect(Loc("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#shipRequiredDate")).ToHaveTextAsync("2198/12/31");
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(Loc("#shipShipVia")).ToHaveValueAsync(e.S0.ToString());
            await Expect(Loc("#shipFreight")).ToHaveValueAsync(NumRe(12.5m));
            await Expect(StockRows).ToHaveCountAsync(2);
            ILocator r1 = StockRowOf(data.ProductNames[e.P1]);
            ILocator r2 = StockRowOf(data.ProductNames[e.P2]);
            await Expect(r1.Locator(".ship-qty")).ToHaveTextAsync("3");
            await Expect(r1.Locator(".ship-stock")).ToHaveTextAsync("10");
            await Expect(r1).Not.ToHaveClassAsync(RowDanger);
            await Expect(r2.Locator(".ship-qty")).ToHaveTextAsync("2");
            await Expect(r2.Locator(".ship-stock")).ToHaveTextAsync("1");
            await Expect(r2).ToHaveClassAsync(RowDanger);
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(Loc("#shipMain1")).ToBeEnabledAsync();
            await Expect(Loc("#shipMain2")).ToBeDisabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(Loc("#shipMain" + i)).ToBeDisabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(Loc("#shipMain" + i)).ToBeVisibleAsync();
            await Expect(Loc("#btnShipClose")).ToBeEnabledAsync();
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-401")]
        public async Task 表示_未出荷で配送業者が未設定なら未選択()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));
            data.NewDetail(o, data.NewProduct(unitsInStock: 5), 10.00m, 1, 0f);

            await OpenFromListAsync(k, o);

            await Expect(Loc("#shipShipVia")).ToHaveValueAsync("");
        }

        [Test, Basis("EV-ORD-401"), Basis("選択肢の構築"), Basis("SC-ORD-04-I06")]
        public async Task 表示_配送業者の選択肢()
        {
            // ShipperID の昇順と会社名の昇順が逆：s1 は ID が小さく会社名が大きい
            int s1 = data.NewShipper(mark: 'Z');
            int s2 = data.NewShipper(mark: 'A');
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));

            await OpenFromListAsync(k, o);

            ILocator opts = Loc("#shipShipVia option");
            await Expect(opts.First).ToHaveAttributeAsync("value", "");
            await Expect(opts.First).ToHaveTextAsync(Empty);
            await Expect(opts.Filter(new LocatorFilterOptions { HasText = data.ShipperNames[s1] })).ToHaveCountAsync(1);
            IReadOnlyList<string> texts = await opts.AllInnerTextsAsync();
            int i1 = texts.ToList().IndexOf(data.ShipperNames[s1]);
            int i2 = texts.ToList().IndexOf(data.ShipperNames[s2]);
            Assert.That(i1, Is.GreaterThan(0));
            Assert.That(i2, Is.GreaterThan(0));
            Assert.That(i2, Is.LessThan(i1), "会社名の昇順（s2 が s1 より前）");
        }

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I08"), Basis("SC-ORD-04-B01"), Basis("SC-ORD-04-B02")]
        public async Task 表示_出荷済()
        {
            string k = data.NewCustomer('K');
            int s0 = data.NewShipper(mark: 'A');
            int p = data.NewProduct(unitsInStock: 5);
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 4, 1),
                shippedDate: Shipped0405, shipVia: s0, freight: 7.25m);
            data.NewDetail(o, p, 10.00m, 1, 0f);

            await OpenFromListAsync(k, o);

            await Expect(Loc("#shipStatus")).ToHaveTextAsync("納期遅延");
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync("2198-04-05");
            await Expect(Loc("#shipShipVia")).ToHaveValueAsync(s0.ToString());
            await Expect(Loc("#shipFreight")).ToHaveValueAsync(NumRe(7.25m));
            await Expect(Loc("#shipStockList")).ToBeHiddenAsync();
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await Expect(Loc("#shipMain1")).ToBeEnabledAsync();
            await Expect(Loc("#shipMain2")).ToHaveAccessibleNameAsync("出荷取消");
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(Loc("#shipMain" + i)).ToBeDisabledAsync();
        }

        [Test, Basis("EV-ORD-401"), Basis("状況の判定")]
        public async Task 表示_出荷済で納期内は出荷済()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shippedDate: new DateTime(2198, 3, 5));

            await OpenFromListAsync(k, o);

            await Expect(Loc("#shipStatus")).ToHaveTextAsync("出荷済");
        }

        [Test, Basis("EV-ORD-205"), Basis("EV-ORD-401")]
        public async Task 表示_詳細から開いても同じ内容()
        {
            Es e = NewEs(10, 1);

            await OpenFromDetailAsync(e.O);

            await Expect(Loc("#shipOrderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(Loc("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(StockRows).ToHaveCountAsync(2);
            await Expect(StockRowOf(data.ProductNames[e.P1])).Not.ToHaveClassAsync(RowDanger);
            await Expect(StockRowOf(data.ProductNames[e.P2])).ToHaveClassAsync(RowDanger);
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(Loc("#shipMain2")).ToBeDisabledAsync();
        }

        [Test, Basis("共通仕様 4 節（必須項目は表示名の末尾に「＊」）"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07")]
        public async Task 表示_必須の印()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);

            await Expect(Loc("label[for=shipShippedDate]")).ToHaveTextAsync("出荷日＊");
            await Expect(Loc("label[for=shipShipVia]")).ToHaveTextAsync("配送業者＊");
            await Expect(Loc("label[for=shipFreight]")).ToHaveTextAsync("送料");
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 表示_出荷日の入力欄はdate型()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);

            await Expect(Loc("#shipShippedDate")).ToHaveAttributeAsync("type", "date");
        }

        [Test, Basis("EV-ORD-401"), Basis("DEC-ORD-77"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("DEC-ORD-79")]
        public async Task 表示_商品マスタに無い明細は内訳に出て強調しない()
        {
            string k = data.NewCustomer('K');
            int s0 = data.NewShipper(mark: 'A');
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int p1 = data.NewProduct(mark: 'A', unitsInStock: 10);
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shipVia: s0, freight: 12.50m);
            data.NewDetail(o, p1, 10.00m, 3, 0f);   // P1・Zb・Za の順に登録する
            data.NewDetail(o, zb, 10.00m, 2, 0f);
            data.NewDetail(o, za, 10.00m, 5, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            await OpenFromListAsync(k, o);

            await Expect(StockRows).ToHaveCountAsync(3);
            await Expect(StockRows.Nth(0).Locator(".ship-product")).ToHaveTextAsync(data.ProductNames[p1]);
            await Expect(StockRows.Nth(1).Locator(".ship-product")).ToHaveTextAsync("（商品マスタに無い：ID " + za + "）");
            await Expect(StockRows.Nth(1).Locator(".ship-qty")).ToHaveTextAsync("5");
            await Expect(StockRows.Nth(1).Locator(".ship-stock")).ToHaveTextAsync(Empty);
            await Expect(StockRows.Nth(1)).Not.ToHaveClassAsync(RowDanger);
            await Expect(StockRows.Nth(2).Locator(".ship-product")).ToHaveTextAsync("（商品マスタに無い：ID " + zb + "）");
            await Expect(StockRows.Nth(2).Locator(".ship-qty")).ToHaveTextAsync("2");
            await Expect(StockRows.Nth(2).Locator(".ship-stock")).ToHaveTextAsync(Empty);
            await Expect(StockRows.Nth(2)).Not.ToHaveClassAsync(RowDanger);
            await Expect(Loc("#shipMain1")).ToBeEnabledAsync();
            // #shipMessage は期待にしない（出荷ダイアログに警告を出すかは DEC-ORD-79：定めない）
        }

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 表示_消された受注は一覧へERR_NOTFOUND_一覧から()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await ListSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            int target = ids[4];   // 2 ページ目の先頭（i = 5）
            await Expect(RowOf(target)).ToBeVisibleAsync();
            TestData.DeleteOrder(target);
            await Expect(RowOf(target).Locator("button.btn-ship")).ToBeEnabledAsync();
            await RowOf(target).Locator("button.btn-ship").ClickAsync();

            await Expect(Loc("#shipDialog")).ToBeHiddenAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 24 件");
            await Expect(ListRows).ToHaveCountAsync(4);
        }

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await ListSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await ListCell(0, 0).Locator("a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await Expect(Loc("#btnShip")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[4]);
            await Loc("#btnShip").ClickAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 24 件");
            await Expect(ListRows).ToHaveCountAsync(4);
        }

        [Test, Basis("対象の仕様 OrdTfShipCase13「画面の出力」（仕様の ID は無い）"), Basis("QUALITY.md 4 節（Web のセキュリティ）")]
        public async Task 表示_DBの文字列と入力の文字列はエンコードして出す()
        {
            string g = Guid.NewGuid().ToString("N").Substring(0, 8);
            string kName = "<s>K</s>&amp;" + g, sName = "<i>Sh</i>&amp;" + g, p1Name = "<u>P1</u>&amp;" + g, p2Name = "<b>P2</b>" + g;
            string k = data.NewCustomer('K', companyName: kName);
            int s = data.NewShipper(name: sName);
            int p1 = data.NewProduct(name: p1Name, unitsInStock: 10);
            int p2 = data.NewProduct(name: p2Name, unitsInStock: 1);
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31),
                shipVia: s, freight: 12.50m, shipName: "N", shipAddress: "A", shipCity: "C", shipRegion: "R", shipPostalCode: "P", shipCountry: "Y");
            data.NewDetail(o, p1, 10.00m, 3, 0f);
            data.NewDetail(o, p2, 10.00m, 2, 0f);

            await OpenFromListAsync(k, o);

            await Expect(Loc("#shipCustomerName")).ToHaveTextAsync(kName);
            await Expect(Loc("#shipCustomerName *")).ToHaveCountAsync(0);
            await Expect(Loc("#shipShipVia option:checked")).ToHaveTextAsync(sName);
            await Expect(Loc("#shipShipVia option *")).ToHaveCountAsync(0);
            await Expect(StockRowOf(p1Name).Locator(".ship-product")).ToHaveTextAsync(p1Name);
            await Expect(StockRowOf(p2Name).Locator(".ship-product")).ToHaveTextAsync(p2Name);
            await Expect(Loc("#shipStockList u, #shipStockList b")).ToHaveCountAsync(0);

            await FillShipAsync("2198-05-01", null, "<em>y</em>");
            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipFreightError em")).ToHaveCountAsync(0);
            await Expect(Loc("#shipFreight")).ToHaveValueAsync("<em>y</em>");
            await Expect(Loc("#shipFreight").Locator("xpath=..").Locator("em")).ToHaveCountAsync(0);

            await FillShipAsync(null, null, "5");
            await ClickAsync("#shipMain1");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgShort + p2Name));
            await Expect(Loc("#shipMessage b")).ToHaveCountAsync(0);
        }

        // ================================================================ 4.3 確定（EV-ORD-402）

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("OD-T5"), Basis("DEC-ORD-55"), Basis("規約：同時に当たるメッセージ"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 確定_未出荷から確定して一覧へ戻る()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            Assert.That(dialogs, Is.Empty, "確定では確認ダイアログを出さない");
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            ILocator row = RowOf(e.O);
            await Expect(row.Locator("td").Nth(5)).ToHaveTextAsync("2198/05/01");
            await Expect(row.Locator("td").Nth(6)).ToHaveTextAsync(data.ShipperNames[e.S1]);
            await Expect(row.Locator("td").Nth(7)).ToHaveTextAsync("70.00");
            await Expect(row.Locator("td").Nth(8)).ToHaveTextAsync("出荷済");
            await Expect(row.Locator("button.btn-ship")).ToHaveTextAsync("出荷変更");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.ShipVia, Is.EqualTo(e.S1));
            Assert.That(db.Freight, Is.EqualTo(20.00m));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-402 手順 9")]
        public async Task 確定_成功の後に再読み込みしても二重に確定しない()
        {
            Es e = NewEs();
            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");
            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");

            await page.ReloadAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
            Assert.That(TestData.GetOrder(e.O).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_詳細から確定すると詳細が最新になる()
        {
            Es e = NewEs();

            await OpenFromDetailAsync(e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/05/01");
            await Expect(Loc("#shipperName")).ToHaveTextAsync(data.ShipperNames[e.S1]);
            await Expect(Loc("#freight")).ToHaveTextAsync("20.00");
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
        }

        [Test, Basis("EV-ORD-205"), Basis("EV-ORD-203"), Basis("DEC-ORD-78")]
        public async Task 確定_詳細から確定すると削除は非活性になる()
        {
            Es e = NewEs();
            await OpenFromDetailAsync(e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");
            await ExpectDialogClosedAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/05/01");

            // 出荷済の受注は削除できない（DEC-ORD-78）：削除と編集が非活性
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-VALIDATION"), Basis("VAL-REQUIRED"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        public async Task 確定_検証エラーはダイアログに留まり項目の直下に出る()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("", null, "-1");
            await SelectAsync("#shipShipVia", "");
            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipShipViaError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipFreight")).ToHaveValueAsync("-1");
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync("");
            await Expect(Loc("#shipShipVia")).ToHaveValueAsync("");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [TestCase("-1")]
        [TestCase("abc")]
        [Basis("VAL-NUMERIC"), Basis("DEC-CMN-05"), Basis("DEC-ORD-56")]
        public async Task 確定_送料の不正値(string freight)
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-05-01", null, freight);
            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-ORD-57")]
        public async Task 確定_出荷日が受注日より前は出荷日の直下()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-02-28", null, null);
            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(MsgBeforeOrder);
            await Expect(Loc("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
        }

        [Test, Basis("EV-ORD-402"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_検証エラーの後に直せば確定できる()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("", null, null);
            await ClickAsync("#shipMain1");
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
        }

        [Test, Basis("ERR-VALIDATION"), Basis("共通仕様 4 節（項目単位のエラーは該当入力項目の直下）"), Basis("DEC-CMN-05")]
        public async Task 確定_直した項目のエラーは消える()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("", null, "-1");
            await ClickAsync("#shipMain1");
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(Empty);

            await FillShipAsync("2198-05-01", null, null);   // 送料は -1 のまま
            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);

            await FillShipAsync(null, null, "20");
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.Freight, Is.EqualTo(20.00m));
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("VAL-DATE"), Basis("DEC-CMN-05"), Basis("DEC-ORD-56"), Basis("DEC-CMN-14")]
        public async Task 確定_出荷日の入力途中は形式の違反として扱い確定しない()
        {
            Es e = NewEs();
            await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(page, "#shipShippedDate");   // 入力途中の値
            List<string> posts = DateInput.RecordPosts(page);

            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            Assert.That(await DateInput.IsBadInputAsync(page, "#shipShippedDate"), Is.True, "入力途中のまま");
            await DateInput.ExpectNoPostAsync(page, posts);   // 送信を止めている（必須エラーでの拒否と区別する）
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [Test, Basis("規約：日付の入力（止めたときは送信の処理を呼ばない。cmn-framework.md「画面共通」）"), Basis("EV-ORD-402")]
        public async Task 確定_入力途中で止めた後に直せば確定できる()
        {
            Es e = NewEs();
            await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(page, "#shipShippedDate");

            await ClickAsync("#shipMain1");
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await SubmitGuard.ExpectNoProgressDialogAsync(page);   // 止めたとき、送信の処理を呼んでいない（処理中ダイアログ・マスクが無い）

            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-402"), Basis("PRD-T5"), Basis("ERR-BIZ"), Basis("DEC-ORD-54"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_在庫不足はダイアログに留まりエラーを出す()
        {
            Es e = NewEs(10, 1);

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgShort + data.ProductNames[e.P2]));
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipStockList")).ToBeVisibleAsync();
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync("2198-05-01");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(1));

            TestData.SetUnitsInStock(e.P2, 5);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("共通仕様 7 節（最新データを再表示）"), Basis("DEC-ORD-53"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_競合は最新を再表示する()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            TestData.BumpOrder(e.O, 99m);
            await FillShipAsync("2198-05-01", null, "20");
            await ClickAsync("#shipMain1");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgConflict));
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipFreight")).ToHaveValueAsync(NumRe(99m));
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.Freight, Is.EqualTo(99.00m));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));

            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.RowVersion, Is.EqualTo(3));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("OD-T5"), Basis("DEC-ORD-53"), Basis("DEC-ORD-60"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_他の利用者が先に出荷確定したら出荷済として再表示する()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            TestData.ShipOrder(e.O);
            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgConflict));
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipStatus")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            await Expect(Loc("#shipStockList")).ToBeHiddenAsync();
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            Assert.That(TestData.GetOrder(e.O).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_消されていたら一覧へERR_NOTFOUND()
        {
            Es e = NewEs();
            int o2 = data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));

            await OpenFromListAsync(e.K, e.O);
            TestData.DeleteOrder(e.O);
            await FillShipAsync("2198-05-01", null, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(e.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(e.O)).ToHaveCountAsync(0);
            await Expect(RowOf(o2)).ToHaveCountAsync(1);
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [Test, Basis("EV-ORD-402"), Basis("SC-ORD-04-B01")]
        public async Task 確定_出荷済の情報を更新する()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await FillShipAsync("2198-04-10", e.S1, "30");
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 4, 10)));
            Assert.That(db.ShipVia, Is.EqualTo(e.S1));
            Assert.That(db.Freight, Is.EqualTo(30.00m));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-108"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-23"), Basis("DEC-CMN-02")]
        public async Task 確定_一覧状態を保って一覧へ戻る()
        {
            string k = data.NewCustomer('K');
            int s0 = data.NewShipper(mark: 'A');
            int p = data.NewProduct(mark: 'P', unitsInStock: 10);
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);
            int target = ids[4];   // 2 ページ目の先頭（i = 5）
            data.NewDetail(target, p, 10.00m, 1, 0f);

            await ListSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await OpenRowDialogAsync(target);
            await FillShipAsync("2198-05-01", s0, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 25 件");
            await Expect(ListRows).ToHaveCountAsync(5);
            await Expect(RowOf(target).Locator("td").Nth(5)).ToHaveTextAsync("2198/05/01");
            Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(9));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-CMN-10"), Basis("DEC-ORD-55"), Basis("DEC-ORD-51"), Basis("EV-ORD-402"), Basis("EV-ORD-101"), Basis("DEC-ORD-17")]
        public async Task 確定_一覧から確定すると完了と0件の知らせが両方出る()
        {
            Es e = NewEs();

            await ListSearchAsync(e.K);
            await SelectAsync("#ShippedStatus", "未出荷");
            await ClickAsync("#btnMain1");
            await Expect(ListRows).ToHaveCountAsync(1);
            await OpenRowDialogAsync(e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");

            // 未出荷の絞り込みのまま再検索されて 0 件（O は出荷済になった）
            await ExpectDialogClosedAsync();
            await Expect(Loc("#ShippedStatus")).ToHaveValueAsync("未出荷");
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + e.O + " の出荷情報を更新しました。"), InfoRow(MsgNone));
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 0 件");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Not.Null);
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-55"), Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("DEC-ORD-77"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82")]
        public async Task 確定_詳細から確定すると完了の情報と商品マスタに無い明細の警告が両方出る()
        {
            Es e = NewEs();
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            data.NewDetail(e.O, z, 100.00m, 1, 0f);
            data.DeleteProduct(z);   // 商品マスタに無い明細

            await OpenFromDetailAsync(e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing), InfoRow("受注 ID " + e.O + " の出荷情報を更新しました。"));
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("VAL-DATE"), Basis("DEC-ORD-56"), Basis("DEC-CMN-05")]
        public async Task 確定_出荷日の5桁の年は形式の違反として扱い確定しない()
        {
            Es e = NewEs();
            await OpenFromListAsync(e.K, e.O);
            await Expect(Loc("#shipShippedDate")).ToBeVisibleAsync();
            try { await page.FillAsync("#shipShippedDate", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await page.EvalOnSelectorAsync("#shipShippedDate",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await page.InputValueAsync("#shipShippedDate"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");

            await ClickAsync("#shipMain1");

            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-58"), Basis("DEC-ORD-56"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 確定_出荷日の上端9999_12_31は通る()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("9999-12-31", null, null);
            await ClickAsync("#shipMain1");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(9999, 12, 31)));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        // ================================================================ 4.4 取消（EV-ORD-403）

        [Test, Basis("EV-ORD-403"), Basis("OD-T5"), Basis("DEC-ORD-55"), Basis("規約：同時に当たるメッセージ")]
        public async Task 取消_確認して承認すると未出荷に戻る()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            await ClickAsync("#shipMain2");

            await ExpectDialogClosedAsync();
            Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }));
            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            ILocator row = RowOf(e.O);
            await Expect(row.Locator("td").Nth(5)).ToHaveTextAsync(Empty);
            await Expect(row.Locator("td").Nth(6)).ToHaveTextAsync(data.ShipperNames[e.S0]);
            await Expect(row.Locator("td").Nth(8)).ToHaveTextAsync("未出荷");
            await Expect(row.Locator("button.btn-ship")).ToHaveTextAsync("出荷更新");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.ShipVia, Is.EqualTo(e.S0));
            Assert.That(db.Freight, Is.EqualTo(7.25m));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [Test, Basis("EV-ORD-403")]
        public async Task 取消_確認を取り消すと何もしない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            acceptDialog = false;

            await OpenFromListAsync(e.K, e.O);
            await ClickAsync("#shipMain2");

            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }));
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(Shipped0405));
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-403 手順 9")]
        public async Task 取消_成功の後に再読み込みしても二重に戻さない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            await OpenFromListAsync(e.K, e.O);
            await ClickAsync("#shipMain2");
            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");

            await page.ReloadAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            Assert.That(TestData.GetOrder(e.O).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("規約：同時に当たるメッセージ")]
        public async Task 取消_詳細から取り消すと詳細が最新になる()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromDetailAsync(e.O);
            await ClickAsync("#shipMain2");

            await ExpectDialogClosedAsync();
            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Empty);
            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-203"), Basis("DEC-ORD-78"), Basis("DEC-ORD-22")]
        public async Task 取消_詳細から取り消した後の削除は競合しない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromDetailAsync(e.O);
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();   // 出荷済は削除できない
            await ClickAsync("#shipMain2");   // 取消（確認は承認）
            await ExpectDialogClosedAsync();
            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            await ClickAsync("#btnMain1");   // 削除（確認は承認）

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectListMessageAsync(e.O, "を削除しました。");   // ERR-CONFLICT にならない
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53"), Basis("規約：同時に当たるメッセージ")]
        public async Task 取消_競合は最新を再表示する()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            TestData.BumpOrder(e.O, 99m);
            await ClickAsync("#shipMain2");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgConflict));
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipFreight")).ToHaveValueAsync(NumRe(99m));
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(Shipped0405));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 取消_消されていたら一覧へERR_NOTFOUND()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            int o2 = NewEsOrder(e, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            TestData.DeleteOrder(e.O);
            await ClickAsync("#shipMain2");

            await ExpectDialogClosedAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(e.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(o2)).ToHaveCountAsync(1);
        }

        [TestCase("確定")]
        [TestCase("取消")]
        [Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53"), Basis("DEC-ORD-60"), Basis("OD-T5")]
        public async Task 確定_取消_他の利用者が先に出荷を取り消したら未出荷として再表示し在庫を二重に動かさない(string operation)
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            TestData.UnshipOrder(e.O);   // ShippedDate = NULL・RowVersion + 1・在庫を戻す（P1 = 10・P2 = 5）
            if (operation == "確定") await ClickAsync("#shipMain1");
            else await ClickAsync("#shipMain2");

            await ExpectRowsAsync(Loc("#shipMessage"), ErrorRow(MsgConflict));
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#shipMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(Loc("#shipMain2")).ToBeDisabledAsync();
            await Expect(Loc("#shipStockList")).ToBeVisibleAsync();
            await Expect(StockRows).ToHaveCountAsync(2);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10), "引いていない・二重に戻していない");
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5), "引いていない・二重に戻していない");
        }

        [Test, Basis("規約：画面共通（日付の入力。決定のレポートの決定 1 で、取消は止める送信に当たらないと読んだ）"), Basis("EV-ORD-403"), Basis("OD-T5"), Basis("DEC-ORD-55")]
        public async Task 取消_出荷日が入力途中でも確認して取り消せる()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(page, "#shipShippedDate");
            await ClickAsync("#shipMain2");

            await ExpectDialogClosedAsync();
            Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }), "入力途中でも確認が出る（止められない）");
            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        // ================================================================ 4.5 閉じる（EV-ORD-404）

        [Test, Basis("EV-ORD-404"), Basis("F-5"), Basis("EV-ORD-108")]
        public async Task 閉じる_一覧は変更がなくても再読み込みする()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("62.50");
            TestData.BumpOrder(e.O, 99m);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("149.00");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(dialogs, Is.Empty, "閉じるでは確認ダイアログを出さない");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("DEC-ORD-78")]
        public async Task 閉じる_詳細は再読み込みする()
        {
            Es e = NewEs();

            await OpenFromDetailAsync(e.O);
            TestData.ShipOrder(e.O);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Today);
            await Expect(Loc("#status")).Not.ToHaveTextAsync("未出荷");
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();   // 出荷済の受注は削除できない（DEC-ORD-78）
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("EV-ORD-203"), Basis("DEC-ORD-22")]
        public async Task 閉じる_詳細の再読み込みの後の削除は競合しない()
        {
            Es e = NewEs();

            await OpenFromDetailAsync(e.O);
            TestData.BumpOrder(e.O, 99.00m);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");   // 再読み込みされた
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            await ClickAsync("#btnMain1");   // 削除（確認は承認）

            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectListMessageAsync(e.O, "を削除しました。");
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-404"), Basis("F-5"), Basis("DEC-ORD-51"), Basis("DEC-ORD-16")]
        public async Task 閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする()
        {
            string k = data.NewCustomer('K');
            data.NewOrdersSequence(k, 25, Start2198);

            await ListSearchAsync(k);
            await ClickAsync("#sortOrderID");
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(ListRows).ToHaveCountAsync(5);
            List<string> before = new List<string>();
            for (int i = 0; i < 5; i++) before.Add(await ListCell(i, 0).InnerTextAsync());
            string sortBefore = await Loc("#orderList thead th").First.GetAttributeAsync("aria-sort");
            await Expect(ListRows.Nth(0).Locator("button.btn-ship")).ToBeEnabledAsync();
            await ListRows.Nth(0).Locator("button.btn-ship").ClickAsync();
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 25 件");
            await Expect(ListRows).ToHaveCountAsync(5);
            for (int i = 0; i < 5; i++) await Expect(ListCell(i, 0)).ToHaveTextAsync(before[i]);
            Assert.That(await Loc("#orderList thead th").First.GetAttributeAsync("aria-sort"), Is.EqualTo(sortBefore));
        }

        [Test, Basis("EV-ORD-108"), Basis("EV-ORD-404"), Basis("DEC-ORD-51")]
        public async Task 閉じる_出荷状況で絞った一覧は同じ条件で再検索する()
        {
            string k = data.NewCustomer('K');
            int a = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));
            int b = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));
            int c = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 3), requiredDate: new DateTime(2198, 12, 31));

            await page.GotoAsync("/OrdTf");
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#ShippedStatus", "未出荷");
            await ClickAsync("#btnMain1");
            await Expect(ListRows).ToHaveCountAsync(3);
            await OpenRowDialogAsync(a);
            TestData.ShipOrder(a);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(ListRows).ToHaveCountAsync(2);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(RowOf(a)).ToHaveCountAsync(0);
            await Expect(RowOf(b)).ToHaveCountAsync(1);
            await Expect(RowOf(c)).ToHaveCountAsync(1);
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-401"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I07")]
        public async Task 閉じる_入力は破棄され開き直すと初期値()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("", null, "-1");
            await ClickAsync("#shipMain1");   // 検証エラー
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await FillShipAsync("2198-05-01", null, "99");
            await ClickAsync("#btnShipClose");
            await ExpectDialogClosedAsync();

            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.Freight, Is.EqualTo(12.50m));
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));

            await OpenRowDialogAsync(e.O);
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(Loc("#shipFreight")).ToHaveValueAsync(NumRe(12.5m));
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipFreightError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#shipMessage")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-404"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("DEC-CMN-14")]
        public async Task 閉じる_日付が入力途中でも確認なしで閉じて入力を捨てる()
        {
            Es e = NewEs();

            await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(page, "#shipShippedDate");
            TestData.BumpOrder(e.O, 99m);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();   // 閉じるが止められない
            Assert.That(dialogs, Is.Empty, "閉じるは確認を出さない");
            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("149.00");   // 再読み込みされた
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));

            await OpenRowDialogAsync(e.O);
            await Expect(Loc("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            Assert.That(await DateInput.IsBadInputAsync(page, "#shipShippedDate"), Is.False, "開き直すと入力途中の値は残らない");
            await Expect(Loc("#shipShippedDateError")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 4.6 二重送信（DEC-ORD-85）と、古い完了メッセージ
        // 確定・取消は Ajax の POST に固定（1.2）。期待は DEC-ORD-85 の範囲だけ（送信が 1 件・在庫と出荷日が 1 回分だけ変わる・1 回目の結果だけが見える）。

        [Test, Basis("DEC-ORD-85"), Basis("EV-ORD-402"), Basis("OD-T5")]
        public async Task 出荷_確定の送信中の2回目の押下は送らない()
        {
            Es e = NewEs();
            await OpenFromListAsync(e.K, e.O);
            await FillShipAsync("2198-05-01", e.S1, "20");
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#shipMain1", posts);

            await Expect(Loc("#shipDialog")).ToBeHiddenAsync(new LocatorAssertionsToBeHiddenOptions { Timeout = 10000 });
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");   // 領域はこの 1 行だけ（ERR-CONFLICT の行が無い）
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("DEC-ORD-85"), Basis("EV-ORD-403"), Basis("OD-T5")]
        public async Task 出荷_取消の送信中の2回目の押下は送らない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            await OpenFromListAsync(e.K, e.O);
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#shipMain2", posts);   // 確認ダイアログは承認される（出る回数は見ない）

            await Expect(Loc("#shipDialog")).ToBeHiddenAsync(new LocatorAssertionsToBeHiddenOptions { Timeout = 10000 });
            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [TestCase("確定")]
        [TestCase("取消")]
        [Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("DEC-ORD-91"), Basis("規約：画面共通")]
        public async Task 確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない(string operation)
        {
            bool confirm = operation == "確定";
            Es e = confirm ? NewEs() : NewEs(7, 3, Shipped0405, 7.25m);
            int o2 = confirm ? data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31))
                             : NewEsOrder(e, Shipped0405, 7.25m);

            await ListSearchAsync(e.K);
            await RowOf(e.O).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            if (confirm) await FillShipAsync("2198-05-01", e.S1, "20");

            // 確定・取消の POST の最初の 1 回だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す
            // （応答の後の、詳細を再読み込みする要求より前に受注が消える。URL にも応答の形にも依らない）
            await page.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)
                    {
                        r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });
                        TestData.DeleteOrder(e.O);
                        await route.FulfillAsync(new RouteFulfillOptions { Response = r });
                    }
                    else
                    {
                        await route.ContinueAsync();
                    }
                }
                catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }
                catch (Exception ex)
                {
                    // ほかの例外（DB の削除など）：控えて、route を終わらせる（終わらせないと確定・取消が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする
                    await hook.RecordAsync(ex, route, r);
                }
            });
            await ClickAsync(confirm ? "#shipMain1" : "#shipMain2");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound),
                InfoRow("受注 ID " + e.O + (confirm ? " の出荷情報を更新しました。" : " の出荷を取り消しました。")));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(e.K);
            if (confirm)
            {
                Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
                Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
            }
            else
            {
                Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
                Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            }

            // 次の画面に、o の完了メッセージが残らない
            await RowOf(o2).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o2.ToString());
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await ClickAsync("#btnBack");
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("規約：同時に当たるメッセージ")]
        public async Task 閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND()
        {
            Es e = NewEs();
            int o2 = data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));

            await ListSearchAsync(e.K);
            await RowOf(e.O).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            TestData.DeleteOrder(e.O);
            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#orderList")).ToBeVisibleAsync();
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));   // 閉じるは更新しないので、ほかのメッセージは出ない
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(e.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(e.O)).ToHaveCountAsync(0);
            await Expect(RowOf(o2)).ToHaveCountAsync(1);
        }

        // ================================================================ 詳細の知らせを DEC-CMN-20 に合わせる（OrdTfEditCatchup。EC-10・EC-11）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCatchup-mvc-tests.md の 4.5。

        private const string MsgShippedEdit = "出荷済の受注は編集できません。";
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";

        /// <summary>保存できる受注（K・担当者・配送業者・商品 P の明細 1 行・送料 5.00・出荷先あり）をテストの中で作って返す（NewEs は変えない）</summary>
        private int NewSavableOrder()
        {
            string k = data.NewCustomer('K', phone: "03-1111-1111", address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            int emp = data.NewEmployee(TestData.NewLastName('E'), TestData.NewFirstName('F'));
            int sh = data.NewShipper();
            int p = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 100);
            int o = data.NewOrder(customerId: k, employeeId: emp, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1),
                shipVia: sh, freight: 5.00m, shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, p, 10.00m, 1, 0f);
            return o;
        }

        /// <summary>
        /// 詳細に出ている知らせの後に、ダイアログを開いて閉じる（EC-10・EC-11 共通）。
        /// 他の利用者の更新（BumpOrder）で再読み込みが起きたことを示し、前の知らせが残らないことを確かめる。rowsAfterClose が無ければ領域は空
        /// </summary>
        private async Task OpenAndCloseThenExpectNoCarriedAsync(int o, params MsgRow[] rowsAfterClose)
        {
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            TestData.BumpOrder(o, 99.00m);   // 再読み込みが起きたことの印

            await ClickAsync("#btnShipClose");

            await ExpectDialogClosedAsync();
            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            if (rowsAfterClose.Length == 0) await ExpectNoRowsAsync(Loc("#messageArea"));
            else await ExpectRowsAsync(Loc("#messageArea"), rowsAfterClose);
        }

        [Test, Basis("DEC-CMN-20"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("EV-ORD-404"), Basis("DEC-ORD-55"), Basis("DEC-CMN-17"), Basis("DEC-ORD-73"),
            Basis("EV-ORD-308"), Basis("EV-ORD-202"), Basis("ORD-T4")]
        [TestCase("確定")]
        [TestCase("取消")]
        [TestCase("確定と警告")]
        [TestCase("保存")]
        [TestCase("詳細の編集のエラー")]
        public async Task 閉じる_詳細の完了の知らせは次の操作の後に残らない(string kind)
        {
            int o;
            MsgRow[] after = new MsgRow[0];
            if (kind == "確定" || kind == "確定と警告")
            {
                Es e = NewEs();
                o = e.O;
                if (kind == "確定と警告")
                {
                    int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
                    data.NewDetail(o, z, 100.00m, 1, 0f);
                    data.DeleteProduct(z);   // 商品マスタに無い明細
                }
                await OpenFromDetailAsync(o);
                await FillShipAsync("2198-05-01", e.S1, "20");
                await ClickAsync("#shipMain1");
                await ExpectDialogClosedAsync();
                if (kind == "確定")
                    await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " の出荷情報を更新しました。"));
                else
                {
                    await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing), InfoRow("受注 ID " + o + " の出荷情報を更新しました。"));
                    after = new[] { WarningRow(MsgMissing) };
                }
            }
            else if (kind == "取消")
            {
                Es e = NewEs(7, 3, Shipped0405, 7.25m);
                o = e.O;
                await OpenFromDetailAsync(o);
                await ClickAsync("#shipMain2");   // 確認は承認
                await ExpectDialogClosedAsync();
                await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " の出荷を取り消しました。"));
            }
            else if (kind == "保存")
            {
                o = NewSavableOrder();
                await OpenDetailAsync(o);
                await ClickAsync("#btnEdit");
                await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
                await SetAsync("#Freight", "7");
                await ClickAsync("#btnMain1");
                await Expect(Loc("#detailList")).ToBeVisibleAsync();
                await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を保存しました。"));
            }
            else
            {
                Es e = NewEs();
                o = e.O;
                await OpenDetailAsync(o);
                await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
                TestData.ShipOrder(o);
                await page.ClickAsync("#btnEdit");   // 遷移せずエラー（詳細を最新に表示し直す）
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedFromDetail));
            }

            await OpenAndCloseThenExpectNoCarriedAsync(o, after);
        }

        [Test, Basis("DEC-CMN-20"), Basis("DEC-CMN-17"), Basis("EV-ORD-205"), Basis("EV-ORD-404"), Basis("EV-ORD-201"), Basis("DEC-ORD-87"), Basis("DEC-ORD-100"), Basis("DEC-ORD-101"),
            Basis("EV-ORD-308"), Basis("EV-ORD-301"), Basis("ERR-CONFLICT"), Basis("ERR-BIZ"), Basis("ORD-T4")]
        [TestCase("保存の衝突と出荷済")]
        [TestCase("保存の出荷済")]
        [TestCase("編集の読み込みの出荷済")]
        public async Task 閉じる_保存と編集の出荷済のエラーは次の操作の後に残らない(string kind)
        {
            int o = NewSavableOrder();
            if (kind == "編集の読み込みの出荷済")
            {
                TestData.SetShippedDate(o, DateTime.Today);   // 出荷済の受注の編集を開く
                await page.GotoAsync("/OrdTf/Edit?mode=edit&id=" + o);
                await Expect(Loc("#detailList")).ToBeVisibleAsync();
                await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedEdit));
            }
            else
            {
                await page.GotoAsync("/OrdTf/Edit?mode=edit&id=" + o);
                await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
                await SetAsync("#Freight", "7");
                if (kind == "保存の衝突と出荷済") TestData.ShipOrder(o);   // 出荷日が入り RowVersion + 1（衝突と出荷済が同時）
                else TestData.SetShippedDate(o, DateTime.Today);          // 出荷日だけ（RowVersion は変えない。DEC-ORD-100）
                await ClickAsync("#btnMain1");
                await Expect(Loc("#detailList")).ToBeVisibleAsync();
                await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
                if (kind == "保存の衝突と出荷済")
                    await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), ErrorRow(MsgShippedEdit));
                else
                    await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShippedEdit));
            }

            await OpenAndCloseThenExpectNoCarriedAsync(o);
        }

        // ================================================================ 出荷ダイアログの ERR-NOTFOUND で、保持したページが無くなっている道（OrdTfNotFoundPage。NP-1〜NP-9）
        // 仕様：docs/spec/test3-testfirst-OrdTfNotFoundPage-mvc-tests.md の 4 章。補助は ListPageReturn.cs（OrdTfPageReturn の A で、5 クラスの写しを共通にした）。

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            TestData.DeleteOrder(ids[0]);
            await Expect(RowOf(ids[0]).Locator("button.btn-ship")).ToBeEnabledAsync();

            await RowOf(ids[0]).Locator("button.btn-ship").ClickAsync();   // Ship の取得が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-401"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#btnShip");   // Ship の取得が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            int s = data.NewShipper();
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            await OpenRowDialogAsync(ids[0]);
            await FillShipAsync("2198-05-01", s, null);
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#shipMain1");   // ShipSave が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            int s = data.NewShipper();
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await FillShipAsync("2198-05-01", s, null);
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#shipMain1");   // ShipSave が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            TestData.SetShippedDate(ids[0], Shipped0405);   // 出荷済（取消が活性になる）
            await OpenLastPageAsync(page, k, ids);
            await OpenRowDialogAsync(ids[0]);
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#shipMain2");   // 確認は承認。ShipCancel が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            TestData.SetShippedDate(ids[0], Shipped0405);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#shipMain2");   // 確認は承認。ShipCancel が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-205"), Basis("EV-ORD-404"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("F-5"), Basis("DEC-ORD-28"), Basis("DEC-ORD-104"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#btnShipClose");   // 詳細の再読み込みが ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));   // 閉じるは更新しないので、ほかの知らせは出ない
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-91"), Basis("DEC-ORD-104"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す(string check)
        {
            string k = data.NewCustomer('K');
            int s = data.NewShipper();
            int p = data.NewProduct(mark: 'A', unitsInStock: 10);
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            data.NewDetail(ids[0], p, 10.00m, 1, 0f);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await FillShipAsync("2198-05-01", s, null);
            await RouteDeleteAfterFirstPostAsync(page, hook, ids[0]);

            await ClickAsync("#shipMain1");   // 確定はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true,
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。"));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-91"), Basis("DEC-ORD-104"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す(string check)
        {
            string k = data.NewCustomer('K');
            int p = data.NewProduct(mark: 'A', unitsInStock: 10);
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            data.NewDetail(ids[0], p, 10.00m, 1, 0f);
            TestData.SetShippedDate(ids[0], Shipped0405);
            await OpenLastPageAsync(page, k, ids);
            await OpenDetailFromLastPageAsync(page, ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            await RouteDeleteAfterFirstPostAsync(page, hook, ids[0]);

            await ClickAsync("#shipMain2");   // 取消はコミットされ（確認は承認）、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectLastPageReturnAsync(page, data, k, ids, check, true,
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。"));
        }

        // ================================================================ 出荷ダイアログの成功・閉じるの後の再検索で、保持したページが無くなっている道（OrdTfPageReturn。OP-1〜OP-3）
        // 仕様：docs/spec/test3-testfirst-OrdTfPageReturn-mvc-tests.md の B 章。補助は ListPageReturn.cs（変えない）。

        /// <summary>
        /// i = 2 の受注（ids[1]）が消えた後の「古い順の並び」を、ExpectLastPageReturnAsync の位置の読み方（消えた受注は i = 1）に合わせる：先頭 2 件を入れ替える。
        /// 残る受注の古い方から 1 番目は ids[0]、2 番目以降は ids[2]…（Range(ids, 21, 2) が i = 21〜3 と i = 1 を読む）
        /// </summary>
        private static List<int> SwapFirstTwo(List<int> ids)
        {
            List<int> r = new List<int>(ids);
            r[0] = ids[1];
            r[1] = ids[0];
            return r;
        }

        /// <summary>
        /// K の受注 41 件の最後のページ（i = 1 の 1 行）を開き、その行の出荷ダイアログを開いた後で、テストが作った i = 2 の受注（ids[1]）を消す
        /// （総件数 40・2 ページ。画面はまだ 3 ページ目のまま。操作の対象 i = 1 は消さない）
        /// </summary>
        private async Task OpenAndVanishAsync(string k, List<int> ids)
        {
            await OpenLastPageAsync(page, k, ids);
            await OpenRowDialogAsync(ids[0]);
            TestData.DeleteOrder(ids[1]);
            Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
        }

        [Test, Basis("EV-ORD-108"), Basis("EV-ORD-402"), Basis("F-5"), Basis("DEC-ORD-113"), Basis("DEC-ORD-51"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            int s = data.NewShipper();
            int p = data.NewProduct(mark: 'P', unitsInStock: 10);
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            data.NewDetail(ids[0], p, 10.00m, 1, 0f);
            await OpenAndVanishAsync(k, ids);
            await FillShipAsync("2198-05-01", s, null);

            await ClickAsync("#shipMain1");   // 確定は成功する（ERR-NOTFOUND ではない）

            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check, true,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
                    Assert.That(db.RowVersion, Is.EqualTo(2));
                    Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(9));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                },
                InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。"));
        }

        [Test, Basis("EV-ORD-108"), Basis("EV-ORD-403"), Basis("F-5"), Basis("DEC-ORD-113"), Basis("DEC-ORD-51"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            int p = data.NewProduct(mark: 'P', unitsInStock: 10);
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            data.NewDetail(ids[0], p, 10.00m, 1, 0f);
            TestData.SetShippedDate(ids[0], Shipped0405);   // 出荷済（取消が活性になる）
            await OpenAndVanishAsync(k, ids);
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();

            await ClickAsync("#shipMain2");   // 確認は承認。取消は成功する（ERR-NOTFOUND ではない）

            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check, true,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.Null);
                    Assert.That(db.RowVersion, Is.EqualTo(2));
                    Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(11));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                    Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }));
                },
                InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。"));
        }

        [Test, Basis("EV-ORD-108"), Basis("EV-ORD-404"), Basis("F-5"), Basis("DEC-ORD-113"), Basis("DEC-ORD-51"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 閉じる_一覧からの閉じるの後に保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenAndVanishAsync(k, ids);

            await ClickAsync("#btnShipClose");

            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check, true,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.Null);
                    Assert.That(db.RowVersion, Is.EqualTo(1));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                    Assert.That(dialogs, Is.Empty, "閉じるでは確認は出ない");
                });
        }

        // ================================================================ 出荷ダイアログの確定・取消の ERR-NOTFOUND で、保持したページが残る形（OrdTfShipNotFoundKept。KP-1〜KP-4）
        // 仕様：docs/spec/test3-testfirst-OrdTfShipNotFoundKept-mvc-tests.md の 4 章。補助は ListPageReturn.cs（足した 3 つ。既存は変えない）。

        /// <summary>K の受注 25 件（2 ページ）・配送業者 S・商品 P（在庫 10）・対象 = 2 ページ目の先頭（i = 5。明細 1 行）</summary>
        private sealed class KeptData
        {
            public string K;
            public int S;
            public int P;
            public List<int> Ids;
            public int Target;
        }

        private KeptData NewKept(bool shipped)
        {
            KeptData d = new KeptData();
            d.K = data.NewCustomer('K');
            d.S = data.NewShipper();
            d.P = data.NewProduct(mark: 'P', unitsInStock: 10);
            d.Ids = data.NewOrdersSequence(d.K, 25, Start2198);
            d.Target = d.Ids[4];
            data.NewDetail(d.Target, d.P, 10.00m, 1, 0f);
            if (shipped) TestData.SetShippedDate(d.Target, Shipped0405);   // 出荷済（取消が活性になる）
            return d;
        }

        /// <summary>ダイアログを開いた後・確定（取消）の前に、対象の受注を消す（総件数 24・2 ページ。画面はまだ「2 / 2 ページ」のまま）</summary>
        private async Task VanishTargetAsync(KeptData d)
        {
            TestData.DeleteOrder(d.Target);
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
        }

        /// <summary>戻った一覧の確かめの直後の DB・確認ダイアログの確かめ（H-19〜H-21）</summary>
        private void AssertKeptAfter(KeptData d, bool cancel)
        {
            Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo(10));
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            Assert.That(TestData.CountOrders(d.Target), Is.EqualTo(0));
            if (cancel) Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenRowDialogAsync(d.Target);
            await FillShipAsync("2198-05-01", d.S, null);
            await VanishTargetAsync(d);

            await ClickAsync("#shipMain1");   // ShipSave が ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptAfter(d, false), ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await FillShipAsync("2198-05-01", d.S, null);
            TestData.DeleteOrder(d.Target);
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));

            await ClickAsync("#shipMain1");   // ShipSave が ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptAfter(d, false), ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-108"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenRowDialogAsync(d.Target);
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            await VanishTargetAsync(d);

            await ClickAsync("#shipMain2");   // 確認は承認。ShipCancel が ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptAfter(d, true), ErrorRow(MsgNotFound));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            TestData.DeleteOrder(d.Target);
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));

            await ClickAsync("#shipMain2");   // 確認は承認。ShipCancel が ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptAfter(d, true), ErrorRow(MsgNotFound));
        }

        // ================================================================ 出荷ダイアログの確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形（OrdTfShipReloadKept。RK-1・RK-2）
        // 仕様：docs/spec/test3-testfirst-OrdTfShipReloadKept-mvc-tests.md の 4 章。補助は ListPageReturn.cs（既存のものだけ。足していない）。

        /// <summary>
        /// 確定・取消が成功し（コミット済）、詳細の再読み込みの前に対象の受注が消えた後の、戻った一覧の確かめの直後の DB・確認ダイアログの確かめ（H-19'・H-20・H-21）。
        /// 在庫は、確定 9（10 − 数量 1）・取消 11（10 + 数量 1）。消した受注は DB に無いので、コミットされたことはテストが作った商品 P の在庫で見る
        /// </summary>
        private void AssertKeptCommittedAfter(KeptData d, bool cancel)
        {
            Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo(cancel ? 11 : 9));
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            Assert.That(TestData.CountOrders(d.Target), Is.EqualTo(0));
            if (cancel) Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await FillShipAsync("2198-05-01", d.S, null);
            await RouteDeleteAfterFirstPostAsync(page, hook, d.Target);

            await ClickAsync("#shipMain1");   // 確定はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptCommittedAfter(d, false),
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + d.Target + " の出荷情報を更新しました。"));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            await ClickAsync("#btnShip");
            await Expect(Loc("#shipDialog")).ToBeVisibleAsync();
            await Expect(Loc("#shipMain2")).ToBeEnabledAsync();
            await RouteDeleteAfterFirstPostAsync(page, hook, d.Target);

            await ClickAsync("#shipMain2");   // 確認は承認。取消はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, true, () => AssertKeptCommittedAfter(d, true),
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + d.Target + " の出荷を取り消しました。"));
        }
    }
}
