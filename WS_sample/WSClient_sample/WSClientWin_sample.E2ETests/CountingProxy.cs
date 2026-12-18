using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// クライアントとホストの間の中継（HttpListener）。要求の受信件数・応答を返し終えた件数を数え、
    /// 応答を一定時間止められる（送信中の 2 回目の操作の確かめ。テスト仕様 1.2・1.5）。
    /// </summary>
    public sealed class CountingProxy : IDisposable
    {
        private readonly HttpListener listener = new HttpListener();
        private readonly HttpClient http = new HttpClient();
        private readonly string target;
        private int received;
        private int completed;
        private int responded;
        private volatile bool disposed;

        private int failNext;

        /// <summary>次の n 件の要求を、ホストへ送らず HTTP 500 で返す（B層の呼び出しの失敗の注入。OrdTfHiddenBtnCase5 のテスト仕様 2 章）。既定は 0（無し）</summary>
        public int FailNext { get { return Volatile.Read(ref this.failNext); } set { Volatile.Write(ref this.failNext, value); } }

        private bool TakeFail()
        {
            while (true)
            {
                int f = Volatile.Read(ref this.failNext);
                if (f <= 0) return false;
                if (Interlocked.CompareExchange(ref this.failNext, f - 1, f) == f) return true;
            }
        }

        /// <summary>応答を止める時間（ミリ秒）。0 なら止めない</summary>
        public volatile int HoldMs;

        /// <summary>受信した要求の件数</summary>
        public int Received { get { return Volatile.Read(ref received); } }

        /// <summary>応答を返し終えた件数</summary>
        public int Completed { get { return Volatile.Read(ref completed); } }
        /// <summary>B層（ホスト）の応答を受け取った件数（HoldMs で止める前に増える。要求の処理が終わった印。完了件数より先に増える）</summary>
        public int Responded { get { return Volatile.Read(ref responded); } }

        public CountingProxy(int port, string targetBase)
        {
            this.target = targetBase;
            this.listener.Prefixes.Add("http://localhost:" + port + "/");
            this.http.Timeout = TimeSpan.FromMinutes(2);
        }

        public void Start()
        {
            this.listener.Start();
            Task.Run(() => this.Loop());
        }

        private async Task Loop()
        {
            while (!this.disposed)
            {
                HttpListenerContext ctx;
                try { ctx = await this.listener.GetContextAsync(); }
                catch (Exception) { return; }
                Task ignored = Task.Run(() => this.Handle(ctx));
            }
        }

        private async Task Handle(HttpListenerContext ctx)
        {
            Interlocked.Increment(ref this.received);
            try
            {
                if (this.TakeFail()) { ctx.Response.StatusCode = 500; ctx.Response.Close(); return; }   // 失敗の注入（既定は無し）
                HttpRequestMessage req = new HttpRequestMessage(new HttpMethod(ctx.Request.HttpMethod), this.target + ctx.Request.RawUrl);
                if (ctx.Request.HasEntityBody)
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        ctx.Request.InputStream.CopyTo(ms);
                        ByteArrayContent c = new ByteArrayContent(ms.ToArray());
                        if (ctx.Request.ContentType != null)
                            c.Headers.TryAddWithoutValidation("Content-Type", ctx.Request.ContentType);
                        req.Content = c;
                    }
                }
                foreach (string h in new[] { "Authorization", "Accept" })
                {
                    string v = ctx.Request.Headers[h];
                    if (v != null) req.Headers.TryAddWithoutValidation(h, v);
                }
                HttpResponseMessage res = await this.http.SendAsync(req);
                byte[] body = await res.Content.ReadAsByteArrayAsync();
                Interlocked.Increment(ref this.responded);   // B層の応答を受け取った（HoldMs の待ちの前。テスト仕様 5.2）

                int hold = this.HoldMs;
                if (hold > 0) await Task.Delay(hold);

                ctx.Response.StatusCode = (int)res.StatusCode;
                if (res.Content.Headers.ContentType != null) ctx.Response.ContentType = res.Content.Headers.ContentType.ToString();
                ctx.Response.ContentLength64 = body.Length;
                ctx.Response.OutputStream.Write(body, 0, body.Length);
                ctx.Response.OutputStream.Close();
            }
            catch (Exception)
            {
                try { ctx.Response.StatusCode = 502; ctx.Response.Close(); } catch (Exception) { }
            }
            finally
            {
                Interlocked.Increment(ref this.completed);
            }
        }

        public void Dispose()
        {
            this.disposed = true;
            try { this.listener.Stop(); this.listener.Close(); } catch (Exception) { }
            this.http.Dispose();
        }
    }
}
