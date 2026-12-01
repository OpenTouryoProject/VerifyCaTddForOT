//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：SubmitGuard
//* クラス日本語名  ：二重送信の防止・処理中ダイアログの確かめ（E2E の補助）
//*
//* 作成日時        ：2026/12/01
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/01  実装役            新規作成
//**********************************************************************************

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 送信中の 2 回目の送信を止めることと、止めないときに送信の処理が呼ばれることの確かめの部品
    /// （docs/spec/test3-testfirst-OrdTfMessagesCase13-webforms-tests.md の 1.3）。
    /// </summary>
    internal static class SubmitGuard
    {
        /// <summary>送信の応答を遅らせる時間。処理中ダイアログが出るまで（2000 ms。OpenTouryo の common.js の Fx_SetProgressDialog。配布物）より十分に長い</summary>
        public const int HoldMs = 3500;

        /// <summary>処理中ダイアログの 2000 ms に余裕を足した待ち</summary>
        public const int WaitPastProgressDelayMs = 3000;

        /// <summary>1 回目の POST が route に出る（件数 1）のを最大 3 秒待つ（固定の待ちではない）。出なければ失敗</summary>
        private static async Task WaitFirstPostAsync(PostCounter posts)
        {
            DateTime deadline = DateTime.Now.AddSeconds(3);
            while (posts.Count < 1 && DateTime.Now < deadline) await Task.Delay(50);
            Assert.That(posts.Count, Is.EqualTo(1), "1 回目の送信の POST が出ていない");
        }

        /// <summary>
        /// 送信中に同じボタンをもう一度押す。画面の中央へスクロールして位置を取り、1 回目は NoWaitAfter で押し、
        /// 1 回目の POST が出てから、取っておいた位置をマウスで押す（ClickAsync は進行中の画面の移動の完了を待つため）
        /// </summary>
        public static async Task ClickTwiceWhileSendingAsync(IPage page, string selector, PostCounter posts)
        {
            await Expect(page.Locator(selector)).ToBeEnabledAsync();
            await page.Locator(selector).EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
            LocatorBoundingBoxResult box = await page.Locator(selector).BoundingBoxAsync();
            await page.ClickAsync(selector, new PageClickOptions { NoWaitAfter = true });
            await WaitFirstPostAsync(posts);
            await page.Mouse.ClickAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
        }

        /// <summary>送信中に入力欄でもう一度キー（Enter）を押す。2 回目は Keyboard.PressAsync（画面の移動を待たない）</summary>
        public static async Task PressTwiceWhileSendingAsync(IPage page, string selector, string key, PostCounter posts)
        {
            await Expect(page.Locator(selector)).ToBeVisibleAsync();
            await page.PressAsync(selector, key, new PagePressOptions { NoWaitAfter = true });
            await WaitFirstPostAsync(posts);
            await page.Keyboard.PressAsync(key);
        }

        /// <summary>
        /// 送信を止めたとき：処理中ダイアログの 2000 ms を過ぎるまで固定で 1 回だけ待ち（「無い」は待ちの終わりを持たない）、
        /// ダイアログとマスクが無いこと
        /// </summary>
        public static async Task ExpectNoProgressDialogAsync(IPage page)
        {
            await page.WaitForTimeoutAsync(WaitPastProgressDelayMs);
            await Expect(page.Locator("#AjaxProgressDialog")).ToHaveCountAsync(0);
            await Expect(page.Locator(".dialog-mask")).ToHaveCountAsync(0);
        }

        /// <summary>route を通った POST の件数を数える口</summary>
        internal sealed class PostCounter
        {
            private int count;
            public int Count { get { return Volatile.Read(ref count); } }
            internal void Increment() { Interlocked.Increment(ref count); }
        }

        /// <summary>POST の要求だけを ms ミリ秒待ってから通す（GET はすぐ通す）</summary>
        public static Task HoldPostsAsync(IPage page, int ms)
        {
            return HoldAndCountPostsAsync(page, ms);
        }

        /// <summary>
        /// HoldPostsAsync と同じに待たせ、route に入った POST の件数を数える。
        /// 2 回目が送られたかは、画面の移動が終わらないので page.Request の発火ではなく route の通過で数える
        /// </summary>
        public static async Task<PostCounter> HoldAndCountPostsAsync(IPage page, int ms)
        {
            PostCounter counter = new PostCounter();
            await page.RouteAsync("**/*", async route =>
            {
                try
                {
                    if (route.Request.Method == "POST")
                    {
                        counter.Increment();
                        await Task.Delay(ms);
                    }
                    await route.ContinueAsync();
                }
                catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }
            });
            return counter;
        }

        /// <summary>
        /// 処理中ダイアログが body に足されるのを見張る（操作の前に呼ぶ）。
        /// POST を止めている間は画面の移動が済んでいないので、Playwright のロケータは移動の完了まで待ってしまい、止めている間にダイアログを確かめられない。
        /// そこで画面の中の MutationObserver が、足されたときに .NET の関数を呼ぶ（ExposeFunction は画面の移動の間も呼べる）
        /// </summary>
        public static async Task<Task<bool>> WatchProgressDialogAsync(IPage page)
        {
            TaskCompletionSource<bool> seen = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            await page.ExposeFunctionAsync("__progressDialogSeen", () => { seen.TrySetResult(true); });
            await page.EvaluateAsync(@"() => {
                var o = new MutationObserver(function () {
                    if (document.getElementById('AjaxProgressDialog')) { o.disconnect(); window.__progressDialogSeen(); }
                });
                o.observe(document.body, { childList: true });
            }");
            return seen.Task;
        }

        /// <summary>見張っていた処理中ダイアログが、待ちの上限 4000 ms の内に足されたこと</summary>
        public static async Task ExpectProgressDialogAsync(Task<bool> watch)
        {
            Task done = await Task.WhenAny(watch, Task.Delay(4000));
            Assert.That(done, Is.SameAs(watch), "処理中ダイアログが出ていない（送信の処理が呼ばれていない）");
        }
    }
}
