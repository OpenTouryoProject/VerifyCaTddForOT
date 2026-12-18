using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;
using NUnit.Framework.Constraints;

namespace WSClientWin_sample.E2ETests
{
    /// <summary>
    /// 受注一覧の E2E の土台（起動・読み取り・操作・待ちの補助。テスト仕様 1 章・4 章の「読み取りの補助」）。
    /// テストごとにクライアントを起動し、テストごとに止める。データはテストが入れて消す。
    /// </summary>
    public abstract class OrdTfTestBase
    {
        protected const string MsgNone = "該当するデータがありません。";
        protected const string MsgFormat = "受注日は yyyy/MM/dd の形式で指定してください。";
        protected const string MsgRelation = "受注日の開始は終了以前を指定してください。";
        protected static readonly DateTime Start2197 = new DateTime(2197, 1, 1);

        protected const string Err = "エラー";
        protected const string Info = "情報";

        protected TestData data;
        private ClientApp app;
        private FlaUI.Core.AutomationElements.Window win;

        protected CountingProxy Proxy { get { return E2EFixture.Proxy; } }

        // ---------------------------------------------------------------- 起動と後始末

        [SetUp]
        public void BaseSetUp()
        {
            this.data = new TestData();
            this.Proxy.HoldMs = 0;
            this.Proxy.FailNext = 0;
        }

        [TearDown]
        public void BaseTearDown()
        {
            this.Proxy.HoldMs = 0;
            this.Proxy.FailNext = 0;
            try { if (this.app != null) this.app.Dispose(); }
            finally
            {
                this.app = null;
                this.win = null;
                this.winId = null;
                // クライアントを終えてからデータを消す
                if (this.data != null) { TestData d = this.data; this.data = null; d.CleanUp(); }
            }
        }

        /// <summary>
        /// 起動 → ログイン → 選択ダイアログで受注一覧を開く。起動から初期表示までに、中継の完了件数が 1 以上増えたことを確かめる
        /// （InProcess で初期表示が出る作りを落とす。テスト仕様 1.2）。
        /// </summary>
        protected void OpenOrdTf()
        {
            int n = this.Proxy.Completed;
            this.app = ClientApp.Start("ordTfWebApi");
            FlaUI.Core.AutomationElements.Window dlg = this.app.LoginAndShowSelectDialog();
            AutomationElement btn = null;
            Assert.That(() => (btn = Ui.Find(dlg, "btnSelectOrdTf")) != null, Is.True.After(10000, 100), "要素が無い：btnSelectOrdTf");
            Ui.InvokeAsync(btn);   // 押すと選択ダイアログが閉じるので、戻りは待たない
            this.win = this.app.WaitWindow("OrdTfList");
            Assert.That(() => this.Proxy.Completed, Is.GreaterThan(n).After(30000, 100), "起動から初期表示までに中継の完了件数が増えない");
            // 初期表示の終わりを待つ（選択肢の読み込みと初期の検索の 2 要求。1 つ目の応答で完了件数が増えるので、一覧が出るまで待つ。期待は足さない。テスト仕様 4 章）
            // 子の要素の探しは C(...) が上限つき（10 秒）で探し直す（テスト仕様 4 章の共通の前提）
            this.C("lblTotalCount");
            this.C("lblPageInfo");
            this.C("ddlCustomer");
            Assert.That(() => Ui.Text(Ui.Find(this.win, "lblTotalCount")) ?? "", Does.Match(@"^全 \d+ 件$").After(30000, 100), "初期表示の件数（lblTotalCount）が出ない");
            Assert.That(() => Ui.Text(Ui.Find(this.win, "lblPageInfo")) ?? "", Does.Match(@"^\d+ / \d+ ページ$").After(30000, 100), "初期表示のページ情報（lblPageInfo）が出ない");
            this.app.AssertNoDialog();
        }

        protected ClientApp App { get { return this.app; } }
        private string winId;   // null のとき、OpenOrdTf で取った窓（31 回目の既定）。遷移を含むケースは UseWindow で窓の AutomationId を決め、毎回取り直す（テスト仕様 1.2）
        protected FlaUI.Core.AutomationElements.Window Win
        {
            get { return this.winId == null ? this.win : this.app.UsableWindow(this.winId); }
        }

        /// <summary>以後の要素の探しを、この AutomationId の操作できる窓から行う（遷移の後に切り替える。窓は読むたびに取り直す）</summary>
        protected void UseWindow(string automationId) { this.winId = automationId; }

        /// <summary>クライアントだけを起動し、ログインして選択ダイアログまで進める（E-1）</summary>
        protected FlaUI.Core.AutomationElements.Window StartToSelectDialog()
        {
            this.app = ClientApp.Start("ordTfWebApi");
            return this.app.LoginAndShowSelectDialog();
        }

        // ---------------------------------------------------------------- 要素・読み取り

        /// <summary>要素（AutomationId）。無ければ「要素が無い」で失敗にする</summary>
        protected AutomationElement C(string id)
        {
            // 子の要素は上限つき（10 秒・100 ms）で探し直す（窓が出た直後・再束縛の直後に UIA が見つけない揺れがある。テスト仕様 4 章）。見つかれば直ちに返る
            AutomationElement e = FlaUI.Core.Tools.Retry.WhileNull(() => Ui.Find(this.Win, id),
                TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100)).Result;
            if (e == null && this.app != null)
            {
                // MessageBox が出ている間は主窓が無効で UsableWindow が null になる。要素が無いと見せずに、ダイアログの本文で失敗にする（テスト仕様 1.3）
                string dlg = this.app.UnexpectedDialog();
                if (dlg != null) Assert.Fail("予期しないダイアログが出ている：" + dlg + "（探した要素：" + id + "）");
            }
            Assert.That(e, Is.Not.Null, "要素が無い：" + id);
            return e;
        }

        protected string T(string id) { return Ui.Text(this.C(id)); }

        protected bool IsEnabled(string id) { return Ui.Enabled(this.C(id)) == true; }

        protected List<string[]> Rows()
        {
            // 読めない（null）を 0 行に替えない。読めるまで待ち、読めなければ失敗にする（0 行は「読めて 0 行」のときだけ）
            var r = FlaUI.Core.Tools.Retry.WhileNull(() => Ui.GridRows(this.C("dgvOrderList")),
                TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(100));
            if (!r.Success) Assert.Fail("一覧の行が読めない");
            return r.Result;
        }

        protected List<string> OrderIds() { return this.Rows().Select(r => r[0]).ToList(); }

        /// <summary>共通メッセージ領域の行（上から）：「種類：文言」。種類は Label の Name の接頭辞（決定 1）</summary>
        protected List<string> Messages()
        {
            List<AutomationElement> labels = Ui.FindByPrefix(this.C("pnlMessageArea"), "msg");
            return labels
                .OrderBy(l => l.BoundingRectangle.Y)
                .Select(l =>
                {
                    string id = l.Properties.AutomationId.ValueOrDefault ?? "";
                    string kind = id.StartsWith("msgError", StringComparison.Ordinal) ? "エラー"
                        : id.StartsWith("msgWarning", StringComparison.Ordinal) ? "警告"
                        : id.StartsWith("msgInfo", StringComparison.Ordinal) ? "情報" : "?" + id;
                    return kind + "：" + Ui.Text(l);
                }).ToList();
        }

        protected static string Msg(string kind, string text) { return kind + "：" + text; }

        protected string FieldError(bool from) { return this.T(from ? "lblOrderDateFromError" : "lblOrderDateToError"); }

        protected string PageNo() { return this.T("txtPageNo"); }

        /// <summary>先頭・前・次・末尾の活性（'1' = 活性）</summary>
        protected string Pager()
        {
            return new string(new[] { "btnPageFirst", "btnPagePrev", "btnPageNext", "btnPageLast" }
                .Select(id => this.IsEnabled(id) ? '1' : '0').ToArray());
        }

        protected static string TotalText(int n) { return "全 " + n + " 件"; }

        protected static string PageInfoText(int p, int m) { return p + " / " + m + " ページ"; }

        protected static List<string> Ids(IEnumerable<int> ids) { return ids.Select(i => i.ToString(CultureInfo.InvariantCulture)).ToList(); }

        protected static string Id(int id) { return id.ToString(CultureInfo.InvariantCulture); }

        // ---------------------------------------------------------------- 待ち

        /// <summary>期待する状態になるのを、条件で待つ（上限 10 秒）。固定の時間は待たない</summary>
        protected void Eventually<T>(Func<T> actual, Constraint expected, string message = null)
        {
            Assert.That(() => actual(), expected.After(10000, 100), message);
        }

        // ---------------------------------------------------------------- 操作

        /// <summary>
        /// 操作を行う。サーバを呼ぶ操作（call = true）は、操作の前の中継の完了件数 n から n + 1 になるのを待つ（テスト仕様 1.5）。
        /// 終わりに、予期しないダイアログが出ていないことを確かめる。
        /// </summary>
        protected void Act(Action op, bool call = true)
        {
            int n = this.Proxy.Completed;
            op();
            if (call) Assert.That(() => this.Proxy.Completed, Is.GreaterThanOrEqualTo(n + 1).After(10000, 100), "中継の完了件数が増えない（サーバが呼ばれていない）");
            this.app.AssertNoDialog();
        }

        protected void Press(string id, bool call = true)
        {
            AutomationElement e = this.C(id);
            this.Act(() => Ui.Invoke(e), call);
        }

        protected void Search(bool call = true) { this.Press("btnMain1", call); }
        protected void NextPage() { this.Press("btnPageNext"); }
        protected void PrevPage() { this.Press("btnPagePrev"); }
        protected void FirstPage() { this.Press("btnPageFirst"); }
        protected void LastPage() { this.Press("btnPageLast"); }
        protected void Clear() { this.Press("btnClear"); }

        protected void SelectCombo(string id, string text)
        {
            AutomationElement e = this.C(id);
            Ui.ComboSelect(e, text);
            this.Eventually(() => Ui.ComboSelected(this.C(id)), Is.EqualTo(text), "選べない：" + id);
        }

        protected void SelectCustomer(string customerId) { this.SelectCombo("ddlCustomer", this.data.CustomerNames[customerId]); }
        protected void SelectEmployee(string last, string first) { this.SelectCombo("ddlEmployee", last + " " + first); }
        protected void SelectStatus(string text) { this.SelectCombo("ddlShippedStatus", text); }

        protected void SetText(string id, string value)
        {
            AutomationElement e = this.C(id);
            Ui.SetText(e, value);
            Assert.That(Ui.Text(this.C(id)), Is.EqualTo(value), "値が入らない：" + id);
        }

        protected void SetFrom(string v) { this.SetText("txtOrderDateFrom", v); }
        protected void SetTo(string v) { this.SetText("txtOrderDateTo", v); }

        /// <summary>見出しの表示名（列の見出し。UIA では列の Name が読めないので、表示名で見つける）</summary>
        protected static readonly Dictionary<string, string> HeaderText = new Dictionary<string, string>
        {
            { "OrderID", "受注 ID" }, { "CustomerName", "顧客名" }, { "EmployeeName", "担当者名" }, { "OrderDate", "受注日" },
            { "RequiredDate", "要求納期" }, { "ShippedDate", "出荷日" }, { "ShipperName", "配送業者" },
            { "TotalAmount", "合計金額" }, { "Status", "状況" }, { "Ship", "操作" },
        };

        protected AutomationElement Header(string key)
        {
            foreach (AutomationElement h in Ui.GridHeaderElements(this.C("dgvOrderList")))
            {
                string id = null;
                try { id = h.Properties.AutomationId.ValueOrDefault; } catch (Exception) { }
                if (id == "col" + key) return h;
                if ((h.Properties.Name.ValueOrDefault ?? "") == HeaderText[key]) return h;
            }
            Assert.Fail("要素が無い：見出し col" + key);
            return null;
        }

        /// <summary>見出しを押す返事を押す前に用意する（位置はサーバの呼び出しの前に読む）</summary>
        protected Action HeaderPress(string key)
        {
            IntPtr grid = Ui.Hwnd(this.C("dgvOrderList"));
            Rectangle r = this.Header(key).BoundingRectangle;
            return () => Ui.PostClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
        }

        /// <summary>
        /// ボタンを、メッセージ（WM_LBUTTONDOWN・WM_LBUTTONUP。実際のクリックと同じメッセージがメッセージ ループを通る）で押す返事を用意する
        /// （非活性なら届かない。UI が塞がっていても積まれる。1.8 の実測）。位置は、ボタンの BoundingRectangle の中心なので、位置が読めない・
        /// 画面の外のときは、「押せない」で落とす（押下が届かず、別の形〔確認ダイアログの待ちの時間切れ〕で落ちて原因が見えなくならないように。
        /// OrdTfHiddenBtnCase5 のテスト仕様 14 章）
        /// </summary>
        protected Action ButtonPress(string id)
        {
            AutomationElement b = this.C(id);
            IntPtr h = Ui.Hwnd(b);
            Rectangle r = b.BoundingRectangle;
            Assert.That(r.IsEmpty || r.Width <= 0 || r.Height <= 0 || b.Properties.IsOffscreen.ValueOrDefault, Is.False, "押せない：" + id + " の位置が読めない（矩形が空か、画面の外）");
            return () => Ui.PostClick(h, new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
        }

        /// <summary>見出しを押す（サーバを呼ぶ。呼ばない見出しは call = false）</summary>
        protected void ClickHeader(string key, bool call = true)
        {
            Action press = this.HeaderPress(key);
            this.Act(press, call);
        }

        /// <summary>ページ番号を入れて Enter（仕様が Enter を決めている。メッセージ ループを通す）</summary>
        protected void EnterPageNo(string value, bool call = true)
        {
            this.SetText("txtPageNo", value);
            IntPtr h = Ui.Hwnd(this.C("txtPageNo"));
            this.Act(() => Ui.PostEnter(h), call);
        }

        protected Action EnterPress(string value)
        {
            this.SetText("txtPageNo", value);
            IntPtr h = Ui.Hwnd(this.C("txtPageNo"));
            return () => Ui.PostEnter(h);
        }

        // ---------------------------------------------------------------- 期待（待ちつき）

        protected void ExpectView(string pageInfo, int pageNo, string pager, string total)
        {
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(pageInfo), "lblPageInfo");
            this.Eventually(() => this.PageNo(), Is.EqualTo(Id(pageNo)), "txtPageNo");
            if (pager != null) this.Eventually(() => this.Pager(), Is.EqualTo(pager), "ページ移動のボタンの活性（先頭・前・次・末尾）");
            if (total != null) this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(total), "lblTotalCount");
        }

        /// <summary>行の数と先頭の受注 ID</summary>
        protected void ExpectHead(int count, int firstId)
        {
            this.Eventually(() => { List<string> l = this.OrderIds(); return l.Count + "|" + (l.Count > 0 ? l[0] : ""); },
                Is.EqualTo(count + "|" + Id(firstId)), "一覧の行数|先頭の受注 ID");
        }

        protected void ExpectRows(IEnumerable<int> expected)
        {
            this.Eventually(() => this.OrderIds(), Is.EqualTo(Ids(expected)), "一覧の受注 ID の並び");
        }

        protected void ExpectMessages(params string[] expected)
        {
            this.Eventually(() => this.Messages(), Is.EqualTo(expected.ToList()), "Messages()");
        }

        protected void ExpectFieldErrors(string from, string to)
        {
            this.Eventually(() => this.FieldError(true), Is.EqualTo(from), "lblOrderDateFromError");
            this.Eventually(() => this.FieldError(false), Is.EqualTo(to), "lblOrderDateToError");
        }

        /// <summary>5 つの入力が初期の状態</summary>
        protected void ExpectInitialInputs()
        {
            this.Eventually(() => Ui.ComboSelected(this.C("ddlCustomer")), Is.EqualTo(""), "ddlCustomer");
            this.Eventually(() => Ui.ComboSelected(this.C("ddlEmployee")), Is.EqualTo(""), "ddlEmployee");
            this.Eventually(() => this.T("txtOrderDateFrom"), Is.EqualTo(""), "txtOrderDateFrom");
            this.Eventually(() => this.T("txtOrderDateTo"), Is.EqualTo(""), "txtOrderDateTo");
            this.Eventually(() => Ui.ComboSelected(this.C("ddlShippedStatus")), Is.EqualTo("すべて"), "ddlShippedStatus");
        }

        // ---------------------------------------------------------------- 基準 b（条件なしの初期表示）

        protected sealed class Baseline
        {
            public List<string> Ids;
            public string Total;
            public string PageInfo;
        }

        protected Baseline ReadBaseline()
        {
            this.Eventually(() => this.OrderIds().Count, Is.EqualTo(20), "初期表示の行数");
            return new Baseline { Ids = this.OrderIds(), Total = this.T("lblTotalCount"), PageInfo = this.T("lblPageInfo") };
        }

        protected void ExpectBaseline(Baseline b)
        {
            this.Eventually(() => this.T("lblTotalCount"), Is.EqualTo(b.Total), "lblTotalCount（基準 b）");
            this.Eventually(() => this.T("lblPageInfo"), Is.EqualTo(b.PageInfo), "lblPageInfo（基準 b）");
            this.Eventually(() => this.OrderIds(), Is.EqualTo(b.Ids), "一覧（基準 b）");
            this.Eventually(() => this.PageNo(), Is.EqualTo("1"), "txtPageNo（基準 b）");
        }

        /// <summary>基準 b のページ情報の総ページ数 m（"1 / m ページ"）</summary>
        protected static int TotalPagesOf(Baseline b)
        {
            Match m = Regex.Match(b.PageInfo, @"^1 / (\d+) ページ$");
            Assert.That(m.Success, Is.True, "基準 b の lblPageInfo が読めない：" + b.PageInfo);
            return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- 違反を入れて検索（検証エラー。サーバを呼ばない）

        /// <summary>検証エラーを起こす。種類：前後関係＝開始 2197/03/11・終了 2197/03/10／形式＝開始に abc／両方＝開始 abc・終了 2197-01-05</summary>
        protected void Violate(string kind)
        {
            switch (kind)
            {
                case "前後関係":
                    this.SetFrom("2197/03/11"); this.SetTo("2197/03/10"); this.Search(false);
                    this.ExpectMessages(Msg(Err, MsgRelation));
                    break;
                case "形式":
                    this.SetFrom("abc"); this.Search(false);
                    this.Eventually(() => this.FieldError(true), Is.EqualTo(MsgFormat), "lblOrderDateFromError");
                    break;
                case "両方":
                    this.SetFrom("abc"); this.SetTo("2197-01-05"); this.Search(false);
                    this.Eventually(() => this.FieldError(true), Is.EqualTo(MsgFormat), "lblOrderDateFromError");
                    this.Eventually(() => this.FieldError(false), Is.EqualTo(MsgFormat), "lblOrderDateToError");
                    break;
                default: throw new ArgumentException(kind);
            }
        }

        // ---------------------------------------------------------------- ACCESS ログの読み（OrdTfHiddenBtnCase5 のテスト仕様 1.3・2 章。HB 系だけが使う）

        /// <summary>ACCESS ログの目印（ファイルの名前と、その時の長さ）</summary>
        protected struct AccessMark { public string Path; public long Length; }

        /// <summary>ACCESS ログの 1 行（<c>-----&gt;</c> 開始・<c>&lt;-----</c> 終了）。Numeric は、終了の行の末尾が「実行時間,CPU 時間」（成功の形）</summary>
        protected sealed class AccessEntry
        {
            public string Arrow, Screen, Control, Line;
            public bool IsError { get { return this.Line.Contains("[ERROR]"); } }
            public bool Numeric { get { return Regex.IsMatch(this.Line, @"<-----,[^,]+,[^,]+,\d+,\d+\s*$"); } }
        }

        private static readonly Regex AccessRe = new Regex(@",(?<arrow>----->|<-----),(?<screen>[^,]+),(?<ctl>btn[^,\s]*)", RegexOptions.Compiled);

        /// <summary>各画面の見える（隠しでない）ボタンの名前（テスト仕様 1.3）。これ以外の <c>btn…</c> は、隠しボタンの行として数える</summary>
        protected static readonly string[] VisibleButtons =
        {
            "btnMain1", "btnMain2", "btnMain3", "btnMain4", "btnMain5", "btnClear", "btnNew", "btnPageFirst", "btnPagePrev", "btnPageNext", "btnPageLast",
            "btnEdit", "btnBack", "btnAddLine", "btnCancel", "btnShip", "btnClose",
        };

        private static string AccessLogPath()
        {
            return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(E2EFixture.ClientExe), "ACCESS_2CS." + DateTime.Now.ToString("yyyy-MM-dd") + ".log");
        }

        /// <summary>クライアントを動かしたまま読む（log4net が書いているので FileShare.ReadWrite）。長さは開いたストリームから取る</summary>
        private static FileStream OpenAccessLog(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }

        protected AccessMark AccessLogMark()
        {
            string p = AccessLogPath();
            long len = 0;
            if (File.Exists(p)) using (FileStream fs = OpenAccessLog(p)) len = fs.Length;
            return new AccessMark { Path = p, Length = len };
        }

        /// <summary>目印の後に増えた行（ASCII の部分だけ読む。日本語の記号は ANSI で書かれて文字化けするので ISO-8859-1 で読む）。日付が替わっていたら Inconclusive</summary>
        protected List<AccessEntry> AccessLogSince(AccessMark mark)
        {
            List<AccessEntry> list = new List<AccessEntry>();
            if (AccessLogPath() != mark.Path) Assert.Inconclusive("ACCESS ログのファイルが日付で替わった（0 時をまたいだ）");
            if (!File.Exists(mark.Path)) return list;
            string text;
            using (FileStream fs = OpenAccessLog(mark.Path))
            {
                if (fs.Length <= mark.Length) return list;
                fs.Seek(mark.Length, SeekOrigin.Begin);
                byte[] buf = new byte[fs.Length - mark.Length];
                int n = 0;
                while (n < buf.Length) { int r = fs.Read(buf, n, buf.Length - n); if (r <= 0) break; n += r; }
                text = Encoding.GetEncoding("ISO-8859-1").GetString(buf, 0, n);
            }
            foreach (string line in text.Split('\n'))
            {
                Match m = AccessRe.Match(line);
                if (!m.Success) continue;
                list.Add(new AccessEntry { Arrow = m.Groups["arrow"].Value, Screen = m.Groups["screen"].Value, Control = m.Groups["ctl"].Value, Line = line });
            }
            return list;
        }

        /// <summary>目印の後の、画面 screen・矢印 arrow・コントロール名が ctl を満たす行</summary>
        protected List<AccessEntry> AccessLines(AccessMark mark, string screen, string arrow, Func<string, bool> ctl)
        {
            return this.AccessLogSince(mark).Where(e => e.Screen == screen && e.Arrow == arrow && ctl(e.Control)).ToList();
        }

        /// <summary>目印の後の ACCESS ログの生の行（<c>Form_Load</c> の行は <c>btn</c> で始まらないので AccessLogSince が拾わない。基盤は成功のとき 1 行、失敗のとき <c>[ERROR]</c> の <c>&lt;-----</c> の形で出す。テスト仕様 M10）</summary>
        protected List<string> AccessRawSince(AccessMark mark)
        {
            List<string> list = new List<string>();
            if (AccessLogPath() != mark.Path || !File.Exists(mark.Path)) return list;
            string text;
            using (FileStream fs = OpenAccessLog(mark.Path))
            {
                if (fs.Length <= mark.Length) return list;
                fs.Seek(mark.Length, SeekOrigin.Begin);
                byte[] buf = new byte[fs.Length - mark.Length];
                int n = 0;
                while (n < buf.Length) { int r = fs.Read(buf, n, buf.Length - n); if (r <= 0) break; n += r; }
                text = Encoding.GetEncoding("ISO-8859-1").GetString(buf, 0, n);
            }
            list.AddRange(text.Split('\n'));
            return list;
        }

        /// <summary>画面 screen の <c>Form_Load</c> の <c>[ERROR]</c> の終了の行（<c>&lt;-----</c>）の数</summary>
        protected int FormLoadErrors(AccessMark mark, string screen)
        {
            return this.AccessRawSince(mark).Count(l => l.Contains("[ERROR]") && l.Contains(",<-----," + screen + ",Form_Load"));
        }

        protected static bool IsHiddenButton(string control) { return Array.IndexOf(VisibleButtons, control) < 0; }

        /// <summary>
        /// 成功の道の確かめ（HB1〜HB5 の共通の期待）：同じコントロール名の <c>&lt;-----</c>（成功の形）の行が出るまで待ち、その時点で、
        /// 開始（<c>-----&gt;</c>）と終了（<c>&lt;-----</c>）が、隠しボタンの名前で 1 行以上ある
        /// </summary>
        protected void ExpectHiddenButtonRows(AccessMark mark, string screen)
        {
            Assert.That(() => this.AccessLines(mark, screen, "<-----", IsHiddenButton).Count(e => e.Numeric), Is.GreaterThanOrEqualTo(1).After(10000, 100),
                "ACCESS ログに、隠しボタンの終了の行（<-----," + screen + ",btn…,実行時間,CPU 時間）が出ない");
            List<AccessEntry> ends = this.AccessLines(mark, screen, "<-----", IsHiddenButton).Where(e => e.Numeric).ToList();
            List<AccessEntry> starts = this.AccessLines(mark, screen, "----->", IsHiddenButton);
            Assert.That(starts.Count(s => ends.Any(e => e.Control == s.Control)), Is.GreaterThanOrEqualTo(1),
                "ACCESS ログに、同じ隠しボタンの開始の行（----->," + screen + ",btn…）が無い");
        }

        // ---------------------------------------------------------------- データ

        protected string NewCustomerK() { return this.data.NewCustomer('K'); }

        /// <summary>要求納期データ（45 件。W-3・W-6〜W-8・P-5）：i 番目の受注日 = 2197/01/01 + i 日、要求納期 = 2197/03/01 + ((7i+3) mod 45) 日</summary>
        protected List<int> NewRequiredData(string k)
        {
            List<int> ids = new List<int>();
            for (int i = 1; i <= 45; i++)
            {
                ids.Add(this.data.NewOrder(customerId: k, orderDate: Start2197.AddDays(i),
                    requiredDate: new DateTime(2197, 3, 1).AddDays((7 * i + 3) % 45)));
            }
            return ids;
        }

        /// <summary>要求納期の降順に並べた受注 ID（D）。ids は i = 1〜45 の順</summary>
        protected static List<int> RequiredDesc(List<int> ids)
        {
            return Enumerable.Range(1, 45).OrderByDescending(i => (7 * i + 3) % 45).Select(i => ids[i - 1]).ToList();
        }

        /// <summary>受注日の降順（既定の並び）の i = 1..n の列の、ページ p（1 から）</summary>
        protected static List<int> DefaultPage(List<int> ids, int p)
        {
            return Enumerable.Reverse(ids).Skip((p - 1) * 20).Take(20).ToList();
        }
    }
}
