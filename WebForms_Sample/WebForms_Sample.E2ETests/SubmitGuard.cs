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
