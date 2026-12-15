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
//**********************************************************************************

using System;
using System.Collections.Generic;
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
    /// 明細は行ごとのコントロール（決定 1）。金額の再計算・在庫の警告・重複の検査・変更の有無は P層。B層はサービス論理名で同期的に呼ぶ。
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

        /// <summary>明細の 1 行（行ごとのコントロール。名前は Relayout で行番号に振り直す）</summary>
        private sealed class Line
        {
            public ComboBox Product = new ComboBox();
            public TextBox Unit = new TextBox();
            public TextBox Discount = new TextBox();
            public Label Price = new Label();
            public TextBox Quantity = new TextBox();
            public Label Stock = new Label();
            public Label Amount = new Label();
            public Button Remove = new Button();
            public Label ErrProduct = new Label();
            public Label ErrUnit = new Label();
            public Label ErrDiscount = new Label();
            public Label ErrQuantity = new Label();

            public int? CurrentProductId;   // 今選んでいる商品（空は null）
            public int? StockValue;         // 在庫（空・商品マスタに無い行は null）
            public bool Missing;            // 商品マスタに無い明細として選んでいるか
            public int PrevIndex;           // 直前に確定した選択（重複・2 回目の選択を戻す先）
            public decimal Amt;             // 最後に求めた明細金額

            public int? OrigProductId;      // 読み込み時の商品（足した行は null）
            public bool OrigMissing;        // 読み込み時に商品マスタに無かったか
            public decimal? OrigUnit;
            public decimal? OrigDiscount;
            public int? OrigQuantity;
        }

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
        private readonly List<Line> lines = new List<Line>();
        private readonly List<int> deletedOriginals = new List<int>();
        private int lastCustomerIndex = 0;
        private bool cancelPending = false;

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
        private readonly Panel pnlLines = new Panel();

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
            string[] capNames = { "capLineProduct", "capLineUnitPrice", "capLineDiscount", "capLinePrice", "capLineQuantity", "capLineStock", "capLineAmount", "capLineOp" };
            string[] capTexts = { "商品＊", "単価＊", "割引率＊", "価格", "数量＊", "在庫", "明細金額", "操作" };
            int[] capX = { 10, 250, 340, 410, 500, 570, 640, 740 };
            for (int i = 0; i < capNames.Length; i++) this.AddCaption(capTexts[i], capNames[i], capX[i], 386);
            this.pnlLines.Name = "pnlLines";
            this.pnlLines.AutoScroll = true;
            this.pnlLines.SetBounds(10, 408, 970, RowHeight * 5 + 4);
            this.pnlContent.Controls.Add(this.pnlLines);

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
                this.ClearErrors();
                this.dupError = false;
                this.deletedOriginals.Clear();
                foreach (Line l in this.lines) this.DisposeLine(l);
                this.lines.Clear();
                this.pnlLines.Controls.Clear();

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
                this.Relayout();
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

        #region 明細の行

        /// <summary>行を足す（el が null なら空行：割引率 0・数量 1。DEC-ORD-39）。読み込みの行は el から</summary>
        private void AddLine(OrdTfEditLine el)
        {
            Line l = new Line();
            this.suppress++;
            try
            {
                l.Product.DropDownStyle = ComboBoxStyle.DropDownList;
                l.Product.SetBounds(0, 0, 230, 24);
                l.Unit.SetBounds(240, 0, 80, 22);
                l.Discount.SetBounds(330, 0, 60, 22);
                l.Quantity.SetBounds(490, 0, 60, 22);
                this.StyleReadOnly(l.Price, 400, 0, 80);
                this.StyleReadOnly(l.Stock, 560, 0, 60);
                this.StyleReadOnly(l.Amount, 630, 0, 90);
                l.Price.TextAlign = ContentAlignment.MiddleRight;
                l.Amount.TextAlign = ContentAlignment.MiddleRight;
                l.Stock.TextAlign = ContentAlignment.MiddleRight;
                l.Remove.Text = "行削除";
                l.Remove.SetBounds(730, 0, 80, 24);
                l.Unit.Text = ""; l.Discount.Text = "0"; l.Quantity.Text = "1";
                this.StyleError(l.ErrProduct, ""); this.StyleError(l.ErrUnit, ""); this.StyleError(l.ErrDiscount, ""); this.StyleError(l.ErrQuantity, "");
                l.ErrProduct.SetBounds(0, 24, 230, 16); l.ErrUnit.SetBounds(240, 24, 80, 16); l.ErrDiscount.SetBounds(330, 24, 60, 16); l.ErrQuantity.SetBounds(490, 24, 60, 16);

                // 商品の選択肢（先頭は空白。廃番でない商品）。読み込み時の廃番・商品マスタに無い商品は、その行の選択肢にだけ足して選択状態を保つ（OD-T3・DEC-ORD-76）
                this.FillProductItems(l);
                if (el != null)
                {
                    string v = el.ProductID.ToString(CultureInfo.InvariantCulture);
                    bool inList = false;
                    foreach (object o in l.Product.Items) if (((OrdTfComboItem)o).Value == v) inList = true;
                    if (!inList) l.Product.Items.Add(new OrdTfComboItem(el.ProductName, v));
                    SelectByValue(l.Product, v);
                    l.CurrentProductId = el.ProductID;
                    l.Missing = el.MissingProduct;
                    l.OrigMissing = el.MissingProduct;
                    l.StockValue = el.MissingProduct ? null : el.UnitsInStock;
                    l.OrigProductId = el.ProductID;
                    l.OrigUnit = el.UnitPrice; l.OrigDiscount = el.Discount; l.OrigQuantity = el.Quantity;
                    l.Unit.Text = el.UnitPrice.ToString("0.####", CultureInfo.InvariantCulture);
                    l.Discount.Text = el.Discount.ToString("0.####", CultureInfo.InvariantCulture);
                    l.Quantity.Text = el.Quantity.ToString(CultureInfo.InvariantCulture);
                    SetLabel(l.Stock, l.StockValue.HasValue ? l.StockValue.Value.ToString(CultureInfo.InvariantCulture) : "");
                }
                l.PrevIndex = l.Product.SelectedIndex;
            }
            finally { this.suppress--; }

            l.Product.SelectedIndexChanged += delegate { this.OnProductChanged(l); };
            l.Unit.TextChanged += delegate { if (!this.Quiet()) this.OnLineText(l, "Unit"); };
            l.Discount.TextChanged += delegate { if (!this.Quiet()) this.OnLineText(l, "Discount"); };
            l.Quantity.TextChanged += delegate { if (!this.Quiet()) this.OnLineText(l, "Quantity"); };
            l.Remove.Click += delegate { this.RemoveLine(l); };

            foreach (Control c in new Control[] { l.Product, l.Unit, l.Discount, l.Price, l.Quantity, l.Stock, l.Amount, l.Remove, l.ErrProduct, l.ErrUnit, l.ErrDiscount, l.ErrQuantity })
                this.pnlLines.Controls.Add(c);
            this.lines.Add(l);
        }

        private void StyleReadOnly(Label l, int x, int y, int w)
        {
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.SetBounds(x, y, w, 20);
            SetLabel(l, "");
        }

        private void FillProductItems(Line l)
        {
            l.Product.Items.Clear();
            foreach (OrdTfOption o in this.productOptions) l.Product.Items.Add(new OrdTfComboItem(o.Text, o.Value));
            if (l.Product.Items.Count > 0) l.Product.SelectedIndex = 0;
        }

        private void DisposeLine(Line l)
        {
            foreach (Control c in new Control[] { l.Product, l.Unit, l.Discount, l.Price, l.Quantity, l.Stock, l.Amount, l.Remove, l.ErrProduct, l.ErrUnit, l.ErrDiscount, l.ErrQuantity })
            {
                this.pnlLines.Controls.Remove(c);
                c.Dispose();
            }
        }

        /// <summary>行の名前（1 始まり。詰めて振る）・位置・行削除の活性（2 行以上のとき。SC-ORD-03-B02）を振り直す</summary>
        private void Relayout()
        {
            for (int i = 0; i < this.lines.Count; i++)
            {
                Line l = this.lines[i];
                int n = i + 1;
                int y = i * RowHeight;
                l.Product.Name = "ddlLineProduct" + n;
                l.Unit.Name = "txtLineUnitPrice" + n;
                l.Discount.Name = "txtLineDiscount" + n;
                l.Price.Name = "lblLinePrice" + n;
                l.Quantity.Name = "txtLineQuantity" + n;
                l.Stock.Name = "lblLineStock" + n;
                l.Amount.Name = "lblLineAmount" + n;
                l.Remove.Name = "cmdLineRemove" + n;
                l.ErrProduct.Name = "lblLineProductError" + n;
                l.ErrUnit.Name = "lblLineUnitPriceError" + n;
                l.ErrDiscount.Name = "lblLineDiscountError" + n;
                l.ErrQuantity.Name = "lblLineQuantityError" + n;
                foreach (Control c in new Control[] { l.Product, l.Unit, l.Discount, l.Price, l.Quantity, l.Stock, l.Amount, l.Remove, l.ErrProduct, l.ErrUnit, l.ErrDiscount, l.ErrQuantity })
                    c.Top = (c == l.ErrProduct || c == l.ErrUnit || c == l.ErrDiscount || c == l.ErrQuantity ? 24 : 0) + y;
                l.Remove.Enabled = this.lines.Count >= 2;
            }
        }

        private void RemoveLine(Line l)
        {
            if (this.lines.Count < 2) return;   // 明細は 1 行以上（ORD-T5。ボタンは非活性）
            if (l.OrigProductId.HasValue) this.deletedOriginals.Add(l.OrigProductId.Value);
            this.lines.Remove(l);
            this.DisposeLine(l);
            this.dupError = false;
            this.Relayout();
            this.RecalcAll();
            this.RefreshMessages();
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

        /// <summary>金額の再計算（DB アクセスなし。10 進数で、明細金額は小数第 3 位を四捨五入。共通仕様 3 節）。入力に違反のある行は再計算しない</summary>
        private void RecalcAll()
        {
            decimal sub = 0m;
            foreach (Line l in this.lines)
            {
                if (!l.CurrentProductId.HasValue)
                {
                    SetLabel(l.Price, ""); SetLabel(l.Amount, ""); l.Amt = 0m;
                    continue;
                }
                decimal u, d; int q;
                bool hasError = l.ErrUnit.Text != "" || l.ErrDiscount.Text != "" || l.ErrQuantity.Text != "";
                if (!hasError)
                {
                    if (UnitOk(l.Unit.Text, out u) && DiscountOk(l.Discount.Text, out d) && QuantityOk(l.Quantity.Text, out q))
                    {
                        decimal price = u * (1m - d);
                        decimal amount = Math.Round(price * q, 2, MidpointRounding.AwayFromZero);
                        SetLabel(l.Price, ToMoney(Math.Round(price, 2, MidpointRounding.AwayFromZero)));
                        SetLabel(l.Amount, ToMoney(amount));
                        l.Amt = amount;
                    }
                    else { SetLabel(l.Price, ""); SetLabel(l.Amount, ""); l.Amt = 0m; }
                }
                sub += l.Amt;
            }
            SetLabel(this.lblSubtotal, ToMoney(sub));
            SetLabel(this.lblTotal, ToMoney(sub + this.lastFreight));
        }

        private void SetServerRows(List<KeyValuePair<OrdTfMessageKind, string>> rows)
        {
            this.serverRows = rows;
            this.RefreshMessages();
        }

        /// <summary>共通メッセージ領域：サーバが出した行 ＋ 画面が足し引きする行（重複のエラー・在庫超過の警告・商品マスタに無い明細の警告）。同じ文言は重ねない</summary>
        private void RefreshMessages()
        {
            List<KeyValuePair<OrdTfMessageKind, string>> m = new List<KeyValuePair<OrdTfMessageKind, string>>(this.serverRows);
            if (this.dupError) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Error, MsgDup));
            bool over = false, missing = false;
            foreach (Line l in this.lines)
            {
                int q;
                if (l.StockValue.HasValue && QuantityOk(l.Quantity.Text, out q) && q > l.StockValue.Value) over = true;
                if (l.Missing) missing = true;
            }
            if (over) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Warning, MsgStock));
            if (missing) m.Add(new KeyValuePair<OrdTfMessageKind, string>(OrdTfMessageKind.Warning, MsgMissing));
            this.SetMessages(m);
        }

        private void ClearErrors()
        {
            foreach (Label e in this.errors.Values) SetLabel(e, "");
            foreach (Line l in this.lines) { SetLabel(l.ErrProduct, ""); SetLabel(l.ErrUnit, ""); SetLabel(l.ErrDiscount, ""); SetLabel(l.ErrQuantity, ""); }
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

        /// <summary>明細の単価・割引率・数量の変更（EV-ORD-307）</summary>
        private void OnLineText(Line l, string field)
        {
            decimal d; int q;
            if (field == "Unit")
            {
                bool ok = UnitOk(l.Unit.Text, out d) || (l.Unit.Text ?? "").Trim() == "";
                SetLabel(l.ErrUnit, ok ? "" : "単価は 0 以上の数値で指定してください。");
            }
            else if (field == "Discount")
            {
                SetLabel(l.ErrDiscount, DiscountOk(l.Discount.Text, out d) ? "" : "割引率は 0 以上 1 以下の数値で指定してください。");
            }
            else
            {
                SetLabel(l.ErrQuantity, QuantityOk(l.Quantity.Text, out q) ? "" : "数量は 1 以上の整数で指定してください。");
            }
            this.RecalcAll();
            this.RefreshMessages();
        }

        #endregion

        #region 商品・顧客の選択

        /// <summary>明細の商品選択の変更（EV-ORD-306）。呼び出しの間の 2 回目の選択は捨て、1 回目の選択に戻す（決定 3）</summary>
        private void OnProductChanged(Line l)
        {
            if (this.Quiet()) return;
            if (this.IsBusy) { this.SetIndex(l.Product, l.PrevIndex); return; }
            if (l.Product.SelectedIndex == l.PrevIndex) return;   // 同じ選択の通知が続けて来ても、1 回だけ処理する

            OrdTfComboItem item = l.Product.SelectedItem as OrdTfComboItem;
            string value = item == null ? "" : item.Value;
            this.dupError = false;
            SetLabel(l.ErrProduct, "");

            // 手順 1：空に戻す（単価・在庫・価格・明細金額を空にする。サーバを呼ばない）
            if (value == "")
            {
                l.CurrentProductId = null; l.StockValue = null; l.Missing = false; l.PrevIndex = l.Product.SelectedIndex;
                this.SuppressedSetText(l.Unit, "");
                SetLabel(l.Stock, "");
                this.RecalcAll(); this.RefreshMessages();
                return;
            }
            int pid = int.Parse(value, CultureInfo.InvariantCulture);

            // 手順 2：重複（元に戻してエラー。サーバを呼ばない。OD-T1）
            foreach (Line o in this.lines)
            {
                if (o != l && o.CurrentProductId.HasValue && o.CurrentProductId.Value == pid)
                {
                    this.SetIndex(l.Product, l.PrevIndex);
                    this.dupError = true;
                    this.RefreshMessages();
                    return;
                }
            }

            // 読み込み時に商品マスタに無かった商品の選び直し：読み込み時の行に戻す（商品の情報を取りに行かない。DEC-ORD-83）
            if (l.OrigMissing && l.OrigProductId.HasValue && l.OrigProductId.Value == pid)
            {
                l.CurrentProductId = pid; l.Missing = true; l.StockValue = null; l.PrevIndex = l.Product.SelectedIndex;
                SetLabel(l.Stock, "");
                this.RecalcAll(); this.RefreshMessages();
                return;
            }

            // 手順 3〜4：商品の情報を取り、単価・在庫を反映する（OD-T2）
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
                l.CurrentProductId = pid; l.Missing = false; l.StockValue = rv.UnitsInStock; l.PrevIndex = l.Product.SelectedIndex;
                this.SuppressedSetText(l.Unit, rv.UnitPrice.HasValue ? rv.UnitPrice.Value.ToString("0.####", CultureInfo.InvariantCulture) : "");
                SetLabel(l.Stock, rv.UnitsInStock.HasValue ? rv.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : "");
                SetLabel(l.ErrUnit, "");
                this.RecalcAll();
                this.RefreshMessages();
            });
        }

        private void SetIndex(ComboBox combo, int index)
        {
            this.suppress++;
            try { combo.SelectedIndex = index; }
            finally { this.suppress--; }
        }

        private void SuppressedSetText(TextBox t, string text)
        {
            this.suppress++;
            try { t.Text = text; }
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

            OrdTfReturnValue rv = null;
            this.RunGuarded(delegate
            {
                OrdTfParameterValue pv = new OrdTfParameterValue(this.Name, "-", "OrdTfCustomer", "SQL", MyBaseControllerWin.UserInfo);
                pv.CustomerID = cid;
                rv = this.CallBusiness(pv);
                if (rv.ErrorFlag)
                {
                    this.BackToListWith(rv, null);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-40）
                    rv = null;
                    return;
                }
                // 手順 3：電話・住所（出荷先の上書きの確認より先）
                SetLabel(this.lblCustomerPhone, rv.CustomerPhone ?? "");
                SetLabel(this.lblCustomerAddress, rv.CustomerAddress ?? "");
            });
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
            this.AddLine(null);
            this.Relayout();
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
            if (this.cancelPending || this.IsBusy) return;
            this.cancelPending = true;
            // 確認は UIA の呼び出しの中でなく、メッセージ ループから出す（32 回目の実測）
            this.BeginInvoke((MethodInvoker)delegate
            {
                try
                {
                    if (this.Snapshot() != this.loadedSnapshot)
                    {
                        DialogResult answer = MessageBox.Show(this, MsgCancel, "キャンセルの確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (answer != DialogResult.Yes) return;   // 取り消し：何もしない
                    }
                    this.RunGuarded(delegate { this.DoLeave(); });
                }
                finally { this.cancelPending = false; }
            });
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
            foreach (Line l in this.lines) { v.Add("L"); v.Add(ValueOf(l.Product)); v.Add(l.Unit.Text); v.Add(l.Discount.Text); v.Add(l.Quantity.Text); }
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
            foreach (Line l in this.lines)
            {
                OrdTfSaveLine s = new OrdTfSaveLine();
                s.ProductIDText = ValueOf(l.Product);
                s.UnitPriceText = l.Unit.Text; s.DiscountText = l.Discount.Text; s.QuantityText = l.Quantity.Text;
                s.OriginalProductID = l.OrigProductId; s.OriginalUnitPrice = l.OrigUnit; s.OriginalDiscount = l.OrigDiscount; s.OriginalQuantity = l.OrigQuantity;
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

            // Lines[i].ProductID・UnitPrice・Discount・Quantity
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(field, @"^Lines\[(\d+)\]\.(\w+)$");
            if (!m.Success) return;
            int idx = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (idx < 0 || idx >= this.lines.Count) return;
            Line l = this.lines[idx];
            switch (m.Groups[2].Value)
            {
                case "ProductID": SetLabel(l.ErrProduct, text); break;
                case "UnitPrice": SetLabel(l.ErrUnit, text); break;
                case "Discount": SetLabel(l.ErrDiscount, text); break;
                case "Quantity": SetLabel(l.ErrQuantity, text); break;
            }
        }

        #endregion
    }
}
