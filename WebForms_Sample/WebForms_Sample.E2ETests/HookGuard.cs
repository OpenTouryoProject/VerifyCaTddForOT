//**********************************************************************************
//* サンプル アプリ・テスト
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：HookGuard
//* クラス日本語名  ：仕掛け（route）の中の例外の控え（E2E の補助）
//*
//* 作成日時        ：2026/12/08
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/08  実装役            新規作成（OrdTfCleanup。編集・出荷のクラスの仕掛けの部品をまとめた）
//**********************************************************************************

using System;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 仕掛け（page.RouteAsync のコールバック）の中で起きた、ページが閉じた以外の例外を控え、route を終わらせる。
    /// 仕掛けは Playwright のコールバックのスレッドで動くので、そこで投げてもテストの流れに届かない。
    /// 控えた例外は、各テストのクラスの TearDown で（ブラウザを閉じ・後片付けをした後に）失敗にする
    /// （docs/spec/test3-testfirst-OrdTfCleanup-webforms-tests.md の 3 章）。
    /// </summary>
    internal sealed class HookGuard
    {
        /// <summary>仕掛けの中で起きた、ページが閉じた以外の例外（最後のもの）</summary>
        private volatile Exception error;

        /// <summary>控えた例外（無ければ null）</summary>
        public Exception Error { get { return error; } }

        /// <summary>控えを消す（SetUp で呼ぶ）</summary>
        public void Reset() { error = null; }

        /// <summary>
        /// 仕掛けの catch (Exception ex) から呼ぶ。例外を控え、route を終わらせる
        /// （終わらせないと、待つ操作が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする
        /// </summary>
        public async Task RecordAsync(Exception ex, IRoute route, IAPIResponse r)
        {
            error = ex;
            await FinishRouteAsync(route, r);
        }

        /// <summary>route を終わらせる（応答があれば返し、無ければ続ける）。ページが閉じた例外は無視する</summary>
        public static async Task FinishRouteAsync(IRoute route, IAPIResponse r)
        {
            try
            {
                if (r != null) await route.FulfillAsync(new RouteFulfillOptions { Response = r });
                else await route.ContinueAsync();
            }
            catch (PlaywrightException) { /* すでに終わった・ページが閉じた */ }
        }
    }
}
