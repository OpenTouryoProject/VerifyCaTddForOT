//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfDetail
//* クラス日本語名  ：受注詳細（SC-ORD-02）の画面コード
//*
//* 作成日時        ：2026/12/04
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/04  実装役            新規作成（OrdTfDetailCase13 段 2：開ける最小の土台）
//*  2026/12/04  実装役            受注詳細の照会（EV-ORD-201）・削除（EV-ORD-203。YES/NO 確認ダイアログ）を実装した（OrdTfDetailCase13）
//*  2026/12/04  実装役            DB の文字列を Label に入れるときは HtmlEncode を通すようにした（OrdTfDetailCase13 のレビューの指摘）
//*  2026/12/05  実装役            編集（EV-ORD-202）を実装した。編集・保存から運ばれたメッセージを出す（OrdTfEditCase13 ケース 3）
//*  2026/12/06  実装役            出荷更新（btnShip。子画面を開く）と、子画面を閉じた後の再読み込み、ERR-NOTFOUND で完了の情報を一覧へ移す処理を足した（OrdTfShipCase13 ケース 3）
//*  2026/12/07  実装役            詳細の表示で受注が消えていたとき、運ばれた ERR-CONFLICT も一覧へ移す（出荷済のエラーは移さない）（OrdTfMsgCarry ケース 3。DEC-ORD-94）
//*  2026/12/07  実装役            納品書・請求書（B04・B05）の遷移先の URL のために、受注 ID を .aspx へ出すプロパティを足した（OrdTfReportCase13 ケース 3）
//*  2026/12/12  実装役            削除が ERR-CONFLICT で止まり、読み直しの前に受注が消えていたとき、一覧に ERR-NOTFOUND と ERR-CONFLICT の 2 行を出す（DEC-ORD-105。OrdTfDetailCatchup）
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

using Touryo.Infrastructure.Business.Presentation;
using Touryo.Infrastructure.CustomControl;
using Touryo.Infrastructure.Framework.Presentation;
using Touryo.Infrastructure.Framework.Util;
using Touryo.Infrastructure.Public.Db;
using Touryo.Infrastructure.Public.Util;

namespace WebForms_Sample.Aspx.OrdTf
{
    /// <summary>
    /// 受注詳細（SC-ORD-02）の画面コード（照会モード。入力欄なし）
    /// 削除は、メインボタン btnMain1 → YES/NO 確認ダイアログ（1 回目のポストバック。DB は読まない）→ 「はい」（2 回目のポストバック。削除）。
    /// 確認をまたぐので、受注 ID・RowVersion・活性・明細・メッセージは ViewState で持ち越す（毎回読み直さない）。
    /// </summary>
    public partial class OrdTfDetail : MyBaseController
    {
        #region 定数

        /// <summary>警告：商品マスタに無い明細がある（DEC-ORD-73）</summary>
        private const string MsgMissing = "商品マスタに無い商品の明細があります。";

        /// <summary>エラー：出荷済の受注は編集できない（詳細の「編集」。EV-ORD-202 手順 1）</summary>
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";

        /// <summary>一覧への復帰の URL（保持された一覧状態を復元する。EV-ORD-206）</summary>
        private const string BackUrl = "~/Aspx/OrdTf/OrdTf.aspx?back=1";

        /// <summary>B層呼び出しの分離レベル（一覧と同じ。読み取りと削除）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        #endregion

        #region 画面状態（ViewState。削除の確認をまたいで持つ）

        /// <summary>保持：受注 ID</summary>
        private int POrderId { get { object o = this.ViewState["POrderId"]; return o == null ? 0 : (int)o; } set { this.ViewState["POrderId"] = value; } }

        /// <summary>受注 ID（納品書・請求書の遷移先の URL に使う。.aspx が出す）</summary>
        protected int ReportOrderId { get { return this.POrderId; } }

        /// <summary>保持：読み込み時の Orders.RowVersion（削除の楽観排他。EV-ORD-201 手順 7）</summary>
        private int PRowVersion { get { object o = this.ViewState["PRowVersion"]; return o == null ? 0 : (int)o; } set { this.ViewState["PRowVersion"] = value; } }

        /// <summary>保持：編集・削除の活性（ShippedDate が NULL のとき true。DEC-ORD-78）</summary>
        private bool PCanEdit { get { object o = this.ViewState["PCanEdit"]; return o != null && (bool)o; } set { this.ViewState["PCanEdit"] = value; } }

        #endregion

        #region Page LoadのUOCメソッド

        /// <summary>Page LoadのUOCメソッド（個別：初回Load）。受注詳細のページ読み込み（EV-ORD-201）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
            // 編集・保存から運ばれたメッセージ（保存の完了・出荷済・ERR-CONFLICT。1 回だけ出す）。表示しないときも取り出して捨てる
            List<KeyValuePair<bool, string>> notices = OrdTfDetailNotice.Take();

            int id;
            if (!int.TryParse(this.Request.QueryString["id"], NumberStyles.None, CultureInfo.InvariantCulture, out id))
            {
                // 受注 ID が無い・数値でない URL は定めない（DEC-ORD-21）。保持された一覧状態の一覧へ戻す（メッセージなし）
                this.FxRedirect(BackUrl);
                return;
            }

            OrdTfReturnValue rv = this.CallDetail(id);
            if (rv.ErrorFlag)
            {
                // 受注が無い（ERR-NOTFOUND）：エラーを持たせて、保持された一覧状態の一覧へ戻る（手順 2・DEC-ORD-28）。
                // 詳細向けに持たされていた情報（出荷・取消の完了。編集の保存の完了）は捨てずに一覧へ移す（DEC-ORD-91・92。次の詳細に古い完了を残さない）
                // エラーは ERR-NOTFOUND と、運ばれた ERR-CONFLICT（保存で捨てられた理由。DEC-ORD-94 (i)）だけを一覧へ移す。
                // 出荷済のエラー（編集を開いて分かったもの）は、その受注の詳細へ戻した事実で、一覧には出さない（DEC-ORD-94 (ii)）
                List<string> errors = new List<string>();
                errors.Add(rv.ErrorMessage);
                foreach (KeyValuePair<bool, string> n in notices)
                {
                    if (!n.Key) OrdTfListState.PutMessage(OrdTfListState.InfoKey, n.Value);
                    else if (n.Value == OrdTfBusiness.MsgConflict) errors.Add(n.Value);
                }
                OrdTfListState.PutMessages(OrdTfListState.ErrorKey, errors.ToArray());
                this.FxRedirect(BackUrl);
                return;
            }

            this.Show(rv);

            // 運ばれたメッセージを足す（並びはエラー → 警告 → 情報。詳細の警告は Show が作る）
            foreach (KeyValuePair<bool, string> n in notices) this.AddMessage(n.Key ? MsgKind.Error : MsgKind.Info, n.Value);
        }

        /// <summary>Page LoadのUOCメソッド（個別：Post Back）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
            // マスタ上のボタンの状態は ViewState で復元されるが、毎回明示する（削除の活性は保持した値）
            this.SetFooterButtons(this.PCanEdit);
            this.SetHeaderSection();
            this.SetShipOpen();
        }

        #endregion

        #region イベント ハンドラ

        /// <summary>
        /// 削除（EV-ORD-203 手順 1）。マスタ上の btnMain1（削除）の Click。確認ダイアログ（YES/NO）を出すだけで、DB は読まない
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_footerScreen_btnMain1_Click(FxEventArgs fxEventArgs)
        {
            this.ShowYesNoMessageDialog("OrdTfDeleteConfirm",
                "受注 ID " + this.POrderId.ToString(CultureInfo.InvariantCulture) + " を削除します。よろしいですか？", "確認");
            return string.Empty;
        }

        /// <summary>
        /// 出荷更新（SC-ORD-02-B03）。起動は OnClientClick の script がクリックの中で行い、script が false を返すので送信されない
        /// （自動結線のための空の実装）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_btnShip_Click(FxEventArgs fxEventArgs)
        {
            return string.Empty;
        }

        /// <summary>
        /// 出荷ステータス更新の子画面（ShowModalScreen の子画面）を閉じた後の後処理（EV-ORD-205 手順 2・EV-ORD-404）。
        /// 確定・取消の成功・閉じるのどれでも、この受注の詳細を再読み込みする（Redirect。GET で終える）。受注が無ければ詳細の初期処理が一覧へ戻す
        /// </summary>
        /// <param name="parentFxEventArgs">親画面で押したボタンの情報</param>
        /// <param name="childFxEventArgs">子画面で押したボタンの情報</param>
        protected override void UOC_ModalDialog_End(FxEventArgs parentFxEventArgs, FxEventArgs childFxEventArgs)
        {
            this.FxRedirect(this.POrderId > 0
                ? "~/Aspx/OrdTf/OrdTfDetail.aspx?id=" + this.POrderId.ToString(CultureInfo.InvariantCulture)
                : BackUrl);
        }

        /// <summary>
        /// 編集（EV-ORD-202）。押したときに受注を読み直して（表示の後に出荷確定されたかを検出するため。ViewState の値でなく DB の値で判定する）、
        /// 出荷済なら遷移せず詳細を最新で再表示してエラーを出し、未出荷なら編集モードの URL へ遷移する。受注が無ければ（ERR-NOTFOUND）一覧へ戻る
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（出荷済のときは遷移しないので空）</returns>
        protected string UOC_btnEdit_Click(FxEventArgs fxEventArgs)
        {
            int id = this.POrderId;
            OrdTfReturnValue latest = this.CallDetail(id);
            if (latest.ErrorFlag)
            {
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, latest.ErrorMessage);   // ERR-NOTFOUND（PRE-EXIST。DEC-ORD-28）
                return BackUrl;
            }
            if (!latest.CanEdit)
            {
                this.Show(latest);
                this.AddMessage(MsgKind.Error, MsgShippedFromDetail);   // 手順 1（ORD-T4。ERR-BIZ）
                return string.Empty;
            }
            return "~/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=" + id.ToString(CultureInfo.InvariantCulture);   // 手順 2
        }

        /// <summary>
        /// 削除の確認の「はい」（別のポストバック。EV-ORD-203 手順 2〜6）。成功なら、保持された一覧状態の一覧へ戻る。
        /// 失敗（ERR-CONFLICT・ERR-BIZ）は最新を読み直して詳細に留まり、受注が無ければ（ERR-NOTFOUND）一覧へ戻る。
        /// 業務例外（BusinessApplicationException）は B層が ErrorFlag に変えて返す（ここで catch しない）
        /// </summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_Yes_Click(FxEventArgs parentFxEventArgs)
        {
            int id = this.POrderId;

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfDelete", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = this.PRowVersion;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                // 手順 6：完了メッセージ（情報）を出して、保持された一覧状態の一覧へ（一覧は再検索する）
                OrdTfListState.PutMessage(OrdTfListState.InfoKey, "受注 ID " + id.ToString(CultureInfo.InvariantCulture) + " を削除しました。");
                this.FxRedirect(BackUrl);
                return;
            }

            // 失敗：最新を読み直す（DEC-ORD-81）。受注が無ければ ERR-NOTFOUND で一覧へ、あれば詳細を最新で再表示してエラーを出す
            OrdTfReturnValue latest = this.CallDetail(id);
            if (latest.ErrorFlag)
            {
                // 止まった理由が ERR-CONFLICT なら、ERR-NOTFOUND に加えて ERR-CONFLICT も一覧へ運ぶ（DEC-ORD-105 (i)）。出荷済の ERR-BIZ は、受注が無いので運ばない（DEC-ORD-105 (ii)）
                List<string> errors = new List<string> { latest.ErrorMessage };
                if (rv.ErrorMessage == OrdTfBusiness.MsgConflict) errors.Add(rv.ErrorMessage);
                OrdTfListState.PutMessages(OrdTfListState.ErrorKey, errors.ToArray());
                this.FxRedirect(BackUrl);
                return;
            }

            this.Show(latest);
            this.AddMessage(MsgKind.Error, rv.ErrorMessage);
        }

        /// <summary>削除の確認の「いいえ」（別のポストバック）。何もしない（受注・明細・表示はそのまま）</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_No_Click(FxEventArgs parentFxEventArgs)
        {
        }

        /// <summary>削除の確認の「×」（別のポストバック）。何もしない</summary>
        /// <param name="parentFxEventArgs">確認を出したボタンのイベント引数</param>
        protected override void UOC_YesNoDialog_X_Click(FxEventArgs parentFxEventArgs)
        {
        }

        #endregion

        #region 部品

        /// <summary>B層（OrdTfDetail）を呼ぶ</summary>
        private OrdTfReturnValue CallDetail(int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfDetail", "SQL", this.UserInfo);
            pv.OrderID = id;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>出荷更新ボタンに、子画面を開く script を入れる（クリックの中で開く。子画面にこの受注と、呼び出し元＝詳細を渡す）</summary>
        private void SetShipOpen()
        {
            // 子画面（ポップアップ）の大きさ：GetScriptToShowModalScreen は起動の script だけを返すので、マスタの hidden に config の既定を入れる
            System.Web.UI.WebControls.HiddenField popupStyle = this.GetMasterWebControl("NormalScreenStyle") as System.Web.UI.WebControls.HiddenField;
            if (popupStyle != null) popupStyle.Value = GetConfigParameter.GetConfigValue(FxLiteral.DEFAULT_NORMAL_SCREEN_STYLE);

            int id = this.POrderId;
            if (id <= 0) return;
            this.btnShip.OnClientClick = this.GetScriptToShowModalScreen(
                "~/Aspx/OrdTf/OrdTfShip.aspx?id=" + id.ToString(CultureInfo.InvariantCulture) + "&from=detail") + "; return false;";
        }

        /// <summary>フッタ部のメインボタンのキャプションと活性を決める（削除だけ。出荷済は非活性。残りは非活性のまま）</summary>
        private void SetFooterButtons(bool canDelete)
        {
            WebCustomButton main1 = (WebCustomButton)this.GetMasterWebControl("btnMain1");
            main1.Text = "削除";
            main1.Enabled = canDelete;
            for (int i = 2; i <= 5; i++)
            {
                WebCustomButton b = (WebCustomButton)this.GetMasterWebControl("btnMain" + i);
                b.Enabled = false;
            }
        }

        /// <summary>明細の見出しを thead に出す（ViewState から復元した GridView も同じ）</summary>
        private void SetHeaderSection()
        {
            if (this.detailList.HeaderRow != null)
            {
                this.detailList.HeaderRow.TableSection = TableRowSection.TableHeader;
            }
        }

        /// <summary>B層の戻り値を画面に出す（I01〜I20・メインボタンと編集の活性・商品マスタに無い明細の警告）。メッセージは作り直す</summary>
        private void Show(OrdTfReturnValue rv)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;

            this.POrderId = rv.OrderID;
            this.PRowVersion = rv.RowVersion;
            this.PCanEdit = rv.CanEdit;

            // asp:Label は Text をエンコードせずに出力するので、DB の文字列は HtmlEncode を通して入れる（日付・金額・整数の書式の文字列は記号を含まない）
            this.orderId.Text = rv.OrderID.ToString(inv);
            this.status.Text = HttpUtility.HtmlEncode(rv.Status);
            this.customerName.Text = HttpUtility.HtmlEncode(rv.CustomerName);
            this.customerPhone.Text = HttpUtility.HtmlEncode(rv.CustomerPhone);
            this.customerAddress.Text = HttpUtility.HtmlEncode(rv.CustomerAddress);
            this.employeeName.Text = HttpUtility.HtmlEncode(rv.EmployeeName);
            this.orderDate.Text = Date(rv.OrderDate);
            this.requiredDate.Text = Date(rv.RequiredDate);
            this.shippedDate.Text = Date(rv.ShippedDate);
            this.shipperName.Text = HttpUtility.HtmlEncode(rv.ShipperName);
            this.shipName.Text = HttpUtility.HtmlEncode(rv.ShipName);
            this.shipAddress.Text = HttpUtility.HtmlEncode(rv.ShipAddress);
            this.shipCity.Text = HttpUtility.HtmlEncode(rv.ShipCity);
            this.shipRegion.Text = HttpUtility.HtmlEncode(rv.ShipRegion);
            this.shipPostalCode.Text = HttpUtility.HtmlEncode(rv.ShipPostalCode);
            this.shipCountry.Text = HttpUtility.HtmlEncode(rv.ShipCountry);

            List<OrdTfDetailRow> rows = new List<OrdTfDetailRow>();
            bool missing = false;
            foreach (OrdTfDetailLine l in rv.Lines)
            {
                OrdTfDetailRow r = new OrdTfDetailRow();
                r.ProductName = l.ProductName;
                r.UnitPrice = Money(l.UnitPrice);
                r.Discount = Percent(l.Discount);
                r.Price = Money(l.Price);
                r.Quantity = l.Quantity.ToString(inv);
                r.Stock = l.UnitsInStock.HasValue ? l.UnitsInStock.Value.ToString(inv) : "";
                r.Amount = Money(l.Amount);
                rows.Add(r);
                if (l.MissingProduct) missing = true;
            }
            this.detailList.DataSource = rows;
            this.detailList.DataBind();
            this.SetHeaderSection();

            this.subtotal.Text = Money(rv.Subtotal);
            this.freight.Text = rv.Freight.HasValue ? Money(rv.Freight.Value) : "";
            this.total.Text = Money(rv.Total);

            this.btnEdit.Enabled = rv.CanEdit;
            this.SetFooterButtons(rv.CanEdit);
            this.SetShipOpen();

            // 共通メッセージ領域は今回の表示のものだけにする（ViewState で持ち越した前の表示の警告を重ねない）
            this.messages.Clear();
            this.RenderMessages();
            if (missing) this.AddMessage(MsgKind.Warning, MsgMissing);
        }

        /// <summary>メッセージの種類（並びはエラー → 警告 → 情報）</summary>
        private enum MsgKind { Error = 0, Warning = 1, Info = 2 }

        /// <summary>共通メッセージ領域に出すメッセージ（種類、文言）</summary>
        private readonly List<KeyValuePair<MsgKind, string>> messages = new List<KeyValuePair<MsgKind, string>>();

        /// <summary>共通メッセージ領域に足す（同じ種類・同じ文言は重ねない）</summary>
        private void AddMessage(MsgKind kind, string text)
        {
            KeyValuePair<MsgKind, string> m = new KeyValuePair<MsgKind, string>(kind, text);
            if (!this.messages.Contains(m)) this.messages.Add(m);
            this.RenderMessages();
        }

        /// <summary>共通メッセージ領域を描く：1 件 1 行（div）、種類は行ごとの class。領域自身は class を持たない。エラー → 警告 → 情報</summary>
        private void RenderMessages()
        {
            string[] css = { "text-danger", "text-warning", "text-info" };
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int k = 0; k < 3; k++)
            {
                foreach (KeyValuePair<MsgKind, string> m in this.messages)
                {
                    if ((int)m.Key == k) sb.Append("<div class=\"").Append(css[k]).Append("\">").Append(HttpUtility.HtmlEncode(m.Value)).Append("</div>");
                }
            }
            this.messageArea.InnerHtml = sb.ToString();
        }

        /// <summary>日付 yyyy/MM/dd（NULL は空。共通仕様 4 節）</summary>
        private static string Date(DateTime? v)
        {
            return v.HasValue ? v.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }

        /// <summary>金額（千区切り・小数 2 桁。小数第 3 位を四捨五入。共通仕様 3 節）</summary>
        private static string Money(decimal v)
        {
            return Math.Round(v, 2, MidpointRounding.AwayFromZero).ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>割引率の百分率（0.15 → 15%。端数があれば小数で 12.5%。DEC-ORD-25）</summary>
        private static string Percent(decimal v)
        {
            return (v * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        #endregion
    }

    /// <summary>
    /// 編集・保存から詳細へ運ぶメッセージ（保存の完了・出荷済・ERR-CONFLICT）。Session の「1 回だけ出す値」で持つ（Redirect をまたぐ）。
    /// Session は StateServer なので、直列化できる文字列で持つ（1 件 = 種類 1 文字 + タブ + 文言。件の間は改行）
    /// </summary>
    public static class OrdTfDetailNotice
    {
        /// <summary>Session のキー</summary>
        private const string Key = "OrdTfDetailNotice";

        /// <summary>メッセージを足す</summary>
        /// <param name="isError">true = エラー、false = 情報</param>
        /// <param name="text">文言</param>
        public static void Put(bool isError, string text)
        {
            string cur = HttpContext.Current.Session[Key] as string;
            HttpContext.Current.Session[Key] = (string.IsNullOrEmpty(cur) ? "" : cur + "\n") + (isError ? "E" : "I") + "\t" + text;
        }

        /// <summary>持たせたメッセージを取り出して消す（1 回だけ出す）</summary>
        /// <returns>（エラーか、文言）の並び。無ければ空</returns>
        public static List<KeyValuePair<bool, string>> Take()
        {
            List<KeyValuePair<bool, string>> list = new List<KeyValuePair<bool, string>>();
            string s = HttpContext.Current.Session[Key] as string;
            HttpContext.Current.Session.Remove(Key);
            if (string.IsNullOrEmpty(s)) return list;
            foreach (string line in s.Split('\n'))
            {
                int t = line.IndexOf('\t');
                if (t < 1) continue;
                list.Add(new KeyValuePair<bool, string>(line[0] == 'E', line.Substring(t + 1)));
            }
            return list;
        }
    }

    /// <summary>受注詳細の明細 1 行の表示用（GridView へバインドする。値は表示の書式の文字列）</summary>
    public class OrdTfDetailRow
    {
        /// <summary>商品名</summary>
        public string ProductName { get; set; }

        /// <summary>単価</summary>
        public string UnitPrice { get; set; }

        /// <summary>割引率</summary>
        public string Discount { get; set; }

        /// <summary>価格</summary>
        public string Price { get; set; }

        /// <summary>数量</summary>
        public string Quantity { get; set; }

        /// <summary>在庫</summary>
        public string Stock { get; set; }

        /// <summary>明細金額</summary>
        public string Amount { get; set; }
    }
}
