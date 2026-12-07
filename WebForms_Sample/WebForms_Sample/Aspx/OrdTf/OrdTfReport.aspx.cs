//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfReport
//* クラス日本語名  ：受注帳票プレビュー（SC-ORD-05）の画面コード
//*
//* 作成日時        ：2026/12/07
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/07  実装役            新規作成（OrdTfReportCase13 ケース 3 段 2：開ける最小の土台）
//*  2026/12/07  実装役            実装（段 4。EV-ORD-501・504。受注 ID で B層が読む。ERR-NOTFOUND は保持された一覧状態で一覧へ。OrdTfReportCase13）
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

using Touryo.Infrastructure.Business.Presentation;
using Touryo.Infrastructure.Public.Db;

namespace WebForms_Sample.Aspx.OrdTf
{
    /// <summary>
    /// 受注帳票プレビュー（SC-ORD-05）の画面コード（GET だけ。入力なし）。
    /// 種別の切替は script（クライアントだけ。DB を読み直さない＝EV-ORD-502）、印刷は window.print()（EV-ORD-503）。サーバが行うのは初期表示（EV-ORD-501）だけ。
    /// </summary>
    public partial class OrdTfReport : MyBaseController
    {
        #region 定数

        /// <summary>一覧への復帰の URL（保持された一覧状態を復元する。ERR-NOTFOUND の戻り。DEC-ORD-70・96）</summary>
        private const string BackUrl = "~/Aspx/OrdTf/OrdTf.aspx?back=1";

        /// <summary>B層呼び出しの分離レベル（一覧・詳細と同じ。読み取りだけ）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        #endregion

        #region 画面状態（ViewState。表示は Label が持つので、行の d-none の描画のために種別と受注 ID を持つ）

        /// <summary>受注 ID（戻る：詳細の URL に使う）</summary>
        private int POrderId { get { object o = this.ViewState["POrderId"]; return o == null ? 0 : (int)o; } set { this.ViewState["POrderId"] = value; } }

        /// <summary>請求書か（false は納品書）。.aspx が行の d-none・select の選択を出すのに使う</summary>
        protected bool IsInvoice { get { object o = this.ViewState["IsInvoice"]; return o != null && (bool)o; } set { this.ViewState["IsInvoice"] = value; } }

        /// <summary>戻る（SC-ORD-05-B02）の行き先：受注詳細（GET。保持された一覧状態は触らない）</summary>
        protected string BackHref
        {
            get { return "OrdTfDetail.aspx?id=" + this.POrderId.ToString(CultureInfo.InvariantCulture); }
        }

        #endregion

        #region Page LoadのUOCメソッド

        /// <summary>Page LoadのUOCメソッド（個別：初回Load）。受注帳票プレビューの表示（EV-ORD-501）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
            int id;
            if (!int.TryParse(this.Request.QueryString["id"], NumberStyles.None, CultureInfo.InvariantCulture, out id))
            {
                // 受注 ID が無い・数値でない URL は定めない（DEC-ORD-71）。保持された一覧状態の一覧へ戻す（メッセージなし）
                this.FxRedirect(BackUrl);
                return;
            }

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfReport", "SQL", this.UserInfo);
            pv.OrderID = id;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag)
            {
                // 受注が無い（ERR-NOTFOUND。手順 1）：エラーを持たせて、保持された一覧状態の一覧へ戻る（DEC-ORD-70・96。一覧が取り出して消す）
                OrdTfListState.PutMessage(OrdTfListState.ErrorKey, rv.ErrorMessage);
                this.FxRedirect(BackUrl);
                return;
            }

            // 帳票種別が invoice 以外は納品書（DEC-ORD-71：定めない）
            this.IsInvoice = string.Equals(this.Request.QueryString["type"], "invoice", StringComparison.Ordinal);
            this.POrderId = rv.OrderID;
            this.Show(rv);
        }

        /// <summary>Page LoadのUOCメソッド（個別：Post Back）。帳票はポストバックしない（表示は ViewState の Label が持つ）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
        }

        #endregion

        #region 表示

        /// <summary>B層の戻り値を画面に出す（I02〜I14）。asp:Label は Text をエンコードしないので、DB の文字列は HtmlEncode を通して入れる</summary>
        private void Show(OrdTfReturnValue rv)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;

            this.reportTitle.Text = this.IsInvoice ? "請求書" : "納品書";
            this.issueDate.Text = Date(rv.IssueDate);
            this.orderId.Text = rv.OrderID.ToString(inv);
            this.shipTo.Text = HttpUtility.HtmlEncode(rv.ShipToText);   // 連結は B層（DEC-ORD-65）
            this.orderDate.Text = Date(rv.OrderDate);
            this.shippedDate.Text = Date(rv.ShippedDate);
            this.shipperName.Text = HttpUtility.HtmlEncode(rv.ShipperName);
            this.employeeName.Text = HttpUtility.HtmlEncode(rv.EmployeeName);
            this.dueDate.Text = Date(rv.DueDate);

            List<OrdTfReportRow> rows = new List<OrdTfReportRow>();
            foreach (OrdTfDetailLine l in rv.Lines)
            {
                OrdTfReportRow r = new OrdTfReportRow();
                r.ProductName = l.ProductName;   // BoundField が HtmlEncode する（既定）ので、生の値を渡す
                r.UnitPrice = Money(l.UnitPrice);
                r.Discount = Percent(l.Discount);
                r.Price = Money(l.Price);
                r.Quantity = l.Quantity.ToString(inv);
                r.Amount = Money(l.Amount);
                rows.Add(r);
            }
            this.reportLines.DataSource = rows;
            this.reportLines.DataBind();
            if (this.reportLines.HeaderRow != null) this.reportLines.HeaderRow.TableSection = TableRowSection.TableHeader;

            this.subtotal.Text = Money(rv.Subtotal);
            this.freight.Text = rv.Freight.HasValue ? Money(rv.Freight.Value) : "";
            this.total.Text = Money(rv.Total);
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

        /// <summary>割引率の百分率（0.15 → 15%。端数があれば小数で 12.5%。DEC-ORD-68）</summary>
        private static string Percent(decimal v)
        {
            return (v * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        #endregion
    }

    /// <summary>受注帳票の明細 1 行の表示用（GridView へバインドする。値は表示の書式の文字列）</summary>
    public class OrdTfReportRow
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

        /// <summary>明細金額</summary>
        public string Amount { get; set; }
    }
}
