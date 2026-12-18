//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEdit・OrdTfDetailCarry
//* クラス日本語名  ：受注詳細（登録・編集。SC-ORD-03）・次に開く詳細へ運ぶ知らせ
//*
//* 作成日時        ：2026/12/15
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/15  実装役            新規作成（テスト先行の Red 用の土台。要素なし。機能は段 4 で作る）
//*  2026/12/15  実装役            受注詳細（登録・編集）を実装（EV-ORD-301〜309。明細は行ごとのコントロール＝決定 1、
//*                                項目の直下の違反は Label＝決定 2、呼び出し中の 2 回目の選択は捨てる＝決定 3）
//*  2026/12/17  実装役            【段 2 の土台】明細入力表を、編集できる DataGridView（dgvLines）に置き換えた最小の土台（OrdTfEditGridCase5。
//*                                列・読み込み・行の追加・保存の詰め・変更あり判定だけ。再計算・自動入力・検証・削除・選択肢の絞り込みは段 4）
//*  2026/12/18  実装役            B層を呼ぶ標準のイベント（顧客の選択・明細の商品の選択）を、隠しボタンの DoClick() 経由でフレームワークの結線に載せた。
//*                                キャンセルは BeginInvoke をやめ、UOC の中で確認して B層を呼ぶ（cancelPending を廃止。規約 36 回目の決定 7・37 回目の決定 1。OrdTfHiddenBtnCase5）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

using WSIFType_sample;
using WSServer_sample.Business;

using Touryo.Infrastructure.Business.RichClient.Presentation;
using Touryo.Infrastructure.Framework.RichClient.Presentation;

namespace WSClientWin_sample
{
    /// <summary>次に開く詳細（照会）の共通メッセージ領域に出す知らせ（保存の完了・競合と出荷済・出荷済のエラー）。1 回だけ取り出す</summary>
    public static class OrdTfDetailCarry
    {
        /// <summary>知らせ</summary>
        public static List<KeyValuePair<OrdTfMessageKind, string>> Pending = new List<KeyValuePair<OrdTfMessageKind, string>>();

        /// <summary>知らせを取り出して消す</summary>
        /// <returns>取り出した知らせ</returns>
        public static List<KeyValuePair<OrdTfMessageKind, string>> Take()
        {
            List<KeyValuePair<OrdTfMessageKind, string>> taken = Pending;
            Pending = new List<KeyValuePair<OrdTfMessageKind, string>>();
            return taken;
        }
    }

    /// <summary>
    /// 受注詳細（登録・編集。SC-ORD-03）。呼び出し側（一覧の btnNew・詳細の btnEdit）が OrdTfEditInit を呼んで、戻り値を渡して開く。
    /// 明細は編集できる DataGridView（dgvLines。36 回目。土台）。金額の再計算・在庫の警告・重複の検査・変更の有無は P層。B層はサービス論理名で同期的に呼ぶ。
    /// </summary>
    public class OrdTfEdit : OrdTfBaseForm
    {
        #region 定数・型

        private const string MsgNew = "（登録時に採番）";
        private const string MsgDup = "この商品は既に明細に存在します。数量を変更してください。";
        private const string MsgStock = "在庫数を超えています。";
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";
        private const string MsgCancel = "入力内容は保存されません。よろしいですか？";
        private const string MsgOverwrite = "出荷先の入力を、顧客の既定値で上書きします。よろしいですか？";
        private const int RowHeight = 44;

        #endregion

        #region フィールド

        private readonly string mode;                 // new・edit
        private readonly OrdTfReturnValue init;       // 呼び出し側が読み込んだ OrdTfEditInit の戻り値
        private int orderId;
        private int rowVersion;
        private bool loading = false;                 // 画面を組み立てている間（イベントを無視する）
        private int suppress = 0;                     // 選択・文字をプログラムで替えている間（イベントを無視する）
        private string loadedSnapshot = "";           // 読み込んだ入力の値（変更の有無。DEC-ORD-37）
        private readonly string[] autoShip = { "", "", "", "", "", "" };   // 自動で入れた出荷先（DEC-ORD-32）
        private decimal lastFreight = 0m;
        private bool dupError = false;
        private List<KeyValuePair<OrdTfMessageKind, string>> serverRows = new List<KeyValuePair<OrdTfMessageKind, string>>();
        private List<OrdTfOption> productOptions = new List<OrdTfOption>();
        private readonly DataTable linesTable = new DataTable();
        private readonly DataGridView dgvLines = new DataGridView();
        private readonly DataTable productTable = new DataTable();
        private readonly List<int> deletedOriginals = new List<int>();
        private int lastCustomerIndex = 0;
        // 隠しボタン（B層を呼ぶ標準のイベントから DoClick() で UOC に渡す。DoClick() は引数を渡せないので、行の識別はフィールドで受け渡す）
        private HiddenButton btnHdnCustomer, btnHdnProduct;
        private string pendingCustomerId = null;      // 顧客の選択：選んだ顧客 ID
        private OrdTfReturnValue customerResult = null;   // 顧客の選択：B層の戻り値（UOC → 標準のイベント。出荷先の上書きに使う。ERR-NOTFOUND のときは null）
        private DataRow pendingProductRow = null;     // 商品の選択：行
        private int pendingProductId = 0;             // 商品の選択：選んだ商品 ID

        private readonly Label lblOrderId = new Label();
        private readonly ComboBox ddlCustomer = new ComboBox();
        private readonly Label lblCustomerPhone = new Label();
        private readonly Label lblCustomerAddress = new Label();
        private readonly ComboBox ddlEmployee = new ComboBox();
        private readonly TextBox txtOrderDate = new TextBox();
        private readonly TextBox txtRequiredDate = new TextBox();
        private readonly ComboBox ddlShipper = new ComboBox();
        private readonly TextBox txtFreight = new TextBox();
        private readonly TextBox[] txtShip = new TextBox[6];
        private readonly Label lblSubtotal = new Label();
        private readonly Label lblTotal = new Label();
        private readonly Button btnAddLine = new Button();
        private readonly Button btnCancel = new Button();
        private readonly Panel pnlLinesError = new Panel();

        private static readonly string[] ShipNames = { "ShipName", "ShipAddress", "ShipCity", "ShipRegion", "ShipPostalCode", "ShipCountry" };
        private static readonly string[] ShipCaptions = { "出荷先名称", "出荷先住所", "出荷先市区町村", "出荷先地域", "出荷先郵便番号", "出荷先国" };
        private readonly Dictionary<string, Label> errors = new Dictionary<string, Label>();

        #endregion

        #region 初期処理

        /// <summary>コンストラクタ（接頭辞 btn のボタンは、フレームワークが Load で結線するので、ここで作る）</summary>
        /// <param name="mode">モード（new＝登録、edit＝編集）</param>
        /// <param name="orderId">受注 ID（編集のみ）</param>
        /// <param name="init">読み込み済みの OrdTfEditInit の戻り値</param>
        public OrdTfEdit(string mode, int orderId, OrdTfReturnValue init)
        {
            this.mode = mode;
            this.orderId = orderId;
            this.init = init;

            this.SuspendLayout();
            this.Name = "OrdTfEdit";
            this.Text = "受注詳細（登録・編集）";
            this.ClientSize = new Size(1000, 960);

            // 受注情報（I01〜I09）。入力欄の直下に、項目単位の違反の Label（決定 2）
            this.AddCaption("受注 ID", null, 10, 6);
            this.PlaceLabel(this.lblOrderId, "lblOrderId", 110, 6, 230);
            this.AddCaption("顧客＊", "capCustomer", 10, 28);
            this.PlaceCombo(this.ddlCustomer, "ddlCustomer", 110, 28, 300);
            this.AddError("lblCustomerError", 110, 52, 300);
            this.AddCaption("顧客電話番号", null, 10, 72);
            this.PlaceLabel(this.lblCustomerPhone, "lblCustomerPhone", 110, 72, 300);
            this.AddCaption("顧客住所", null, 10, 94);
            this.PlaceLabel(this.lblCustomerAddress, "lblCustomerAddress", 110, 94, 380);
            this.AddCaption("担当者＊", "capEmployee", 10, 118);
            this.PlaceCombo(this.ddlEmployee, "ddlEmployee", 110, 118, 300);
            this.AddError("lblEmployeeError", 110, 142, 300);
            this.AddCaption("受注日＊", "capOrderDate", 10, 162);
            this.PlaceText(this.txtOrderDate, "txtOrderDate", 110, 162, 120);
            this.AddError("lblOrderDateError", 110, 186, 300);
            this.AddCaption("要求納期", "capRequiredDate", 10, 206);
            this.PlaceText(this.txtRequiredDate, "txtRequiredDate", 110, 206, 120);
            this.AddError("lblRequiredDateError", 110, 230, 300);
            this.AddCaption("配送業者", "capShipper", 10, 250);
            this.PlaceCombo(this.ddlShipper, "ddlShipper", 110, 250, 300);
            this.AddError("lblShipperError", 110, 274, 300);
            this.AddCaption("送料", "capFreight", 10, 294);
            this.PlaceText(this.txtFreight, "txtFreight", 110, 294, 120);
            this.AddError("lblFreightError", 110, 318, 300);

            // 出荷先情報（I10〜I15）
            string[] ctl = { "txtShipName", "txtShipAddress", "txtShipCity", "txtShipRegion", "txtShipPostalCode", "txtShipCountry" };
            for (int i = 0; i < 6; i++)
            {
                this.txtShip[i] = new TextBox();
                this.AddCaption(ShipCaptions[i], null, 520, 6 + i * 44);
                this.PlaceText(this.txtShip[i], ctl[i], 640, 6 + i * 44, 320);
                this.AddError("lbl" + ShipNames[i] + "Error", 640, 30 + i * 44, 320);
            }

            // 明細（I16）：追加ボタンは明細表の上部、見出し、行の領域
            this.btnAddLine.Name = "btnAddLine";
            this.btnAddLine.Text = "明細行追加";
            this.btnAddLine.SetBounds(10, 352, 110, 28);
            this.pnlContent.Controls.Add(this.btnAddLine);
            this.BuildGrid();
            this.dgvLines.SetBounds(10, 386, 970, 240);
            this.pnlContent.Controls.Add(this.dgvLines);
            this.pnlLinesError.Name = "pnlLinesError";
            this.pnlLinesError.SetBounds(10, 630, 600, 60);
            this.pnlContent.AutoScroll = true;   // 違反が多くて下へ伸びても、全件を見られる
            this.pnlContent.Controls.Add(this.pnlLinesError);

            // 金額（I17・I18）・キャンセル（B04。画面下部。遷移だけのボタンなのでフッタの外）
            this.AddCaption("小計", null, 620, 640);
            this.PlaceLabel(this.lblSubtotal, "lblSubtotal", 700, 640, 120);
            this.AddCaption("合計", null, 620, 664);
            this.PlaceLabel(this.lblTotal, "lblTotal", 700, 664, 120);
            this.lblSubtotal.TextAlign = ContentAlignment.MiddleRight;
            this.lblTotal.TextAlign = ContentAlignment.MiddleRight;
            this.lblTotal.Font = new Font(this.lblTotal.Font, FontStyle.Bold);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Text = "キャンセル";
            this.btnCancel.SetBounds(10, 700, 120, 28);
            this.pnlContent.Controls.Add(this.btnCancel);

            // 隠しボタン（コンストラクタで足す。UOC_FormInit では結線されない。名前は btn で始める）
            this.btnHdnCustomer = this.AddHiddenButton("btnHdnCustomer");
            this.btnHdnProduct = this.AddHiddenButton("btnHdnProduct");

            this.ResumeLayout(false);
        }

        private void AddCaption(string text, string name, int x, int y)
        {
            Label cap = new Label();
            if (name != null) cap.Name = name;
            cap.Text = text;
            cap.AutoSize = false;
            cap.TextAlign = ContentAlignment.MiddleLeft;
            cap.SetBounds(x, y, 98, 20);
            if (name != null && name.StartsWith("capLine", StringComparison.Ordinal)) cap.Width = 90;
            this.pnlContent.Controls.Add(cap);
        }

        private void PlaceLabel(Label l, string name, int x, int y, int w)
        {
            l.Name = name;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.SetBounds(x, y, w, 20);
            SetLabel(l, "");
            this.pnlContent.Controls.Add(l);
        }

        private void PlaceText(TextBox t, string name, int x, int y, int w)
        {
            t.Name = name;
            t.SetBounds(x, y, w, 22);
            this.pnlContent.Controls.Add(t);
        }

        private void PlaceCombo(ComboBox c, string name, int x, int y, int w)
        {
            c.Name = name;
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.SetBounds(x, y, w, 24);
            this.pnlContent.Controls.Add(c);
        }

        private void AddError(string name, int x, int y, int w)
        {
            Label l = new Label();
            this.StyleError(l, name);
            l.SetBounds(x, y, w, 18);
            this.pnlContent.Controls.Add(l);
            this.errors[name] = l;
        }

        private void StyleError(Label l, string name)
        {
            l.Name = name;
            l.ForeColor = Color.Firebrick;
            l.AutoSize = false;   // 文字が空でも大きさを持たせる（大きさが 0 だと UIA の木に出ない）
            SetLabel(l, "");
        }

        private static void SetLabel(Label label, string text)
        {
            label.Text = text;
            label.AccessibleName = text;
        }

        /// <summary>フォームの初期処理：メインボタン・論理名・読み込み済みの内容の表示（EV-ORD-301）</summary>
        protected override void UOC_FormInit()
        {
            this.Text = "受注詳細（登録・編集）";

            // メインボタン：この画面の機能トランザクションは保存だけ（btnMain2〜5 は非活性のまま）
            this.btnMains[0].Text = "保存";
            this.btnMains[0].Enabled = true;

            this.InitTransmission();

            this.ddlCustomer.SelectedIndexChanged += this.ddlCustomer_SelectedIndexChanged;
            this.txtFreight.TextChanged += delegate { if (this.Quiet()) return; this.OnFreightChanged(); };

            this.Populate(this.init);
            this.SetServerRows(new List<KeyValuePair<OrdTfMessageKind, string>>());
        }

        private bool Quiet() { return this.loading || this.suppress > 0; }

        #endregion

        #region 画面の組み立て（読み込み・再読み込み）

        /// <summary>読み込み済みの内容で画面を組み立てる（登録の初期値・編集の既存データ。EV-ORD-301）。最後に lblOrderId を設定する（読み込みの終わりの印）</summary>
        private void Populate(OrdTfReturnValue rv)
        {
            this.loading = true;
            try
            {
                this.FillCombo(this.ddlCustomer, rv.CustomerOptions);
                this.FillCombo(this.ddlEmployee, rv.EmployeeOptions);
                this.FillCombo(this.ddlShipper, rv.ShipperOptions);
                this.productOptions = rv.ProductOptions ?? new List<OrdTfOption>();
                this.ResetProductTable();
                this.ClearErrors();
                this.dupError = false;
                this.deletedOriginals.Clear();
                this.linesTable.Rows.Clear();
                this.rowInfos.Clear();

                if (this.mode == "new")
                {
                    this.txtOrderDate.Text = DateTime.Today.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                    this.txtRequiredDate.Text = "";
                    this.txtFreight.Text = "0";
                    foreach (TextBox t in this.txtShip) t.Text = "";
                    SetLabel(this.lblCustomerPhone, "");
                    SetLabel(this.lblCustomerAddress, "");
                    for (int i = 0; i < 6; i++) this.autoShip[i] = "";
                    this.AddLine(null);
                }
                else
                {
                    SelectByValue(this.ddlCustomer, rv.EditCustomerID ?? "");
                    SelectByValue(this.ddlEmployee, rv.EditEmployeeID.HasValue ? rv.EditEmployeeID.Value.ToString(CultureInfo.InvariantCulture) : "");
                    SelectByValue(this.ddlShipper, rv.EditShipVia.HasValue ? rv.EditShipVia.Value.ToString(CultureInfo.InvariantCulture) : "");
                    this.txtOrderDate.Text = ToDateText(rv.OrderDate);
                    this.txtRequiredDate.Text = ToDateText(rv.RequiredDate);
                    this.txtFreight.Text = rv.Freight.HasValue ? rv.Freight.Value.ToString("0.####", CultureInfo.InvariantCulture) : "";
                    string[] ship = { rv.ShipName, rv.ShipAddress, rv.ShipCity, rv.ShipRegion, rv.ShipPostalCode, rv.ShipCountry };
                    for (int i = 0; i < 6; i++) { this.txtShip[i].Text = ship[i] ?? ""; this.autoShip[i] = this.txtShip[i].Text; }
                    SetLabel(this.lblCustomerPhone, rv.CustomerPhone ?? "");
                    SetLabel(this.lblCustomerAddress, rv.CustomerAddress ?? "");
                    this.rowVersion = rv.RowVersion;
                    if (rv.EditLines == null || rv.EditLines.Count == 0) this.AddLine(null);
                    else foreach (OrdTfEditLine el in rv.EditLines) this.AddLine(el);
                }
                this.lastCustomerIndex = this.ddlCustomer.SelectedIndex;
                decimal f;
                this.lastFreight = TryDecimal(this.txtFreight.Text, out f) && f >= 0 ? f : 0m;
                this.RecalcAll();
                this.loadedSnapshot = this.Snapshot();
            }
            finally
            {
                this.loading = false;
            }
            SetLabel(this.lblOrderId, this.mode == "new" ? MsgNew : this.orderId.ToString(CultureInfo.InvariantCulture));
        }

        private void FillCombo(ComboBox combo, List<OrdTfOption> options)
        {
            this.suppress++;
            try
            {
                combo.Items.Clear();
                if (options != null) foreach (OrdTfOption o in options) combo.Items.Add(new OrdTfComboItem(o.Text, o.Value));
                if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            }
            finally { this.suppress--; }
        }

        private void SelectByValue(ComboBox combo, string value)
        {
            this.suppress++;
            try
            {
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    OrdTfComboItem item = combo.Items[i] as OrdTfComboItem;
                    if (item != null && item.Value == value) { combo.SelectedIndex = i; return; }
                }
                if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            }
            finally { this.suppress--; }
        }

        private static string ValueOf(ComboBox combo)
        {
            OrdTfComboItem item = combo.SelectedItem as OrdTfComboItem;
            return item == null ? "" : item.Value;
        }

        private static string ToDateText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }

        private static string ToMoney(decimal value)
        {
            return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        #endregion

        #region 明細の行（編集できる DataGridView。規約「WindowsForms」36 回目の決定 2〜6）

        private const string ColProduct = "ProductID", ColUnit = "UnitPrice", ColDiscount = "Discount", ColPrice = "Price",
            ColQuantity = "Quantity", ColStock = "Stock", ColAmount = "Amount";
        private const string MsgLastLine = "明細は 1 行以上必要です。";

        /// <summary>明細の 1 行ぶんの、画面の状態（表の行〔DataRow〕に 1 対 1。行の番号でなく行のデータで持つ）</summary>
        private sealed class RowInfo
        {
            public int? CurrentProductId;   // 今選んでいる商品（空は null）
            public int? PrevProductId;      // 直前に確定した商品（重複・2 回目の選択を戻す先）
            public int? StockValue;         // 在庫（空・商品マスタに無い行は null）
            public bool Missing;            // 商品マスタに無い明細として選んでいるか
            public bool OrigMissing;        // 読み込み時に商品マスタに無かったか
            public int? OrigProductId;      // 読み込み時の商品（足した行は null）
            public decimal Amt;             // 最後に求めた明細金額
            public readonly Dictionary<string, string> Errors = new Dictionary<string, string>();   // 項目単位の違反（項目名 → 文。決定 A-2）
        }

        private readonly Dictionary<DataRow, RowInfo> rowInfos = new Dictionary<DataRow, RowInfo>();
        private bool lastLineError = false;   // 1 行のときの行削除で出した EV-ORD-305 手順 1 のメッセージ

        private static readonly string[] LineFields = { ColProduct, ColUnit, ColDiscount, ColQuantity };
        private static readonly string[] LineFieldNames = { "商品", "単価", "割引率", "数量" };

        private void BuildGrid()
        {
            this.dgvLines.Name = "dgvLines";
            this.dgvLines.AllowUserToAddRows = false;     // 行を足す・消すのは btnAddLine・操作列だけ（EV-ORD-304・305・ORD-T5）
            this.dgvLines.AllowUserToDeleteRows = false;
            this.dgvLines.AutoGenerateColumns = false;
            this.dgvLines.RowHeadersVisible = true;
            this.linesTable.Columns.Add(ColProduct, typeof(int));   // 商品 ID の型にそろえる（規約 36 回目の決定 6）。0 は空（未選択）
            foreach (string c in new[] { ColUnit, ColDiscount, ColPrice, ColQuantity, ColStock, ColAmount }) this.linesTable.Columns.Add(c, typeof(string));
            this.linesTable.Columns.Add("OrigProductId", typeof(int));
            this.linesTable.Columns.Add("OrigUnit", typeof(decimal));
            this.linesTable.Columns.Add("OrigDiscount", typeof(decimal));
            this.linesTable.Columns.Add("OrigQuantity", typeof(int));
            foreach (string c in new[] { "OrigProductId", "OrigUnit", "OrigDiscount", "OrigQuantity" }) this.linesTable.Columns[c].AllowDBNull = true;
            this.productTable.Columns.Add("Text", typeof(string));
            this.productTable.Columns.Add("Value", typeof(int));   // 空の選択肢の値は 0（NULL の項目は、コンボボックス列の確定で選べない：実測）

            DataGridViewComboBoxColumn cp = new DataGridViewComboBoxColumn();
            cp.Name = "colLineProduct"; cp.HeaderText = "商品＊"; cp.DataPropertyName = ColProduct; cp.DataSource = this.productTable;
            cp.DisplayMember = "Text"; cp.ValueMember = "Value"; cp.Width = 230; cp.FlatStyle = FlatStyle.Flat;
            this.dgvLines.Columns.Add(cp);
            this.AddTextColumn("colLineUnitPrice", "単価＊", ColUnit, 80, false);
            this.AddTextColumn("colLineDiscount", "割引率＊", ColDiscount, 70, false);
            this.AddTextColumn("colLinePrice", "価格", ColPrice, 80, true);
            this.AddTextColumn("colLineQuantity", "数量＊", ColQuantity, 70, false);
            this.AddTextColumn("colLineStock", "在庫", ColStock, 70, true);
            this.AddTextColumn("colLineAmount", "明細金額", ColAmount, 100, true);
            DataGridViewButtonColumn cr = new DataGridViewButtonColumn();
            cr.Name = "colLineRemove"; cr.HeaderText = "操作"; cr.Text = "行削除"; cr.UseColumnTextForButtonValue = true; cr.Width = 90;
            this.dgvLines.Columns.Add(cr);
            this.dgvLines.DataSource = this.linesTable;

            // 型変換などの失敗は受けて、ダイアログを出さない（テスト仕様 2.2）
            this.dgvLines.DataError += delegate (object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            // 商品の選択は、選んだ時点で確定する（EV-ORD-306「選択が変更されたとき」。規約 36 回目の決定 5）
            this.dgvLines.CurrentCellDirtyStateChanged += delegate
            {
                if (this.dgvLines.IsCurrentCellDirty && this.dgvLines.CurrentCell is DataGridViewComboBoxCell) this.dgvLines.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            // 空の選択肢（表示の文字が空）を、空（NULL）として確定する
            this.dgvLines.CellParsing += delegate (object s, DataGridViewCellParsingEventArgs e)
            {
                if (e.ColumnIndex == 0 && e.Value is string && ((string)e.Value) == "") { e.Value = 0; e.ParsingApplied = true; }
            };
            // 反映・再計算の起点は CellValueChanged（利用者の確定・プログラムからのセルの書き込み。規約 36 回目の決定 5）
            this.dgvLines.CellValueChanged += this.dgvLines_CellValueChanged;
            this.dgvLines.CellContentClick += this.dgvLines_CellContentClick;
            this.dgvLines.CellPainting += this.dgvLines_CellPainting;
        }

        private void AddTextColumn(string name, string header, string prop, int width, bool readOnly)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.Name = name; c.HeaderText = header; c.DataPropertyName = prop; c.Width = width; c.ReadOnly = readOnly;
            this.dgvLines.Columns.Add(c);
        }

        /// <summary>行を足す（el が null なら空行：割引率 0・数量 1。DEC-ORD-39）。読み込みの行は el から（バインドで入れる。EV-ORD-306 は走らない）</summary>
        private void AddLine(OrdTfEditLine el)
        {
            DataRow r = this.linesTable.NewRow();
            RowInfo ri = new RowInfo();
            r[ColProduct] = 0; r[ColUnit] = ""; r[ColDiscount] = "0"; r[ColPrice] = ""; r[ColQuantity] = "1"; r[ColStock] = ""; r[ColAmount] = "";
            DataTable ownOptions = null;
            if (el != null)
            {
                // 廃番・商品マスタに無い明細は、その行の選択肢にだけ足して選択状態を保つ（OD-T3・DEC-ORD-76・89）
                bool inList = false;
                foreach (DataRow p in this.productTable.Rows) if ((int)p["Value"] == el.ProductID) inList = true;
                if (!inList)
                {
                    ownOptions = this.productTable.Copy();
                    ownOptions.Rows.Add(el.ProductName, el.ProductID);
                }
                r[ColProduct] = el.ProductID;
                r[ColUnit] = el.UnitPrice.ToString("0.####", CultureInfo.InvariantCulture);
                r[ColDiscount] = el.Discount.ToString("0.####", CultureInfo.InvariantCulture);
                r[ColQuantity] = el.Quantity.ToString(CultureInfo.InvariantCulture);
                r[ColStock] = el.MissingProduct || !el.UnitsInStock.HasValue ? "" : el.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture);
                r["OrigProductId"] = el.ProductID; r["OrigUnit"] = el.UnitPrice; r["OrigDiscount"] = el.Discount; r["OrigQuantity"] = el.Quantity;
                ri.CurrentProductId = el.ProductID; ri.PrevProductId = el.ProductID; ri.OrigProductId = el.ProductID;
                ri.Missing = el.MissingProduct; ri.OrigMissing = el.MissingProduct;
                ri.StockValue = el.MissingProduct ? null : el.UnitsInStock;
            }
            this.rowInfos[r] = ri;
            this.linesTable.Rows.Add(r);
            if (ownOptions != null)
            {
                DataGridViewComboBoxCell cell = (DataGridViewComboBoxCell)this.dgvLines.Rows[this.linesTable.Rows.IndexOf(r)].Cells[0];
                cell.DataSource = ownOptions; cell.DisplayMember = "Text"; cell.ValueMember = "Value";
            }
            this.dgvLines.InvalidateColumn(this.dgvLines.Columns["colLineRemove"].Index);
        }

        /// <summary>商品の選択肢（先頭は空白。廃番でない商品。B層が返した並び）</summary>
        private void ResetProductTable()
        {
            this.productTable.Rows.Clear();
            this.productTable.Rows.Add("", 0);
            foreach (OrdTfOption o in this.productOptions)
            {
                int id;
                if (!string.IsNullOrEmpty(o.Value) && int.TryParse(o.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) this.productTable.Rows.Add(o.Text, id);
            }
        }

        private static string Cell(DataRow r, string col)
        {
            if (col == ColProduct) return r[col] == DBNull.Value || (int)r[col] == 0 ? "" : Convert.ToString(r[col], CultureInfo.InvariantCulture);
            return r[col] == DBNull.Value ? "" : Convert.ToString(r[col], CultureInfo.InvariantCulture);
        }

        private RowInfo InfoOf(DataRow r) { RowInfo ri; return this.rowInfos.TryGetValue(r, out ri) ? ri : null; }

        private DataRow RowOf(int gridRowIndex)
        {
            return gridRowIndex >= 0 && gridRowIndex < this.linesTable.Rows.Count ? this.linesTable.Rows[gridRowIndex] : null;
        }

        /// <summary>セルの確定（利用者の確定・選択・プログラムからのセルの書き込み）。反映・再計算の起点（規約 36 回目の決定 5）</summary>
        private void dgvLines_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (this.Quiet() || e.RowIndex < 0) return;
            DataRow r = this.RowOf(e.RowIndex);
            if (r == null) return;
            switch (e.ColumnIndex)
            {
                case 0: this.BeginInvoke((MethodInvoker)delegate { if (this.linesTable.Rows.IndexOf(r) >= 0) this.OnProductChanged(r); }); break;   // 編集の確定が終わってから処理する（呼び出しの間に表を止めるため）
                case 1: this.OnLineText(r, ColUnit); break;
                case 2: this.OnLineText(r, ColDiscount); break;
                case 4: this.OnLineText(r, ColQuantity); break;
            }
        }

        /// <summary>行削除の押下（EV-ORD-305。SC-ORD-03-B02）</summary>
        private void dgvLines_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || this.dgvLines.Columns[e.ColumnIndex].Name != "colLineRemove") return;
            DataRow r = this.RowOf(e.RowIndex);
            if (r != null) this.RemoveLine(r);
        }

        /// <summary>行削除のセルを、明細が 1 行のときは非活性の見た目（灰色）に描く（SC-ORD-03-B02。規約 36 回目の決定 3）。押されたら EV-ORD-305 手順 1 で守る</summary>
        private void dgvLines_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || this.dgvLines.Columns[e.ColumnIndex].Name != "colLineRemove" || this.linesTable.Rows.Count >= 2) return;
            e.PaintBackground(e.CellBounds, true);
            System.Windows.Forms.ButtonRenderer.DrawButton(e.Graphics, e.CellBounds, "行削除", e.CellStyle.Font, false,
                System.Windows.Forms.VisualStyles.PushButtonState.Disabled);
            e.Handled = true;
        }

        private void RemoveLine(DataRow r)
        {
            this.CommitGridEdits();   // 保留中の編集を確定してから削除する（スキル：確認・削除の前に確定）
            RowInfo ri = this.InfoOf(r);
            if (this.linesTable.Rows.Count < 2)
            {
                this.lastLineError = true;   // EV-ORD-305 手順 1：削除せず、メッセージを出す（ORD-T5・ERR-BIZ）
                this.RefreshMessages();
                return;
            }
            if (ri != null && ri.OrigProductId.HasValue) this.deletedOriginals.Add(ri.OrigProductId.Value);
            this.rowInfos.Remove(r);
            this.linesTable.Rows.Remove(r);
            this.dupError = false; this.lastLineError = false;
            this.dgvLines.InvalidateColumn(this.dgvLines.Columns["colLineRemove"].Index);
            this.RecalcAll();
            this.RefreshLineErrors();
            this.RefreshMessages();
        }

        /// <summary>単価・割引率・数量の確定（EV-ORD-307）：違反なら該当のセルに出して再計算しない。違反が無ければ再計算する</summary>
        private void OnLineText(DataRow r, string field)
        {
            RowInfo ri = this.InfoOf(r);
            if (ri == null) return;
            decimal d; int q;
            string text = Cell(r, field), error = null;
            if (field == ColUnit) { if (!(UnitOk(text, out d) || text.Trim() == "")) error = "単価は 0 以上の数値で指定してください。"; }
            else if (field == ColDiscount) { if (!DiscountOk(text, out d)) error = "割引率は 0 以上 1 以下の数値で指定してください。"; }
            else { if (!QuantityOk(text, out q)) error = "数量は 1 以上の整数で指定してください。"; }
            if (error == null) ri.Errors.Remove(field); else ri.Errors[field] = error;
            this.lastLineError = false;
            this.RecalcAll();
            this.RefreshLineErrors();
            this.RefreshMessages();
        }

        /// <summary>項目単位の違反を、該当のセルの印（ErrorText）と、表のすぐ下の文（行の番号と項目の名前を入れる。行の追加・削除で振り直す）に出す（決定 A-2・DEC-CMN-19）</summary>
        private void RefreshLineErrors()
        {
            this.pnlLinesError.Controls.Clear();
            int k = 0;
            for (int i = 0; i < this.linesTable.Rows.Count; i++)
            {
                DataRow r = this.linesTable.Rows[i];
                RowInfo ri = this.InfoOf(r);
                for (int f = 0; f < LineFields.Length; f++)
                {
                    string text = null;
                    if (ri != null) ri.Errors.TryGetValue(LineFields[f], out text);
                    int col = f == 0 ? 0 : f == 1 ? 1 : f == 2 ? 2 : 4;
                    if (i < this.dgvLines.Rows.Count) this.dgvLines.Rows[i].Cells[col].ErrorText = text ?? "";
                    if (text == null) continue;
                    k++;
                    Label l = new Label();
                    l.Name = "lblLinesError" + k;
                    l.AutoSize = false;
                    l.ForeColor = Color.Firebrick;
                    l.SetBounds(0, (k - 1) * 18, 580, 18);
                    SetLabel(l, "行 " + (i + 1) + " の" + LineFieldNames[f] + "：" + text);
                    this.pnlLinesError.Controls.Add(l);
                }
            }
            // 違反の件数に合わせて、表の下の領域を伸ばす（DEC-CMN-19：違反の文言は操作せずに見える形で出す。下のキャンセルと重ねない）
            int h = Math.Max(60, k * 18);
            this.pnlLinesError.Height = h;
            // Top はスクロールしていると表示の座標。下限の 700 にもスクロールの分（AutoScrollPosition.Y。0 以下）を足す
            this.btnCancel.Top = Math.Max(700 + this.pnlContent.AutoScrollPosition.Y, this.pnlLinesError.Top + h + 10);
        }

        /// <summary>商品選択の変更（EV-ORD-306）。読み込み・プログラムからの値の戻しでは走らない（Quiet）。呼び出しの間は、表と行追加を操作できなくする（決定 4）</summary>
        private void OnProductChanged(DataRow r)
        {
            RowInfo ri = this.InfoOf(r);
            if (ri == null) return;
            int? now = r[ColProduct] == DBNull.Value || (int)r[ColProduct] == 0 ? (int?)null : (int)r[ColProduct];
            this.dgvLines.EndEdit();
            if (this.IsBusy) { this.RevertProduct(r, ri.PrevProductId); return; }   // 呼び出しの間の 2 回目の選択は戻す（規約 35 回目の決定 3）
            if (now == ri.PrevProductId) return;   // 同じ値では商品の処理を行わない（規約 36 回目の決定 5）

            this.dupError = false; this.lastLineError = false;
            ri.Errors.Remove(ColProduct);

            // 手順 1：空に戻す（単価・在庫・価格・明細金額を空にする。サーバを呼ばない）
            if (!now.HasValue)
            {
                ri.CurrentProductId = null; ri.StockValue = null; ri.Missing = false; ri.PrevProductId = null;
                this.WriteRow(r, ColUnit, ""); this.WriteRow(r, ColStock, "");
                ri.Errors.Remove(ColUnit);
                this.RecalcAll(); this.RefreshLineErrors(); this.RefreshMessages();
                return;
            }
            int pid = now.Value;

            // 手順 2：重複（元に戻してエラー。サーバを呼ばない。OD-T1）
            foreach (KeyValuePair<DataRow, RowInfo> o in this.rowInfos)
            {
                if (o.Key != r && o.Value.CurrentProductId.HasValue && o.Value.CurrentProductId.Value == pid)
                {
                    this.RevertProduct(r, ri.PrevProductId);
                    this.dupError = true;
                    this.RefreshMessages();
                    return;
                }
            }

            // 読み込み時に商品マスタに無かった商品の選び直し：読み込み時の行に戻す（商品の情報を取りに行かない。DEC-ORD-83）
            if (ri.OrigMissing && ri.OrigProductId.HasValue && ri.OrigProductId.Value == pid)
            {
                ri.CurrentProductId = pid; ri.Missing = true; ri.StockValue = null; ri.PrevProductId = pid;
                this.WriteRow(r, ColStock, "");
                this.RecalcAll(); this.RefreshMessages();
                return;
            }

            // 手順 3〜4：商品の情報を取り、単価・在庫を反映する（OD-T2。自動入力は行へ書き、再計算は 1 回）
            // B層を呼ぶので、隠しボタンの DoClick() でフレームワークの結線に載せる（行・商品 ID はフィールドで渡す）。
            // この OnProductChanged は、CellValueChanged から BeginInvoke で遅らせて呼ばれている（編集の確定〔コンボボックス列の CommitEdit〕が終わってから処理し、呼び出しの間に表を止めるため。規約 36 回目の決定 4・5）
            this.pendingProductRow = r;
            this.pendingProductId = pid;
            this.SetGridBusy(true);
            try { this.btnHdnProduct.DoClick(); }
            finally { this.SetGridBusy(false); this.pendingProductRow = null; this.pendingProductId = 0; }
        }

        /// <summary>
        /// 商品の選択（EV-ORD-306 手順 3〜4）の B層の呼び出しと反映。隠しボタン（btnHdnProduct）の DoClick() から、フレームワークの結線で呼ばれる
        /// （規約 36 回目の決定 7）。呼び出しの間の表の停止・失敗でも戻す処理は、呼び出し側（OnProductChanged）の finally が行う（規約 36 回目の決定 4）
        /// </summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnProduct_Click(RcFxEventArgs rcFxEventArgs)
        {
            DataRow r = this.pendingProductRow;
            int pid = this.pendingProductId;
            if (r == null) return;
            RowInfo ri = this.InfoOf(r);
            if (ri == null) return;
            this.RunGuarded(delegate
            {
                OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfProduct", "SQL", MyBaseControllerWin.UserInfo);
                pv.ProductID = pid;
                OrdTfReturnValue rv = this.CallBusiness(pv);
                if (rv.ErrorFlag)
                {
                    this.BackToListWith(rv, null);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-40）
                    return;
                }
                ri.CurrentProductId = pid; ri.Missing = false; ri.StockValue = rv.UnitsInStock; ri.PrevProductId = pid;
                this.WriteRow(r, ColUnit, rv.UnitPrice.HasValue ? rv.UnitPrice.Value.ToString("0.####", CultureInfo.InvariantCulture) : "");
                this.WriteRow(r, ColStock, rv.UnitsInStock.HasValue ? rv.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : "");
                ri.Errors.Remove(ColUnit);
                this.RecalcAll(); this.RefreshLineErrors(); this.RefreshMessages();
            });
        }

        /// <summary>商品の選択を、直前の選択に戻す（編集の確定の後に、行のデータへ書く）</summary>
        private void RevertProduct(DataRow r, int? previous)
        {
            this.BeginInvoke((MethodInvoker)delegate
            {
                if (this.linesTable.Rows.IndexOf(r) < 0) return;
                this.suppress++;
                try { this.dgvLines.EndEdit(); r[ColProduct] = previous.HasValue ? previous.Value : 0; }
                finally { this.suppress--; }
                this.dgvLines.Refresh();
            });
        }

        /// <summary>行のデータへ書く（自動入力。CellValueChanged は起きない）</summary>
        private void WriteRow(DataRow r, string col, string value)
        {
            this.suppress++;
            try { r[col] = value; }
            finally { this.suppress--; }
        }

        /// <summary>呼び出しの間は、表全体と行追加を操作できなくする（規約 36 回目の決定 4）。応答が来ない・失敗しても、finally で戻す</summary>
        private void SetGridBusy(bool busy)
        {
            if (busy)
            {
                // 無効にすると、フォーカスは次のコントロールへ飛ぶ。有効に戻した後に表のそのセルへ戻すため、先に覚える
                this.busyHadFocus = this.dgvLines.ContainsFocus;
                DataGridViewCell cc = this.dgvLines.CurrentCell;
                this.busyRow = cc != null ? cc.RowIndex : -1;
                this.busyCol = cc != null ? cc.ColumnIndex : -1;
            }
            this.btnAddLine.Enabled = !busy;
            this.dgvLines.Enabled = !busy;
            if (!busy && this.busyHadFocus)
            {
                this.busyHadFocus = false;
                if (this.IsDisposed || !this.dgvLines.IsHandleCreated || !this.dgvLines.Visible) return;
                this.dgvLines.Focus();
                if (this.busyRow >= 0 && this.busyRow < this.dgvLines.RowCount && this.busyCol >= 0 && this.busyCol < this.dgvLines.ColumnCount)
                {
                    DataGridViewCell cell = this.dgvLines.Rows[this.busyRow].Cells[this.busyCol];
                    if (cell.Visible) this.dgvLines.CurrentCell = cell;
                }
            }
        }

        private bool busyHadFocus;
        private int busyRow = -1, busyCol = -1;

        /// <summary>
        /// 保留中の編集を確定する（スキル opentouryo-winforms-crud-screens の CommitGridEdits 相当）。
        /// EndEdit() はセルの編集だけを確定する。行（DataRowView）の保留の編集は、CurrencyManager.EndCurrentEdit() まで確定しない。
        /// </summary>
        private void CommitGridEdits()
        {
            this.dgvLines.EndEdit();
            BindingManagerBase bm = this.BindingContext != null ? this.BindingContext[this.linesTable] : null;
            if (bm != null && bm.Count > 0) bm.EndCurrentEdit();
        }

        #endregion

        #region 再計算・メッセージ


        private static bool TryDecimal(string s, out decimal value)
        {
            return decimal.TryParse((s ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryInt(string s, out int value)
        {
            return int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool UnitOk(string s, out decimal v) { return TryDecimal(s, out v) && v >= 0m; }
        private static bool DiscountOk(string s, out decimal v) { return TryDecimal(s, out v) && v >= 0m && v <= 1m; }
        private static bool QuantityOk(string s, out int v) { return TryInt(s, out v) && v >= 1; }

        /// <summary>金額の再計算（DB アクセスなし。10 進数で、明細金額は小数第 3 位を四捨五入。共通仕様 3 節）。入力に違反のある行は再計算しない（EV-ORD-307 手順 1）</summary>
        private void RecalcAll()
        {
            decimal sub = 0m;
            foreach (DataRow r in this.linesTable.Rows)
            {
                RowInfo ri = this.InfoOf(r);
                if (ri == null) continue;
                if (!ri.CurrentProductId.HasValue)
                {
                    this.WriteRow(r, ColPrice, ""); this.WriteRow(r, ColAmount, ""); ri.Amt = 0m;
                    continue;
                }
                decimal u, d; int q;
                bool hasError = ri.Errors.ContainsKey(ColUnit) || ri.Errors.ContainsKey(ColDiscount) || ri.Errors.ContainsKey(ColQuantity);
                if (!hasError)
                {
                    if (UnitOk(Cell(r, ColUnit), out u) && DiscountOk(Cell(r, ColDiscount), out d) && QuantityOk(Cell(r, ColQuantity), out q))
                    {
                        decimal price = u * (1m - d);
                        decimal amount = Math.Round(price * q, 2, MidpointRounding.AwayFromZero);
                        this.WriteRow(r, ColPrice, ToMoney(Math.Round(price, 2, MidpointRounding.AwayFromZero)));
                        this.WriteRow(r, ColAmount, ToMoney(amount));
                        ri.Amt = amount;
                    }
                    else { this.WriteRow(r, ColPrice, ""); this.WriteRow(r, ColAmount, ""); ri.Amt = 0m; }
                }
                sub += ri.Amt;
            }
            SetLabel(this.lblSubtotal, ToMoney(sub));
            SetLabel(this.lblTotal, ToMoney(sub + this.lastFreight));
        }

        private void SetServerRows(List<KeyValuePair<OrdTfMessageKind, string>> rows)
        {
            this.serverRows = rows;
            this.RefreshMessages();
        }

        /// <summary>共通メッセージ領域：サーバが出した行 ＋ 画面が足し引きする行（重複・1 行のときの行削除のエラー・在庫超過の警告・商品マスタに無い明細の警告）。同じ文言は重ねない</summary>
        private void RefreshMessages()
        {
            List<KeyValuePair<OrdTfMessageKind, string>> m = new List<KeyValuePair<OrdTfMessageKind, string>>(this.serverRows);
            if (this.dupError) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, MsgDup));
            if (this.lastLineError) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, MsgLastLine));
            bool over = false, missing = false;
            foreach (DataRow r in this.linesTable.Rows)
            {
                RowInfo ri = this.InfoOf(r);
                if (ri == null) continue;
                int q;
                if (ri.StockValue.HasValue && QuantityOk(Cell(r, ColQuantity), out q) && q > ri.StockValue.Value) over = true;
                if (ri.Missing) missing = true;
            }
            if (over) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Warning, MsgStock));
            if (missing) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Warning, MsgMissing));
            this.SetMessages(m);
        }

        private void ClearErrors()
        {
            foreach (Label e in this.errors.Values) SetLabel(e, "");
            foreach (RowInfo ri in this.rowInfos.Values) ri.Errors.Clear();
            this.RefreshLineErrors();
        }

        /// <summary>送料の変更（EV-ORD-303）：違反なら項目の直下にエラーを出して再計算しない。空は 0 として扱う（DEC-ORD-01）</summary>
        private void OnFreightChanged()
        {
            decimal f;
            string t = (this.txtFreight.Text ?? "").Trim();
            if (t == "") f = 0m;
            else if (!TryDecimal(t, out f) || f < 0m)
            {
                SetLabel(this.errors["lblFreightError"], "送料は 0 以上の数値で指定してください。");
                return;
            }
            SetLabel(this.errors["lblFreightError"], "");
            this.lastFreight = f;
            this.RecalcAll();
        }

        #endregion

        #region 商品・顧客の選択

        private void SetIndex(ComboBox combo, int index)
        {
            this.suppress++;
            try { combo.SelectedIndex = index; }
            finally { this.suppress--; }
        }

        /// <summary>顧客選択の変更（EV-ORD-302）。呼び出しの間の 2 回目の選択は捨てる（決定 3）</summary>
        private void ddlCustomer_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.Quiet()) return;
            if (this.IsBusy) { this.SetIndex(this.ddlCustomer, this.lastCustomerIndex); return; }

            if (this.ddlCustomer.SelectedIndex == this.lastCustomerIndex) return;   // 同じ選択の通知が続けて来ても、1 回だけ処理する
            string cid = ValueOf(this.ddlCustomer);
            this.lastCustomerIndex = this.ddlCustomer.SelectedIndex;

            // 手順 1：空に戻す（顧客の電話・住所を空にする。出荷先は変えない）
            if (cid == "")
            {
                SetLabel(this.lblCustomerPhone, ""); SetLabel(this.lblCustomerAddress, "");
                return;
            }

            // B層を呼ぶので、隠しボタンの DoClick() でフレームワークの結線に載せる（顧客 ID はフィールドで渡し、戻り値もフィールドで受ける）
            this.pendingCustomerId = cid;
            this.customerResult = null;
            this.btnHdnCustomer.DoClick();
            OrdTfReturnValue rv = this.customerResult;
            this.customerResult = null;
            if (rv == null || this.mode != "new") return;   // 手順 5：編集は出荷先を変えない

            // 手順 4：登録の出荷先の既定値。自動で入れた値から変えた項目があるときだけ確認する（DEC-ORD-32）
            string[] values = { rv.ShipName ?? "", rv.ShipAddress ?? "", rv.ShipCity ?? "", rv.ShipRegion ?? "", rv.ShipPostalCode ?? "", rv.ShipCountry ?? "" };
            bool handEdited = false;
            for (int i = 0; i < 6; i++) if ((this.txtShip[i].Text ?? "") != this.autoShip[i]) handEdited = true;
            if (!handEdited) { this.OverwriteShip(values); return; }

            // 確認は UIA の呼び出しの中でなく、メッセージ ループから出す（32 回目の実測）
            this.BeginInvoke((MethodInvoker)delegate
            {
                DialogResult answer = MessageBox.Show(this, MsgOverwrite, "出荷先の上書き", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes) this.OverwriteShip(values);
            });
        }

        /// <summary>
        /// 顧客の選択（EV-ORD-302 手順 2〜3）の B層の呼び出しと、電話・住所の反映。隠しボタン（btnHdnCustomer）の DoClick() から、フレームワークの結線で呼ばれる
        /// （規約 36 回目の決定 7）。戻り値は customerResult で、呼び出し元（標準のイベント）へ渡す（出荷先の上書きに使う。ERR-NOTFOUND のときは null）
        /// </summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnHdnCustomer_Click(RcFxEventArgs rcFxEventArgs)
        {
            string cid = this.pendingCustomerId;
            this.pendingCustomerId = null;
            this.customerResult = null;
            if (cid == null) return;
            OrdTfReturnValue result = null;
            this.RunGuarded(delegate
            {
                OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfCustomer", "SQL", MyBaseControllerWin.UserInfo);
                pv.CustomerID = cid;
                OrdTfReturnValue rv = this.CallBusiness(pv);
                if (rv.ErrorFlag)
                {
                    this.BackToListWith(rv, null);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-40）
                    return;
                }
                // 手順 3：電話・住所（出荷先の上書きの確認より先）
                SetLabel(this.lblCustomerPhone, rv.CustomerPhone ?? "");
                SetLabel(this.lblCustomerAddress, rv.CustomerAddress ?? "");
                result = rv;
            });
            this.customerResult = result;
        }

        private void OverwriteShip(string[] values)
        {
            this.suppress++;
            try
            {
                for (int i = 0; i < 6; i++) { this.txtShip[i].Text = values[i]; this.autoShip[i] = values[i]; }
            }
            finally { this.suppress--; }
        }

        #endregion

        #region イベント

        /// <summary>明細行の追加（EV-ORD-304。SC-ORD-03-B01）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnAddLine_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.CommitGridEdits();
            this.AddLine(null);
            this.lastLineError = false;
            this.RecalcAll();
            this.RefreshMessages();
        }

        /// <summary>保存（EV-ORD-308。SC-ORD-03-B03。メインボタン 1）</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnMain1_Click(RcFxEventArgs rcFxEventArgs)
        {
            this.RunGuarded(delegate { this.DoSave(); });
        }

        /// <summary>キャンセル（EV-ORD-309。SC-ORD-03-B04）：未保存の変更があれば確認し、遷移元へ戻る</summary>
        /// <param name="rcFxEventArgs">イベントハンドラの共通引数</param>
        protected void UOC_btnCancel_Click(RcFxEventArgs rcFxEventArgs)
        {
            // 呼び出しの間に積まれた 2 回目の押下は、確認を重ねて出さずに捨てる（規約 31 回目の決定 2・IsBusy）
            if (this.IsBusy) return;

            // 確認（MessageBox）と、その後の B層の呼び出しは、UOC の中で行う（規約 37 回目の決定 1。UOC_ABEND・アクセスログを通る。
            // E2E の都合で BeginInvoke などでメッセージ ループへ遅らせない。確認の間は、モーダルなので 2 回目の押下は届かない）
            if (this.Snapshot() != this.loadedSnapshot)
            {
                DialogResult answer = MessageBox.Show(this, MsgCancel, "キャンセルの確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) return;   // 取り消し：何もしない
            }
            this.RunGuarded(delegate { this.DoLeave(); });
        }

        #endregion

        #region 保存・キャンセルの処理

        /// <summary>読み込んだ値からの変更の有無を調べるための、入力の値のまとまり（DEC-ORD-37）</summary>
        private string Snapshot()
        {
            List<string> v = new List<string>
            {
                ValueOf(this.ddlCustomer), ValueOf(this.ddlEmployee), ValueOf(this.ddlShipper),
                this.txtOrderDate.Text, this.txtRequiredDate.Text, this.txtFreight.Text,
            };
            foreach (TextBox t in this.txtShip) v.Add(t.Text);
            this.CommitGridEdits();
            foreach (DataRow r in this.linesTable.Rows) { v.Add("L"); v.Add(Cell(r, ColProduct)); v.Add(Cell(r, ColUnit)); v.Add(Cell(r, ColDiscount)); v.Add(Cell(r, ColQuantity)); }
            return string.Join("\u0001", v);
        }

        /// <summary>キャンセルの戻り：編集は詳細（照会）へ、登録は保持された一覧状態の一覧へ（EV-ORD-309 手順 2）</summary>
        private void DoLeave()
        {
            if (this.mode == "new") { OrdTfNavigator.Switch(this, new OrdTfList()); return; }
            this.ToDetail(null, null);
        }

        /// <summary>受注詳細（照会）へ遷移する。詳細の読み込みが ERR-NOTFOUND なら、保持された一覧状態の一覧へ（pending はそのとき一覧に出す知らせ）</summary>
        /// <param name="carry">詳細に出す知らせ</param>
        /// <param name="listRows">詳細が消えていたとき、一覧に出す知らせ（エラーの前に足す）</param>
        private void ToDetail(List<KeyValuePair<OrdTfMessageKind, string>> carry, List<KeyValuePair<OrdTfMessageKind, string>> listRows)
        {
            OrdTfParameterValue pd = new OrdTfParameterValue(this.Name, "-", "OrdTfDetail", "SQL", MyBaseControllerWin.UserInfo);
            pd.OrderID = this.orderId;
            OrdTfReturnValue detail = this.CallBusiness(pd);
            if (detail.ErrorFlag)
            {
                this.BackToListWith(detail, listRows);
                return;
            }
            if (carry != null) OrdTfDetailCarry.Pending.AddRange(carry);
            OrdTfNavigator.Switch(this, new OrdTfDetail(detail));
        }

        /// <summary>ERR-NOTFOUND で、保持された一覧状態の一覧へ戻る（F-4・DEC-ORD-28・40）</summary>
        private void BackToListWith(OrdTfReturnValue notFound, List<KeyValuePair<OrdTfMessageKind, string>> extra)
        {
            OrdTfState.Pending.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, notFound.ErrorMessage));
            if (extra != null) OrdTfState.Pending.AddRange(extra);
            OrdTfNavigator.Switch(this, new OrdTfList());
        }

        /// <summary>保存（EV-ORD-308）：検証・登録または更新は B層。結果に応じて、詳細・一覧へ遷移するか、画面に留まる</summary>
        private void DoSave()
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfSave", "SQL", MyBaseControllerWin.UserInfo);
            pv.Mode = this.mode;
            pv.OrderID = this.orderId;
            pv.RowVersion = this.rowVersion;
            pv.CustomerID = ValueOf(this.ddlCustomer);
            pv.EmployeeIDText = ValueOf(this.ddlEmployee);
            pv.OrderDateText = this.txtOrderDate.Text;
            pv.RequiredDateText = this.txtRequiredDate.Text;
            pv.ShipViaText = ValueOf(this.ddlShipper);
            pv.FreightText = this.txtFreight.Text;
            pv.ShipName = this.txtShip[0].Text; pv.ShipAddress = this.txtShip[1].Text; pv.ShipCity = this.txtShip[2].Text;
            pv.ShipRegion = this.txtShip[3].Text; pv.ShipPostalCode = this.txtShip[4].Text; pv.ShipCountry = this.txtShip[5].Text;
            this.CommitGridEdits();
            foreach (DataRow r in this.linesTable.Rows)
            {
                OrdTfSaveLine s = new OrdTfSaveLine();
                s.ProductIDText = Cell(r, ColProduct);
                s.UnitPriceText = Cell(r, ColUnit); s.DiscountText = Cell(r, ColDiscount); s.QuantityText = Cell(r, ColQuantity);
                s.OriginalProductID = r["OrigProductId"] == DBNull.Value ? (int?)null : (int)r["OrigProductId"];
                s.OriginalUnitPrice = r["OrigUnit"] == DBNull.Value ? (decimal?)null : (decimal)r["OrigUnit"];
                s.OriginalDiscount = r["OrigDiscount"] == DBNull.Value ? (decimal?)null : (decimal)r["OrigDiscount"];
                s.OriginalQuantity = r["OrigQuantity"] == DBNull.Value ? (int?)null : (int)r["OrigQuantity"];
                pv.SaveLines.Add(s);
            }
            pv.DeletedProductIDs.AddRange(this.deletedOriginals);

            OrdTfReturnValue rv = this.CallBusiness(pv);

            if (!rv.ErrorFlag)
            {
                // 手順 6：完了メッセージ（情報。DEC-ORD-35）を出して、保存した受注の詳細（照会）へ。詳細の表示で消えていたら一覧へエラーと完了の 2 行（DEC-ORD-92）
                this.orderId = rv.OrderID;
                KeyValuePair<OrdTfMessageKind, string> saved = new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Info,
                    "受注 ID " + rv.OrderID.ToString(CultureInfo.InvariantCulture) + " を保存しました。");
                this.ToDetail(new List<KeyValuePair<OrdTfMessageKind, string>> { saved }, new List<KeyValuePair<OrdTfMessageKind, string>> { saved });
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                this.BackToListWith(rv, null);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-28）
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
            {
                // 出荷済のために止まった：入力は捨て、詳細（照会）へ戻してエラーを 1 行（DEC-ORD-100・101）。消えていたら一覧へ NOTFOUND の 1 行（DEC-ORD-102）
                this.ToDetail(new List<KeyValuePair<OrdTfMessageKind, string>> { new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage) }, null);
                return;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict)
            {
                // ERR-CONFLICT：入力を捨てて DB の最新を再表示する（DEC-ORD-34）。再表示で出荷済と分かれば詳細へ（エラー 2 行。DEC-ORD-87）。消えていれば一覧へ（DEC-ORD-93）
                KeyValuePair<OrdTfMessageKind, string> conflict = new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage);
                OrdTfParameterValue pi = new OrdTfParameterValue(this.Name, "-", "OrdTfEditInit", "SQL", MyBaseControllerWin.UserInfo);
                pi.Mode = "edit";
                pi.OrderID = this.orderId;
                OrdTfReturnValue latest = this.CallBusiness(pi);
                if (latest.ErrorFlag)
                {
                    if (latest.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
                    {
                        this.ToDetail(new List<KeyValuePair<OrdTfMessageKind, string>> { conflict, new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, latest.ErrorMessage) },
                            new List<KeyValuePair<OrdTfMessageKind, string>> { conflict });
                        return;
                    }
                    this.BackToListWith(latest, new List<KeyValuePair<OrdTfMessageKind, string>> { conflict });
                    return;
                }
                this.Populate(latest);
                this.SetServerRows(new List<KeyValuePair<OrdTfMessageKind, string>> { conflict });
                return;
            }

            // ERR-VALIDATION：更新せず、入力を保持して画面に留まる。項目単位は項目の直下、関連チェック・個別は共通メッセージ領域に 1 件 1 行（DEC-CMN-04・05）
            this.ClearErrors();
            for (int i = 0; i < rv.ErrorFields.Count; i++)
            {
                string text = i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : "入力内容を確認してください。";
                this.ShowFieldError(rv.ErrorFields[i], text);
            }
            this.RefreshLineErrors();
            List<KeyValuePair<OrdTfMessageKind, string>> rows = new List<KeyValuePair<OrdTfMessageKind, string>>();
            foreach (string m in rv.ErrorMessages) rows.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, m));
            if (rv.ErrorFields.Count == 0 && rv.ErrorMessages.Count == 0 && !string.IsNullOrEmpty(rv.ErrorMessage))
                rows.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, rv.ErrorMessage));   // ERR-DB など（画面の状態は変えない）
            this.dupError = false;
            this.SetServerRows(rows);
        }

        /// <summary>項目単位の違反を、該当入力項目の直下の Label に出す（ErrorFields の名前：CustomerID・EmployeeID・OrderDate・RequiredDate・ShipVia・Freight・Ship*・Lines[i].*）</summary>
        private void ShowFieldError(string field, string text)
        {
            string key;
            switch (field)
            {
                case "CustomerID": key = "lblCustomerError"; break;
                case "EmployeeID": key = "lblEmployeeError"; break;
                case "OrderDate": key = "lblOrderDateError"; break;
                case "RequiredDate": key = "lblRequiredDateError"; break;
                case "ShipVia": key = "lblShipperError"; break;
                case "Freight": key = "lblFreightError"; break;
                default: key = "lbl" + field + "Error"; break;
            }
            Label target;
            if (this.errors.TryGetValue(key, out target)) { SetLabel(target, text); return; }

            // Lines[i].ProductID・UnitPrice・Discount・Quantity：該当の行・項目の違反として持つ（表示は RefreshLineErrors）
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(field, @"^Lines\[(\d+)\]\.(\w+)$");
            if (!m.Success) return;
            int idx = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (idx < 0 || idx >= this.linesTable.Rows.Count) return;
            RowInfo ri = this.InfoOf(this.linesTable.Rows[idx]);
            string name = m.Groups[2].Value;
            if (ri != null && Array.IndexOf(LineFields, name) >= 0) ri.Errors[name] = text;
        }

        #endregion
    }
}
