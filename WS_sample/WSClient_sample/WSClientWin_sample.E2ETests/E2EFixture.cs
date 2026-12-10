using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// テストの間だけ、ホスト（ASPNETWebService。IIS Express）と、要求の件数を数える中継を起動する（名前空間の全テストに 1 回）。
    /// 止めるのは、テスト自身が起動したプロセスだけ（名前で探して止めない）。
    /// </summary>
    /// <remarks>ホスト・クライアントは先に msbuild でビルドしておく（テストはビルドしない）。</remarks>
    [SetUpFixture]
    public class E2EFixture
    {
        /// <summary>ホスト（IIS Express）のポート（固定。使われていたらテストを失敗にする）</summary>
        public const int HostPort = 8095;

        /// <summary>中継のポート（固定。使われていたらテストを失敗にする）</summary>
        public const int ProxyPort = 8096;

        public static string RepoDir { get; private set; }
        public static string HostDir { get; private set; }
        public static string ClientExe { get; private set; }
        public static string ResourceRoot { get; private set; }

        /// <summary>クライアントとホストの間の中継（要求の件数を数える・応答を止める）</summary>
        public static CountingProxy Proxy { get; private set; }

        private static Process host;

        [OneTimeSetUp]
        public void Start()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "WS_sample"))) dir = Path.GetDirectoryName(dir);
            if (dir == null) throw new InvalidOperationException("リポジトリのルート（WS_sample のある所）が見つからない");
            RepoDir = dir;
            HostDir = Path.Combine(dir, "WS_sample", "ServiceInterface", "ASPNETWebService");
            ClientExe = Path.Combine(dir, "WS_sample", "WSClient_sample", "WSClientWin_sample", "bin", "Debug", "WSClientWin_sample.exe");
            ResourceRoot = Environment.GetEnvironmentVariable("OT_RESOURCE_ROOT") ?? Path.Combine(dir, "resource");

            // 前の回のホストが残っていると、古いビルドに当たったまま 200 で通ってしまう
            if (IsPortInUse(HostPort)) throw new InvalidOperationException("ポート " + HostPort + " は使用中（前の回の iisexpress が残っていないか確認する）");
            if (IsPortInUse(ProxyPort)) throw new InvalidOperationException("ポート " + ProxyPort + " は使用中");

            string iis = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IIS Express", "iisexpress.exe");
            ProcessStartInfo psi = new ProcessStartInfo(iis, "/path:\"" + HostDir + "\" /port:" + HostPort + " /clr:v4.0")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.EnvironmentVariables["OT_RESOURCE_ROOT"] = ResourceRoot;
            host = Process.Start(psi);

            // GET /test が 200 を返すまで、期限つき（3 分）でポーリングする
            using (HttpClient http = new HttpClient())
            {
                var up = FlaUI.Core.Tools.Retry.WhileFalse(() =>
                {
                    try { return http.GetAsync("http://localhost:" + HostPort + "/test").GetAwaiter().GetResult().IsSuccessStatusCode; }
                    catch (HttpRequestException) { return false; }
                }, TimeSpan.FromMinutes(3), TimeSpan.FromMilliseconds(500));
                if (!up.Success) throw new TimeoutException("ホストが起動しない");
            }

            Proxy = new CountingProxy(ProxyPort, "http://localhost:" + HostPort);
            Proxy.Start();
        }

        [OneTimeTearDown]
        public void Stop()
        {
            if (Proxy != null) { Proxy.Dispose(); Proxy = null; }
            if (host != null)
            {
                try { if (!host.HasExited) { host.Kill(); host.WaitForExit(10000); } } catch (Exception) { }
                host = null;
            }
        }

        private static bool IsPortInUse(int port)
        {
            try
            {
                TcpListener l = new TcpListener(IPAddress.Loopback, port);
                l.Start();
                l.Stop();
                return false;
            }
            catch (SocketException) { return true; }
        }
    }
}
