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
//*  2026/12/08  実装役            仕掛けの部品を HookGuard にまとめた・子画面の枠のケースを足した（OrdTfCleanup）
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
using static WebForms_Sample.E2ETests.ListPageReturn;
using static WebForms_Sample.E2ETests.MessageRows;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 出荷ステータス更新ダイアログ（SC-ORD-04。一覧の B04・詳細の B03 から開く）の画面のテスト（WebForms_Sample ＝ net48 ASP.NET Web Forms）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfShipCase13-webforms-tests.md の 4 章。
    /// ダイアログ ＝ ShowModalScreen が開く別のウィンドウ（ポップアップ。子画面 OrdTfShip.aspx）。dlg がその IPage、page が親。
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

        /// <summary>子画面に出たネイティブの確認ダイアログのメッセージの記録（確認は YES/NO 擬似ダイアログなので、出ないはず）</summary>
        private readonly List<string> dialogs = new List<string>();

        /// <summary>SH-54 の route：POST を数える印</summary>
        private int routed;

        /// <summary>仕掛け（route）の中で起きた例外の控え（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>
        private readonly HookGuard hook = new HookGuard();

        [SetUp]
        public async Task SetUpAsync()
        {
            data = new TestData();
            dialogs.Clear();
            routed = 0;
            hook.Reset();
            context = await AppHost.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = AppHost.BaseUrl });
            page = await context.NewPageAsync();
            page.SetDefaultTimeout(5000);
            // Web Forms は初回のアクセスで .aspx・マスタページを動的にコンパイルするので、ナビゲーションは長く待つ
            page.SetDefaultNavigationTimeout(60000);

            // ログイン（/Aspx/start/login.aspx。利用者名を入れれば通る）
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
            if (hook.Error != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hook.Error);
        }

        // ================================================================ 操作の部品（親）
        // 要素が無いときに、操作が待ち続けて TimeoutException になるのではなく、Expect で落ちるように、操作の前に Expect で待つ。

        private ILocator Loc(string selector) { return page.Locator(selector); }

        private ILocator ListRows { get { return page.Locator("#orderList tbody tr"); } }

        private ILocator ListCell(int row, int col) { return ListRows.Nth(row).Locator("td").Nth(col); }

        /// <summary>受注 ID のリンクがある一覧の行</summary>
        private ILocator RowOf(int orderId)
        {
            return ListRows.Filter(new LocatorFilterOptions { Has = page.Locator("td:first-child a:text-is('" + orderId + "')") });
        }

        private static string Today { get { return DateTime.Today.ToString("yyyy/MM/dd"); } }

        /// <summary>日付の入力欄（type="date"）の値の形（yyyy-MM-dd）</summary>
        private static string TodayIso { get { return DateTime.Today.ToString("yyyy-MM-dd"); } }

        private static readonly LocatorAssertionsToBeVisibleOptions Long = new LocatorAssertionsToBeVisibleOptions { Timeout = 60000 };

        private async Task SelectAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            await page.SelectOptionAsync(selector, value);
        }

        /// <summary>押した後のポストバックの完了まで待つ（待たないと、押す前の画面に対する Expect が古い画面で通る）</summary>
        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync(selector), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.Load);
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
            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx");
            await SelectAsync("#CustomerID", customerId);
            await ClickAsync("#btnMain1");
        }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/Aspx/OrdTf/OrdTfDetail.aspx?id=" + orderId); }

        /// <summary>一覧の行の受注 ID のリンクを押して、詳細が出るのを待つ</summary>
        private async Task ClickOrderIdLinkAsync(int orderId)
        {
            ILocator link = RowOf(orderId).Locator("td:first-child a");
            await Expect(link).ToBeVisibleAsync();
            await link.ClickAsync();
            await Expect(page).ToHaveURLAsync(new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?", RegexOptions.IgnoreCase),
                new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            await Expect(Loc("#orderId")).ToHaveTextAsync(orderId.ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
        }

        /// <summary>文書の順で first が second より前にある（どちらも 1 つ）</summary>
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

        /// <summary>親の共通メッセージ領域が、完了の情報 1 行だけ（子画面が閉じた後の親の再読み込みを待つため、待ちは長い）</summary>
        private async Task ExpectListMessageAsync(int orderId, string tail)
        {
            await ExpectParentReloadedAsync();
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + orderId + " " + tail));
        }

        /// <summary>子画面が閉じた後、親が再読み込みされて新しい画面に替わるのを待つ</summary>
        private async Task ExpectParentReloadedAsync()
        {
            // 子画面を開いた後に古い画面へ付けた印（window.__shipBefore）が無い画面 ＝ 親が再読み込みされた新しい画面を待つ
            // （マスクは、親のフォームを送信する前に外れるので、マスクの消滅では古い画面と区別できない）
            await page.WaitForFunctionAsync("() => !window.__shipBefore", null, new PageWaitForFunctionOptions { Timeout = 15000 });
            await page.WaitForLoadStateAsync(LoadState.Load);
        }

        // ================================================================ 操作の部品（子画面。ポップアップ）

        private ILocator Rows(IPage dlg) { return dlg.Locator("#shipStockList tbody tr"); }

        private ILocator StockRowOf(IPage dlg, string productName)
        {
            return Rows(dlg).Filter(new LocatorFilterOptions { HasText = productName });
        }

        /// <summary>押して子画面を開き、子画面が表示されるのを待つ</summary>
        private async Task<IPage> OpenByAsync(ILocator button)
        {
            await Expect(button).ToBeEnabledAsync();
            IPage dlg = await page.RunAndWaitForPopupAsync(() => button.ClickAsync(), new PageRunAndWaitForPopupOptions { Timeout = 30000 });
            dlg.SetDefaultTimeout(5000);
            dlg.SetDefaultNavigationTimeout(60000);
            dlg.Dialog += async (_, d) => { dialogs.Add(d.Message); await d.AcceptAsync(); };
            await Expect(dlg.Locator("#shipOrderId")).ToBeVisibleAsync(Long);
            // 古い画面に印を付ける（子画面を開いた後・操作の前。親の再読み込みを待つ ExpectParentReloadedAsync が使う）
            await page.EvaluateAsync("() => { window.__shipBefore = true; }");
            return dlg;
        }

        /// <summary>一覧の o の行の出荷更新（button.btn-ship）を押して、子画面を開く</summary>
        private async Task<IPage> OpenRowDialogAsync(int orderId)
        {
            return await OpenByAsync(RowOf(orderId).Locator("button.btn-ship"));
        }

        /// <summary>一覧（顧客を検索）から開く</summary>
        private async Task<IPage> OpenFromListAsync(string customerId, int orderId)
        {
            await ListSearchAsync(customerId);
            return await OpenRowDialogAsync(orderId);
        }

        /// <summary>詳細を開き、#btnShip を押して子画面を開く</summary>
        private async Task<IPage> OpenFromDetailAsync(int orderId)
        {
            await OpenDetailAsync(orderId);
            return await OpenByAsync(Loc("#btnShip"));
        }

        private async Task SetAsync(IPage dlg, string selector, string value)
        {
            await Expect(dlg.Locator(selector)).ToBeVisibleAsync();
            await dlg.FillAsync(selector, value);
            await dlg.Locator(selector).BlurAsync();
        }

        private async Task SelectAsync(IPage dlg, string selector, string value)
        {
            await Expect(dlg.Locator(selector)).ToBeVisibleAsync();
            await dlg.SelectOptionAsync(selector, value);
        }

        /// <summary>出荷日（yyyy-MM-dd）・配送業者（null は変えない）・送料（null は変えない）を入れる。date が null なら変えない</summary>
        private async Task FillShipAsync(IPage dlg, string date, int? shipVia, string freight)
        {
            if (date != null) await SetAsync(dlg, "#shipShippedDate", date);
            if (shipVia.HasValue) await SelectAsync(dlg, "#shipShipVia", shipVia.Value.ToString());
            if (freight != null) await SetAsync(dlg, "#shipFreight", freight);
        }

        /// <summary>子画面が閉じる経路で、閉じたことによる例外（TargetClosed 等）を無視する</summary>
        private static async Task IgnoreIfClosedAsync(IPage dlg, PlaywrightException ex)
        {
            DateTime deadline = DateTime.Now.AddSeconds(3);
            while (!dlg.IsClosed && DateTime.Now < deadline) await Task.Delay(50);
            if (!dlg.IsClosed) throw ex;
        }

        /// <summary>子画面のボタンを押し、POST の応答を待つ（成功して子画面が閉じても、その例外は無視する）</summary>
        private async Task PostAsync(IPage dlg, string selector)
        {
            await Expect(dlg.Locator(selector)).ToBeEnabledAsync();
            try
            {
                await dlg.RunAndWaitForResponseAsync(() => dlg.ClickAsync(selector), r => r.Request.Method == "POST",
                    new PageRunAndWaitForResponseOptions { Timeout = 60000 });
                await dlg.WaitForLoadStateAsync(LoadState.Load);
            }
            catch (PlaywrightException ex) { await IgnoreIfClosedAsync(dlg, ex); }
        }

        /// <summary>子画面が閉じる（最大 10 秒）</summary>
        private static async Task ExpectDialogClosedAsync(IPage dlg)
        {
            DateTime deadline = DateTime.Now.AddSeconds(10);
            while (!dlg.IsClosed && DateTime.Now < deadline) await Task.Delay(50);
            Assert.That(dlg.IsClosed, Is.True, "子画面が閉じていない");
        }

        /// <summary>子画面が残っていない（親だけ。最大 10 秒）</summary>
        private async Task ExpectNoDialogAsync()
        {
            DateTime deadline = DateTime.Now.AddSeconds(10);
            while (context.Pages.Count > 1 && DateTime.Now < deadline) await Task.Delay(50);
            Assert.That(context.Pages.Count, Is.EqualTo(1), "子画面が残っている");
        }

        /// <summary>閉じる（#btnShipClose）を押す。押した瞬間にウィンドウが閉じるので、閉じたことによる例外は無視する</summary>
        private async Task CloseDialogAsync(IPage dlg)
        {
            await Expect(dlg.Locator("#btnShipClose")).ToBeEnabledAsync();
            try { await dlg.ClickAsync("#btnShipClose", new PageClickOptions { NoWaitAfter = true }); }
            catch (PlaywrightException ex) { await IgnoreIfClosedAsync(dlg, ex); }
            await ExpectDialogClosedAsync(dlg);
        }

        private static IFrameLocator ConfirmFrame(IPage dlg) { return dlg.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame"); }

        /// <summary>取消（#btnMain2）を押し、確認を出す送信の応答を待ち、YES/NO 擬似ダイアログが出てメッセージが MsgCancelConfirm であること</summary>
        private async Task AskCancelAsync(IPage dlg)
        {
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await dlg.RunAndWaitForResponseAsync(() => dlg.ClickAsync("#btnMain2"), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await Expect(ConfirmFrame(dlg).Locator("#lblmessage")).ToHaveTextAsync(MsgCancelConfirm);
        }

        /// <summary>確認の「はい」（成功して子画面が閉じる）か「いいえ」（POST の応答と NetworkIdle を待つ）</summary>
        private async Task AnswerAsync(IPage dlg, bool yes)
        {
            ILocator button = ConfirmFrame(dlg).Locator(yes ? "#btnYes" : "#btnNo");
            await Expect(button).ToBeVisibleAsync();
            if (yes)
            {
                try { await button.ClickAsync(new LocatorClickOptions { NoWaitAfter = true }); }
                catch (PlaywrightException ex) { await IgnoreIfClosedAsync(dlg, ex); }
                await ExpectDialogClosedAsync(dlg);
            }
            else
            {
                await dlg.RunAndWaitForResponseAsync(() => button.ClickAsync(), r => r.Request.Method == "POST",
                    new PageRunAndWaitForResponseOptions { Timeout = 60000 });
                await dlg.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
        }

        /// <summary>確認の「はい」を押し、子画面に留まる結果（ERR-CONFLICT など）の POST の応答を待つ</summary>
        private async Task AnswerAndStayAsync(IPage dlg)
        {
            ILocator button = ConfirmFrame(dlg).Locator("#btnYes");
            await Expect(button).ToBeVisibleAsync();
            await dlg.RunAndWaitForResponseAsync(() => button.ClickAsync(), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await dlg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        // ================================================================ 親の削除（確認は親の YES/NO 擬似ダイアログ。OrdTfDetailScreenTests と同じ型）

        private IFrameLocator ParentConfirmFrame { get { return page.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame"); } }

        private async Task DeleteOnParentAsync()
        {
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync("#btnMain1"), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await Expect(Loc("#AjaxYesNoPseudoDialog")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            ILocator yes = ParentConfirmFrame.Locator("#btnYes");
            await Expect(yes).ToBeVisibleAsync();
            await page.RunAndWaitForResponseAsync(() => yes.ClickAsync(), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        // ================================================================ 共通の受注 Es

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
            IPage dlg = await OpenRowDialogAsync(b);

            await Expect(dlg.Locator("#shipOrderId")).ToHaveTextAsync(b.ToString());
            await Expect(dlg.Locator("#shipOrderId")).Not.ToHaveTextAsync(a.ToString());
        }

        [Test, Basis("EV-ORD-108"), Basis("F-5"), Basis("規約：画面共通"), Basis("規約：WebForms 子画面表示（ShowModalScreen）")]
        public async Task 一覧_出荷更新で別のウィンドウの子画面が開き親は覆われる()
        {
            Es e = NewEs();

            await ListSearchAsync(e.K);
            await Expect(RowOf(e.O)).ToBeVisibleAsync();   // 検索の結果の画面を待つ
            string pathBefore = new Uri(page.Url).AbsolutePath;   // 検索の後のパス。開いても変わらない
            IPage dlg = await OpenRowDialogAsync(e.O);

            Assert.That(context.Pages.Count, Is.EqualTo(2));
            Assert.That(new Uri(dlg.Url).AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfShip.aspx").IgnoreCase);
            // 親：URL が変わらず、要素が残り、覆われている
            Assert.That(new Uri(page.Url).AbsolutePath, Is.EqualTo(pathBefore), "開く前と同じ URL");
            await Expect(Loc("#orderList")).ToHaveCountAsync(1);
            await Expect(RowOf(e.O)).ToBeVisibleAsync();
            await Expect(Loc("#btnMain1")).ToHaveAccessibleNameAsync("検索");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            for (int i = 2; i <= 5; i++) await Expect(Loc("#btnMain" + i)).ToBeDisabledAsync();
            await Expect(Loc(".dialog-mask").First).ToBeAttachedAsync();
            await Expect(Loc("#footer-buttons #btnShipClose")).ToHaveCountAsync(0);
            // 子画面：メインボタン 5 つはフッタ部、閉じるはその外
            for (int i = 1; i <= 5; i++)
            {
                await Expect(dlg.Locator("#footer-buttons #btnMain" + i)).ToHaveCountAsync(1);
                await Expect(dlg.Locator("#btnMain" + i)).ToBeVisibleAsync();
            }
            for (int i = 3; i <= 5; i++) await Expect(dlg.Locator("#btnMain" + i)).ToBeDisabledAsync();
            await Expect(dlg.Locator("#btnShipClose")).ToHaveCountAsync(1);
            await Expect(dlg.Locator("#footer-buttons #btnShipClose")).ToHaveCountAsync(0);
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

        [Test, Basis("EV-ORD-205"), Basis("F-5"), Basis("規約：画面共通"), Basis("規約：WebForms 子画面表示（ShowModalScreen）")]
        public async Task 詳細_出荷更新で子画面が開き親は覆われる()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromDetailAsync(e.O);

            Assert.That(context.Pages.Count, Is.EqualTo(2));
            Assert.That(new Uri(dlg.Url).AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfShip.aspx").IgnoreCase);
            Assert.That(new Uri(page.Url).AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfDetail.aspx").IgnoreCase);
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(Loc("#detailList")).ToHaveCountAsync(1);
            await Expect(Loc("#btnMain1")).ToHaveAccessibleNameAsync("削除");
            await Expect(Loc(".dialog-mask").First).ToBeAttachedAsync();
            for (int i = 1; i <= 5; i++) await Expect(dlg.Locator("#footer-buttons #btnMain" + i)).ToHaveCountAsync(1);
            await Expect(dlg.Locator("#btnShipClose")).ToHaveCountAsync(1);
            await Expect(dlg.Locator("#footer-buttons #btnShipClose")).ToHaveCountAsync(0);
            await Expect(Loc("#footer-buttons #btnShipClose")).ToHaveCountAsync(0);
        }

        // ================================================================ 子画面の枠（OrdTfCleanup の A。docs/spec/test3-testfirst-OrdTfCleanup-webforms-tests.md の 2 章）

        [TestCase("一覧")]
        [TestCase("詳細")]
        [Basis("規約：画面共通（ダイアログはヘッダ・左メニュー・ページのフッタを持たず、コンテンツとフッタ部のメインボタン 5 つだけ）")]
        [Basis("規約：WebForms（子画面は子画面用の Master Page。サンプルの testBlankScreen.master は使わない）")]
        public async Task 子画面_ヘッダと左メニューとページのフッタが無い(string opener)
        {
            Es e = NewEs();

            IPage dlg = opener == "一覧" ? await OpenFromListAsync(e.K, e.O) : await OpenFromDetailAsync(e.O);

            // 対照：親（子画面が開いている間も DOM に残る）にはある（セレクタが合っていること。dlg の確かめより先に置く）
            await Expect(Loc(".page-header")).ToHaveCountAsync(1);
            await Expect(Loc(".nav-side-menu")).ToHaveCountAsync(1);
            await Expect(Loc("footer")).ToHaveCountAsync(1);
            // 子画面（#shipOrderId の表示を待った後）にはヘッダ・左メニュー・ページのフッタが無い
            await Expect(dlg.Locator(".page-header")).ToHaveCountAsync(0);
            await Expect(dlg.Locator(".nav-side-menu")).ToHaveCountAsync(0);
            await Expect(dlg.Locator("footer")).ToHaveCountAsync(0);
        }

        [Test]
        [Basis("規約：画面共通（ダイアログのフッタ部のメインボタン 5 つ）")]
        [Basis("規約：WebForms（子画面用の Master Page はコンテンツとフッタ部のメインボタン 5 つを持つ）")]
        public async Task 子画面_コンテンツとフッタ部のメインボタン5つがある()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);

            for (int i = 1; i <= 5; i++)
            {
                await Expect(dlg.Locator("form #footer-buttons #btnMain" + i)).ToHaveCountAsync(1);
                await Expect(dlg.Locator("form #footer-buttons #btnMain" + i)).ToBeVisibleAsync();
            }
            await Expect(dlg.Locator("h5")).ToHaveTextAsync("出荷ステータス更新");
            await Expect(dlg.Locator("#messageArea")).ToHaveCountAsync(1);
            await Expect(dlg.Locator("#shipOrderId")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#shipStockList")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#shipShippedDate")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#shipShipVia")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#shipFreight")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#btnShipClose")).ToHaveCountAsync(1);
            await Expect(dlg.Locator("#footer-buttons #btnShipClose")).ToHaveCountAsync(0);
        }

        // ================================================================ 4.2 表示（EV-ORD-401）

        [Test, Basis("EV-ORD-401"), Basis("SC-ORD-04-I01"), Basis("SC-ORD-04-I08"), Basis("SC-ORD-04-B01"), Basis("規約：画面共通")]
        public async Task 表示_未出荷()
        {
            Es e = NewEs(10, 1);

            IPage dlg = await OpenFromListAsync(e.K, e.O);

            await Expect(dlg.Locator("#shipOrderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(dlg.Locator("#shipCustomerName")).ToHaveTextAsync(data.CustomerNames[e.K]);
            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(dlg.Locator("#shipRequiredDate")).ToHaveTextAsync("2198/12/31");
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(dlg.Locator("#shipShipVia")).ToHaveValueAsync(e.S0.ToString());
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync(NumRe(12.5m));
            await Expect(Rows(dlg)).ToHaveCountAsync(2);
            ILocator r1 = StockRowOf(dlg, data.ProductNames[e.P1]);
            ILocator r2 = StockRowOf(dlg, data.ProductNames[e.P2]);
            await Expect(r1.Locator(".ship-qty")).ToHaveTextAsync("3");
            await Expect(r1.Locator(".ship-stock")).ToHaveTextAsync("10");
            await Expect(r1).Not.ToHaveClassAsync(RowDanger);
            await Expect(r2.Locator(".ship-qty")).ToHaveTextAsync("2");
            await Expect(r2.Locator(".ship-stock")).ToHaveTextAsync("1");
            await Expect(r2).ToHaveClassAsync(RowDanger);
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await Expect(dlg.Locator("#btnMain2")).ToBeDisabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(dlg.Locator("#btnMain" + i)).ToBeDisabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(dlg.Locator("#btnMain" + i)).ToBeVisibleAsync();
            await Expect(dlg.Locator("#btnShipClose")).ToBeEnabledAsync();
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-401")]
        public async Task 表示_未出荷で配送業者が未設定なら未選択()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));
            data.NewDetail(o, data.NewProduct(unitsInStock: 5), 10.00m, 1, 0f);

            IPage dlg = await OpenFromListAsync(k, o);

            await Expect(dlg.Locator("#shipShipVia")).ToHaveValueAsync("");
        }

        [Test, Basis("EV-ORD-401"), Basis("選択肢の構築"), Basis("SC-ORD-04-I06")]
        public async Task 表示_配送業者の選択肢()
        {
            // ShipperID の昇順と会社名の昇順が逆：s1 は ID が小さく会社名が大きい
            int s1 = data.NewShipper(mark: 'Z');
            int s2 = data.NewShipper(mark: 'A');
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31));

            IPage dlg = await OpenFromListAsync(k, o);

            ILocator opts = dlg.Locator("#shipShipVia option");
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

            IPage dlg = await OpenFromListAsync(k, o);

            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("納期遅延");
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync("2198-04-05");
            await Expect(dlg.Locator("#shipShipVia")).ToHaveValueAsync(s0.ToString());
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync(NumRe(7.25m));
            await Expect(dlg.Locator("#shipStockList")).ToBeHiddenAsync();
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await Expect(dlg.Locator("#btnMain2")).ToHaveAccessibleNameAsync("出荷取消");
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            for (int i = 3; i <= 5; i++) await Expect(dlg.Locator("#btnMain" + i)).ToBeDisabledAsync();
        }

        [Test, Basis("EV-ORD-401"), Basis("状況の判定")]
        public async Task 表示_出荷済で納期内は出荷済()
        {
            string k = data.NewCustomer('K');
            int o = data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1), requiredDate: new DateTime(2198, 12, 31), shippedDate: new DateTime(2198, 3, 5));

            IPage dlg = await OpenFromListAsync(k, o);

            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("出荷済");
        }

        [Test, Basis("EV-ORD-205"), Basis("EV-ORD-401")]
        public async Task 表示_詳細から開いても同じ内容()
        {
            Es e = NewEs(10, 1);

            IPage dlg = await OpenFromDetailAsync(e.O);

            await Expect(dlg.Locator("#shipOrderId")).ToHaveTextAsync(e.O.ToString());
            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(Rows(dlg)).ToHaveCountAsync(2);
            await Expect(StockRowOf(dlg, data.ProductNames[e.P1])).Not.ToHaveClassAsync(RowDanger);
            await Expect(StockRowOf(dlg, data.ProductNames[e.P2])).ToHaveClassAsync(RowDanger);
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(dlg.Locator("#btnMain2")).ToBeDisabledAsync();
        }

        [Test, Basis("共通仕様 4 節（必須項目は表示名の末尾に「＊」）"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I06"), Basis("SC-ORD-04-I07")]
        public async Task 表示_必須の印()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);

            await Expect(dlg.Locator("label[for=shipShippedDate]")).ToHaveTextAsync("出荷日＊");
            await Expect(dlg.Locator("label[for=shipShipVia]")).ToHaveTextAsync("配送業者＊");
            await Expect(dlg.Locator("label[for=shipFreight]")).ToHaveTextAsync("送料");
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 表示_出荷日の入力欄はdate型()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);

            await Expect(dlg.Locator("#shipShippedDate")).ToHaveAttributeAsync("type", "date");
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

            IPage dlg = await OpenFromListAsync(k, o);

            await Expect(Rows(dlg)).ToHaveCountAsync(3);
            await Expect(Rows(dlg).Nth(0).Locator(".ship-product")).ToHaveTextAsync(data.ProductNames[p1]);
            await Expect(Rows(dlg).Nth(1).Locator(".ship-product")).ToHaveTextAsync("（商品マスタに無い：ID " + za + "）");
            await Expect(Rows(dlg).Nth(1).Locator(".ship-qty")).ToHaveTextAsync("5");
            await Expect(Rows(dlg).Nth(1).Locator(".ship-stock")).ToHaveTextAsync(Empty);
            await Expect(Rows(dlg).Nth(1)).Not.ToHaveClassAsync(RowDanger);
            await Expect(Rows(dlg).Nth(2).Locator(".ship-product")).ToHaveTextAsync("（商品マスタに無い：ID " + zb + "）");
            await Expect(Rows(dlg).Nth(2).Locator(".ship-qty")).ToHaveTextAsync("2");
            await Expect(Rows(dlg).Nth(2).Locator(".ship-stock")).ToHaveTextAsync(Empty);
            await Expect(Rows(dlg).Nth(2)).Not.ToHaveClassAsync(RowDanger);
            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            // 子画面の #messageArea は期待にしない（出荷ダイアログに警告を出すかは DEC-ORD-79：定めない）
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
            await RowOf(target).Locator("button.btn-ship").ClickAsync();   // 子画面の開閉は待たない

            await Expect(Loc("#messageArea")).ToHaveTextAsync(NonEmpty, new LocatorAssertionsToHaveTextOptions { Timeout = 30000 });
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 24 件");
            await Expect(ListRows).ToHaveCountAsync(4);
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 25, Start2198);

            await ListSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await ClickOrderIdLinkAsync(ids[4]);
            await Expect(Loc("#btnShip")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[4]);
            await Loc("#btnShip").ClickAsync();   // 子画面の開閉は待たない

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 24 件");
            await Expect(ListRows).ToHaveCountAsync(4);
            await ExpectNoDialogAsync();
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

            IPage dlg = await OpenFromListAsync(k, o);

            await Expect(dlg.Locator("#shipCustomerName")).ToHaveTextAsync(kName);
            await Expect(dlg.Locator("#shipCustomerName *")).ToHaveCountAsync(0);
            await Expect(dlg.Locator("#shipShipVia option:checked")).ToHaveTextAsync(sName);
            await Expect(dlg.Locator("#shipShipVia option *")).ToHaveCountAsync(0);
            await Expect(StockRowOf(dlg, p1Name).Locator(".ship-product")).ToHaveTextAsync(p1Name);
            await Expect(StockRowOf(dlg, p2Name).Locator(".ship-product")).ToHaveTextAsync(p2Name);
            await Expect(dlg.Locator("#shipStockList u, #shipStockList b")).ToHaveCountAsync(0);

            await FillShipAsync(dlg, "2198-05-01", null, "<em>y</em>");
            await PostAsync(dlg, "#btnMain1");

            // 要求の検証で落ちず、子画面のまま項目の直下に違反が出る
            Assert.That(new Uri(dlg.Url).AbsolutePath, Is.EqualTo("/Aspx/OrdTf/OrdTfShip.aspx").IgnoreCase);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipFreightError em")).ToHaveCountAsync(0);
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync("<em>y</em>");
            await Expect(dlg.Locator("#shipFreight").Locator("xpath=..").Locator("em")).ToHaveCountAsync(0);

            await FillShipAsync(dlg, null, null, "5");
            await PostAsync(dlg, "#btnMain1");

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgShort + p2Name));
            await Expect(dlg.Locator("#messageArea b")).ToHaveCountAsync(0);
        }

        // ================================================================ 4.3 確定（EV-ORD-402）

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("OD-T5"), Basis("DEC-ORD-55"), Basis("規約：同時に当たるメッセージ"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 確定_未出荷から確定して一覧へ戻る()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(dlg, 0);   // 子画面の POST を数える（待たせない）
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            Assert.That(dialogs, Is.Empty, "確定では確認ダイアログを出さない");
            Assert.That(posts.Count, Is.EqualTo(1), "確認を挟まず、1 回の送信で確定する");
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
        public async Task 確定_成功の後に親を再読み込みしても二重に確定しない()
        {
            Es e = NewEs();
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await PostAsync(dlg, "#btnMain1");
            await ExpectDialogClosedAsync(dlg);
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

            IPage dlg = await OpenFromDetailAsync(e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            await Expect(Loc("#orderId")).ToHaveTextAsync(e.O.ToString());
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
            IPage dlg = await OpenFromDetailAsync(e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await PostAsync(dlg, "#btnMain1");
            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await Expect(Loc("#shippedDate")).ToHaveTextAsync("2198/05/01");

            // 出荷済の受注は削除できない（DEC-ORD-78）：削除と編集が非活性
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();
            await Expect(Loc("#btnEdit")).ToBeDisabledAsync();
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-VALIDATION"), Basis("VAL-REQUIRED"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        public async Task 確定_検証エラーは子画面に留まり項目の直下に出る()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "", null, "-1");
            await SelectAsync(dlg, "#shipShipVia", "");
            await PostAsync(dlg, "#btnMain1");

            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveClassAsync(Danger);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipOrderId")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync("-1");
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync("");
            await Expect(dlg.Locator("#shipShipVia")).ToHaveValueAsync("");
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", null, freight);
            await PostAsync(dlg, "#btnMain1");

            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);
        }

        [Test, Basis("VAL-DATE"), Basis("ORD-T3"), Basis("DEC-ORD-57")]
        public async Task 確定_出荷日が受注日より前は出荷日の直下()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-02-28", null, null);
            await PostAsync(dlg, "#btnMain1");

            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(MsgBeforeOrder);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
        }

        [Test, Basis("EV-ORD-402"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_検証エラーの後に直せば確定できる()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "", null, null);
            await PostAsync(dlg, "#btnMain1");
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
        }

        [Test, Basis("ERR-VALIDATION"), Basis("共通仕様 4 節（項目単位のエラーは該当入力項目の直下）"), Basis("DEC-CMN-05")]
        public async Task 確定_直した項目のエラーは消える()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "", null, "-1");
            await PostAsync(dlg, "#btnMain1");
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);

            await FillShipAsync(dlg, "2198-05-01", null, null);   // 送料は -1 のまま
            await PostAsync(dlg, "#btnMain1");

            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveClassAsync(Danger);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.Null);

            await FillShipAsync(dlg, null, null, "20");
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.Freight, Is.EqualTo(20.00m));
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("VAL-DATE"), Basis("DEC-CMN-05"), Basis("DEC-ORD-56"), Basis("DEC-CMN-14")]
        public async Task 確定_出荷日の入力途中は形式の違反として扱い確定しない()
        {
            Es e = NewEs();
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(dlg, "#shipShippedDate");   // 入力途中の値
            List<string> posts = DateInput.RecordPosts(dlg);

            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await dlg.ClickAsync("#btnMain1");

            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            Assert.That(await DateInput.IsBadInputAsync(dlg, "#shipShippedDate"), Is.True, "入力途中のまま");
            await DateInput.ExpectNoPostAsync(dlg, posts);   // 送信を止めている（必須エラーでの拒否と区別する）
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
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(dlg, "#shipShippedDate");

            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await dlg.ClickAsync("#btnMain1");
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await SubmitGuard.ExpectNoProgressDialogAsync(dlg);   // 止めたとき、送信の処理を呼んでいない（処理中ダイアログ・マスクが無い）

            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
        }

        [Test, Basis("EV-ORD-402"), Basis("PRD-T5"), Basis("ERR-BIZ"), Basis("DEC-ORD-54"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_在庫不足は子画面に留まりエラーを出す()
        {
            Es e = NewEs(10, 1);

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgShort + data.ProductNames[e.P2]));
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipStockList")).ToBeVisibleAsync();
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync("2198-05-01");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(1));

            TestData.SetUnitsInStock(e.P2, 5);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-CONFLICT"), Basis("共通仕様 7 節（最新データを再表示）"), Basis("DEC-ORD-53"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_競合は最新を再表示する()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            TestData.BumpOrder(e.O, 99m);
            await FillShipAsync(dlg, "2198-05-01", null, "20");
            await PostAsync(dlg, "#btnMain1");

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgConflict));
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync(NumRe(99m));
            await Expect(dlg.Locator("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.Freight, Is.EqualTo(99.00m));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));

            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            TestData.ShipOrder(e.O);
            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgConflict));
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("出荷済");
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await Expect(dlg.Locator("#shipStockList")).ToBeHiddenAsync();
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            Assert.That(TestData.GetOrder(e.O).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-402"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-51"), Basis("DEC-ORD-52"), Basis("規約：同時に当たるメッセージ")]
        public async Task 確定_消されていたら一覧へERR_NOTFOUND()
        {
            Es e = NewEs();
            int o2 = data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            TestData.DeleteOrder(e.O);
            await FillShipAsync(dlg, "2198-05-01", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            await FillShipAsync(dlg, "2198-04-10", e.S1, "30");
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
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
            IPage dlg = await OpenRowDialogAsync(target);
            await FillShipAsync(dlg, "2198-05-01", s0, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await Expect(RowOf(target).Locator("td").Nth(5)).ToHaveTextAsync("2198/05/01");   // 変わる値を先に（新しい画面の確認）
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 25 件");
            await Expect(ListRows).ToHaveCountAsync(5);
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
            IPage dlg = await OpenRowDialogAsync(e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await PostAsync(dlg, "#btnMain1");

            // 未出荷の絞り込みのまま再検索されて 0 件（O は出荷済になった）
            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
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

            IPage dlg = await OpenFromDetailAsync(e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await Expect(Loc("#status")).ToHaveTextAsync("出荷済");
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing), InfoRow("受注 ID " + e.O + " の出荷情報を更新しました。"));
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("VAL-DATE"), Basis("DEC-ORD-56"), Basis("DEC-CMN-05")]
        public async Task 確定_出荷日の5桁の年は形式の違反として扱い確定しない()
        {
            Es e = NewEs();
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await Expect(dlg.Locator("#shipShippedDate")).ToBeVisibleAsync();
            try { await dlg.FillAsync("#shipShippedDate", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await dlg.EvalOnSelectorAsync("#shipShippedDate",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await dlg.InputValueAsync("#shipShippedDate"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");

            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await dlg.ClickAsync("#btnMain1");

            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
            await SubmitGuard.ExpectNoProgressDialogAsync(dlg);
        }

        [Test, Basis("VAL-DATE"), Basis("DEC-ORD-58"), Basis("DEC-ORD-56"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 確定_出荷日の上端9999_12_31は通る()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "9999-12-31", null, null);
            await PostAsync(dlg, "#btnMain1");

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(9999, 12, 31)));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("規約：WebForms 二重送信の防止（送信を止めないときは送信の処理を呼ぶ）"), Basis("EV-ORD-402")]
        public async Task 確定_押すと処理中ダイアログが出る()
        {
            Es e = NewEs();
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            await SubmitGuard.HoldPostsAsync(dlg, SubmitGuard.HoldMs);
            Task<bool> watch = await SubmitGuard.WatchProgressDialogAsync(dlg);

            await Expect(dlg.Locator("#btnMain1")).ToBeEnabledAsync();
            await dlg.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(watch);
            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");
            Assert.That(TestData.GetOrder(e.O).ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        // ================================================================ 4.4 取消（EV-ORD-403）。確認は YES/NO 擬似ダイアログ（子画面の中）

        [Test, Basis("EV-ORD-403"), Basis("OD-T5"), Basis("DEC-ORD-55"), Basis("規約：同時に当たるメッセージ"), Basis("規約：WebForms 確認ダイアログ")]
        public async Task 取消_確認して承認すると未出荷に戻る()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await AskCancelAsync(dlg);
            // 確認を出す送信は DB を変えない
            TestData.OrderRow before = TestData.GetOrder(e.O);
            Assert.That(before.ShippedDate, Is.EqualTo(Shipped0405));
            Assert.That(before.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            await AnswerAsync(dlg, true);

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

        [Test, Basis("EV-ORD-403"), Basis("規約：WebForms 確認ダイアログ")]
        public async Task 取消_確認でいいえなら何もしない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await SetAsync(dlg, "#shipFreight", "30");
            await SelectAsync(dlg, "#shipShipVia", e.S1.ToString());
            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, false);

            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToBeHiddenAsync();
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync(NumRe(30m));
            await Expect(dlg.Locator("#shipShipVia")).ToHaveValueAsync(e.S1.ToString());
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(Shipped0405));
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-403 手順 9")]
        public async Task 取消_成功の後に親を再読み込みしても二重に戻さない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);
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

            IPage dlg = await OpenFromDetailAsync(e.O);
            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);

            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Empty);
            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-203"), Basis("DEC-ORD-78"), Basis("DEC-ORD-22")]
        public async Task 取消_詳細から取り消した後の削除は競合しない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            await OpenDetailAsync(e.O);
            await Expect(Loc("#btnMain1")).ToBeDisabledAsync();   // 出荷済は削除できない
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);
            await ExpectParentReloadedAsync();
            await Expect(Loc("#status")).ToHaveTextAsync("未出荷");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            await DeleteOnParentAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + e.O + " を削除しました。"));   // ERR-CONFLICT にならない
            Assert.That(TestData.CountOrders(e.O), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-403"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-53"), Basis("規約：同時に当たるメッセージ")]
        public async Task 取消_競合は最新を再表示する()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            TestData.BumpOrder(e.O, 99m);
            await AskCancelAsync(dlg);
            await AnswerAndStayAsync(dlg);

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgConflict));
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipFreight")).ToHaveValueAsync(NumRe(99m));
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            TestData.DeleteOrder(e.O);
            await AskCancelAsync(dlg);   // 確認を出す送信は DB を読まないので、確認が出る
            await AnswerAsync(dlg, true);

            await ExpectParentReloadedAsync();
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷情報を更新");
            TestData.UnshipOrder(e.O);   // ShippedDate = NULL・RowVersion + 1・在庫を戻す（P1 = 10・P2 = 5）
            if (operation == "確定")
            {
                await PostAsync(dlg, "#btnMain1");
            }
            else
            {
                await AskCancelAsync(dlg);
                await AnswerAndStayAsync(dlg);
            }

            await ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgConflict));
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipStatus")).ToHaveTextAsync("未出荷");
            await Expect(dlg.Locator("#btnMain1")).ToHaveAccessibleNameAsync("出荷確定");
            await Expect(dlg.Locator("#btnMain2")).ToBeDisabledAsync();
            await Expect(dlg.Locator("#shipStockList")).ToBeVisibleAsync();
            await Expect(Rows(dlg)).ToHaveCountAsync(2);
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

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(dlg, "#shipShippedDate");
            await AskCancelAsync(dlg);   // 入力途中でも止められず確認が出る
            await AnswerAsync(dlg, true);

            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [Test, Basis("規約：画面共通（日付の入力。確認をサーバが出し項目が空で描き直される作りでも黙って消さない。決定のレポートの決定 5 で、そう読んだ）"), Basis("EV-ORD-403"), Basis("VAL-DATE"), Basis("DEC-CMN-05")]
        public async Task 取消_出荷日が入力途中のまま確認でいいえなら出荷日の直下に形式の違反を出す()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(dlg, "#shipShippedDate");
            await AskCancelAsync(dlg);   // 入力途中でも止められず確認が出る
            await AnswerAsync(dlg, false);

            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToBeHiddenAsync();
            Assert.That(dlg.IsClosed, Is.False, "子画面に留まる");
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);   // 黙って消さない
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveClassAsync(Danger);
            await Expect(dlg.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#shipFreightError")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(Shipped0405));
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        // ================================================================ 4.5 閉じる（EV-ORD-404）

        [Test, Basis("EV-ORD-404"), Basis("F-5"), Basis("EV-ORD-108")]
        public async Task 閉じる_一覧は変更がなくても再読み込みする()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("62.50");
            TestData.BumpOrder(e.O, 99m);
            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToHaveCountAsync(0);
            await CloseDialogAsync(dlg);

            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("149.00", new LocatorAssertionsToHaveTextOptions { Timeout = 15000 });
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

            IPage dlg = await OpenFromDetailAsync(e.O);
            TestData.ShipOrder(e.O);
            await CloseDialogAsync(dlg);

            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Today, new LocatorAssertionsToHaveTextOptions { Timeout = 15000 });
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

            IPage dlg = await OpenFromDetailAsync(e.O);
            TestData.BumpOrder(e.O, 99.00m);
            await CloseDialogAsync(dlg);

            await Expect(Loc("#freight")).ToHaveTextAsync("99.00", new LocatorAssertionsToHaveTextOptions { Timeout = 15000 });   // 再読み込みされた
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            await DeleteOnParentAsync();

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + e.O + " を削除しました。"));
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
            IPage dlg = await OpenByAsync(ListRows.Nth(0).Locator("button.btn-ship"));
            await CloseDialogAsync(dlg);

            await ExpectParentReloadedAsync();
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

            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx");
            await SelectAsync("#CustomerID", k);
            await SelectAsync("#ShippedStatus", "未出荷");
            await ClickAsync("#btnMain1");
            await Expect(ListRows).ToHaveCountAsync(3);
            IPage dlg = await OpenRowDialogAsync(a);
            TestData.ShipOrder(a);
            await CloseDialogAsync(dlg);

            await Expect(ListRows).ToHaveCountAsync(2, new LocatorAssertionsToHaveCountOptions { Timeout = 15000 });
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 2 件");
            await Expect(RowOf(a)).ToHaveCountAsync(0);
            await Expect(RowOf(b)).ToHaveCountAsync(1);
            await Expect(RowOf(c)).ToHaveCountAsync(1);
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-401"), Basis("SC-ORD-04-I05"), Basis("SC-ORD-04-I07")]
        public async Task 閉じる_入力は破棄され開き直すと初期値()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "", null, "-1");
            await PostAsync(dlg, "#btnMain1");   // 検証エラー
            await Expect(dlg.Locator("#shipShippedDateError")).ToHaveTextAsync(NonEmpty);
            await FillShipAsync(dlg, "2198-05-01", null, "99");
            await CloseDialogAsync(dlg);
            await ExpectParentReloadedAsync();

            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.Freight, Is.EqualTo(12.50m));
            Assert.That(db.RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));

            IPage dlg2 = await OpenRowDialogAsync(e.O);
            await Expect(dlg2.Locator("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            await Expect(dlg2.Locator("#shipFreight")).ToHaveValueAsync(NumRe(12.5m));
            await Expect(dlg2.Locator("#shipShippedDateError")).ToHaveTextAsync(Empty);
            await Expect(dlg2.Locator("#shipShipViaError")).ToHaveTextAsync(Empty);
            await Expect(dlg2.Locator("#shipFreightError")).ToHaveTextAsync(Empty);
            await Expect(dlg2.Locator("#messageArea")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-404"), Basis("規約：日付の入力（cmn-framework.md「画面共通」）"), Basis("DEC-CMN-14")]
        public async Task 閉じる_日付が入力途中でも確認なしで閉じて入力を捨てる()
        {
            Es e = NewEs();

            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await DateInput.TypePartialAsync(dlg, "#shipShippedDate");
            TestData.BumpOrder(e.O, 99m);
            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToHaveCountAsync(0);
            await CloseDialogAsync(dlg);   // 閉じるが止められない

            Assert.That(dialogs, Is.Empty, "閉じるは確認を出さない");
            await Expect(RowOf(e.O).Locator("td").Nth(7)).ToHaveTextAsync("149.00", new LocatorAssertionsToHaveTextOptions { Timeout = 15000 });   // 再読み込みされた
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));

            IPage dlg2 = await OpenRowDialogAsync(e.O);
            await Expect(dlg2.Locator("#shipShippedDate")).ToHaveValueAsync(TodayIso);
            Assert.That(await DateInput.IsBadInputAsync(dlg2, "#shipShippedDate"), Is.False, "開き直すと入力途中の値は残らない");
            await Expect(dlg2.Locator("#shipShippedDateError")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 4.6 二重送信（FxDoubleTransmissionCheck）と、古い完了メッセージ

        [Test, Basis("DEC-ORD-85"), Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-402"), Basis("OD-T5")]
        public async Task 出荷_確定の送信中の2回目の押下は送らない()
        {
            Es e = NewEs();
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(dlg, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(dlg, "#btnMain1", posts);

            await ExpectDialogClosedAsync(dlg);
            await ExpectListMessageAsync(e.O, "の出荷情報を更新しました。");   // 領域はこの 1 行だけ（ERR-CONFLICT の行が無い）
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(7));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(3));
        }

        [Test, Basis("DEC-ORD-85"), Basis("規約：WebForms 二重送信の防止"), Basis("EV-ORD-403"), Basis("OD-T5")]
        public async Task 出荷_取消の送信中の2回目の押下は送らない()
        {
            Es e = NewEs(7, 3, Shipped0405, 7.25m);
            IPage dlg = await OpenFromListAsync(e.K, e.O);
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(dlg, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(dlg, "#btnMain2", posts);

            // 確認を出す送信の応答が届くと、確認ダイアログが 1 つ出る。その時点で、POST は 1 件（2 回目は止められた）
            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
            await Expect(ConfirmFrame(dlg).Locator("#lblmessage")).ToHaveTextAsync(MsgCancelConfirm);
            await Expect(dlg.Locator("#AjaxYesNoPseudoDialog")).ToHaveCountAsync(1);
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            Assert.That(TestData.GetOrder(e.O).RowVersion, Is.EqualTo(1), "確認を出す送信は DB を変えない");

            await AnswerAsync(dlg, true);

            await ExpectListMessageAsync(e.O, "の出荷を取り消しました。");
            Assert.That(posts.Count, Is.EqualTo(2), "POST の合計は、確認を出す 1 件と「はい」の 1 件");
            TestData.OrderRow db = TestData.GetOrder(e.O);
            Assert.That(db.ShippedDate, Is.Null);
            Assert.That(db.RowVersion, Is.EqualTo(2));
            Assert.That(TestData.GetUnitsInStock(e.P1), Is.EqualTo(10));
            Assert.That(TestData.GetUnitsInStock(e.P2), Is.EqualTo(5));
        }

        [TestCase("確定")]
        [TestCase("取消")]
        [Basis("EV-ORD-402"), Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-52"), Basis("DEC-ORD-91"), Basis("ERR-NOTFOUND"), Basis("規約：画面共通")]
        public async Task 確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない(string operation)
        {
            bool confirm = operation == "確定";
            Es e = confirm ? NewEs() : NewEs(7, 3, Shipped0405, 7.25m);
            int o2 = confirm ? data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31))
                             : NewEsOrder(e, Shipped0405, 7.25m);

            await ListSearchAsync(e.K);
            await ClickOrderIdLinkAsync(e.O);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            if (confirm) await FillShipAsync(dlg, "2198-05-01", e.S1, "20");

            // 確定・取消が DB に届く POST（確定は子画面の 1 回目、取消は確認の後の 2 回目）だけを捕まえ、
            // サーバにコミットさせてから受注を消し、成功の応答を返す（応答の後の、親の再読み込みより前に受注が消える）
            int target = confirm ? 1 : 2;
            await dlg.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "POST" && Interlocked.Increment(ref routed) == target)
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
            if (confirm)
            {
                await PostAsync(dlg, "#btnMain1");
            }
            else
            {
                await AskCancelAsync(dlg);
                await AnswerAsync(dlg, true);
            }

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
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
            await ClickOrderIdLinkAsync(o2);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#btnBack")).ToBeEnabledAsync();
            await Loc("#btnBack").ClickAsync();
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("EV-ORD-404"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-28"), Basis("規約：同時に当たるメッセージ")]
        public async Task 閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND()
        {
            Es e = NewEs();
            int o2 = data.NewOrder(customerId: e.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));

            await ListSearchAsync(e.K);
            await ClickOrderIdLinkAsync(e.O);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            TestData.DeleteOrder(e.O);
            await CloseDialogAsync(dlg);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));   // 閉じるは更新しないので、ほかのメッセージは出ない
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(e.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(e.O)).ToHaveCountAsync(0);
            await Expect(RowOf(o2)).ToHaveCountAsync(1);
        }

        // ================================================================ 詳細の知らせを DEC-CMN-20 に合わせる（OrdTfEditCatchup。EC-10・EC-11）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCatchup-webforms-tests.md の 4.5。

        private const string MsgShipped = "出荷済の受注は編集できません。";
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

        /// <summary>詳細の #btnEdit を押し、ポストバックの応答（印が消えて新しい文書に替わる）を待つ（OrdTfDetailScreenTests の同名と同じ中身）</summary>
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

        /// <summary>
        /// 編集の画面（URL を直接開く）で #Freight を 7 に変え（ポストバック）、beforeSave（他の利用者の更新を模す）を呼んでから保存し、詳細が出るまで待つ
        /// </summary>
        private async Task SaveEditedAsync(int o, Action beforeSave)
        {
            await page.GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=" + o);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
            await Expect(Loc("#Freight")).ToBeVisibleAsync();
            await Loc("#Freight").FillAsync("7");
            await page.EvaluateAsync("() => { window.__pbOld = true; }");
            await page.RunAndWaitForResponseAsync(() => Loc("#Freight").BlurAsync(), r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForFunctionAsync("() => !window.__pbOld", null, new PageWaitForFunctionOptions { Timeout = 60000 });
            if (beforeSave != null) beforeSave();
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(() => page.ClickAsync("#btnMain1"), r => r.Request.Method == "POST" && r.Url.Contains("OrdTfEdit.aspx"),
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
        }

        /// <summary>
        /// 詳細に出ている知らせの後に、子画面を開いて閉じる（EC-10・EC-11 共通）。
        /// 他の利用者の更新（BumpOrder）で親の再読み込みが起きたことを示し、前の知らせが残らないことを確かめる。rowsAfterClose が無ければ領域は空
        /// </summary>
        private async Task OpenAndCloseThenExpectNoCarriedAsync(int o, params MsgRow[] rowsAfterClose)
        {
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            TestData.BumpOrder(o, 99.00m);   // 親の再読み込みが起きたことの印

            await CloseDialogAsync(dlg);

            await Expect(Loc("#freight")).ToHaveTextAsync("99.00", new LocatorAssertionsToHaveTextOptions { Timeout = 15000 });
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
                IPage dlg = await OpenFromDetailAsync(o);
                await FillShipAsync(dlg, "2198-05-01", e.S1, "20");
                await PostAsync(dlg, "#btnMain1");
                await ExpectDialogClosedAsync(dlg);
                if (kind == "確定")
                    await ExpectListMessageAsync(o, "の出荷情報を更新しました。");
                else
                {
                    await ExpectParentReloadedAsync();
                    await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgMissing), InfoRow("受注 ID " + o + " の出荷情報を更新しました。"));
                    after = new[] { WarningRow(MsgMissing) };
                }
            }
            else if (kind == "取消")
            {
                Es e = NewEs(7, 3, Shipped0405, 7.25m);
                o = e.O;
                IPage dlg = await OpenFromDetailAsync(o);
                await AskCancelAsync(dlg);
                await AnswerAsync(dlg, true);
                await ExpectListMessageAsync(o, "の出荷を取り消しました。");
            }
            else if (kind == "保存")
            {
                o = NewSavableOrder();
                await SaveEditedAsync(o, null);
                await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を保存しました。"));
            }
            else
            {
                Es e = NewEs();
                o = e.O;
                await OpenDetailAsync(o);
                await Expect(Loc("#btnEdit")).ToBeEnabledAsync();
                TestData.ShipOrder(o);
                await ClickEditAsync();   // 遷移せずエラー（詳細を最新に表示し直す）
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
                await page.GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=" + o);
                await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
                await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
            }
            else
            {
                if (kind == "保存の衝突と出荷済")
                    await SaveEditedAsync(o, () => TestData.ShipOrder(o));   // 出荷日が入り RowVersion + 1（衝突と出荷済が同時）
                else
                    await SaveEditedAsync(o, () => TestData.SetShippedDate(o, DateTime.Today));   // 出荷日だけ（RowVersion は変えない。DEC-ORD-100）
                if (kind == "保存の衝突と出荷済")
                    await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), ErrorRow(MsgShipped));
                else
                    await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
            }

            await OpenAndCloseThenExpectNoCarriedAsync(o);
        }

        // ================================================================ 出荷ダイアログの ERR-NOTFOUND で、保持したページが無くなっている道（OrdTfNotFoundPage。NP-1〜NP-9）
        // 仕様：docs/spec/test3-testfirst-OrdTfNotFoundPage-webforms-tests.md の 4 章。補助は ListPageReturn.cs（OrdTfPageReturn の A で、5 クラスの写しを共通にした）。
        // 戻った一覧の確かめは親（page）の要素を読む（子画面 dlg にも #messageArea・#btnMain1・#btnMain2 がある）。

        [Test, Basis("EV-ORD-401"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-51"), Basis("DEC-ORD-111"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(page, k, ids);
            TestData.DeleteOrder(ids[0]);
            ILocator btn = RowOf(ids[0]).Locator("button.btn-ship");
            await Expect(btn).ToBeEnabledAsync();
            await page.EvaluateAsync("() => { window.__shipBefore = true; }");   // 古い一覧に印（親が再読み込みされると消える）

            await btn.ClickAsync();   // 子画面の取得が ERR-NOTFOUND。子画面の開閉は待たない
            await page.WaitForFunctionAsync("() => !window.__shipBefore", null, new PageWaitForFunctionOptions { Timeout = 30000 });
            await page.WaitForLoadStateAsync(LoadState.Load);

            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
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

            await Loc("#btnShip").ClickAsync();   // 子画面の取得が ERR-NOTFOUND。子画面の開閉は待たない

            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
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
            IPage dlg = await OpenRowDialogAsync(ids[0]);
            await FillShipAsync(dlg, "2198-05-01", s, null);
            TestData.DeleteOrder(ids[0]);

            await PostAsync(dlg, "#btnMain1");   // 確定が ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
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
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await FillShipAsync(dlg, "2198-05-01", s, null);
            TestData.DeleteOrder(ids[0]);

            await PostAsync(dlg, "#btnMain1");   // 確定が ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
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
            IPage dlg = await OpenRowDialogAsync(ids[0]);
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[0]);

            await AskCancelAsync(dlg);   // 確認を出す送信は DB を読まないので、確認が出る
            await AnswerAsync(dlg, true);   // 「はい」の別のポストバックが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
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
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            TestData.DeleteOrder(ids[0]);

            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);   // 「はい」の別のポストバックが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));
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
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            TestData.DeleteOrder(ids[0]);

            await CloseDialogAsync(dlg);   // 詳細の再読み込みが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound));   // 閉じるは更新しないので、ほかの知らせは出ない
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
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await FillShipAsync(dlg, "2198-05-01", s, null);
            await RouteDeleteAfterFirstPostAsync(dlg, hook, ids[0], 1);

            await PostAsync(dlg, "#btnMain1");   // 確定はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check,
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
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await RouteDeleteAfterFirstPostAsync(dlg, hook, ids[0], 2);   // 確認を出す送信が 1 番目の POST、「はい」が 2 番目

            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);   // 取消はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, ids, check,
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。"));
        }

        // ================================================================ 出荷ダイアログ（子画面）の成功・閉じるの後の再検索で、保持したページが無くなっている道（OrdTfPageReturn。OP-1〜OP-3）
        // 仕様：docs/spec/test3-testfirst-OrdTfPageReturn-webforms-tests.md の B 章。補助は ListPageReturn.cs（変えない）。
        // 戻った一覧の確かめは親（page）の要素を読む（子画面 dlg にも #messageArea・#btnMain1・#btnMain2 がある）。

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
        /// K の受注 41 件の最後のページ（i = 1 の 1 行）を開き、その行の出荷ダイアログ（子画面）を開いた後で、テストが作った i = 2 の受注（ids[1]）を消す
        /// （総件数 40・2 ページ。親の画面はまだ 3 ページ目のまま。操作の対象 i = 1 は消さない）。子画面を返す
        /// </summary>
        private async Task<IPage> OpenAndVanishAsync(string k, List<int> ids)
        {
            await OpenLastPageAsync(page, k, ids);
            IPage dlg = await OpenRowDialogAsync(ids[0]);
            TestData.DeleteOrder(ids[1]);
            Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            return dlg;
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
            IPage dlg = await OpenAndVanishAsync(k, ids);
            await FillShipAsync(dlg, "2198-05-01", s, null);

            await PostAsync(dlg, "#btnMain1");   // 確定は成功する（ERR-NOTFOUND ではない）

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.EqualTo(new DateTime(2198, 5, 1)));
                    Assert.That(db.RowVersion, Is.EqualTo(2));
                    Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(9));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                    Assert.That(dialogs, Is.Empty, "確認は YES/NO 擬似ダイアログなので、ネイティブの確認は出ない");
                },
                InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。"));
            await ExpectNoDialogAsync();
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
            IPage dlg = await OpenAndVanishAsync(k, ids);
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();

            await AskCancelAsync(dlg);   // 確認を出す送信は DB を読まない
            await AnswerAsync(dlg, true);   // 「はい」の別のポストバックで取消は成功する（ERR-NOTFOUND ではない）

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.Null);
                    Assert.That(db.RowVersion, Is.EqualTo(2));
                    Assert.That(TestData.GetUnitsInStock(p), Is.EqualTo(11));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                    Assert.That(dialogs, Is.Empty, "確認は YES/NO 擬似ダイアログなので、ネイティブの確認は出ない");
                },
                InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。"));
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-108"), Basis("EV-ORD-404"), Basis("F-5"), Basis("DEC-ORD-113"), Basis("DEC-ORD-51"), Basis("DEC-ORD-23"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 閉じる_一覧からの閉じるの後に保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            IPage dlg = await OpenAndVanishAsync(k, ids);

            await CloseDialogAsync(dlg);

            await ExpectParentReloadedAsync();
            await ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check,
                () =>
                {
                    TestData.OrderRow db = TestData.GetOrder(ids[0]);
                    Assert.That(db.ShippedDate, Is.Null);
                    Assert.That(db.RowVersion, Is.EqualTo(1));
                    Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40));
                    Assert.That(TestData.CountOrders(ids[1]), Is.EqualTo(0));
                    Assert.That(dialogs, Is.Empty, "閉じるでは確認は出ない");
                });
            await ExpectNoDialogAsync();
        }

        // ================================================================ 出荷ダイアログ（子画面）の確定・取消の ERR-NOTFOUND で、保持したページが残る形（OrdTfShipNotFoundKept。KP-1〜KP-4）
        // 仕様：docs/spec/test3-testfirst-OrdTfShipNotFoundKept-webforms-tests.md の 4 章。補助は ListPageReturn.cs（足した 3 つ。既存は変えない）。
        // 戻った一覧の確かめは親（page）の要素を読む（子画面 dlg にも #messageArea・#btnMain1・#btnMain2 がある）。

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

        /// <summary>子画面を開いた後・確定（取消）の前に、対象の受注を消す（総件数 24・2 ページ）。一覧から開いたときは、親の画面はまだ「2 / 2 ページ」のまま</summary>
        private async Task VanishTargetAsync(KeptData d, bool fromList)
        {
            TestData.DeleteOrder(d.Target);
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            if (fromList) await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
        }

        /// <summary>戻った一覧の確かめの直後の DB の確かめ（H-19〜H-20）</summary>
        private void AssertKeptAfter(KeptData d)
        {
            Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo(10));
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            Assert.That(TestData.CountOrders(d.Target), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-108"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            IPage dlg = await OpenRowDialogAsync(d.Target);
            await FillShipAsync(dlg, "2198-05-01", d.S, null);
            await VanishTargetAsync(d, true);

            await PostAsync(dlg, "#btnMain1");   // 確定が ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptAfter(d), ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await FillShipAsync(dlg, "2198-05-01", d.S, null);
            await VanishTargetAsync(d, false);

            await PostAsync(dlg, "#btnMain1");   // 確定が ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptAfter(d), ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-108"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-51"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            IPage dlg = await OpenRowDialogAsync(d.Target);
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await VanishTargetAsync(d, true);

            await AskCancelAsync(dlg);   // 確認を出す送信は DB を読まないので、確認が出る
            await AnswerAsync(dlg, true);   // 「はい」の別のポストバックが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptAfter(d), ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-52"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await VanishTargetAsync(d, false);

            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);   // 「はい」の別のポストバックが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptAfter(d), ErrorRow(MsgNotFound));
            await ExpectNoDialogAsync();
        }

        // ================================================================ 出荷ダイアログ（子画面）の確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形（OrdTfShipReloadKept。RK-1・RK-2）
        // 仕様：docs/spec/test3-testfirst-OrdTfShipReloadKept-webforms-tests.md の 4 章。補助は ListPageReturn.cs（既存のものだけ。足していない）。
        // 戻った一覧の確かめは親（page）の要素を読む（子画面 dlg にも #messageArea・#btnMain1・#btnMain2 がある）。

        /// <summary>
        /// 確定・取消が成功し（コミット済）、詳細の再読み込みの前に対象の受注が消えた後の、戻った一覧の確かめの直後の DB の確かめ（H-19'・H-20）。
        /// 在庫は、確定 9（10 − 数量 1）・取消 11（10 + 数量 1）。消した受注は DB に無いので、コミットされたことはテストが作った商品 P の在庫で見る
        /// </summary>
        private void AssertKeptCommittedAfter(KeptData d, bool cancel)
        {
            Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo(cancel ? 11 : 9));
            Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24));
            Assert.That(TestData.CountOrders(d.Target), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-402"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す(string check)
        {
            KeptData d = NewKept(false);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await FillShipAsync(dlg, "2198-05-01", d.S, null);
            await RouteDeleteAfterFirstPostAsync(dlg, hook, d.Target, 1);

            await PostAsync(dlg, "#btnMain1");   // 確定はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectDialogClosedAsync(dlg);
            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptCommittedAfter(d, false),
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + d.Target + " の出荷情報を更新しました。"));
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-403"), Basis("EV-ORD-205"), Basis("EV-ORD-201"), Basis("ERR-NOTFOUND"), Basis("F-4"), Basis("DEC-ORD-91"), Basis("DEC-ORD-28"), Basis("DEC-ORD-04"), Basis("DEC-ORD-19"), Basis("DEC-ORD-55"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17"), Basis("規約：同時に当たるメッセージ")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す(string check)
        {
            KeptData d = NewKept(true);
            await OpenKeptSecondPageAsync(page, d.K, d.Ids);
            await OpenDetailFromKeptPageAsync(page, d.Ids);
            IPage dlg = await OpenByAsync(Loc("#btnShip"));
            await Expect(dlg.Locator("#btnMain2")).ToBeEnabledAsync();
            await RouteDeleteAfterFirstPostAsync(dlg, hook, d.Target, 2);   // 確認を出す送信が 1 番目の POST、「はい」が 2 番目

            await AskCancelAsync(dlg);
            await AnswerAsync(dlg, true);   // 取消はコミットされ、その後の詳細の再読み込みが ERR-NOTFOUND

            await ExpectParentReloadedAsync();
            await ExpectKeptPageReturnAsync(page, data, d.K, d.Ids, check, () => AssertKeptCommittedAfter(d, true),
                ErrorRow(MsgNotFound), InfoRow("受注 ID " + d.Target + " の出荷を取り消しました。"));
            await ExpectNoDialogAsync();
        }
    }
}
