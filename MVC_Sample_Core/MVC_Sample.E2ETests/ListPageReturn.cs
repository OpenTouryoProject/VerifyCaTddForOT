//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：ListPageReturn
//* クラス日本語名  ：一覧のページの戻りの補助（E2E の補助）
//*
//* 作成日時        ：2026/12/20
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/20  実装役            新規作成（OrdTfPageReturn の A。5 クラスの private な写しを共通にした。
//*                                仕様：docs/spec/test3-testfirst-OrdTfPageReturn-mvc-core-tests.md の A.2）
//*  2026/12/21  実装役            ExpectKeptPageReturnWithMessagesAsync を足した（OrdTfShipReloadKept。2 行のメッセージを取る。既存は変えない）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;
using static MVC_Sample.E2ETests.MessageRows;

namespace MVC_Sample.E2ETests
{
    /// <summary>
    /// 一覧（/OrdTf）のページの戻りの補助。OrdTfScreenTests・OrdTfReportScreenTests・OrdTfDetailScreenTests・
    /// OrdTfEditScreenTests・OrdTfShipScreenTests の private な写しを共通にしたもの（写しの確かめの和。
    /// ある呼び出し元だけが確かめていたことは、引数で選べる）。操作の前に Expect で待つ（要素が無いときに Expect で落ちる）。
    /// </summary>
    internal static class ListPageReturn
    {
        /// <summary>対象のデータが無いときの業務エラーの文言（OrdTf*ScreenTests の同名の private const と同じ文言。ExpectKeptPageReturnAsync が確かめに使う）</summary>
        private const string MsgNotFound = "対象のデータは存在しません。";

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

        private static async Task ClickAsync(IPage page, string selector)
        {
            await Expect(page.Locator(selector)).ToBeEnabledAsync();
            await page.ClickAsync(selector);
        }

        /// <summary>一覧（/OrdTf）を開いて顧客 k で検索する</summary>
        private static async Task ListSearchAsync(IPage page, string k)
        {
            await page.GotoAsync("/OrdTf");
            await Expect(page.Locator("#CustomerID")).ToBeVisibleAsync();
            await page.SelectOptionAsync("#CustomerID", k);
            await ClickAsync(page, "#btnMain1");
        }

        /// <summary>一覧の先頭行の受注 ID のリンクが見えるのを待って押す</summary>
        private static async Task ClickFirstRowLinkAsync(IPage page)
        {
            ILocator link = page.Locator("#orderList tbody tr").Nth(0).Locator("td").Nth(0).Locator("a");
            await Expect(link).ToBeVisibleAsync();
            await link.ClickAsync();
        }

        /// <summary>K の受注 41 件（3 ページ）の最後のページ（3 ページ目の i = 1 の 1 行）を開く</summary>
        public static async Task OpenLastPageAsync(IPage page, string k, List<int> ids)
        {
            await ListSearchAsync(page, k);
            await ClickAsync(page, "#btnPageLast");
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("3 / 3 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 41 件");
            await ExpectListAsync(page, new List<int> { ids[0] });
        }

        /// <summary>最後のページの先頭行（i = 1）の詳細を開く（#btnShip が活性になるまで）</summary>
        public static async Task OpenDetailFromLastPageAsync(IPage page, List<int> ids)
        {
            await ClickFirstRowLinkAsync(page);
            await Expect(page.Locator("#orderId")).ToHaveTextAsync(ids[0].ToString());
            await Expect(page.Locator("#btnShip")).ToBeEnabledAsync();
        }

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、一覧へ戻った後の確かめ（afterDisplay なしの版。afterDisplay は何も実行しない）。
        /// </summary>
        public static Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check,
            bool dialogClosed, params MsgRow[] rows)
        {
            return ExpectLastPageReturnAsync(page, data, k, ids, check, dialogClosed, (Action)null, rows);
        }

        /// <summary>
        /// 41 件の最終ページ（1 件）の受注が消えて、一覧へ戻った後の確かめ（Detail・Edit・Ship の写しの和）。
        /// dialogClosed：true なら #shipDialog が閉じていること（出荷ダイアログから戻った呼び出し元。必須）。
        /// rows：共通メッセージ領域の行（無ければ領域が空であること）。
        /// check＝前へ：画面が保持するページ番号（hidden）を「前へ」で見る。復帰：Session に保持したページを、受注を足して詳細から復帰して見る。
        /// afterDisplay：戻った一覧の確かめの直後（「前へ」「復帰」の前）に行う追加の確かめ（無ければ null）。
        /// 「復帰」で足す受注は data に作らせる（後片付けは data が登録している）
        /// </summary>
        public static async Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check,
            bool dialogClosed, Action afterDisplay, params MsgRow[] rows)
        {
            if (check != "前へ" && check != "復帰") Assert.Fail("check は 前へ・復帰 のどちらか：" + check);
            if (dialogClosed) await Expect(page.Locator("#shipDialog")).ToBeHiddenAsync();
            await Expect(page.Locator("#orderList")).ToBeVisibleAsync();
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
                // 手順 R：受注を 20 件足して（一覧の先頭に来る。総件数 60・3 ページ）、画面は 2 ページ目のまま詳細へ（GET。Session は書き換わらない）→ 復帰
                for (int j = 1; j <= 20; j++) data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j));
                await ClickFirstRowLinkAsync(page);
                await Expect(page.Locator("#orderId")).ToHaveTextAsync(ids[20].ToString());
                await ClickAsync(page, "#btnBack");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 60 件");
                await ExpectListAsync(page, Range(ids, 41, 22));
                await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
        }

        /// <summary>K の受注 45 件（3 ページ）の 2 ページ目（i = 25〜6 の 20 行）を開く</summary>
        public static async Task OpenSecondPageAsync(IPage page, string k, List<int> ids)
        {
            await ListSearchAsync(page, k);
            await ClickAsync(page, "#btnPageNext");
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 45 件");
            await ExpectListAsync(page, Range(ids, 25, 6));
        }

        /// <summary>
        /// 45 件の 2 ページ目の先頭（i = 25）が消えて、詳細の「編集」から一覧へ戻った後の確かめ（保持したページ 2 が残る）。
        /// check＝前へ：画面が保持するページ番号（hidden）を「前へ」で見る。復帰：Session に保持したページを、先頭行から詳細へ行って戻って見る（受注は足さない）
        /// </summary>
        public static async Task ExpectKeptPageReturnAsync(IPage page, string k, List<int> ids, string check)
        {
            if (check != "前へ" && check != "復帰") Assert.Fail("check は 前へ・復帰 のどちらか：" + check);
            await Expect(page.Locator("#orderList")).ToBeVisibleAsync();
            await Expect(page.Locator("#orderId")).ToHaveCountAsync(0);
            await ExpectRowsAsync(page.Locator("#messageArea"), ErrorRow(MsgNotFound));
            await Expect(page.Locator("#CustomerID")).ToHaveValueAsync(k);
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
            await ExpectListAsync(page, Range(ids, 24, 5));
            await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");

            if (check == "前へ")
            {
                await ClickAsync(page, "#btnPagePrev");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
                await ExpectListAsync(page, Range(ids, 45, 26));
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
            else
            {
                await ClickFirstRowLinkAsync(page);
                await Expect(page.Locator("#orderId")).ToHaveTextAsync(ids[23].ToString());
                await ClickAsync(page, "#btnBack");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
                await ExpectListAsync(page, Range(ids, 24, 5));
                await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
        }

        /// <summary>
        /// 45 件の 2 ページ目の先頭（i = 25）が消えて、出荷ダイアログの確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で一覧へ戻った後の確かめ
        /// （保持したページ 2 が残る。OrdTfShipReloadKept。H-2〜H-18）。ExpectKeptPageReturnAsync と同じ盤面・同じ値で、違いは
        /// 戻った直後の #messageArea の期待を rows で取ること（無ければ空・あればその行）と、afterDisplay（H-9 の直後）を取ること。
        /// ExpectKeptPageReturnAsync は変えない（呼び出し元に影響しない）ので、その写しとして足した。
        /// check＝前へ：画面が保持するページ番号（hidden）を「前へ」で見る。復帰：Session に保持したページを、先頭行から詳細へ行って戻って見る（受注は足さない）
        /// </summary>
        public static async Task ExpectKeptPageReturnWithMessagesAsync(IPage page, string k, List<int> ids, string check,
            Action afterDisplay, params MsgRow[] rows)
        {
            if (check != "前へ" && check != "復帰") Assert.Fail("check は 前へ・復帰 のどちらか：" + check);
            await Expect(page.Locator("#orderList")).ToBeVisibleAsync();
            await Expect(page.Locator("#orderId")).ToHaveCountAsync(0);
            if (rows.Length == 0) await ExpectNoRowsAsync(page.Locator("#messageArea"));
            else await ExpectRowsAsync(page.Locator("#messageArea"), rows);
            await Expect(page.Locator("#CustomerID")).ToHaveValueAsync(k);
            await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
            await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
            await ExpectListAsync(page, Range(ids, 24, 5));
            await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
            if (afterDisplay != null) afterDisplay();

            if (check == "前へ")
            {
                await ClickAsync(page, "#btnPagePrev");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("1 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
                await ExpectListAsync(page, Range(ids, 45, 26));
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
            else
            {
                await ClickFirstRowLinkAsync(page);
                await Expect(page.Locator("#orderId")).ToHaveTextAsync(ids[23].ToString());
                await ClickAsync(page, "#btnBack");
                await Expect(page.Locator("#pageInfo")).ToHaveTextAsync("2 / 3 ページ");
                await Expect(page.Locator("#totalCount")).ToHaveTextAsync("全 44 件");
                await ExpectListAsync(page, Range(ids, 24, 5));
                await Expect(page.Locator("#pageNo")).ToHaveValueAsync("2");
                await ExpectNoRowsAsync(page.Locator("#messageArea"));
            }
        }

        /// <summary>
        /// 確定・取消の POST の最初の 1 回だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す。
        /// onFired（必須）：受注を消した後・応答を返す前に呼ぶ（呼び出し元が「仕掛けが働いた印」を立てる。確かめは呼び出し元に残る）。
        /// route の中の例外は hook（呼び出し元のクラスの HookGuard）に控える（TearDown で失敗にする）。1 つの page に 1 回だけ呼ぶ
        /// </summary>
        public static async Task RouteDeleteAfterFirstPostAsync(IPage page, HookGuard hook, int orderId, Action onFired)
        {
            int routed = 0;
            await page.RouteAsync("**/*", async route =>
            {
                IAPIResponse r = null;
                try
                {
                    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)
                    {
                        r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });
                        TestData.DeleteOrder(orderId);
                        onFired();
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
