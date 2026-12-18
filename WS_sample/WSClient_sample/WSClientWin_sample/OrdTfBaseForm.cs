//**********************************************************************************
//* ３層型 サンプル アプリ（受注一覧）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfBaseForm
//* クラス日本語名  ：受注管理の画面の共通レイアウト（BaseForm）
//*
//* 作成日時        ：2026/12/10
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/10  実装役            新規作成（規約「WindowsForms」：フッタの 5 つのメインボタン、
//*                                画面端のサービス論理名のドロップダウン、共通メッセージ領域）
//*  2026/12/18  実装役            隠しボタン（AddHiddenButton）を足した：B層を呼ぶ標準のイベントを、隠しボタンの DoClick() で
//*                                フレームワークの結線に載せる（規約 36 回目の決定 7。OrdTfHiddenBtnCase5）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using WSIFType_sample;

using Touryo.Infrastructure.Business.RichClient.Presentation;
using Touryo.Infrastructure.Framework.RichClient.Presentation;
using Touryo.Infrastructure.Framework.Transmission;
using Touryo.Infrastructure.Public.Util;

namespace WSClientWin_sample
{
    /// <summary>ドロップダウンの項目（表示の文字と値）</summary>
    public class OrdTfComboItem
    {
        /// <summary>表示の文字</summary>
        public readonly string Name;

        /// <summary>値</summary>
        public readonly string Value;

        /// <summary>コンストラクタ</summary>
        /// <param name="name">表示の文字</param>
        /// <param name="value">値</param>
        public OrdTfComboItem(string name, string value)
        {
            this.Name = name;
            this.Value = value;
        }

        /// <summary>ドロップダウンに表示される文字</summary>
        public override string ToString()
        {
            return this.Name;
        }
    }

    /// <summary>共通メッセージ領域の行の種類</summary>
    public enum OrdTfMessageKind
    {
        /// <summary>エラー</summary>
        Error,
        /// <summary>警告</summary>
        Warning,
        /// <summary>情報</summary>
        Info
    }

    /// <summary>
    /// 受注管理の画面の共通レイアウト（MyBaseControllerWin を継承した BaseForm）。
    /// 上から、画面端のサービス論理名のドロップダウン、共通メッセージ領域、各画面の内容（pnlContent）、フッタのメインボタン（5 つ）。
    /// </summary>
    public class OrdTfBaseForm : MyBaseControllerWin
    {
        #region フィールド

        /// <summary>サービス論理名のドロップダウンを置く領域（画面の上端）</summary>
        protected readonly Panel pnlTransmission = new Panel();

        /// <summary>サービス論理名のドロップダウン（規約「WindowsForms」：画面端）。DropDownList（項目は OrdTfComboItem）</summary>
        protected readonly ComboBox ddlTransmission = new ComboBox();

        /// <summary>共通メッセージ領域（1 行 1 つの Label。種類は Label の Name の接頭辞）</summary>
        protected readonly Panel pnlMessageArea = new Panel();

        /// <summary>各画面の内容を置く領域</summary>
        protected readonly Panel pnlContent = new Panel();

        /// <summary>フッタ</summary>
        protected readonly Panel pnlFooter = new Panel();

        /// <summary>メインボタン（btnMain1 〜 btnMain5）</summary>
        protected readonly Button[] btnMains = new Button[5];

        /// <summary>サーバの呼び出しの最中か（多重クリックの抑止）</summary>
        private bool busy = false;

        /// <summary>サーバの呼び出しの最中か（呼び出しの間に積まれた操作を、ハンドラの入口で捨てるときに読む）</summary>
        protected bool IsBusy { get { return this.busy; } }

        /// <summary>共通メッセージ領域の高さ（3 行分）</summary>
        private const int MessageAreaHeight = 64;

        /// <summary>共通メッセージ領域の 1 行の高さ</summary>
        private const int MessageLineHeight = 20;

        #endregion

        #region 初期処理

        /// <summary>コンストラクタ（接頭辞 btn のボタンは、フレームワークが Load で結線するので、ここで作る）</summary>
        public OrdTfBaseForm()
        {
            this.SuspendLayout();

            this.ClientSize = new Size(1000, 760);
            this.StartPosition = FormStartPosition.CenterScreen;

            // 画面の内容（Dock = Fill は、最後に配置されるよう最初に足す）
            this.pnlContent.Name = "pnlContent";
            this.pnlContent.Dock = DockStyle.Fill;
            this.Controls.Add(this.pnlContent);

            // フッタ
            this.pnlFooter.Name = "pnlFooter";
            this.pnlFooter.Dock = DockStyle.Bottom;
            this.pnlFooter.Height = 40;
            for (int i = 0; i < this.btnMains.Length; i++)
            {
                Button b = new Button();
                b.Name = "btnMain" + (i + 1);
                b.Text = "ボタン" + (i + 1);
                b.Enabled = false;   // 不要なボタンは disable（規約「画面共通」）。各画面の初期処理で、必要なものを有効にする
                b.SetBounds(10 + i * 130, 6, 120, 28);
                this.btnMains[i] = b;
                this.pnlFooter.Controls.Add(b);
            }
            this.Controls.Add(this.pnlFooter);

            // 共通メッセージ領域（画面の上部）
            this.pnlMessageArea.Name = "pnlMessageArea";
            this.pnlMessageArea.Dock = DockStyle.Top;
            this.pnlMessageArea.Height = MessageAreaHeight;
            this.Controls.Add(this.pnlMessageArea);

            // 画面端のサービス論理名のドロップダウン（フッタの外）
            this.pnlTransmission.Name = "pnlTransmission";
            this.pnlTransmission.Dock = DockStyle.Top;
            this.pnlTransmission.Height = 30;
            this.ddlTransmission.Name = "ddlTransmission";
            this.ddlTransmission.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ddlTransmission.Dock = DockStyle.Right;
            this.ddlTransmission.Width = 320;
            this.pnlTransmission.Controls.Add(this.ddlTransmission);
            this.Controls.Add(this.pnlTransmission);

            this.ResumeLayout(false);
        }

        #endregion

        #region サービス論理名

        /// <summary>選択中のサービス論理名（通信制御の論理名）</summary>
        protected string LogicalName
        {
            get
            {
                OrdTfComboItem item = this.ddlTransmission.SelectedItem as OrdTfComboItem;
                return item == null ? "" : item.Value;
            }
        }

        /// <summary>サービス論理名の項目を足す</summary>
        /// <param name="name">表示の文字</param>
        /// <param name="value">サービス論理名</param>
        protected void AddTransmission(string name, string value)
        {
            this.ddlTransmission.Items.Add(new OrdTfComboItem(name, value));
        }

        /// <summary>サービス論理名を選ぶ（無ければ先頭）</summary>
        /// <param name="value">サービス論理名</param>
        protected void SelectTransmission(string value)
        {
            int index = 0;
            for (int i = 0; i < this.ddlTransmission.Items.Count; i++)
            {
                if (((OrdTfComboItem)this.ddlTransmission.Items[i]).Value == value) { index = i; break; }
            }
            if (this.ddlTransmission.Items.Count > 0) this.ddlTransmission.SelectedIndex = index;
        }

        /// <summary>
        /// サービス論理名のドロップダウンを初期化する：項目を足し、保持した選択（決定 7。無ければ起動の構成の既定）を選び、
        /// 選択が変わったら保持する（画面を替えても同じ論理名で呼ぶ）。
        /// </summary>
        protected void InitTransmission()
        {
            this.AddTransmission("InProcess呼出（受注一覧）", "ordTfInProcess");
            this.AddTransmission("ASP.NET WebAPI呼出（E2E 中継）", "ordTfWebApi");
            this.SelectTransmission(OrdTfState.Transmission ?? GetDefaultTransmission());
            this.ddlTransmission.SelectedIndexChanged += delegate { OrdTfState.Transmission = this.LogicalName; };
        }

        /// <summary>起動の構成から、既定のサービス論理名を求める（環境変数 OrdTfDefaultTransmission → app.config → ordTfInProcess）</summary>
        private static string GetDefaultTransmission()
        {
            string name = Environment.GetEnvironmentVariable("OrdTfDefaultTransmission");
            if (string.IsNullOrEmpty(name))
            {
                try { name = GetConfigParameter.GetConfigValue("OrdTfDefaultTransmission"); }
                catch (Exception) { name = null; }
            }
            return string.IsNullOrEmpty(name) ? "ordTfInProcess" : name;
        }

        /// <summary>B層（OrdTfBusiness）を、選択中のサービス論理名で同期的に呼ぶ（3 層 C/S。分離レベルはサーバ側で決まる）</summary>
        /// <param name="pv">引数クラス</param>
        /// <returns>戻り値クラス</returns>
        protected OrdTfReturnValue CallBusiness(OrdTfParameterValue pv)
        {
            CallController callCtrl = string.IsNullOrEmpty(Program.AccessToken)
                ? new CallController(MyBaseControllerWin.UserInfo)
                : new CallController(Program.AccessToken);
            return (OrdTfReturnValue)callCtrl.Invoke(this.LogicalName, pv);
        }

        #endregion

        #region 隠しボタン（B層を呼ぶ標準のイベントを、フレームワークの結線に載せる）

        /// <summary>
        /// 隠しボタンを足す（規約「WindowsForms」36 回目の決定 7・スキル opentouryo-layer-p-winforms-event）。
        /// 標準の .NET のイベント（DataGridView のセル・見出しの押下、TextBox の KeyDown、ComboBox の選択など。自動結線の対象外）から B層を呼ぶときは、
        /// 標準のイベントで判定（多重・同じ値・検証）と、行の識別のフィールドへの設定だけを行い、この隠しボタンの DoClick() で
        /// UOC_（隠しボタンの名前）_Click に渡す。B層の呼び出しは UOC の中で行う（UOC_ABEND とアクセスログを通る）。
        /// <b>コンストラクタで呼ぶ</b>（接頭辞 btn の結線の走査は Form_Load で 1 回きり。UOC_FormInit で足すと結線されない）。
        /// 名前は btn で始める（FxPrefixOfButton）。HiddenButton は利用者に見えず（Visible = false）、タブで止まらない。
        /// </summary>
        /// <param name="name">隠しボタンの名前（btn で始める）</param>
        /// <returns>足した隠しボタン</returns>
        protected HiddenButton AddHiddenButton(string name)
        {
            HiddenButton b = new HiddenButton();
            b.Name = name;
            b.TabStop = false;
            b.Visible = false;
            this.Controls.Add(b);
            return b;
        }

        #endregion

        #region 共通メッセージ領域

        /// <summary>
        /// 共通メッセージ領域の行を置き換える。1 行 1 つの Label で、Name は 種類の接頭辞（msgError・msgWarning・msgInfo）+ 連番
        /// </summary>
        /// <param name="messages">（種類, 文言）の並び（呼び出し側が、エラー → 警告 → 情報の順に並べる）</param>
        protected void SetMessages(List<KeyValuePair<OrdTfMessageKind, string>> messages)
        {
            // 前の行を消す（消した Label は UIA の木からも消える）
            List<Control> old = new List<Control>();
            foreach (Control c in this.pnlMessageArea.Controls) old.Add(c);
            foreach (Control c in old) { this.pnlMessageArea.Controls.Remove(c); c.Dispose(); }

            // エラー → 警告 → 情報の順に並べる（同じ種類の中は、渡された順のまま）
            messages = messages.OrderBy(m => (int)m.Key).ToList();

            for (int i = 0; i < messages.Count; i++)
            {
                string prefix;
                Color color;
                switch (messages[i].Key)
                {
                    case OrdTfMessageKind.Error: prefix = "msgError"; color = Color.Firebrick; break;
                    case OrdTfMessageKind.Warning: prefix = "msgWarning"; color = Color.DarkOrange; break;
                    default: prefix = "msgInfo"; color = Color.RoyalBlue; break;
                }

                Label label = new Label();
                label.Name = prefix + (i + 1);
                label.Text = messages[i].Value;
                label.ForeColor = color;
                label.AutoSize = true;
                label.Location = new Point(6, 2 + i * MessageLineHeight);
                this.pnlMessageArea.Controls.Add(label);
            }
        }

        #endregion

        #region 多重クリックの抑止

        /// <summary>
        /// サーバを呼ぶ処理を、1 度に 1 つだけ実行する（サーバの呼び出しの間の 2 回目の操作を送らない）。
        /// 同期呼び出しの間に積まれた操作は、呼び出しが終わった後に処理されるので、旗を戻す前に処理して捨てる。
        /// 旗は例外のときも必ず戻す。
        /// </summary>
        /// <param name="action">サーバを呼ぶ処理</param>
        protected void RunGuarded(Action action)
        {
            if (this.busy) return;

            this.busy = true;
            try
            {
                action();
            }
            finally
            {
                // 呼び出しの間に積まれた操作を、旗が立っている間に処理して捨てる（action の例外のときも）。DoEvents の例外で旗が戻らないことが無いようにする
                try { Application.DoEvents(); } catch (Exception) { }
                this.busy = false;
            }
        }

        #endregion
    }
}
