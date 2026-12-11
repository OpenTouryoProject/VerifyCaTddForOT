//**********************************************************************************
//* サンプル アプリ・コントローラ
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfController
//* クラス日本語名  ：受注一覧（SC-ORD-01）のコントローラ
//*
//* 作成日時        ：2026/11/13
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/11/13  実装役            新規作成
//*  2026/12/01  実装役            共通メッセージ領域を 1 件 1 行にし、検証エラーと 0 件の知らせを両方出す（OrdTfMessagesCase13）。二重送信の防止に return を付けた
//*  2026/12/01  実装役            一覧の並べ替え（EV-ORD-105）・ページ番号の入力（DEC-CMN-08・13）を足した（OrdTfListCase13）
//*  2026/12/01  実装役            並べ替えの列キーの許可リスト照合を CallSearch に寄せた（どの経路でも B層へ渡す前に通す）
//*  2026/12/04  実装役            受注詳細（EV-ORD-201）・削除（EV-ORD-203）・一覧への復帰（EV-ORD-206）を足し、一覧状態を Session に保持した（OrdTfDetailCase13）
//*  2026/12/04  実装役            受注詳細の登録・編集（EV-ORD-301〜309）と、詳細の「編集」（EV-ORD-202）を足した（OrdTfEditCase13）
//*  2026/12/06  実装役            出荷ステータス更新ダイアログ（EV-ORD-108・205・401〜404。Ship・ShipSave・ShipCancel）を足し、詳細の ERR-NOTFOUND で完了も一覧へ運ぶ（OrdTfShipCase13）
//*  2026/12/07  実装役            編集の保存が ERR-CONFLICT の後に受注が消えていたとき、一覧に ERR-NOTFOUND と ERR-CONFLICT の 2 行を出し（DEC-ORD-93）、運んだ行が次の画面に残らないようにした（OrdTfShipFollowup）
//*  2026/12/07  実装役            詳細へ運んだ ERR-CONFLICT のエラーも、詳細の表示で受注が消えていたときは一覧へ移す。出荷済のエラーは移さない（DEC-ORD-94・95。OrdTfMsgCarry）
//*  2026/12/07  実装役            受注帳票プレビュー（SC-ORD-05）の最小の土台（ビルドが通り画面を開けるだけ。要素・ERR-NOTFOUND の分岐は段 4。OrdTfReportCase13）
//*  2026/12/07  実装役            Report を実装（段 4。EV-ORD-501。受注 ID で B層が読み直す。ERR-NOTFOUND は保持された一覧状態で一覧へ。OrdTfReportCase13）
//*  2026/12/09  実装役            検索条件のクリア（EV-ORD-103。Clear）を足した。一覧状態（hidden・Session）も条件なし・既定の並び・1 ページ目にする（OrdTfComplete）
//*  2026/12/09  実装役            編集の保存が出荷済の ERR-BIZ（DEC-ORD-100）で止まったとき、受注詳細へ戻してエラーを出す（DEC-ORD-101。OrdTfTidy）
//*  2026/12/12  実装役            削除が ERR-CONFLICT で止まり、読み直しの前に受注が消えていたとき、一覧に ERR-NOTFOUND と ERR-CONFLICT の 2 行を出す（DEC-ORD-105。OrdTfDetailCatchup）
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;
using MVC_Sample.Models.ViewModels;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Mvc;

using Touryo.Infrastructure.Business.Presentation;
using Touryo.Infrastructure.Public.Db;

namespace MVC_Sample.Controllers
{
    /// <summary>
    /// 受注一覧（SC-ORD-01）のコントローラ
    /// 一覧状態（最後に実行した検索の条件・現在ページ）は hidden で保持し、一覧の操作のたびに Session にも保持する（詳細・新規登録から戻るときの復元用）。
    /// </summary>
    [Authorize]
    public class OrdTfController : MyBaseMVController
    {
        #region 定数

        /// <summary>0 件の知らせ（EV-ORD-101 手順 7。エラーとしない）</summary>
        private const string MsgNone = "該当するデータがありません。";

        /// <summary>出荷状況の選択肢（固定値。SC-ORD-01-I05）</summary>
        private static readonly string[] StatusValues = { "すべて", "未出荷", "出荷済", "納期遅延" };

        /// <summary>並べ替えできる列のキーの許可リスト（SC-ORD-01-I06 の「並べ替え」が可の 7 列。画面から来る値はこれに限る）</summary>
        private static readonly string[] SortKeys =
            { "OrderID", "CustomerName", "EmployeeName", "OrderDate", "RequiredDate", "ShippedDate", "ShipperName" };

        /// <summary>B層呼び出しの分離レベル（読み取りだけ。B層のテストと同じ値）</summary>
        private const DbEnum.IsolationLevelEnum Iso = DbEnum.IsolationLevelEnum.ReadCommitted;

        #endregion

        #region 画面（Index・Search・Move）

        /// <summary>
        /// 受注一覧のページ読み込み（EV-ORD-101）
        /// GET: /OrdTf
        /// </summary>
        /// <returns>初期表示状態の画面（ViewResult）</returns>
        [HttpGet]
        public ActionResult Index()
        {
            OrdTfViewModel model = new OrdTfViewModel();
            model.ShippedStatus = StatusValues[0];
            this.BuildChoices(model);

            // 検索条件は未指定、ページは 1（保持された一覧状態の復元は範囲外）
            this.Retain(model, model.CustomerID, model.EmployeeID, model.OrderDateFrom, model.OrderDateTo, model.ShippedStatus);
            this.ExecuteSearch(model, 1);
            this.SaveState(model);   // 既定の一覧状態（直接開いたときは保持した状態を使わない。DEC-ORD-20）

            return this.Display(model);
        }

        /// <summary>
        /// 受注の検索（EV-ORD-102）
        /// POST: /OrdTf/Search
        /// </summary>
        /// <param name="model">ビュー モデル</param>
        /// <returns>再描画（ViewResult）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Search(OrdTfViewModel model)
        {
            this.BuildChoices(model);

            // 並べ替えは現在の指定を維持し、ページは 1 に戻す（EV-ORD-102 手順 3）
            OrdTfReturnValue rv = this.CallSearch(
                model.CustomerID, model.EmployeeID, model.OrderDateFrom, model.OrderDateTo, model.ShippedStatus, 1,
                model.PSortColumn, model.PSortDescending);

            if (rv.ErrorFlag)
            {
                // 検証エラー：入力値は入力のまま。一覧・総件数・ページ情報・保持した一覧状態は更新せず、直前のままにする（DEC-ORD-03）
                this.ShowError(model, rv);
                OrdTfReturnValue prev = this.CallSearch(
                    model.PCustomerID, model.PEmployeeID, model.POrderDateFrom, model.POrderDateTo, model.PShippedStatus, model.PPageNo,
                    model.PSortColumn, model.PSortDescending);
                this.ShowList(model, prev);
            }
            else
            {
                // 成功：実行した検索の条件を保持する（EV-ORD-102 手順 5）
                this.Retain(model, model.CustomerID, model.EmployeeID, model.OrderDateFrom, model.OrderDateTo, model.ShippedStatus);
                this.ShowList(model, rv);
                this.RetainPage(model, rv);
                this.SaveState(model);
            }

            return this.Display(model);
        }

        /// <summary>
        /// 一覧のページ切替（EV-ORD-104）
        /// POST: /OrdTf/Move
        /// </summary>
        /// <param name="model">ビュー モデル</param>
        /// <param name="dir">移動方向（first・prev・next・last）</param>
        /// <returns>再描画（ViewResult）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Move(OrdTfViewModel model, string dir)
        {
            this.BuildChoices(model);

            // 移動先のページ番号を求める。1 未満または総ページ数を超える場合は移動しない（手順 1）
            int target;
            switch (dir)
            {
                case "first": target = 1; break;
                case "prev": target = model.PPageNo - 1; break;
                case "next": target = model.PPageNo + 1; break;
                case "last": target = model.PTotalPages; break;
                case "goto": target = this.ParsePageInput(model.GoPage, model.PPageNo, model.PTotalPages); break;
                default: target = model.PPageNo; break;
            }
            if (dir != "goto" && (target < 1 || target > model.PTotalPages)) target = model.PPageNo;

            // 保持された（最後に実行した検索の）条件で検索する（DEC-ORD-04）。入力欄は入力のまま
            OrdTfReturnValue rv = this.CallSearch(
                model.PCustomerID, model.PEmployeeID, model.POrderDateFrom, model.POrderDateTo, model.PShippedStatus, target,
                model.PSortColumn, model.PSortDescending);
            this.ShowList(model, rv);
            this.RetainPage(model, rv);   // 取り直した総ページ数での最終ページを含む（DEC-ORD-06）
            this.SaveState(model);

            return this.Display(model);
        }

        /// <summary>
        /// 一覧の並べ替え（EV-ORD-105）
        /// POST: /OrdTf/Sort
        /// </summary>
        /// <param name="model">ビュー モデル</param>
        /// <param name="sort">選ばれた列のキー（SortKeys の許可リストにあるものだけ）</param>
        /// <returns>再描画（ViewResult）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Sort(OrdTfViewModel model, string sort)
        {
            this.BuildChoices(model);

            // 許可リストの外の値は処理しない（並べ替えを変えない。決まった候補の外を B層へ渡さない）
            if (Array.IndexOf(SortKeys, sort) >= 0)
            {
                if (sort == model.PSortColumn)
                {
                    model.PSortDescending = !model.PSortDescending;   // 同じ列なら方向を反転（手順 1）
                }
                else
                {
                    model.PSortColumn = sort;                          // 異なる列なら当該列の昇順
                    model.PSortDescending = false;
                }
            }

            // ページは 1 に戻し、保持された検索条件と新しい並べ替えで検索し直す（手順 3・4。DEC-ORD-04）。入力欄は入力のまま
            OrdTfReturnValue rv = this.CallSearch(
                model.PCustomerID, model.PEmployeeID, model.POrderDateFrom, model.POrderDateTo, model.PShippedStatus, 1,
                model.PSortColumn, model.PSortDescending);
            this.ShowList(model, rv);   // 0 件なら 0 件の知らせを出し続ける（DEC-ORD-17）
            this.RetainPage(model, rv);
            this.SaveState(model);

            return this.Display(model);
        }

        /// <summary>
        /// 検索条件のクリア（EV-ORD-103。SC-ORD-01-B02）
        /// POST: /OrdTf/Clear
        /// 条件を未指定・出荷状況を「すべて」・並べ替えを既定・ページを 1 に戻し、条件なしで検索し直す（検証は無い）。
        /// 要求ごとにモデルを作り直すので、前の検索のエラーは出ない（DEC-CMN-16）。保持する条件（hidden）と Session の一覧状態も、その状態にする（EV-ORD-102 手順 5）
        /// </summary>
        /// <returns>再描画（ViewResult）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Clear()
        {
            OrdTfViewModel model = new OrdTfViewModel();
            model.ShippedStatus = StatusValues[0];
            this.BuildChoices(model);

            this.Retain(model, model.CustomerID, model.EmployeeID, model.OrderDateFrom, model.OrderDateTo, model.ShippedStatus);
            this.ExecuteSearch(model, 1);
            this.SaveState(model);

            return this.Display(model);
        }

        #endregion

        #region 受注詳細・一覧への復帰（Detail・Delete・Back）

        /// <summary>Session のキー：一覧状態（OrdTfListState）</summary>
        private const string StateKey = "OrdTfListState";

        /// <summary>TempData のキー：一覧へ戻ったときの共通メッセージ領域のエラー（1 件）</summary>
        private const string TempError = "OrdTfBackError";

        /// <summary>TempData のキー：一覧へ戻ったときの共通メッセージ領域の情報（1 件）</summary>
        private const string TempInfo = "OrdTfBackInfo";

        /// <summary>
        /// 受注詳細（照会）のページ読み込み（EV-ORD-201）
        /// GET: /OrdTf/Detail?id=
        /// </summary>
        /// <param name="id">受注 ID</param>
        /// <returns>画面（ViewResult）。受注が無ければ一覧へ戻る（ERR-NOTFOUND）</returns>
        [HttpGet]
        public ActionResult Detail(int id)
        {
            OrdTfReturnValue rv = this.CallDetail(id);
            if (rv.ErrorFlag)
            {
                // 出荷ダイアログの確定・取消の後の再読み込みで受注が消えていたら、完了（情報）も一覧に出す（DEC-ORD-91）。編集の保存の後に消えていたときも、保存の完了を同じく移す（DEC-ORD-92。詳細向けの情報行を絞らず一覧へ移す）。残すと次の詳細に古い完了が出る
                // 詳細へ運んだエラーのうち、ERR-CONFLICT（保存の衝突。DEC-ORD-94 (i)）だけを一覧のエラーに足す。出荷済のエラー（編集できない理由）は、受注が無いので出さない（DEC-ORD-94 (ii)・DEC-ORD-95。運んだ行の既定は「移さない」）
                List<string> errors = new List<string> { rv.ErrorMessage };
                foreach (OrdTfMessageRow r in this.PopRows(TempDetailMessage))
                {
                    if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text;
                    else if (r.Css == OrdTfMessageRow.ClassError && r.Text == OrdTfBusiness.MsgConflict) errors.Add(r.Text);
                }
                TempData.Remove(TempDetailMessage);
                return this.BackWithErrors(errors);
            }
            // 保存の完了・出荷済で戻ってきたときのメッセージ（PRG。EV-ORD-308 手順 6・EV-ORD-301 手順 3-2・EV-ORD-202 手順 1）
            OrdTfDetailViewModel dm = new OrdTfDetailViewModel { Data = rv };
            dm.Messages.AddRange(this.PopRows(TempDetailMessage));
            return this.View("Detail", dm);
        }

        /// <summary>
        /// 受注帳票プレビュー（SC-ORD-05）の表示（EV-ORD-501）。読むだけ（保存・ファイル出力・非同期処理は行わない。一覧状態・TempData も触らない）。
        /// 受け取るのは受注 ID と帳票種別だけで、B層が受注 ID で読み直す
        /// GET: /OrdTf/Report?id=&amp;type=
        /// </summary>
        /// <param name="id">受注 ID</param>
        /// <param name="type">帳票種別（delivery｜invoice。それ以外は納品書として扱う。DEC-ORD-71：定めない）</param>
        /// <returns>画面（ViewResult）。受注が無ければ一覧へ戻る（ERR-NOTFOUND。保持された一覧状態で戻る＝DEC-ORD-70・96）</returns>
        [HttpGet]
        public ActionResult Report(int id, string type)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfReport", "SQL", this.UserInfo);
            pv.OrderID = id;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag)
            {
                return this.BackWithMessage(rv.ErrorMessage, true);
            }
            return this.View("Report", new OrdTfReportViewModel { Data = rv, Type = (type == "invoice") ? "invoice" : "delivery" });
        }

        /// <summary>
        /// 受注の削除（EV-ORD-203。確認ダイアログはビューの window.confirm）
        /// POST: /OrdTf/Delete
        /// </summary>
        /// <param name="id">受注 ID</param>
        /// <param name="rowVersion">画面が保持していた Orders.RowVersion</param>
        /// <returns>一覧（完了・ERR-NOTFOUND）または詳細の再表示（ERR-CONFLICT・ERR-BIZ）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, int rowVersion)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfDelete", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = rowVersion;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                // 手順 6：完了メッセージ（情報）を出し、保持された一覧状態で一覧へ（一覧は再検索する）
                return this.BackWithMessage("受注 ID " + id + " を削除しました。", false);
            }

            // 失敗：最新を読み直す。受注が無ければ ERR-NOTFOUND（一覧へ）、あれば詳細を最新で再表示する（ERR-CONFLICT・ERR-BIZ。DEC-ORD-81）
            OrdTfReturnValue latest = this.CallDetail(id);
            if (latest.ErrorFlag)
            {
                // 止まった理由が ERR-CONFLICT なら、ERR-NOTFOUND に加えて ERR-CONFLICT も一覧へ運ぶ（DEC-ORD-105 (i)）。出荷済の ERR-BIZ は、受注が無いので運ばない（DEC-ORD-105 (ii)）
                List<string> errors = new List<string> { latest.ErrorMessage };
                if (rv.ErrorMessage == OrdTfBusiness.MsgConflict) errors.Add(rv.ErrorMessage);
                return this.BackWithErrors(errors);
            }
            OrdTfDetailViewModel dm = new OrdTfDetailViewModel { Data = latest };
            dm.Messages.Add(OrdTfMessageRow.Error(rv.ErrorMessage));
            return this.View("Detail", dm);
        }

        /// <summary>
        /// 一覧への復帰（EV-ORD-206・EV-ORD-101 手順 3）：保持された一覧状態を復元して再検索する。無ければ既定の一覧
        /// GET: /OrdTf/Back
        /// </summary>
        /// <returns>一覧（ViewResult）</returns>
        [HttpGet]
        public ActionResult Back()
        {
            OrdTfViewModel model = new OrdTfViewModel();
            this.BuildChoices(model);

            OrdTfListState st = this.LoadState();
            if (st == null)
            {
                st = new OrdTfListState { ShippedStatus = StatusValues[0], PageNo = 1 };
            }

            // 入力欄と保持する状態を、保持された一覧状態で復元する（最後に実行した検索の条件。DEC-ORD-19・DEC-ORD-86）
            model.CustomerID = st.CustomerID;
            model.EmployeeID = st.EmployeeID;
            model.OrderDateFrom = st.OrderDateFrom;
            model.OrderDateTo = st.OrderDateTo;
            model.ShippedStatus = st.ShippedStatus;
            this.Retain(model, st.CustomerID, st.EmployeeID, st.OrderDateFrom, st.OrderDateTo, st.ShippedStatus);
            model.PSortColumn = st.SortColumn;
            model.PSortDescending = st.SortDescending;

            // 戻ったときのメッセージ（削除の完了・ERR-NOTFOUND）。0 件の知らせは ShowList が後ろに足す
            string error = TempData[TempError] as string;
            string info = TempData[TempInfo] as string;
            if (!string.IsNullOrEmpty(error))
            {
                foreach (string e in error.Split('\n')) model.ErrorMessages.Add(e);   // 複数のエラーは改行でつなぐ（DEC-ORD-93）
            }
            if (!string.IsNullOrEmpty(info)) model.InfoMessages.Add(info);

            // 再検索する（復元するページが無くなっていたら B層が最終ページにする。DEC-ORD-23）
            this.ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo);
            this.SaveState(model);

            return this.Display(model);
        }

        /// <summary>B層（OrdTfDetail）を呼ぶ</summary>
        private OrdTfReturnValue CallDetail(int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfDetail", "SQL", this.UserInfo);
            pv.OrderID = id;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>メッセージを持たせて、一覧への復帰（/OrdTf/Back）へ移る</summary>
        private ActionResult BackWithMessage(string message, bool isError)
        {
            TempData[isError ? TempError : TempInfo] = message;
            return this.RedirectToAction("Back");
        }

        /// <summary>エラーを複数持たせて、一覧への復帰（/OrdTf/Back）へ移る（DEC-ORD-93。TempData には改行でつないだ文字列で持つ）</summary>
        private ActionResult BackWithErrors(IEnumerable<string> messages)
        {
            TempData[TempError] = string.Join("\n", messages);
            return this.RedirectToAction("Back");
        }

        /// <summary>一覧状態（最後に実行した検索の条件・現在ページ・並べ替え）を Session に保持する</summary>
        private void SaveState(OrdTfViewModel model)
        {
            this.Session[StateKey] = new OrdTfListState
            {
                CustomerID = model.PCustomerID,
                EmployeeID = model.PEmployeeID,
                OrderDateFrom = model.POrderDateFrom,
                OrderDateTo = model.POrderDateTo,
                ShippedStatus = model.PShippedStatus,
                SortColumn = model.PSortColumn,
                SortDescending = model.PSortDescending,
                PageNo = model.PPageNo
            };
        }

        /// <summary>保持された一覧状態を読む（無ければ null）</summary>
        private OrdTfListState LoadState()
        {
            return this.Session[StateKey] as OrdTfListState;
        }

        #endregion

        #region 出荷ステータス更新ダイアログ（EV-ORD-108・205・401〜404。Ship・ShipSave・ShipCancel）

        /// <summary>
        /// 出荷ダイアログの表示（初期化。EV-ORD-401）：ダイアログの中身（部分ビュー）を返す。元画面の上に重ねるのは画面の script（F-5）。
        /// 受注が無ければ ERR-NOTFOUND：一覧へ戻る指示（JSON の redirect）を返す（DEC-ORD-52）
        /// GET: /OrdTf/Ship?id=&amp;from=list|detail
        /// </summary>
        /// <param name="id">受注 ID</param>
        /// <param name="from">呼び出し元（list＝受注一覧、detail＝受注詳細）</param>
        /// <returns>ダイアログの中身（部分ビュー）か、戻り先の指示（JSON）</returns>
        [HttpGet]
        public ActionResult Ship(int id, string from)
        {
            OrdTfReturnValue rv = this.CallShipInit(id);
            if (rv.ErrorFlag)
            {
                return this.ShipNotFound(rv.ErrorMessage);
            }
            return PartialView("Ship", this.BuildShipModel(rv, from));
        }

        /// <summary>
        /// 出荷の確定・情報更新（EV-ORD-402）
        /// POST: /OrdTf/ShipSave
        /// 業務の検証は B層が DB の行で行う。画面が送る「表示時点の別」（displayedShipped）は B層に渡すだけで、業務の検証には使われない（DEC-ORD-60）
        /// </summary>
        /// <returns>成功・ERR-NOTFOUND は戻り先の指示（JSON）。検証・ERR-CONFLICT・ERR-BIZ はダイアログの中身（部分ビュー）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]   // 送料に "<em>" のような入力が来ても受ける（B層が形式の違反にし、出力は Razor がエンコードする）
        public ActionResult ShipSave(int id, int rowVersion, string from, bool displayedShipped,
            string shippedDate, string shipVia, string freight)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfShipSave", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = rowVersion;
            pv.DisplayedShipped = displayedShipped;
            pv.ShippedDateText = ToSlashDate(shippedDate);   // type="date" の yyyy-MM-dd を B層の yyyy/MM/dd に直す（合わない値はそのまま）
            pv.ShipViaText = shipVia;
            pv.FreightText = freight;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                return this.ShipDone(from, id, "受注 ID " + id + " の出荷情報を更新しました。");   // 手順 8・9
            }
            if (rv.ErrorMessage == OrdTfBusiness.MsgNotFound)
            {
                return this.ShipNotFound(rv.ErrorMessage);
            }

            // ダイアログに留まる：最新（選択肢・内訳・出荷済／未出荷の別）で組み直す
            OrdTfReturnValue latest = this.CallShipInit(id);
            if (latest.ErrorFlag)
            {
                return this.ShipNotFound(latest.ErrorMessage);
            }
            OrdTfShipViewModel m = this.BuildShipModel(latest, from);
            if (rv.ErrorMessage == OrdTfBusiness.MsgConflict)
            {
                m.Messages.Add(OrdTfMessageRow.Error(rv.ErrorMessage));   // ERR-CONFLICT：入力は捨てて最新を再表示する（DEC-ORD-53）
                return PartialView("Ship", m);
            }

            // 検証の違反（項目の直下。DEC-CMN-05）・ERR-BIZ（共通メッセージ領域。DEC-ORD-54）：入力値と保持した行バージョンを残す
            m.ShippedDate = shippedDate;
            m.ShipVia = shipVia ?? "";
            m.Freight = freight;
            m.RowVersion = rowVersion;
            if (rv.ErrorFields.Count > 0)
            {
                for (int i = 0; i < rv.ErrorFields.Count; i++)
                {
                    string text = i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : "入力内容を確認してください。";
                    switch (rv.ErrorFields[i])
                    {
                        case "ShippedDate": m.ErrorShippedDate = text; break;
                        case "ShipVia": m.ErrorShipVia = text; break;
                        case "Freight": m.ErrorFreight = text; break;
                    }
                }
            }
            else
            {
                m.Messages.Add(OrdTfMessageRow.Error(rv.ErrorMessage));
            }
            return PartialView("Ship", m);
        }

        /// <summary>
        /// 出荷の取消（EV-ORD-403。確認ダイアログは画面の script の window.confirm）
        /// POST: /OrdTf/ShipCancel
        /// </summary>
        /// <returns>成功・ERR-NOTFOUND は戻り先の指示（JSON）。ERR-CONFLICT・ERR-BIZ はダイアログの中身（部分ビュー）</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ShipCancel(int id, int rowVersion, string from)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfShipCancel", "SQL", this.UserInfo);
            pv.OrderID = id;
            pv.RowVersion = rowVersion;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                return this.ShipDone(from, id, "受注 ID " + id + " の出荷を取り消しました。");   // 手順 8・9
            }
            if (rv.ErrorMessage == OrdTfBusiness.MsgNotFound)
            {
                return this.ShipNotFound(rv.ErrorMessage);
            }

            // ERR-CONFLICT・ERR-BIZ：ダイアログに留まり、DB の最新で再表示する（DEC-ORD-53）
            OrdTfReturnValue latest = this.CallShipInit(id);
            if (latest.ErrorFlag)
            {
                return this.ShipNotFound(latest.ErrorMessage);
            }
            OrdTfShipViewModel m = this.BuildShipModel(latest, from);
            m.Messages.Add(OrdTfMessageRow.Error(rv.ErrorMessage));
            return PartialView("Ship", m);
        }

        /// <summary>B層（OrdTfShipInit）を呼ぶ</summary>
        private OrdTfReturnValue CallShipInit(int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfShipInit", "SQL", this.UserInfo);
            pv.OrderID = id;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>B層の戻り値からダイアログのビュー モデルを組む（入力欄は B層が返した初期値）</summary>
        private OrdTfShipViewModel BuildShipModel(OrdTfReturnValue rv, string from)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            return new OrdTfShipViewModel
            {
                From = from == "detail" ? "detail" : "list",
                OrderID = rv.OrderID,
                RowVersion = rv.RowVersion,
                Shipped = rv.ShipIsShipped,
                CustomerName = rv.CustomerName,
                Status = rv.Status,
                RequiredDate = rv.RequiredDate.HasValue ? rv.RequiredDate.Value.ToString("yyyy/MM/dd", inv) : "",
                ShippedDate = rv.ShipDate.HasValue ? rv.ShipDate.Value.ToString("yyyy-MM-dd", inv) : "",   // 日付の入力欄（type="date"）の値の形
                ShipVia = rv.ShipViaID.HasValue ? rv.ShipViaID.Value.ToString(inv) : "",
                Freight = rv.Freight.HasValue ? rv.Freight.Value.ToString("0.00", inv) : "",
                ShipperOptions = rv.ShipperOptions,
                StockLines = rv.StockLines
            };
        }

        /// <summary>確定・取消の成功：元画面を再読み込みする指示を返す。完了メッセージ（情報）は元画面に出す（DEC-ORD-55）。一覧は保持された一覧状態で再検索（DEC-ORD-51）</summary>
        private ActionResult ShipDone(string from, int id, string message)
        {
            if (from == "detail")
            {
                this.PushRow(TempDetailMessage, OrdTfMessageRow.Info(message));
                return Json(new { redirect = Url.Action("Detail", new { id }) }, JsonRequestBehavior.AllowGet);
            }
            TempData[TempInfo] = message;
            return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>ERR-NOTFOUND：ダイアログを閉じ、保持された一覧状態の一覧へ戻してエラーを出す指示を返す（DEC-ORD-52）</summary>
        private ActionResult ShipNotFound(string message)
        {
            TempData[TempError] = message;
            return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);
        }

        #endregion

        #region 受注詳細（登録・編集。Edit・Save・EditStart・CustomerInfo・ProductInfo・Missing）

        /// <summary>TempData のキー：編集の画面へ戻ったときの共通メッセージ領域の行（ERR-CONFLICT の再表示）</summary>
        private const string TempEditMessage = "OrdTfEditMessage";

        /// <summary>TempData のキー：詳細（照会）へ戻ったときの共通メッセージ領域の行（保存の完了・出荷済・ERR-CONFLICT）</summary>
        private const string TempDetailMessage = "OrdTfDetailMessage";

        /// <summary>出荷済は編集できない（詳細の「編集」。EV-ORD-202 手順 1）</summary>
        private const string MsgShippedFromDetail = "出荷済の受注は編集できません。出荷を取り消してから編集してください。";

        /// <summary>リダイレクトをまたいで出すメッセージの行を足す（TempData は 1 回読むと消える。Session は StateServer なので文字列で持つ）</summary>
        private void PushRow(string key, OrdTfMessageRow row)
        {
            string cur = TempData.Peek(key) as string;
            TempData[key] = (string.IsNullOrEmpty(cur) ? "" : cur + "\n") + row.Css + "\t" + row.Text;
        }

        /// <summary>リダイレクトをまたいだメッセージの行を取り出す（無ければ空）</summary>
        private List<OrdTfMessageRow> PopRows(string key)
        {
            List<OrdTfMessageRow> rows = new List<OrdTfMessageRow>();
            string s = TempData[key] as string;
            if (string.IsNullOrEmpty(s)) return rows;
            foreach (string line in s.Split('\n'))
            {
                int t = line.IndexOf('\t');
                if (t < 0) continue;
                rows.Add(new OrdTfMessageRow { Css = line.Substring(0, t), Text = line.Substring(t + 1) });
            }
            return rows;
        }

        /// <summary>
        /// 受注詳細（登録・編集）のページ読み込み（EV-ORD-301）
        /// GET: /OrdTf/Edit?mode=new または /OrdTf/Edit?mode=edit&amp;id=受注 ID
        /// </summary>
        /// <param name="mode">モード（new = 登録、edit = 編集。それ以外は登録）</param>
        /// <param name="id">受注 ID（編集のみ）</param>
        /// <returns>画面（ViewResult）。受注が無ければ一覧へ、出荷済なら詳細へ戻る</returns>
        [HttpGet]
        public ActionResult Edit(string mode, int? id)
        {
            bool isEdit = mode == "edit";
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfEditInit", "SQL", this.UserInfo);
            pv.Mode = isEdit ? "edit" : "new";
            pv.OrderID = id ?? 0;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            // 保存の ERR-CONFLICT から来たときに持たせた行（DEC-ORD-87。出荷済なら詳細へ、そうでなければ編集の画面へ引き継ぐ）
            List<OrdTfMessageRow> carried = this.PopRows(TempEditMessage);
            // リダイレクトで終わる要求は、読んだ TempData も Keep() で残す（MVC 5）。運んだ行を次の画面に残さないため、読んだら必ず消す
            TempData.Remove(TempEditMessage);

            if (rv.ErrorFlag)
            {
                if (rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
                {
                    // 出荷済は編集させず、詳細（照会）へ戻す（手順 3-2。ERR-BIZ）。ERR-CONFLICT から来たときは、2 行（DEC-ORD-87）
                    foreach (OrdTfMessageRow r in carried) this.PushRow(TempDetailMessage, r);
                    this.PushRow(TempDetailMessage, OrdTfMessageRow.Error(rv.ErrorMessage));
                    return this.RedirectToDetail(id ?? 0);
                }
                // ERR-NOTFOUND（一覧状態は保持された状態。DEC-ORD-28）。保存の ERR-CONFLICT から来たときは、そのエラーも一覧に出す（DEC-ORD-93）
                List<string> errors = new List<string> { rv.ErrorMessage };
                foreach (OrdTfMessageRow r in carried)
                {
                    if (r.Css == OrdTfMessageRow.ClassError) errors.Add(r.Text);
                }
                return this.BackWithErrors(errors);
            }

            OrdTfEditViewModel model = this.BuildEditModel(rv, isEdit);
            model.Messages.AddRange(carried);
            return this.DisplayEdit(model);
        }

        /// <summary>
        /// 受注の保存（EV-ORD-308）。成功・ERR-CONFLICT・ERR-NOTFOUND は PRG（リダイレクト）にし、
        /// 検証エラーだけは入力値を保持して POST の応答で再描画する。
        /// 入力に &lt; を含んでも受け付ける（要求の検証を外す。値は Razor が HTML エンコードして出す）
        /// POST: /OrdTf/Save
        /// </summary>
        /// <returns>詳細への遷移・編集の再表示・一覧への遷移・検証エラーの再描画</returns>
        [HttpPost]
        [ValidateInput(false)]
        [ValidateAntiForgeryToken]
        public ActionResult Save()
        {
            OrdTfEditViewModel model = this.ReadEditForm();

            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfSave", "SQL", this.UserInfo);
            pv.Mode = model.Mode;
            pv.OrderID = model.OrderID;
            pv.RowVersion = model.RowVersion;
            pv.CustomerID = model.CustomerID;
            pv.EmployeeIDText = model.EmployeeID;
            pv.OrderDateText = ToSlashDate(model.OrderDate);   // type="date" の yyyy-MM-dd を B層の yyyy/MM/dd に直す（合わない値はそのまま）
            pv.RequiredDateText = ToSlashDate(model.RequiredDate);
            pv.ShipViaText = model.ShipVia;
            pv.FreightText = model.Freight;
            pv.ShipName = model.ShipName;
            pv.ShipAddress = model.ShipAddress;
            pv.ShipCity = model.ShipCity;
            pv.ShipRegion = model.ShipRegion;
            pv.ShipPostalCode = model.ShipPostalCode;
            pv.ShipCountry = model.ShipCountry;
            foreach (OrdTfEditRow r in model.Lines)
            {
                OrdTfSaveLine l = new OrdTfSaveLine();
                l.ProductIDText = r.ProductID;
                l.UnitPriceText = r.UnitPrice;
                l.DiscountText = r.Discount;
                l.QuantityText = r.Quantity;
                int op; decimal ou, od; int oq;
                l.OriginalProductID = int.TryParse(r.OrigProductID, out op) ? (int?)op : null;
                l.OriginalUnitPrice = decimal.TryParse(r.OrigUnitPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out ou) ? (decimal?)ou : null;
                l.OriginalDiscount = decimal.TryParse(r.OrigDiscount, NumberStyles.Number, CultureInfo.InvariantCulture, out od) ? (decimal?)od : null;
                l.OriginalQuantity = int.TryParse(r.OrigQuantity, out oq) ? (int?)oq : null;
                pv.SaveLines.Add(l);
            }
            foreach (string d in model.Deleted)
            {
                int p;
                if (int.TryParse(d, out p)) pv.DeletedProductIDs.Add(p);
            }
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            if (!rv.ErrorFlag)
            {
                // 手順 6：完了メッセージ（情報。DEC-ORD-35）を出し、受注 ID を引き渡して詳細（照会）へ遷移する（PRG）
                this.PushRow(TempDetailMessage, OrdTfMessageRow.Info("受注 ID " + rv.OrderID + " を保存しました。"));
                return this.RedirectToDetail(rv.OrderID);
            }

            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdConflict)
            {
                // ERR-CONFLICT：更新を取り消し、入力を捨てて DB の最新を再表示する（DEC-ORD-34）。編集の画面を読み直す（PRG）。
                // 読み直した受注が出荷済なら、Edit が詳細へ戻し、このエラーも一緒に出す（DEC-ORD-87）
                this.PushRow(TempEditMessage, OrdTfMessageRow.Error(rv.ErrorMessage));
                return this.RedirectToEdit(model.OrderID);
            }
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdNotFound)
            {
                return this.BackWithMessage(rv.ErrorMessage, true);   // ERR-NOTFOUND：保持された一覧状態の一覧へ（DEC-ORD-28）
            }
            if (rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped)
            {
                // ERR-BIZ（DB の受注が出荷済。DEC-ORD-100）：入力を捨て、受注詳細（照会）へ戻してエラーを 1 行出す（DEC-ORD-101）。詳細が DB の今の受注を出す
                this.PushRow(TempDetailMessage, OrdTfMessageRow.Error(rv.ErrorMessage));
                return this.RedirectToDetail(model.OrderID);
            }

            // ERR-VALIDATION：更新せず、入力値を保持して画面に留まる。項目単位は項目の直下、関連チェック・個別は共通メッセージ領域（DEC-CMN-04・05）
            OrdTfParameterValue ipv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfEditInit", "SQL", this.UserInfo);
            ipv.Mode = "new";   // 選択肢だけを取る
            OrdTfReturnValue init = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(ipv, Iso);
            model.Customers = init.CustomerOptions;
            model.Employees = init.EmployeeOptions;
            model.Shippers = init.ShipperOptions;
            model.Products = init.ProductOptions;
            for (int i = 0; i < rv.ErrorFields.Count; i++)
            {
                model.Errors[rv.ErrorFields[i]] = i < rv.ErrorFieldMessages.Count ? rv.ErrorFieldMessages[i] : "入力内容を確認してください。";
            }
            // 業務のエラーは 1 件 1 行（まとめない。規約）
            foreach (string em in rv.ErrorMessages)
            {
                model.Messages.Add(OrdTfMessageRow.Error(em));
            }
            this.FillCustomerInfo(model);
            return this.DisplayEdit(model);
        }

        /// <summary>
        /// 詳細（照会）の「編集」（EV-ORD-202）：出荷日を読み直して判定し、編集の画面へ遷移する。出荷済なら遷移せず詳細へ戻してエラーを出す
        /// GET: /OrdTf/EditStart?id=受注 ID
        /// </summary>
        /// <param name="id">受注 ID</param>
        /// <returns>編集の画面または詳細・一覧への遷移</returns>
        [HttpGet]
        public ActionResult EditStart(int id)
        {
            OrdTfReturnValue rv = this.CallDetail(id);
            if (rv.ErrorFlag)
            {
                return this.BackWithMessage(rv.ErrorMessage, true);   // ERR-NOTFOUND（PRE-EXIST）
            }
            if (!rv.CanEdit)
            {
                this.PushRow(TempDetailMessage, OrdTfMessageRow.Error(MsgShippedFromDetail));   // 手順 1（ORD-T4。ERR-BIZ）
                return this.RedirectToDetail(id);
            }
            return this.RedirectToEdit(id);   // 手順 2
        }

        /// <summary>
        /// 顧客選択の変更（EV-ORD-302 手順 2〜4）：顧客情報と出荷先の既定値を JSON で返す。無ければ ok = false
        /// GET: /OrdTf/CustomerInfo?id=顧客 ID
        /// </summary>
        /// <param name="id">顧客 ID</param>
        /// <returns>JSON</returns>
        [HttpGet]
        public ActionResult CustomerInfo(string id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfCustomer", "SQL", this.UserInfo);
            pv.CustomerID = id;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag) return Json(new { ok = false }, JsonRequestBehavior.AllowGet);
            return Json(new
            {
                ok = true,
                phone = rv.CustomerPhone,
                address = rv.CustomerAddress,
                shipName = rv.ShipName,
                shipAddress = rv.ShipAddress,
                shipCity = rv.ShipCity,
                shipRegion = rv.ShipRegion,
                shipPostalCode = rv.ShipPostalCode,
                shipCountry = rv.ShipCountry
            }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 明細の商品選択の変更（EV-ORD-306 手順 3・4）：単価・在庫を JSON で返す。無ければ ok = false
        /// GET: /OrdTf/ProductInfo?id=商品 ID
        /// </summary>
        /// <param name="id">商品 ID</param>
        /// <returns>JSON</returns>
        [HttpGet]
        public ActionResult ProductInfo(int id)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfProduct", "SQL", this.UserInfo);
            pv.ProductID = id;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag) return Json(new { ok = false }, JsonRequestBehavior.AllowGet);
            return Json(new
            {
                ok = true,
                unitPrice = rv.UnitPrice.HasValue ? rv.UnitPrice.Value.ToString("0.00", CultureInfo.InvariantCulture) : "",
                stock = rv.UnitsInStock.HasValue ? rv.UnitsInStock.Value.ToString(CultureInfo.InvariantCulture) : ""
            }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 入力画面の中のイベント（顧客選択・商品選択）で ERR-NOTFOUND になったとき（DEC-ORD-40）：保持された一覧状態の一覧へ戻る
        /// GET: /OrdTf/Missing
        /// </summary>
        /// <returns>一覧への遷移</returns>
        [HttpGet]
        public ActionResult Missing()
        {
            return this.BackWithMessage(OrdTfBusiness.MsgNotFound, true);
        }

        /// <summary>日付の入力欄（type="date"）の値 yyyy-MM-dd を、B層が受け付ける yyyy/MM/dd に直す。合わない値（5 桁以上の年など）はそのまま B層に渡す（B層が形式の違反にする）</summary>
        private static string ToSlashDate(string text)
        {
            if (text != null && System.Text.RegularExpressions.Regex.IsMatch(text, @"^[0-9]{4}-[0-9]{2}-[0-9]{2}\z"))
            {
                return text.Replace("-", "/");
            }
            return text;
        }

        /// <summary>B層（OrdTfEditInit）の戻り値から、画面のビュー モデルを作る</summary>
        private OrdTfEditViewModel BuildEditModel(OrdTfReturnValue rv, bool isEdit)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            OrdTfEditViewModel m = new OrdTfEditViewModel();
            m.Mode = isEdit ? "edit" : "new";
            m.Customers = rv.CustomerOptions;
            m.Employees = rv.EmployeeOptions;
            m.Shippers = rv.ShipperOptions;
            m.Products = rv.ProductOptions;

            if (!isEdit)
            {
                // 登録モード（手順 2）：受注日は当日、送料は 0、明細は空行 1 行（割引率 0・数量 1。DEC-ORD-39）。その他は未入力
                m.OrderDate = DateTime.Today.ToString("yyyy-MM-dd", inv);   // 日付の入力欄（type="date"）の値の形
                m.Freight = "0";
                m.CustomerID = m.EmployeeID = m.RequiredDate = m.ShipVia = "";
                m.ShipName = m.ShipAddress = m.ShipCity = m.ShipRegion = m.ShipPostalCode = m.ShipCountry = "";
                m.CustomerPhone = m.CustomerAddress = "";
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
            m.ShipName = rv.ShipName;
            m.ShipAddress = rv.ShipAddress;
            m.ShipCity = rv.ShipCity;
            m.ShipRegion = rv.ShipRegion;
            m.ShipPostalCode = rv.ShipPostalCode;
            m.ShipCountry = rv.ShipCountry;
            m.CustomerPhone = rv.CustomerPhone;
            m.CustomerAddress = rv.CustomerAddress;
            foreach (OrdTfEditLine l in rv.EditLines)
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
                r.Missing = l.MissingProduct;   // 商品マスタに無い商品の明細（DEC-ORD-76。選択肢にその行だけ足し、警告の対象にする）
                m.Lines.Add(r);
            }
            if (m.Lines.Count == 0) m.Lines.Add(new OrdTfEditRow());   // 明細が無い受注（DEC-ORD-90）：空行 1 行
            return m;
        }

        /// <summary>POST されたフォームからビュー モデルを組み立てる（明細は同じ名前の入力が行の順に並ぶ）。要求の検証を通らない値（&lt; など）も読む</summary>
        private OrdTfEditViewModel ReadEditForm()
        {
            System.Collections.Specialized.NameValueCollection f = Request.Unvalidated.Form;
            Func<string, string> g = k => f[k] ?? "";
            OrdTfEditViewModel m = new OrdTfEditViewModel();
            m.Mode = g("Mode") == "edit" ? "edit" : "new";
            int oid, rver;
            m.OrderID = int.TryParse(g("OrderID"), out oid) ? oid : 0;
            m.RowVersion = int.TryParse(g("RowVersion"), out rver) ? rver : 0;
            m.CustomerID = g("CustomerID");
            m.EmployeeID = g("EmployeeID");
            m.OrderDate = g("OrderDate");
            m.RequiredDate = g("RequiredDate");
            m.ShipVia = g("ShipVia");
            m.Freight = g("Freight");
            m.ShipName = g("ShipName");
            m.ShipAddress = g("ShipAddress");
            m.ShipCity = g("ShipCity");
            m.ShipRegion = g("ShipRegion");
            m.ShipPostalCode = g("ShipPostalCode");
            m.ShipCountry = g("ShipCountry");
            m.InitialSnapshot = g("InitialSnapshot");

            string[] products = f.GetValues("line_product") ?? new string[0];
            Func<string, int, string> at = (k, i) => { string[] a = f.GetValues(k) ?? new string[0]; return i < a.Length ? a[i] : ""; };
            for (int i = 0; i < products.Length; i++)
            {
                OrdTfEditRow r = new OrdTfEditRow();
                r.ProductID = products[i];
                r.SelName = at("line_selName", i);
                r.UnitPrice = at("line_price", i);
                r.Discount = at("line_discount", i);
                r.Quantity = at("line_qty", i);
                r.Stock = at("line_stock", i);
                r.OrigProductID = at("line_origProduct", i);
                r.OrigUnitPrice = at("line_origPrice", i);
                r.OrigDiscount = at("line_origDiscount", i);
                r.OrigQuantity = at("line_origQty", i);
                r.OrigName = at("line_origName", i);
                r.Missing = at("line_missing", i) == "1";
                m.Lines.Add(r);
            }
            string[] deleted = f.GetValues("deleted");
            m.Deleted = deleted == null ? new List<string>() : new List<string>(deleted);
            return m;
        }

        /// <summary>
        /// 検証エラーの再描画で、選ばれている顧客の電話・住所（表示のみで POST されない）を B層（OrdTfCustomer）で読み直す。
        /// 登録モードでは、その顧客の既定の出荷先を画面の「自動で入れた値」の初期値として渡す（描き直しの後も、自動で入った出荷先を変えていなければ上書きの確認が出ない。DEC-ORD-32）
        /// </summary>
        private void FillCustomerInfo(OrdTfEditViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.CustomerID)) return;
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfCustomer", "SQL", this.UserInfo);
            pv.CustomerID = model.CustomerID;
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
            if (rv.ErrorFlag) return;
            model.CustomerPhone = rv.CustomerPhone;
            model.CustomerAddress = rv.CustomerAddress;
            if (model.Mode != "edit")
            {
                model.AutoShip["ShipName"] = rv.ShipName;
                model.AutoShip["ShipAddress"] = rv.ShipAddress;
                model.AutoShip["ShipCity"] = rv.ShipCity;
                model.AutoShip["ShipRegion"] = rv.ShipRegion;
                model.AutoShip["ShipPostalCode"] = rv.ShipPostalCode;
                model.AutoShip["ShipCountry"] = rv.ShipCountry;
            }
        }

        /// <summary>詳細（照会）へ移る（URL の約束：/OrdTf/Detail?id=受注 ID）</summary>
        private ActionResult RedirectToDetail(int id)
        {
            return this.Redirect("~/OrdTf/Detail?id=" + id);
        }

        /// <summary>編集の画面へ移る（URL の約束：/OrdTf/Edit?mode=edit&amp;id=受注 ID）</summary>
        private ActionResult RedirectToEdit(int id)
        {
            return this.Redirect("~/OrdTf/Edit?mode=edit&id=" + id);
        }

        /// <summary>再描画。POST の入力値が ModelState に残らないよう、ModelState を消す</summary>
        private ActionResult DisplayEdit(OrdTfEditViewModel model)
        {
            ModelState.Clear();
            return View("Edit", model);
        }

        #endregion

        #region 部品

        /// <summary>選択肢を構築する（顧客・担当者は B層、出荷状況は固定値）</summary>
        private void BuildChoices(OrdTfViewModel model)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfInit", "SQL", this.UserInfo);
            OrdTfReturnValue rv = (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);

            model.CustomerItems = ToItems(rv.CustomerOptions);
            model.EmployeeItems = ToItems(rv.EmployeeOptions);

            model.StatusItems = new List<SelectListItem>();
            foreach (string s in StatusValues)
            {
                model.StatusItems.Add(new SelectListItem { Value = s, Text = s });
            }
        }

        /// <summary>B層の選択肢を SelectListItem へ</summary>
        private static List<SelectListItem> ToItems(List<OrdTfOption> options)
        {
            List<SelectListItem> items = new List<SelectListItem>();
            foreach (OrdTfOption o in options)
            {
                items.Add(new SelectListItem { Value = o.Value, Text = o.Text });
            }
            return items;
        }

        /// <summary>B層（OrdTfSearch）を呼ぶ</summary>
        private OrdTfReturnValue CallSearch(string customerId, string employeeId,
            string from, string to, string status, int pageNo, string sortColumn, bool sortDescending)
        {
            OrdTfParameterValue pv = new OrdTfParameterValue(this.ControllerName, "-", "OrdTfSearch", "SQL", this.UserInfo);
            pv.CustomerID = customerId;
            int e;
            pv.EmployeeID = int.TryParse(employeeId, out e) ? (int?)e : null;
            pv.OrderDateFrom = from;
            pv.OrderDateTo = to;
            pv.ShippedStatus = status;
            pv.PageNo = pageNo;
            // 並べ替えの列キーは、どの経路（検索・ページ移動・並べ替え・検証エラーの直前の検索・初期表示）でも、B層へ渡す前にここで許可リストに照合する。
            // 画面の hidden から来た値が許可リストの外なら、並べ替えなし（既定の並び）にする（決まった候補の外を B層へ渡さない）
            bool known = !string.IsNullOrEmpty(sortColumn) && Array.IndexOf(SortKeys, sortColumn) >= 0;
            pv.SortColumn = known ? sortColumn : null;
            pv.SortDescending = known && sortDescending;
            return (OrdTfReturnValue)new OrdTfBusiness().DoBusinessLogic(pv, Iso);
        }

        /// <summary>保持された条件で検索して表示する（初期表示用）</summary>
        private void ExecuteSearch(OrdTfViewModel model, int pageNo)
        {
            OrdTfReturnValue rv = this.CallSearch(
                model.PCustomerID, model.PEmployeeID, model.POrderDateFrom, model.POrderDateTo, model.PShippedStatus, pageNo,
                model.PSortColumn, model.PSortDescending);
            this.ShowList(model, rv);
            this.RetainPage(model, rv);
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
            int n = digits.Length == 0 ? 0 : int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
            return Math.Min(Math.Max(1, n), Math.Max(1, totalPages));
        }

        /// <summary>検索条件を一覧状態として保持する</summary>
        private void Retain(OrdTfViewModel model, string customerId, string employeeId, string from, string to, string status)
        {
            model.PCustomerID = customerId;
            model.PEmployeeID = employeeId;
            model.POrderDateFrom = from;
            model.POrderDateTo = to;
            model.PShippedStatus = status;
        }

        /// <summary>現在ページ・総ページ数を一覧状態として保持する</summary>
        private void RetainPage(OrdTfViewModel model, OrdTfReturnValue rv)
        {
            model.PPageNo = rv.PageNo;
            model.PTotalPages = rv.TotalPages;
        }

        /// <summary>一覧・総件数・ページ情報を表示する。0 件なら知らせ（情報）を足す</summary>
        private void ShowList(OrdTfViewModel model, OrdTfReturnValue rv)
        {
            model.Rows = rv.Rows;
            model.TotalCount = rv.TotalCount;
            model.PageNo = rv.PageNo;
            model.TotalPages = rv.TotalPages;

            // 検証エラーのときも、直前の一覧が 0 件なら残す（DEC-CMN-10・DEC-CMN-11。同時に当たるメッセージをすべて出す）
            if (!rv.ErrorFlag && rv.TotalCount == 0 && !model.InfoMessages.Contains(MsgNone))
            {
                model.InfoMessages.Add(MsgNone);
            }
        }

        /// <summary>検証エラーの表示：項目単位は該当項目の直下だけ、関連チェックは共通メッセージ領域だけ（DEC-CMN-04・05）</summary>
        private void ShowError(OrdTfViewModel model, OrdTfReturnValue rv)
        {
            if (rv.ErrorFields != null && rv.ErrorFields.Count > 0)
            {
                if (rv.ErrorFields.Contains("OrderDateFrom")) model.ErrorFrom = rv.ErrorMessage;
                if (rv.ErrorFields.Contains("OrderDateTo")) model.ErrorTo = rv.ErrorMessage;
            }
            else
            {
                if (!model.ErrorMessages.Contains(rv.ErrorMessage)) model.ErrorMessages.Add(rv.ErrorMessage);
            }
        }

        /// <summary>再描画。POST の入力値が ModelState に残って hidden・入力欄を上書きしないよう、ModelState を消す</summary>
        private ActionResult Display(OrdTfViewModel model)
        {
            ModelState.Clear();
            return View("Index", model);
        }

        #endregion
    }
}
