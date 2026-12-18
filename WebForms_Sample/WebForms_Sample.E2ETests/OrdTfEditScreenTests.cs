using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static WebForms_Sample.E2ETests.MessageRows;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 受注詳細（登録・編集。SC-ORD-03）の画面のテスト（WebForms_Sample ＝ net48 ASP.NET Web Forms）。
    /// 仕様：docs/spec/test3-testfirst-OrdTfEditCase13-webforms-tests.md の 4 章（C-1〜C-78 と C-74b。C-26〜C-28・C-73 は OrdTfDetailScreenTests）。
    /// B層で確かめること（検証の全項目・金額の丸め・明細の行ごとの適用とロールバック）は繰り返さない。
    /// 値を変える操作はポストバック（仕様 1.4）。押す前に文書に印を付け、応答の後に印が消える（新しい文書に替わる）のを待つ。
    /// 確認は OpenTouryo の YES/NO 擬似ダイアログ（window.confirm でない）。
    /// </summary>
    public class OrdTfEditScreenTests
    {
        private const string MsgNotFound = "対象のデータは存在しません。";
        private const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";
        private const string MsgShipped = "出荷済の受注は編集できません。";
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";
        private const string MsgDup = "この商品は既に明細に存在します。数量を変更してください。";
        private const string MsgStock = "在庫数を超えています。";
        private const string MsgCancel = "入力内容は保存されません。よろしいですか？";

        /// <summary>E2E の受注日は 2198 年（B層のテストは 2199 年）</summary>
        private static readonly DateTime Start2198 = new DateTime(2198, 1, 1);

        private static readonly Regex Danger = new Regex(@"\btext-danger\b");
        private static readonly Regex Info = new Regex(@"\btext-info\b");
        private static readonly Regex Warning = new Regex(@"\btext-warning\b");
        private static readonly Regex Empty = new Regex(@"^\s*$");
        private static readonly Regex NonEmpty = new Regex(@"\S");

        private IBrowserContext context;
        private IPage page;
        private TestData data;

        [SetUp]
        public async Task SetUpAsync()
        {
            data = new TestData();
            hook.Reset();
            context = await AppHost.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = AppHost.BaseUrl });
            page = await context.NewPageAsync();
            page.SetDefaultTimeout(5000);
            // 初回のナビゲーション（アプリの再ビルド・ビューのコンパイルの直後）は 5 秒を超えることがあるので、長く待つ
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
            if (hook.Error != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：" + hook.Error);
        }

        // ================================================================ 操作の部品
        // 要素が無いときに、操作が待ち続けて TimeoutException になるのではなく、Expect で落ちるように、操作の前に Expect で待つ。

        private ILocator Loc(string selector) { return page.Locator(selector); }

        private ILocator ListRows { get { return page.Locator("#orderList tbody tr"); } }

        private ILocator ListCell(int row, int col) { return ListRows.Nth(row).Locator("td").Nth(col); }

        private ILocator Lines { get { return page.Locator("#lineList tbody tr"); } }

        /// <summary>明細入力表の i 行目（0 始まり）</summary>
        private ILocator Row(int i) { return Lines.Nth(i); }

        private ILocator DetailRows { get { return page.Locator("#detailList tbody tr"); } }

        /// <summary>画面の移動が済んだ後の確かめ（初回のコンパイルを待つため、待ちは長い）</summary>
        private static readonly LocatorAssertionsToBeVisibleOptions Long = new LocatorAssertionsToBeVisibleOptions { Timeout = 60000 };

        private static readonly LocatorAssertionsToBeVisibleOptions SlowVisible = Long;

        /// <summary>
        /// ポストバックを起こす操作（仕様 1.4）。押す前に今の文書に印（window.__pbOld）を付け、POST の応答を待ち、印が消える（新しい文書に替わる）のを待つ。
        /// 応答が届いた時点では前のページが読み込み済みのまま残ることがあり、待たないと「〜のまま」の期待が古い画面で先に通る。
        /// Redirect する操作も、遷移先の文書に替わった時点で印が消える。
        /// </summary>
        private async Task PostbackAsync(Func<Task> action)
        {
            await page.EvaluateAsync("() => { window.__pbOld = true; }");
            await page.RunAndWaitForResponseAsync(action, r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForFunctionAsync("() => !window.__pbOld", null, new PageWaitForFunctionOptions { Timeout = 60000 });
        }

        /// <summary>同じ値の確定は change が起きずポストバックしない（仕様 1.4）。数値としても比べる</summary>
        private static bool SameValue(string current, string value)
        {
            if (current == value) return true;
            decimal a, b;
            return decimal.TryParse(current, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out a)
                && decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out b) && a == b;
        }

        /// <summary>選ぶ。顧客（#CustomerID）はポストバックする。担当者・配送業者はしない</summary>
        private async Task SelectAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            if (selector == "#CustomerID") await PostbackAsync(() => page.SelectOptionAsync(selector, value));
            else await page.SelectOptionAsync(selector, value);
        }

        /// <summary>入力して確定する（change を発火させる）。送料（#Freight）はポストバックする。ほかの入力はしない</summary>
        private async Task SetAsync(string selector, string value)
        {
            await Expect(Loc(selector)).ToBeVisibleAsync();
            if (selector == "#Freight") await SetPostAsync(Loc(selector), value);
            else
            {
                await page.FillAsync(selector, value);
                await page.Locator(selector).BlurAsync();
            }
        }

        private async Task SetPostAsync(ILocator input, string value)
        {
            if (SameValue(await input.InputValueAsync(), value)) return;   // change が起きない
            await input.FillAsync(value);
            await PostbackAsync(() => input.BlurAsync());
        }

        /// <summary>ポストバックするボタンを押す（行削除・明細行追加・保存・キャンセル・一覧のボタンなど）</summary>
        private async Task ClickAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await PostbackAsync(() => page.ClickAsync(selector));
        }

        /// <summary>送信を画面の script が止める操作（POST が出ない）。ポストバックの待ちを通さない</summary>
        private async Task ClickNoPostAsync(string selector)
        {
            await Expect(Loc(selector)).ToBeEnabledAsync();
            await page.ClickAsync(selector);
        }

        private async Task LineSelectAsync(int row, int productId)
        {
            ILocator sel = Row(row).Locator(".line-product");
            await Expect(sel).ToBeVisibleAsync();
            await PostbackAsync(() => sel.SelectOptionAsync(productId.ToString()));
        }

        /// <summary>行の商品を空白に戻す</summary>
        private async Task LineSelectEmptyAsync(int row)
        {
            ILocator sel = Row(row).Locator(".line-product");
            await Expect(sel).ToBeVisibleAsync();
            await PostbackAsync(() => sel.SelectOptionAsync(""));
        }

        private async Task LineSetAsync(int row, string cls, string value)
        {
            ILocator input = Row(row).Locator("." + cls);
            await Expect(input).ToBeVisibleAsync();
            await SetPostAsync(input, value);
        }

        // ---------------------------------------------------------------- 確認ダイアログ（OpenTouryo の YES/NO 擬似ダイアログ。仕様 1.2・1.4）

        private ILocator ConfirmDialog { get { return page.Locator("#AjaxYesNoPseudoDialog"); } }

        private IFrameLocator ConfirmFrame { get { return page.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame"); } }

        /// <summary>確認ダイアログが 1 つ出ている（文言を渡したときは文言も）</summary>
        private async Task ExpectDialogAsync(string message = null)
        {
            await Expect(ConfirmDialog).ToBeVisibleAsync(SlowVisible);
            await Expect(ConfirmDialog).ToHaveCountAsync(1);
            if (message != null) await Expect(ConfirmFrame.Locator("#lblmessage")).ToHaveTextAsync(message);
        }

        /// <summary>確認ダイアログが出ていない（直前のポストバックの結果を Expect で待ってから呼ぶ）</summary>
        private async Task ExpectNoDialogAsync()
        {
            await QuietAsync();
            await Expect(ConfirmDialog).ToHaveCountAsync(0);
        }

        /// <summary>確認ダイアログの「はい」「いいえ」を押す。どちらもフォームを送信する（別のポストバック）</summary>
        private async Task AnswerAsync(bool yes)
        {
            ILocator button = ConfirmFrame.Locator(yes ? "#btnYes" : "#btnNo");
            await Expect(button).ToBeVisibleAsync();
            await PostbackAsync(() => button.ClickAsync());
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

        /// <summary>保存（#btnMain1）を押し、保存の POST（OrdTfEdit.aspx への POST。302 でよい）の応答を待つ。応答の後に DB を読むため（WaitForLoadStateAsync は押した直後の前のページの状態ですぐ戻るので使わない）</summary>
        private async Task ClickSaveAndWaitPostAsync()
        {
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.RunAndWaitForResponseAsync(async () => await page.ClickAsync("#btnMain1"),
                r => r.Request.Method == "POST" && r.Url.Contains("OrdTfEdit.aspx"));
        }

        /// <summary>編集を開き、#ShipCity を Osaka に変え、他の利用者の出荷確定（ShipOrder）を模す。出荷確定の後の RowVersion を返す</summary>
        private async Task<int> OpenEditChangeAndShipAsync(int o)
        {
            await OpenEditAsync(o);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await SetAsync("#ShipCity", "Osaka");
            TestData.ShipOrder(o);
            return TestData.GetOrder(o).RowVersion;
        }

        private const string ListUrl = "/Aspx/OrdTf/OrdTf.aspx";

        private async Task OpenNewAsync() { await page.GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=new"); }

        private async Task OpenEditAsync(int orderId) { await page.GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=" + orderId); }

        private async Task OpenDetailAsync(int orderId) { await page.GotoAsync("/Aspx/OrdTf/OrdTfDetail.aspx?id=" + orderId); }

        /// <summary>数値の入力欄の値（0 と 0.00 のどちらでもよい）に当たる正規表現</summary>
        private static Regex NumRe(decimal v)
        {
            string s = v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return s.Contains(".") ? new Regex("^" + Regex.Escape(s) + "0*$") : new Regex("^" + Regex.Escape(s) + @"(\.0+)?$");
        }

        /// <summary>顧客を選んで一覧を検索する</summary>
        private async Task ListSearchAsync(string customerId)
        {
            await page.GotoAsync(ListUrl);
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
            await page.SelectOptionAsync("#CustomerID", customerId);   // 一覧の顧客はポストバックしない
            await ClickAsync("#btnMain1");
        }

        private async Task ExpectListAsync(IList<int> ids)
        {
            await Expect(ListRows).ToHaveCountAsync(ids.Count);
            for (int i = 0; i < ids.Count; i++)
                await Expect(ListCell(i, 0)).ToHaveTextAsync(ids[i].ToString());
        }

        /// <summary>i 番目（1 から）の受注 = ids[i - 1]。新しい順（i の降順）で topI から bottomI まで</summary>
        private static List<int> Range(List<int> ids, int topI, int bottomI)
        {
            List<int> r = new List<int>();
            for (int i = topI; i >= bottomI; i--) r.Add(ids[i - 1]);
            return r;
        }

        private async Task ExpectNotFoundListAsync()
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
        }

        /// <summary>商品 P1（単価 10.00）・P2（単価 20.00）、顧客 K（電話などあり）・担当者 E・配送業者 S を作る</summary>
        private sealed class Ctx
        {
            public string K, K2;
            public int E, S, P1, P2;
            public string EName;
        }

        private Ctx NewCtx()
        {
            Ctx c = new Ctx();
            c.K = data.NewCustomer('K', phone: "03-1111-1111", address: "A1", city: "C1", region: "R1", postalCode: "P1", country: "Jp");
            c.K2 = data.NewCustomer('L', phone: "03-2222-2222", address: "A2", city: "C2", region: "R2", postalCode: "P2", country: "Us");
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('F');
            c.E = data.NewEmployee(last, first);
            c.EName = last + " " + first;
            c.S = data.NewShipper();
            c.P1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 100);
            c.P2 = data.NewProduct(mark: 'B', unitPrice: 20.00m, unitsInStock: 100);
            return c;
        }

        /// <summary>編集用の受注（K・E・S、受注日 2198/03/05、要求納期 2198/04/01、送料 5.00、Ship* の値）</summary>
        private int NewEditOrder(Ctx c)
        {
            return data.NewOrder(customerId: c.K, employeeId: c.E, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1),
                shipVia: c.S, freight: 5.00m, shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
        }

        // ================================================================ 登録の表示（EV-ORD-301）

        [Test, Basis("EV-ORD-301"), Basis("DEC-ORD-88"), Basis("SC-ORD-03-B02"), Basis("共通仕様 4 節（必須の＊）"), Basis("SC-ORD-03-I01"), Basis("SC-ORD-03-I06"), Basis("SC-ORD-03-I09"), Basis("SC-ORD-03-I16"),
            Basis("SC-ORD-03-I17"), Basis("SC-ORD-03-I18"), Basis("SC-ORD-03-B01"), Basis("SC-ORD-03-B03"), Basis("SC-ORD-03-B04"), Basis("DEC-ORD-39"), Basis("cmn-framework.md の画面共通")]
        public async Task 登録_初期表示()
        {
            NewCtx();

            await OpenNewAsync();

            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await Expect(Loc("#OrderDate")).ToHaveValueAsync(DateTime.Today.ToString("yyyy-MM-dd"));
            await Expect(Loc("#Freight")).ToHaveValueAsync(NumRe(0m));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync("");
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync("");
            await Expect(Loc("#ShipVia")).ToHaveValueAsync("");
            await Expect(Loc("#RequiredDate")).ToHaveValueAsync("");
            foreach (string id in new[] { "ShipName", "ShipAddress", "ShipCity", "ShipRegion", "ShipPostalCode", "ShipCountry" })
                await Expect(Loc("#" + id)).ToHaveValueAsync("");
            await Expect(Loc("#customerPhone")).ToHaveTextAsync(Empty);
            await Expect(Loc("#customerAddress")).ToHaveTextAsync(Empty);
            await Expect(Lines).ToHaveCountAsync(1);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync("");
            await Expect(Row(0).Locator(".line-discount")).ToHaveValueAsync(NumRe(0m));
            await Expect(Row(0).Locator(".line-quantity")).ToHaveValueAsync(NumRe(1m));
            await Expect(Row(0).Locator(".line-remove")).ToBeDisabledAsync();
            await Expect(Loc("#subtotal")).ToHaveTextAsync("0.00");
            await Expect(Loc("#total")).ToHaveTextAsync("0.00");
            await Expect(Loc("#btnAddLine")).ToBeEnabledAsync();
            await Expect(Loc("#contents #btnMain1")).ToBeEnabledAsync();
            await Expect(Loc("#btnMain1")).ToHaveTextAsync("保存");
            for (int i = 2; i <= 5; i++) await Expect(Loc("#btnMain" + i)).ToBeDisabledAsync();
            // メインボタンは、コンテンツのフッタ部（#footer-buttons）の中にあり、見える（規約：画面共通。#contents はフッタを含み、活性・非活性の確かめは非表示でも通るので、上の確かめでは外でも見えなくても通る）
            for (int i = 1; i <= 5; i++)
                await Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync();
            await Expect(Loc("#btnCancel")).ToBeEnabledAsync();
            await Expect(Loc("#footer-buttons #btnCancel")).ToHaveCountAsync(0);
            // 配置（SC-ORD-03-B01：明細表の上部・B04：画面下部・B02：明細表の各行）
            await Expect(Loc("#footer-buttons #btnAddLine")).ToHaveCountAsync(0);
            await ExpectBeforeAsync("#btnAddLine", "#lineList");
            await ExpectBeforeAsync("#lineList", "#btnCancel");
            await Expect(Loc("#lineList tbody tr .line-remove")).ToHaveCountAsync(1);
            // 必須の「＊」（HLD/Common.md 4 節・DEC-ORD-88）：顧客・担当者・受注日の見出し（label[for]）と、明細の商品・単価・割引率・数量の列見出し
            foreach (string f in new[] { "CustomerID", "EmployeeID", "OrderDate" })
                await Expect(Loc("label[for='" + f + "']")).ToHaveTextAsync(new Regex("＊$"));
            foreach (string h in new[] { "商品", "単価", "割引率", "数量" })
                await Expect(Loc("#lineList thead th").Filter(new LocatorFilterOptions { HasTextRegex = new Regex("^" + h) })).ToHaveTextAsync(new Regex("＊$"));
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            // 入力欄は、受注情報 6 個・出荷先 6 個・明細の各行 4 個だけ
            await Expect(Loc("#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea"))
                .ToHaveCountAsync(16);
        }

        [Test, Basis("EV-ORD-301"), Basis("OD-T3"), Basis("SC-ORD-03-I02"), Basis("SC-ORD-03-I05"), Basis("SC-ORD-03-I08"), Basis("SC-ORD-03-I16")]
        public async Task 登録_選択肢()
        {
            Ctx c = NewCtx();
            int q = data.NewProduct(mark: 'Q', discontinued: true);

            await OpenNewAsync();

            await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
            IReadOnlyList<string> cust = await Loc("#CustomerID option").AllTextContentsAsync();
            Assert.That(cust[0].Trim(), Is.EqualTo(""), "顧客の先頭が空白");
            Assert.That(cust, Does.Contain(data.CustomerNames[c.K]));
            Assert.That(cust, Does.Contain(data.CustomerNames[c.K2]));
            IReadOnlyList<string> emp = await Loc("#EmployeeID option").AllTextContentsAsync();
            Assert.That(emp[0].Trim(), Is.EqualTo(""), "担当者の先頭が空白");
            Assert.That(emp, Does.Contain(c.EName), "担当者 E の選択肢");
            IReadOnlyList<string> shp = await Loc("#ShipVia option").AllTextContentsAsync();
            Assert.That(shp[0].Trim(), Is.EqualTo(""), "配送業者の先頭が空白");
            Assert.That(shp, Does.Contain(data.ShipperNames[c.S]), "配送業者 S の選択肢");
            IReadOnlyList<string> prod = await Row(0).Locator(".line-product option").AllTextContentsAsync();
            Assert.That(prod, Does.Contain(data.ProductNames[c.P1]));
            Assert.That(prod, Does.Contain(data.ProductNames[c.P2]));
            Assert.That(prod, Does.Not.Contain(data.ProductNames[q]), "廃番の商品を含まない");
        }

        // ================================================================ 顧客選択（EV-ORD-302）

        [Test, Basis("EV-ORD-302"), Basis("ORD-T6"), Basis("DEC-ORD-45")]
        public async Task 顧客選択_顧客情報と出荷先の既定値()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);

            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1111-1111");
            await Expect(Loc("#customerAddress")).ToHaveTextAsync(new Regex(@"A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp"));   // 区切りは期待にしない
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("A1");
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("C1");
            await Expect(Loc("#ShipRegion")).ToHaveValueAsync("R1");
            await Expect(Loc("#ShipPostalCode")).ToHaveValueAsync("P1");
            await Expect(Loc("#ShipCountry")).ToHaveValueAsync("Jp");
            await ExpectNoDialogAsync();   // 確認ダイアログは出ない
        }

        [Test, Basis("EV-ORD-302"), Basis("DEC-ORD-32")]
        public async Task 顧客選択_自動設定のままなら確認なしで上書き()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await SelectAsync("#CustomerID", c.K2);

            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K2]);
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("A2");
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("C2");
            await Expect(Loc("#ShipRegion")).ToHaveValueAsync("R2");
            await Expect(Loc("#ShipPostalCode")).ToHaveValueAsync("P2");
            await Expect(Loc("#ShipCountry")).ToHaveValueAsync("Us");
            await ExpectNoDialogAsync();   // 2 回目も確認ダイアログが出ない
        }

        [Test, Basis("EV-ORD-302"), Basis("EV-ORD-308"), Basis("DEC-ORD-32")]
        public async Task 顧客選択_検証エラーの後も自動設定のままなら確認なしで上書き()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await SetAsync("#Freight", "-1");
            await ClickAsync("#btnMain1");
            await Expect(Loc("#FreightError")).ToHaveTextAsync(NonEmpty);   // 検証エラーで画面に留まる
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await SelectAsync("#CustomerID", c.K2);

            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K2]);
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("A2");
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("C2");
            await Expect(Loc("#ShipRegion")).ToHaveValueAsync("R2");
            await Expect(Loc("#ShipPostalCode")).ToHaveValueAsync("P2");
            await Expect(Loc("#ShipCountry")).ToHaveValueAsync("Us");
            await ExpectNoDialogAsync();   // 確認ダイアログが出ない
        }
        [Test, Basis("EV-ORD-302"), Basis("DEC-ORD-32"), Basis("DEC-ORD-33")]
        public async Task 顧客選択_手入力があれば確認して承認なら上書き()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SetAsync("#ShipName", "手入力");
            await SelectAsync("#CustomerID", c.K);

            await ExpectDialogAsync();   // 確認ダイアログが 1 回出る（文言は期待にしない）
            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1111-1111");   // 顧客情報の反映は上書きと別（1 回目のポストバックで反映される）
            await AnswerAsync(true);

            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1111-1111");
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-302"), Basis("DEC-ORD-32"), Basis("DEC-ORD-33")]
        public async Task 顧客選択_手入力があれば確認して取り消しなら上書きしない()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SetAsync("#ShipName", "手入力");
            await SelectAsync("#CustomerID", c.K);
            await ExpectDialogAsync();   // 確認ダイアログが 1 回出た
            await AnswerAsync(false);   // 取り消し

            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1111-1111");   // 顧客情報は変わる（手順 3 は上書きと別）
            await Expect(Loc("#customerAddress")).ToHaveTextAsync(new Regex(@"A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp"));   // DEC-ORD-45
            await Expect(Loc("#ShipName")).ToHaveValueAsync("手入力");
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("");
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-302")]
        public async Task 顧客選択_空に戻すと顧客情報だけ消える()
        {
            Ctx c = NewCtx();

            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await SelectAsync("#CustomerID", "");

            await Expect(Loc("#customerPhone")).ToHaveTextAsync(Empty);
            await Expect(Loc("#customerAddress")).ToHaveTextAsync(Empty);
            await Expect(Loc("#ShipName")).ToHaveValueAsync(data.CustomerNames[c.K]);
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-302")]
        public async Task 顧客選択_編集では出荷先を変えない()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);

            await OpenEditAsync(o);
            await SelectAsync("#CustomerID", c.K2);

            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-2222-2222");
            await Expect(Loc("#ShipName")).ToHaveValueAsync("ShipTo Co");
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("4-5-6 Ginza");
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("Chuo");
            await Expect(Loc("#ShipRegion")).ToHaveValueAsync("Tokyo");
            await Expect(Loc("#ShipPostalCode")).ToHaveValueAsync("104-0061");
            await Expect(Loc("#ShipCountry")).ToHaveValueAsync("Japan");
            await ExpectNoDialogAsync();
        }

        [Test, Basis("EV-ORD-302"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("規約：同時に当たるメッセージ")]
        public async Task 顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ()
        {
            string k2 = data.NewCustomer('L');
            string k1 = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k2, 25, Start2198);
            await ListSearchAsync(k2);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await ClickAsync("#btnNew");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
            await Expect(Loc("#CustomerID option[value='" + k1 + "']")).ToHaveCountAsync(1);

            TestData.DeleteCustomer(k1);
            await SelectAsync("#CustomerID", k1);

            await ExpectNotFoundListAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k2);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 25 件");
            await ExpectListAsync(Range(ids, 5, 1));
        }

        // ================================================================ 送料（EV-ORD-303）

        /// <summary>登録を開き、行 1 に P（単価 10.00）を数量 2 で入れた状態（小計 20.00）</summary>
        private async Task OpenNewWithLineAsync(Ctx c)
        {
            await OpenNewAsync();
            await LineSelectAsync(0, c.P1);
            await LineSetAsync(0, "line-quantity", "2");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
        }

        [Test, Basis("EV-ORD-303"), Basis("共通仕様 3 節")]
        public async Task 送料_変更で合計が変わる()
        {
            Ctx c = NewCtx();
            await OpenNewWithLineAsync(c);

            await SetAsync("#Freight", "5.5");

            await Expect(Loc("#total")).ToHaveTextAsync("25.50");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
            await Expect(Loc("#FreightError")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("EV-ORD-303"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        [TestCase("-1")]
        [TestCase("abc")]
        public async Task 送料_不正値はエラーで合計を変えない(string text)
        {
            Ctx c = NewCtx();
            await OpenNewWithLineAsync(c);
            await SetAsync("#Freight", "5.5");
            await Expect(Loc("#total")).ToHaveTextAsync("25.50");

            await SetAsync("#Freight", text);

            await Expect(Loc("#FreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#FreightError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#total")).ToHaveTextAsync("25.50");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 明細の追加・削除（EV-ORD-304・305）

        [Test, Basis("EV-ORD-304"), Basis("SC-ORD-03-B01"), Basis("DEC-ORD-39")]
        public async Task 明細行追加_空行が足され既存の入力は残る()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await LineSelectAsync(0, c.P1);
            await LineSetAsync(0, "line-quantity", "3");

            await ClickAsync("#btnAddLine");

            await Expect(Lines).ToHaveCountAsync(2);
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync("");
            await Expect(Row(1).Locator(".line-discount")).ToHaveValueAsync(NumRe(0m));
            await Expect(Row(1).Locator(".line-quantity")).ToHaveValueAsync(NumRe(1m));
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync("");
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(c.P1.ToString());
            await Expect(Row(0).Locator(".line-quantity")).ToHaveValueAsync("3");
            await Expect(Row(0).Locator(".line-remove")).ToBeEnabledAsync();
            await Expect(Row(1).Locator(".line-remove")).ToBeEnabledAsync();
        }

        [Test, Basis("EV-ORD-305"), Basis("SC-ORD-03-B02")]
        public async Task 明細行削除_行が減り金額が再計算される()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await LineSelectAsync(0, c.P1);
            await LineSetAsync(0, "line-quantity", "2");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, c.P2);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("40.00");

            await ClickAsync("#lineList tbody tr:nth-child(1) .line-remove");

            await Expect(Lines).ToHaveCountAsync(1);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(c.P2.ToString());
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
            await Expect(Row(0).Locator(".line-remove")).ToBeDisabledAsync();
        }

        [Test, Basis("EV-ORD-305"), Basis("SC-ORD-03-B02")]
        public async Task 明細行削除_1行のときは削除できない()
        {
            NewCtx();

            await OpenNewAsync();

            await Expect(Lines).ToHaveCountAsync(1);
            await Expect(Row(0).Locator(".line-remove")).ToBeDisabledAsync();
        }

        // ================================================================ 商品選択（EV-ORD-306）

        [Test, Basis("EV-ORD-306"), Basis("OD-T2"), Basis("共通仕様 3 節"), Basis("規約：同時に当たるメッセージ")]
        public async Task 商品選択_単価と在庫と金額が反映される()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m, unitsInStock: 20);
            await OpenNewAsync();

            await LineSelectAsync(0, p);

            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(12.50m));
            await Expect(Row(0).Locator(".line-stock")).ToHaveTextAsync("20");
            await Expect(Row(0).Locator(".line-price")).ToHaveTextAsync("12.50");
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("12.50");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("12.50");
            await Expect(Loc("#total")).ToHaveTextAsync("12.50");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("EV-ORD-306"), Basis("共通仕様 4 節"), Basis("規約：同時に当たるメッセージ")]
        public async Task 商品選択_在庫がNULLの商品は在庫を空にする()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m, unitsInStock: null);
            await OpenNewAsync();

            await LineSelectAsync(0, p);

            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(12.50m));   // 選べている
            await Expect(Row(0).Locator(".line-stock")).ToHaveTextAsync(Empty);
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("EV-ORD-306"), Basis("OD-T1"), Basis("ERR-BIZ"), Basis("規約：同時に当たるメッセージ")]
        public async Task 商品選択_重複は元に戻してエラーを出す()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await LineSelectAsync(0, c.P1);
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);

            await LineSelectAsync(1, c.P1);

            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgDup));
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync("");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("10.00");
        }

        [Test, Basis("EV-ORD-306")]
        public async Task 商品選択_空に戻すと行の値が消える()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m, unitsInStock: 20);
            await OpenNewAsync();
            await LineSelectAsync(0, p);
            await LineSetAsync(0, "line-quantity", "2");
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("25.00");
            await SetAsync("#Freight", "3");
            await Expect(Loc("#total")).ToHaveTextAsync("28.00");

            await LineSelectEmptyAsync(0);

            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync("");
            await Expect(Row(0).Locator(".line-stock")).ToHaveTextAsync(Empty);
            await Expect(Row(0).Locator(".line-price")).ToHaveTextAsync(Empty);
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync(Empty);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("0.00");
            await Expect(Loc("#total")).ToHaveTextAsync("3.00");
        }

        [Test, Basis("EV-ORD-306"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("規約：同時に当たるメッセージ")]
        public async Task 商品選択_他の利用者が消した商品はERR_NOTFOUNDで一覧へ()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m);
            await OpenNewAsync();
            await Expect(Row(0).Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(1);

            data.DeleteProduct(p);
            await LineSelectAsync(0, p);

            await ExpectNotFoundListAsync();
        }

        // ================================================================ 在庫超過・再計算（EV-ORD-306・307）

        [Test, Basis("EV-ORD-306"), Basis("EV-ORD-307"), Basis("共通仕様 4 節"), Basis("DEC-ORD-44"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_警告が出て入力は妨げない()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 5);
            await OpenNewAsync();
            await LineSelectAsync(0, p);

            await LineSetAsync(0, "line-quantity", "6");

            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(MsgStock));
            await Expect(Row(0).Locator(".line-quantity")).ToHaveValueAsync("6");

            // 超える行が無くなったら消える（DEC-ORD-44）
            await LineSetAsync(0, "line-quantity", "5");
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("EV-ORD-307"), Basis("共通仕様 3 節"), Basis("DEC-ORD-46")]
        public async Task 明細の再計算_単価_割引率_数量の変更()
        {
            int p = data.NewProduct(mark: 'A', unitPrice: 0.50m, unitsInStock: 100);
            await OpenNewAsync();
            await LineSelectAsync(0, p);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(0.50m));

            await LineSetAsync(0, "line-discount", "0.15");
            await LineSetAsync(0, "line-quantity", "3");

            await Expect(Row(0).Locator(".line-price")).ToHaveTextAsync("0.43");
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("1.28");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("1.28");

            await LineSetAsync(0, "line-quantity", "1");
            await LineSetAsync(0, "line-discount", "0");
            await LineSetAsync(0, "line-unitprice", "100");
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("100.00");
        }

        [Test, Basis("EV-ORD-307"), Basis("VAL-NUMERIC"), Basis("DEC-CMN-05")]
        [TestCase("line-unitprice", "-1")]
        [TestCase("line-discount", "1.5")]
        [TestCase("line-quantity", "0")]
        public async Task 明細の再計算_不正値は項目にエラーを出して再計算しない(string cls, string text)
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await LineSelectAsync(0, c.P1);
            await LineSetAsync(0, "line-quantity", "2");
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("20.00");

            await LineSetAsync(0, cls, text);

            await Expect(Row(0).Locator("." + cls + "-error")).ToHaveTextAsync(NonEmpty);
            await Expect(Row(0).Locator("." + cls + "-error")).ToHaveClassAsync(Danger);
            await Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("20.00");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }

        // ================================================================ 編集の表示（EV-ORD-301）

        [Test, Basis("EV-ORD-301"), Basis("SC-ORD-03-I01"), Basis("SC-ORD-03-I17"), Basis("SC-ORD-03-I18"), Basis("cmn-framework.md の画面共通")]
        public async Task 編集_読み込み()
        {
            Ctx c = NewCtx();
            int pa = data.NewProduct(mark: 'A', unitsInStock: 5);
            int pm = data.NewProduct(mark: 'M', unitsInStock: 17);
            int px = data.NewProduct(mark: 'X', unitsInStock: 0);
            int o = data.NewOrder(customerId: c.K, employeeId: c.E, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1),
                shipVia: c.S, freight: 34.50m, shipName: "ShipTo Co", shipAddress: "4-5-6 Ginza", shipCity: "Chuo", shipRegion: "Tokyo",
                shipPostalCode: "104-0061", shipCountry: "Japan");
            data.NewDetail(o, pm, 50.00m, 2, 0.25f);   // M・X・A の順に登録する
            data.NewDetail(o, px, 20.00m, 3, 0.05f);
            data.NewDetail(o, pa, 100.00m, 10, 0.15f);

            await OpenEditAsync(o);

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(c.E.ToString());
            await Expect(Loc("#ShipVia")).ToHaveValueAsync(c.S.ToString());
            await Expect(Loc("#OrderDate")).ToHaveValueAsync("2198-03-05");
            await Expect(Loc("#RequiredDate")).ToHaveValueAsync("2198-04-01");
            await Expect(Loc("#Freight")).ToHaveValueAsync(NumRe(34.50m));
            await Expect(Loc("#ShipName")).ToHaveValueAsync("ShipTo Co");
            await Expect(Loc("#ShipAddress")).ToHaveValueAsync("4-5-6 Ginza");
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("Chuo");
            await Expect(Loc("#ShipRegion")).ToHaveValueAsync("Tokyo");
            await Expect(Loc("#ShipPostalCode")).ToHaveValueAsync("104-0061");
            await Expect(Loc("#ShipCountry")).ToHaveValueAsync("Japan");
            await Expect(Loc("#customerPhone")).ToHaveTextAsync("03-1111-1111");
            await Expect(Lines).ToHaveCountAsync(3);
            int[] prods = { pa, pm, px };
            string[] unit = { "100", "50", "20" };
            string[] disc = { "0.15", "0.25", "0.05" };
            string[] qty = { "10", "2", "3" };
            string[] price = { "85.00", "37.50", "19.00" };
            string[] amount = { "850.00", "75.00", "57.00" };
            for (int i = 0; i < 3; i++)
            {
                await Expect(Row(i).Locator(".line-product")).ToHaveValueAsync(prods[i].ToString());
                await Expect(Row(i).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(decimal.Parse(unit[i], System.Globalization.CultureInfo.InvariantCulture)));
                await Expect(Row(i).Locator(".line-discount")).ToHaveValueAsync(NumRe(decimal.Parse(disc[i], System.Globalization.CultureInfo.InvariantCulture)));
                await Expect(Row(i).Locator(".line-quantity")).ToHaveValueAsync(qty[i]);
                await Expect(Row(i).Locator(".line-price")).ToHaveTextAsync(price[i]);
                await Expect(Row(i).Locator(".line-amount")).ToHaveTextAsync(amount[i]);
                await Expect(Row(i).Locator(".line-remove")).ToBeEnabledAsync();
            }
            await Expect(Loc("#subtotal")).ToHaveTextAsync("982.00");
            await Expect(Loc("#total")).ToHaveTextAsync("1,016.50");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            for (int i = 1; i <= 5; i++)
                await Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync();   // メインボタンはフッタの中にあり、見える（16 回目の形）
        }

        [Test, Basis("EV-ORD-301"), Basis("OD-T3")]
        public async Task 編集_廃番の既存明細は選択状態で残り他の行の選択肢には無い()
        {
            Ctx c = NewCtx();
            int p = data.NewProduct(mark: 'A', unitPrice: 10.00m);
            int q = data.NewProduct(mark: 'B', discontinued: true, unitPrice: 5.00m);
            int o = NewEditOrder(c);
            data.NewDetail(o, p, 10.00m, 1, 0f);
            data.NewDetail(o, q, 5.00m, 1, 0f);

            await OpenEditAsync(o);

            await Expect(Lines).ToHaveCountAsync(2);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(p.ToString());   // 商品名の昇順（P < Q）
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync(q.ToString());
            await Expect(Row(1).Locator(".line-product option[value='" + q + "']")).ToHaveCountAsync(1);
            await Expect(Row(0).Locator(".line-product option[value='" + q + "']")).ToHaveCountAsync(0);
        }

        [Test, Basis("EV-ORD-301"), Basis("ERR-NOTFOUND"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_存在しない受注はERR_NOTFOUNDで一覧へ()
        {
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 5));
            TestData.DeleteOrder(o);

            await OpenEditAsync(o);

            await ExpectNotFoundListAsync();
        }

        [Test, Basis("EV-ORD-301"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_出荷済は編集させず詳細へ戻す()
        {
            int o = data.NewOrder(orderDate: new DateTime(2198, 3, 5), shippedDate: new DateTime(2198, 3, 10));

            await OpenEditAsync(o);

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
        }

        // ================================================================ 詳細の「編集」（EV-ORD-202）

        // ================================================================ 保存（EV-ORD-308）

        /// <summary>登録を開いて、K・E・S と日付・送料・明細 2 行を入れて保存する。採番された受注 ID（詳細の #orderId）を返す</summary>
        private async Task<int> RegisterAsync(Ctx c)
        {
            await FillRegisterAsync(c);
            await ClickAsync("#btnMain1");
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            string id = await Loc("#orderId").InnerTextAsync();
            int n = int.Parse(id.Trim());
            data.Track(n);   // 後片付けの対象に記録する
            return n;
        }

        /// <summary>登録を開いて、K・E・S と日付・送料・明細 2 行を入れる（保存ボタンを押す直前まで）</summary>
        private async Task FillRegisterAsync(Ctx c)
        {
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await SelectAsync("#ShipVia", c.S.ToString());
            await SetAsync("#OrderDate", "2198-03-05");
            await SetAsync("#RequiredDate", "2198-04-01");
            await SetAsync("#Freight", "10");
            await LineSelectAsync(0, c.P1);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            await LineSetAsync(0, "line-unitprice", "10.00");
            await LineSetAsync(0, "line-discount", "0.15");
            await LineSetAsync(0, "line-quantity", "2");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, c.P2);
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(20.00m));
        }

        [Test, Basis("EV-ORD-308"), Basis("SC-ORD-02"), Basis("DEC-ORD-35"), Basis("規約：同時に当たるメッセージ")]
        public async Task 保存_登録に成功すると詳細へ遷移する()
        {
            Ctx c = NewCtx();

            int o = await RegisterAsync(c);

            await Expect(page).ToHaveURLAsync(new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?.*\bid=" + o + @"\b", RegexOptions.IgnoreCase));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を保存しました。"));
            await Expect(Loc("#customerName")).ToHaveTextAsync(data.CustomerNames[c.K]);
            await Expect(Loc("#orderDate")).ToHaveTextAsync("2198/03/05");
            await Expect(Loc("#shipName")).ToHaveTextAsync(data.CustomerNames[c.K]);
            await Expect(DetailRows).ToHaveCountAsync(2);
            await Expect(Loc("#freight")).ToHaveTextAsync("10.00");
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1));
            Assert.That(TestData.CountDetails(o), Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("EV-ORD-201")]
        public async Task 保存_登録の後に詳細を再読み込みしても二重登録しない()
        {
            Ctx c = NewCtx();
            int o = await RegisterAsync(c);
            await Expect(Loc("#messageArea")).ToHaveTextAsync("受注 ID " + o + " を保存しました。");

            await page.ReloadAsync();

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(DetailRows).ToHaveCountAsync(2);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1), "二重登録しない");
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-VALIDATION"), Basis("DEC-CMN-04"), Basis("DEC-CMN-05"), Basis("規約：同時に当たるメッセージ"), Basis("規約：送信を止めたときは送信の処理を呼ばない")]
        public async Task 保存_検証エラーは項目の直下と共通メッセージ領域に出て画面に留まる()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await SetAsync("#OrderDate", "2198-04-02");
            await SetAsync("#RequiredDate", "2198-04-01");
            await SetAsync("#Freight", "-1");
            await SetAsync("#ShipName", "手入力");

            await ClickNoPostAsync("#btnMain1");

            await Expect(Row(0).Locator(".line-product-error")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#FreightError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#FreightError")).ToHaveClassAsync(Danger);
            await Expect(Row(0).Locator(".line-product-error")).ToHaveClassAsync(Danger);
            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(Empty);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(NonEmpty));
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await Expect(Loc("#ShipName")).ToHaveValueAsync("手入力");
            await Expect(Loc("#OrderDate")).ToHaveValueAsync("2198-04-02");
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));

            // 送信を止めたとき（サーバで止めても画面の script で止めても）処理中ダイアログとマスクが残らない（規約：画面共通）
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            // 直して保存すると詳細へ遷移する（送信済みの印が残っていない）
            await SetAsync("#Freight", "10");
            await SetAsync("#RequiredDate", "2198-04-10");
            await LineSelectAsync(0, c.P1);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            await ClickAsync("#btnMain1");
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-308"), Basis("ORD-T4"), Basis("規約：同時に当たるメッセージ")]
        public async Task 保存_編集に成功すると詳細へ遷移し最新が出る()
        {
            Ctx c = NewCtx();
            int px = data.NewProduct(mark: 'X', unitPrice: 10.00m, unitsInStock: 20);
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 100.00m, 12, 0.15f);   // A
            data.NewDetail(o, c.P2, 50.00m, 2, 0.25f);     // M（名前の昇順で A の次）
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);

            await SetAsync("#Freight", "9");
            await SetAsync("#ShipCity", "Osaka");
            await LineSetAsync(1, "line-quantity", "5");
            await ClickAsync("#lineList tbody tr:nth-child(1) .line-remove");   // A の行を削除
            await Expect(Lines).ToHaveCountAsync(1);
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, px);
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            await LineSetAsync(1, "line-unitprice", "10.00");
            await LineSetAsync(1, "line-discount", "0");
            await LineSetAsync(1, "line-quantity", "1");
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を保存しました。"));
            await Expect(Loc("#freight")).ToHaveTextAsync("9.00");
            await Expect(Loc("#shipCity")).ToHaveTextAsync("Osaka");
            await Expect(DetailRows).ToHaveCountAsync(2);
            await Expect(DetailRows.Nth(0).Locator("td").Nth(4)).ToHaveTextAsync("5");   // M の数量
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(Empty);
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-CONFLICT"), Basis("共通仕様 7 節"), Basis("DEC-ORD-34"), Basis("規約：同時に当たるメッセージ")]
        public async Task 保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示する()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            await OpenEditAsync(o);
            await SetAsync("#ShipCity", "Osaka");
            TestData.BumpOrder(o, 99.00m);

            await ClickAsync("#btnMain1");

            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict));
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#Freight")).ToHaveValueAsync(NumRe(99m));
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("Chuo");   // 入力（Osaka）を捨てて最新
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"), "DB は元のまま");

            await SetAsync("#ShipCity", "Kyoto");
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + o + " を保存しました。"));
            await Expect(Loc("#shipCity")).ToHaveTextAsync("Kyoto");
            await Expect(Loc("#freight")).ToHaveTextAsync("99.00");
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-NOTFOUND"), Basis("規約：同時に当たるメッセージ")]
        public async Task 保存_編集で消されていたらERR_NOTFOUNDで一覧へ()
        {
            Ctx c = NewCtx();
            List<int> ids = data.NewOrdersSequence(c.K, 25, Start2198, employeeId: c.E);
            data.NewDetail(ids[4], c.P1, 10.00m, 1, 0f);
            await ListSearchAsync(c.K);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(ListCell(0, 0).Locator("a")).ToBeVisibleAsync();
            await PostbackAsync(() => ListCell(0, 0).Locator("a").ClickAsync());
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[4].ToString());
            await ClickNoPostAsync("#btnEdit");   // 押すと編集の画面へ遷移する（ポストバックの有無は見ず、遷移先を待つ）
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);   // 編集の画面
            await SetAsync("#Freight", "7");

            TestData.DeleteOrder(ids[4]);
            await ClickAsync("#btnMain1");

            await ExpectNotFoundListAsync();
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 24 件");
            await ExpectListAsync(Range(ids, 4, 1));
        }

        [Test, Basis("EV-ORD-308"), Basis("VAL-REQUIRED"), Basis("DEC-ORD-43"), Basis("DEC-ORD-48"), Basis("DEC-CMN-05")]
        public async Task 保存_必須の項目は編集でも検証される()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(1);
            await SelectAsync("#EmployeeID", "");
            await LineSelectEmptyAsync(0);   // 商品を空白に変える
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#EmployeeIDError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#EmployeeIDError")).ToHaveClassAsync(Danger);
            await Expect(Row(0).Locator(".line-product-error")).ToHaveTextAsync(NonEmpty);
            await Expect(Row(0).Locator(".line-product-error")).ToHaveClassAsync(Danger);
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetOrder(o).EmployeeID, Is.EqualTo(c.E));
        }

        // ================================================================ キャンセル（EV-ORD-309）

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-3")]
        public async Task キャンセル_編集で変更が無ければ確認なしで詳細へ()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            await OpenEditAsync(o);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());

            await ClickAsync("#btnCancel");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await ExpectNoDialogAsync();   // 確認ダイアログが出ない
        }

        [Test, Basis("EV-ORD-309"), Basis("DEC-ORD-37")]
        public async Task キャンセル_変更を元の値に戻せば確認なしで戻る()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            await OpenEditAsync(o);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await SetAsync("#ShipCity", "Osaka");
            await SetAsync("#ShipCity", "Chuo");

            await ClickAsync("#btnCancel");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await ExpectNoDialogAsync();   // 確認ダイアログが出ない
        }

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("DEC-ORD-37")]
        public async Task キャンセル_編集で変更があれば確認し取り消すと何もしない()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            await OpenEditAsync(o);
            await SetAsync("#ShipCity", "Osaka");

            await ClickAsync("#btnCancel");
            await ExpectDialogAsync(MsgCancel);
            await AnswerAsync(false);   // いいえ

            await Expect(Loc("#ShipCity")).ToHaveValueAsync("Osaka");
            await ExpectNoDialogAsync();
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-309")]
        public async Task キャンセル_編集で変更があり承認すると詳細へ戻る()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            await OpenEditAsync(o);
            await SetAsync("#ShipCity", "Osaka");
            await ClickAsync("#btnCancel");
            await ExpectDialogAsync(MsgCancel);
            await AnswerAsync(false);
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("Osaka");
            await ExpectNoDialogAsync();

            await ClickAsync("#btnCancel");
            await ExpectDialogAsync(MsgCancel);
            await AnswerAsync(true);

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#shipCity")).ToHaveTextAsync("Chuo");
            Assert.That(TestData.GetOrder(o).ShipCity, Is.EqualTo("Chuo"));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-2"), Basis("画面遷移 F-3")]
        public async Task キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る()
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 45, Start2198);
            await ListSearchAsync(k);
            await ClickAsync("#btnPageNext");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await ClickAsync("#btnNew");
            await SetAsync("#Freight", "5");

            await ClickAsync("#btnCancel");
            await ExpectDialogAsync(MsgCancel);
            await AnswerAsync(true);
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(ListCell(0, 0)).ToHaveTextAsync(ids[24].ToString());
            Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(45));
        }

        [Test, Basis("EV-ORD-309")]
        public async Task キャンセル_登録で変更が無ければ確認なしで一覧へ()
        {
            string k = data.NewCustomer('K');
            data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 5));
            await page.GotoAsync(ListUrl);
            await ClickAsync("#btnNew");

            await ClickAsync("#btnCancel");

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await ExpectNoDialogAsync();   // 確認ダイアログが出ない
        }

        // ================================================================ 受注管理の直し（OrdTfRevise）
        // 仕様：docs/spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md の 3.2。

        private const string MsgMissing = "商品マスタに無い商品の明細があります。";

        private async Task QuietAsync() { await page.WaitForLoadStateAsync(LoadState.NetworkIdle); }

        private async Task RemoveLineAsync(int nthChild)
        {
            await ClickAsync("#lineList tbody tr:nth-child(" + nthChild + ") .line-remove");
        }

        private async Task ExpectNoWarningAsync()
        {
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        private async Task ExpectWarningAsync(string text)
        {
            await ExpectRowsAsync(Loc("#messageArea"), WarningRow(text));
        }

        /// <summary>編集用の受注（Ctx の K・E・S）に、A（在庫 20・数量 2）と、消した商品 Za・Zb（数量 1・1）の明細を入れる。Za・Zb は先に作る</summary>
        private async Task<int[]> NewOrderWithMissingAsync(Ctx c, bool withZb)
        {
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 20);
            int o = NewEditOrder(c);
            data.NewDetail(o, pa, 10.00m, 2, 0f);
            data.NewDetail(o, za, 100.00m, 1, 0f);
            if (withZb) data.NewDetail(o, zb, 20.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);
            await Task.CompletedTask;
            return new[] { o, pa, za, zb };
        }

        [Test, Basis("規約：日付の入力（cmn-framework.md「画面共通」）")]
        public async Task 編集_日付の入力欄はdate型()
        {
            await OpenNewAsync();

            await Expect(Loc("#OrderDate")).ToHaveAttributeAsync("type", "date");
            await Expect(Loc("#RequiredDate")).ToHaveAttributeAsync("type", "date");
        }

        [Test, Basis("規約：日付の入力（入力途中の値は形式の違反。未入力として扱わない）"), Basis("VAL-DATE"), Basis("DEC-CMN-05"), Basis("DEC-ORD-30")]
        public async Task 保存_受注日の入力途中は形式の違反として扱い保存しない()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await LineSelectAsync(0, c.P1);
            List<string> posts = DateInput.RecordPosts(page);
            await DateInput.TypePartialAsync(page, "#OrderDate");   // 入力途中の値

            await ClickNoPostAsync("#btnMain1");

            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#OrderDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            Assert.That(await DateInput.IsBadInputAsync(page, "#OrderDate"), Is.True, "入力途中のまま");
            await DateInput.ExpectNoPostAsync(page, posts);   // 送信を止めている（必須エラーでの拒否と区別する）
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("VAL-DATE"), Basis("DEC-CMN-05"), Basis("DEC-ORD-30")]
        public async Task 保存_形式違反で止めても処理中ダイアログは出ない()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await LineSelectAsync(0, c.P1);
            List<string> posts = DateInput.RecordPosts(page);
            await DateInput.TypePartialAsync(page, "#OrderDate");   // 入力途中の値

            await ClickNoPostAsync("#btnMain1");

            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(NonEmpty);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            await DateInput.ExpectNoPostAsync(page, posts);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("規約：日付の入力（未入力として扱わない）"), Basis("VAL-DATE"), Basis("DEC-ORD-29")]
        public async Task 保存_要求納期の入力途中は形式の違反として扱い保存しない()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await SetAsync("#OrderDate", "2198-03-05");
            await LineSelectAsync(0, c.P1);
            List<string> posts = DateInput.RecordPosts(page);
            await DateInput.TypePartialAsync(page, "#RequiredDate");   // 入力途中の値

            await ClickNoPostAsync("#btnMain1");

            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#RequiredDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(Empty);
            Assert.That(await DateInput.IsBadInputAsync(page, "#RequiredDate"), Is.True, "入力途中のまま");
            await DateInput.ExpectNoPostAsync(page, posts);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0), "要求納期を未入力として保存していない");
        }

        [Test, Basis("EV-ORD-301"), Basis("DEC-ORD-76"), Basis("DEC-ORD-73"), Basis("DEC-ORD-75"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_商品マスタに無い明細は選択状態で残り付記し警告を出す()
        {
            Ctx c = NewCtx();
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int zb = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 20);
            int o = NewEditOrder(c);
            data.NewDetail(o, pa, 10.00m, 2, 0f);   // A・Zb・Za の順に登録する
            data.NewDetail(o, zb, 20.00m, 3, 0f);
            data.NewDetail(o, za, 100.00m, 1, 0f);
            data.DeleteProduct(za);
            data.DeleteProduct(zb);

            await OpenEditAsync(o);

            await Expect(Lines).ToHaveCountAsync(3);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(pa.ToString());
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync(za.ToString());
            await Expect(Row(1).Locator(".line-product option:checked")).ToHaveTextAsync("（商品マスタに無い：ID " + za + "）");
            await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync(Empty);
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(100.00m));
            await Expect(Row(2).Locator(".line-product")).ToHaveValueAsync(zb.ToString());
            await Expect(Row(0).Locator(".line-product option[value=\"" + za + "\"]")).ToHaveCountAsync(0);   // ほかの行の選択肢には無い
            await Expect(Row(0).Locator(".line-product option[value=\"" + zb + "\"]")).ToHaveCountAsync(0);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("180.00");
            await Expect(Loc("#total")).ToHaveTextAsync("185.00");
            await ExpectWarningAsync(MsgMissing);
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
        }

        [Test, Basis("EV-ORD-308"), Basis("VAL-EXISTS"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82")]
        public async Task 編集_商品マスタに無い明細の数量を変えて保存できる()
        {
            Ctx c = NewCtx();
            int[] ids = await NewOrderWithMissingAsync(c, false);
            int o = ids[0], za = ids[2];
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);

            await LineSetAsync(1, "line-quantity", "5");
            await QuietAsync();

            // 商品マスタに無い行は在庫超過の警告の対象にしない（在庫が空の行は超える行に数えない）
            await Expect(Loc("#messageArea")).Not.ToContainTextAsync(MsgStock);
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);   // 保存の後の #messageArea は期待にしない（DEC-ORD-82 (a)：定めない）
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(DetailRows).ToHaveCountAsync(2);
            await Expect(DetailRows.Nth(1).Locator("td").Nth(4)).ToHaveTextAsync("5");
            TestData.DetailRow dz = TestData.GetDetails(o).Single(d => d.ProductID == za);
            Assert.That(dz.Quantity, Is.EqualTo(5));
            Assert.That(dz.RowVersion, Is.EqualTo(2));
        }

        [Test, Basis("EV-ORD-305"), Basis("EV-ORD-308"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_商品マスタに無い明細の行を削除して保存できる()
        {
            Ctx c = NewCtx();
            int[] ids = await NewOrderWithMissingAsync(c, false);
            int o = ids[0], pa = ids[1];
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);

            await RemoveLineAsync(2);   // Za の行
            await Expect(Lines).ToHaveCountAsync(1);
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
            await ExpectNoWarningAsync();   // 商品マスタに無い行が無くなったので警告が消える（DEC-ORD-82 (b)）
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(DetailRows).ToHaveCountAsync(1);
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).ToArray(), Is.EqualTo(new[] { pa }));
        }

        [Test, Basis("EV-ORD-306"), Basis("EV-ORD-308"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる()
        {
            Ctx c = NewCtx();
            int[] ids = await NewOrderWithMissingAsync(c, false);
            int o = ids[0], pa = ids[1];
            int n = data.NewProduct(mark: 'N', unitPrice: 15.00m, unitsInStock: 20);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);

            await LineSelectAsync(1, n);
            await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync("20");   // 商品の情報の応答が来て反映されるのを待つ
            await ExpectNoWarningAsync();   // 商品マスタに無い行が無くなったので警告が消える（DEC-ORD-82 (b)）
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(DetailRows).ToHaveCountAsync(2);
            Assert.That(TestData.GetDetails(o).Select(d => d.ProductID).OrderBy(x => x).ToArray(),
                Is.EqualTo(new[] { pa, n }.OrderBy(x => x).ToArray()));
        }

        [TestCase("行の削除")]
        [TestCase("商品の付け替え")]
        [Basis("DEC-ORD-73"), Basis("DEC-ORD-82"), Basis("DEC-ORD-44"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_商品マスタに無い行が残る間は警告を消さず無くなったら消す(string how)
        {
            Ctx c = NewCtx();
            int[] ids = await NewOrderWithMissingAsync(c, true);
            int o = ids[0];
            int n = data.NewProduct(mark: 'N', unitPrice: 15.00m, unitsInStock: 20);
            int n2 = data.NewProduct(mark: 'O', unitPrice: 15.00m, unitsInStock: 20);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(3);   // A・Za・Zb
            await ExpectWarningAsync(MsgMissing);

            if (how == "行の削除")
            {
                await RemoveLineAsync(2);   // Za
                await Expect(Lines).ToHaveCountAsync(2);
                await QuietAsync();
                await ExpectWarningAsync(MsgMissing);   // Zb が残るので残る
                await RemoveLineAsync(2);   // Zb
                await Expect(Lines).ToHaveCountAsync(1);
            }
            else
            {
                await LineSelectAsync(1, n);   // Za → N
                await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync("20");   // N の在庫（商品の情報の応答の反映）を待ってから確かめる
                await ExpectWarningAsync(MsgMissing);   // Zb が残るので残る
                await LineSelectAsync(2, n2);  // Zb → N2
            }
            await QuietAsync();

            await ExpectNoWarningAsync();   // 商品マスタに無い行が無くなったので消える
        }

        [Test, Basis("DEC-ORD-44"), Basis("EV-ORD-306"), Basis("EV-ORD-307"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_超える行が残る間は警告を消さない_数量の変更()
        {
            int p1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 5);
            int p2 = data.NewProduct(mark: 'B', unitPrice: 10.00m, unitsInStock: 5);
            await OpenNewAsync();
            await LineSelectAsync(0, p1);
            await LineSetAsync(0, "line-quantity", "6");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, p2);
            await LineSetAsync(1, "line-quantity", "6");
            await ExpectWarningAsync(MsgStock);

            await LineSetAsync(0, "line-quantity", "5");
            await QuietAsync();
            await ExpectWarningAsync(MsgStock);   // 行 2 が超えているので残る

            await LineSetAsync(1, "line-quantity", "5");
            await QuietAsync();
            await ExpectNoWarningAsync();   // 超える行が無くなったので消える
        }

        [Test, Basis("DEC-ORD-44"), Basis("EV-ORD-306"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_超える行が残る間は警告を消さない_商品の選択()
        {
            int p1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 5);
            int p2 = data.NewProduct(mark: 'B', unitPrice: 10.00m, unitsInStock: 5);
            int p3 = data.NewProduct(mark: 'C', unitPrice: 10.00m, unitsInStock: 100);
            int p4 = data.NewProduct(mark: 'D', unitPrice: 10.00m, unitsInStock: 100);
            await OpenNewAsync();
            await LineSelectAsync(0, p1);
            await LineSetAsync(0, "line-quantity", "6");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, p2);
            await LineSetAsync(1, "line-quantity", "6");
            await ExpectWarningAsync(MsgStock);

            await LineSelectAsync(0, p3);
            await Expect(Row(0).Locator(".line-stock")).ToHaveTextAsync("100");   // P3 の在庫（商品の情報の応答の反映）を待ってから確かめる
            await ExpectWarningAsync(MsgStock);   // 行 2 が超えているので残る

            await LineSelectAsync(1, p4);
            await QuietAsync();
            await ExpectNoWarningAsync();   // 消える
        }

        [Test, Basis("DEC-ORD-44"), Basis("EV-ORD-305"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_超える行が残る間は警告を消さない_行の削除()
        {
            int p1 = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 5);
            int p2 = data.NewProduct(mark: 'B', unitPrice: 10.00m, unitsInStock: 5);
            int p3 = data.NewProduct(mark: 'C', unitPrice: 10.00m, unitsInStock: 5);
            await OpenNewAsync();
            await LineSelectAsync(0, p1);
            await LineSetAsync(0, "line-quantity", "6");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, p2);
            await LineSetAsync(1, "line-quantity", "6");
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(3);
            await LineSelectAsync(2, p3);
            await LineSetAsync(2, "line-quantity", "1");   // 超えない

            await RemoveLineAsync(1);   // 行 1（P1）を削除
            await Expect(Lines).ToHaveCountAsync(2);
            await QuietAsync();
            await ExpectWarningAsync(MsgStock);   // P2 の行が超えているので残る

            await RemoveLineAsync(1);   // 先頭になった P2 の行を削除
            await Expect(Lines).ToHaveCountAsync(1);
            await QuietAsync();
            await ExpectNoWarningAsync();   // P3 の行だけで超えない
        }

        [Test, Basis("DEC-ORD-44"), Basis("EV-ORD-301"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_編集の読み込みで既存の明細が超えていれば警告を出す()
        {
            Ctx c = NewCtx();
            int pa = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 5);
            int pm = data.NewProduct(mark: 'M', unitPrice: 10.00m, unitsInStock: 100);
            int o = NewEditOrder(c);
            data.NewDetail(o, pa, 10.00m, 6, 0f);
            data.NewDetail(o, pm, 10.00m, 1, 0f);

            await OpenEditAsync(o);

            await Expect(Lines).ToHaveCountAsync(2);
            await ExpectWarningAsync(MsgStock);
        }

        [Test, Basis("DEC-ORD-44"), Basis("EV-ORD-301"), Basis("規約：同時に当たるメッセージ")]
        public async Task 在庫超過_在庫が空の行は超える行に数えない()
        {
            Ctx c = NewCtx();
            int px = data.NewProduct(mark: 'X', unitPrice: 10.00m, unitsInStock: null);
            int pm = data.NewProduct(mark: 'M', unitPrice: 10.00m, unitsInStock: 100);
            int o = NewEditOrder(c);
            data.NewDetail(o, pm, 10.00m, 1, 0f);
            data.NewDetail(o, px, 10.00m, 99, 0f);

            await OpenEditAsync(o);

            await Expect(Lines).ToHaveCountAsync(2);   // M・X
            await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync(Empty);
            await QuietAsync();
            await ExpectNoWarningAsync();
        }

        // ================================================================ DEC-ORD-83（編集で付け替えた後に商品マスタに無い商品を選び直したとき）
        // 仕様：docs/spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md の 3.2。

        /// <summary>受注 1 件（Ctx の K・E・S）に、存在する商品 A（在庫 20・単価 10.00・数量 2）と、消した商品 Za（単価 100.00・割引 0・数量 3）の明細を入れる。存在する商品 N（単価 15.00・在庫 20）も作る。Za を先に作る</summary>
        private int[] NewSwapOrder(Ctx c)
        {
            int za = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 20);
            int n = data.NewProduct(mark: 'N', unitPrice: 15.00m, unitsInStock: 20);
            int o = NewEditOrder(c);
            data.NewDetail(o, pa, 10.00m, 2, 0f);
            data.NewDetail(o, za, 100.00m, 3, 0f);
            data.DeleteProduct(za);
            return new[] { o, pa, za, n };
        }

        /// <summary>Za の行（行 2）を N に変え、N の情報が反映されるのを待つ（応答の単価は 15.00 なので NumRe で比べる）</summary>
        private async Task SwapToNAsync(int n)
        {
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, n);
            await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync("20");
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(15m));
        }

        [Test, Basis("DEC-ORD-83"), Basis("DEC-ORD-82"), Basis("DEC-ORD-76"), Basis("EV-ORD-301"), Basis("規約：同時に当たるメッセージ")]
        public async Task 編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る()
        {
            Ctx c = NewCtx();
            int[] ids = NewSwapOrder(c);
            int o = ids[0], za = ids[2], n = ids[3];
            await OpenEditAsync(o);
            await SwapToNAsync(n);

            await LineSelectAsync(1, za);   // 「（商品マスタに無い：ID n）」を選び直す
            await QuietAsync();

            // 編集の画面に留まり（商品を探しに行って ERR-NOTFOUND で一覧へ戻らない）、読み込み時の行に戻る（商品の情報は取りに行かない。Web Forms には取りに行く URL が無く、見える結果で確かめる。仕様 5-9）
            await ExpectWarningAsync(MsgMissing);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#orderList")).ToHaveCountAsync(0);
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync(za.ToString());
            await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(15m));   // 今の入力のまま（読み込み時の 100 に戻らない）
            await Expect(Row(1).Locator(".line-discount")).ToHaveValueAsync(NumRe(0m));
            await Expect(Row(1).Locator(".line-quantity")).ToHaveValueAsync("3");
            await Expect(Row(1).Locator(".line-stock")).ToHaveTextAsync(Empty);
        }

        [Test, Basis("DEC-ORD-83"), Basis("DEC-ORD-76"), Basis("EV-ORD-308")]
        public async Task 編集_付け替えた行を商品マスタに無い商品に選び直した後も保存できる()
        {
            Ctx c = NewCtx();
            int[] ids = NewSwapOrder(c);
            int o = ids[0], pa = ids[1], za = ids[2], n = ids[3];
            await OpenEditAsync(o);
            await SwapToNAsync(n);
            await LineSelectAsync(1, za);   // 選び直す
            await QuietAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());   // 編集の画面に留まる
            await LineSetAsync(1, "line-unitprice", "12.50");
            await LineSetAsync(1, "line-quantity", "4");

            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);   // 保存の後の #messageArea は期待にしない（DEC-ORD-82 (a)）
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(DetailRows).ToHaveCountAsync(2);
            List<TestData.DetailRow> ds = TestData.GetDetails(o);
            Assert.That(ds.Select(d => d.ProductID).OrderBy(x => x).ToArray(), Is.EqualTo(new[] { pa, za }.OrderBy(x => x).ToArray()), "N の明細は無い");
            TestData.DetailRow dz = ds.Single(d => d.ProductID == za);
            Assert.That(dz.UnitPrice, Is.EqualTo(12.50m));
            Assert.That(dz.Quantity, Is.EqualTo(4));
            Assert.That(dz.RowVersion, Is.EqualTo(2));
        }

        // ================================================================ 受注管理のメッセージの重なり（OrdTfMessages）
        // 仕様：docs/spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md の 3.2〜3.4。

        /// <summary>編集用の受注に、A（在庫 20・数量 qtyA）と、消した商品 Z（数量 1）の明細を入れる。A が行 0・Z が行 1 になる。{ 受注 ID, A, Z } を返す</summary>
        private int[] NewOrderAz(Ctx c, short qtyA)
        {
            int z = data.NewProduct(mark: 'Z', unitsInStock: 5);
            int pa = data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 20);
            int o = NewEditOrder(c);
            data.NewDetail(o, pa, 10.00m, qtyA, 0f);
            data.NewDetail(o, z, 100.00m, 1, 0f);
            data.DeleteProduct(z);
            return new[] { o, pa, z };
        }

        private static MsgRow Stock { get { return WarningRow(MsgStock); } }

        private static MsgRow Missing { get { return WarningRow(MsgMissing); } }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-35"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82"), Basis("EV-ORD-308")]
        public async Task 保存_完了の情報と商品マスタに無い明細の警告が両方出る()
        {
            Ctx c = NewCtx();
            int[] ids = await NewOrderWithMissingAsync(c, false);
            int o = ids[0];

            await OpenEditAsync(o);
            await ExpectWarningAsync(MsgMissing);
            await LineSetAsync(1, "line-quantity", "5");
            await QuietAsync();
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), Missing, InfoRow("受注 ID " + o + " を保存しました。"));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("EV-ORD-301"), Basis("DEC-ORD-73")]
        public async Task 編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る_編集を直接開く()
        {
            Ctx c = NewCtx();
            int o = (await NewOrderWithMissingAsync(c, false))[0];
            TestData.SetShippedDate(o, new DateTime(2198, 3, 10));

            await OpenEditAsync(o);

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped), Missing);
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-44"), Basis("DEC-ORD-73"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82")]
        public async Task 警告_在庫超過と商品マスタに無い明細が両方出る_読み込みと解消()
        {
            Ctx c = NewCtx();
            int[] ids = NewOrderAz(c, 21);

            await OpenEditAsync(ids[0]);
            await Expect(Lines).ToHaveCountAsync(2);
            await ExpectRowsAsync(Loc("#messageArea"), Stock, Missing);   // どちらも警告

            await LineSetAsync(0, "line-quantity", "20");
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), Missing);   // 在庫超過の行だけが消える

            await RemoveLineAsync(2);
            await QuietAsync();
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-44"), Basis("DEC-ORD-73"), Basis("DEC-ORD-76"), Basis("DEC-ORD-82")]
        public async Task 警告_行の削除と数量の変更で警告の行だけが増減する()
        {
            Ctx c = NewCtx();
            int[] ids = NewOrderAz(c, 2);

            await OpenEditAsync(ids[0]);
            await Expect(Lines).ToHaveCountAsync(2);
            await ExpectRowsAsync(Loc("#messageArea"), Missing);

            await LineSetAsync(0, "line-quantity", "21");
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), Stock, Missing);

            await RemoveLineAsync(2);
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), Stock);

            await LineSetAsync(0, "line-quantity", "20");
            await QuietAsync();
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [Test, Basis("規約：同時に当たるメッセージ（サーバの行は消さない）"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-34"), Basis("DEC-ORD-44"), Basis("DEC-ORD-73"), Basis("DEC-ORD-76")]
        public async Task 保存_ERR_CONFLICTの後の編集に警告も出る()
        {
            Ctx c = NewCtx();
            int[] ids = NewOrderAz(c, 21);
            int o = ids[0];

            await OpenEditAsync(o);
            await ExpectRowsAsync(Loc("#messageArea"), Stock, Missing);
            TestData.BumpOrder(o, 99.00m);
            await ClickAsync("#btnMain1");

            // 読み直した編集の画面：エラーが先、続いて警告 2 件
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), Stock, Missing);
            await Expect(Lines).ToHaveCountAsync(2);

            // 画面の script の警告の行だけが消え、サーバのエラーの行は消えない
            await LineSetAsync(0, "line-quantity", "20");
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), Missing);
            await RemoveLineAsync(2);
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict));
        }

        /// <summary>登録を開いた画面で、顧客・担当者・受注日（受注日 &gt; 要求納期にして関連チェックの違反にする）を入れる</summary>
        private async Task FillReversedDatesAsync(Ctx c)
        {
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await SetAsync("#OrderDate", "2198-04-02");
            await SetAsync("#RequiredDate", "2198-04-01");
            await QuietAsync();
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("EV-ORD-308"), Basis("ERR-VALIDATION"), Basis("ORD-T3"), Basis("OD-T3"), Basis("DEC-CMN-04"), Basis("DEC-ORD-31"), Basis("DEC-ORD-89")]
        public async Task 保存_検証エラーが複数なら1行ずつ出る()
        {
            Ctx c = NewCtx();
            int p = data.NewProduct(mark: 'P', unitPrice: 10.00m, unitsInStock: 100);
            await OpenNewAsync();
            await FillReversedDatesAsync(c);
            await LineSelectAsync(0, p);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            await QuietAsync();
            TestData.SetDiscontinued(p);   // 他の利用者が廃番にした

            await ClickAsync("#btnMain1");

            // 登録の画面に留まり、エラーが 2 行（まとめない）。廃番にした商品の選択は残る（DEC-ORD-89）
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(NonEmpty), ErrorRow("廃番商品は指定できません。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
            await Expect(Loc("#EmployeeID")).ToHaveValueAsync(c.E.ToString());
            await Expect(Loc("#OrderDate")).ToHaveValueAsync("2198-04-02");
            await Expect(Loc("#RequiredDate")).ToHaveValueAsync("2198-04-01");
            // 描き直しの後の並びは仕様に無いので、行は位置でなく選択で探す
            ILocator pRows = Lines.Filter(new LocatorFilterOptions { Has = Loc(".line-product option:checked[value='" + p + "']") });
            await Expect(pRows).ToHaveCountAsync(1);
            await Expect(pRows.Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(1);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("規約：同時に当たるメッセージ（サーバの行は消さない）"), Basis("ERR-VALIDATION"), Basis("DEC-CMN-04"), Basis("DEC-ORD-44")]
        public async Task 保存_検証エラーの再描画に在庫超過の警告も出る()
        {
            Ctx c = NewCtx();
            int p = data.NewProduct(mark: 'P', unitPrice: 10.00m, unitsInStock: 5);
            await OpenNewAsync();
            await FillReversedDatesAsync(c);
            await LineSelectAsync(0, p);
            await LineSetAsync(0, "line-quantity", "6");
            await ExpectWarningAsync(MsgStock);

            await ClickAsync("#btnMain1");

            // 登録の画面に留まり、エラーが先、続いて警告
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(NonEmpty), Stock);

            // 画面の script の警告の行だけが消え、サーバのエラーの行は消えない
            await LineSetAsync(0, "line-quantity", "5");
            await QuietAsync();
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(NonEmpty));
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-84"), Basis("OD-T1"), Basis("EV-ORD-306"), Basis("DEC-ORD-44")]
        public async Task 商品選択_重複のエラーと在庫超過の警告が両方出る()
        {
            int p = data.NewProduct(mark: 'P', unitPrice: 10.00m, unitsInStock: 5);
            await OpenNewAsync();
            await LineSelectAsync(0, p);
            await LineSetAsync(0, "line-quantity", "6");
            await ExpectWarningAsync(MsgStock);
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);

            await LineSelectAsync(1, p);   // 重複

            // 重複の選択の直後：エラーが先、続いて警告（1 行）。この後の操作でエラーの行が残るかは期待にしない（DEC-ORD-84）
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgDup), Stock);
            await Expect(Row(1).Locator(".line-product")).ToHaveValueAsync("");
        }

        [Test, Basis("規約：同時に当たるメッセージ"), Basis("DEC-ORD-84"), Basis("OD-T1"), Basis("EV-ORD-306"), Basis("DEC-ORD-73"), Basis("DEC-ORD-82")]
        public async Task 商品選択_重複のエラーと商品マスタに無い明細の警告が両方出る()
        {
            Ctx c = NewCtx();
            int[] ids = NewOrderAz(c, 2);

            await OpenEditAsync(ids[0]);
            await Expect(Lines).ToHaveCountAsync(2);
            await ExpectRowsAsync(Loc("#messageArea"), Missing);
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(3);

            await LineSelectAsync(2, ids[1]);   // A は行 0 にある（重複）

            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgDup), Missing);
            await Expect(Row(2).Locator(".line-product")).ToHaveValueAsync("");
        }

        // ================================================================ 受注管理の二重送信の防止（OrdTfDoubleSubmit）
        // 仕様：docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md の 4.4。

        /// <summary>編集：K の受注 o に明細 2 行を入れ、編集を開いて送料を 9 に変える（保存ボタンを押す直前まで）</summary>
        private async Task<int> PrepareEditAsync(Ctx c)
        {
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 100.00m, 12, 0.15f);
            data.NewDetail(o, c.P2, 50.00m, 2, 0.25f);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);
            await SetAsync("#Freight", "9");
            return o;
        }

        [Test, Basis("規約：送信を止めたら送信の処理を呼ばない"), Basis("VAL-DATE"), Basis("DEC-CMN-05"), Basis("DEC-ORD-30"), Basis("EV-ORD-308")]
        public async Task 保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する()
        {
            Ctx c = NewCtx();
            await FillRegisterAsync(c);
            await DateInput.TypePartialAsync(page, "#OrderDate");   // 入力途中の値
            await ClickNoPostAsync("#btnMain1");
            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(NonEmpty);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);   // 止めた後の状態（ダイアログとマスクが無い）を、直す操作の前に確かめる

            List<string> posts = DateInput.RecordPosts(page);
            await SetAsync("#OrderDate", "2198-03-05");
            await ClickAsync("#btnMain1");

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            string n = (await Loc("#orderId").InnerTextAsync()).Trim();
            data.Track(int.Parse(n));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + n + " を保存しました。"));
            posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts.Count, Is.EqualTo(1), "保存が送られている（POST：" + string.Join(", ", posts) + "）");
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1));
        }

        [TestCase("登録")]
        [TestCase("編集")]
        [Basis("規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）"), Basis("規約：Web Forms の二重送信の防止（FxDoubleTransmissionCheck）"), Basis("EV-ORD-308")]
        public async Task 保存_正しい入力は送信され処理中ダイアログが出る(string mode)
        {
            Ctx c = NewCtx();
            int o = 0;
            if (mode == "登録") await FillRegisterAsync(c); else o = await PrepareEditAsync(c);
            await SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs);
            Task<bool> dialog = await SubmitGuard.WatchProgressDialogAsync(page);

            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();
            await page.ClickAsync("#btnMain1", new PageClickOptions { NoWaitAfter = true });

            await SubmitGuard.ExpectProgressDialogAsync(dialog);
            await Expect(Loc("#detailList")).ToBeVisibleAsync(SlowVisible);
            string n = (await Loc("#orderId").InnerTextAsync()).Trim();
            data.Track(int.Parse(n));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + n + " を保存しました。"));
            if (mode == "登録") Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1));
            else
            {
                Assert.That(n, Is.EqualTo(o.ToString()));
                await Expect(Loc("#freight")).ToHaveTextAsync("9.00");
            }
        }

        [TestCase("登録")]
        [TestCase("編集")]
        [Basis("規約：Web Forms の二重送信の防止（FxDoubleTransmissionCheck。2 回目の Fx_OnSubmit が false）"), Basis("EV-ORD-308")]
        public async Task 保存_送信中の2回目の送信は止める(string mode)
        {
            Ctx c = NewCtx();
            int o = 0;
            if (mode == "登録") await FillRegisterAsync(c); else o = await PrepareEditAsync(c);
            SubmitGuard.PostCounter posts = await SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs);

            await SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnMain1", posts);

            await Expect(Loc("#detailList")).ToBeVisibleAsync(SlowVisible);
            string n = (await Loc("#orderId").InnerTextAsync()).Trim();
            data.Track(int.Parse(n));
            await ExpectRowsAsync(Loc("#messageArea"), InfoRow("受注 ID " + n + " を保存しました。"));
            Assert.That(posts.Count, Is.EqualTo(1), "2 回目の送信が止められていない（POST の件数）");
            if (mode == "登録") Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(1));
            else
            {
                Assert.That(n, Is.EqualTo(o.ToString()));
                Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(2));
            }
        }

        // ================================================================ 受注詳細の登録・編集の追加（OrdTfEditCase13。仕様 4.10・4.11）

        [Test, Basis("DEC-ORD-87"), Basis("ORD-T4"), Basis("ERR-CONFLICT"), Basis("EV-ORD-301"), Basis("EV-ORD-308"), Basis("規約：同時に当たるメッセージ")]
        public async Task 保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            int shippedVersion = await OpenEditChangeAndShipAsync(o);

            await ClickSaveAndWaitPostAsync();

            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), ErrorRow(MsgShipped));
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(row.ShippedDate, Is.EqualTo(DateTime.Today));
            Assert.That(row.RowVersion, Is.EqualTo(shippedVersion));
        }

        [Test, Basis("ORD-T4"), Basis("EV-ORD-308"), Basis("ERR-CONFLICT"), Basis("DEC-ORD-34")]
        public async Task 保存_編集中に出荷確定された後の保存は受注を書き換えない()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);   // 明細 1 行（無いと検証エラーで止まり、RowVersion の守りが無くても通る）
            int shippedVersion = await OpenEditChangeAndShipAsync(o);

            await ClickSaveAndWaitPostAsync();   // 応答の後に DB を読む

            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(row.ShippedDate, Is.EqualTo(DateTime.Today));
            Assert.That(row.RowVersion, Is.EqualTo(shippedVersion));
        }

        // ================================================================ 出荷済の受注の編集の保存の ERR-BIZ（OrdTfTidy の A。DEC-ORD-100・DEC-ORD-101）
        // 仕様：docs/spec/test3-testfirst-OrdTfTidy-webforms-tests.md の 2 章。

        /// <summary>
        /// 編集を開き、入力を前と違う値に変え（#Freight・.line-quantity はポストバックする）、他の利用者が出荷日だけを入れた状態（RowVersion は動かさない）にして、保存する。
        /// 保存の前の受注・明細の写しを返す（出荷日を入れた後）。
        /// </summary>
        private async Task<KeyValuePair<TestData.OrderRow, List<TestData.DetailRow>>> SaveAfterShippedDateOnlyAsync(int o)
        {
            await OpenEditAsync(o);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await SetAsync("#ShipCity", "Osaka");
            await SetAsync("#Freight", "9.25");
            await LineSetAsync(0, "line-quantity", "3");
            TestData.SetShippedDate(o, DateTime.Today);   // ポストバックを伴う編集の後・保存の前
            TestData.OrderRow before = TestData.GetOrder(o);
            List<TestData.DetailRow> beforeDetails = TestData.GetDetails(o);
            // 状況を作れたことの確かめ（保存の前）
            Assert.That(before.ShippedDate, Is.EqualTo(DateTime.Today));
            Assert.That(before.RowVersion, Is.EqualTo(1));
            Assert.That(before.ShipCity, Is.EqualTo("Chuo"));
            Assert.That(before.Freight, Is.EqualTo(5.00m));
            Assert.That(beforeDetails.Count, Is.EqualTo(2));
            Assert.That(beforeDetails.Select(d => d.Quantity).OrderBy(q => q).ToList(), Is.EqualTo(new List<int> { 1, 2 }));

            await ClickSaveAndWaitPostAsync();
            return new KeyValuePair<TestData.OrderRow, List<TestData.DetailRow>>(before, beforeDetails);
        }

        /// <summary>受注・明細が保存の前の写しのまま（受注の全列・明細の各行の全列）</summary>
        private static void AssertNotWritten(int o, TestData.OrderRow before, List<TestData.DetailRow> beforeDetails)
        {
            TestData.OrderRow row = TestData.GetOrder(o);
            Assert.That(row.CustomerID, Is.EqualTo(before.CustomerID));
            Assert.That(row.EmployeeID, Is.EqualTo(before.EmployeeID));
            Assert.That(row.OrderDate, Is.EqualTo(before.OrderDate));
            Assert.That(row.RequiredDate, Is.EqualTo(before.RequiredDate));
            Assert.That(row.ShippedDate, Is.EqualTo(before.ShippedDate));
            Assert.That(row.ShipVia, Is.EqualTo(before.ShipVia));
            Assert.That(row.Freight, Is.EqualTo(before.Freight));
            Assert.That(row.ShipName, Is.EqualTo(before.ShipName));
            Assert.That(row.ShipAddress, Is.EqualTo(before.ShipAddress));
            Assert.That(row.ShipCity, Is.EqualTo(before.ShipCity));
            Assert.That(row.ShipRegion, Is.EqualTo(before.ShipRegion));
            Assert.That(row.ShipPostalCode, Is.EqualTo(before.ShipPostalCode));
            Assert.That(row.ShipCountry, Is.EqualTo(before.ShipCountry));
            Assert.That(row.RowVersion, Is.EqualTo(before.RowVersion));
            List<TestData.DetailRow> now = TestData.GetDetails(o);
            Assert.That(now.Count, Is.EqualTo(beforeDetails.Count));
            foreach (TestData.DetailRow b in beforeDetails)
            {
                TestData.DetailRow n = now.Single(d => d.ProductID == b.ProductID);
                Assert.That(n.UnitPrice, Is.EqualTo(b.UnitPrice));
                Assert.That(n.Quantity, Is.EqualTo(b.Quantity));
                Assert.That(n.Discount, Is.EqualTo(b.Discount));
                Assert.That(n.RowVersion, Is.EqualTo(b.RowVersion));
            }
        }

        private int NewShippedAfterOpenOrder(Ctx c)
        {
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            data.NewDetail(o, c.P2, 20.00m, 2, 0f);
            return o;
        }

        [Test, Basis("DEC-ORD-100"), Basis("EV-ORD-308"), Basis("ERR-BIZ"), Basis("ORD-T4"), Basis("共通仕様 4 節（メッセージ表示）"), Basis("規約：画面共通")]
        public async Task 保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない()
        {
            Ctx c = NewCtx();
            int o = NewShippedAfterOpenOrder(c);

            var before = await SaveAfterShippedDateOnlyAsync(o);

            // 先に DB（受注が書き換わったために落ちていないことを示す）、次にメッセージ
            AssertNotWritten(o, before.Key, before.Value);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
        }

        [Test, Basis("DEC-ORD-101"), Basis("DEC-ORD-100"), Basis("EV-ORD-301"), Basis("DEC-ORD-87"), Basis("ORD-T4"), Basis("ERR-BIZ"), Basis("共通仕様 4 節（メッセージ表示）")]
        public async Task 保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す()
        {
            Ctx c = NewCtx();
            int o = NewShippedAfterOpenOrder(c);

            var before = await SaveAfterShippedDateOnlyAsync(o);

            AssertNotWritten(o, before.Key, before.Value);
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped));
            // 受注詳細（照会）へ戻り、入力は捨てて DB の今の受注を出す
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
            await Expect(Loc("#shipCity")).ToHaveTextAsync("Chuo");
            await Expect(Loc("#freight")).ToHaveTextAsync("5.00");
            await Expect(Loc("#shippedDate")).ToHaveTextAsync(DateTime.Today.ToString("yyyy/MM/dd"));
            await Expect(DetailRows).ToHaveCountAsync(2);
        }

        [Test, Basis("規約：日付の入力（変換は yyyy-MM-dd に厳密に合う値だけ）"), Basis("DEC-ORD-29"), Basis("VAL-DATE"), Basis("DEC-CMN-05")]
        public async Task 保存_受注日の5桁の年は形式の違反として扱い保存しない()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await LineSelectAsync(0, c.P1);
            await Expect(Loc("#OrderDate")).ToBeVisibleAsync();
            try { await page.FillAsync("#OrderDate", "12345-01-02"); }
            catch (PlaywrightException)
            {
                await page.EvalOnSelectorAsync("#OrderDate",
                    "e => { e.value = '12345-01-02'; e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })); }");
            }
            Assert.That(await page.InputValueAsync("#OrderDate"), Is.EqualTo("12345-01-02"), "前提：5 桁の年が値になっている");

            await ClickNoPostAsync("#btnMain1");

            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#OrderDateError")).ToHaveClassAsync(Danger);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
        }

        [Test, Basis("DEC-ORD-89"), Basis("ERR-VALIDATION"), Basis("OD-T3"), Basis("EV-ORD-308")]
        public async Task 保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す()
        {
            Ctx c = NewCtx();
            int p = data.NewProduct(mark: 'P', unitPrice: 10.00m, unitsInStock: 100);
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(1);
            await ClickAsync("#btnAddLine");
            await Expect(Lines).ToHaveCountAsync(2);
            await LineSelectAsync(1, p);
            await LineSetAsync(1, "line-quantity", "1");
            TestData.SetDiscontinued(p);

            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow("廃番商品は指定できません。"));
            await Expect(Lines).ToHaveCountAsync(2);
            ILocator pRow = Lines.Filter(new LocatorFilterOptions { Has = page.Locator(".line-product option:checked[value='" + p + "']") });
            await Expect(pRow).ToHaveCountAsync(1);
            await Expect(pRow.Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(1);
            ILocator aRow = Lines.Filter(new LocatorFilterOptions { Has = page.Locator(".line-product option:checked[value='" + c.P1 + "']") });
            await Expect(aRow).ToHaveCountAsync(1);
            await Expect(aRow.Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(0);
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(1));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("DEC-ORD-89"), Basis("ERR-VALIDATION"), Basis("OD-T3"), Basis("EV-ORD-308"), Basis("DEC-ORD-49")]
        public async Task 保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す()
        {
            Ctx c = NewCtx();
            int a = data.NewProduct(name: "EditTf A", unitPrice: 10.00m, unitsInStock: 100);
            int b = data.NewProduct(name: "EditTf B", unitPrice: 20.00m, unitsInStock: 100);
            int p = data.NewProduct(mark: 'P', unitPrice: 30.00m, unitsInStock: 100);
            int o = NewEditOrder(c);
            data.NewDetail(o, a, 10.00m, 1, 0f);
            data.NewDetail(o, b, 20.00m, 1, 0f);
            await OpenEditAsync(o);
            await Expect(Lines).ToHaveCountAsync(2);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(a.ToString());   // 商品名の昇順（EV-ORD-301 手順 3-4）
            await LineSelectAsync(0, p);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync(p.ToString());
            TestData.SetDiscontinued(p);

            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow("廃番商品は指定できません。"));
            await Expect(Lines).ToHaveCountAsync(2);
            ILocator pRow = Lines.Filter(new LocatorFilterOptions { Has = page.Locator(".line-product option:checked[value='" + p + "']") });
            await Expect(pRow).ToHaveCountAsync(1);
            await Expect(pRow.Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(1);
            ILocator bRow = Lines.Filter(new LocatorFilterOptions { Has = page.Locator(".line-product option:checked[value='" + b + "']") });
            await Expect(bRow).ToHaveCountAsync(1);
            await Expect(bRow.Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(0);
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(2));
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
        }

        [Test, Basis("DEC-ORD-90"), Basis("DEC-CMN-02"), Basis("ORD-T5"), Basis("DEC-ORD-43"), Basis("EV-ORD-301"), Basis("SC-ORD-03-I16")]
        public async Task 編集_明細が0件の受注は空行を1行出す()
        {
            Ctx c = NewCtx();
            int o = NewEditOrder(c);   // 送料 5.00・明細なし

            await OpenEditAsync(o);

            await Expect(Lines).ToHaveCountAsync(1);
            await Expect(Row(0).Locator(".line-product")).ToHaveValueAsync("");
            await Expect(Row(0).Locator(".line-discount")).ToHaveValueAsync(NumRe(0m));
            await Expect(Row(0).Locator(".line-quantity")).ToHaveValueAsync("1");
            await Expect(Row(0).Locator(".line-remove")).ToBeDisabledAsync();
            await Expect(Loc("#subtotal")).ToHaveTextAsync("0.00");
            await Expect(Loc("#total")).ToHaveTextAsync("5.00");
            await Expect(Loc("#btnMain1")).ToBeEnabledAsync();

            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
            await Expect(Row(0).Locator(".line-product-error")).ToHaveTextAsync(NonEmpty);
            await Expect(Row(0).Locator(".line-product-error")).ToHaveClassAsync(Danger);
            Assert.That(TestData.GetOrder(o).RowVersion, Is.EqualTo(1));
            Assert.That(TestData.GetDetails(o).Count, Is.EqualTo(0));
        }

        [Test, Basis("対象の仕様 OrdTfEditCase13「画面の出力」（仕様の ID は無い。決定 2）"), Basis("QUALITY.md 4 節（Web のセキュリティ）")]
        public async Task 編集_DBの文字列と入力の文字列はエンコードして出す()
        {
            string k = data.NewCustomer('K', phone: "<b>1</b>", address: "<i>A&amp;B</i>", city: "C<u>1</u>");
            string last = TestData.NewLastName('E'), first = TestData.NewFirstName('F');
            int e = data.NewEmployee(last, first);
            int s = data.NewShipper();
            int o = data.NewOrder(customerId: k, employeeId: e, orderDate: new DateTime(2198, 3, 5), requiredDate: new DateTime(2198, 4, 1),
                shipVia: s, freight: 5.00m, shipName: "<s>x</s>&amp;", shipAddress: "a", shipCity: "c", shipRegion: "r", shipPostalCode: "p", shipCountry: "j");
            data.NewDetail(o, data.NewProduct(mark: 'A', unitPrice: 10.00m, unitsInStock: 100), 10.00m, 1, 0f);

            await OpenEditAsync(o);
            await Expect(Loc("#ShipName")).ToHaveValueAsync("<s>x</s>&amp;");
            await SelectAsync("#CustomerID", "");
            await SelectAsync("#CustomerID", k);
            await Expect(Loc("#customerPhone")).ToHaveTextAsync("<b>1</b>");
            await Expect(Loc("#customerAddress")).ToContainTextAsync("<i>A&amp;B</i>");
            await Expect(Loc("#customerAddress")).ToContainTextAsync("C<u>1</u>");
            await SetAsync("#ShipCity", "<em>y</em>");
            await SetAsync("#Freight", "-1");
            await ClickAsync("#btnMain1");

            await Expect(Loc("#FreightError")).ToHaveTextAsync(NonEmpty);   // 描き直し
            await Expect(Loc("#ShipCity")).ToHaveValueAsync("<em>y</em>");
            await Expect(Loc("#ShipName")).ToHaveValueAsync("<s>x</s>&amp;");
            await Expect(Loc("#customerPhone b")).ToHaveCountAsync(0);
            await Expect(Loc("#customerAddress i")).ToHaveCountAsync(0);
            await Expect(Loc("#customerAddress u")).ToHaveCountAsync(0);
            await Expect(Loc("#ShipCity").Locator("xpath=..").Locator("em")).ToHaveCountAsync(0);
            await Expect(Loc("#ShipCityError em")).ToHaveCountAsync(0);
        }

        // ================================================================ 入力途中の日付と、値を反映するポストバック・キャンセル（C-79〜C-83）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCase13-webforms-tests.md の 4.12（決定 8・決定 9）。
        // 値を反映・保存する送信は画面の script が止めて形式の違反を出す。入力を捨てる送信（キャンセル）は止めない。

        [TestCase("#OrderDate", "顧客の選択")]
        [TestCase("#RequiredDate", "商品の選択")]
        [TestCase("#OrderDate", "送料の確定")]
        [TestCase("#RequiredDate", "明細行追加")]
        [TestCase("#OrderDate", "行削除")]
        [Basis("規約：日付の入力（入力途中の値は形式の違反。未入力として扱わない）"), Basis("VAL-DATE"), Basis("DEC-ORD-29"), Basis("DEC-ORD-30"), Basis("DEC-CMN-05"), Basis("決定 8（値を反映する送信は止める）")]
        public async Task 日付入力途中_値を反映する操作は送信されず形式の違反が出る(string field, string op)
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await LineSelectAsync(0, c.P1);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            if (op == "行削除")
            {
                await ClickAsync("#btnAddLine");
                await Expect(Lines).ToHaveCountAsync(2);
                await LineSelectAsync(1, c.P2);
                await Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(20.00m));
            }
            await Expect(Loc("#total")).ToHaveTextAsync(op == "行削除" ? "30.00" : "10.00");
            string phone = await Loc("#customerPhone").InnerTextAsync();
            List<string> posts = DateInput.RecordPosts(page);
            await DateInput.TypePartialAsync(page, field);   // 入力途中の値

            if (op == "顧客の選択") await page.SelectOptionAsync("#CustomerID", c.K2);
            else if (op == "商品の選択") await Row(0).Locator(".line-product").SelectOptionAsync(c.P2.ToString());
            else if (op == "送料の確定") { await Loc("#Freight").FillAsync("7"); await Loc("#Freight").BlurAsync(); }
            else if (op == "明細行追加") await page.ClickAsync("#btnAddLine");
            else await Row(0).Locator(".line-remove").ClickAsync();

            string error = field + "Error";
            string other = (field == "#OrderDate" ? "#RequiredDate" : "#OrderDate") + "Error";
            await Expect(Loc(error)).ToHaveTextAsync(NonEmpty);
            await Expect(Loc(error)).ToHaveClassAsync(Danger);
            await Expect(Loc(other)).ToHaveTextAsync(Empty);
            Assert.That(await DateInput.IsBadInputAsync(page, field), Is.True, "入力途中のまま");
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            await DateInput.ExpectNoPostAsync(page, posts);
            await ExpectNoDialogAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            if (op == "顧客の選択") await Expect(Loc("#customerPhone")).ToHaveTextAsync(phone);
            else if (op == "商品の選択") await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            else if (op == "送料の確定") await Expect(Loc("#total")).ToHaveTextAsync("10.00");
            else if (op == "明細行追加") await Expect(Lines).ToHaveCountAsync(1);
            else await Expect(Lines).ToHaveCountAsync(2);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("規約：送信を止めたときは送信の処理を呼ばない（送信済みの印を残さない）"), Basis("VAL-DATE"), Basis("DEC-ORD-30"), Basis("EV-ORD-306"), Basis("決定 8（値を反映する送信は止める）")]
        public async Task 日付入力途中_止めた後に直して操作すると送信され反映される()
        {
            Ctx c = NewCtx();
            int p3 = data.NewProduct(mark: 'C', unitPrice: 30.00m, unitsInStock: 100);
            await OpenNewAsync();
            await SelectAsync("#CustomerID", c.K);
            await SelectAsync("#EmployeeID", c.E.ToString());
            await LineSelectAsync(0, c.P1);
            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m));
            List<string> posts = DateInput.RecordPosts(page);
            await DateInput.TypePartialAsync(page, "#RequiredDate");   // 入力途中の値
            await Row(0).Locator(".line-product").SelectOptionAsync(c.P2.ToString());   // 止まる
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(NonEmpty);
            await SubmitGuard.ExpectNoProgressDialogAsync(page);
            await DateInput.ExpectNoPostAsync(page, posts);

            posts = DateInput.RecordPosts(page);
            await SetAsync("#RequiredDate", "2198-04-01");
            await LineSelectAsync(0, p3);   // サーバ側の選択は P1 のまま。P3 への変更として処理される

            await Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(30.00m));
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#RequiredDate")).ToHaveValueAsync("2198-04-01");
            posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts.Count, Is.EqualTo(1), "反映の送信が出ている（POST：" + string.Join(", ", posts) + "）");
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("DEC-ORD-37"), Basis("決定 8（入力途中の日付は変更ありとみなす）")]
        public async Task キャンセル_日付が入力途中なら変更ありとみなして確認する()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await DateInput.TypePartialAsync(page, "#RequiredDate");   // 入力途中の値
            List<string> posts = DateInput.RecordPosts(page);

            await ClickNoPostAsync("#btnCancel");   // 送信が出るかどうかは、確認の表示（Expect）で見る（送られなければ確認が出ない）

            await ExpectDialogAsync(MsgCancel);
            posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts.Count, Is.EqualTo(1), "キャンセルの送信は止めない（POST：" + string.Join(", ", posts) + "）");
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
        }

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-2"), Basis("画面遷移 F-3"), Basis("VAL-DATE"), Basis("決定 8（入力を捨てる送信は止めない）"), Basis("DEC-ORD-86")]
        public async Task キャンセル_日付が入力途中でも承認すると送信が止まらず一覧へ戻る()
        {
            string k = data.NewCustomer('K');
            data.NewOrder(customerId: k, orderDate: new DateTime(2198, 1, 1));
            await page.GotoAsync(ListUrl);
            await ClickAsync("#btnNew");
            await DateInput.TypePartialAsync(page, "#RequiredDate");   // 入力途中の値
            List<string> posts = DateInput.RecordPosts(page);
            await ClickNoPostAsync("#btnCancel");   // 送信が出るかどうかは、確認の表示（Expect）で見る
            await ExpectDialogAsync(MsgCancel);

            await AnswerAsync(true);

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            await Expect(Loc("#messageArea .text-danger")).ToHaveCountAsync(0);
            posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）
            Assert.That(posts.Count, Is.GreaterThanOrEqualTo(1), "送信が止まっていない（POST：" + string.Join(", ", posts) + "）");
            Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(1));
        }

        [Test, Basis("規約：日付の入力（入力途中の値は形式の違反。未入力として扱わない）"), Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("VAL-DATE"), Basis("DEC-ORD-30"), Basis("決定 9（「いいえ」の後の描き直しで、その欄の直下に形式の違反を出す。文言は画面の script と同じ）")]
        public async Task キャンセル_日付が入力途中のまま取り消すとその欄の直下に形式の違反が出る()
        {
            Ctx c = NewCtx();
            await OpenNewAsync();
            await DateInput.TypePartialAsync(page, "#RequiredDate");   // 入力途中の値
            await ClickNoPostAsync("#btnMain1");   // 画面の script が出す文言を控える
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(NonEmpty);
            string text = (await Loc("#RequiredDateError").InnerTextAsync()).Trim();

            await ClickNoPostAsync("#btnCancel");   // 送信が出るかどうかは、確認の表示（Expect）で見る
            await ExpectDialogAsync(MsgCancel);
            await AnswerAsync(false);

            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(NonEmpty);
            await Expect(Loc("#RequiredDateError")).ToHaveClassAsync(Danger);
            await Expect(Loc("#RequiredDateError")).ToHaveTextAsync(text);
            await Expect(Loc("#OrderDateError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
            Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(0));
        }

        // ================================================================ 出荷ダイアログの 19 回目の申し送りの片付け（OrdTfShipFollowup。仕様 docs/spec/test3-testfirst-OrdTfShipFollowup-webforms-tests.md の FU-1・FU-2）

        private int routed;
        private int hookId;

        /// <summary>仕掛け（route）の中で起きた例外の控え（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>
        private readonly HookGuard hook = new HookGuard();

        private static readonly LocatorAssertionsToHaveTextOptions LongText = new LocatorAssertionsToHaveTextOptions { Timeout = 60000 };

        /// <summary>受注 ID のリンクがある一覧の行</summary>
        private ILocator RowOf(int orderId)
        {
            return ListRows.Filter(new LocatorFilterOptions { Has = page.Locator("td:first-child a:text-is('" + orderId + "')") });
        }

        /// <summary>
        /// 保存の POST の最初の 1 回を捕まえ、サーバにコミットさせ（302 を返させ）、Location が locationRe に合い shouldAct のときだけ act で受注を消す。
        /// その後、応答をそのまま返す（合わない応答は何もせず返す）。リダイレクトで続く GET は route に回らないので、POST で捕まえる
        /// </summary>
        private async Task HookSaveAsync(Regex locationRe, Func<int, bool> shouldAct, Action<int> act)
        {
            await page.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)
                    {
                        r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });
                        string loc = null;
                        if (r.Status == 302)
                        {
                            foreach (var h in r.HeadersArray)
                                if (string.Equals(h.Name, "Location", StringComparison.OrdinalIgnoreCase)) { loc = h.Value; break; }
                        }
                        Match m = loc == null ? null : locationRe.Match(loc);
                        if (m != null && m.Success)
                        {
                            int id = int.Parse(m.Groups[1].Value);
                            if (shouldAct(id)) { act(id); hookId = id; }
                        }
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
                    // ほかの例外（Location の解釈・DB の削除など）：控えて、route を終わらせる（終わらせないと保存が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする
                    await hook.RecordAsync(ex, route, r);
                }
            });
        }

        /// <summary>
        /// 一覧にいる状態から、o2 の詳細（#messageArea が空）→ 編集（#messageArea が空）。backFirst なら詳細の後に一覧へ戻って #messageArea が空を確かめ、o2 の詳細から続ける。
        /// 画面が替わったことを、その画面にだけある要素で待ってから #messageArea を見る
        /// </summary>
        private async Task ExpectNoStaleMessagesAsync(int o2, bool backFirst)
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await RowOf(o2).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o2.ToString(), LongText);
            await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
            await ExpectNoRowsAsync(Loc("#messageArea"));
            if (backFirst)
            {
                await page.ClickAsync("#btnBack");
                await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
                await ExpectNoRowsAsync(Loc("#messageArea"));
                await RowOf(o2).Locator("td:first-child a").ClickAsync();
                await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
                await Expect(Loc("#orderId")).ToHaveTextAsync(o2.ToString(), LongText);
            }
            await ClickNoPostAsync("#btnEdit");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveTextAsync(o2.ToString(), LongText);
            await ExpectNoRowsAsync(Loc("#messageArea"));
        }

        [TestCase("登録")]
        [TestCase("編集")]
        [Basis("EV-ORD-308"), Basis("EV-ORD-201"), Basis("共通仕様 7 節（ERR-NOTFOUND）"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-35"), Basis("DEC-ORD-92"), Basis("規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない）")]
        public async Task 保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない(string mode)
        {
            bool isNew = mode == "登録";
            routed = 0; hookId = 0;
            Ctx c = NewCtx();
            int o2 = data.NewOrder(customerId: c.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));
            int o = 0;
            if (!isNew)
            {
                o = NewEditOrder(c);
                data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            }
            await ListSearchAsync(c.K);
            await Expect(RowOf(o2)).ToBeVisibleAsync();   // 検索の結果（一覧状態が保持された後）を待つ
            if (isNew)
            {
                await FillRegisterAsync(c);
            }
            else
            {
                await RowOf(o).Locator("td:first-child a").ClickAsync();
                await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), LongText);
                await ClickNoPostAsync("#btnEdit");
                await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);
                await SetAsync("#Freight", "7");
            }
            // 保存の POST が 302（詳細へ）を返した後、詳細の GET の前に、保存された受注を消す
            await HookSaveAsync(new Regex(@"OrdTfDetail\.aspx\?id=(\d+)", RegexOptions.IgnoreCase), id => id != o2,
                id => { if (isNew) data.Track(id); TestData.DeleteOrder(id); });
            await ClickAsync("#btnMain1");

            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            int saved = hookId;
            Assert.That(saved, Is.GreaterThan(0), "仕掛けが働いていない（保存の POST の応答の Location から受注 ID を読めていない）");
            if (!isNew) Assert.That(saved, Is.EqualTo(o));
            await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound), InfoRow("受注 ID " + saved + " を保存しました。"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(saved)).ToHaveCountAsync(0);
            await Expect(RowOf(o2)).ToHaveCountAsync(1);

            await ExpectNoStaleMessagesAsync(o2, true);
        }

        [TestCase("削除")]
        [TestCase("出荷済")]
        [Basis("EV-ORD-308"), Basis("EV-ORD-301"), Basis("共通仕様 7 節"), Basis("HLD/Common.md 4 節（メッセージの種類の区別）"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-34"), Basis("DEC-ORD-87"), Basis("DEC-ORD-93"), Basis("規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない）")]
        public async Task 保存_ERR_CONFLICTの後の再読み込みで受注が消えるか出荷されても古いメッセージが次の画面に残らない(string how)
        {
            bool del = how == "削除";
            Ctx c = NewCtx();
            int o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            int o2 = data.NewOrder(customerId: c.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));
            await ListSearchAsync(c.K);
            await Expect(RowOf(o2)).ToBeVisibleAsync();
            await RowOf(o).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), LongText);
            await ClickNoPostAsync("#btnEdit");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);
            await SetAsync("#ShipCity", "Osaka");
            if (del)
            {
                TestData.BumpOrder(o, 99.00m);   // 保存を ERR-CONFLICT にする
                // 保存と再読み込みは同じ要求の中なので、HTTP の間に窓は無い。テストが作った顧客 K2 の行をコミットせずに書き換えて持ち、
                // 保存の要求が最新の読み直し（顧客の選択肢の SELECT。受注の SELECT より前）で待たされている間に、受注を消す
                TestData.CustomerLock gate = TestData.HoldCustomerLock(c.K2);
                Task save = null;
                try
                {
                    save = ClickAsync("#btnMain1");
                    string sql = await gate.WaitUntilBlockedAsync(AppHost.AppProcessId, 10000);
                    Assert.That(sql, Is.Not.Null, "保存の要求が待たされない（窓が作れない）：" + gate.Diagnostics);
                    TestContext.Progress.WriteLine("窓：待たされた SQL = [" + Regex.Replace(sql, @"\s+", " ").Trim() + "] host_process_id = " + gate.BlockedHostProcessId
                        + "（iisexpress = " + AppHost.AppProcessId + "）program_name（アプリ）= [" + gate.BlockedProgramName + "]・（ロックの接続）= [" + gate.HolderProgramName + "]");
                    Assert.That(Regex.IsMatch(sql, @"FROM\s+Customers", RegexOptions.IgnoreCase) && Regex.IsMatch(sql, @"ORDER\s+BY", RegexOptions.IgnoreCase)
                        && !Regex.IsMatch(sql, @"\bWHERE\b", RegexOptions.IgnoreCase),
                        "待たされている SQL が顧客の選択肢の SELECT でない（窓の作り方が合わない）：" + sql);
                    TestData.DeleteOrder(o);
                }
                finally
                {
                    gate.Dispose();   // ロールバック（ロックを外す）
                }
                await save;
            }
            else
            {
                TestData.ShipOrder(o);   // 保存を ERR-CONFLICT にし、出荷済にする（C-74b と同じ）
                await ClickAsync("#btnMain1");
            }

            if (del)
            {
                await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
                await Expect(Loc("#orderId")).ToHaveCountAsync(0);
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound), ErrorRow(MsgConflict));
                await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
                await Expect(RowOf(o)).ToHaveCountAsync(0);
                await Expect(RowOf(o2)).ToHaveCountAsync(1);
                await ExpectNoStaleMessagesAsync(o2, false);
            }
            else
            {
                await Expect(Loc("#detailList")).ToBeVisibleAsync(Long);
                await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), LongText);
                await Expect(Loc("#CustomerID")).ToHaveCountAsync(0);
                await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), ErrorRow(MsgShipped));
                await page.ClickAsync("#btnBack");
                await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
                await ExpectNoRowsAsync(Loc("#messageArea"));
                await ExpectNoStaleMessagesAsync(o2, false);
            }
        }

        // ================================================================ 詳細へ運んだエラーの片付け（OrdTfMsgCarry。仕様 docs/spec/test3-testfirst-OrdTfMsgCarry-webforms-tests.md の MC-1・MC-2。DEC-ORD-94）

        /// <summary>
        /// 直接開く要求（GotoAsync。リダイレクトで続く要求ではない）の GET のうち、URL が urlRe に合う最初の 1 回を捕まえ、
        /// サーバに処理させ（302 を返させ）、Location が locationRe に合い shouldAct のときだけ act で受注を消す。その後、応答をそのまま返す
        /// </summary>
        private async Task HookNavigationAsync(Regex urlRe, Regex locationRe, Func<int, bool> shouldAct, Action<int> act)
        {
            await page.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "GET" && urlRe.IsMatch(route.Request.Url) && Interlocked.Exchange(ref routed, 1) == 0)
                    {
                        r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });
                        string loc = null;
                        if (r.Status == 302)
                        {
                            foreach (var h in r.HeadersArray)
                                if (string.Equals(h.Name, "Location", StringComparison.OrdinalIgnoreCase)) { loc = h.Value; break; }
                        }
                        Match m = loc == null ? null : locationRe.Match(loc);
                        if (m != null && m.Success)
                        {
                            int id = int.Parse(m.Groups[1].Value);
                            if (shouldAct(id)) { act(id); hookId = id; }
                        }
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
                    // ほかの例外：控えて、route を終わらせる（終わらせないと操作が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする
                    await hook.RecordAsync(ex, route, r);
                }
            });
        }

        /// <summary>一覧が表示され（保持された一覧状態＝顧客 K。全 1 件で o は無く o2 がある）、メッセージ領域が rows のとおり（DEC-ORD-28）。次の画面に古い行が残らない</summary>
        private async Task ExpectBackToListAsync(Ctx c, int o, int o2, params MsgRow[] rows)
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            Assert.That(hookId, Is.EqualTo(o), "仕掛けが働いていない（受注 " + o + " を消せていない）");
            await ExpectRowsAsync(Loc("#messageArea"), rows);
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(c.K);
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 1 件");
            await Expect(RowOf(o)).ToHaveCountAsync(0);
            await Expect(RowOf(o2)).ToHaveCountAsync(1);
            await ExpectNoStaleMessagesAsync(o2, true);
        }

        /// <summary>編集用の受注 o（明細 1 行）と、同じ K の別の受注 o2 を作る</summary>
        private void NewMsgCarryOrders(Ctx c, out int o, out int o2)
        {
            o = NewEditOrder(c);
            data.NewDetail(o, c.P1, 10.00m, 1, 0f);
            o2 = data.NewOrder(customerId: c.K, orderDate: new DateTime(2198, 3, 2), requiredDate: new DateTime(2198, 12, 31));
        }

        [Test]
        [Basis("EV-ORD-308"), Basis("EV-ORD-301"), Basis("EV-ORD-201"), Basis("共通仕様 7 節（ERR-NOTFOUND・ERR-CONFLICT）"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-87"), Basis("DEC-ORD-93"), Basis("DEC-ORD-94"), Basis("規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない）")]
        public async Task 保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDとERR_CONFLICTが出て出荷済は出ず次の画面に残らない()
        {
            routed = 0; hookId = 0;
            Ctx c = NewCtx();
            int o, o2;
            NewMsgCarryOrders(c, out o, out o2);
            await ListSearchAsync(c.K);
            await Expect(RowOf(o2)).ToBeVisibleAsync();
            await RowOf(o).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), LongText);
            await ClickNoPostAsync("#btnEdit");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);
            await SetAsync("#ShipCity", "Osaka");
            TestData.ShipOrder(o);   // 保存を ERR-CONFLICT にし、出荷済にする（C-74b と同じ）
            // 保存の POST が 302（詳細へ）を返した後、詳細の GET の前に、受注を消す
            await HookSaveAsync(new Regex(@"OrdTfDetail\.aspx\?id=(\d+)", RegexOptions.IgnoreCase), id => id == o, id => TestData.DeleteOrder(o));
            await ClickAsync("#btnMain1");

            await ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound), ErrorRow(MsgConflict));
        }

        [Test]
        [Basis("EV-ORD-301"), Basis("EV-ORD-201"), Basis("共通仕様 7 節（ERR-NOTFOUND）"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-94"), Basis("規約：画面共通（当たらないメッセージは出さない）")]
        public async Task 編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない()
        {
            routed = 0; hookId = 0;
            Ctx c = NewCtx();
            int o, o2;
            NewMsgCarryOrders(c, out o, out o2);
            TestData.ShipOrder(o);
            await ListSearchAsync(c.K);
            await Expect(RowOf(o2)).ToBeVisibleAsync();
            await HookNavigationAsync(new Regex(@"OrdTfEdit\.aspx\?mode=edit&id=" + o + @"(?:&|$)", RegexOptions.IgnoreCase),
                new Regex(@"OrdTfDetail\.aspx\?id=(" + o + @")(?:&|$)", RegexOptions.IgnoreCase), id => id == o, id => TestData.DeleteOrder(o));
            await OpenEditAsync(o);

            await ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound));
        }

        // ================================================================ 出荷済で保存が止まり受注詳細へ戻した後に受注が消えていたとき（OrdTfTidy2 の A。仕様 docs/spec/test3-testfirst-OrdTfTidy2-webforms-tests.md の TD-1。DEC-ORD-102）

        [Test]
        [Basis("EV-ORD-308"), Basis("EV-ORD-201"), Basis("共通仕様 7 節（ERR-NOTFOUND・ERR-BIZ）"), Basis("画面遷移 F-4"), Basis("DEC-ORD-28"), Basis("DEC-ORD-100"), Basis("DEC-ORD-101"), Basis("DEC-ORD-102"), Basis("規約：画面共通（同時に当たるメッセージをすべて出す）")]
        public async Task 保存_出荷済のエラーで受注詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない()
        {
            routed = 0; hookId = 0;
            Ctx c = NewCtx();
            int o, o2;
            NewMsgCarryOrders(c, out o, out o2);
            await ListSearchAsync(c.K);
            await Expect(RowOf(o2)).ToBeVisibleAsync();
            await RowOf(o).Locator("td:first-child a").ClickAsync();
            await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString(), LongText);
            await ClickNoPostAsync("#btnEdit");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);
            await SetAsync("#ShipCity", "Osaka");
            TestData.SetShippedDate(o, DateTime.Today);   // アプリの外で出荷日だけが入った状態を模す（RowVersion は 1 のまま。DEC-ORD-100 の経路）
            // 状況を作れたことの確かめ（保存の前）
            TestData.OrderRow before = TestData.GetOrder(o);
            Assert.That(before.ShippedDate, Is.EqualTo(DateTime.Today));
            Assert.That(before.RowVersion, Is.EqualTo(1));
            // 保存の POST が 302（詳細へ）を返した後、詳細の GET の前に、受注を消す
            await HookSaveAsync(new Regex(@"OrdTfDetail\.aspx\?id=(\d+)", RegexOptions.IgnoreCase), id => id == o, id => TestData.DeleteOrder(o));
            await ClickAsync("#btnMain1");

            await ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound));
        }

        // ================================================================ 受注詳細（登録・編集）を DEC-ORD-106・109 に合わせる（OrdTfEditCatchup。EC-1〜EC-4・EC-6・EC-7）
        // 仕様：docs/spec/test3-testfirst-OrdTfEditCatchup-webforms-tests.md の 4.3・4.4。EC-5 は OrdTfDetailScreenTests。

        /// <summary>K の受注 41 件（3 ページ）の最後のページ（3 ページ目の i = 1 の 1 行）を開く</summary>
        private async Task OpenLastPageAsync(string k, List<int> ids)
        {
            await ListSearchAsync(k);
            await ClickAsync("#btnPageLast");
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 41 件");
            await ExpectListAsync(new List<int> { ids[0] });
        }

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、一覧へ戻った後の確かめ（EC-1〜EC-4・EC-6 共通。OrdTfDetailScreenTests の同名のメソッドの写し）。
        /// notFoundRow：true なら共通メッセージ領域が MsgNotFound の 1 行だけ、false なら空。
        /// check＝前へ：画面が保持するページ番号（ViewState）を「前へ」で見る。復帰：Session に保持したページを、受注を足して詳細から復帰して見る。
        /// afterDisplay：戻った一覧の確かめの直後（「復帰」で受注を足す前）に行う追加の確かめ
        /// </summary>
        private async Task ExpectLastPageReturnAsync(string k, List<int> ids, string check, bool notFoundRow, Action afterDisplay = null)
        {
            await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
            await Expect(Loc("#orderId")).ToHaveCountAsync(0);
            if (notFoundRow) await ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound));
            else await ExpectNoRowsAsync(Loc("#messageArea"));
            await Expect(Loc("#CustomerID")).ToHaveValueAsync(k);
            await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(Loc("#totalCount")).ToHaveTextAsync("全 40 件");
            await ExpectListAsync(Range(ids, 21, 2));
            await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
            if (afterDisplay != null) afterDisplay();

            if (check == "前へ")
            {
                await ClickAsync("#btnPagePrev");
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
                await Expect(Loc("#totalCount")).ToHaveTextAsync("全 40 件");
                await ExpectListAsync(Range(ids, 41, 22));
                await ExpectNoRowsAsync(Loc("#messageArea"));
            }
            else
            {
                // 手順 R：受注を 20 件足して（一覧の先頭に来る。総件数 60・3 ページ）、画面は 2 ページ目のまま詳細へ（Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                ILocator link = ListCell(0, 0).Locator("a");
                await Expect(link).ToBeVisibleAsync();
                await PostbackAsync(() => link.ClickAsync());
                await Expect(Loc("#orderId")).ToHaveTextAsync(ids[20].ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
                await Expect(Loc("#btnBack")).ToBeEnabledAsync();
                await page.ClickAsync("#btnBack");
                await Expect(Loc("#orderList")).ToBeVisibleAsync(Long);
                await Expect(Loc("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(Loc("#totalCount")).ToHaveTextAsync("全 60 件");
                await ExpectListAsync(Range(ids, 41, 22));
                await Expect(Loc("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(Loc("#messageArea"));
            }
        }

        [Test, Basis("EV-ORD-309"), Basis("画面遷移 F-3"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task キャンセル_登録で保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(k, ids);
            await ClickAsync("#btnNew");
            await Expect(Loc("#orderId")).ToHaveTextAsync("（登録時に採番）");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#btnCancel");   // 変更なし：確認を答えずに一覧へ（確認が出ると編集の画面に留まる）

            await ExpectLastPageReturnAsync(k, ids, check, false);
        }

        [Test, Basis("EV-ORD-302"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 顧客選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            string k2 = data.NewCustomer('L');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(k, ids);
            await ClickAsync("#btnNew");
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync();
            await Expect(Loc("#CustomerID option[value='" + k2 + "']")).ToHaveCountAsync(1);
            TestData.DeleteOrder(ids[0]);
            TestData.DeleteCustomer(k2);

            await SelectAsync("#CustomerID", k2);   // 顧客情報の取得が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(k, ids, check, true);
        }

        [Test, Basis("EV-ORD-306"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-40"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 商品選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            int p = data.NewProduct(mark: 'A', unitPrice: 12.50m);
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(k, ids);
            await ClickAsync("#btnNew");
            await Expect(Row(0).Locator(".line-product option[value='" + p + "']")).ToHaveCountAsync(1);
            TestData.DeleteOrder(ids[0]);
            data.DeleteProduct(p);

            await LineSelectAsync(0, p);   // 商品情報の取得が ERR-NOTFOUND

            await ExpectLastPageReturnAsync(k, ids, check, true);
        }

        [Test, Basis("EV-ORD-308"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 保存_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            Ctx c = NewCtx();
            List<int> ids = data.NewOrdersSequence(c.K, 41, Start2198, employeeId: c.E);
            data.NewDetail(ids[0], c.P1, 10.00m, 1, 0f);
            await OpenLastPageAsync(c.K, ids);
            await Expect(ListCell(0, 0).Locator("a")).ToBeVisibleAsync();
            await PostbackAsync(() => ListCell(0, 0).Locator("a").ClickAsync());
            await Expect(Loc("#orderId")).ToHaveTextAsync(ids[0].ToString());
            await ClickNoPostAsync("#btnEdit");   // 押すと編集の画面へ遷移する（ポストバックの有無は見ず、遷移先を待つ）
            await Expect(Loc("#CustomerID")).ToBeVisibleAsync(Long);   // 編集の画面
            await SetAsync("#Freight", "7");
            TestData.DeleteOrder(ids[0]);

            await ClickAsync("#btnMain1");   // 保存が ERR-NOTFOUND

            // 保存が受注を作らなかった（EV-ORD-308 手順 4-2：更新 0 件はロールバックして ERR-NOTFOUND。編集モードは挿入しない）
            await ExpectLastPageReturnAsync(c.K, ids, check, true, () => Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(40)));
        }

        [Test, Basis("EV-ORD-301"), Basis("ERR-NOTFOUND"), Basis("DEC-ORD-106"), Basis("DEC-ORD-28"), Basis("DEC-ORD-06"), Basis("DEC-CMN-08"), Basis("DEC-CMN-17")]
        [TestCase("前へ")]
        [TestCase("復帰")]
        public async Task 編集_読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る(string check)
        {
            string k = data.NewCustomer('K');
            List<int> ids = data.NewOrdersSequence(k, 41, Start2198);
            await OpenLastPageAsync(k, ids);
            TestData.DeleteOrder(ids[0]);

            await OpenEditAsync(ids[0]);   // 編集の読み込みが ERR-NOTFOUND（保持した一覧状態は 3 ページ目）

            await ExpectLastPageReturnAsync(k, ids, check, true);
        }

        [Test, Basis("EV-ORD-303"), Basis("VAL-NUMERIC"), Basis("DEC-ORD-109"), Basis("DEC-CMN-05")]
        [TestCase("登録")]
        [TestCase("編集")]
        public async Task 送料_空にして確定したら違反にせず0として合計を出し直す(string mode)
        {
            Ctx c = NewCtx();
            if (mode == "登録")
            {
                await OpenNewWithLineAsync(c);   // 小計 20.00
                await SetAsync("#Freight", "5.5");
                await Expect(Loc("#total")).ToHaveTextAsync("25.50");
            }
            else
            {
                int o = NewEditOrder(c);   // 送料 5.00
                data.NewDetail(o, c.P1, 10.00m, 2, 0f);
                await OpenEditAsync(o);
                await Expect(Loc("#orderId")).ToHaveTextAsync(o.ToString());
                await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
                await Expect(Loc("#total")).ToHaveTextAsync("25.00");
            }

            await SetAsync("#Freight", "");

            await Expect(Loc("#FreightError")).ToHaveTextAsync(Empty);
            await Expect(Loc("#total")).ToHaveTextAsync("20.00");
            await Expect(Loc("#subtotal")).ToHaveTextAsync("20.00");
            await Expect(Loc("#messageArea")).ToHaveTextAsync(Empty);
        }
    }
}
