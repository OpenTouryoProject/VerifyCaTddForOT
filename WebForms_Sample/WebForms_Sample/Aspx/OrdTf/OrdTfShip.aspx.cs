//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfShip
//* クラス日本語名  ：出荷ステータス更新（SC-ORD-04）の画面コード
//*
//* 作成日時        ：2026/12/06
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/06  実装役            新規作成（OrdTfShipCase13 ケース 3。表示・確定・取消・閉じる。EV-ORD-401〜404）
//*  2026/12/08  実装役            子画面用のマスタ（dialogScreen.master）に替えた（OrdTfCleanup）。UOC のハンドラ名のマスタ接頭辞を替えた
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;

using Touryo.Infrastructure.Business.Presentation;
using Touryo.Infrastructure.CustomControl;
using Touryo.Infrastructure.Framework.Presentation;
using Touryo.Infrastructure.Public.Db;

namespace WebForms_Sample.Aspx.OrdTf
{
    /// <summary>
    /// 出荷ステータス更新（SC-ORD-04）の画面コード。受注一覧・受注詳細から ShowModalScreen の子画面（別のウィンドウ）として開く。
    /// 受注 ID・呼び出し元はクエリ文字列、行バージョン・表示時点の出荷済／未出荷は ViewState で持つ
    /// （B層は DB の行を正として検証し、画面が保持する値は業務の検証に使わせない。DEC-ORD-60）。
    /// 確定・情報更新・取消が成功したとき、ERR-NOTFOUND のとき、閉じるを押したときに、自分を閉じる（CloseModalScreen）。
    /// 親画面は子画面が閉じたのを見て、再読み込みする（親の UOC_ModalDialog_End）。
    /// </summary>
    public partial class OrdTfShip : MyBaseController
    {
        #region 定数

        /// <summary>取消の確認のメッセージ（EV-ORD-403）</summary>
        private const string MsgCancelConfirm = "出荷を取り消し、在庫を戻します。よろしいですか？";

        /// <summary>入力途中の日付の形式の違反の文言（OrdTfEdit と同じ）</summary>
        private const string MsgDate = "日付は yyyy/MM/dd の形式で指定してください。";

        /// <summary>項目単位の文言が無いときの既定</summary>
        private const string MsgCheck = "入力内容を確認してください。";

        /// <summary>B層呼び出しの分離レベル（一覧・詳細と同じ）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        #endregion

        #region 画面状態（ViewState）

        /// <summary>保持：受注 ID</summary>
        private int POrderId { get { object o = this.ViewState["POrderId"]; return o == null ? 0 : (int)o; } set { this.ViewState["POrderId"] = value; } }

        /// <summary>保持：表示した時点の Orders.RowVersion（楽観排他。EV-ORD-401 手順 7）</summary>
        private int PRowVersion { get { object o = this.ViewState["PRowVersion"]; return o == null ? 0 : (int)o; } set { this.ViewState["PRowVersion"] = value; } }

        /// <summary>保持：表示した時点が出荷済か（ボタンのキャプション・活性・内訳の表示。B層は使わない＝DEC-ORD-60 の画面側）</summary>
        private bool PShipped { get { object o = this.ViewState["PShipped"]; return o != null && (bool)o; } set { this.ViewState["PShipped"] = value; } }

        /// <summary>保持：呼び出し元（"list"＝受注一覧、"detail"＝受注詳細）</summary>
        private string PFrom { get { return (string)this.ViewState["PFrom"] ?? "list"; } set { this.ViewState["PFrom"] = value; } }

        /// <summary>保持：取消の確認を出した送信で、出荷日が入力途中だったか（「いいえ」の後に形式の違反を出す。決定 5）</summary>
        private bool PPendingBad { get { object o = this.ViewState["PPendingBad"]; return o != null && (bool)o; } set { this.ViewState["PPendingBad"] = value; } }

        /// <summary>保持：内訳の在庫が足りない行の位置（"0,2" の形。強調の class を復元する）</summary>
        private string PShortRows { get { return (string)this.ViewState["PShortRows"] ?? ""; } set { this.ViewState["PShortRows"] = value; } }

        #endregion

        #region Page LoadのUOCメソッド

        /// <summary>Page LoadのUOCメソッド（個別：初回Load）。出荷ステータス更新の表示（EV-ORD-401）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
            this.SetFooterButtons(false);

            int id;
            if (!int.TryParse(this.Request.QueryString["id"], NumberStyles.None, CultureInfo.InvariantCulture, out id))
            {
                // 受注 ID が無い・数値でない URL は定めない（DEC-ORD-21）。メッセージなしで閉じる
                this.CloseModalScreen();
                return;
            }

            this.POrderId = id;
            this.PFrom = this.Request.QueryString["from"] == "detail" ? "detail" : "list";

            OrdTfReturnValue rv = this.CallInit(id);
            if (rv.ErrorFlag)
            {
                this.NotFound(rv.ErrorMessage);   // 受注が無い（ERR-NOTFOUND）：閉じて、保持された一覧状態の一覧へ戻りエラー（DEC-ORD-52）
                return;
            }

            this.Show(rv, true);
        }

        /// <summary>Page LoadのUOCメソッド（個別：Post Back）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
            // マスタ上のボタンの状態は ViewState で復元されるが、毎回明示する（取消の確認を出す送信では DB を読まない）
            this.SetFooterButtons(this.PShipped);
            this.SetHeaderSection();
            this.MarkShortRows();
        }

        #endregion

        #region イベント ハンドラ

        /// <summary>
        /// 出荷確定・出荷情報の更新（EV-ORD-402）。マスタ上の btnMain1 の Click。確認は出さない。
        /// 出荷日の入力途中の値・5 桁の年は、画面の script がこの送信の前に止める（決定 1）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_dialogScreen_btnMain1_Click(FxEventArgs fxEventArgs)
        {
            this.ClearErrors();

            int id = this.POrderId;
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfShipSave", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = this.PRowVersion;
            pv.DisplayedShipped = this.PShipped;
            pv.ShippedDateText = ToSlashDate(this.shipShippedDate.Text);   // type="date" の yyyy-MM-dd を B層の yyyy/MM/dd に直す（合わない値はそのまま）
            pv.ShipViaText = this.shipShipVia.SelectedValue;
            pv.FreightText = this.shipFreight.Text;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                this.Done("受注 ID " + id.ToString(CultureInfo.InvariantCulture) + " の出荷情報を更新しました。");   // 手順 8・9
                return string.Empty;
            }
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                this.NotFound(rv.ErrorMessage);
                return string.Empty;
            }

            // 子画面に留まる：最新（選択肢・内訳・出荷済／未出荷の別）で組み直す
            OrdTfReturnValue latest = this.CallInit(id);
            if (latest.ErrorFlag)
            {
                this.NotFound(latest.ErrorMessage);
                return string.Empty;
            }
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict)
            {
                this.Show(latest, true);   // ERR-CONFLICT：入力は捨てて最新を再表示する（DEC-ORD-53）
                this.AddError(rv.ErrorMessage);
                return string.Empty;
            }

            // 検証の違反（項目の直下。DEC-CMN-05）・ERR-BIZ（共通メッセージ領域。DEC-ORD-54）：入力値と保持した行バージョンを残す
            this.Show(latest, false);
            if (rv.ErrorFields != null && rv.ErrorFields.Count > 0)
            {
                for (int i = 0; i < rv.ErrorFields.Count; i++)
                {
                    string text = HttpUtility.HtmlEncode(
                        rv.ErrorFieldMessages != null && i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : MsgCheck);
                    switch (rv.ErrorFields[i])
                    {
                        case "ShippedDate": this.shipShippedDateError.Text = text; break;
                        case "ShipVia": this.shipShipViaError.Text = text; break;
                        case "Freight": this.shipFreightError.Text = text; break;
                    }
                }
            }
            else
            {
                this.AddError(rv.ErrorMessage);
            }
            return string.Empty;
        }

        /// <summary>
        /// 出荷取消（EV-ORD-403 手順 1）。マスタ上の btnMain2 の Click。確認ダイアログ（YES/NO）を出すだけで、DB は読まない・書かない。
        /// 出荷日が入力途中だったかは、画面の script が付けた hidden（dateBad）で知り、「いいえ」の後の表示に使う（決定 5。取消は止めない＝決定 1）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_dialogScreen_btnMain2_Click(FxEventArgs fxEventArgs)
        {
            string bad = this.Request.Form["dateBad"];
            this.PPendingBad = !string.IsNullOrEmpty(bad) && bad.Contains("shipShippedDate");
            this.ShowYesNoMessageDialog("OrdTfShipCancelConfirm", MsgCancelConfirm, "確認");
            return string.Empty;
        }

        /// <summary>閉じる（EV-ORD-404。B03）。確認は出さない。入力途中の日付があっても止めない。DB は更新しない</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_btnShipClose_Click(FxEventArgs fxEventArgs)
        {
            this.CloseModalScreen();
            return string.Empty;
        }

        /// <summary>
        /// 取消の確認の「はい」（別のポストバック。EV-ORD-403 手順 2〜）。成功なら完了を持たせて閉じる。ERR-NOTFOUND は一覧へのエラーで閉じる。
        /// ERR-CONFLICT・ERR-BIZ は子画面に留まり、DB の最新で再表示する（DEC-ORD-53）。業務例外は B層が ErrorFlag に変える（ここで catch しない）
        /// </summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_Yes_Click(FxEventArgs parentFxEventArgs)
        {
            this.ClearErrors();

            int id = this.POrderId;
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfShipCancel", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = this.PRowVersion;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                this.Done("受注 ID " + id.ToString(CultureInfo.InvariantCulture) + " の出荷を取り消しました。");   // 手順 8・9
                return;
            }
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                this.NotFound(rv.ErrorMessage);
                return;
            }

            OrdTfReturnValue latest = this.CallInit(id);
            if (latest.ErrorFlag)
            {
                this.NotFound(latest.ErrorMessage);
                return;
            }
            this.Show(latest, true);
            this.AddError(rv.ErrorMessage);
        }

        /// <summary>
        /// 取消の確認の「いいえ」（別のポストバック）。何もしない（子画面に留まる）。
        /// ただし確認を出した送信のときに出荷日が入力途中だったなら、項目の直下に形式の違反を出す（決定 5。黙って消さない）
        /// </summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_No_Click(FxEventArgs parentFxEventArgs)
        {
            if (this.PPendingBad)
            {
                this.shipShippedDateError.Text = MsgDate;
                this.PPendingBad = false;
            }
        }

        /// <summary>取消の確認の「×」（別のポストバック）。「いいえ」と同じ</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_X_Click(FxEventArgs parentFxEventArgs)
        {
            this.UOC_YesNoDialog_No_Click(parentFxEventArgs);
        }

        #endregion

        #region 部品

        /// <summary>B層（OrdTfShipInit）を呼ぶ</summary>
        private OrdTfReturnValue CallInit(int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfShipInit", "SQL", this.UserInfo);
            pv.OrderID = id;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>
        /// 確定・取消の成功：完了メッセージ（情報。DEC-ORD-55）を、呼び出し元の再読み込みの後の画面に持たせて、閉じる。
        /// 一覧からなら一覧へ（OrdTfListState の情報）、詳細からなら詳細へ（OrdTfDetailNotice）。詳細の再読み込みで受注が消えていたら、
        /// 詳細の初期処理が一覧へ移す（DEC-ORD-91）
        /// </summary>
        private void Done(string message)
        {
            if (this.PFrom == "detail") OrdTfDetailNotice.Put(false, message);
            else OrdTfListState.PutMessage(OrdTfListState.InfoKey, message);
            this.CloseModalScreen();
        }

        /// <summary>ERR-NOTFOUND：エラーを持たせて、閉じる。親は保持された一覧状態の一覧へ戻る（DEC-ORD-52・28）</summary>
        private void NotFound(string message)
        {
            OrdTfListState.PutMessage(OrdTfListState.ErrorKey, message);
            this.CloseModalScreen();
        }

        /// <summary>フッタ部のメインボタンのキャプションと活性を決める（btnMain1 は常時活性。btnMain2 は出荷済のときだけ。残りは非活性のまま）</summary>
        private void SetFooterButtons(bool shipped)
        {
            WebCustomButton main1 = (WebCustomButton)this.GetMasterWebControl("btnMain1");
            main1.Text = shipped ? "出荷情報を更新" : "出荷確定";
            main1.Enabled = true;
            WebCustomButton main2 = (WebCustomButton)this.GetMasterWebControl("btnMain2");
            main2.Text = "出荷取消";
            main2.Enabled = shipped;
            main2.Attributes["formnovalidate"] = "formnovalidate";   // 取消は入力を捨てる操作なので、入力途中の日付でもブラウザの標準の入力検査で止めない（決定 1）
            for (int i = 3; i <= 5; i++)
            {
                WebCustomButton b = (WebCustomButton)this.GetMasterWebControl("btnMain" + i);
                b.Enabled = false;
            }
        }

        /// <summary>内訳の見出しを thead に出す（ViewState から復元した GridView も同じ）</summary>
        private void SetHeaderSection()
        {
            if (this.shipStockList.HeaderRow != null)
            {
                this.shipStockList.HeaderRow.TableSection = TableRowSection.TableHeader;
            }
        }

        /// <summary>内訳の在庫が足りない行を強調する（table-danger。ViewState から復元した GridView も同じ）</summary>
        private void MarkShortRows()
        {
            if (string.IsNullOrEmpty(this.PShortRows)) return;
            foreach (string s in this.PShortRows.Split(','))
            {
                int i;
                if (int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out i) && i < this.shipStockList.Rows.Count)
                {
                    this.shipStockList.Rows[i].CssClass = "table-danger";
                }
            }
        }

        /// <summary>
        /// B層の戻り値（OrdTfShipInit）を画面に出す（I01〜I08・ボタン）。メッセージ・項目の直下のエラーは消す。
        /// </summary>
        /// <param name="rv">OrdTfShipInit の戻り値</param>
        /// <param name="resetInput">true ＝ 入力欄・保持した行バージョンも B層の最新に替える。false ＝ 入力値と保持した行バージョンを残す（検証の違反・ERR-BIZ）</param>
        private void Show(OrdTfReturnValue rv, bool resetInput)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;

            this.PShipped = rv.ShipIsShipped;
            if (resetInput) this.PRowVersion = rv.RowVersion;

            // asp:Label は Text をエンコードせずに出力するので、DB の文字列は HtmlEncode を通して入れる
            this.shipOrderId.Text = rv.OrderID.ToString(inv);
            this.shipStatus.Text = HttpUtility.HtmlEncode(rv.Status);
            this.shipCustomerName.Text = HttpUtility.HtmlEncode(rv.CustomerName);
            this.shipRequiredDate.Text = rv.RequiredDate.HasValue ? rv.RequiredDate.Value.ToString("yyyy/MM/dd", inv) : "";

            if (resetInput)
            {
                this.shipShippedDate.Text = rv.ShipDate.HasValue ? rv.ShipDate.Value.ToString("yyyy-MM-dd", inv) : "";   // 日付の入力欄（type="date"）の値の形
                this.shipShipVia.Items.Clear();
                foreach (OrdTfOption o in rv.ShipperOptions)
                {
                    this.shipShipVia.Items.Add(new System.Web.UI.WebControls.ListItem(o.Text, o.Value));
                }
                string via = rv.ShipViaID.HasValue ? rv.ShipViaID.Value.ToString(inv) : "";
                System.Web.UI.WebControls.ListItem sel = this.shipShipVia.Items.FindByValue(via);
                if (sel != null) this.shipShipVia.SelectedValue = sel.Value;
                this.shipFreight.Text = rv.Freight.HasValue ? rv.Freight.Value.ToString("0.00", inv) : "";
            }

            this.shipShippedDateError.Text = "";
            this.shipShipViaError.Text = "";
            this.shipFreightError.Text = "";
            this.messages.Clear();
            this.RenderMessages();

            // 在庫引落の内訳（未出荷のときだけ。在庫が足りない行は強調する）
            List<OrdTfShipStockRow> rows = new List<OrdTfShipStockRow>();
            List<string> shortRows = new List<string>();
            if (!rv.ShipIsShipped)
            {
                for (int i = 0; i < rv.StockLines.Count; i++)
                {
                    OrdTfShipStockLine l = rv.StockLines[i];
                    rows.Add(new OrdTfShipStockRow
                    {
                        ProductName = l.ProductName,
                        Quantity = l.Quantity.ToString(inv),
                        Stock = l.UnitsInStock.HasValue ? l.UnitsInStock.Value.ToString(inv) : ""
                    });
                    if (l.Short) shortRows.Add(i.ToString(inv));
                }
            }
            this.shipStockList.DataSource = rows;
            this.shipStockList.DataBind();
            this.SetHeaderSection();
            this.PShortRows = string.Join(",", shortRows.ToArray());
            this.MarkShortRows();
            this.shipStockList.Visible = !rv.ShipIsShipped;

            this.SetFooterButtons(rv.ShipIsShipped);
        }

        /// <summary>項目単位のエラー・共通メッセージ領域を空にする（今回の操作の知らせだけを出す）</summary>
        private void ClearErrors()
        {
            this.shipShippedDateError.Text = "";
            this.shipShipViaError.Text = "";
            this.shipFreightError.Text = "";
            this.messages.Clear();
            this.RenderMessages();
        }

        /// <summary>共通メッセージ領域に出すエラー（今回の要求で出すもの）</summary>
        private readonly List<string> messages = new List<string>();

        /// <summary>共通メッセージ領域にエラーを足す（同じ文言は重ねない）</summary>
        private void AddError(string text)
        {
            if (!this.messages.Contains(text)) this.messages.Add(text);
            this.RenderMessages();
        }

        /// <summary>共通メッセージ領域を描く：1 件 1 行（div）、エラーは text-danger。領域自身は class を持たない</summary>
        private void RenderMessages()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string m in this.messages) sb.Append("<div class=\"text-danger\">").Append(HttpUtility.HtmlEncode(m)).Append("</div>");
            this.messageArea.InnerHtml = sb.ToString();
        }

        /// <summary>type="date" の値（yyyy-MM-dd）を B層の形（yyyy/MM/dd）に直す。形が合わない値はそのまま返す</summary>
        private static string ToSlashDate(string s)
        {
            if (s != null && Regex.IsMatch(s, @"^[0-9]{4}-[0-9]{2}-[0-9]{2}$")) return s.Replace('-', '/');
            return s;
        }

        #endregion
    }

    /// <summary>出荷ステータス更新の在庫引落の内訳 1 行の表示用（GridView へバインドする。値は表示の書式の文字列）</summary>
    public class OrdTfShipStockRow
    {
        /// <summary>商品名</summary>
        public string ProductName { get; set; }

        /// <summary>数量</summary>
        public string Quantity { get; set; }

        /// <summary>現在庫数（NULL・商品マスタに無いは空）</summary>
        public string Stock { get; set; }
    }
}
