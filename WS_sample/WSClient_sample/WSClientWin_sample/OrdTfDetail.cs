//**********************************************************************************
//* ３層型 サンプル アプリ（受注詳細）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfDetail
//* クラス日本語名  ：受注詳細（照会・削除。SC-ORD-02）
//*
//* 作成日時        ：2026/12/11
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/11  実装役            新規作成（テスト先行の Red 用の土台。要素なし）
//*  2026/12/11  実装役            受注詳細を実装（EV-ORD-201・203・206。照会・削除の確認・
//*                                ERR-CONFLICT/ERR-BIZ の読み直し・ERR-NOTFOUND・一覧への復帰）
//*  2026/12/18  実装役            削除は BeginInvoke をやめ、UOC の中で確認して B層を呼ぶ（deletePending を廃止。規約 36 回目の決定 7・37 回目の決定 1。OrdTfHiddenBtnCase5）
//*  2026/12/18  実装役            出荷更新ボタン（btnShip。SC-ORD-02-B03）を足した：ダイアログを UOC の中で開き、閉じた後の最新化（EV-ORD-205 手順 2）もその UOC の中で行う（規約 38 回目の決定 2）。
//*                                先頭の BOM の 2 重を 1 つに直した
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

using WSIFType_sample;
using WSServer_sample.Business;

using Touryo.Infrastructure.Business.RichClient.Presentation;
using Touryo.Infrastructure.Framework.RichClient.Presentation;

namespace WSClientWin_sample
{
    /// <summary>
    /// 受注詳細（照会・削除。SC-ORD-02）。一覧（OrdTfList）から、読み込み済みの戻り値（OrdTfReturnValue）を受け取って表示する。
    /// B層（OrdTfBusiness）はサービス論理名（ddlTransmission）で呼ぶ（3 層 C/S の同期呼び出し。分離レベルはサーバ側）。
    /// 画面の切り替えは主画面を替える（決定 4）：削除の完了・ERR-NOTFOUND・一覧へ戻るは、保持した状態で一覧を開き直す。
    /// </summary>
    public class OrdTfDetail : OrdTfBaseForm
    {
        #region 定数

        /// <summary>商品マスタに無い明細があるときの警告（DEC-ORD-73）</summary>
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";
        /// <summary>詳細の「編集」で出荷済と分かったときのエラー（EV-ORD-202 手順 1）</summary>
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";

        /// <summary>詳細の列（見出しの文字、幅、右寄せか）</summary>
        private static readonly object[][] Columns =
        {
            new object[] { "ProductName", "商品名", 300, false },
            new object[] { "UnitPrice", "単価", 100, true },
            new object[] { "Discount", "割引率", 80, true },
            new object[] { "Price", "価格", 100, true },
            new object[] { "Quantity", "数量", 70, true },
            new object[] { "UnitsInStock", "在庫", 80, true },
            new object[] { "Amount", "明細金額", 120, true },
        };

        #endregion

        #region フィールド

        private readonly OrdTfReturnValue initial;
        private int orderId;
        private int rowVersion;

        private readonly Label lblOrderId = new Label();
        private readonly Label lblStatus = new Label();
        private readonly Label lblCustomerName = new Label();
        private readonly Label lblCustomerPhone = new Label();
        private readonly Label lblCustomerAddress = new Label();
        private readonly Label lblEmployeeName = new Label();
        private readonly Label lblOrderDate = new Label();
        private readonly Label lblRequiredDate = new Label();
        private readonly Label lblShippedDate = new Label();
        private readonly Label lblShipperName = new Label();
        private readonly Label lblShipName = new Label();
        private readonly Label lblShipAddress = new Label();
        private readonly Label lblShipCity = new Label();
        private readonly Label lblShipRegion = new Label();
        private readonly Label lblShipPostalCode = new Label();
        private readonly Label lblShipCountry = new Label();
        private readonly Label lblSubtotal = new Label();
        private readonly Label lblFreight = new Label();
        private readonly Label lblTotal = new Label();
        private readonly DataGridView dgvDetailList = new DataGridView();
        private readonly Button btnBack = new Button();
        private readonly Button btnEdit = new Button();
        private readonly Button btnShip = new Button();

        #endregion

        #region 初期処理

        /// <summary>コンストラクタ（接頭辞 btn のボタンは、フレームワークが Load で結線するので、ここで作る）</summary>
        /// <param name="rv">読み込み済みの受注詳細（B層 OrdTfDetail の戻り値）</param>
        public OrdTfDetail(OrdTfReturnValue rv)
        {
            this.initial = rv;

            this.SuspendLayout();

            this.Name = "OrdTfDetail";
            this.Text = "受注詳細";
            this.ClientSize = new Size(1000, 960);   // 明細の表を 20 行が見える高さにするため、BaseForm の既定（760）より高くする（1920 × 1080 に収まる）

            // 受注情報（I01〜I10）
            int y = 6;
            this.AddRow("受注 ID", this.lblOrderId, "lblOrderId", 10, y + 0 * 22, 330);
            this.AddRow("状況", this.lblStatus, "lblStatus", 10, y + 1 * 22, 330);
            this.AddRow("顧客名", this.lblCustomerName, "lblCustomerName", 10, y + 2 * 22, 330);
            this.AddRow("顧客電話番号", this.lblCustomerPhone, "lblCustomerPhone", 10, y + 3 * 22, 330);
            this.AddRow("顧客住所", this.lblCustomerAddress, "lblCustomerAddress", 10, y + 4 * 22, 330);
            this.AddRow("担当者名", this.lblEmployeeName, "lblEmployeeName", 10, y + 5 * 22, 330);
            this.AddRow("受注日", this.lblOrderDate, "lblOrderDate", 10, y + 6 * 22, 330);
            this.AddRow("要求納期", this.lblRequiredDate, "lblRequiredDate", 10, y + 7 * 22, 330);
            this.AddRow("出荷日", this.lblShippedDate, "lblShippedDate", 10, y + 8 * 22, 330);
            this.AddRow("配送業者", this.lblShipperName, "lblShipperName", 10, y + 9 * 22, 330);

            // 出荷先情報（I11〜I16）
            this.AddRow("出荷先名称", this.lblShipName, "lblShipName", 470, y + 0 * 22, 400);
            this.AddRow("出荷先住所", this.lblShipAddress, "lblShipAddress", 470, y + 1 * 22, 400);
            this.AddRow("出荷先市区町村", this.lblShipCity, "lblShipCity", 470, y + 2 * 22, 400);
            this.AddRow("出荷先地域", this.lblShipRegion, "lblShipRegion", 470, y + 3 * 22, 400);
            this.AddRow("出荷先郵便番号", this.lblShipPostalCode, "lblShipPostalCode", 470, y + 4 * 22, 400);
            this.AddRow("出荷先国", this.lblShipCountry, "lblShipCountry", 470, y + 5 * 22, 400);

            // 明細（I17）
            this.BuildGrid();
            this.pnlContent.Controls.Add(this.dgvDetailList);

            // 金額（I18〜I20）
            this.AddRow("小計", this.lblSubtotal, "lblSubtotal", 620, 706, 120, true);
            this.AddRow("送料", this.lblFreight, "lblFreight", 620, 728, 120, true);
            this.AddRow("合計", this.lblTotal, "lblTotal", 620, 750, 120, true);
            this.lblTotal.Font = new Font(this.lblTotal.Font, FontStyle.Bold);   // 強調表示（I20。確かめ方は決定 6：目で見る確認）

            // 一覧へ戻る（SC-ORD-02-B06。画面下部。遷移だけのボタンなのでフッタの外）
            this.btnBack.Name = "btnBack";
            this.btnBack.Text = "一覧へ戻る";
            this.btnBack.SetBounds(10, 790, 120, 28);
            this.pnlContent.Controls.Add(this.btnBack);

            // 編集（SC-ORD-02-B01。画面上部。遷移だけのボタンなのでフッタの外。土台：常に活性で、空の編集画面を開くだけ）
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Text = "編集";
            this.btnEdit.SetBounds(860, 150, 110, 28);
            this.pnlContent.Controls.Add(this.btnEdit);

            // 出荷更新（SC-ORD-02-B03。画面上部。遷移だけのボタンなのでフッタの外。常時活性）
            this.btnShip.Name = "btnShip";
            this.btnShip.Text = "出荷更新";
            this.btnShip.SetBounds(860, 186, 110, 28);
            this.pnlContent.Controls.Add(this.btnShip);

            this.ResumeLayout(false);
        }

        /// <summary>見出しの文字と値のラベルを 1 組、内容の領域に置く</summary>
        private void AddRow(string caption, Label value, string name, int x, int y, int valueWidth, bool right = false)
        {
            Label cap = new Label();
            cap.Text = caption;
            cap.AutoSize = false;
            cap.TextAlign = ContentAlignment.MiddleLeft;
            cap.SetBounds(x, y, right ? 70 : 95, 20);
            this.pnlContent.Controls.Add(cap);

            value.Name = name;
            value.AutoSize = false;
            value.TextAlign = right ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            value.SetBounds(x + (right ? 75 : 100), y, valueWidth, 20);
            SetLabel(value, "");
            this.pnlContent.Controls.Add(value);
        }

        /// <summary>明細の表（表示のみ。ページングしない）</summary>
        private void BuildGrid()
        {
            this.dgvDetailList.Name = "dgvDetailList";
            this.dgvDetailList.SetBounds(10, 232, 960, 466);   // 見出し 24 + 22 × 20 行（20 行が一度に見える高さ。テスト仕様 2.1）
            this.dgvDetailList.ReadOnly = true;
            this.dgvDetailList.AllowUserToAddRows = false;
            this.dgvDetailList.AllowUserToDeleteRows = false;
            this.dgvDetailList.AllowUserToResizeRows = false;
            this.dgvDetailList.RowHeadersVisible = false;
            this.dgvDetailList.AutoGenerateColumns = false;
            this.dgvDetailList.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvDetailList.ColumnHeadersHeight = 24;
            this.dgvDetailList.RowTemplate.Height = 22;
            this.dgvDetailList.BackgroundColor = SystemColors.Window;

            foreach (object[] c in Columns)
            {
                DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
                col.Name = "col" + (string)c[0];
                col.DataPropertyName = (string)c[0];
                col.HeaderText = (string)c[1];
                col.Width = (int)c[2];
                col.ReadOnly = true;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                if ((bool)c[3]) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                this.dgvDetailList.Columns.Add(col);
            }
        }

        /// <summary>フォームの初期処理：メインボタンの制御、サービス論理名、読み込み済みの内容の表示（EV-ORD-201）</summary>
        protected override void UOC_FormInit()
        {
            // 窓のタイトル（基盤が括弧で囲んだ題名を、画面の名前に戻す）
            this.Text = "受注詳細";

            // メインボタン：この画面の機能トランザクションは削除だけ（btnMain2〜5 は非活性のまま）
            this.btnMains[0].Text = "削除";
            this.btnMains[0].Enabled = false;

            this.InitTransmission();
            this.ShowDetail(this.initial, OrdTfDetailCarry.Take());   // 保存・キャンセルの戻りで運ばれた知らせ（DEC-ORD-35・87・101）
        }

        #endregion

        #region イベント

        /// <summary>削除（EV-ORD-203。SC-ORD-02-B02。メインボタン 1）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnMain1_Click(RcFxEventArgs rcFxEventArgs)
        {
            // 呼び出しの間に積まれた 2 回目の押下は、確認を重ねて出さずに捨てる（規約 31 回目の決定 2・IsBusy）。
            // 確認（MessageBox）と、その後の B層の呼び出しは、UOC の中で行う（規約 37 回目の決定 1。UOC_ABEND・アクセスログを通る。
            // E2E の都合で BeginInvoke などでメッセージ ループへ遅らせない。確認の間は、モーダルなので 2 回目の押下は届かない）
            if (this.IsBusy) return;
            this.RunGuarded(delegate { this.DoDelete(); });
        }

        /// <summary>編集（EV-ORD-202。SC-ORD-02-B01）。土台：空の編集画面を開くだけ</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnEdit_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoEdit(); });
        }

        /// <summary>出荷更新（EV-ORD-205。SC-ORD-02-B03）：出荷ダイアログ（子画面）をこの UOC の中で開き、閉じた後に詳細を最新化する（子画面の B層は子画面自身の UOC。規約 38 回目の決定 2）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnShip_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoShip(); });
        }

        /// <summary>一覧へ戻る（EV-ORD-206。SC-ORD-02-B06）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnBack_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { OrdTfNavigator.Switch(this, new OrdTfList()); });
        }

        #endregion

        #region 処理

        /// <summary>
        /// 編集への遷移（EV-ORD-202）：押した時点の DB を読み直して判定する（表示後の出荷確定を検出する）。出荷済なら遷移せず、詳細を最新に読み直して
        /// エラーを出す（DEC-ORD-107）。受注が無ければ保持された一覧状態の一覧へ（F-4・DEC-ORD-28）。未出荷なら編集画面（OrdTfEditInit を読み込んで）へ。
        /// </summary>
        private void DoEdit()
        {
            OrdTfParameterValue pd = new OrdTfParameterValue(this.Name, "-", "OrdTfDetail", "SQL", MyBaseControllerWin.UserInfo);
            pd.OrderID = this.orderId;
            OrdTfReturnValue latest = this.CallBusiness(pd);
            if (latest.ErrorFlag)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, latest.ErrorMessage));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }
            if (!latest.CanEdit)
            {
                List<KeyValuePair<OrdTfMessageKind, string>> errors = new List<KeyValuePair<OrdTfMessageKind, string>>();
                errors.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, MsgShippedFromDetail));
                this.ShowDetail(latest, errors);
                return;
            }

            OrdTfParameterValue pi = new OrdTfParameterValue(this.Name, "-", "OrdTfEditInit", "SQL", MyBaseControllerWin.UserInfo);
            pi.Mode = "edit";
            pi.OrderID = this.orderId;
            OrdTfReturnValue init = this.CallBusiness(pi);
            if (init.ErrorFlag)
            {
                if (init.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
                {
                    List<KeyValuePair<OrdTfMessageKind, string>> errors = new List<KeyValuePair<OrdTfMessageKind, string>>();
                    errors.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, MsgShippedFromDetail));
                    OrdTfReturnValue reread = this.CallBusiness(pd);
                    if (reread.ErrorFlag)
                    {
                        // 2 回の呼び出しの間に受注が消された（DEC-ORD-95・DEC-ORD-94 (ii)）：出荷済のエラーは出さず、NOTFOUND の 1 行で一覧へ
                        OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, reread.ErrorMessage));
                        OrdTfNavigator.Switch(this, new OrdTfList());
                        return;
                    }
                    this.ShowDetail(reread, errors);
                    return;
                }
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, init.ErrorMessage));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }
            OrdTfNavigator.Switch(this, new OrdTfEdit("edit", this.orderId, init));
        }

        /// <summary>
        /// 出荷ダイアログを開き、閉じた後に詳細を最新化する（EV-ORD-205 手順 2・EV-ORD-201。保持する RowVersion も更新）。完了の知らせは詳細の共通メッセージ領域に出す（DEC-ORD-55。
        /// 前の知らせは出さない：DEC-CMN-20）。受注が消えていたら、保持された一覧状態の一覧へ（DEC-ORD-28・52。確定・取消の後なら完了の知らせも一覧に出す：DEC-ORD-91）
        /// </summary>
        private void DoShip()
        {
            OrdTfShip dlg = new OrdTfShip(this.orderId);
            dlg.ShowDialog(this);
            OrdTfShipOutcome outcome = dlg.Outcome;
            string message = dlg.ResultMessage;
            dlg.Dispose();

            List<KeyValuePair<OrdTfMessageKind, string>> notices = new List<KeyValuePair<OrdTfMessageKind, string>>();
            if (outcome == OrdTfShipOutcome.Done) notices.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info, message));

            if (outcome == OrdTfShipOutcome.NotFound)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, message));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }

            OrdTfParameterValue pd = new OrdTfParameterValue(this.Name, "-", "OrdTfDetail", "SQL", MyBaseControllerWin.UserInfo);
            pd.OrderID = this.orderId;
            OrdTfReturnValue latest = this.CallBusiness(pd);
            if (latest.ErrorFlag)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, latest.ErrorMessage));
                foreach (KeyValuePair<OrdTfMessageKind, string> n in notices) OrdTfState.Pending.Add(n);
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }
            this.ShowDetail(latest, notices);
        }

        /// <summary>削除：確認 → 削除 → 一覧へ（EV-ORD-203）</summary>
        private void DoDelete()
        {
            // 手順 1：確認。取り消された（いいえ）ときは何もしない
            DialogResult answer = MessageBox.Show(this,
                "受注 ID " + this.orderId.ToString(CultureInfo.InvariantCulture) + " を削除します。よろしいですか？",
                "削除の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            // 手順 2〜5：削除（B層。保持していた RowVersion を渡す）
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfDelete", "SQL", MyBaseControllerWin.UserInfo);
            pv.OrderID = this.orderId;
            pv.RowVersion = this.rowVersion;
            OrdTfReturnValue rv = this.CallBusiness(pv);

            // 手順 6：完了メッセージ（情報）を出し、保持された一覧状態で一覧へ（一覧が再検索する）
            if (!rv.ErrorFlag)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info,
                    "受注 ID " + this.orderId.ToString(CultureInfo.InvariantCulture) + " を削除しました。"));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }

            // ERR-NOTFOUND：エラーを出して、保持された一覧状態で一覧へ戻る（F-4・DEC-ORD-28）
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                OrdTfNavigator.Switch(this, new OrdTfList());
                return;
            }

            // ERR-CONFLICT・出荷済の ERR-BIZ：詳細に留まり、最新に読み直して表示する（保持する RowVersion も更新。DEC-ORD-81）
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict || rv.ErrorMessageID == OrdTfBusiness.MsgIdDeleteShipped)
            {
                OrdTfParameterValue pd = new OrdTfParameterValue(this.Name, "-", "OrdTfDetail", "SQL", MyBaseControllerWin.UserInfo);
                pd.OrderID = this.orderId;
                OrdTfReturnValue latest = this.CallBusiness(pd);
                if (latest.ErrorFlag)
                {
                    // 読み直しで消えていた：保持された一覧状態で一覧へ。(i) ERR-CONFLICT で止まったときは ERR-NOTFOUND と ERR-CONFLICT の 2 行、(ii) 出荷済の ERR-BIZ のときは ERR-NOTFOUND の 1 行（DEC-ORD-105）
                    OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, latest.ErrorMessage));
                    if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict) OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                    OrdTfNavigator.Switch(this, new OrdTfList());
                    return;
                }
                List<KeyValuePair<OrdTfMessageKind, string>> errors = new List<KeyValuePair<OrdTfMessageKind, string>>();
                errors.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                this.ShowDetail(latest, errors);
                return;
            }

            // それ以外のエラー（ERR-DB など。画面の状態は変えない）
            List<KeyValuePair<OrdTfMessageKind, string>> others = new List<KeyValuePair<OrdTfMessageKind, string>>();
            others.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
            this.SetMessages(others);
        }

        #endregion

        #region 表示

        /// <summary>ラベルの文字と読み上げの名前を同じにする（空のラベルの UIA の Name が隣のラベルになるのを防ぐ）</summary>
        private static void SetLabel(Label label, string text)
        {
            label.Text = text;
            label.AccessibleName = text;
        }

        /// <summary>受注詳細の内容を表示する（EV-ORD-201 手順 1〜8）。errors は先に出す知らせ（読み直しのエラー）</summary>
        private void ShowDetail(OrdTfReturnValue rv, List<KeyValuePair<OrdTfMessageKind, string>> errors)
        {
            this.orderId = rv.OrderID;
            this.rowVersion = rv.RowVersion;   // 手順 7：行バージョンを保持する（表示はしない）

            SetLabel(this.lblOrderId, rv.OrderID.ToString(CultureInfo.InvariantCulture));
            SetLabel(this.lblStatus, rv.Status ?? "");
            SetLabel(this.lblCustomerName, rv.CustomerName ?? "");
            SetLabel(this.lblCustomerPhone, rv.CustomerPhone ?? "");
            SetLabel(this.lblCustomerAddress, rv.CustomerAddress ?? "");
            SetLabel(this.lblEmployeeName, rv.EmployeeName ?? "");
            SetLabel(this.lblOrderDate, ToDateText(rv.OrderDate));
            SetLabel(this.lblRequiredDate, ToDateText(rv.RequiredDate));
            SetLabel(this.lblShippedDate, ToDateText(rv.ShippedDate));
            SetLabel(this.lblShipperName, rv.ShipperName ?? "");
            SetLabel(this.lblShipName, rv.ShipName ?? "");
            SetLabel(this.lblShipAddress, rv.ShipAddress ?? "");
            SetLabel(this.lblShipCity, rv.ShipCity ?? "");
            SetLabel(this.lblShipRegion, rv.ShipRegion ?? "");
            SetLabel(this.lblShipPostalCode, rv.ShipPostalCode ?? "");
            SetLabel(this.lblShipCountry, rv.ShipCountry ?? "");
            SetLabel(this.lblSubtotal, ToMoney(rv.Subtotal));
            SetLabel(this.lblFreight, rv.Freight.HasValue ? ToMoney(rv.Freight.Value) : "");
            SetLabel(this.lblTotal, ToMoney(rv.Total));

            this.BindLines(rv.Lines);

            // 削除の活性：出荷日が NULL のとき（DEC-ORD-78。EV-ORD-201 手順 8 の編集と同じ条件）
            this.btnMains[0].Enabled = !rv.ShippedDate.HasValue;
            this.btnEdit.Enabled = !rv.ShippedDate.HasValue;   // 編集の活性：出荷日が NULL のとき（EV-ORD-201 手順 8・ORD-T4）

            // 商品マスタに無い明細が 1 行以上あれば、警告を 1 つ（DEC-ORD-73）。エラー → 警告 → 情報の順（SetMessages が並べる）
            List<KeyValuePair<OrdTfMessageKind, string>> messages = new List<KeyValuePair<OrdTfMessageKind, string>>(errors);
            foreach (OrdTfDetailLine line in rv.Lines)
            {
                if (line.MissingProduct)
                {
                    messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Warning, MsgMissing));
                    break;
                }
            }
            this.SetMessages(messages);
        }

        /// <summary>明細の表を表示する（割引率は百分率、価格は小数第 3 位を四捨五入して 2 桁、在庫 NULL は空）</summary>
        private void BindLines(List<OrdTfDetailLine> lines)
        {
            DataTable table = new DataTable();
            foreach (object[] c in Columns) table.Columns.Add((string)c[0], typeof(string));

            foreach (OrdTfDetailLine l in lines)
            {
                table.Rows.Add(
                    l.ProductName,
                    ToMoney(l.UnitPrice),
                    ToPercent(l.Discount),
                    ToMoney(Math.Round(l.Price, 2, MidpointRounding.AwayFromZero)),
                    l.Quantity.ToString(CultureInfo.InvariantCulture),
                    l.UnitsInStock.HasValue ? l.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : "",
                    ToMoney(l.Amount));
            }

            this.dgvDetailList.DataSource = table;
            this.dgvDetailList.CurrentCell = null;
            this.dgvDetailList.ClearSelection();
        }

        /// <summary>日付の表示（yyyy/MM/dd。時刻は出さない。NULL は空）</summary>
        private static string ToDateText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }

        /// <summary>金額の表示（通貨記号なしの千区切り＋小数 2 桁）</summary>
        private static string ToMoney(decimal value)
        {
            return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>割引率の百分率の表示（整数なら 15%・0%、端数があれば 12.5%。DEC-ORD-25）</summary>
        private static string ToPercent(decimal discount)
        {
            return (discount * 100m).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        }

        #endregion
    }
}
