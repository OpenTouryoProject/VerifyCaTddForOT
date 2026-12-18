//**********************************************************************************
//* ３層型 サンプル アプリ（受注一覧）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfList
//* クラス日本語名  ：受注一覧（SC-ORD-01）
//*
//* 作成日時        ：2026/12/10
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/10  段 2              新規（Red の土台。要素なし）
//*  2026/12/10  実装役            受注一覧を実装（EV-ORD-101〜105。検索・ページ移動・ページ番号の入力・並べ替え・条件クリア・共通メッセージ領域）
//*  2026/12/18  実装役            B層を呼ぶ標準のイベント（見出し・受注 ID の押下・ページ番号の Enter）を、隠しボタンの DoClick() 経由でフレームワークの
//*                                結線に載せた（規約 36 回目の決定 7。OrdTfHiddenBtnCase5。UOC_ABEND・アクセスログを通る）
//*  2026/12/18  実装役            操作列（出荷更新・出荷変更。SC-ORD-01-B04）と、出荷ダイアログを開く隠しボタン・閉じた後の再検索を足した（EV-ORD-108。
//*                                規約 38 回目の決定 2）。10 列目を見せるため窓を広げた（列 0〜8 の幅は変えない）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Windows.Forms;

using WSIFType_sample;
using WSServer_sample.Business;

using Touryo.Infrastructure.Business.RichClient.Presentation;
using Touryo.Infrastructure.Framework.RichClient.Presentation;
using Touryo.Infrastructure.Framework.Transmission;
using Touryo.Infrastructure.Public.Util;

namespace WSClientWin_sample
{
    /// <summary>
    /// 受注一覧（SC-ORD-01）。
    /// B層（OrdTfBusiness）はサービス論理名（ddlTransmission）で呼ぶ（3 層 C/S の同期呼び出し。分離レベルはサーバ側で決まる）
    /// </summary>
    public class OrdTfList : OrdTfBaseForm
    {
        #region 定数

        /// <summary>0 件の知らせ（EV-ORD-101 手順 7。エラーとしない）</summary>
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>出荷状況の選択肢（固定値。SC-ORD-01-I05）</summary>
        private static readonly string[] StatusValues = { "すべて", "未出荷", "出荷済", "納期遅延" };

        /// <summary>並べ替えられる列のキー（SC-ORD-01-I06 の列の表の「並べ替え」が「可」の 7 列。B層の許可リストと同じ）</summary>
        private static readonly string[] SortableColumns =
            { "OrderID", "CustomerName", "EmployeeName", "OrderDate", "RequiredDate", "ShippedDate", "ShipperName" };

        /// <summary>一覧の列（キー、見出しの文字、幅、右寄せか）</summary>
        private static readonly object[][] Columns =
        {
            new object[] { "OrderID", "受注 ID", 70, true },
            new object[] { "CustomerName", "顧客名", 170, false },
            new object[] { "EmployeeName", "担当者名", 120, false },
            new object[] { "OrderDate", "受注日", 90, false },
            new object[] { "RequiredDate", "要求納期", 90, false },
            new object[] { "ShippedDate", "出荷日", 90, false },
            new object[] { "ShipperName", "配送業者", 130, false },
            new object[] { "TotalAmount", "合計金額", 110, true },
            new object[] { "Status", "状況", 80, false },
        };

        /// <summary>納期遅延の行の強調の背景色（決定 4）</summary>
        private static readonly Color LateColor = Color.FromArgb(255, 182, 193);

        #endregion

        #region フィールド

        // 検索条件
        private readonly Panel pnlSearch = new Panel();
        private readonly ComboBox ddlCustomer = new ComboBox();
        private readonly ComboBox ddlEmployee = new ComboBox();
        private readonly TextBox txtOrderDateFrom = new TextBox();
        private readonly TextBox txtOrderDateTo = new TextBox();
        private readonly Label lblOrderDateFromError = new Label();
        private readonly Label lblOrderDateToError = new Label();
        private readonly ComboBox ddlShippedStatus = new ComboBox();
        private readonly Button btnClear = new Button();
        private readonly Button btnNew = new Button();

        // 一覧・ページ移動
        private readonly DataGridView dgvOrderList = new DataGridView();
        private readonly Panel pnlPager = new Panel();
        private readonly Button btnPageFirst = new Button();
        private readonly Button btnPagePrev = new Button();
        private readonly TextBox txtPageNo = new TextBox();
        private readonly Button btnPageNext = new Button();
        private readonly Button btnPageLast = new Button();
        private readonly Label lblTotalCount = new Label();
        private readonly Label lblPageInfo = new Label();

        // 保持する一覧の状態（最後に実行した検索の条件・並べ替え・ページ。EV-ORD-102 手順 5・DEC-ORD-04）
        private string pCustomerID = "";
        private string pEmployeeID = "";
        private string pOrderDateFrom = "";
        private string pOrderDateTo = "";
        private string pShippedStatus = StatusValues[0];
        private int pPageNo = 1;
        private int pTotalPages = 1;
        private int headerDownColumn = -1;
        private int headerDownWidth = -1;   // 押した時の列の幅（境界のドラッグで幅が変わったら、並べ替えにしない）
        private string pSortColumn = null;
        private bool pSortDescending = false;

        /// <summary>直前に表示した一覧の総件数（検証エラーのとき、直前の一覧の 0 件の知らせを出し続ける）</summary>
        private int lastTotalCount = 0;

        // 隠しボタン（B層を呼ぶ標準のイベントから DoClick() で UOC に渡す。DoClick() は引数を渡せないので、行の識別はフィールドで受け渡す）
        private HiddenButton btnHdnSort, btnHdnOpenDetail, btnHdnPageNo, btnHdnShip;
        private string pendingSortKey = null;
        private int pendingOrderId = 0;
        private int pendingPageNo = 0;
        private int pendingShipOrderId = 0;

        #endregion

        #region 初期処理

        /// <summary>コンストラクタ（接頭辞 btn のボタンは、フレームワークが Load で結線するので、ここで作る）</summary>
        public OrdTfList()
        {
            this.SuspendLayout();

            this.Name = "OrdTfList";
            this.Text = "受注一覧";
            this.ClientSize = new Size(1100, 760);   // 操作列（10 列目）を見せるため、BaseForm の既定（1000）より広げる。列 0〜8 の幅は変えない

            this.BuildSearchPanel();
            this.BuildPager();
            this.BuildGrid();

            // 隠しボタン（コンストラクタで足す。UOC_FormInit では結線されない。名前は btn で始める）
            this.btnHdnSort = this.AddHiddenButton("btnHdnSort");
            this.btnHdnOpenDetail = this.AddHiddenButton("btnHdnOpenDetail");
            this.btnHdnPageNo = this.AddHiddenButton("btnHdnPageNo");
            this.btnHdnShip = this.AddHiddenButton("btnHdnShip");

            // Dock：Fill（一覧）を先に、後から足すものが先に配置される
            this.pnlContent.Controls.Add(this.dgvOrderList);
            this.pnlContent.Controls.Add(this.pnlPager);
            this.pnlContent.Controls.Add(this.pnlSearch);

            this.ResumeLayout(false);
        }

        /// <summary>検索条件の領域</summary>
        private void BuildSearchPanel()
        {
            this.pnlSearch.Name = "pnlSearch";
            this.pnlSearch.Dock = DockStyle.Top;
            this.pnlSearch.Height = 96;

            this.AddCaption(this.pnlSearch, "顧客", 10, 14);
            this.ddlCustomer.Name = "ddlCustomer";
            this.ddlCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ddlCustomer.SetBounds(70, 10, 260, 24);
            this.pnlSearch.Controls.Add(this.ddlCustomer);

            this.AddCaption(this.pnlSearch, "担当者", 350, 14);
            this.ddlEmployee.Name = "ddlEmployee";
            this.ddlEmployee.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ddlEmployee.SetBounds(410, 10, 200, 24);
            this.pnlSearch.Controls.Add(this.ddlEmployee);

            this.AddCaption(this.pnlSearch, "出荷状況", 630, 14);
            this.ddlShippedStatus.Name = "ddlShippedStatus";
            this.ddlShippedStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ddlShippedStatus.SetBounds(700, 10, 120, 24);
            foreach (string s in StatusValues) this.ddlShippedStatus.Items.Add(new OrdTfComboItem(s, s));
            this.ddlShippedStatus.SelectedIndex = 0;
            this.pnlSearch.Controls.Add(this.ddlShippedStatus);

            this.AddCaption(this.pnlSearch, "受注日", 10, 44);
            this.txtOrderDateFrom.Name = "txtOrderDateFrom";
            this.txtOrderDateFrom.SetBounds(70, 40, 120, 24);
            this.pnlSearch.Controls.Add(this.txtOrderDateFrom);
            this.AddCaption(this.pnlSearch, "〜", 200, 44);
            this.txtOrderDateTo.Name = "txtOrderDateTo";
            this.txtOrderDateTo.SetBounds(225, 40, 120, 24);
            this.pnlSearch.Controls.Add(this.txtOrderDateTo);

            // 項目単位の違反は、該当する入力欄の直下に出す（DEC-CMN-05）。違反が無いときは文字が空
            this.lblOrderDateFromError.Name = "lblOrderDateFromError";
            this.lblOrderDateFromError.ForeColor = Color.Firebrick;
            this.lblOrderDateFromError.AutoSize = false;   // 文字が空でも大きさを持たせる（大きさが 0 だと UIA の木に出ない）
            SetFieldError(this.lblOrderDateFromError, "");
            this.lblOrderDateFromError.SetBounds(70, 68, 270, 20);
            this.pnlSearch.Controls.Add(this.lblOrderDateFromError);

            this.lblOrderDateToError.Name = "lblOrderDateToError";
            this.lblOrderDateToError.ForeColor = Color.Firebrick;
            this.lblOrderDateToError.AutoSize = false;   // 文字が空でも大きさを持たせる（大きさが 0 だと UIA の木に出ない）
            SetFieldError(this.lblOrderDateToError, "");
            this.lblOrderDateToError.SetBounds(360, 68, 270, 20);
            this.pnlSearch.Controls.Add(this.lblOrderDateToError);

            // 条件クリア（入力支援のボタン。メインボタンに含まれない）
            this.btnClear.Name = "btnClear";
            this.btnClear.Text = "条件クリア";
            this.btnClear.SetBounds(860, 8, 110, 28);
            this.pnlSearch.Controls.Add(this.btnClear);

            // 新規登録（SC-ORD-01-B03。一覧の上部。遷移だけのボタンなのでフッタの外。土台：空の登録画面を開くだけ）
            this.btnNew.Name = "btnNew";
            this.btnNew.Text = "新規登録";
            this.btnNew.SetBounds(860, 44, 110, 28);
            this.pnlSearch.Controls.Add(this.btnNew);
        }

        /// <summary>ラベル（キャプション）を足す</summary>
        private void AddCaption(Control parent, string text, int x, int y)
        {
            Label label = new Label();
            label.Name = "lblCaption" + parent.Controls.Count;
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            parent.Controls.Add(label);
        }

        /// <summary>ページ移動の領域（左から 先頭・前・ページ番号・次・末尾）</summary>
        private void BuildPager()
        {
            this.pnlPager.Name = "pnlPager";
            this.pnlPager.Dock = DockStyle.Bottom;
            this.pnlPager.Height = 36;

            this.btnPageFirst.Name = "btnPageFirst";
            this.btnPageFirst.Text = "<<";
            this.btnPageFirst.SetBounds(10, 4, 44, 28);

            this.btnPagePrev.Name = "btnPagePrev";
            this.btnPagePrev.Text = "<";
            this.btnPagePrev.SetBounds(60, 4, 44, 28);

            this.txtPageNo.Name = "txtPageNo";
            this.txtPageNo.TextAlign = HorizontalAlignment.Center;
            this.txtPageNo.SetBounds(110, 7, 60, 24);

            this.btnPageNext.Name = "btnPageNext";
            this.btnPageNext.Text = ">";
            this.btnPageNext.SetBounds(176, 4, 44, 28);

            this.btnPageLast.Name = "btnPageLast";
            this.btnPageLast.Text = ">>";
            this.btnPageLast.SetBounds(226, 4, 44, 28);

            this.lblTotalCount.Name = "lblTotalCount";
            this.lblTotalCount.AutoSize = true;
            this.lblTotalCount.Location = new Point(300, 11);

            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.AutoSize = true;
            this.lblPageInfo.Location = new Point(420, 11);

            this.pnlPager.Controls.Add(this.btnPageFirst);
            this.pnlPager.Controls.Add(this.btnPagePrev);
            this.pnlPager.Controls.Add(this.txtPageNo);
            this.pnlPager.Controls.Add(this.btnPageNext);
            this.pnlPager.Controls.Add(this.btnPageLast);
            this.pnlPager.Controls.Add(this.lblTotalCount);
            this.pnlPager.Controls.Add(this.lblPageInfo);

            // ページ番号の Enter（DEC-CMN-08）。検索の既定ボタンは置かない（Enter が検索に取られない）
            this.txtPageNo.KeyDown += this.txtPageNo_KeyDown;
        }

        /// <summary>一覧（表示のみ。並べ替えは基盤の既定でなく、見出しの選択でサーバの検索を呼ぶ）</summary>
        private void BuildGrid()
        {
            this.dgvOrderList.Name = "dgvOrderList";
            this.dgvOrderList.Dock = DockStyle.Fill;
            this.dgvOrderList.ReadOnly = true;
            this.dgvOrderList.AllowUserToAddRows = false;
            this.dgvOrderList.AllowUserToDeleteRows = false;
            this.dgvOrderList.AllowUserToResizeRows = false;
            this.dgvOrderList.RowHeadersVisible = false;
            this.dgvOrderList.AutoGenerateColumns = false;
            this.dgvOrderList.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvOrderList.ColumnHeadersHeight = 24;
            this.dgvOrderList.RowTemplate.Height = 22;
            this.dgvOrderList.BackgroundColor = SystemColors.Window;

            foreach (object[] c in Columns)
            {
                // 受注 ID の列はリンク列（EV-ORD-106。決定 5：CellContentClick で受注詳細へ遷移）
                DataGridViewColumn col = ((string)c[0] == "OrderID") ? (DataGridViewColumn)new DataGridViewLinkColumn() : new DataGridViewTextBoxColumn();
                col.Name = "col" + (string)c[0];
                col.DataPropertyName = (string)c[0];
                col.HeaderText = (string)c[1];
                col.Width = (int)c[2];
                col.ReadOnly = true;
                col.SortMode = DataGridViewColumnSortMode.Programmatic;   // 基盤の既定の並べ替え（画面の行だけ）は使わない
                if ((bool)c[3]) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                this.dgvOrderList.Columns.Add(col);
            }

            // 操作列（SC-ORD-01-I06 列 10。「出荷更新」ボタン SC-ORD-01-B04。行ごとの操作はボタン列。表示名は行ごと：DEC-ORD-50）。並べ替えない
            DataGridViewButtonColumn shipCol = new DataGridViewButtonColumn();
            shipCol.Name = "colShip";
            shipCol.HeaderText = "操作";
            shipCol.Width = 90;
            shipCol.SortMode = DataGridViewColumnSortMode.Programmatic;
            this.dgvOrderList.Columns.Add(shipCol);

            // 見出しの選択は、MouseDown と MouseUp が同じ見出しの上で起きたことで判断する
            // （ColumnHeaderMouseClick は、再束縛の直後などに MouseDown・MouseUp が届いても起きないことがあった：段 4 の実測）
            this.dgvOrderList.MouseDown += this.dgvOrderList_MouseDown;
            this.dgvOrderList.MouseUp += this.dgvOrderList_MouseUp;
            this.dgvOrderList.CellContentClick += this.dgvOrderList_CellContentClick;
        }

        /// <summary>
        /// 受注 ID の選択（EV-ORD-106。決定 5：DataGridViewLinkColumn の文字のクリック）。標準の .NET イベント
        /// </summary>
        private void dgvOrderList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == this.dgvOrderList.Columns["colShip"].Index)
            {
                // 行の出荷更新（EV-ORD-108）。自動結線の対象外なので、判定と行の識別の設定だけを行い、隠しボタンの DoClick() でフレームワークの結線に載せる
                int shipId;
                if (!int.TryParse(Convert.ToString(this.dgvOrderList.Rows[e.RowIndex].Cells[0].Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out shipId)) return;
                if (this.IsBusy) return;
                this.pendingShipOrderId = shipId;
                this.btnHdnShip.DoClick();
                return;
            }
            if (e.RowIndex < 0 || e.ColumnIndex != 0) return;
            string text = Convert.ToString(this.dgvOrderList.Rows[e.RowIndex].Cells[e.ColumnIndex].Value, CultureInfo.InvariantCulture);
            int orderId;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out orderId)) return;
            // B層を呼ぶので、隠しボタンの DoClick() でフレームワークの結線に載せる（呼び出しの間の 2 回目の押下は、ここで捨てる。行の識別はフィールドで渡す）
            if (this.IsBusy) return;
            this.pendingOrderId = orderId;
            this.btnHdnOpenDetail.DoClick();
        }

        /// <summary>フォームの初期処理：画面ごとのボタン制御、選択肢の構築、保持した状態の復元、初期表示（EV-ORD-101）</summary>
        protected override void UOC_FormInit()
        {
            // 窓のタイトル（基盤が括弧で囲んだ題名を、画面の名前に戻す）
            this.Text = "受注一覧";

            // メインボタン：この画面に機能トランザクションは検索だけ（btnMain2〜5 は非活性のまま）
            this.btnMains[0].Text = "検索";
            this.btnMains[0].Enabled = true;

            // サービス論理名：保持した選択（決定 7）、無ければ起動の構成 OrdTfDefaultTransmission（環境変数 → app.config → ordTfInProcess）
            this.InitTransmission();

            // 選択肢（顧客・担当者は B層）
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfInit", "SQL", MyBaseControllerWin.UserInfo);
            OrdTfReturnValue rv = this.CallBusiness(pv);
            this.FillOptions(this.ddlCustomer, rv.CustomerOptions);
            this.FillOptions(this.ddlEmployee, rv.EmployeeOptions);

            // 保持された一覧状態があれば復元して再検索する（復帰のとき。EV-ORD-101 手順 3・4、EV-ORD-206。無ければ既定の一覧）
            int pageNo = 1;
            if (OrdTfState.HasList)
            {
                this.RestoreState();
                pageNo = OrdTfState.PageNo;
            }
            List<KeyValuePair<OrdTfMessageKind, string>> pending = OrdTfState.TakePending();
            this.RunGuarded(delegate { this.DoSearchRetained(pageNo, pending); });
        }

        /// <summary>保持した一覧状態を、入力欄と保持する条件へ戻す（検索条件・並べ替え・ページ。DEC-ORD-04・19・EV-ORD-206）</summary>
        private void RestoreState()
        {
            this.pCustomerID = OrdTfState.CustomerID;
            this.pEmployeeID = OrdTfState.EmployeeID;
            this.pOrderDateFrom = OrdTfState.OrderDateFrom;
            this.pOrderDateTo = OrdTfState.OrderDateTo;
            this.pShippedStatus = OrdTfState.ShippedStatus;
            this.pSortColumn = OrdTfState.SortColumn;
            this.pSortDescending = OrdTfState.SortDescending;

            SelectByValue(this.ddlCustomer, this.pCustomerID);
            SelectByValue(this.ddlEmployee, this.pEmployeeID);
            this.txtOrderDateFrom.Text = this.pOrderDateFrom;
            this.txtOrderDateTo.Text = this.pOrderDateTo;
            SelectByValue(this.ddlShippedStatus, this.pShippedStatus);
        }

        /// <summary>最後に実行した検索の状態を、画面遷移をまたいで保持する（EV-ORD-106 手順 1。入力欄の今の値でなく、実行した検索の条件）</summary>
        private void SaveState()
        {
            OrdTfState.HasList = true;
            OrdTfState.CustomerID = this.pCustomerID;
            OrdTfState.EmployeeID = this.pEmployeeID;
            OrdTfState.OrderDateFrom = this.pOrderDateFrom;
            OrdTfState.OrderDateTo = this.pOrderDateTo;
            OrdTfState.ShippedStatus = this.pShippedStatus;
            OrdTfState.PageNo = this.pPageNo;
            OrdTfState.SortColumn = this.pSortColumn;
            OrdTfState.SortDescending = this.pSortDescending;
        }

        /// <summary>値が一致する項目を選ぶ（無ければ先頭）</summary>
        private static void SelectByValue(ComboBox combo, string value)
        {
            int index = 0;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                OrdTfComboItem item = combo.Items[i] as OrdTfComboItem;
                if (item != null && item.Value == value) { index = i; break; }
            }
            if (combo.Items.Count > 0) combo.SelectedIndex = index;
        }

        /// <summary>受注詳細へ遷移する（EV-ORD-106）：一覧状態を保持し、詳細を読み込んで、画面を切り替える。ERR-NOTFOUND は保持した状態の一覧へ戻る（F-4・DEC-ORD-28）</summary>
        /// <param name="orderId">受注 ID</param>
        private void DoOpenDetail(int orderId)
        {
            this.SaveState();

            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfDetail", "SQL", MyBaseControllerWin.UserInfo);
            pv.OrderID = orderId;
            OrdTfReturnValue rv = this.CallBusiness(pv);

            if (!rv.ErrorFlag)
            {
                OrdTfNavigator.Switch(this, new OrdTfDetail(rv));
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }

            List<KeyValuePair<OrdTfMessageKind, string>> messages = new List<KeyValuePair<OrdTfMessageKind, string>>();
            messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
            this.SetMessages(messages);
        }

        /// <summary>選択肢（先頭は空白＝すべて）を入れる</summary>
        private void FillOptions(ComboBox combo, List<OrdTfOption> options)
        {
            combo.Items.Clear();
            foreach (OrdTfOption o in options) combo.Items.Add(new OrdTfComboItem(o.Text, o.Value));
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        #endregion

        #region イベント

        /// <summary>検索（EV-ORD-102。SC-ORD-01-B01 のメインボタン 1）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnMain1_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoSearch(); });
        }

        /// <summary>新規登録（EV-ORD-107。SC-ORD-01-B03）：最後に実行した検索の条件を保持し（DEC-ORD-86）、登録画面の読み込みをして遷移する</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnNew_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate
            {
                this.SaveState();
                OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfEditInit", "SQL", MyBaseControllerWin.UserInfo);
                pv.Mode = "new";
                OrdTfReturnValue rv = this.CallBusiness(pv);
                if (rv.ErrorFlag)
                {
                    List<KeyValuePair<OrdTfMessageKind, string>> errors = new List<KeyValuePair<OrdTfMessageKind, string>>();
                    errors.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                    this.SetMessages(errors);
                    return;
                }
                OrdTfNavigator.Switch(this, new OrdTfEdit("new", 0, rv));
            });
        }

        /// <summary>条件クリア（EV-ORD-103。SC-ORD-01-B02）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnClear_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoClear(); });
        }

        /// <summary>先頭のページへ（EV-ORD-104）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnPageFirst_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoMove(1); });
        }

        /// <summary>前のページへ（EV-ORD-104）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnPagePrev_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoMove(this.pPageNo - 1); });
        }

        /// <summary>次のページへ（EV-ORD-104）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnPageNext_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoMove(this.pPageNo + 1); });
        }

        /// <summary>末尾のページへ（EV-ORD-104）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnPageLast_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoMove(this.pTotalPages); });
        }

        /// <summary>見出しの押下（EV-ORD-105）の B層の呼び出し。隠しボタン（btnHdnSort）の DoClick() から、フレームワークの結線で呼ばれる（規約 36 回目の決定 7）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnSort_Click(RcFxEventArgs rcFxEventArgs)
        {
            string key = this.pendingSortKey;
            this.pendingSortKey = null;
            if (key == null) return;
            this.RunGuarded(delegate { this.DoSort(key); });
        }

        /// <summary>受注 ID の押下（EV-ORD-106）の B層の呼び出し。隠しボタン（btnHdnOpenDetail）の DoClick() から呼ばれる</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnOpenDetail_Click(RcFxEventArgs rcFxEventArgs)
        {
            int orderId = this.pendingOrderId;
            this.pendingOrderId = 0;
            if (orderId == 0) return;
            this.RunGuarded(delegate { this.DoOpenDetail(orderId); });
        }

        /// <summary>行の出荷更新（EV-ORD-108）。隠しボタン（btnHdnShip）の DoClick() から、フレームワークの結線で呼ばれる。ダイアログ（子画面）をこの UOC の中で開き、閉じた後の再検索もこの UOC の中で行う（規約 38 回目の決定 2。子画面の B層は子画面自身の UOC）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnShip_Click(RcFxEventArgs rcFxEventArgs)
        {
            int orderId = this.pendingShipOrderId;
            this.pendingShipOrderId = 0;
            if (orderId == 0) return;
            this.RunGuarded(delegate { this.DoShip(orderId); });
        }

        /// <summary>ページ番号の Enter（DEC-CMN-08）の B層の呼び出し。隠しボタン（btnHdnPageNo）の DoClick() から呼ばれる</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnPageNo_Click(RcFxEventArgs rcFxEventArgs)
        {
            int pageNo = this.pendingPageNo;
            this.pendingPageNo = 0;
            if (pageNo == 0) return;
            this.RunGuarded(delegate { this.DoMove(pageNo); });
        }

        /// <summary>ページ番号を入れて Enter（DEC-CMN-08）。標準の .NET イベント（DataGridView・TextBox は接頭辞の結線の対象外）</summary>
        private void txtPageNo_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            e.Handled = true;
            e.SuppressKeyPress = true;
            // 空・整数でない値は移らず、入力欄を今のページ番号に戻すだけ（サーバは呼ばない。DEC-CMN-08）
            int? target = ParsePageNo(this.txtPageNo.Text, this.pTotalPages);
            if (target == null)
            {
                this.txtPageNo.Text = this.pPageNo.ToString(CultureInfo.InvariantCulture);
                return;
            }
            int pageNo = target.Value;
            // B層を呼ぶので、隠しボタンの DoClick() でフレームワークの結線に載せる（呼び出しの間の 2 回目の Enter は、ここで捨てる）
            if (this.IsBusy) return;
            this.pendingPageNo = pageNo;
            this.btnHdnPageNo.DoClick();
        }

        /// <summary>入力欄の直下の違反の表示を書き換える（文字と、読み上げの名前を同じにする。空のとき、名前が隣のラベルの文字になるのを防ぐ）</summary>
        private static void SetFieldError(Label label, string text)
        {
            label.Text = text;
            label.AccessibleName = text;
        }

        /// <summary>列見出しの選択（EV-ORD-105）。標準の .NET イベント</summary>
        private void dgvOrderList_MouseDown(object sender, MouseEventArgs e)
        {
            DataGridView.HitTestInfo h = this.dgvOrderList.HitTest(e.X, e.Y);
            // 列の幅の境界（SizeWE のカーソルの出る範囲）の上の押下は、見出しの選択にしない（ドラッグしない 1 回・ダブルクリックでも並べ替えない。段 4 の実測）
            bool onDivider = this.IsOnColumnDivider(e.X);
            this.headerDownColumn = (e.Button == MouseButtons.Left && !onDivider && h.Type == DataGridViewHitTestType.ColumnHeader) ? h.ColumnIndex : -1;
            this.headerDownWidth = this.headerDownColumn >= 0 ? this.dgvOrderList.Columns[this.headerDownColumn].Width : -1;
        }

        /// <summary>
        /// 押した位置が、列の幅の境界の上か（実測：SizeWE のカーソルは、列の右端の 5 px 手前から 5 px 先まで出る。ここでは前後 6 px）。
        /// DataGridView の HitTest は境界と見出しを区別しない。
        /// </summary>
        private bool IsOnColumnDivider(int x)
        {
            foreach (DataGridViewColumn c in this.dgvOrderList.Columns)
            {
                if (!c.Visible) continue;
                Rectangle r = this.dgvOrderList.GetColumnDisplayRectangle(c.Index, false);
                if (r.Width > 0 && x >= r.Right - 6 && x <= r.Right + 6) return true;
            }
            return false;
        }

        private void dgvOrderList_MouseUp(object sender, MouseEventArgs e)
        {
            DataGridView.HitTestInfo h = this.dgvOrderList.HitTest(e.X, e.Y);
            int down = this.headerDownColumn;
            this.headerDownColumn = -1;
            int width = this.headerDownWidth;
            this.headerDownWidth = -1;
            if (e.Button != MouseButtons.Left || h.Type != DataGridViewHitTestType.ColumnHeader || h.ColumnIndex < 0 || h.ColumnIndex != down) return;
            if (this.dgvOrderList.Columns[h.ColumnIndex].Width != width) return;   // 列の幅の境界のドラッグは並べ替えにしない
            this.OnHeaderSelected(h.ColumnIndex);
        }

        private void OnHeaderSelected(int columnIndex)
        {
            string key = this.dgvOrderList.Columns[columnIndex].Name.Substring("col".Length);
            // 並べ替え不可の列（合計金額・状況）は処理しない（EV-ORD-105 手順 2）
            if (Array.IndexOf(SortableColumns, key) < 0) return;

            // 列見出しのクリックの処理（グリッドのマウス処理）が終わってから動かす（処理の中で再束縛すると、次のクリックを取りこぼすことがある）
            this.BeginInvoke((MethodInvoker)delegate
            {
                // B層を呼ぶので、隠しボタンの DoClick() でフレームワークの結線に載せる（呼び出しの間の 2 回目の押下は、ここで捨てる）
                if (this.IsBusy) return;
                this.pendingSortKey = key;
                this.btnHdnSort.DoClick();
            });
        }

        #endregion

        #region 処理

        /// <summary>
        /// ページ番号の入力の解釈（DEC-CMN-08）：整数で、総ページ数より大きければ最終ページ、1 未満なら 1 ページ目。
        /// 空・整数でない値（数値でない・小数）は null（移らず、呼び出し側が入力欄を今のページ番号に戻す）。整数の大きさは限らない（BigInteger で読む）
        /// </summary>
        private static int? ParsePageNo(string text, int totalPages)
        {
            BigInteger n;
            if (string.IsNullOrWhiteSpace(text) ||
                !BigInteger.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n))
            {
                return null;
            }
            if (n < 1) return 1;
            if (n > totalPages) return totalPages < 1 ? 1 : totalPages;
            return (int)n;
        }

        /// <summary>検索（入力欄の条件。ページは 1。並べ替えは現在の指定を維持する。EV-ORD-102）</summary>
        private void DoSearch()
        {
            List<KeyValuePair<OrdTfMessageKind, string>> messages = new List<KeyValuePair<OrdTfMessageKind, string>>();
            this.ClearFieldErrors();

            string customerId = ValueOf(this.ddlCustomer);
            string employeeId = ValueOf(this.ddlEmployee);
            string status = ValueOf(this.ddlShippedStatus);
            OrdTfReturnValue rv = this.CallSearch(customerId, employeeId,
                this.txtOrderDateFrom.Text, this.txtOrderDateTo.Text, status, 1, this.pSortColumn, this.pSortDescending);

            if (rv.ErrorFlag)
            {
                // 検証エラー：入力欄は入力のまま。一覧・総件数・ページ情報・保持した状態は更新せず、直前のままにする（DEC-ORD-03）
                if (rv.ErrorFields != null && rv.ErrorFields.Count > 0)
                {
                    // 項目単位の違反は、該当する入力欄の直下だけ（DEC-CMN-05）
                    if (rv.ErrorFields.Contains("OrderDateFrom")) SetFieldError(this.lblOrderDateFromError, rv.ErrorMessage);
                    if (rv.ErrorFields.Contains("OrderDateTo")) SetFieldError(this.lblOrderDateToError, rv.ErrorMessage);
                }
                else
                {
                    // 関連チェックの違反は、共通メッセージ領域だけ（DEC-CMN-04）
                    messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                }

                // 直前の一覧が 0 件なら、0 件の知らせも出し続ける（DEC-CMN-10・11）
                if (this.lastTotalCount == 0)
                {
                    messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info, MsgNone));
                }
            }
            else
            {
                // 成功：実行した検索の条件を保持する（EV-ORD-102 手順 5）
                this.pCustomerID = customerId;
                this.pEmployeeID = employeeId;
                this.pOrderDateFrom = this.txtOrderDateFrom.Text;
                this.pOrderDateTo = this.txtOrderDateTo.Text;
                this.pShippedStatus = status;
                this.ShowList(rv, messages);
            }

            this.SetMessages(messages);
        }

        /// <summary>保持された条件で検索して表示する（初期表示・ページ移動・並べ替えで共通）</summary>
        /// <param name="pageNo">表示するページ</param>
        /// <param name="prefix">一覧に先に出す知らせ（詳細から運ばれた削除の完了・ERR-NOTFOUND。無ければ null）</param>
        private void DoSearchRetained(int pageNo, List<KeyValuePair<OrdTfMessageKind, string>> prefix = null)
        {
            List<KeyValuePair<OrdTfMessageKind, string>> messages = prefix != null ? new List<KeyValuePair<OrdTfMessageKind, string>>(prefix) : new List<KeyValuePair<OrdTfMessageKind, string>>();
            this.ClearFieldErrors();   // 前の検索のエラーは、次の操作の後に消す（DEC-CMN-12）

            OrdTfReturnValue rv = this.CallSearch(this.pCustomerID, this.pEmployeeID,
                this.pOrderDateFrom, this.pOrderDateTo, this.pShippedStatus, pageNo, this.pSortColumn, this.pSortDescending);

            if (rv.ErrorFlag)
            {
                messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
            }
            else
            {
                this.ShowList(rv, messages);
            }

            this.SetMessages(messages);
        }

        /// <summary>
        /// 出荷ダイアログを開き、閉じた後に、保持した一覧状態（実行した検索の条件・ページ・並べ替え。入力欄の今の値でない）で再検索する
        /// （EV-ORD-108 手順 2・F-5・DEC-ORD-51）。完了の知らせ・ERR-NOTFOUND は、この一覧の共通メッセージ領域に出す（DEC-ORD-52・55）
        /// </summary>
        /// <param name="orderId">受注 ID</param>
        private void DoShip(int orderId)
        {
            OrdTfShip dlg = new OrdTfShip(orderId);
            dlg.ShowDialog(this);

            List<KeyValuePair<OrdTfMessageKind, string>> prefix = new List<KeyValuePair<OrdTfMessageKind, string>>();
            if (dlg.Outcome == OrdTfShipOutcome.Done) prefix.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info, dlg.ResultMessage));
            else if (dlg.Outcome == OrdTfShipOutcome.NotFound) prefix.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, dlg.ResultMessage));
            dlg.Dispose();
            this.DoSearchRetained(this.pPageNo, prefix);
        }

        /// <summary>ページ移動（保持された検索条件・並べ替えで移る。入力欄は入力のまま。EV-ORD-104）</summary>
        /// <param name="pageNo">移動先のページ</param>
        private void DoMove(int pageNo)
        {
            // 1 未満または総ページ数を超えるときは、何もしない（EV-ORD-104 手順 1。範囲外の入力は ParsePageNo が詰めてから来る）
            if (pageNo < 1 || pageNo > this.pTotalPages) return;
            this.DoSearchRetained(pageNo);
        }

        /// <summary>並べ替え（EV-ORD-105）：同じ列なら方向を反転、異なれば当該列の昇順。ページは 1 に戻す</summary>
        /// <param name="key">列のキー</param>
        private void DoSort(string key)
        {
            if (key == this.pSortColumn)
            {
                this.pSortDescending = !this.pSortDescending;
            }
            else
            {
                this.pSortColumn = key;
                this.pSortDescending = false;
            }

            this.DoSearchRetained(1);
        }

        /// <summary>条件クリア（EV-ORD-103）：入力欄・保持する条件・並べ替え・ページを初期に戻し、条件なしで検索し直す（検証は無い）</summary>
        private void DoClear()
        {
            this.ddlCustomer.SelectedIndex = this.ddlCustomer.Items.Count > 0 ? 0 : -1;
            this.ddlEmployee.SelectedIndex = this.ddlEmployee.Items.Count > 0 ? 0 : -1;
            this.txtOrderDateFrom.Text = "";
            this.txtOrderDateTo.Text = "";
            this.ddlShippedStatus.SelectedIndex = 0;

            this.pCustomerID = "";
            this.pEmployeeID = "";
            this.pOrderDateFrom = "";
            this.pOrderDateTo = "";
            this.pShippedStatus = StatusValues[0];
            this.pSortColumn = null;
            this.pSortDescending = false;

            this.DoSearchRetained(1);
        }

        /// <summary>前の検索の項目単位のエラーを消す</summary>
        private void ClearFieldErrors()
        {
            SetFieldError(this.lblOrderDateFromError, "");
            SetFieldError(this.lblOrderDateToError, "");
        }

        /// <summary>ドロップダウンの選択の値（選択が無ければ空）</summary>
        private static string ValueOf(ComboBox combo)
        {
            OrdTfComboItem item = combo.SelectedItem as OrdTfComboItem;
            return item == null ? "" : item.Value;
        }

        #endregion

        #region B層の呼び出し

        /// <summary>B層（OrdTfSearch）を呼ぶ</summary>
        private OrdTfReturnValue CallSearch(string customerId, string employeeId,
            string from, string to, string status, int pageNo, string sortColumn, bool sortDescending)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfSearch", "SQL", MyBaseControllerWin.UserInfo);
            pv.CustomerID = customerId;
            int e;
            pv.EmployeeID = int.TryParse(employeeId, out e) ? (int?)e : null;
            pv.OrderDateFrom = from;
            pv.OrderDateTo = to;
            pv.ShippedStatus = status;
            pv.PageNo = pageNo;
            pv.SortColumn = sortColumn;
            pv.SortDescending = sortDescending;
            return this.CallBusiness(pv);
        }

        #endregion

        #region 表示

        /// <summary>一覧・総件数・ページ情報・ページ移動のボタンを表示し、保持するページを更新する。0 件なら知らせ（情報）を足す</summary>
        private void ShowList(OrdTfReturnValue rv, List<KeyValuePair<OrdTfMessageKind, string>> messages)
        {
            this.BindRows(rv.Rows);

            this.lblTotalCount.Text = "全 " + rv.TotalCount + " 件";
            this.lblPageInfo.Text = rv.PageNo + " / " + rv.TotalPages + " ページ";
            this.txtPageNo.Text = rv.PageNo.ToString(CultureInfo.InvariantCulture);

            // 該当方向にページが存在するとき活性（SC-ORD-01-B05）。ページ番号の入力欄は常に活性（DEC-CMN-13）
            this.btnPageFirst.Enabled = rv.PageNo > 1;
            this.btnPagePrev.Enabled = rv.PageNo > 1;
            this.btnPageNext.Enabled = rv.PageNo < rv.TotalPages;
            this.btnPageLast.Enabled = rv.PageNo < rv.TotalPages;
            this.txtPageNo.Enabled = true;

            this.pPageNo = rv.PageNo;
            this.pTotalPages = rv.TotalPages;
            this.lastTotalCount = rv.TotalCount;

            // 0 件の知らせ（情報）。ほかのメッセージと重なるときも、すべて出す（DEC-CMN-10）
            if (rv.TotalCount == 0)
            {
                messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info, MsgNone));
            }

            // 現在の並べ替えの列・方向を見出しに示す（DEC-ORD-16）
            foreach (DataGridViewColumn col in this.dgvOrderList.Columns)
            {
                col.HeaderCell.SortGlyphDirection = SortOrder.None;
            }
            if (this.pSortColumn != null)
            {
                this.dgvOrderList.Columns["col" + this.pSortColumn].HeaderCell.SortGlyphDirection =
                    this.pSortDescending ? SortOrder.Descending : SortOrder.Ascending;
            }
            else
            {
                // 並べ替えを指定していない既定の状態（初期表示・条件クリアの後）は、受注日の降順（EV-ORD-101 手順 3）。
                // 表示だけの印で、pSortColumn・pSortDescending は変えない（見出しを押したときの最初の受注日は昇順のまま）
                this.dgvOrderList.Columns["colOrderDate"].HeaderCell.SortGlyphDirection = SortOrder.Descending;
            }
        }

        /// <summary>一覧の行を表示する（DataSource にバインド。納期遅延の行は背景色で強調する：決定 4）</summary>
        private void BindRows(List<OrdTfRow> rows)
        {
            DataTable table = new DataTable();
            foreach (object[] c in Columns) table.Columns.Add((string)c[0], typeof(string));

            foreach (OrdTfRow r in rows)
            {
                table.Rows.Add(
                    r.OrderID.ToString(CultureInfo.InvariantCulture),
                    r.CustomerName,
                    r.EmployeeName,
                    ToDateText(r.OrderDate),
                    ToDateText(r.RequiredDate),
                    ToDateText(r.ShippedDate),
                    r.ShipperName,
                    r.TotalAmount.ToString("#,##0.00", CultureInfo.InvariantCulture),
                    r.Status);
            }

            this.dgvOrderList.DataSource = table;

            for (int i = 0; i < rows.Count && i < this.dgvOrderList.Rows.Count; i++)
            {
                this.dgvOrderList.Rows[i].Cells["colShip"].Value = rows[i].ShippedDate.HasValue ? "出荷変更" : "出荷更新";   // DEC-ORD-50：出荷日がある行は「出荷変更」（状況の文字でない）
                if (rows[i].Status == "納期遅延")
                {
                    this.dgvOrderList.Rows[i].DefaultCellStyle.BackColor = LateColor;
                }
            }

            // 選択色が強調の色に混ざらないよう、選択と現在のセルを持たない
            this.dgvOrderList.CurrentCell = null;
            this.dgvOrderList.ClearSelection();
        }

        /// <summary>日付の表示（yyyy/MM/dd。時刻は出さない。NULL は空）</summary>
        private static string ToDateText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }

        #endregion
    }
}
