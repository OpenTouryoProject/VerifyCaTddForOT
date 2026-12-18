//**********************************************************************************
//* ３層型 サンプル アプリ（出荷ステータス更新ダイアログ）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfShip
//* クラス日本語名  ：出荷ステータス更新ダイアログ（SC-ORD-04）
//*
//* 作成日時        ：2026/12/18
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/18  段 2              新規（Red の土台。要素なし。OrdTfShipCase5）
//*  2026/12/18  実装役            出荷ステータス更新ダイアログを実装（EV-ORD-401〜404。子画面は子画面自身の UOC で B層を呼ぶ：規約 38 回目の決定 2。
//*                                Esc で閉じる：同 38 回目の決定 1）
//*  2026/12/18  実装役            確定・取消は、UOC が終わってから閉じる（積まれた 2 回目の押下の Button.OnClick が DialogResult を戻して閉じなくなるため。段 4 の実測）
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
    /// <summary>ダイアログが閉じた理由（元画面が ShowDialog の戻りの後で読む）</summary>
    public enum OrdTfShipOutcome
    {
        /// <summary>閉じる・窓の ×・Esc（更新しない。元画面は再検索・最新化する）</summary>
        Closed,
        /// <summary>確定・取消が成功した（ResultMessage に完了の知らせ）</summary>
        Done,
        /// <summary>受注が無かった（ERR-NOTFOUND。ResultMessage にエラーの文言。元画面の領域に出す）</summary>
        NotFound
    }

    /// <summary>
    /// 出荷ステータス更新ダイアログ（SC-ORD-04。子 Form。元画面の ShowDialog(this) で開く）。
    /// B層（OrdTfShipInit・OrdTfShipSave・OrdTfShipCancel）は、このダイアログ自身の UOC で呼ぶ（規約「WindowsForms」38 回目の決定 2）。
    /// 完了メッセージ・ERR-NOTFOUND は元画面の共通メッセージ領域に出す（Outcome・ResultMessage で渡す）。
    /// 在庫不足・競合は、このダイアログの共通メッセージ領域に出して留まる。
    /// </summary>
    public class OrdTfShip : OrdTfBaseForm
    {
        #region 定数・公開

        private const string MsgConfirmCancel = "出荷を取り消し、在庫を戻します。よろしいですか？";
        private static readonly Color LateColor = Color.FromArgb(255, 182, 193);

        /// <summary>閉じた理由</summary>
        public OrdTfShipOutcome Outcome = OrdTfShipOutcome.Closed;

        /// <summary>完了の知らせ（Done）またはエラーの文言（NotFound）</summary>
        public string ResultMessage = "";

        #endregion

        #region フィールド

        private readonly int orderId;
        private int rowVersion;
        private bool shipped;
        /// <summary>確定・取消の UOC が終わったら閉じる（UOC の中で Close() すると、呼び出しの間に積まれた押下の Button.OnClick が DialogResult を None に戻し、閉じない）</summary>
        private bool closeAfter = false;

        private readonly Label lblShipOrderId = new Label();
        private readonly Label lblShipCustomerName = new Label();
        private readonly Label lblShipStatus = new Label();
        private readonly Label lblShipRequiredDate = new Label();
        private readonly Label lblShippedDateCaption = new Label();
        private readonly Label lblShipViaCaption = new Label();
        private readonly Label lblFreightCaption = new Label();
        private readonly TextBox txtShippedDate = new TextBox();
        private readonly ComboBox ddlShipVia = new ComboBox();
        private readonly TextBox txtFreight = new TextBox();
        private readonly Label lblShippedDateError = new Label();
        private readonly Label lblShipViaError = new Label();
        private readonly Label lblFreightError = new Label();
        private readonly DataGridView dgvStockList = new DataGridView();
        private readonly Button btnClose = new Button();

        #endregion

        #region 初期処理

        /// <summary>コンストラクタ（接頭辞 btn のボタンは、フレームワークが Load で結線するので、ここで作る）</summary>
        /// <param name="orderId">対象の受注 ID</param>
        public OrdTfShip(int orderId)
        {
            this.orderId = orderId;

            this.SuspendLayout();

            this.Name = "OrdTfShip";
            this.Text = "出荷ステータス更新";
            this.ClientSize = new Size(800, 570);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;

            // 表示項目（I01〜I04）
            this.AddRow("受注 ID", this.lblShipOrderId, "lblShipOrderId", 8);
            this.AddRow("顧客名", this.lblShipCustomerName, "lblShipCustomerName", 32);
            this.AddRow("現在の状況", this.lblShipStatus, "lblShipStatus", 56);
            this.AddRow("要求納期", this.lblShipRequiredDate, "lblShipRequiredDate", 80);

            // 入力（I05〜I07）。項目単位の違反は項目の直下（DEC-CMN-05）
            this.AddCaption(this.lblShippedDateCaption, "lblShippedDateCaption", "出荷日＊", 110);
            this.txtShippedDate.Name = "txtShippedDate";
            this.txtShippedDate.SetBounds(120, 106, 140, 24);
            this.pnlContent.Controls.Add(this.txtShippedDate);
            this.AddError(this.lblShippedDateError, "lblShippedDateError", 132);

            this.AddCaption(this.lblShipViaCaption, "lblShipViaCaption", "配送業者＊", 158);
            this.ddlShipVia.Name = "ddlShipVia";
            this.ddlShipVia.DropDownStyle = ComboBoxStyle.DropDownList;
            this.ddlShipVia.SetBounds(120, 154, 260, 24);
            this.pnlContent.Controls.Add(this.ddlShipVia);
            this.AddError(this.lblShipViaError, "lblShipViaError", 180);

            this.AddCaption(this.lblFreightCaption, "lblFreightCaption", "送料", 206);
            this.txtFreight.Name = "txtFreight";
            this.txtFreight.SetBounds(120, 202, 140, 24);
            this.pnlContent.Controls.Add(this.txtFreight);
            this.AddError(this.lblFreightError, "lblFreightError", 228);

            // 在庫引落の内訳（I08。表示だけの DataGridView）
            this.dgvStockList.Name = "dgvStockList";
            this.dgvStockList.SetBounds(10, 256, 760, 130);
            this.dgvStockList.ReadOnly = true;
            this.dgvStockList.AllowUserToAddRows = false;
            this.dgvStockList.AllowUserToDeleteRows = false;
            this.dgvStockList.AllowUserToResizeRows = false;
            this.dgvStockList.RowHeadersVisible = false;
            this.dgvStockList.AutoGenerateColumns = false;
            this.dgvStockList.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvStockList.ColumnHeadersHeight = 24;
            this.dgvStockList.RowTemplate.Height = 22;
            this.dgvStockList.BackgroundColor = SystemColors.Window;
            this.AddStockColumn("ProductName", "商品名", 400, false);
            this.AddStockColumn("Quantity", "数量", 160, true);
            this.AddStockColumn("UnitsInStock", "現在庫数", 160, true);
            this.pnlContent.Controls.Add(this.dgvStockList);

            // 閉じる（SC-ORD-04-B03。遷移だけのボタンなのでフッタの外。ダイアログ下部）。Esc で閉じる（CancelButton。規約 38 回目の決定 1）。AcceptButton は置かない
            this.btnClose.Name = "btnClose";
            this.btnClose.Text = "閉じる";
            this.btnClose.SetBounds(10, 394, 120, 28);
            this.pnlContent.Controls.Add(this.btnClose);
            this.CancelButton = this.btnClose;

            this.ResumeLayout(false);
        }

        private void AddRow(string caption, Label value, string name, int y)
        {
            Label cap = new Label();
            cap.Text = caption;
            cap.AutoSize = false;
            cap.SetBounds(10, y, 105, 20);
            this.pnlContent.Controls.Add(cap);
            value.Name = name;
            value.AutoSize = false;
            value.SetBounds(120, y, 400, 20);
            SetLabel(value, "");
            this.pnlContent.Controls.Add(value);
        }

        private void AddCaption(Label label, string name, string text, int y)
        {
            label.Name = name;
            label.AutoSize = false;
            label.SetBounds(10, y, 105, 20);
            SetLabel(label, text);
            this.pnlContent.Controls.Add(label);
        }

        private void AddError(Label label, string name, int y)
        {
            label.Name = name;
            label.ForeColor = Color.Firebrick;
            label.AutoSize = false;   // 文字が空でも大きさを持たせる（大きさが 0 だと UIA の木に出ない）
            label.SetBounds(120, y, 500, 20);
            SetLabel(label, "");
            this.pnlContent.Controls.Add(label);
        }

        private void AddStockColumn(string key, string header, int width, bool right)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = "col" + key;
            col.DataPropertyName = key;
            col.HeaderText = header;
            col.Width = width;
            col.ReadOnly = true;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (right) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            this.dgvStockList.Columns.Add(col);
        }

        /// <summary>フォームの初期処理：メインボタンの制御、サービス論理名、出荷情報の読み込み（EV-ORD-401。このダイアログ自身の UOC で B層を呼ぶ）</summary>
        protected override void UOC_FormInit()
        {
            this.Text = "出荷ステータス更新";

            this.btnMains[0].Text = "出荷確定";
            this.btnMains[0].Enabled = true;
            this.btnMains[1].Text = "出荷取消";
            this.btnMains[1].Enabled = false;

            this.InitTransmission();

            OrdTfReturnValue rv = this.CallShipInit();
            if (rv.ErrorFlag)
            {
                // ERR-NOTFOUND：開いてすぐ閉じる。元画面が、エラーを自分の共通メッセージ領域に出す（DEC-ORD-52）。B層の呼び出しではないので BeginInvoke でよい
                this.Outcome = OrdTfShipOutcome.NotFound;
                this.ResultMessage = rv.ErrorMessage;
                this.BeginInvoke((MethodInvoker)delegate { this.Close(); });
                return;
            }
            this.Render(rv);
        }

        #endregion

        #region イベント

        /// <summary>出荷確定・出荷情報を更新（EV-ORD-402。SC-ORD-04-B01。メインボタン 1）。確認は出さない</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnMain1_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoSave(); });
            this.CloseIfRequested();
        }

        /// <summary>出荷取消（EV-ORD-403。SC-ORD-04-B02。メインボタン 2）。UOC の中で確認し、「はい」で B層を呼ぶ（規約 37 回目の決定 1）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnMain2_Click(RcFxEventArgs rcFxEventArgs)
        {
            // 呼び出しの間に積まれた 2 回目の押下は、確認を重ねて出さずに捨てる（規約 31 回目の決定 2）
            if (this.IsBusy) return;
            this.RunGuarded(delegate { this.DoCancel(); });
            this.CloseIfRequested();
        }

        /// <summary>閉じる（EV-ORD-404。SC-ORD-04-B03）：入力を破棄して閉じる。DB は更新しない。元画面が再読み込みする</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnClose_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.Outcome = OrdTfShipOutcome.Closed;
            this.Close();
        }

        #endregion

        #region 処理

        private OrdTfReturnValue CallShipInit()
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfShipInit", "SQL", MyBaseControllerWin.UserInfo);
            pv.OrderID = this.orderId;
            return this.CallBusiness(pv);
        }

        /// <summary>確定・情報更新（EV-ORD-402）</summary>
        private void DoSave()
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfShipSave", "SQL", MyBaseControllerWin.UserInfo);
            pv.OrderID = this.orderId;
            pv.RowVersion = this.rowVersion;
            pv.ShippedDateText = this.txtShippedDate.Text;
            OrdTfComboItem via = this.ddlShipVia.SelectedItem as OrdTfComboItem;
            pv.ShipViaText = via == null ? "" : via.Value;
            pv.FreightText = this.txtFreight.Text;
            pv.DisplayedShipped = this.shipped;
            OrdTfReturnValue rv = this.CallBusiness(pv);

            if (!rv.ErrorFlag)
            {
                this.Finish(OrdTfShipOutcome.Done, "受注 ID " + this.orderId.ToString(CultureInfo.InvariantCulture) + " の出荷情報を更新しました。");
                return;
            }
            this.ShowFailure(rv);
        }

        /// <summary>取消（EV-ORD-403）：確認 → B層</summary>
        private void DoCancel()
        {
            DialogResult answer = MessageBox.Show(this, MsgConfirmCancel, "出荷取消の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfShipCancel", "SQL", MyBaseControllerWin.UserInfo);
            pv.OrderID = this.orderId;
            pv.RowVersion = this.rowVersion;
            OrdTfReturnValue rv = this.CallBusiness(pv);

            if (!rv.ErrorFlag)
            {
                this.Finish(OrdTfShipOutcome.Done, "受注 ID " + this.orderId.ToString(CultureInfo.InvariantCulture) + " の出荷を取り消しました。");
                return;
            }
            this.ShowFailure(rv);
        }

        /// <summary>確定・取消の失敗の扱い：検証＝項目の直下、ERR-NOTFOUND＝閉じて元画面へ、ERR-CONFLICT＝最新で再表示、そのほか（在庫不足など）＝このダイアログの領域に出して留まる</summary>
        private void ShowFailure(OrdTfReturnValue rv)
        {
            List<KeyValuePair<OrdTfMessageKind, string>> messages = new List<KeyValuePair<OrdTfMessageKind, string>>();

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdValidation)
            {
                // 項目単位の違反は、該当項目の直下だけ（共通メッセージ領域には出さない。DEC-CMN-05）。直した項目の違反は消す
                this.ClearFieldErrors();
                for (int i = 0; i < rv.ErrorFields.Count; i++)
                {
                    string text = i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : rv.ErrorMessage;
                    if (string.IsNullOrEmpty(text)) text = rv.ErrorMessage;
                    switch (rv.ErrorFields[i])
                    {
                        case "ShippedDate": SetLabel(this.lblShippedDateError, text); break;
                        case "ShipVia": SetLabel(this.lblShipViaError, text); break;
                        case "Freight": SetLabel(this.lblFreightError, text); break;
                    }
                }
                this.SetMessages(messages);
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                this.Finish(OrdTfShipOutcome.NotFound, rv.ErrorMessage);
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict)
            {
                // 競合：入力を捨て、DB の最新で再表示する（RowVersion・出荷済／未出荷のモードも最新。DEC-ORD-53）
                OrdTfReturnValue latest = this.CallShipInit();
                if (latest.ErrorFlag)
                {
                    this.Finish(OrdTfShipOutcome.NotFound, latest.ErrorMessage);
                    return;
                }
                this.Render(latest);
                messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
                this.SetMessages(messages);
                return;
            }

            // 在庫不足（ERR-BIZ）など：入力値を保持して留まり、エラーをこのダイアログの領域に出す（DEC-ORD-54）
            this.ClearFieldErrors();
            messages.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));
            this.SetMessages(messages);
        }

        /// <summary>UOC の終わり（RunGuarded が、積まれた押下を捨て終わった後）で、閉じる要求があれば閉じる</summary>
        private void CloseIfRequested()
        {
            if (this.closeAfter) this.Close();
        }

        /// <summary>結果を置いて閉じる（元画面が ShowDialog の戻りの後で読む）</summary>
        private void Finish(OrdTfShipOutcome outcome, string message)
        {
            this.Outcome = outcome;
            this.ResultMessage = message;
            this.closeAfter = true;
        }

        #endregion

        #region 表示

        private static void SetLabel(Label label, string text)
        {
            label.Text = text;
            label.AccessibleName = text;
        }

        private void ClearFieldErrors()
        {
            SetLabel(this.lblShippedDateError, "");
            SetLabel(this.lblShipViaError, "");
            SetLabel(this.lblFreightError, "");
        }

        private static string ToDateText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }

        /// <summary>出荷情報を表示する（EV-ORD-401。競合の再表示も通る）：項目・入力・内訳・ボタンの表示名と活性・行バージョン</summary>
        private void Render(OrdTfReturnValue rv)
        {
            this.shipped = rv.ShipIsShipped;
            this.rowVersion = rv.RowVersion;

            SetLabel(this.lblShipOrderId, rv.OrderID.ToString(CultureInfo.InvariantCulture));
            SetLabel(this.lblShipCustomerName, rv.CustomerName ?? "");
            SetLabel(this.lblShipStatus, rv.Status ?? "");
            SetLabel(this.lblShipRequiredDate, ToDateText(rv.RequiredDate));

            this.txtShippedDate.Text = ToDateText(rv.ShipDate);
            this.ddlShipVia.Items.Clear();
            int selected = 0;
            for (int i = 0; i < rv.ShipperOptions.Count; i++)
            {
                OrdTfOption o = rv.ShipperOptions[i];
                this.ddlShipVia.Items.Add(new OrdTfComboItem(o.Text, o.Value));
                if (rv.ShipViaID.HasValue && o.Value == rv.ShipViaID.Value.ToString(CultureInfo.InvariantCulture)) selected = i;
            }
            if (this.ddlShipVia.Items.Count > 0) this.ddlShipVia.SelectedIndex = selected;
            this.txtFreight.Text = rv.Freight.HasValue ? rv.Freight.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
            this.ClearFieldErrors();

            // 在庫引落の内訳：未出荷のときだけ表示（出荷済は表示しない。EV-ORD-401 手順 5-4・6-2）。不足の行は背景色で強調する
            this.dgvStockList.Visible = !this.shipped;
            DataTable table = new DataTable();
            table.Columns.Add("ProductName", typeof(string));
            table.Columns.Add("Quantity", typeof(string));
            table.Columns.Add("UnitsInStock", typeof(string));
            foreach (OrdTfShipStockLine l in rv.StockLines)
            {
                table.Rows.Add(l.ProductName, l.Quantity.ToString(CultureInfo.InvariantCulture),
                    l.UnitsInStock.HasValue ? l.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : "");
            }
            this.dgvStockList.DataSource = table;
            for (int i = 0; i < rv.StockLines.Count && i < this.dgvStockList.Rows.Count; i++)
            {
                this.dgvStockList.Rows[i].DefaultCellStyle.BackColor = rv.StockLines[i].Short ? LateColor : this.dgvStockList.DefaultCellStyle.BackColor;
            }
            this.dgvStockList.CurrentCell = null;
            this.dgvStockList.ClearSelection();

            this.btnMains[0].Text = this.shipped ? "出荷情報を更新" : "出荷確定";
            this.btnMains[0].Enabled = true;
            this.btnMains[1].Text = "出荷取消";
            this.btnMains[1].Enabled = this.shipped;
        }

        #endregion
    }
}
