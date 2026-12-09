//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEdit
//* クラス日本語名  ：受注詳細・登録・編集（SC-ORD-03）の画面コード
//*
//* 作成日時        ：2026/12/05
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/05  実装役            新規作成（EV-ORD-301〜309。OrdTfEditCase13 ケース 3。DEC-ORD-87〜90 を含む）
//*  2026/12/07  実装役            保存の ERR-CONFLICT の後の読み直しで受注が消えていたとき、一覧に ERR-NOTFOUND と ERR-CONFLICT の 2 行を運ぶようにした（OrdTfShipFollowup ケース 3。DEC-ORD-93）
//*  2026/12/09  実装役            編集の保存が出荷済の ERR-BIZ（DEC-ORD-100）で止まったとき、受注詳細へ戻してエラーを出す（DEC-ORD-101。OrdTfTidy）
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

using Touryo.Infrastructure.Business.Presentation;
using Touryo.Infrastructure.CustomControl;
using Touryo.Infrastructure.Framework.Presentation;
using Touryo.Infrastructure.Public.Db;

using ListItem = System.Web.UI.WebControls.ListItem;

namespace WebForms_Sample.Aspx.OrdTf
{
    /// <summary>
    /// 受注詳細（SC-ORD-03）の画面コード（登録・編集）
    /// 今の入力・読み込み時の明細・自動で入れた出荷先などは画面モデル（OrdTfEditModel）として ViewState に持つ。
    /// ポストバックのたびに、(1) 画面の入力をモデルへ読み込み、(2) イベントがモデルを直し、(3) PreRender でモデルから画面を描き直す。
    /// 値を変える操作（顧客・商品の選択、単価・割引率・数量・送料の確定、明細行追加・行削除）は、サーバへのポストバックで反映する。
    /// 確認ダイアログ（出荷先の上書き・キャンセル）は ShowYesNoMessageDialog。どちらの確認かは、モデルの Dialog で持つ。
    /// </summary>
    public partial class OrdTfEdit : MyBaseController
    {
        #region 定数

        /// <summary>一覧への復帰の URL（保持された一覧状態を復元する）</summary>
        private const string ListBackUrl = "~/Aspx/OrdTf/OrdTf.aspx?back=1";

        /// <summary>B層呼び出しの分離レベル（一覧・詳細と同じ）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        /// <summary>ViewState のキー：画面モデル</summary>
        private const string ModelKey = "OrdTfEditModel";

        /// <summary>警告：在庫数を超えている（DEC-ORD-44）</summary>
        private const string MsgStock = "在庫数を超えています。";

        /// <summary>警告：商品マスタに無い明細がある（DEC-ORD-73）</summary>
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";

        /// <summary>エラー：商品が重複している（EV-ORD-306 手順 2）</summary>
        private const string MsgDup = "この商品は既に明細に存在します。数量を変更してください。";

        /// <summary>確認：キャンセル（F-3。EV-ORD-309）</summary>
        private const string MsgCancel = "入力内容は保存されません。よろしいですか？";

        /// <summary>日付が入力途中・形式の違反のときの文言（画面の script が出すものと同じ文言。同じ欄に 2 種類を出さない。決定 9）</summary>
        private const string MsgDate = "日付は yyyy/MM/dd の形式で指定してください。";

        /// <summary>確認：出荷先の上書き（EV-ORD-302 手順 4。文言は定めない。DEC-ORD-33）</summary>
        private const string MsgOverwrite = "入力済みの出荷先を、選択した顧客の住所で上書きします。よろしいですか？";

        /// <summary>項目の検査の文言（画面で検査する項目。EV-ORD-303・307）</summary>
        private const string MsgFreight = "送料は 0 以上の数値で入力してください。";
        private const string MsgUnitPrice = "単価は 0 以上の数値で入力してください。";
        private const string MsgDiscount = "割引率は 0 以上 1 以下の数値で入力してください。";
        private const string MsgQuantity = "数量は 1 以上の整数で入力してください。";

        /// <summary>確認ダイアログの種類（モデルの Dialog）</summary>
        private const string DialogOverwrite = "Overwrite";
        private const string DialogCancel = "Cancel";

        #endregion

        #region 画面モデルの保持

        /// <summary>画面モデル（ポストバックのたびに ViewState から読み、画面の入力を重ねる）</summary>
        private OrdTfEditModel model;

        /// <summary>画面の入力を読み込む前の、行ごとの（商品 ID、選択中の商品の文言）。商品の選択の重複で元に戻すために持つ</summary>
        private List<KeyValuePair<string, string>> oldProducts = new List<KeyValuePair<string, string>>();

        /// <summary>画面モデル。初回は UOC_FormInit が作る。ポストバックでは、最初に使われたときに ViewState から読み、画面の入力を重ねる</summary>
        private OrdTfEditModel M
        {
            get
            {
                if (this.model == null)
                {
                    this.model = this.ViewState[ModelKey] as OrdTfEditModel;
                    if (this.model == null)
                    {
                        // ViewState が無い（想定外）：一覧へ戻す
                        this.model = new OrdTfEditModel();
                        this.model.Lines.Add(new OrdTfEditRow());
                        this.FxRedirect(ListBackUrl);
                        return this.model;
                    }
                    foreach (OrdTfEditRow l in this.model.Lines)
                    {
                        this.oldProducts.Add(new KeyValuePair<string, string>(l.ProductID, l.SelName));
                    }
                    this.ReadControls(this.model);
                    // 画面の script が送信の前に付ける、入力途中・形式の違反の日付の欄（ブラウザは入力途中の日付を空として送るので、この印で知る）
                    string bad = this.Request.Form["dateBad"];
                    this.model.BadDates = new List<string>(string.IsNullOrEmpty(bad) ? new string[0] : bad.Split(','));
                }
                return this.model;
            }
        }

        #endregion

        #region Page LoadのUOCメソッド

        /// <summary>Page LoadのUOCメソッド（個別：初回Load）。受注詳細（登録・編集）のページ読み込み（EV-ORD-301）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
            this.SetFooterButtons();

            bool isEdit = this.Request.QueryString["mode"] == "edit";
            int id = 0;
            if (isEdit && !int.TryParse(this.Request.QueryString["id"], NumberStyles.None, CultureInfo.InvariantCulture, out id))
            {
                // 受注 ID が無い・数値でない URL は定めない。保持された一覧状態の一覧へ戻す（メッセージなし）
                this.FxRedirect(ListBackUrl);
                return;
            }

            OrdTfReturnValue rv = this.CallEditInit(isEdit ? "edit" : "new", id);
            if (rv.ErrorFlag)
            {
                if (rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
                {
                    // 出荷済は編集させず、詳細（照会）へ戻す（手順 3-2。ERR-BIZ）
                    OrdTfDetailNotice.Put(true, rv.ErrorMessage);
                    this.FxRedirect(DetailUrl(id));
                    return;
                }
                // 受注が無い（ERR-NOTFOUND）：保持された一覧状態の一覧へ（DEC-ORD-28）
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, rv.ErrorMessage);
                this.FxRedirect(ListBackUrl);
                return;
            }

            // 選択肢の構築（手順 1）。ポストバックでは各コントロールの ViewState が持つ
            BindOptions(this.CustomerID, rv.CustomerOptions);
            BindOptions(this.EmployeeID, rv.EmployeeOptions);
            BindOptions(this.ShipVia, rv.ShipperOptions);

            OrdTfEditModel m = BuildModel(rv, isEdit);
            m.Initial = Snapshot(m);
            this.model = m;
        }

        /// <summary>Page LoadのUOCメソッド（個別：Post Back）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
            // マスタ上のボタンの状態は ViewState で復元されるが、毎回明示する
            this.SetFooterButtons();
        }

        #endregion

        #region イベント ハンドラ（ボタン）

        /// <summary>
        /// 保存（EV-ORD-308）。マスタ上の btnMain1（保存）の Click。
        /// 成功は詳細へ Redirect（完了メッセージは Session の 1 回だけ出す値で運ぶ。再読み込みで二重登録しない）。
        /// ERR-CONFLICT は入力を捨てて最新を読み直す。ERR-NOTFOUND は一覧へ。検証エラーは入力値を保持して画面に留まる。
        /// 業務例外（BusinessApplicationException）は B層が ErrorFlag に変えて返す（ここで catch しない）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_footerScreen_btnMain1_Click(FxEventArgs fxEventArgs)
        {
            OrdTfEditModel m = this.M;

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfSave", "SQL", this.UserInfo);
            pv.Mode = m.Mode;
            pv.OrderID = m.OrderID;
            pv.RowVersion = m.RowVersion;
            pv.CustomerID = m.CustomerID;
            pv.EmployeeIDText = m.EmployeeID;
            pv.OrderDateText = ToSlashDate(m.OrderDate);   // type="date" の yyyy-MM-dd を B層の yyyy/MM/dd に直す（合わない値はそのまま）
            pv.RequiredDateText = ToSlashDate(m.RequiredDate);
            pv.ShipViaText = m.ShipVia;
            pv.FreightText = m.Freight;
            pv.ShipName = m.ShipName;
            pv.ShipAddress = m.ShipAddress;
            pv.ShipCity = m.ShipCity;
            pv.ShipRegion = m.ShipRegion;
            pv.ShipPostalCode = m.ShipPostalCode;
            pv.ShipCountry = m.ShipCountry;
            foreach (OrdTfEditRow l in m.Lines)
            {
                OrdTfSaveLine sl = new OrdTfSaveLine();
                sl.ProductIDText = l.ProductID;
                sl.UnitPriceText = l.UnitPrice;
                sl.DiscountText = l.Discount;
                sl.QuantityText = l.Quantity;
                // 読み込み時の明細（画面の主張。ViewState が持つ。B層が DB で確かめる。DEC-ORD-49）
                int op, oq; decimal ou, od;
                sl.OriginalProductID = int.TryParse(l.OrigProductID, NumberStyles.Integer, CultureInfo.InvariantCulture, out op) ? (int?)op : null;
                sl.OriginalUnitPrice = decimal.TryParse(l.OrigUnitPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out ou) ? (decimal?)ou : null;
                sl.OriginalDiscount = decimal.TryParse(l.OrigDiscount, NumberStyles.Number, CultureInfo.InvariantCulture, out od) ? (decimal?)od : null;
                sl.OriginalQuantity = int.TryParse(l.OrigQuantity, NumberStyles.Integer, CultureInfo.InvariantCulture, out oq) ? (int?)oq : null;
                pv.SaveLines.Add(sl);
            }
            foreach (string d in m.Deleted)
            {
                int p;
                if (int.TryParse(d, NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) pv.DeletedProductIDs.Add(p);
            }
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                // 手順 6：完了メッセージ（情報。DEC-ORD-35）を持たせて、詳細（照会）へ遷移する
                OrdTfDetailNotice.Put(false, "受注 ID " + rv.OrderID.ToString(CultureInfo.InvariantCulture) + " を保存しました。");
                return DetailUrl(rv.OrderID);
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict)
            {
                // ERR-CONFLICT：更新を取り消し、入力を捨てて DB の最新を再表示する（DEC-ORD-34）。
                // 読み直した受注が出荷済なら、詳細へ戻し、このエラーも一緒に出す（DEC-ORD-87）
                OrdTfReturnValue fresh = this.CallEditInit("edit", m.OrderID);
                if (fresh.ErrorFlag)
                {
                    if (fresh.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
                    {
                        OrdTfDetailNotice.Put(true, rv.ErrorMessage);
                        OrdTfDetailNotice.Put(true, fresh.ErrorMessage);
                        return DetailUrl(m.OrderID);
                    }
                    // 読み直しで受注が消えていた（ERR-NOTFOUND）：一覧へ戻し、ERR-NOTFOUND と、捨てられた理由の ERR-CONFLICT の 2 行を出す（DEC-ORD-93）
                    OrdTfListState.PutMessages(OrdTfListState.ErrorKey, fresh.ErrorMessage, rv.ErrorMessage);
                    return ListBackUrl;
                }
                OrdTfEditModel nm = BuildModel(fresh, true);
                nm.Errors.Add(rv.ErrorMessage);
                nm.Initial = Snapshot(nm);
                this.model = nm;   // 描き直しでは、送られた値でなく最新に置き換える（C-36）
                return string.Empty;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, rv.ErrorMessage);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-28）
                return ListBackUrl;
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
            {
                // ERR-BIZ（DB の受注が出荷済。DEC-ORD-100）：入力を捨て、受注詳細（照会）へ戻してエラーを 1 行出す（DEC-ORD-101）。詳細が DB の今の受注を出す
                OrdTfDetailNotice.Put(true, rv.ErrorMessage);
                return DetailUrl(m.OrderID);
            }

            // ERR-VALIDATION：更新せず、入力値を保持して画面に留まる。項目単位は項目の直下、関連チェック・個別は共通メッセージ領域（DEC-CMN-04・05）
            m.Errors.Clear();
            m.FieldErrors.Clear();
            foreach (OrdTfEditRow l in m.Lines) l.ClearErrors();

            // 廃番になった商品の選択を、その行の選択肢だけに残すため、選択肢を最新にする（DEC-ORD-89）
            OrdTfReturnValue init = this.CallEditInit("new", 0);
            if (!init.ErrorFlag) m.Products = init.ProductOptions;

            for (int i = 0; i < rv.ErrorFields.Count; i++)
            {
                string key = rv.ErrorFields[i];
                string text = i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : "入力内容を確認してください。";
                Match mt = Regex.Match(key, @"^Lines\[(\d+)\]\.(\w+)$");
                if (mt.Success)
                {
                    int idx = int.Parse(mt.Groups[1].Value, CultureInfo.InvariantCulture);
                    if (idx < m.Lines.Count) m.Lines[idx].SetError(mt.Groups[2].Value, text);
                }
                else
                {
                    m.FieldErrors[key] = text;
                }
            }
            // 業務のエラーは 1 件 1 行（まとめない。規約）
            foreach (string em in rv.ErrorMessages) m.Errors.Add(em);
            return string.Empty;
        }

        /// <summary>明細行追加（EV-ORD-304）。空行（割引率 0・数量 1）を足す。既存の入力は残る</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_btnAddLine_Click(FxEventArgs fxEventArgs)
        {
            this.M.Lines.Add(new OrdTfEditRow());
            return string.Empty;
        }

        /// <summary>
        /// キャンセル（EV-ORD-309）。変更が無ければ（読み込み時の入力と同じなら。DEC-ORD-37）確認なしで戻る。変更があれば確認する（F-3）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（確認を出すときは遷移しないので空）</returns>
        protected string UOC_btnCancel_Click(FxEventArgs fxEventArgs)
        {
            OrdTfEditModel m = this.M;
            // 入力途中の日付がある欄は「変更あり」とみなす（サーバは空として受けるので、画面の script の印で知る。決定 8）
            if (m.BadDates.Count == 0 && Snapshot(m) == m.Initial) return CancelUrl(m);

            m.PendingBad = new List<string>(m.BadDates);
            m.Dialog = DialogCancel;
            this.ShowYesNoMessageDialog("OrdTfCancelConfirm", MsgCancel, "確認");
            return string.Empty;
        }

        /// <summary>確認の「はい」（別のポストバック）。キャンセルなら戻る。出荷先の上書きなら、選んだ顧客の値で上書きする</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_Yes_Click(FxEventArgs parentFxEventArgs)
        {
            OrdTfEditModel m = this.M;
            string dialog = m.Dialog;
            m.Dialog = "";

            if (dialog == DialogCancel)
            {
                this.FxRedirect(CancelUrl(m));
            }
            else if (dialog == DialogOverwrite && m.Pending != null)
            {
                ApplyShip(m, m.Pending);
                m.Pending = null;
            }
        }

        /// <summary>確認の「いいえ」（別のポストバック）。何もしない（キャンセルは編集のまま。上書きは出荷先をそのまま）</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_No_Click(FxEventArgs parentFxEventArgs)
        {
            this.ClearDialog();
        }

        /// <summary>確認の「×」（別のポストバック）。何もしない</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_X_Click(FxEventArgs parentFxEventArgs)
        {
            this.ClearDialog();
        }

        private void ClearDialog()
        {
            OrdTfEditModel m = this.M;
            if (m.Dialog == DialogCancel)
            {
                // 入力途中の日付があるままキャンセルを取り消したら、その後の描き直しで、その欄の直下に形式の違反を出す（決定 9。次の送信では出さない）
                m.ShowBad = new List<string>(m.PendingBad);
            }
            m.PendingBad = new List<string>();
            m.Dialog = "";
            m.Pending = null;
        }

        #endregion

        #region イベント ハンドラ（値を変える操作。AutoPostBack）

        /// <summary>顧客の選択（EV-ORD-302）。顧客情報を反映し、登録では出荷先の既定値を入れる（手入力があれば確認）。編集では出荷先を変えない</summary>
        protected void CustomerID_Changed(object sender, EventArgs e)
        {
            OrdTfEditModel m = this.M;
            string id = m.CustomerID;
            if (string.IsNullOrEmpty(id))
            {
                m.CustomerPhone = "";   // 空に戻すと顧客情報だけ消す（手順 1。出荷先はそのまま）
                m.CustomerAddress = "";
                return;
            }

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfCustomer", "SQL", this.UserInfo);
            pv.CustomerID = id;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag)
            {
                // 他の利用者が消した顧客（ERR-NOTFOUND）：保持された一覧状態の一覧へ（手順 2・DEC-ORD-40）
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, rv.ErrorMessage);
                this.FxRedirect(ListBackUrl);
                return;
            }

            m.CustomerPhone = rv.CustomerPhone;
            m.CustomerAddress = rv.CustomerAddress;
            if (m.Mode == "edit") return;   // 手順 5：編集では出荷先を変えない（受注時点の値を保持）

            string[] vals = { rv.ShipName, rv.ShipAddress, rv.ShipCity, rv.ShipRegion, rv.ShipPostalCode, rv.ShipCountry };
            string[] cur = CurrentShip(m);
            bool typed = false;
            for (int i = 0; i < 6; i++)
            {
                if (cur[i] != m.Auto[i]) typed = true;   // 自動で入れた値と違う項目があれば、利用者が入力したとみなす（DEC-ORD-32）
            }
            if (typed)
            {
                m.Pending = vals;
                m.Dialog = DialogOverwrite;
                this.ShowYesNoMessageDialog("OrdTfOverwriteConfirm", MsgOverwrite, "確認");
                return;
            }
            ApplyShip(m, vals);
        }

        /// <summary>送料の確定（EV-ORD-303）。不正値は項目の直下にエラーを出し、合計は変えない（再計算は描き直しのときに、正しい値のときだけ行う）</summary>
        protected void Freight_Changed(object sender, EventArgs e)
        {
            OrdTfEditModel m = this.M;
            string t = (m.Freight ?? "").Trim();
            decimal f;
            bool ok = t == "" || (TryDec(t, out f) && f >= 0m);
            if (ok) m.FieldErrors.Remove("Freight"); else m.FieldErrors["Freight"] = MsgFreight;
        }

        /// <summary>明細の商品の選択（EV-ORD-306）。重複は元に戻してエラー、空は行の値を消す、商品マスタに無い行は読み込み時の行に戻す、それ以外は単価と在庫を取る</summary>
        protected void LineProduct_Changed(object sender, EventArgs e)
        {
            OrdTfEditModel m = this.M;
            int i = RowIndexOf(sender);
            if (i < 0 || i >= m.Lines.Count) return;
            OrdTfEditRow ln = m.Lines[i];
            string pid = ln.ProductID;

            if (pid == "")
            {
                ln.UnitPrice = "";   // 手順 1：空に戻すと行の値（単価・在庫・価格・金額）が消える
                ln.Stock = "";
                return;
            }

            int pidValue;
            KeyValuePair<string, string> prev = i < this.oldProducts.Count ? this.oldProducts[i] : new KeyValuePair<string, string>("", "");
            if (!int.TryParse(pid, NumberStyles.Integer, CultureInfo.InvariantCulture, out pidValue))
            {
                ln.ProductID = prev.Key;
                ln.SelName = prev.Value;
                return;
            }

            bool dup = false;
            for (int k = 0; k < m.Lines.Count; k++)
            {
                if (k != i && m.Lines[k].ProductID == pid) dup = true;
            }
            if (dup)
            {
                // 手順 2：重複は選択を元に戻してエラー（既存の警告は消さない。DEC-ORD-84）
                ln.ProductID = prev.Key;
                ln.SelName = prev.Value;
                m.Errors.Remove(MsgDup);
                m.Errors.Add(MsgDup);
                return;
            }
            m.Errors.Remove(MsgDup);   // 次の商品の選択で消す（消す時機は定めない。DEC-ORD-84）

            if (ln.Missing && pid == ln.OrigProductID)
            {
                // DEC-ORD-83：読み込み時から商品マスタに無い行の商品を選び直したら、読み込み時の行に戻す。
                // 商品の情報は取りに行かず（取れない）、単価・割引率・数量は今の入力のまま、在庫は空にする。警告は DEC-ORD-82 (b) のとおり再び出る
                ln.Stock = "";
                ln.ProductError = "";
                return;
            }

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfProduct", "SQL", this.UserInfo);
            pv.ProductID = pidValue;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag)
            {
                // 他の利用者が消した商品（ERR-NOTFOUND）：保持された一覧状態の一覧へ（手順 3・DEC-ORD-40）
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, rv.ErrorMessage);
                this.FxRedirect(ListBackUrl);
                return;
            }
            ln.ProductError = "";
            ln.UnitPrice = rv.UnitPrice.HasValue ? rv.UnitPrice.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";   // 手順 4
            ln.Stock = rv.UnitsInStock.HasValue ? rv.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : "";
            ln.UnitPriceError = "";
        }

        /// <summary>明細の単価の確定（EV-ORD-307）</summary>
        protected void LineUnitPrice_Changed(object sender, EventArgs e) { this.CheckRowField(sender, 0); }

        /// <summary>明細の割引率の確定（EV-ORD-307）</summary>
        protected void LineDiscount_Changed(object sender, EventArgs e) { this.CheckRowField(sender, 1); }

        /// <summary>明細の数量の確定（EV-ORD-307）</summary>
        protected void LineQuantity_Changed(object sender, EventArgs e) { this.CheckRowField(sender, 2); }

        /// <summary>明細の項目を検査して、項目の直下のエラーを決める。不正値のときは再計算しない（描き直しのときに、正しい値のときだけ行う）</summary>
        private void CheckRowField(object sender, int kind)
        {
            OrdTfEditModel m = this.M;
            int i = RowIndexOf(sender);
            if (i < 0 || i >= m.Lines.Count) return;
            OrdTfEditRow ln = m.Lines[i];
            string text;
            if (kind == 0) text = CheckUnitPrice(ln.UnitPrice);
            else if (kind == 1) text = CheckDiscount(ln.Discount);
            else text = CheckQuantity(ln.Quantity);
            if (kind == 0) ln.UnitPriceError = text;
            else if (kind == 1) ln.DiscountError = text;
            else ln.QuantityError = text;
        }

        /// <summary>明細入力表の行のイベント：行削除（EV-ORD-305）</summary>
        protected void LineList_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveLine") return;
            OrdTfEditModel m = this.M;
            GridViewRow row = ((Control)e.CommandSource).NamingContainer as GridViewRow;
            if (row == null) return;
            int i = row.RowIndex;
            if (i < 0 || i >= m.Lines.Count) return;
            if (m.Lines.Count < 2) return;   // 手順 1：1 行のときは削除できない

            OrdTfEditRow ln = m.Lines[i];
            if (ln.OrigProductID != "") m.Deleted.Add(ln.OrigProductID);   // 読み込み時に存在した行は、保存時に削除対象として扱う（EV-ORD-308）。この時点では DB を更新しない
            m.Lines.RemoveAt(i);
        }

        /// <summary>明細入力表の行の描画：選択肢・入力値・項目の直下のエラー・行削除の活性（1 行のときは非活性）</summary>
        protected void LineList_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            OrdTfEditRow ln = (OrdTfEditRow)e.Row.DataItem;
            OrdTfEditModel m = this.M;

            DropDownList product = (DropDownList)e.Row.FindControl("lineProduct");
            foreach (OrdTfOption o in ProductOptionsFor(m, ln))
            {
                product.Items.Add(new ListItem(o.Text, o.Value));
            }
            SelectIfExists(product, ln.ProductID);

            ((Label)e.Row.FindControl("lineProductError")).Text = HttpUtility.HtmlEncode(ln.ProductError);
            ((TextBox)e.Row.FindControl("lineUnitPrice")).Text = ln.UnitPrice;
            ((Label)e.Row.FindControl("lineUnitPriceError")).Text = HttpUtility.HtmlEncode(ln.UnitPriceError);
            ((TextBox)e.Row.FindControl("lineDiscount")).Text = ln.Discount;
            ((Label)e.Row.FindControl("lineDiscountError")).Text = HttpUtility.HtmlEncode(ln.DiscountError);
            ((TextBox)e.Row.FindControl("lineQuantity")).Text = ln.Quantity;
            ((Label)e.Row.FindControl("lineQuantityError")).Text = HttpUtility.HtmlEncode(ln.QuantityError);
            ((Button)e.Row.FindControl("lineRemove")).Enabled = m.Lines.Count >= 2;
        }

        #endregion

        #region 描き直し

        /// <summary>画面の描き直し：モデルを計算し直し、画面の部品に出す。モデルは ViewState に持つ（保存は描画の後）</summary>
        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (this.model == null || this.Response.IsRequestBeingRedirected) return;

            OrdTfEditModel m = this.model;
            Recompute(m);
            this.Render(m);
            m.ShowBad = new List<string>();   // 「いいえ」の後の描き直しだけで出す（次の送信は、その時点の値で判定し直す）
            this.ViewState[ModelKey] = m;
        }

        /// <summary>モデルを画面の部品に出す（出力は必ずエンコードする。asp:Label は Text をエンコードしない。C-72）</summary>
        private void Render(OrdTfEditModel m)
        {
            this.orderId.Text = m.Mode == "edit" ? m.OrderID.ToString(CultureInfo.InvariantCulture) : "（登録時に採番）";

            SelectIfExists(this.CustomerID, m.CustomerID);
            SelectIfExists(this.EmployeeID, m.EmployeeID);
            SelectIfExists(this.ShipVia, m.ShipVia);
            this.OrderDate.Text = m.OrderDate;
            this.RequiredDate.Text = m.RequiredDate;
            this.Freight.Text = m.Freight;
            this.ShipName.Text = m.ShipName;
            this.ShipAddress.Text = m.ShipAddress;
            this.ShipCity.Text = m.ShipCity;
            this.ShipRegion.Text = m.ShipRegion;
            this.ShipPostalCode.Text = m.ShipPostalCode;
            this.ShipCountry.Text = m.ShipCountry;
            this.customerPhone.Text = HttpUtility.HtmlEncode(m.CustomerPhone);
            this.customerAddress.Text = HttpUtility.HtmlEncode(m.CustomerAddress);

            this.CustomerIDError.Text = FieldError(m, "CustomerID");
            this.EmployeeIDError.Text = FieldError(m, "EmployeeID");
            this.OrderDateError.Text = FieldError(m, "OrderDate");
            this.RequiredDateError.Text = FieldError(m, "RequiredDate");
            this.ShipViaError.Text = FieldError(m, "ShipVia");
            this.FreightError.Text = FieldError(m, "Freight");
            this.ShipNameError.Text = FieldError(m, "ShipName");
            this.ShipAddressError.Text = FieldError(m, "ShipAddress");
            this.ShipCityError.Text = FieldError(m, "ShipCity");
            this.ShipRegionError.Text = FieldError(m, "ShipRegion");
            this.ShipPostalCodeError.Text = FieldError(m, "ShipPostalCode");
            this.ShipCountryError.Text = FieldError(m, "ShipCountry");
            if (m.ShowBad.Contains("OrderDate")) this.OrderDateError.Text = HttpUtility.HtmlEncode(MsgDate);
            if (m.ShowBad.Contains("RequiredDate")) this.RequiredDateError.Text = HttpUtility.HtmlEncode(MsgDate);

            this.lineList.DataSource = m.Lines;
            this.lineList.DataBind();
            if (this.lineList.HeaderRow != null) this.lineList.HeaderRow.TableSection = TableRowSection.TableHeader;

            this.subtotal.Text = Money(m.Subtotal);
            this.total.Text = Money(m.Subtotal + m.FreightValue);

            this.RenderMessages(m);
        }

        /// <summary>共通メッセージ領域：1 件 1 行（div）、種類は行ごとの class。領域自身は class を持たない。エラー → 警告。
        /// エラーは前の表示のものを残し、警告は今回の表示のものを判定し直す（同時に当たるメッセージは全部出す。規約「画面共通」）</summary>
        private void RenderMessages(OrdTfEditModel m)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string s in m.Errors)
            {
                sb.Append("<div class=\"text-danger\">").Append(HttpUtility.HtmlEncode(s)).Append("</div>");
            }
            bool exceed = false, missing = false;
            foreach (OrdTfEditRow l in m.Lines)
            {
                int n, stock;
                if (l.Stock != "" && TryQty(l.Quantity, out n) && int.TryParse(l.Stock, NumberStyles.Integer, CultureInfo.InvariantCulture, out stock) && n > stock) exceed = true;   // 在庫が空の行は数えない（DEC-ORD-44）
                if (l.Missing && l.ProductID == l.OrigProductID) missing = true;   // 読み込み時から商品が変わっていない行が残る間（DEC-ORD-73・82）
            }
            if (exceed) sb.Append("<div class=\"text-warning\">").Append(HttpUtility.HtmlEncode(MsgStock)).Append("</div>");
            if (missing) sb.Append("<div class=\"text-warning\">").Append(HttpUtility.HtmlEncode(MsgMissing)).Append("</div>");
            this.messageArea.InnerHtml = sb.ToString();
        }

        /// <summary>明細の価格・金額・小計・送料を、正しい入力のときだけ再計算する（不正値のときは前の値のまま。EV-ORD-303・307）</summary>
        private static void Recompute(OrdTfEditModel m)
        {
            decimal sum = 0m;
            foreach (OrdTfEditRow l in m.Lines)
            {
                decimal u, d; int n;
                if ((l.UnitPrice ?? "").Trim() == "")
                {
                    l.Price = "";
                    l.Amount = "";
                    l.AmountValue = 0m;
                }
                else if (TryDec(l.UnitPrice, out u) && TryDec(l.Discount, out d) && TryQty(l.Quantity, out n) && u >= 0m && d >= 0m && d <= 1m && n >= 1)
                {
                    decimal basePrice = u * (1m - d);
                    l.Price = Money(Math.Round(basePrice, 2, MidpointRounding.AwayFromZero));
                    l.AmountValue = Math.Round(basePrice * n, 2, MidpointRounding.AwayFromZero);   // 価格でなく、丸める前の価格に数量を掛けて丸める（共通仕様 3 節）
                    l.Amount = Money(l.AmountValue);
                }
                sum += l.AmountValue;
            }
            m.Subtotal = sum;

            string t = (m.Freight ?? "").Trim();
            decimal f;
            if (t == "") m.FreightValue = 0m;
            else if (TryDec(t, out f) && f >= 0m) m.FreightValue = Math.Round(f, 2, MidpointRounding.AwayFromZero);   // 不正値のときは前の値のまま
        }

        #endregion

        #region 部品

        /// <summary>B層（OrdTfEditInit）を呼ぶ</summary>
        private OrdTfReturnValue CallEditInit(string mode, int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfEditInit", "SQL", this.UserInfo);
            pv.Mode = mode;
            pv.OrderID = id;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>フッタ部のメインボタンのキャプションと活性を決める（保存だけが活性。残りは非活性のまま）</summary>
        private void SetFooterButtons()
        {
            WebCustomButton main1 = (WebCustomButton)this.GetMasterWebControl("btnMain1");
            main1.Text = "保存";
            main1.Enabled = true;
            for (int i = 2; i <= 5; i++)
            {
                WebCustomButton b = (WebCustomButton)this.GetMasterWebControl("btnMain" + i);
                b.Enabled = false;
            }
        }

        /// <summary>画面の入力（ポストバックで届いた値）をモデルへ読み込む</summary>
        private void ReadControls(OrdTfEditModel m)
        {
            m.CustomerID = this.CustomerID.SelectedValue;
            m.EmployeeID = this.EmployeeID.SelectedValue;
            m.ShipVia = this.ShipVia.SelectedValue;
            m.OrderDate = this.OrderDate.Text;
            m.RequiredDate = this.RequiredDate.Text;
            m.Freight = this.Freight.Text;
            m.ShipName = this.ShipName.Text;
            m.ShipAddress = this.ShipAddress.Text;
            m.ShipCity = this.ShipCity.Text;
            m.ShipRegion = this.ShipRegion.Text;
            m.ShipPostalCode = this.ShipPostalCode.Text;
            m.ShipCountry = this.ShipCountry.Text;

            int n = Math.Min(this.lineList.Rows.Count, m.Lines.Count);
            for (int i = 0; i < n; i++)
            {
                GridViewRow row = this.lineList.Rows[i];
                OrdTfEditRow l = m.Lines[i];
                DropDownList product = (DropDownList)row.FindControl("lineProduct");
                l.ProductID = product.SelectedValue;
                l.SelName = product.SelectedItem != null ? product.SelectedItem.Text : "";
                l.UnitPrice = ((TextBox)row.FindControl("lineUnitPrice")).Text;
                l.Discount = ((TextBox)row.FindControl("lineDiscount")).Text;
                l.Quantity = ((TextBox)row.FindControl("lineQuantity")).Text;
            }
        }

        /// <summary>B層の戻り値から、画面モデルを作る</summary>
        private static OrdTfEditModel BuildModel(OrdTfReturnValue rv, bool isEdit)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            OrdTfEditModel m = new OrdTfEditModel();
            m.Mode = isEdit ? "edit" : "new";
            m.Products = rv.ProductOptions;

            if (!isEdit)
            {
                // 登録モード（手順 2）：受注日は当日、送料は 0、明細は空行 1 行（割引率 0・数量 1。DEC-ORD-39）。その他は未入力
                m.OrderDate = DateTime.Today.ToString("yyyy-MM-dd", inv);   // 日付の入力欄（type="date"）の値の形
                m.Freight = "0";
                m.Lines.Add(new OrdTfEditRow());
                return m;
            }

            // 編集モード（手順 3）
            m.OrderID = rv.OrderID;
            m.RowVersion = rv.RowVersion;
            m.CustomerID = rv.EditCustomerID ?? "";
            m.EmployeeID = rv.EditEmployeeID.HasValue ? rv.EditEmployeeID.Value.ToString(inv) : "";
            m.OrderDate = rv.OrderDate.HasValue ? rv.OrderDate.Value.ToString("yyyy-MM-dd", inv) : "";
            m.RequiredDate = rv.RequiredDate.HasValue ? rv.RequiredDate.Value.ToString("yyyy-MM-dd", inv) : "";
            m.ShipVia = rv.EditShipVia.HasValue ? rv.EditShipVia.Value.ToString(inv) : "";
            m.Freight = rv.Freight.HasValue ? rv.Freight.Value.ToString("0.00", inv) : "";
            m.ShipName = rv.ShipName ?? "";
            m.ShipAddress = rv.ShipAddress ?? "";
            m.ShipCity = rv.ShipCity ?? "";
            m.ShipRegion = rv.ShipRegion ?? "";
            m.ShipPostalCode = rv.ShipPostalCode ?? "";
            m.ShipCountry = rv.ShipCountry ?? "";
            m.CustomerPhone = rv.CustomerPhone ?? "";
            m.CustomerAddress = rv.CustomerAddress ?? "";
            foreach (OrdTfEditRow src in ToLines(rv.EditLines, inv))
            {
                m.Lines.Add(src);
            }
            if (m.Lines.Count == 0) m.Lines.Add(new OrdTfEditRow());   // 明細が無い受注（DEC-ORD-90）：空行 1 行
            return m;
        }

        private static List<OrdTfEditRow> ToLines(List<WSIFType_sample.OrdTfEditLine> lines, CultureInfo inv)
        {
            List<OrdTfEditRow> list = new List<OrdTfEditRow>();
            foreach (WSIFType_sample.OrdTfEditLine l in lines)
            {
                OrdTfEditRow r = new OrdTfEditRow();
                r.ProductID = l.ProductID.ToString(inv);
                r.UnitPrice = l.UnitPrice.ToString("0.00", inv);
                r.Discount = l.Discount.ToString("0.####", inv);
                r.Quantity = l.Quantity.ToString(inv);
                r.Stock = l.UnitsInStock.HasValue ? l.UnitsInStock.Value.ToString(inv) : "";
                r.OrigProductID = r.ProductID;
                r.OrigUnitPrice = r.UnitPrice;
                r.OrigDiscount = r.Discount;
                r.OrigQuantity = r.Quantity;
                r.OrigName = l.ProductName;
                r.SelName = l.ProductName;
                r.Missing = l.MissingProduct;   // 商品マスタに無い商品の明細（DEC-ORD-76。選択肢にその行だけ足し、警告の対象にする）
                list.Add(r);
            }
            return list;
        }

        /// <summary>行の商品の選択肢：商品の選択肢（廃番でないもの）に、読み込み時の商品（廃番・商品マスタに無いもの）と、今の選択（再描画で、廃番にされた商品。DEC-ORD-89）を、その行だけに足す</summary>
        private static List<OrdTfOption> ProductOptionsFor(OrdTfEditModel m, OrdTfEditRow r)
        {
            List<OrdTfOption> list = new List<OrdTfOption>(m.Products);
            if (r.OrigProductID != "" && !Contains(list, r.OrigProductID))
            {
                OrdTfOption o = new OrdTfOption();
                o.Value = r.OrigProductID;
                o.Text = r.OrigName;
                list.Add(o);
            }
            if (r.ProductID != "" && !Contains(list, r.ProductID))
            {
                OrdTfOption o = new OrdTfOption();
                o.Value = r.ProductID;
                o.Text = r.SelName == "" ? r.ProductID : r.SelName;
                list.Add(o);
            }
            return list;
        }

        private static bool Contains(List<OrdTfOption> list, string value)
        {
            foreach (OrdTfOption o in list)
            {
                if (o.Value == value) return true;
            }
            return false;
        }

        private static void BindOptions(DropDownList ddl, List<OrdTfOption> options)
        {
            ddl.Items.Clear();
            foreach (OrdTfOption o in options) ddl.Items.Add(new ListItem(o.Text, o.Value));
        }

        private static void SelectIfExists(DropDownList ddl, string value)
        {
            ListItem item = ddl.Items.FindByValue(value ?? "");
            ddl.ClearSelection();
            if (item != null) item.Selected = true;
        }

        /// <summary>イベントを起こした行（GridView の行）の位置</summary>
        private static int RowIndexOf(object sender)
        {
            GridViewRow row = ((Control)sender).NamingContainer as GridViewRow;
            return row == null ? -1 : row.RowIndex;
        }

        private static string[] CurrentShip(OrdTfEditModel m)
        {
            return new[] { m.ShipName, m.ShipAddress, m.ShipCity, m.ShipRegion, m.ShipPostalCode, m.ShipCountry };
        }

        /// <summary>出荷先を上書きし、自動で入れた値として持つ</summary>
        private static void ApplyShip(OrdTfEditModel m, string[] vals)
        {
            m.ShipName = vals[0];
            m.ShipAddress = vals[1];
            m.ShipCity = vals[2];
            m.ShipRegion = vals[3];
            m.ShipPostalCode = vals[4];
            m.ShipCountry = vals[5];
            m.Auto = (string[])vals.Clone();
        }

        /// <summary>未保存の変更の判定（DEC-ORD-37）に使う、入力の写し（読み込み時の入力と比べる）</summary>
        private static string Snapshot(OrdTfEditModel m)
        {
            StringBuilder sb = new StringBuilder();
            string[] head = { m.CustomerID, m.EmployeeID, m.OrderDate, m.RequiredDate, m.ShipVia, m.Freight,
                m.ShipName, m.ShipAddress, m.ShipCity, m.ShipRegion, m.ShipPostalCode, m.ShipCountry };
            foreach (string s in head) sb.Append(s ?? "").Append('\u0001');
            foreach (OrdTfEditRow l in m.Lines)
            {
                sb.Append('\u0002').Append(l.ProductID).Append('\u0001').Append(l.UnitPrice).Append('\u0001').Append(l.Discount).Append('\u0001').Append(l.Quantity);
            }
            return sb.ToString();
        }

        private static string FieldError(OrdTfEditModel m, string key)
        {
            string v;
            return HttpUtility.HtmlEncode(m.FieldErrors.TryGetValue(key, out v) ? v : "");
        }

        private static string DetailUrl(int id)
        {
            return "~/Aspx/OrdTf/OrdTfDetail.aspx?id=" + id.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>キャンセルの行き先：編集は詳細、登録は保持した一覧状態の一覧</summary>
        private static string CancelUrl(OrdTfEditModel m)
        {
            return m.Mode == "edit" ? DetailUrl(m.OrderID) : ListBackUrl;
        }

        /// <summary>日付の入力欄（type="date"）の値 yyyy-MM-dd を、B層が受け付ける yyyy/MM/dd に直す。合わない値（5 桁以上の年など）はそのまま B層に渡す（B層が形式の違反にする）</summary>
        private static string ToSlashDate(string text)
        {
            if (text != null && Regex.IsMatch(text, @"^[0-9]{4}-[0-9]{2}-[0-9]{2}\z"))
            {
                return text.Replace("-", "/");
            }
            return text;
        }

        private static bool TryDec(string s, out decimal v)
        {
            v = 0m;
            s = (s ?? "").Trim();
            if (!Regex.IsMatch(s, @"^[+-]?(\d+\.?\d*|\.\d+)\z")) return false;
            decimal d;
            if (!decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d)) return false;
            v = Math.Round(d, 4, MidpointRounding.AwayFromZero);   // 単価・割引率は小数 4 桁
            return true;
        }

        private static bool TryQty(string s, out int n)
        {
            n = 0;
            s = (s ?? "").Trim();
            if (!Regex.IsMatch(s, @"^[+-]?\d+\z")) return false;
            return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n);
        }

        private static string CheckUnitPrice(string text)
        {
            string t = (text ?? "").Trim();
            decimal u;
            return t != "" && !(TryDec(t, out u) && u >= 0m) ? MsgUnitPrice : "";
        }

        private static string CheckDiscount(string text)
        {
            string t = (text ?? "").Trim();
            decimal d;
            return t != "" && !(TryDec(t, out d) && d >= 0m && d <= 1m) ? MsgDiscount : "";
        }

        private static string CheckQuantity(string text)
        {
            string t = (text ?? "").Trim();
            int n;
            return t != "" && !(TryQty(t, out n) && n >= 1) ? MsgQuantity : "";
        }

        /// <summary>金額（千区切り・小数 2 桁。小数第 3 位を四捨五入。共通仕様 3 節）</summary>
        private static string Money(decimal v)
        {
            return Math.Round(v, 2, MidpointRounding.AwayFromZero).ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        #endregion
    }

    /// <summary>受注詳細（登録・編集）の画面モデル（ViewState に持つ）</summary>
    [Serializable]
    public class OrdTfEditModel
    {
        /// <summary>モード（new = 登録、edit = 編集）</summary>
        public string Mode = "new";

        /// <summary>受注 ID（編集のみ）</summary>
        public int OrderID;

        /// <summary>読み込み時の Orders.RowVersion（編集の楽観排他）</summary>
        public int RowVersion;

        public string CustomerID = "";
        public string EmployeeID = "";
        public string OrderDate = "";
        public string RequiredDate = "";
        public string ShipVia = "";
        public string Freight = "";
        public string ShipName = "";
        public string ShipAddress = "";
        public string ShipCity = "";
        public string ShipRegion = "";
        public string ShipPostalCode = "";
        public string ShipCountry = "";

        /// <summary>顧客の電話・住所（表示のみ）</summary>
        public string CustomerPhone = "";
        public string CustomerAddress = "";

        /// <summary>商品の選択肢（廃番でないもの。先頭は空白）</summary>
        public List<OrdTfOption> Products = new List<OrdTfOption>();

        /// <summary>明細入力表の行</summary>
        public List<OrdTfEditRow> Lines = new List<OrdTfEditRow>();

        /// <summary>保存時に削除対象にする、読み込み時の商品 ID（削除した読み込み時の行）</summary>
        public List<string> Deleted = new List<string>();

        /// <summary>顧客の選択で自動で入れた出荷先の値（名称・住所・市区町村・地域・郵便番号・国）。これと違う項目があれば、利用者が入力したとみなす（DEC-ORD-32）</summary>
        public string[] Auto = { "", "", "", "", "", "" };

        /// <summary>出荷先の上書きの確認を出したときの、上書きする値</summary>
        public string[] Pending;

        /// <summary>出している確認ダイアログの種類（Overwrite・Cancel）</summary>
        public string Dialog = "";

        /// <summary>読み込み時の入力の写し（キャンセルの「変更あり」の比較。DEC-ORD-37）</summary>
        public string Initial = "";

        /// <summary>このポストバックで、画面の script が入力途中・形式の違反と判定した日付の欄（OrderDate・RequiredDate）</summary>
        public List<string> BadDates = new List<string>();

        /// <summary>キャンセルの確認を出したときの、入力途中の日付の欄（確認で取り消したときに、形式の違反を出すため）</summary>
        public List<string> PendingBad = new List<string>();

        /// <summary>この描き直しで形式の違反を出す日付の欄（「いいえ」の後の 1 回だけ）</summary>
        public List<string> ShowBad = new List<string>();

        /// <summary>共通メッセージ領域のエラー（保存の検証エラー・ERR-CONFLICT・商品の重複）。前の表示のものを残す</summary>
        public List<string> Errors = new List<string>();

        /// <summary>項目単位のエラー（入力の id → 文言）</summary>
        public Dictionary<string, string> FieldErrors = new Dictionary<string, string>();

        /// <summary>小計（再計算した値）</summary>
        public decimal Subtotal;

        /// <summary>送料（正しい入力のときの値）</summary>
        public decimal FreightValue;
    }

    /// <summary>受注詳細（登録・編集）の明細 1 行（今の入力と、読み込み時の値。GridView へバインドする）</summary>
    [Serializable]
    public class OrdTfEditRow
    {
        /// <summary>商品 ID（今の選択。空は未選択）</summary>
        public string ProductID { get; set; }

        /// <summary>選択中の商品の文言（廃番にされた商品を、その行の選択肢に残すために持つ。DEC-ORD-89）</summary>
        public string SelName { get; set; }

        /// <summary>単価（入力）</summary>
        public string UnitPrice { get; set; }

        /// <summary>割引率（入力）</summary>
        public string Discount { get; set; }

        /// <summary>数量（入力）</summary>
        public string Quantity { get; set; }

        /// <summary>在庫（表示。商品の選択で取る）</summary>
        public string Stock { get; set; }

        /// <summary>価格（表示）</summary>
        public string Price { get; set; }

        /// <summary>明細金額（表示）</summary>
        public string Amount { get; set; }

        /// <summary>明細金額の値（小計に使う）</summary>
        public decimal AmountValue { get; set; }

        /// <summary>読み込み時の商品 ID・単価・割引率・数量・商品名（画面の主張として B層へ渡す。空は読み込み時に無かった行）</summary>
        public string OrigProductID { get; set; }
        public string OrigUnitPrice { get; set; }
        public string OrigDiscount { get; set; }
        public string OrigQuantity { get; set; }
        public string OrigName { get; set; }

        /// <summary>読み込み時から商品マスタに無い商品の明細か（DEC-ORD-76）</summary>
        public bool Missing { get; set; }

        /// <summary>項目の直下のエラー</summary>
        public string ProductError { get; set; }
        public string UnitPriceError { get; set; }
        public string DiscountError { get; set; }
        public string QuantityError { get; set; }

        /// <summary>空行（割引率 0・数量 1。DEC-ORD-39）</summary>
        public OrdTfEditRow()
        {
            this.ProductID = "";
            this.SelName = "";
            this.UnitPrice = "";
            this.Discount = "0";
            this.Quantity = "1";
            this.Stock = "";
            this.Price = "";
            this.Amount = "";
            this.OrigProductID = "";
            this.OrigUnitPrice = "";
            this.OrigDiscount = "";
            this.OrigQuantity = "";
            this.OrigName = "";
            this.ProductError = "";
            this.UnitPriceError = "";
            this.DiscountError = "";
            this.QuantityError = "";
        }

        /// <summary>項目の直下のエラーを消す</summary>
        public void ClearErrors()
        {
            this.ProductError = "";
            this.UnitPriceError = "";
            this.DiscountError = "";
            this.QuantityError = "";
        }

        /// <summary>B層が返した項目（ProductID・UnitPrice・Discount・Quantity）のエラーを足す</summary>
        public void SetError(string field, string text)
        {
            if (field == "ProductID") this.ProductError = text;
            else if (field == "UnitPrice") this.UnitPriceError = text;
            else if (field == "Discount") this.DiscountError = text;
            else if (field == "Quantity") this.QuantityError = text;
        }
    }
}
