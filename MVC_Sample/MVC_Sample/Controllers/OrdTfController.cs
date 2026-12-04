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
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Business;
using MVC_Sample.Models.ViewModels;

using System;
using System.Collections.Generic;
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
                return this.BackWithMessage(rv.ErrorMessage, true);
            }
            return this.View("Detail", new OrdTfDetailViewModel { Data = rv });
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
                return this.BackWithMessage(latest.ErrorMessage, true);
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
            if (!string.IsNullOrEmpty(error)) model.ErrorMessages.Add(error);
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
