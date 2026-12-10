//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：LoginWait
//* クラス日本語名  ：ログインの押下の後の待ち（E2E の補助）
//*
//* 作成日時        ：2026/12/10
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/10  実装役            新規作成
//**********************************************************************************

using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 各テストのクラスの [SetUp] のログインの、押下の後の待ちの部品
    /// （docs/spec/test3-testfirst-OrdTfTidy3-webforms-tests.md の 1 章 SU-1。docs/plan/test3-testfirst-OrdTfTidy3-webforms.md の 2 章）。
    /// </summary>
    internal static class LoginWait
    {
        /// <summary>押下から menu.aspx に移るまでの待ちの上限（ミリ秒）。押下の待ちと URL の待ちを合わせてこの値</summary>
        public const int NavigationTimeoutMs = 60000;

        /// <summary>
        /// ログインのボタンを押し、menu.aspx に移ったことまで確かめる。
        /// 押下は、押した後に始まった画面の移り（ポストバック → ログイン → リダイレクト）の終わりまで待つので、
        /// 操作の待ち（既定 5 秒）でなく、ナビゲーションの待ち（60 秒）を押下に渡す。URL の待ちには残りの時間だけを渡す（合わせて 60 秒を上限にする）。
        /// </summary>
        public static async Task ClickAndWaitForMenuAsync(IPage page, string buttonSelector)
        {
            Stopwatch sw = Stopwatch.StartNew();
            await page.ClickAsync(buttonSelector, new PageClickOptions { Timeout = NavigationTimeoutMs });
            // 認証後は defaultUrl（Aspx/Start/menu.aspx）へ移る。大文字小文字は区別しない
            float rest = Math.Max(1, NavigationTimeoutMs - sw.ElapsedMilliseconds);
            await page.WaitForURLAsync(new Regex(@"/Aspx/start/menu\.aspx", RegexOptions.IgnoreCase), new PageWaitForURLOptions { Timeout = rest });
        }
    }
}
