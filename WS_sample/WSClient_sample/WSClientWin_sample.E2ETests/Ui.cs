using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using NUnit.Framework;
using FlaUI.Core.WindowsAPI;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// UIA で画面を読む・操作する道具（テスト仕様 1.4。1.8 の実測の結果を反映したもの）。
    /// 要素は AutomationId（= コントロールの Name）で探す。
    /// </summary>
    internal static class Ui
    {
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr h, ref Point p);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent, IntPtr h);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private const uint WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;

        // ---------------------------------------------------------------- 探す

        /// <summary>AutomationId で探す（無ければ null）。窓の中が作り直されても読み直せるよう、毎回探す</summary>
        public static AutomationElement Find(AutomationElement root, string id)
        {
            try { return root.FindFirstDescendant(cf => cf.ByAutomationId(id)); }
            catch (Exception) { return null; }
        }

        /// <summary>AutomationId の前方一致で、子孫をすべて探す（読めない要素は飛ばす）</summary>
        public static List<AutomationElement> FindByPrefix(AutomationElement root, string prefix)
        {
            List<AutomationElement> list = new List<AutomationElement>();
            try
            {
                foreach (AutomationElement e in root.FindAllDescendants())
                {
                    try
                    {
                        string id = e.Properties.AutomationId.ValueOrDefault;
                        if (id != null && id.StartsWith(prefix, StringComparison.Ordinal)) list.Add(e);
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            return list;
        }

        public static IntPtr Hwnd(AutomationElement e)
        {
            return (IntPtr)e.Properties.NativeWindowHandle.Value;
        }

        /// <summary>
        /// 画面上の点にある窓が、指定のコントロール（grid）自身かその子で、かつクライアントのプロセスのものか
        /// （ほかの窓に隠れていないか）。WindowFromPoint を、呼ぶ間だけスレッドの DPI の扱いを per-monitor にして呼ぶ
        /// （実測：拡大率の違う 2 画面では、DPI を有効にしないと座標がずれて別プロセスの窓が返る。UIA の FromPoint は csrss を返す）。
        /// </summary>
        public static bool IsOwnControlAt(Point screenPoint, AutomationElement grid, int pid)
        {
            IntPtr old = IntPtr.Zero;
            try
            {
                try { old = SetThreadDpiAwarenessContext((IntPtr)(-4)); } catch (Exception) { }   // PER_MONITOR_AWARE_V2
                IntPtr h = WindowFromPoint(screenPoint);
                if (h == IntPtr.Zero) return false;
                uint owner;
                GetWindowThreadProcessId(h, out owner);
                if (owner != (uint)pid) return false;
                IntPtr g = Hwnd(grid);
                return h == g || IsChild(g, h);
            }
            catch (Exception) { return false; }
            finally
            {
                try { if (old != IntPtr.Zero) SetThreadDpiAwarenessContext(old); } catch (Exception) { }
            }
        }

        // ---------------------------------------------------------------- 読む

        /// <summary>入力欄・ラベルの文字（Value パターンがあれば Value、無ければ Name）。読めなければ null</summary>
        public static string Text(AutomationElement e)
        {
            if (e == null) return null;
            try
            {
                if (e.Patterns.Value.IsSupported) return e.Patterns.Value.Pattern.Value.ValueOrDefault ?? "";
                return e.Properties.Name.ValueOrDefault ?? "";
            }
            catch (Exception) { return null; }
        }

        public static bool? Enabled(AutomationElement e)
        {
            try { return e == null ? (bool?)null : e.IsEnabled; }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// 活性を、短い待ち（既定 500 ms）で読む。UI スレッドが同期呼び出しで塞がっていると UIA の読み取りも
        /// 塞がるので、読めなければ null（= 塞がっている）。
        /// </summary>
        public static bool? EnabledWithin(AutomationElement e, int ms = 500)
        {
            Task<bool?> t = Task.Run(() => Enabled(e));
            return t.Wait(ms) ? t.Result : null;
        }

        /// <summary>ComboBox の選択項目の表示の文字（Name）</summary>
        public static string ComboSelected(AutomationElement e) { return Text(e); }

        private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(100);

        private static AutomationElement[] ListItems(AutomationElement e)
        {
            try { return e.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem)); }
            catch (Exception) { return new AutomationElement[0]; }
        }

        private static string ExpandState(AutomationElement e)
        {
            try { return e.Patterns.ExpandCollapse.Pattern.ExpandCollapseState.Value.ToString(); }
            catch (Exception) { return "?"; }
        }

        /// <summary>
        /// ComboBox を開く。UIA の Expand は間欠的に無視される（呼んでも Collapsed のまま・ListItem 0 件。2 回目で開く。1.8・6 章の実測）ので、
        /// Expand を呼んだら最大 1.5 秒（100 ms おき）、Expanded か ListItem が 1 件以上になるのを待ち、ならなければ呼び直す（上限 <see cref="OpenTimeout"/>）。
        /// 開いているときの Expand は何もしない。呼んだ回数と最後の状態を返す（失敗の文に使う）
        /// </summary>
        private static int ExpandRetry(AutomationElement e, out string lastState)
        {
            var total = System.Diagnostics.Stopwatch.StartNew();
            int calls = 0;
            string state = "";
            while (true)
            {
                e.Patterns.ExpandCollapse.Pattern.Expand();
                calls++;
                // 1.5 秒（100 ms おき）の間に Expanded か ListItem が 1 件以上になるのを待つ（なければ Expand を呼び直す）
                bool opened = Retry.WhileFalse(
                    () => { state = ExpandState(e); return state == "Expanded" || ListItems(e).Length > 0; },
                    TimeSpan.FromMilliseconds(1500), TimeSpan.FromMilliseconds(100)).Success;
                if (opened || total.Elapsed >= OpenTimeout) break;
            }
            lastState = state;
            // 呼び直しが効いたかを見るため、合格のときも回数を出す
            TestContext.Progress.WriteLine("Expand " + calls + " 回：" + SafeId(e));
            return calls;
        }

        private static string SafeId(AutomationElement e)
        {
            try { return e.Properties.AutomationId.ValueOrDefault; } catch (Exception) { return "?"; }
        }

        /// <summary>ComboBox の選択肢の表示の文字（開いて読み、閉じる）。上限内に一覧が開かなければ失敗にする</summary>
        public static List<string> ComboItems(AutomationElement e)
        {
            // 開閉で選択が変わらないことも確かめる（マウスの下の項目が、閉じたときに選択として確定することがある疑い。1 回の揺れ）
            string before = Text(e);
            if (before == null)
            {
                // 開く前の選択が読めない（UIA の一時的な失敗）。短い上限で読み直し、読めなければ「選択が変わった」と区別して落とす
                var again = Retry.WhileNull(() => Text(e), TimeSpan.FromSeconds(2), Poll);
                if (!again.Success) Assert.Fail("開く前の選択が読めない：" + SafeId(e));
                before = again.Result;
            }
            string state;
            int calls = ExpandRetry(e, out state);
            List<string> items;
            try
            {
                var r = Retry.WhileEmpty(() => ListItems(e), OpenTimeout, Poll);
                Assert.That(r.Success, Is.True, "ドロップダウンの選択肢が出ない（" + e.Properties.AutomationId.ValueOrDefault + "）。Expand を " + calls + " 回呼んだ・最後の状態 " + state + "→" + ExpandState(e));
                items = r.Result.Select(li => li.Properties.Name.ValueOrDefault ?? "").ToList();
            }
            finally { try { e.Patterns.ExpandCollapse.Pattern.Collapse(); } catch (Exception) { } }
            var same = Retry.WhileFalse(() => string.Equals(Text(e), before), TimeSpan.FromSeconds(2), Poll);
            if (!same.Success)
                Assert.Fail("ドロップダウンを開閉したら選択が変わった（前 " + before + "・後 " + Text(e) + "）：" + SafeId(e));
            return items;
        }

        /// <summary>ComboBox を、表示の文字で選ぶ（開く → 目的の項目が出るのを待つ → 選ぶ。1.8 の実測：値の設定・キー・Select(text) は効かない）</summary>
        public static void ComboSelect(AutomationElement e, string text)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string state;
            int calls = ExpandRetry(e, out state);
            try
            {
                var r = Retry.WhileNull(
                    () => ListItems(e).FirstOrDefault(li => { try { return li.Properties.Name.ValueOrDefault == text; } catch (Exception) { return false; } }),
                    OpenTimeout, Poll);
                string detail = "";
                if (!r.Success)
                {
                    AutomationElement[] items = ListItems(e);
                    detail = "。待った時間 " + sw.ElapsedMilliseconds + " ms・Expand を " + calls + " 回呼んだ・最後の状態 " + state + "→" + ExpandState(e) + "・見えた ListItem " + items.Length + " 件・先頭 "
                        + string.Join(" / ", items.Take(5).Select(li => { try { return li.Properties.Name.ValueOrDefault ?? ""; } catch (Exception) { return "?"; } }));
                }
                Assert.That(r.Success, Is.True, "選択肢が無い：" + text + "（" + e.Properties.AutomationId.ValueOrDefault + "）" + detail);
                r.Result.Patterns.SelectionItem.Pattern.Select();
            }
            finally { try { e.Patterns.ExpandCollapse.Pattern.Collapse(); } catch (Exception) { } }
        }

        /// <summary>文字の入力（Value パターン。1.8 の実測：TextChanged が起きる）</summary>
        public static void SetText(AutomationElement e, string value)
        {
            e.Patterns.Value.Pattern.SetValue(value ?? "");
        }

        // ---------------------------------------------------------------- DataGridView（1.8 の実測：Grid.GetItem は使えない。子の行の Legacy の Value を読む）

        private const string Null = "(Null)";

        private static string LegacyValue(AutomationElement e)
        {
            try
            {
                if (!e.Patterns.LegacyIAccessible.IsSupported) return null;
                return e.Patterns.LegacyIAccessible.Pattern.Value.ValueOrDefault;
            }
            catch (Exception) { return null; }
        }

        /// <summary>列見出しの要素（左から）</summary>
        public static List<AutomationElement> GridHeaderElements(AutomationElement grid)
        {
            try { return grid.Patterns.Table.Pattern.ColumnHeaders.Value.ToList(); }
            catch (Exception) { return new List<AutomationElement>(); }
        }

        /// <summary>列見出しの表示名（左から）</summary>
        public static List<string> GridHeaders(AutomationElement grid)
        {
            return GridHeaderElements(grid).Select(h => h.Properties.Name.ValueOrDefault ?? "").ToList();
        }

        private static bool IsDataRow(AutomationElement k)
        {
            try
            {
                if (!k.Patterns.LegacyIAccessible.IsSupported) return false;
                if (k.Patterns.LegacyIAccessible.Pattern.Role.ValueOrDefault != AccessibilityRole.ROLE_SYSTEM_ROW) return false;
                string n = k.Properties.Name.ValueOrDefault ?? "";
                return System.Text.RegularExpressions.Regex.IsMatch(n, @"^(行|Row) \d+$");
            }
            catch (Exception) { return false; }
        }

        /// <summary>データの行の要素（上から。子の行〔役割が行・名前が「行 N」〕。値の ; の数が合わなければ失敗）</summary>
        public static List<AutomationElement> GridRowElements(AutomationElement grid, int columnCount)
        {
            List<AutomationElement> rows = new List<AutomationElement>();
            try
            {
                foreach (AutomationElement k in grid.FindAllChildren())
                {
                    // データの行＝役割が行で、名前が「行 N」（1.8 の実測）。見出しの行・新しい行の入力用の行は除く
                    if (!IsDataRow(k)) continue;
                    string v = LegacyValue(k);
                    // セルの文字に ; が入る等で列数が合わない行は、黙って捨てず失敗にする
                    // 値が読めない（一覧の作り直しの途中など）のは Assert にしない。読み直せるよう、Assert でない例外にする
                    if (v == null) throw new InvalidOperationException("行の値が読めない：" + (k.Properties.Name.ValueOrDefault ?? ""));
                    Assert.That(columnCount > 0 && v.Split(';').Length == columnCount, Is.True,
                        "行の値の ; の数が列数 " + columnCount + " と合わない（行 = " + (k.Properties.Name.ValueOrDefault ?? "") + "、値 = " + v + "）");
                    rows.Add(k);
                }
            }
            catch (AssertionException) { throw; }
            catch (InvalidOperationException) { throw; }   // 読めない行：呼び出し側（GridRows）が null にし、待ちの中で読み直す
            catch (Exception) { }
            return rows;
        }

        /// <summary>データの行（セルの文字。空・NULL は "" にそろえる）。読めなければ null</summary>
        public static List<string[]> GridRows(AutomationElement grid)
        {
            if (grid == null) return null;
            try
            {
                int cols = GridHeaderElements(grid).Count;
                List<string[]> rows = new List<string[]>();
                foreach (AutomationElement r in GridRowElements(grid, cols))
                {
                    rows.Add(LegacyValue(r).Split(';').Select(c => c == Null ? "" : c).ToArray());
                }
                return rows;
            }
            catch (AssertionException) { throw; }
            catch (Exception) { return null; }
        }

        /// <summary>行の中のどれかのセルが読み取り専用でないか（false = すべて読み取り専用）</summary>
        public static bool AnyCellEditable(AutomationElement row)
        {
            foreach (AutomationElement c in row.FindAllChildren())
            {
                try
                {
                    if (!c.Patterns.LegacyIAccessible.IsSupported) continue;
                    string v = LegacyValue(c);
                    if (c.Patterns.LegacyIAccessible.Pattern.Role.ValueOrDefault != AccessibilityRole.ROLE_SYSTEM_CELL) continue;
                    if ((c.Patterns.LegacyIAccessible.Pattern.State.ValueOrDefault & AccessibilityState.STATE_SYSTEM_READONLY) == 0) return true;
                }
                catch (Exception) { }
            }
            return false;
        }

        /// <summary>行・セルのどれかが選択されているか（STATE_SYSTEM_SELECTED = 0x2）</summary>
        public static bool AnySelected(AutomationElement row)
        {
            try
            {
                if ((row.Patterns.LegacyIAccessible.Pattern.State.ValueOrDefault & AccessibilityState.STATE_SYSTEM_SELECTED) != 0) return true;
                foreach (AutomationElement c in row.FindAllChildren())
                {
                    if (c.Patterns.LegacyIAccessible.IsSupported &&
                        (c.Patterns.LegacyIAccessible.Pattern.State.ValueOrDefault & AccessibilityState.STATE_SYSTEM_SELECTED) != 0) return true;
                }
            }
            catch (Exception) { }
            return false;
        }

        // ---------------------------------------------------------------- 押す（1.8 の実測）

        /// <summary>
        /// ボタンを押す（Invoke）。クライアントが同期呼び出しだと、呼び出しの間ブロックする（実測）。
        /// 戻りを待たずに別のことをするときは <see cref="InvokeAsync"/>。
        /// </summary>
        public static void Invoke(AutomationElement e)
        {
            e.Patterns.Invoke.Pattern.Invoke();
        }

        /// <summary>別スレッドで押す（戻りを待たない）。例外は捕まえて返す</summary>
        public static Task<Exception> InvokeAsync(AutomationElement e)
        {
            return Task.Run(() =>
            {
                try { e.Patterns.Invoke.Pattern.Invoke(); return (Exception)null; }
                catch (Exception ex) { return ex; }
            });
        }

        private static IntPtr MakeLParam(Point p) { return (IntPtr)((p.Y << 16) | (p.X & 0xFFFF)); }

        /// <summary>
        /// ウィンドウ メッセージで、ハンドルのあるコントロールの画面上の点をクリックする（1.8 の実測：
        /// 見出しの Invoke は並べ替えを起こさない。マウスの模擬はほかの窓に隠れると届かないが、メッセージは届く。
        /// UI スレッドが塞がっていてもキューに積まれ、非活性のボタンは反応しない）。
        /// </summary>
        public static void PostClick(IntPtr hwnd, Point screenPoint)
        {
            Point p = screenPoint;
            ScreenToClient(hwnd, ref p);
            IntPtr l = MakeLParam(p);
            PostMessage(hwnd, WM_LBUTTONDOWN, (IntPtr)1, l);
            PostMessage(hwnd, WM_LBUTTONUP, IntPtr.Zero, l);
        }

        /// <summary>要素の中心を押す（PostClick）</summary>
        public static void PostClickCenter(AutomationElement hwndOwner, Rectangle rect)
        {
            PostClick(Hwnd(hwndOwner), new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2));
        }

        /// <summary>
        /// Enter を、ハンドルのあるコントロール（txtPageNo）へ送る（WM_KEYDOWN/UP。メッセージ ループを通るので
        /// 既定ボタンの処理も起こる。フォーカス・前面に頼らない）。
        /// </summary>
        public static void PostEnter(IntPtr hwnd)
        {
            PostMessage(hwnd, WM_KEYDOWN, (IntPtr)0x0D, (IntPtr)0x001C0001);
            PostMessage(hwnd, WM_KEYUP, (IntPtr)0x0D, (IntPtr)unchecked((int)0xC01C0001));
        }

        /// <summary>キー（仮想キー）を、ハンドルのあるコントロールへ送る（WM_KEYDOWN/UP。閉じたドロップダウンへの VK_DOWN は選択を 1 つ進め、SelectedIndexChanged が起きる。段 2 の実測。XD-2・XD-3 の 2 回目の選択）</summary>
        public static void PostKey(IntPtr hwnd, int vk)
        {
            PostMessage(hwnd, WM_KEYDOWN, (IntPtr)vk, (IntPtr)0x00500001);
            PostMessage(hwnd, WM_KEYUP, (IntPtr)vk, (IntPtr)unchecked((int)0xC0500001));
        }


        // ---------------------------------------------------------------- 編集できる DataGridView（36 回目。テスト仕様 1.1 の M1〜M16）

        private static bool IsEditGridRow(AutomationElement k)
        {
            try
            {
                if (!k.Patterns.LegacyIAccessible.IsSupported) return false;
                if (k.Patterns.LegacyIAccessible.Pattern.Role.ValueOrDefault != AccessibilityRole.ROLE_SYSTEM_ROW) return false;
                return System.Text.RegularExpressions.Regex.IsMatch(k.Properties.Name.ValueOrDefault ?? "", @"^(行|Row) \d+$");
            }
            catch (Exception) { return false; }
        }

        /// <summary>編集できる表の見出し（左から。M1：Table パターンが無いので、先頭の行〔データの行でない〕の子の Header の名前）</summary>
        public static List<string> EditGridHeaders(AutomationElement grid)
        {
            List<string> list = new List<string>();
            try
            {
                foreach (AutomationElement k in grid.FindAllChildren())
                {
                    if (k.Properties.ControlType.ValueOrDefault == ControlType.ScrollBar || IsEditGridRow(k)) continue;
                    foreach (AutomationElement h in k.FindAllChildren())
                    {
                        if (h.Properties.ControlType.ValueOrDefault != ControlType.Header) continue;
                        string n = h.Properties.Name.ValueOrDefault ?? "";
                        list.Add(n);
                    }
                    if (list.Count > 0) break;
                }
            }
            catch (Exception) { }
            // 先頭は「左上のヘッダー セル」
            if (list.Count > 0) list.RemoveAt(0);
            return list;
        }


        /// <summary>データの行（上から。表示の外の行も出る。M2）</summary>
        public static List<AutomationElement> EditGridRows(AutomationElement grid)
        {
            List<AutomationElement> rows = new List<AutomationElement>();
            try { foreach (AutomationElement k in grid.FindAllChildren()) if (IsEditGridRow(k)) rows.Add(k); }
            catch (Exception) { }
            return rows;
        }

        /// <summary>行のセル（左から。先頭の行ヘッダーは除く）</summary>
        public static List<AutomationElement> EditGridCells(AutomationElement row)
        {
            List<AutomationElement> cells = new List<AutomationElement>();
            try { foreach (AutomationElement c in row.FindAllChildren()) if (c.Patterns.LegacyIAccessible.IsSupported && c.Patterns.LegacyIAccessible.Pattern.Role.ValueOrDefault == AccessibilityRole.ROLE_SYSTEM_CELL) cells.Add(c); }
            catch (Exception) { }
            return cells;
        }

        /// <summary>セルの文字（Legacy の Value。NULL は空にそろえる）。読めなければ null</summary>
        public static string CellText(AutomationElement cell)
        {
            string v = LegacyValue(cell);
            return v == null ? null : (v == Null ? "" : v);
        }

        /// <summary>セルへ SetValue（M4・M8。CellValueChanged だけを起こす。選択肢に無い文字・不正な値は例外）</summary>
        public static void CellSetValue(AutomationElement cell, string text)
        {
            cell.Patterns.Value.Pattern.SetValue(text ?? "");
        }

        /// <summary>セルが読み取り専用か（実クライアントの実測：読み取り専用の列のセルは、Value パターンの IsReadOnly が true で、Legacy の State に STATE_SYSTEM_READONLY が付く。小さな画面の M13〔Invoke に対応しない〕とは違う）</summary>
        public static bool CellReadOnly(AutomationElement cell)
        {
            try { return cell.Patterns.Value.Pattern.IsReadOnly.ValueOrDefault; }
            catch (Exception) { return false; }
        }

        /// <summary>セルを Invoke して編集に入り、表の子の編集コントロール（Edit か ComboBox）を返す（M10・M11）。出なければ null</summary>
        public static AutomationElement EnterEdit(AutomationElement grid, AutomationElement cell, ControlType kind)
        {
            cell.Patterns.Invoke.Pattern.Invoke();
            return Retry.WhileNull(() => FindEditControl(grid, kind), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(100)).Result;
        }

        /// <summary>編集コントロール（実クライアントの実測：編集中のセルの子として出る。窓ハンドルを持つ Edit・ComboBox。セル自身は窓ハンドルを持たない）</summary>
        public static AutomationElement FindEditControl(AutomationElement grid, ControlType kind)
        {
            string cls = kind == ControlType.ComboBox ? "COMBOBOX" : "EDIT";
            try
            {
                foreach (AutomationElement e in grid.FindAllDescendants(cf => cf.ByControlType(kind)))
                {
                    string c = e.Properties.ClassName.ValueOrDefault ?? "";
                    if (c.IndexOf(cls, StringComparison.OrdinalIgnoreCase) >= 0 && Hwnd(e) != IntPtr.Zero) return e;   // セル自身は窓ハンドルを持たない。編集コントロールは、セルの子（窓ハンドルあり）
                }
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>編集コントロールへ Enter（VK_RETURN）を送る（M11）</summary>
        public static void PostReturn(IntPtr hwnd) { PostMessage(hwnd, WM_KEYDOWN, (IntPtr)0x0D, (IntPtr)0x001C0001); PostMessage(hwnd, WM_KEYUP, (IntPtr)0x0D, (IntPtr)unchecked((int)0xC01C0001)); }

        /// <summary>編集コントロールへ Esc（VK_ESCAPE）を送る</summary>
        public static void PostEscape(IntPtr hwnd) { PostMessage(hwnd, WM_KEYDOWN, (IntPtr)0x1B, (IntPtr)0x00010001); PostMessage(hwnd, WM_KEYUP, (IntPtr)0x1B, (IntPtr)unchecked((int)0xC0010001)); }

        /// <summary>フォーカスを移す（値の確定。実測：窓が前面でなくても、前のコントロールの Leave・Validated が起きる）</summary>
        public static void Focus(AutomationElement e)
        {
            e.Focus();
        }
        // ---------------------------------------------------------------- 描画（Q-10）

        /// <summary>
        /// コントロールの描画を、そのコントロール自身に描かせて写し取る（PrintWindow）。
        /// ほかの窓に隠れていても、画面の一部が重なっていても、自分の描画だけが写る。
        /// </summary>
        public static Bitmap CaptureControl(AutomationElement control)
        {
            IntPtr h = Hwnd(control);
            RECT cr;
            GetClientRect(h, out cr);
            Bitmap bmp = new Bitmap(cr.Right - cr.Left, cr.Bottom - cr.Top);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                try { PrintWindow(h, hdc, 0x1 | 0x2); }   // PW_CLIENTONLY | PW_RENDERFULLCONTENT
                finally { g.ReleaseHdc(hdc); }
            }
            return bmp;
        }

        /// <summary>コントロールのクライアント領域の原点（画面座標）</summary>
        public static Point ClientOrigin(AutomationElement control)
        {
            Point p = new Point(0, 0);
            ClientToScreen(Hwnd(control), ref p);
            return p;
        }

        /// <summary>範囲内で最も多い色（背景色を取る。文字の色に引きずられない）</summary>
        public static Color MostCommonColor(Bitmap bmp, Rectangle area)
        {
            Dictionary<int, int> count = new Dictionary<int, int>();
            Rectangle r = Rectangle.Intersect(area, new Rectangle(0, 0, bmp.Width, bmp.Height));
            for (int y = r.Top; y < r.Bottom; y++)
                for (int x = r.Left; x < r.Right; x++)
                {
                    int argb = bmp.GetPixel(x, y).ToArgb();
                    int c;
                    count.TryGetValue(argb, out c);
                    count[argb] = c + 1;
                }
            if (count.Count == 0) throw new InvalidOperationException("写し取った範囲が空");
            return Color.FromArgb(count.OrderByDescending(kv => kv.Value).First().Key);
        }

        // ---------------------------------------------------------------- 窓

        /// <summary>窓を、最前面（最上位）にして前面に出す（best effort。Q-10 では PrintWindow なので隠れても写るが、見た目の確認のため）</summary>
        public static void BringToFront(AutomationElement window)
        {
            try
            {
                IntPtr h = Hwnd(window);
                SetWindowPos(h, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);   // TOPMOST, NOSIZE|NOMOVE|SHOWWINDOW
                SetForegroundWindow(h);
            }
            catch (Exception) { }
        }
    }
}
