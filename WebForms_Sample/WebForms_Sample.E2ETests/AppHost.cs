using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace WebForms_Sample.E2ETests
{
    /// <summary>テストの間だけアプリ（IIS Express）を起動し、ブラウザを用意する（名前空間の全テストに 1 回）</summary>
    /// <remarks>Web は先に msbuild でビルドしておく（テストはビルドしない）。</remarks>
    [SetUpFixture]
    public class AppHost
    {
        /// <summary>IIS Express のポート（空きポートを起動のたびに取る。ケース1 の E2E の 8090 と衝突させない）</summary>
        private static int Port;

        public static string BaseUrl { get; private set; }
        public static IBrowser Browser { get; private set; }

        /// <summary>テストの出力（bin\Debug\net48）から Web のプロジェクトのフォルダ（Web.config のある所）へ</summary>
        public static string WebDir
        {
            get
            {
                return Path.GetFullPath(Path.Combine(
                    TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "WebForms_Sample"));
            }
        }

        /// <summary>アプリ（IIS Express）のプロセス ID。DB の接続の host_process_id と突き合わせるのに使う</summary>
        public static int AppProcessId { get { return app.Id; } }

        private static Process app;
        private static IPlaywright playwright;

        [OneTimeSetUp]
        public async Task StartAsync()
        {
            // 空きポートを取る（前の回の IIS Express が残っていても、別のポートで新しく起動するので古いビルドに当たらない）
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            BaseUrl = "http://localhost:" + Port;

            string iis = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IIS Express", "iisexpress.exe");
            ProcessStartInfo psi = new ProcessStartInfo(iis, "/path:\"" + WebDir + "\" /port:" + Port + " /clr:v4.0")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            // Web.config（app.config）が参照する変数を、テストを実行するシェルから明示で渡す
            string root = Environment.GetEnvironmentVariable("OT_RESOURCE_ROOT");
            if (root != null) psi.EnvironmentVariables["OT_RESOURCE_ROOT"] = root;
            app = Process.Start(psi);

            // ログインの要らない URL（/Aspx/start/login.aspx）が 200 を返すまで待つ
            using (HttpClient http = new HttpClient())
            {
                DateTime deadline = DateTime.Now.AddMinutes(3);
                while (true)
                {
                    if (app.HasExited) throw new InvalidOperationException("IIS Express が起動しなかった（exit " + app.ExitCode + "）");
                    try
                    {
                        HttpResponseMessage res = await http.GetAsync(BaseUrl + "/Aspx/start/login.aspx");
                        if (res.StatusCode == HttpStatusCode.OK) break;
                    }
                    catch (HttpRequestException) { }
                    catch (TaskCanceledException) { }
                    if (DateTime.Now > deadline) throw new TimeoutException("アプリが応答しない: " + BaseUrl);
                    await Task.Delay(500);   // 起動の待ち合わせだけ。テストの中では固定の時間を待たない
                }
            }

            playwright = await Playwright.CreateAsync();
            // Edge のチャネル（Windows に標準。Playwright の chromium の版に縛られない）
            Browser = await LaunchBrowserAsync();

            // 流しの始めの温め（docs/spec/test3-testfirst-OrdTfEditFollowup-webforms-tests.md の 2 章 WU-1。やり直しは docs/spec/test3-testfirst-OrdTfTidy2-webforms-tests.md の 3 章）。
            // Web Forms は初回のアクセスで .aspx・マスタ ページを動的にコンパイルするので、各テストのクラスが最初に開く画面を前に寄せて開く。
            // 落ちたら（時間切れを含む）、使い捨てのコンテキストを閉じ、ブラウザを起こし直して、温めを最初からもう 1 回だけやり直す
            Stopwatch all = Stopwatch.StartNew();
            try
            {
                await WarmUpAsync(1);
                TestContext.Progress.WriteLine("温め（WU-1）：" + all.ElapsedMilliseconds + " ms");
            }
            catch (WarmUpFailure first)
            {
                TestContext.Progress.WriteLine("温め（WU-1）：1 回目が落ちた（" + first.Where + "。その画面で " + first.StepMs + " ms、温めの始めから " + first.TotalMs + " ms）：" + first.Message + "。やり直す");
                long second0 = all.ElapsedMilliseconds;
                try
                {
                    // ブラウザを起こし直す（ブラウザの起動の直後の不調に当たっていたときのため。IIS Express・Playwright はそのまま）
                    try { if (Browser != null) await Browser.DisposeAsync(); } catch (Exception) { }
                    Browser = null;
                    try { Browser = await LaunchBrowserAsync(); }
                    catch (Exception ex) { throw new WarmUpFailure("ブラウザの起動", "", 0, all.ElapsedMilliseconds - second0, ex); }   // 起動の失敗も同じ形で落とす（片付けを通す）
                    await WarmUpAsync(2);
                    TestContext.Progress.WriteLine("温め（WU-1）：やり直しで通った（2 回目 " + (all.ElapsedMilliseconds - second0) + " ms。1 回目を含めて " + all.ElapsedMilliseconds + " ms）");
                }
                catch (WarmUpFailure second)
                {
                    TestContext.Progress.WriteLine("温め（WU-1）：2 回目も落ちた（" + second.Where + "。その画面で " + second.StepMs + " ms、温めの始めから " + second.TotalMs + " ms）：" + second.Message);
                    await DisposeAllAsync();
                    throw new InvalidOperationException("準備（温め）が落ちた：" + second.Where + "：" + second.Message, second.InnerException);
                }
            }
        }

        /// <summary>Edge のチャネル（Windows に標準。Playwright の chromium の版に縛られない）でブラウザを起動する</summary>
        private static async Task<IBrowser> LaunchBrowserAsync()
        {
            return await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true, Channel = "msedge" });
        }

        /// <summary>温めが落ちたこと。どの画面で、その画面と温めの始めからで何 ms かかったかを持つ（呼ぶ側がやり直す・片付けを決める）</summary>
        private sealed class WarmUpFailure : Exception
        {
            public string Step { get; private set; }
            public string Url { get; private set; }
            public long StepMs { get; private set; }
            public long TotalMs { get; private set; }

            /// <summary>文言に入れる画面の表記。URL のある画面は「画面「名前」（URL）」、URL の無い手順（ブラウザの起動）は括弧ごと出さず「画面「名前」」</summary>
            public string Where
            {
                get { return "画面「" + Step + "」" + (string.IsNullOrEmpty(Url) ? "" : "（" + Url + "）"); }
            }

            public WarmUpFailure(string step, string url, long stepMs, long totalMs, Exception inner)
                : base(inner.Message, inner)
            {
                Step = step; Url = url; StepMs = stepMs; TotalMs = totalMs;
            }
        }

        /// <summary>
        /// 使い捨てのブラウザ コンテキストで、ログイン → 受注一覧 → 受注詳細（存在しない ID。一覧へ戻る）→ 登録 → 編集（存在しない ID。一覧へ戻る）→ 帳票（存在しない ID。一覧へ戻る）を 1 回ずつ開く。
        /// データは書き換えない。落ちたときは、使い捨てのコンテキストを閉じ、どの画面かと時間を持つ WarmUpFailure を投げる（片付けは呼ぶ側）
        /// </summary>
        /// <param name="attempt">何回目の温めか（1・2）</param>
        private static async Task WarmUpAsync(int attempt)
        {
            string step = "ログイン";
            string url = "/Aspx/start/login.aspx";
            IBrowserContext ctx = null;
            Stopwatch total = Stopwatch.StartNew();
            Stopwatch stepSw = Stopwatch.StartNew();
            try
            {
                ctx = await Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = BaseUrl });
                IPage page = await ctx.NewPageAsync();
                page.SetDefaultTimeout(180000);   // コンパイルを待つ（各テストの待ちの値は変えない。これは温めの中だけ）
                page.SetDefaultNavigationTimeout(180000);

                await page.GotoAsync(url);
                await page.Locator("[id$='txtUserID']").WaitForAsync();
                await page.FillAsync("[id$='txtUserID']", "e2e");
                await page.ClickAsync("[id$='btnButton1']");
                await page.WaitForURLAsync(new Regex(@"/Aspx/start/menu\.aspx", RegexOptions.IgnoreCase));

                string[][] screens = new[]
                {
                    new[] { "受注一覧", "/Aspx/OrdTf/OrdTf.aspx", "#btnNew" },
                    new[] { "受注詳細", "/Aspx/OrdTf/OrdTfDetail.aspx?id=0", "#btnNew" },
                    new[] { "登録", "/Aspx/OrdTf/OrdTfEdit.aspx?mode=new", "#orderId" },
                    new[] { "編集", "/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=0", "#btnNew" },
                    // 帳票（OrdTfReportCase13。存在しない受注 ID。一覧へ戻る）。待つ要素は付けず、読み込みの完了だけを待つ（段 2 の土台の空の画面でも落ちない）
                    new[] { "帳票", "/Aspx/OrdTf/OrdTfReport.aspx?id=0&type=delivery", null },
                };
                foreach (string[] sc in screens)
                {
                    step = sc[0];
                    url = sc[1];
                    stepSw.Restart();
                    await page.GotoAsync(url);
                    if (sc[2] != null) await page.Locator(sc[2]).WaitForAsync();
                }
                await ctx.CloseAsync();
            }
            catch (Exception ex)
            {
                try { if (ctx != null) await ctx.CloseAsync(); } catch (Exception) { }
                throw new WarmUpFailure(step, url, stepSw.ElapsedMilliseconds, total.ElapsedMilliseconds, ex);
            }
        }

        /// <summary>起動したものを片付け、null にする（[OneTimeTearDown] で二重に片付けない）</summary>
        private static async Task DisposeAllAsync()
        {
            try { if (Browser != null) await Browser.DisposeAsync(); } catch (Exception) { }
            try { if (playwright != null) playwright.Dispose(); } catch (Exception) { }
            try
            {
                if (app != null && !app.HasExited) { app.Kill(); app.WaitForExit(10000); }
            }
            catch (Exception) { }
            Browser = null; playwright = null; app = null;
        }

        [OneTimeTearDown]
        public async Task StopAsync()
        {
            if (Browser != null) await Browser.DisposeAsync();
            if (playwright != null) playwright.Dispose();
            if (app != null && !app.HasExited)
            {
                app.Kill();   // net48 の Process に entireProcessTree は無い（IIS Express は子のプロセスを持たない）
                app.WaitForExit(10000);
            }
        }
    }
}
