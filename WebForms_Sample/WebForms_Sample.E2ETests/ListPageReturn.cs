//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：ListPageReturn
//* クラス日本語名  ：一覧のページの戻りの補助（E2E の補助）
//*
//* 作成日時        ：2026/12/19
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/19  実装役            新規作成（OrdTfPageReturn のケース 3 の A。5 クラスの private な写しを共通にした。
//*                                仕様：docs/spec/test3-testfirst-OrdTfPageReturn-webforms-tests.md の A.2）
//*  2026/12/20  実装役            保持したページが残る形の補助を足した（OrdTfShipNotFoundKept。OpenKeptSecondPageAsync・OpenDetailFromKeptPageAsync・ExpectKeptPageReturnAsync。既存は変えない）
//**********************************************************************************

using System;
using System.Collections.Generic;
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
    /// 一覧（/Aspx/OrdTf/OrdTf.aspx）のページの戻りの補助。OrdTfScreenTests・OrdTfReportScreenTests・OrdTfDetailScreenTests・
    /// OrdTfEditScreenTests・OrdTfShipScreenTests の private な写しを共通にしたもの（写しの確かめの和）。
    /// 一覧・詳細の確かめはすべて親（page）の要素を読む（出荷ダイアログの子画面 dlg にも #messageArea・#btnMain1・#btnMain2 がある。
    /// 子画面を渡さない）。RouteDeleteAfterFirstPostAsync だけ子画面（dlg）を受ける。
    /// ポストバックを起こす操作は PostbackAsync（印 → POST の応答 → 印が消える）で押す。#btnBack は GET のリンクなので通さない。
    /// </summary>
    internal static class ListPageReturn
    {
        /// <summary>画面の移動が済んだ後の確かめ（初回のコンパイルを待つため、待ちは長い）</summary>
        private static readonly LocatorAssertionsToBeVisibleOptions Long = new LocatorAssertionsToBeVisibleOptions { Timeout = 60000 };

        private static readonly Regex DetailUrl = new Regex(@"/Aspx/OrdTf/OrdTfDetail\.aspx\?", RegexOptions.IgnoreCase);

        /// <summary>i 番目（1 から）の受注 = ids[i - 1]。新しい順（i の降順）で topI から bottomI まで</summary>
        public static List<int> Range(List<int> ids, int topI, int bottomI)
        {
            List<int> r = new List<int>();
            for (int i = topI; i >= bottomI; i--) r.Add(ids[i - 1]);
            return r;
        }

        /// <summary>一覧の行が ids のとおり（件数と、各行の 1 列目の受注 ID）</summary>
        public static async Task ExpectListAsync(IPage page, IList<int> ids)
        {
            ILocator rows = page.Locator("#orderList tbody tr");
            await Expect(rows).ToHaveCountAsync(ids.Count);
            for (int i = 0; i < ids.Count; i++)
                await Expect(rows.Nth(i).Locator("td").Nth(0)).ToHaveTextAsync(ids[i].ToString());
        }

        /// <summary>
        /// ポストバックを起こす操作。押す前に今の文書に印（window.__pbOld）を付け、POST の応答を待ち、印が消える（新しい文書に替わる）のを待つ。
        /// 応答が届いた時点では前のページが読み込み済みのまま残ることがあり、待たないと「〜のまま」の期待が古い画面で先に通る。
        /// Redirect する操作も、遷移先の文書に替わった時点で印が消える
        /// </summary>
        private static async Task PostbackAsync(IPage page, Func<Task> action)
        {
            await page.EvaluateAsync("() => { window.__pbOld = true; }");
            await page.RunAndWaitForResponseAsync(action, r => r.Request.Method == "POST",
                new PageRunAndWaitForResponseOptions { Timeout = 60000 });
            await page.WaitForFunctionAsync("() => !window.__pbOld", null, new PageWaitForFunctionOptions { Timeout = 60000 });
        }

        /// <summary>ポストバックするボタンを押す</summary>
        private static async Task ClickAsync(IPage page, string selector)
        {
            await Expect(page.Locator(selector)).ToBeEnabledAsync();
            await PostbackAsync(page, () => page.ClickAsync(selector));
        }

        /// <summary>
        /// 一覧の受注 ID のリンクを押して、詳細が出るのを待つ（見えない送信元のポストバックの後の Redirect。
        /// アドレスが詳細になり、詳細の受注 ID がそのリンクの受注 ID になるのを待つ）
        /// </summary>
        private static async Task ClickOrderIdLinkAsync(IPage page, int orderId)
        {
            ILocator row = page.Locator("#orderList tbody tr").Filter(new LocatorFilterOptions { Has = page.Locator("td:first-child a:text-is('" + orderId + "')") });
            ILocator link = row.Locator("td:first-child a");
            await Expect(link).ToBeVisibleAsync();
            await PostbackAsync(page, () => link.ClickAsync());
            await Expect(page).ToHaveURLAsync(DetailUrl, new PageAssertionsToHaveURLOptions { Timeout = 60000 });
            await Expect(page.Locator("#orderId")).ToHaveTextAsync(orderId.ToString(), new LocatorAssertionsToHaveTextOptions { Timeout = 60000 });
        }

        /// <summary>K の受注 41 件（3 ページ）の最後のページ（3 ページ目の i = 1 の 1 行）を開く</summary>
        public static async Task OpenLastPageAsync(IPage page, string k, List<int> ids)
        {
            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx");
            await Expect(page.Locator("#CustomerID")).ToBeVisibleAsync();
            await page.SelectOptionAsync("#CustomerID", k);   // 一覧の顧客はポストバックしない
            await ClickAsync(page, "#btnMain1");
            await ClickAsync(page, "#btnPageLast");
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 41 件");
            await ExpectListAsync(page, new List<int> { ids[0] });
        }

        /// <summary>最後のページの先頭行（i = 1）の詳細を開く（#btnShip が活性になるまで）</summary>
        public static async Task OpenDetailFromLastPageAsync(IPage page, List<int> ids)
        {
            await ClickOrderIdLinkAsync(page, ids[0]);
            await Expect(page.Locator("#btnShip")).ToBeEnabledAsync();
        }

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、一覧へ戻った後の確かめ（afterDisplay なしの版。afterDisplay は何も実行しない）。
        /// </summary>
        public static Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, params MsgRow[] rows)
        {
            return ExpectLastPageReturnAsync(page, data, k, ids, check, (Action)null, rows);
        }

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、一覧へ戻った後の確かめ（Detail・Edit・Ship の写しの和。すべて親 page の要素）。
        /// rows：共通メッセージ領域の行（無ければ領域が空であること）。
        /// check＝前へ：画面が保持するページ番号（ViewState）を「前へ」で見る。復帰：Session に保持したページを、受注を足して詳細から復帰して見る。
        /// afterDisplay：戻った一覧の確かめの直後（「前へ」「復帰」の前）に行う追加の確かめ（無ければ null）。
        /// 子画面が閉じた確かめは、呼び出し側が行う。「復帰」で足す受注は data に作らせる（後片付けは data が登録している）
        /// </summary>
        public static async Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check,
            Action afterDisplay, params MsgRow[] rows)
        {
            if (check != "前へ" && check != "復帰") Assert.Fail("check は 前へ・復帰 のどちらか：" + check);
            await Expect(page.Locator("#orderList")).ToBeVisibleAsync(Long);
            await Expect(page.Locator("#orderId")).ToHaveCountAsync(0);
            if (rows.Length == 0) await ExpectNoRowsAsync(page.Locator("#messageArea"));
            else await ExpectRowsAsync(page.Locator("#messageArea"), rows);
            await Expect(page.Locator("#CustomerID")).ToHaveValueAsync(k);
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 40 件");
            await ExpectListAsync(page, Range(ids, 21, 2));
            await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
            if (afterDisplay != null) afterDisplay();

            if (check == "前へ")
            {
                await ClickAsync(page, "#btnPagePrev");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 40 件");
                await ExpectListAsync(page, Range(ids, 41, 22));
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
            else
            {
                // 手順 R：受注を 20 件足して（一覧の先頭に来る。総件数 60・3 ページ）、画面は 2 ページ目のまま詳細へ（Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                await ClickOrderIdLinkAsync(page, ids[20]);
                // 「一覧へ戻る」は GET のリンク（POST が出ない）。PostbackAsync を通さず、押して一覧が出るのを待つ
                await Expect(page.Locator("#btnBack")).ToBeEnabledAsync();
                await page.ClickAsync("#btnBack");
                await Expect(page.Locator("#orderList")).ToBeVisibleAsync(Long);   // 詳細から一覧へ戻る遷移を待つ（詳細に #orderList は無い）
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 60 件");
                await ExpectListAsync(page, Range(ids, 41, 22));
                await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
        }

        /// <summary>K の受注 25 件（2 ページ）の 2 ページ目（i = 5〜1 の 5 行）を開く（OrdTfShipNotFoundKept）</summary>
        public static async Task OpenKeptSecondPageAsync(IPage page, string k, List<int> ids)
        {
            await page.GotoAsync("/Aspx/OrdTf/OrdTf.aspx");
            await Expect(page.Locator("#CustomerID")).ToBeVisibleAsync();
            await page.SelectOptionAsync("#CustomerID", k);   // 一覧の顧客はポストバックしない
            await ClickAsync(page, "#btnMain1");
            await ClickAsync(page, "#btnPageNext");
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 25 件");
            await ExpectListAsync(page, Range(ids, 5, 1));
        }

        /// <summary>2 ページ目の先頭行（i = 5）の詳細を開く（#btnShip が活性になるまで。OpenDetailFromLastPageAsync の 2 ページ目版）</summary>
        public static async Task OpenDetailFromKeptPageAsync(IPage page, List<int> ids)
        {
            await ClickOrderIdLinkAsync(page, ids[4]);
            await Expect(page.Locator("#btnShip")).ToBeEnabledAsync();
        }

        /// <summary>
        /// 25 件の 2 ページ目の先頭（i = 5）が消えて、出荷ダイアログ（子画面）の確定・取消の ERR-NOTFOUND で一覧へ戻った後の確かめ
        /// （保持したページ 2 が残る形。OrdTfShipNotFoundKept。H-2〜H-18）。すべて親（page）の要素を読む（子画面 dlg にも #messageArea がある。子画面を渡さない）。
        /// 子画面が閉じた確かめ（H-1）は呼び出し側が行う。rows：共通メッセージ領域の行（無ければ領域が空であること）。
        /// afterDisplay：戻った一覧の確かめ（H-9）の直後に行う追加の確かめ（無ければ null）。
        /// check＝前へ：画面が保持するページ番号（ViewState）を「前へ」で見る。復帰：Session に保持したページを、受注を 20 件足して（総件数 44・3 ページ）詳細から復帰して見る
        /// </summary>
        public static async Task ExpectKeptPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check,
            Action afterDisplay, params MsgRow[] rows)
        {
            if (check != "前へ" && check != "復帰") Assert.Fail("check は 前へ・復帰 のどちらか：" + check);
            await Expect(page.Locator("#orderList")).ToBeVisibleAsync(Long);
            await Expect(page.Locator("#orderId")).ToHaveCountAsync(0);
            if (rows.Length == 0) await ExpectNoRowsAsync(page.Locator("#messageArea"));
            else await ExpectRowsAsync(page.Locator("#messageArea"), rows);
            await Expect(page.Locator("#CustomerID")).ToHaveValueAsync(k);
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 2 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 24 件");
            await ExpectListAsync(page, Range(ids, 4, 1));
            await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
            if (afterDisplay != null) afterDisplay();

            if (check == "前へ")
            {
                await ClickAsync(page, "#btnPagePrev");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("1 / 2 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 24 件");
                await ExpectListAsync(page, Range(ids, 25, 6));
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
            else
            {
                // 受注を 20 件足して（一覧の先頭に来る。総件数 44・3 ページ）、画面は 2 ページ目のまま詳細へ（Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                await ClickOrderIdLinkAsync(page, ids[3]);
                // 「一覧へ戻る」は GET のリンク（POST が出ない）。PostbackAsync を通さず、押して一覧が出るのを待つ
                await Expect(page.Locator("#btnBack")).ToBeEnabledAsync();
                await page.ClickAsync("#btnBack");
                await Expect(page.Locator("#orderList")).ToBeVisibleAsync(Long);   // 詳細から一覧へ戻る遷移を待つ（詳細に #orderList は無い）
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
                await ExpectListAsync(page, Range(ids, 25, 6));
                await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
        }

        /// <summary>
        /// 子画面（dlg）の postNo 番目の POST だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す。
        /// route の中の例外は hook（呼び出し元のクラスの HookGuard）に控える（TearDown で失敗にする）。1 つの dlg に 1 回だけ呼ぶ
        /// </summary>
        public static async Task RouteDeleteAfterFirstPostAsync(IPage dlg, HookGuard hook, int orderId, int postNo)
        {
            int routed = 0;
            await dlg.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "POST" && Interlocked.Increment(ref routed) == postNo)
                    {
                        r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });
                        TestData.DeleteOrder(orderId);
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
                    await hook.RecordAsync(ex, route, r);
                }
            });
        }
    }
}
