using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using NUnit.Framework;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 起動したクライアント（WSClientWin_sample.exe）。テストごとに起動し、テストごとに止める
    /// （窓・入力・画面の状態を持ち越さない）。止めるのは、自分で起動したプロセスだけ。
    /// </summary>
    public sealed class ClientApp : IDisposable
    {
        private readonly Process process;
        public UIA3Automation Auto { get; private set; }
        public int Pid { get { return this.process.Id; } }
        private string lastError;

        private ClientApp(Process p)
        {
            this.process = p;
            this.Auto = new UIA3Automation();
        }

        /// <summary>
        /// 起動する。defaultTransmission は、受注一覧の既定のサービス論理名（環境変数 OrdTfDefaultTransmission。
        /// テスト仕様 2.5）。null なら渡さない。
        /// </summary>
        public static ClientApp Start(string defaultTransmission)
        {
            ProcessStartInfo psi = new ProcessStartInfo(E2EFixture.ClientExe)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(E2EFixture.ClientExe),
            };
            psi.EnvironmentVariables["OT_RESOURCE_ROOT"] = E2EFixture.ResourceRoot;
            if (defaultTransmission != null) psi.EnvironmentVariables["OrdTfDefaultTransmission"] = defaultTransmission;
            Process p = Process.Start(psi);
            return new ClientApp(p);
        }

        /// <summary>自分のプロセスの最上位の窓（AutomationId）。無ければ null</summary>
        public Window Window(string automationId)
        {
            try
            {
                AutomationElement e = this.Auto.GetDesktop().FindFirstChild(
                    cf => cf.ByProcessId(this.Pid).And(cf.ByAutomationId(automationId)));
                if (e == null) e = this.FindNestedWindow(automationId, false);
                return e == null ? null : e.AsWindow();
            }
            catch (Exception ex) { this.lastError = ex.GetType().Name + ":" + ex.Message; return null; }
        }

        private string WindowNames()
        {
            try
            {
                return string.Join(" ; ", this.Auto.GetDesktop().FindAllChildren(cf => cf.ByProcessId(this.Pid)).Select(w =>
                {
                    try { return w.Properties.AutomationId.ValueOrDefault + "/" + w.Properties.Name.ValueOrDefault; } catch (Exception) { return "?"; }
                }));
            }
            catch (Exception ex) { return "(" + ex.GetType().Name + ")"; }
        }

        /// <summary>窓が出るまで待つ（出なければ失敗）。スプラッシュ・ログイン・選択ダイアログが順に出る</summary>
        public Window WaitWindow(string automationId, int ms = 30000)
        {
            Window w = null;
            Assert.That(() => (w = this.Window(automationId)) != null, Is.True.After(ms, 100),
                "窓が出ない：" + automationId + (this.lastError != null ? "（最後の例外：" + this.lastError + "）" : "") + (this.process.HasExited ? "（クライアントが終了している：" + this.process.ExitCode + "）" : "") + "（出ている窓：" + this.WindowNames() + "）");
            return w;
        }

        /// <summary>ログインして、選択ダイアログのボタン（btnSelectOrdTf・btnSelectForm1）を押す。選択ダイアログの窓を返す</summary>
        public Window LoginAndShowSelectDialog()
        {
            string lastInvoke = "（押していない）";
            TimeSpan poll = TimeSpan.FromMilliseconds(100);
            // 失敗を記録しない待ち（Assert は、記録してから例外を投げるので、やり直しの途中では使わない）
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                Window login = null;
                if (!Retry.WhileFalse(() => (login = this.Window("Login")) != null, TimeSpan.FromSeconds(attempt == 1 ? 30 : 3), poll).Success)
                {
                    if (attempt == 1) this.WaitWindow("Login", 1000);   // 出ない：診断つきで失敗にする
                    break;   // 2 回目以降で Login が無い：選択ダイアログの待ちの結果で判定する
                }
                AutomationElement name = null, ok = null;
                if (!Retry.WhileFalse(() => (name = Ui.Find(login, "textBox1")) != null && (ok = Ui.Find(login, "btnButton1")) != null,
                        TimeSpan.FromSeconds(10), poll).Success)
                {
                    lastInvoke = "要素が無い：textBox1・btnButton1（試行 " + attempt + "）";
                    continue;
                }
                try { Ui.SetText(name, "e2e"); }
                catch (Exception ex) { lastInvoke = "SetText：" + ex.GetType().Name; continue; }
                System.Threading.Tasks.Task<Exception> inv = Ui.InvokeAsync(ok);   // 押すと窓が閉じるので、戻りは待たない
                bool shown0 = Retry.WhileFalse(() => this.Window("SelectScreenDialog") != null,
                    TimeSpan.FromMilliseconds(attempt < 3 ? 10000 : 30000), poll).Success;
                lastInvoke = inv.IsCompleted ? "Invoke 完了。例外 = " + (inv.Result == null ? "なし" : inv.Result.GetType().Name) : "Invoke が戻らない";
                if (shown0) break;
                if (this.Window("Login") == null) break;   // Login が消えたのに出ない：待つだけ（下で失敗にする）
            }
            Window dlg = null;
            Retry.WhileFalse(() => (dlg = this.Window("SelectScreenDialog")) != null, TimeSpan.FromSeconds(10), poll);
            Assert.That(dlg, Is.Not.Null, "窓が出ない：SelectScreenDialog（" + lastInvoke + "）" + this.Diagnostics());
            return dlg;
        }

        private string Diagnostics()
        {
            return "（最後の例外：" + (this.lastError ?? "なし") + "）" +
                (this.process.HasExited ? "（クライアントが終了している：" + this.process.ExitCode + "）" : "") +
                "（出ている窓：" + this.WindowNames() + "）";
        }

        /// <summary>
        /// 自分のプロセスの MessageBox（クラス #32770）の要素。無ければ null。
        /// 実測（テスト仕様 1.5）：MessageBox はデスクトップ直下の子に出ず、所有する窓（その時の主窓）の子孫に出る。
        /// そのため、プロセスの最上位の窓ごとに子孫から探す（デスクトップ直下だけを探すと 0 件になる）。
        /// </summary>
        public AutomationElement FindDialog()
        {
            try
            {
                foreach (AutomationElement top in this.Auto.GetDesktop().FindAllChildren(cf => cf.ByProcessId(this.Pid)))
                {
                    try
                    {
                        string cls = top.Properties.ClassName.ValueOrDefault;
                        if (cls == "#32770") return top;
                        AutomationElement d = top.FindFirstDescendant(cf => cf.ByClassName("#32770"));
                        if (d != null) return d;
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>ダイアログの本文（ControlType.Text の Name。AutomationId 65535）</summary>
        public static string DialogText(AutomationElement dlg)
        {
            try
            {
                return string.Join(" ", dlg.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text))
                    .Select(t => t.Properties.Name.ValueOrDefault));
            }
            catch (Exception) { return null; }
        }

        /// <summary>自分のプロセスの予期しないダイアログ（MessageBox。クラス #32770）の本文。無ければ null</summary>
        public string UnexpectedDialog()
        {
            AutomationElement d = this.FindDialog();
            if (d == null) return null;
            return (d.Name ?? "") + "：" + DialogText(d);
        }

        /// <summary>期待するダイアログ（削除の確認）が出るのを待つ（上限 10 秒）。出なければ失敗</summary>
        public AutomationElement WaitDialog(int ms = 10000)
        {
            AutomationElement d = null;
            Assert.That(() => (d = this.FindDialog()) != null, Is.True.After(ms, 100), "期待するダイアログが出ない");
            return d;
        }

        /// <summary>ダイアログのボタンを押す（AutomationId：はい = 6、いいえ = 7、OK = 1、キャンセル = 2）</summary>
        public static void PressDialogButton(AutomationElement dlg, string buttonId)
        {
            AutomationElement b = dlg.FindFirstDescendant(cf => cf.ByAutomationId(buttonId));
            Assert.That(b, Is.Not.Null, "要素が無い：ダイアログのボタン " + buttonId);
            b.Patterns.Invoke.Pattern.Invoke();
        }

        /// <summary>操作できる窓（AutomationId が一致し、IsOffscreen でなく IsEnabled のもの）。無ければ null（テスト仕様 1.2）</summary>
        public Window UsableWindow(string automationId)
        {
            try
            {
                foreach (AutomationElement e in this.Auto.GetDesktop().FindAllChildren(cf => cf.ByProcessId(this.Pid).And(cf.ByAutomationId(automationId))))
                {
                    try
                    {
                        if (e.Properties.IsOffscreen.ValueOrDefault) continue;
                        if (!e.IsEnabled) continue;
                        return e.AsWindow();
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            // 所有された窓（ShowDialog(this) の子 Form。出荷ダイアログ）は、デスクトップ直下でなく所有する窓の子孫に出うる（M3 の実測で確かめる。テスト仕様 2.3）
            AutomationElement nested = this.FindNestedWindow(automationId, true);
            return nested == null ? null : nested.AsWindow();
        }

        /// <summary>
        /// 最上位の窓の子孫から、AutomationId が一致する窓を探す（所有された窓。テスト仕様 2.3：「出る」「出ていない」「閉じた」と Dispose は、
        /// デスクトップ直下だけでなく、この探し方を同じに使う）。usableOnly = true は、画面の中で有効なものだけ
        /// </summary>
        public AutomationElement FindNestedWindow(string automationId, bool usableOnly)
        {
            try
            {
                foreach (AutomationElement top in this.Auto.GetDesktop().FindAllChildren(cf => cf.ByProcessId(this.Pid)))
                {
                    try
                    {
                        foreach (AutomationElement d in top.FindAllDescendants(cf => cf.ByAutomationId(automationId)))
                        {
                            try
                            {
                                if (d.Properties.ControlType.ValueOrDefault != FlaUI.Core.Definitions.ControlType.Window) continue;
                                if (usableOnly && (d.Properties.IsOffscreen.ValueOrDefault || !d.IsEnabled)) continue;
                                return d;
                            }
                            catch (Exception) { }
                        }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>予期しないダイアログが出ていたら、本文を読んで失敗にする（期待するダイアログは Delete の補助の中だけ。テスト仕様 1.3）</summary>
        public void AssertNoDialog()
        {
            string d = this.UnexpectedDialog();
            if (d != null) Assert.Fail("予期しないダイアログが出ている：" + d);
        }

        public void Dispose()
        {
            // 出ているダイアログを閉じ、主窓を閉じる。終わらなければ、この PID だけ止める
            try
            {
                if (!this.process.HasExited)
                {
                    try { AutomationElement dlg = this.FindDialog(); if (dlg != null) PressDialogButton(dlg, "7"); } catch (Exception) { }
                    // 出荷ダイアログ（モーダルの子 Form）が開いたままだと、主窓の Close が効かず Kill まで 5 秒待つので、先に閉じる（M4）
                    try { AutomationElement ship = this.FindNestedWindow("OrdTfShip", false) ?? this.Window("OrdTfShip"); if (ship != null) ship.AsWindow().Close(); } catch (Exception) { }
                    try
                    {
                        foreach (AutomationElement w in this.Auto.GetDesktop().FindAllChildren(cf => cf.ByProcessId(this.Pid)))
                        {
                            try { w.AsWindow().Close(); } catch (Exception) { }
                        }
                    }
                    catch (Exception) { }
                    this.process.WaitForExit(5000);
                }
            }
            catch (Exception) { }
            try { if (!this.process.HasExited) { this.process.Kill(); this.process.WaitForExit(10000); } } catch (Exception) { }
            try { this.Auto.Dispose(); } catch (Exception) { }
            this.process.Dispose();
        }
    }
}
