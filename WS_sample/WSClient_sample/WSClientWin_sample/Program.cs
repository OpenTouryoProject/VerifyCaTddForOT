//**********************************************************************************
//* ３層型 サンプル アプリ
//**********************************************************************************

// テスト用サンプルなので、必要に応じて流用 or 削除して下さい。

//**********************************************************************************
//* クラス名        ：Program
//* クラス日本語名  ：アプリケーションのメイン エントリ ポイント
//*
//* 作成日時        ：－
//* 作成者          ：生技
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  20xx/xx/xx  ＸＸ ＸＸ         ＸＸＸＸ
//**********************************************************************************

using System;
using System.Threading;
using System.Windows.Forms;

using Touryo.Infrastructure.Business.RichClient.Util;

namespace WSClientWin_sample
{
    /// <summary>アプリケーションのメイン エントリ ポイント</summary>
    static class Program
    {
        /// <summary>AccessToken</summary>
        public static string AccessToken = "";

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool PeekMessage(out Message m, IntPtr hWnd, uint min, uint max, uint remove);

        /// <summary>終了するかどうかを表すフラグ</summary>
        public static bool FlagEnd = true;

        /// <summary>
        /// アプリケーションのメイン エントリ ポイントです。
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 既定の処理
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // UnhandledExceptionイベント・ハンドラを登録する
            Thread.GetDomain().UnhandledException += new
              UnhandledExceptionEventHandler(Application_UnhandledException);

            // ThreadExceptionイベント・ハンドラを登録する
            Application.ThreadException += new
              ThreadExceptionEventHandler(Application_ThreadException);

            // スプラッシュ画面の表示
            Splash.ShowSplash(new Login());
                        
            // ＜スピンロック＞
            // SleepすればCPUオーバヘッドはほとんど無いが
            // Sleep時間を長く、ループ回数を短くする
            // ことでよりCPUオーバヘッドを軽減できる。

            for (int i = 0; i < 30; i++ )
            {
                if (Splash.SpinLock)
                {
                    break; // 直ちに抜ける
                }

                Thread.Sleep(100);
            }

            // ThreadExceptionイベント・ハンドラを登録する
            Application.ThreadException += new
              ThreadExceptionEventHandler(Application_ThreadException);

            // 次の画面（ログイン画面）の表示
            Application.Run(Splash.NextForm);
            if(Program.FlagEnd) 
            {
                return; // ログインしないで終わった場合
            }

            // ThreadExceptionイベント・ハンドラを登録する
            Application.ThreadException += new
              ThreadExceptionEventHandler(Application_ThreadException);

            // ログイン画面を閉じたときに、スレッドのメッセージ キューに WM_QUIT が残る（E2E で実測）。
            // 残ったままだと、次の Application.Run がすぐ終わり、画面が一瞬で消えるので、取り除く。
            Message quit;
            while (PeekMessage(out quit, IntPtr.Zero, 0x12, 0x12, 1)) { }

            // 初期画面の選択（ログインの後）。選んだ画面を、業務画面として表示する（業務の開始）
            Application.Run(new StartContext());
        }

        /// <summary>
        /// 初期画面の選択ダイアログを表示し、閉じたら、選ばれた画面に主画面を切り替える（閉じて何も選ばなければ終了）。
        /// Application.Run を続けて呼ぶと、前の Run の WM_QUIT が次の Run に残って画面がすぐ消えるので、1 回の Run の中で切り替える。
        /// </summary>
        private sealed class StartContext : ApplicationContext
        {
            private readonly SelectScreenDialog dialog = new SelectScreenDialog();

            public StartContext()
            {
                this.dialog.FormClosed += this.OnDialogClosed;
                this.MainForm = this.dialog;
                OrdTfNavigator.Context = this;   // 画面の切り替え（受注管理）に使う
            }

            private void OnDialogClosed(object sender, FormClosedEventArgs e)
            {
                Form next = null;
                if (this.dialog.Selected == SelectScreenDialog.Choice.OrdTfList) { next = new OrdTfList(); }
                else if (this.dialog.Selected == SelectScreenDialog.Choice.Form1) { next = new Form1(); }

                if (next == null) { this.ExitThread(); return; }
                this.MainForm = next;   // 主画面を切り替えると、ダイアログが破棄されても終了しない
                next.Show();
            }
        }

        // .NET TIPS > 適切に処理されなかった例外をキャッチするには？
        // http://www.atmarkit.co.jp/fdotnet/dotnettips/320appexception/appexception.html

        /// <summary>
        /// 未処理例外をキャッチするイベント・ハンドラ
        /// </summary>
        public static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            RcMyCmnFunction.ShowErrorMessageWin(e.Exception, "Application_ThreadExceptionによる例外通知です。");
        }

        /// <summary>
        /// 未処理例外をキャッチするイベント・ハンドラ 
        /// </summary>
        /// <remarks>
        /// メイン・スレッド以外の例外はUnhandledExceptionでハンドル
        /// </remarks>
        public static void Application_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null)
            {
                RcMyCmnFunction.ShowErrorMessageWin(ex, "Application_UnhandledExceptionによる例外通知です。");
            }
        }
    }
}
