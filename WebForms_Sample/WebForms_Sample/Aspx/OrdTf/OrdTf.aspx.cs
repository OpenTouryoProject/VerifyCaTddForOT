//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTf
//* クラス日本語名  ：受注一覧（SC-ORD-01）の画面コード
//*
//* 作成日時        ：2026/11/14
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/11/14  実装役            新規作成
//*  2026/12/01  実装役            共通メッセージ領域を 1 件 1 行にし、検証エラーと 0 件の知らせを両方出す（OrdTfMessagesCase13）
//*  2026/12/02  実装役            一覧の並べ替え（EV-ORD-105）・ページ番号の入力（DEC-CMN-08・13）を足した（OrdTfListCase13）
//*  2026/12/04  実装役            受注 ID の選択（EV-ORD-106）・新規登録（EV-ORD-107）・一覧状態の Session への保持と復帰（EV-ORD-206）を足した（OrdTfDetailCase13）
//*  2026/12/04  実装役            受注日のエラー（asp:Label の Text）を HtmlEncode を通して入れるようにした（OrdTfDetailFollowup）
//*  2026/12/06  実装役            10 列目「操作」の出荷更新ボタンと、出荷ステータス更新の子画面を閉じた後の再読み込みを足した（OrdTfShipCase13 ケース 3）
//*  2026/12/07  実装役            一覧へ戻ったときのエラーを複数件運べるようにした（PutMessages。OrdTfShipFollowup ケース 3。DEC-ORD-93）
//*  2026/12/09  実装役            検索条件のクリア（EV-ORD-103。UOC_btnClear_Click）を足した。入力欄・保持する条件（ViewState）・Session の一覧状態・メッセージを初期に戻す（OrdTfComplete）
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
    /// 受注一覧（SC-ORD-01）の画面コード
    /// 一覧状態（最後に実行した検索の条件・現在ページ・総ページ数）は ViewState で持つ（Session は使わない）。
    /// </summary>
    public partial class OrdTf : MyBaseController
    {
        #region 定数

        /// <summary>0 件の知らせ（EV-ORD-101 手順 7。エラーとしない）</summary>
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>出荷状況の選択肢（固定値。SC-ORD-01-I05）</summary>
        private static readonly string[] StatusValues = { "すべて", "未出荷", "出荷済", "納期遅延" };

        /// <summary>並べ替えできる列のキーの許可リスト（SC-ORD-01-I06 の「並べ替え」が可の 7 列。画面から来る値はこれに限る）と、見出しの表示名</summary>
        private static readonly string[][] SortCols =
        {
            new[] { "OrderID", "受注 ID" }, new[] { "CustomerName", "顧客名" }, new[] { "EmployeeName", "担当者名" },
            new[] { "OrderDate", "受注日" }, new[] { "RequiredDate", "要求納期" }, new[] { "ShippedDate", "出荷日" },
            new[] { "ShipperName", "配送業者" },
        };

        /// <summary>B層呼び出しの分離レベル（読み取りだけ。B層のテストと同じ値）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        #endregion

        #region 一覧状態の保持（ViewState。最後に実行した検索の条件・ページ。DEC-ORD-04）

        /// <summary>保持：顧客</summary>
        private string PCustomerID { get { return (string)this.ViewState["PCustomerID"] ?? ""; } set { this.ViewState["PCustomerID"] = value; } }

        /// <summary>保持：担当者</summary>
        private string PEmployeeID { get { return (string)this.ViewState["PEmployeeID"] ?? ""; } set { this.ViewState["PEmployeeID"] = value; } }

        /// <summary>保持：受注日（開始）</summary>
        private string POrderDateFrom { get { return (string)this.ViewState["POrderDateFrom"] ?? ""; } set { this.ViewState["POrderDateFrom"] = value; } }

        /// <summary>保持：受注日（終了）</summary>
        private string POrderDateTo { get { return (string)this.ViewState["POrderDateTo"] ?? ""; } set { this.ViewState["POrderDateTo"] = value; } }

        /// <summary>保持：出荷状況</summary>
        private string PShippedStatus { get { return (string)this.ViewState["PShippedStatus"] ?? StatusValues[0]; } set { this.ViewState["PShippedStatus"] = value; } }

        /// <summary>保持：並べ替える列のキー（空は既定の並び。EV-ORD-105）</summary>
        private string PSortColumn { get { return (string)this.ViewState["PSortColumn"] ?? ""; } set { this.ViewState["PSortColumn"] = value; } }

        /// <summary>保持：true = 降順</summary>
        private bool PSortDescending { get { object o = this.ViewState["PSortDescending"]; return o != null && (bool)o; } set { this.ViewState["PSortDescending"] = value; } }

        /// <summary>保持：現在ページ</summary>
        private int PPageNo { get { object o = this.ViewState["PPageNo"]; return o == null ? 1 : (int)o; } set { this.ViewState["PPageNo"] = value; } }

        /// <summary>保持：総ページ数（ページ移動の判定に使う。EV-ORD-104 手順 1）</summary>
        private int PTotalPages { get { object o = this.ViewState["PTotalPages"]; return o == null ? 1 : (int)o; } set { this.ViewState["PTotalPages"] = value; } }

        #endregion

        #region Page LoadのUOCメソッド

        /// <summary>Page LoadのUOCメソッド（個別：初回Load）。受注一覧のページ読み込み（EV-ORD-101）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
            this.SetFooterButtons();

            // 選択肢の構築（手順 1・2）。先頭は空白（すべて）。出荷状況は「すべて」を選択
            this.BuildChoices();

            // 一覧への復帰（?back=1。EV-ORD-206・EV-ORD-101 手順 3）のときだけ、保持された一覧状態を復元して再検索する。
            // 復帰以外（メニューからと同じ直接の表示）は、保持した状態を使わず既定の一覧を表示する（DEC-ORD-20）
            bool back = this.Request.QueryString["back"] == "1";
            OrdTfListState st = back ? OrdTfListState.Load() : null;
            int pageNo = 1;
            if (st != null)
            {
                // 入力欄を復元する（最後に実行した検索の条件。入力欄の今の値でない。DEC-ORD-19）。選択肢に無い値は選べないので既定のまま
                SelectIfExists(this.CustomerID, st.CustomerID);
                SelectIfExists(this.EmployeeID, st.EmployeeID);
                this.OrderDateFrom.Text = st.OrderDateFrom;
                this.OrderDateTo.Text = st.OrderDateTo;
                SelectIfExists(this.ShippedStatus, st.ShippedStatus);
                this.Retain(st.CustomerID, st.EmployeeID, st.OrderDateFrom, st.OrderDateTo, st.ShippedStatus);
                this.PSortColumn = st.SortColumn;
                this.PSortDescending = st.SortDescending;
                pageNo = st.PageNo < 1 ? 1 : st.PageNo;   // ページが無くなっていれば B層が最終ページにする（DEC-ORD-23）
            }
            else
            {
                // 検索条件は未指定、ページは 1。手順 3〜7
                this.Retain(this.CustomerID.SelectedValue, this.EmployeeID.SelectedValue,
                    this.OrderDateFrom.Text, this.OrderDateTo.Text, this.ShippedStatus.SelectedValue);
            }

            if (back)
            {
                // 戻ったときのメッセージ（削除の完了・ERR-NOTFOUND。1 回だけ出す）。並びはエラー → 情報。0 件の知らせは ShowList が後ろに足す
                // エラーは複数件運べる（PutMessages。保存の ERR-CONFLICT の後に受注が消えていたときの 2 行。DEC-ORD-93）。1 行ずつ足す
                string error = OrdTfListState.TakeMessage(OrdTfListState.ErrorKey);
                string info = OrdTfListState.TakeMessage(OrdTfListState.InfoKey);
                if (!string.IsNullOrEmpty(error))
                {
                    foreach (string e in error.Split('\n')) if (e.Length > 0) this.AddMessage(true, e);
                }
                if (!string.IsNullOrEmpty(info)) this.AddMessage(false, info);
            }

            this.ExecuteSearch(pageNo);
        }

        /// <summary>Page LoadのUOCメソッド（個別：Post Back）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
            // マスタ上のボタンの状態は ViewState で復元されるが、画面の初期処理の決めを毎回明示する
            this.SetFooterButtons();
        }

        #endregion

        #region イベント ハンドラ

        /// <summary>
        /// 受注の検索（EV-ORD-102）。マスタ上の btnMain1（検索）の Click
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_footerScreen_btnMain1_Click(FxEventArgs fxEventArgs)
        {
            this.ClearMessages();

            OrdTfReturnValue rv = this.CallSearch(
                this.CustomerID.SelectedValue, this.EmployeeID.SelectedValue,
                this.OrderDateFrom.Text, this.OrderDateTo.Text, this.ShippedStatus.SelectedValue, 1,
                this.PSortColumn, this.PSortDescending);   // 並べ替えは現在の指定を維持し、ページは 1 に戻す（EV-ORD-102 手順 3）

            if (rv.ErrorFlag)
            {
                // 検証エラー：入力値は入力のまま。一覧・総件数・ページ情報・保持した一覧状態は更新せず、直前のままにする（DEC-ORD-03）
                this.ShowError(rv);
                OrdTfReturnValue prev = this.CallSearch(
                    this.PCustomerID, this.PEmployeeID, this.POrderDateFrom, this.POrderDateTo, this.PShippedStatus, this.PPageNo,
                    this.PSortColumn, this.PSortDescending);
                this.ShowList(prev);
            }
            else
            {
                // 成功：実行した検索の条件を保持する（EV-ORD-102 手順 5）
                this.Retain(this.CustomerID.SelectedValue, this.EmployeeID.SelectedValue,
                    this.OrderDateFrom.Text, this.OrderDateTo.Text, this.ShippedStatus.SelectedValue);
                this.ShowList(rv);
                this.RetainPage(rv);
            }

            return string.Empty;
        }

        /// <summary>
        /// 受注 ID の選択（EV-ORD-106）。受注 ID のリンクの script が、受注 ID を openId に入れて見えない送信元 btnOpenGo を押す。
        /// 一覧状態（最後に実行した検索の条件・ページ・並べ替え）は、実行した検索のたびに Session に保持してあるので、ここでは詳細の URL を返すだけ
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（詳細。Redirect）。受注 ID が整数でなければ遷移しない</returns>
        protected string UOC_btnOpenGo_Click(FxEventArgs fxEventArgs)
        {
            int id;
            if (!int.TryParse(this.openId.Value, NumberStyles.None, CultureInfo.InvariantCulture, out id)) return string.Empty;
            return "~/Aspx/OrdTf/OrdTfDetail.aspx?id=" + id.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 新規登録（EV-ORD-107）。一覧状態は保持してあるので（入力欄だけ変えた値は含まない。DEC-ORD-86）、受注登録の URL を返すだけ
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（受注登録。Redirect）</returns>
        protected string UOC_btnNew_Click(FxEventArgs fxEventArgs)
        {
            return "~/Aspx/OrdTf/OrdTfEdit.aspx?mode=new";
        }

        /// <summary>
        /// 検索条件のクリア（EV-ORD-103。SC-ORD-01-B02）。検索条件の領域の btnClear の Click
        /// 条件を未指定・出荷状況を「すべて」・並べ替えを既定・ページを 1 に戻し、条件なしで検索し直す（検証は無い）。
        /// 前の検索のエラー・一覧へ戻ったときの知らせは、クリアの応答に出さない（DEC-CMN-16・DEC-CMN-17。ViewState で持ち越されるため先頭で消す）。
        /// 保持する条件（ViewState）と Session の一覧状態も、その状態にする（EV-ORD-102 手順 5。ExecuteSearch → RetainPage が Session に保存する）
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL（遷移しないので空）</returns>
        protected string UOC_btnClear_Click(FxEventArgs fxEventArgs)
        {
            this.ClearMessages();

            // 入力欄を未指定にする（ポストバックで入力された値が戻ってくるので、明示的に設定する）
            SelectIfExists(this.CustomerID, "");
            SelectIfExists(this.EmployeeID, "");
            this.OrderDateFrom.Text = "";
            this.OrderDateTo.Text = "";
            this.ShippedStatus.SelectedValue = StatusValues[0];

            // 保持する条件（最後に実行した検索の条件）と並べ替えを初期にする。ページ移動・並べ替えはこの値で検索する（DEC-ORD-04）
            this.Retain("", "", "", "", StatusValues[0]);
            this.PSortColumn = "";
            this.PSortDescending = false;

            // 条件なしで、ページ 1 を検索する（ページ番号の入力欄・一覧状態の Session もここで更新される）
            this.ExecuteSearch(1);

            return string.Empty;
        }

        /// <summary>
        /// 一覧の並べ替え（EV-ORD-105）。見出しのリンクの script が、列のキーを sortKey に入れて見えない送信元 btnSortGo を押す
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnSortGo_Click(FxEventArgs fxEventArgs)
        {
            this.ClearMessages();   // 前の検索のエラーを次の操作の応答で出さない（DEC-CMN-12。ViewState で持ち越されるため先頭で消す）

            string sort = this.sortKey.Value;
            // 許可リストの外の値は処理しない（並べ替えを変えない。決まった候補の外を B層へ渡さない）
            if (Array.FindIndex(SortCols, c => c[0] == sort) >= 0)
            {
                if (sort == this.PSortColumn)
                {
                    this.PSortDescending = !this.PSortDescending;   // 同じ列なら方向を反転（手順 1）
                }
                else
                {
                    this.PSortColumn = sort;                         // 異なる列なら当該列の昇順
                    this.PSortDescending = false;
                }
            }

            // ページは 1 に戻し、保持された検索条件と新しい並べ替えで検索し直す（手順 3・4。DEC-ORD-04）。入力欄は入力のまま
            OrdTfReturnValue rv = this.CallSearch(
                this.PCustomerID, this.PEmployeeID, this.POrderDateFrom, this.POrderDateTo, this.PShippedStatus, 1,
                this.PSortColumn, this.PSortDescending);
            this.ShowList(rv);   // 0 件なら 0 件の知らせを出し続ける（DEC-ORD-17）
            this.RetainPage(rv);

            return string.Empty;
        }

        /// <summary>
        /// ページ番号の入力（DEC-CMN-08）。#pageNo の Enter の script が、見えない送信元 btnPageGo を押す
        /// </summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnPageGo_Click(FxEventArgs fxEventArgs)
        {
            return this.MovePage(this.ParsePageInput(this.pageNo.Text, this.PPageNo, this.PTotalPages), true);
        }

        /// <summary>先頭ページ（EV-ORD-104）</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnPageFirst_Click(FxEventArgs fxEventArgs) { return this.MovePage(1); }

        /// <summary>前ページ（EV-ORD-104）</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnPagePrev_Click(FxEventArgs fxEventArgs) { return this.MovePage(this.PPageNo - 1); }

        /// <summary>次ページ（EV-ORD-104）</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnPageNext_Click(FxEventArgs fxEventArgs) { return this.MovePage(this.PPageNo + 1); }

        /// <summary>末尾ページ（EV-ORD-104）</summary>
        /// <param name="fxEventArgs">Event Handlerの共通引数</param>
        /// <returns>URL</returns>
        protected string UOC_btnPageLast_Click(FxEventArgs fxEventArgs) { return this.MovePage(this.PTotalPages); }

        #endregion

        #region 部品

        /// <summary>
        /// 出荷ステータス更新の子画面（ShowModalScreen の子画面）を閉じた後の後処理（EV-ORD-108 手順 2・EV-ORD-404。F-5）。
        /// 確定・取消の成功・閉じる・ERR-NOTFOUND のどれでも、保持された一覧状態（最後に実行した検索の条件・ページ・並べ替え。DEC-ORD-51）で
        /// 一覧を再読み込みする（Redirect。GET で終えるので、親の再読み込みで送信は再送されない）。メッセージは子画面が Session に持たせてある
        /// </summary>
        /// <param name="parentFxEventArgs">親画面で押したボタンの情報</param>
        /// <param name="childFxEventArgs">子画面で押したボタンの情報</param>
        protected override void UOC_ModalDialog_End(FxEventArgs parentFxEventArgs, FxEventArgs childFxEventArgs)
        {
            this.FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1");
        }

        /// <summary>一覧のページ切替（EV-ORD-104）</summary>
        /// <param name="target">移動先のページ番号</param>
        /// <returns>URL（遷移しないので空）</returns>
        private string MovePage(int target)
        {
            return this.MovePage(target, false);
        }

        /// <summary>一覧のページ切替（EV-ORD-104・DEC-CMN-08）</summary>
        /// <param name="target">移動先のページ番号</param>
        /// <param name="fromInput">ページ番号の入力欄からか（範囲は ParsePageInput が詰めている）</param>
        /// <returns>URL（遷移しないので空）</returns>
        private string MovePage(int target, bool fromInput)
        {
            this.ClearMessages();

            // 移動先のページ番号を求める。1 未満または総ページ数を超える場合は移動しない（手順 1。ボタンの移動）
            if (!fromInput && (target < 1 || target > this.PTotalPages)) target = this.PPageNo;

            // 保持された（最後に実行した検索の）条件で検索する（DEC-ORD-04）。入力欄は入力のまま
            OrdTfReturnValue rv = this.CallSearch(
                this.PCustomerID, this.PEmployeeID, this.POrderDateFrom, this.POrderDateTo, this.PShippedStatus, target,
                this.PSortColumn, this.PSortDescending);
            this.ShowList(rv);
            this.RetainPage(rv);   // 取り直した総ページ数での最終ページを含む（DEC-ORD-06）

            return string.Empty;
        }

        /// <summary>フッタ部のメインボタンのキャプションと活性を決める（検索だけ活性。残りは非活性のまま）</summary>
        private void SetFooterButtons()
        {
            WebCustomButton main1 = (WebCustomButton)this.GetMasterWebControl("btnMain1");
            main1.Text = "検索";
            main1.Enabled = true;
            for (int i = 2; i <= 5; i++)
            {
                WebCustomButton b = (WebCustomButton)this.GetMasterWebControl("btnMain" + i);
                b.Enabled = false;
            }
        }

        /// <summary>選択肢を構築する（顧客・担当者は B層、出荷状況は固定値）</summary>
        private void BuildChoices()
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfInit", "SQL", this.UserInfo);
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            Bind(this.CustomerID, rv.CustomerOptions);
            Bind(this.EmployeeID, rv.EmployeeOptions);

            this.ShippedStatus.Items.Clear();
            foreach (string s in StatusValues)
            {
                this.ShippedStatus.Items.Add(new System.Web.UI.WebControls.ListItem(s, s));
            }
            this.ShippedStatus.SelectedValue = StatusValues[0];
        }

        /// <summary>B層の選択肢をドロップダウンへ（先頭は B層が置く空白の選択肢）</summary>
        private static void Bind(DropDownList ddl, List<OrdTfOption> options)
        {
            ddl.Items.Clear();
            foreach (OrdTfOption o in options)
            {
                ddl.Items.Add(new System.Web.UI.WebControls.ListItem(o.Text, o.Value));
            }
        }

        /// <summary>B層（OrdTfSearch）を呼ぶ</summary>
        private OrdTfReturnValue CallSearch(string customerId, string employeeId,
            string from, string to, string status, int pageNo, string sortColumn, bool sortDescending)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ContentPageFileNoEx, "-", "OrdTfSearch", "SQL", this.UserInfo);
            pv.CustomerID = customerId;
            int e;
            pv.EmployeeID = int.TryParse(employeeId, out e) ? (int?)e : null;
            pv.OrderDateFrom = from;
            pv.OrderDateTo = to;
            pv.ShippedStatus = status;
            pv.PageNo = pageNo;
            // 並べ替えの列キーは、どの経路（検索・ページ移動・並べ替え・検証エラーの直前の検索・初期表示）でも、B層へ渡す前にここで許可リストに照合する。
            // ViewState・POST から来た値が許可リストの外なら、並べ替えなし（既定の並び）にする（決まった候補の外を B層へ渡さない）
            bool known = !string.IsNullOrEmpty(sortColumn) && Array.FindIndex(SortCols, c => c[0] == sortColumn) >= 0;
            pv.SortColumn = known ? sortColumn : null;
            pv.SortDescending = known && sortDescending;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>保持された条件で検索して表示する（初期表示用）</summary>
        private void ExecuteSearch(int pageNo)
        {
            OrdTfReturnValue rv = this.CallSearch(
                this.PCustomerID, this.PEmployeeID, this.POrderDateFrom, this.POrderDateTo, this.PShippedStatus, pageNo,
                this.PSortColumn, this.PSortDescending);
            this.ShowList(rv);
            this.RetainPage(rv);
        }

        /// <summary>
        /// ページ番号の入力（DEC-CMN-08）から移動先を求める。整数で総ページ数より大きければ最終ページ、1 未満なら 1。
        /// 空・整数でない値は移らない（今のページ番号を返す。メッセージは出さない）。桁数に上限は無い（Int32 を超える整数も整数）
        /// </summary>
        private int ParsePageInput(string input, int current, int totalPages)
        {
            if (input == null || !System.Text.RegularExpressions.Regex.IsMatch(input, @"^-?[0-9]+$")) return current;
            if (input.StartsWith("-")) return 1;

            string digits = input.TrimStart('0');
            if (digits.Length > 9) return Math.Max(1, totalPages);   // Int32 に収まらない大きさの正の整数
            int n = digits.Length == 0 ? 0 : int.Parse(digits, CultureInfo.InvariantCulture);
            return Math.Min(Math.Max(1, n), Math.Max(1, totalPages));
        }

        /// <summary>検索条件を一覧状態として保持する</summary>
        private void Retain(string customerId, string employeeId, string from, string to, string status)
        {
            this.PCustomerID = customerId;
            this.PEmployeeID = employeeId;
            this.POrderDateFrom = from;
            this.POrderDateTo = to;
            this.PShippedStatus = status;
        }

        /// <summary>現在ページ・総ページ数を一覧状態として保持する</summary>
        private void RetainPage(OrdTfReturnValue rv)
        {
            this.PPageNo = rv.PageNo;
            this.PTotalPages = rv.TotalPages;

            // 実行した検索のたびに、一覧状態を Session にも保持する（EV-ORD-102 手順 5。遷移・復帰をまたぐ）。
            // 検証エラーで中断した検索は、ここを通らないので更新しない（DEC-ORD-03）
            OrdTfListState.Save(new OrdTfListState
            {
                CustomerID = this.PCustomerID,
                EmployeeID = this.PEmployeeID,
                OrderDateFrom = this.POrderDateFrom,
                OrderDateTo = this.POrderDateTo,
                ShippedStatus = this.PShippedStatus,
                SortColumn = this.PSortColumn,
                SortDescending = this.PSortDescending,
                PageNo = this.PPageNo
            });
        }

        /// <summary>選択肢にある値なら選ぶ（無ければ既定のまま）</summary>
        private static void SelectIfExists(DropDownList ddl, string value)
        {
            System.Web.UI.WebControls.ListItem item = ddl.Items.FindByValue(value ?? "");
            if (item != null) ddl.SelectedValue = item.Value;
        }

        /// <summary>共通メッセージ領域のエラー（今回の要求で出すもの。1 件 1 行。同じ文言は重ねない）</summary>
        private readonly List<string> errorMessages = new List<string>();

        /// <summary>共通メッセージ領域の情報（同上）</summary>
        private readonly List<string> infoMessages = new List<string>();

        /// <summary>共通メッセージ領域・項目単位のエラーを空にする（今回の操作の知らせだけを出す）</summary>
        private void ClearMessages()
        {
            this.errorMessages.Clear();
            this.infoMessages.Clear();
            this.RenderMessages();
            this.OrderDateFromError.Text = "";
            this.OrderDateToError.Text = "";
        }

        /// <summary>共通メッセージ領域に出すメッセージを足す（同じ文言は足さない）。並びはエラー → 情報</summary>
        private void AddMessage(bool isError, string text)
        {
            List<string> list = isError ? this.errorMessages : this.infoMessages;
            if (!list.Contains(text)) list.Add(text);
            this.RenderMessages();
        }

        /// <summary>共通メッセージ領域を描く：1 件 1 行（div）、種類は行ごとの class。領域自身は class を持たない</summary>
        private void RenderMessages()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string m in this.errorMessages) sb.Append("<div class=\"text-danger\">").Append(HttpUtility.HtmlEncode(m)).Append("</div>");
            foreach (string m in this.infoMessages) sb.Append("<div class=\"text-info\">").Append(HttpUtility.HtmlEncode(m)).Append("</div>");
            this.messageArea.InnerHtml = sb.ToString();
        }

        /// <summary>一覧・総件数・ページ情報・ページ移動の活性を表示する。0 件なら知らせ（情報）を足す</summary>
        private void ShowList(OrdTfReturnValue rv)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;

            // 子画面（ポップアップ）の大きさ：GetScriptToShowModalScreen は起動の script だけを返すので、マスタの hidden に config の既定を入れる
            System.Web.UI.WebControls.HiddenField popupStyle = this.GetMasterWebControl("NormalScreenStyle") as System.Web.UI.WebControls.HiddenField;
            if (popupStyle != null) popupStyle.Value = GetConfigParameter.GetConfigValue(FxLiteral.DEFAULT_NORMAL_SCREEN_STYLE);

            List<OrdTfListRow> rows = new List<OrdTfListRow>();
            foreach (OrdTfRow r in rv.Rows)
            {
                OrdTfListRow v = new OrdTfListRow();
                v.OrderID = r.OrderID.ToString(inv);
                v.CustomerName = r.CustomerName ?? "";
                v.EmployeeName = r.EmployeeName ?? "";
                v.OrderDate = r.OrderDate.HasValue ? r.OrderDate.Value.ToString("yyyy/MM/dd", inv) : "";
                v.RequiredDate = r.RequiredDate.HasValue ? r.RequiredDate.Value.ToString("yyyy/MM/dd", inv) : "";
                v.ShippedDate = r.ShippedDate.HasValue ? r.ShippedDate.Value.ToString("yyyy/MM/dd", inv) : "";
                v.ShipperName = r.ShipperName ?? "";
                v.TotalAmount = r.TotalAmount.ToString("#,##0.00", inv);
                v.Status = r.Status;
                v.Op = "";
                rows.Add(v);
            }

            this.orderList.DataSource = rows;
            this.orderList.DataBind();
            if (this.orderList.HeaderRow != null)
            {
                // 見出しの行を thead に出す（既定は thead を出さない）
                this.orderList.HeaderRow.TableSection = TableRowSection.TableHeader;
            }
            for (int i = 0; i < this.orderList.Rows.Count; i++)
            {
                // 1 列目の受注 ID は詳細へのリンク（EV-ORD-106。リンクの script が見えない送信元 btnOpenGo を押す）
                System.Web.UI.WebControls.TableCell idCell = this.orderList.Rows[i].Cells[0];
                idCell.Controls.Clear();
                idCell.Controls.Add(new System.Web.UI.LiteralControl(
                    "<a href=\"javascript:void(0)\" onclick=\"return OrdTfOpen('" + rows[i].OrderID + "');\">" +
                    HttpUtility.HtmlEncode(rows[i].OrderID) + "</a>"));

                // 10 列目「操作」：出荷更新のボタン（出荷済は「出荷変更」。DEC-ORD-50。常時活性）。type="button" でフォームを送信せず、
                // クリックの中で子画面（出荷ステータス更新。SC-ORD-04）を開く（ポップアップ ブロックに止められない開き方。決定 4）
                System.Web.UI.WebControls.TableCell opCell = this.orderList.Rows[i].Cells[9];
                opCell.Controls.Clear();
                string shipUrl = "~/Aspx/OrdTf/OrdTfShip.aspx?id=" + rows[i].OrderID + "&from=list";
                string shipScript = this.GetScriptToShowModalScreen(shipUrl) + "; return false;";
                opCell.Controls.Add(new System.Web.UI.LiteralControl(
                    "<button type=\"button\" class=\"btn btn-sm btn-outline-primary btn-ship\" onclick=\"" +
                    HttpUtility.HtmlAttributeEncode(shipScript) + "\">" +
                    (rows[i].ShippedDate.Length > 0 ? "出荷変更" : "出荷更新") + "</button>"));

                // 納期遅延の行は強調（他の行は class を持たない）
                if (rows[i].Status == "納期遅延") this.orderList.Rows[i].CssClass = "table-danger";
            }

            // 並べ替え可の 7 列の見出しに、見出しのリンク（#sort + 列のキー）を差し込む。th のテキストは表示名のまま（0 件でも見出しは出る）。
            // 現在の並べ替え列・方向は aria-sort と強調の class で示す（形は実装に任せる。DEC-ORD-16）
            if (this.orderList.HeaderRow != null)
            {
                string cur = this.PSortColumn;
                for (int i = 0; i < SortCols.Length && i < this.orderList.HeaderRow.Cells.Count; i++)
                {
                    System.Web.UI.WebControls.TableCell cell = this.orderList.HeaderRow.Cells[i];
                    string key = SortCols[i][0];
                    cell.Controls.Clear();
                    cell.Controls.Add(new System.Web.UI.LiteralControl(
                        "<a id=\"sort" + key + "\" href=\"javascript:void(0)\" onclick=\"return OrdTfSort('" + key + "');\">" +
                        HttpUtility.HtmlEncode(SortCols[i][1]) + "</a>"));
                    if (cur == key)
                    {
                        cell.Attributes["aria-sort"] = this.PSortDescending ? "descending" : "ascending";
                        cell.CssClass = "table-active";
                    }
                }
            }

            this.totalCount.Text = "全 " + rv.TotalCount.ToString(inv) + " 件";
            this.pageInfo.Text = rv.PageNo.ToString(inv) + " / " + rv.TotalPages.ToString(inv) + " ページ";
            // ページ番号の入力欄には今のページ番号を出す（ポストバックで入力された値を上書きする。ページが 1 つ以下でも活性。DEC-CMN-08・13）
            this.pageNo.Text = rv.PageNo.ToString(inv);
            this.pageNo.Attributes["data-current"] = rv.PageNo.ToString(inv);

            bool hasPrev = rv.PageNo > 1;
            bool hasNext = rv.PageNo < rv.TotalPages;
            this.btnPageFirst.Enabled = hasPrev;
            this.btnPagePrev.Enabled = hasPrev;
            this.btnPageNext.Enabled = hasNext;
            this.btnPageLast.Enabled = hasNext;

            // 検証エラーのときも、直前の一覧が 0 件なら残す（DEC-CMN-10・DEC-CMN-11。同時に当たるメッセージをすべて出す）
            if (!rv.ErrorFlag && rv.TotalCount == 0)
            {
                this.AddMessage(false, MsgNone);
            }
        }

        /// <summary>検証エラーの表示：項目単位は該当項目の直下だけ、関連チェックは共通メッセージ領域だけ（DEC-CMN-04・05）</summary>
        private void ShowError(OrdTfReturnValue rv)
        {
            if (rv.ErrorFields != null && rv.ErrorFields.Count > 0)
            {
                if (rv.ErrorFields.Contains("OrderDateFrom")) this.OrderDateFromError.Text = HttpUtility.HtmlEncode(rv.ErrorMessage);
                if (rv.ErrorFields.Contains("OrderDateTo")) this.OrderDateToError.Text = HttpUtility.HtmlEncode(rv.ErrorMessage);
            }
            else
            {
                this.AddMessage(true, rv.ErrorMessage);
            }
        }

        #endregion
    }

    /// <summary>
    /// 受注一覧の一覧状態（最後に実行した検索の条件・現在ページ・並べ替え）。遷移・復帰をまたぐので Session に保持する
    /// （EV-ORD-102 手順 5・EV-ORD-206。Session は StateServer なので直列化できること）
    /// </summary>
    [Serializable]
    public class OrdTfListState
    {
        /// <summary>Session のキー：一覧状態</summary>
        private const string StateKey = "OrdTfListState";

        /// <summary>Session のキー：一覧へ戻ったときのエラー（1 件。1 回だけ出す）</summary>
        public const string ErrorKey = "OrdTfBackError";

        /// <summary>Session のキー：一覧へ戻ったときの情報（1 件。1 回だけ出す）</summary>
        public const string InfoKey = "OrdTfBackInfo";

        /// <summary>顧客 ID</summary>
        public string CustomerID { get; set; }

        /// <summary>担当者 ID</summary>
        public string EmployeeID { get; set; }

        /// <summary>受注日（開始）</summary>
        public string OrderDateFrom { get; set; }

        /// <summary>受注日（終了）</summary>
        public string OrderDateTo { get; set; }

        /// <summary>出荷状況</summary>
        public string ShippedStatus { get; set; }

        /// <summary>並べ替えの列のキー</summary>
        public string SortColumn { get; set; }

        /// <summary>降順か</summary>
        public bool SortDescending { get; set; }

        /// <summary>現在ページ</summary>
        public int PageNo { get; set; }

        /// <summary>一覧状態を保持する</summary>
        /// <param name="state">一覧状態</param>
        public static void Save(OrdTfListState state)
        {
            HttpContext.Current.Session[StateKey] = state;
        }

        /// <summary>保持された一覧状態を読む（無ければ null）</summary>
        /// <returns>一覧状態</returns>
        public static OrdTfListState Load()
        {
            return HttpContext.Current.Session[StateKey] as OrdTfListState;
        }

        /// <summary>一覧へ戻ったときに出すメッセージを持たせる</summary>
        /// <param name="key">ErrorKey か InfoKey</param>
        /// <param name="message">メッセージ</param>
        public static void PutMessage(string key, string message)
        {
            HttpContext.Current.Session[key] = message;
        }

        /// <summary>一覧へ戻ったときに出すメッセージを、複数件持たせる（改行で区切って 1 つの値にする。一覧が行ごとに出す）。既存の値は置き換える</summary>
        /// <param name="key">ErrorKey か InfoKey</param>
        /// <param name="messages">メッセージ（改行を含まない）</param>
        public static void PutMessages(string key, params string[] messages)
        {
            HttpContext.Current.Session[key] = string.Join("\n", messages);
        }

        /// <summary>持たせたメッセージを取り出して消す（1 回だけ出す）</summary>
        /// <param name="key">ErrorKey か InfoKey</param>
        /// <returns>メッセージ（無ければ null）</returns>
        public static string TakeMessage(string key)
        {
            string m = HttpContext.Current.Session[key] as string;
            HttpContext.Current.Session.Remove(key);
            return m;
        }
    }

    /// <summary>受注一覧の 1 行の表示用（GridView へバインドする。値は表示の書式の文字列）</summary>
    public class OrdTfListRow
    {
        /// <summary>受注 ID</summary>
        public string OrderID { get; set; }

        /// <summary>顧客名</summary>
        public string CustomerName { get; set; }

        /// <summary>担当者名</summary>
        public string EmployeeName { get; set; }

        /// <summary>受注日（yyyy/MM/dd）</summary>
        public string OrderDate { get; set; }

        /// <summary>要求納期（yyyy/MM/dd）</summary>
        public string RequiredDate { get; set; }

        /// <summary>出荷日（yyyy/MM/dd）</summary>
        public string ShippedDate { get; set; }

        /// <summary>配送業者</summary>
        public string ShipperName { get; set; }

        /// <summary>合計金額（#,##0.00）</summary>
        public string TotalAmount { get; set; }

        /// <summary>状況</summary>
        public string Status { get; set; }

        /// <summary>操作（10 列目。出荷更新のボタンは ShowList がセルへ入れる）</summary>
        public string Op { get; set; }
    }
}
