using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace MVC_Sample.E2ETests
{
    /// <summary>
    /// 送信を止めたときに処理中ダイアログ・マスクが残らないことと、止めないときに送信の処理が呼ばれることの確かめの部品
    /// （docs/spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md の 1 章）。
    /// </summary>
    internal static class SubmitGuard
    {
        /// <summary>処理中ダイアログが出るまでの時間 2000 ms（OpenTouryo の common.js の Fx_SetProgressDialog。配布物）に余裕 1000 ms を足した待ち</summary>
        public const int WaitPastProgressDelayMs = 3000;

        /// <summary>止めない送信の応答を遅らせる時間。ダイアログ（2000 ms）より十分に長い</summary>
        public const int HoldMs = 3500;

        /// <summary>
        /// 出るはずの時間を過ぎるまで固定で待ち（ダイアログが無いことは待ちの終わりを持たないので、待つことが確かめの本質）、
        /// 処理中ダイアログ（#AjaxProgressDialog）とマスク（.dialog-mask。操作を効かなくする原因）がどちらも無いこと
        /// </summary>
        public static async Task ExpectNoProgressDialogAsync(IPage page)
        {
            await page.WaitForTimeoutAsync(WaitPastProgressDelayMs);
            await Expect(page.Locator("#AjaxProgressDialog")).ToHaveCountAsync(0);
            await Expect(page.Locator(".dialog-mask")).ToHaveCountAsync(0);
        }

        /// <summary>POST の要求だけを ms ミリ秒待ってから通す（GET はすぐ通す）</summary>
        public static Task HoldPostsAsync(IPage page, int ms)
        {
            return page.RouteAsync("**/*", async route =>
            {
                try
                {
                    if (route.Request.Method == "POST") await Task.Delay(ms);
                    await route.ContinueAsync();
                }
                catch (PlaywrightException) { /* 待つ間にページが閉じた */ }
            });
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
