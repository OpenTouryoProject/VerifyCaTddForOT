//**********************************************************************************
//* フレームワーク・テストクラス（Ｂ層）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfBusiness
//* クラス日本語名  ：受注一覧（OrdTf）のＢ層
//*
//* 作成日時        ：2026/11/13
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/11/13  実装役            新規作成（テスト先行の Red 用。戻り値を設定するだけの空の UOC）
//*  2026/11/13  実装役            実装（Green）：EV-ORD-101 の選択肢、EV-ORD-102・EV-ORD-104 の検索・ページ
//*  2026/11/15  実装役            EV-ORD-105 の並べ替え（SortColumn・SortDescending を SQL 定義の ORDER BY へ）
//*  2026/11/24  実装役            EV-ORD-201・203（OrdTfDetail・OrdTfDelete）の空の UOC（テスト先行の Red 用）
//*  2026/11/24  実装役            実装（Green）：EV-ORD-201 の詳細の読み込み、EV-ORD-203 の削除（明細 → 受注。業務例外でロールバック）
//*  2026/11/24  実装役            EV-ORD-301〜308（OrdTfEditInit・OrdTfCustomer・OrdTfProduct・OrdTfSave）の空の UOC（テスト先行の Red 用）
//*  2026/11/24  実装役            実装（Green）：EV-ORD-301〜308（選択肢・編集の読み込み・顧客・商品・保存。保存は 1 トランザクション）
//*  2026/11/25  実装役            EV-ORD-401〜403（OrdTfShipInit・OrdTfShipSave・OrdTfShipCancel）の空の UOC（テスト先行の Red 用）
//*  2026/11/25  実装役            実装（Green）：EV-ORD-401〜403（出荷ダイアログの表示・確定・取消。DB の ShippedDate を正とする＝DEC-ORD-60。在庫は加減算＋行バージョン＝DEC-ORD-59）
//*  2026/11/25  実装役            読み込み時から存在する行は DB で決める（OriginalProductID を信じない。DEC-ORD-49）。削除の印と残す行の食い違い（ORD-T5）
//*  2026/11/26  実装役            EV-ORD-501（OrdTfReport）の空の UOC（テスト先行の Red 用）
//*  2026/11/26  実装役            実装（Green）：EV-ORD-501 の帳票の読み込み。明細の読み込みを FillLines に切り出して受注詳細と共用（振る舞いは変えない）
//*  2026/11/26  実装役            受注管理の直し（OrdTfRevise）：商品マスタに無い明細（DEC-ORD-24・66・73〜77）、出荷済の受注は削除できない（DEC-ORD-78）、状況は日付の単位（DEC-ORD-27）
//*  2026/12/09  実装役            出荷済の受注の編集の保存を ERR-BIZ で止める（DEC-ORD-100。更新で版が一致した後に、ShippedDate を更新ロック付きで読む。OrdTfComplete）
//**********************************************************************************

using WSIFType_sample;
using WSServer_sample.Dao;

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

using Touryo.Infrastructure.Business.Business;
using Touryo.Infrastructure.Business.Dao;
using Touryo.Infrastructure.Framework.Exceptions;

namespace WSServer_sample.Business
{
    /// <summary>受注一覧（OrdTf）のＢ層</summary>
    public class OrdTfBusiness : MyFcBaseLogic
    {
        #region 定数

        /// <summary>1 ページの件数（共通仕様 4 節）</summary>
        private const int PageSize = 20;

        /// <summary>受注日の形式（共通仕様 4 節）</summary>
        private const string DateFormat = "yyyy/MM/dd";

        /// <summary>メッセージ ID（DEC-CMN-01：文言で定め、ID は実装で決める）</summary>
        private const string MsgIdFormat = "ORDTF001";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        private const string MsgIdRelation = "ORDTF002";

        /// <summary>日付の形式違反（DEC-ORD-09。開始・終了で同じ文言）</summary>
        private const string MsgFormat = "受注日は yyyy/MM/dd の形式で指定してください。";

        /// <summary>日付の前後関係の違反（EV-ORD-102 検証内容）</summary>
        private const string MsgRelation = "受注日の開始は終了以前を指定してください。";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdNotFound = "ORDTF003";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdConflict = "ORDTF004";

        /// <summary>ERR-NOTFOUND（共通仕様 7 節）</summary>
        public const string MsgNotFound = "対象のデータは存在しません。";

        /// <summary>ERR-CONFLICT（共通仕様 7 節）</summary>
        public const string MsgConflict = "他の利用者によって更新されています。最新の内容を読み込み直してください。";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdShipped = "ORDTF005";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdValidation = "ORDTF006";

        /// <summary>出荷済は編集できない（EV-ORD-301 手順 3-2。ORD-T4）</summary>
        public const string MsgShipped = "出荷済の受注は編集できません。";

        /// <summary>受注日の形式違反（DEC-ORD-29。文言は DEC-ORD-30 により定めない）</summary>
        private const string MsgOrderDateFormat = "受注日は yyyy/MM/dd の形式で指定してください。";

        /// <summary>要求納期の形式違反（DEC-ORD-29）</summary>
        private const string MsgRequiredDateFormat = "要求納期は yyyy/MM/dd の形式で指定してください。";

        /// <summary>受注日 > 要求納期（ORD-T3。文言は DEC-ORD-31 により定めない）</summary>
        private const string MsgDateRelation = "要求納期は受注日以降の日付を指定してください。";

        /// <summary>商品の重複（VAL-DUP・OD-T1）</summary>
        private const string MsgDuplicated = "同一商品の明細が重複しています。";

        /// <summary>明細が 0 行（ORD-T5）</summary>
        private const string MsgNoLine = "明細を 1 行以上入力してください。";

        /// <summary>新規の廃番商品（OD-T3）</summary>
        private const string MsgDiscontinued = "廃番商品は指定できません。";

        /// <summary>金額（money）の上限。登録・編集の送料・単価は DEC-ORD-38（定めない）で、DB の範囲を超えないための実装の上限。出荷の確定の送料は DEC-ORD-103 がこの値（922337203685477 を超えたら違反）を決めている</summary>
        private const decimal MaxMoney = 922337203685477m;

        /// <summary>数量（smallint）の上限（DEC-ORD-38：定めない。DB の範囲を超えないための実装の上限）</summary>
        private const int MaxQuantity = 32767;

        /// <summary>廃番商品の商品名への付記（EV-ORD-201 手順 6）</summary>
        private const string DiscontinuedMark = "（廃番）";

        /// <summary>顧客住所の連結の区切り（DEC-ORD-18：区切りは定めない。実装は半角空白）</summary>
        private const string AddressSeparator = " ";

        /// <summary>項目名（ErrorFields）：受注日（開始）</summary>
        private const string FieldFrom = "OrderDateFrom";

        /// <summary>項目名（ErrorFields）：受注日（終了）</summary>
        private const string FieldTo = "OrderDateTo";

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdShort = "ORDTF007";

        /// <summary>メッセージ ID：出荷済の受注は削除できない（ERR-BIZ。DEC-ORD-78）</summary>
        public const string MsgIdDeleteShipped = "ORDTF009";

        /// <summary>出荷済の受注は削除できない（DEC-ORD-78）</summary>
        public const string MsgDeleteShipped = "出荷済の受注は削除できません。";

        /// <summary>商品マスタに無い商品の明細の商品名（詳細・編集・出荷の内訳。n は ProductID。DEC-ORD-73）</summary>
        private static string MissingProductName(int productId) { return "（商品マスタに無い：ID " + productId + "）"; }

        /// <summary>メッセージ ID（DEC-CMN-01）</summary>
        public const string MsgIdNotShipped = "ORDTF008";

        /// <summary>在庫不足（EV-ORD-402 手順 4-2。後ろに商品名を続ける）</summary>
        public const string MsgShort = "在庫が不足しています：";

        /// <summary>在庫不足で複数の商品名を列挙するときの区切り（DEC-ORD-61：区切りは定めない）</summary>
        private const string MsgShortSeparator = "、";

        /// <summary>出荷されていない受注の取消（EV-ORD-403 手順 4）</summary>
        public const string MsgNotShipped = "この受注は出荷されていません。";

        /// <summary>出荷日が受注日より前（EV-ORD-402 検証内容。ORD-T3）</summary>
        private const string MsgShippedBeforeOrder = "出荷日は受注日以降を指定してください。";

        /// <summary>項目名（ErrorFields）：出荷日・配送業者・送料（出荷ダイアログ）</summary>
        private const string FieldShippedDate = "ShippedDate";
        private const string FieldShipVia = "ShipVia";
        private const string FieldFreight = "Freight";

        #endregion

        #region UOCメソッド

        /// <summary>選択肢の構築（EV-ORD-101 手順 1）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfInit(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 顧客：会社名の昇順。先頭に空白の選択肢（＝すべて）
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfCustomers.sql";
            DataTable dtCustomer = new DataTable();
            dao.ExecSelectFill_DT(dtCustomer);

            rv.CustomerOptions.Add(new OrdTfOption { Value = "", Text = "" });
            foreach (DataRow dr in dtCustomer.Rows)
            {
                rv.CustomerOptions.Add(new OrdTfOption
                {
                    Value = Convert.ToString(dr["CustomerID"]),
                    Text = Convert.ToString(dr["CompanyName"])
                });
            }

            // 担当者：姓・名の昇順。先頭に空白の選択肢（＝すべて）
            dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfEmployees.sql";
            DataTable dtEmployee = new DataTable();
            dao.ExecSelectFill_DT(dtEmployee);

            rv.EmployeeOptions.Add(new OrdTfOption { Value = "", Text = "" });
            foreach (DataRow dr in dtEmployee.Rows)
            {
                rv.EmployeeOptions.Add(new OrdTfOption
                {
                    Value = Convert.ToString(dr["EmployeeID"]),
                    Text = Convert.ToString(dr["LastName"]) + " " + Convert.ToString(dr["FirstName"])
                });
            }

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>受注の検索・ページ切替（EV-ORD-102・EV-ORD-104）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfSearch(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 1. 入力値の検証（VAL-DATE）。違反があれば中断する。
            DateTime? from;
            DateTime? to;
            this.Validate(pv, rv, out from, out to);

            // 2. 抽出条件（未指定の条件は設定しない＝動的 SQL で消える）
            string status = MapStatus(pv.ShippedStatus);
            DateTime today = DateTime.Today;   // 当日はアプリの日付（DB の時計は使わない）

            // 総件数
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfCount.xml";
            SetConditions(dao, pv, from, to, status, today);
            int total = Convert.ToInt32(dao.ExecSelectScalar());

            // 総ページ数（最小 1＝DEC-ORD-02）と、移動先のページ（総ページ数を超えるなら最終ページ＝DEC-ORD-06）
            int totalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
            int pageNo = Math.Min(Math.Max(1, pv.PageNo), totalPages);

            rv.TotalCount = total;
            rv.TotalPages = totalPages;
            rv.PageNo = pageNo;

            // 当該ページの行
            dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfSearch.xml";
            SetConditions(dao, pv, from, to, status, today);
            dao.SetParameter("Offset", (pageNo - 1) * PageSize);
            // 並べ替え（EV-ORD-105）。列が空なら SQL 定義の既定の並び（受注日の降順、同日は受注 ID の降順）。
            // 値は SQL 定義の許可リスト（SELECT/CASE）で照合され、列名は連結されない。許可リスト外は既定の並びになる（DEFAULT）。
            // 最後の並べ替えキーは受注 ID（同じ値が続いてもページが重ならず抜けないため。DEC-ORD-12）。日付は日付の単位（DEC-ORD-14）。
            // SELECT タグはパラメタが未設定だと何も出力しない（DEFAULT も出ない）ので、列が空のときも必ず設定する（どの CASE にも一致しない値）。
            dao.SetParameter("SortKey", string.IsNullOrEmpty(pv.SortColumn)
                ? "Default"
                : pv.SortColumn + (pv.SortDescending ? "_DESC" : "_ASC"));
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);

            foreach (DataRow dr in dt.Rows)
            {
                OrdTfRow row = new OrdTfRow();
                row.OrderID = Convert.ToInt32(dr["OrderID"]);
                row.CustomerName = ToText(dr["CustomerName"]);
                row.EmployeeName = (dr["LastName"] == DBNull.Value && dr["FirstName"] == DBNull.Value)
                    ? "" : ToText(dr["LastName"]) + " " + ToText(dr["FirstName"]);
                row.ShipperName = ToText(dr["ShipperName"]);
                row.OrderDate = ToDate(dr["OrderDate"]);
                row.RequiredDate = ToDate(dr["RequiredDate"]);
                row.ShippedDate = ToDate(dr["ShippedDate"]);
                row.TotalAmount = Convert.ToDecimal(dr["TotalAmount"]);
                row.Status = JudgeStatus(row.RequiredDate, row.ShippedDate, today);
                rv.Rows.Add(row);
            }

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>受注詳細（照会）の読み込み（EV-ORD-201）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfDetail(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 1. 受注 1 件（顧客・担当者・配送業者は外部結合）。0 件は ERR-NOTFOUND（手順 1・2）
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfDetailHeader.sql";
            dao.SetParameter("OrderID", pv.OrderID);
            DataTable dtHeader = new DataTable();
            dao.ExecSelectFill_DT(dtHeader);
            if (dtHeader.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow h = dtHeader.Rows[0];

            rv.OrderID = Convert.ToInt32(h["OrderID"]);
            rv.CustomerName = ToText(h["CustomerName"]);
            rv.CustomerPhone = ToText(h["CustomerPhone"]);
            rv.CustomerAddress = JoinAddress(h["CustomerAddress"], h["CustomerCity"], h["CustomerRegion"],
                h["CustomerPostalCode"], h["CustomerCountry"]);
            rv.EmployeeName = (h["LastName"] == DBNull.Value && h["FirstName"] == DBNull.Value)
                ? "" : ToText(h["LastName"]) + " " + ToText(h["FirstName"]);
            rv.OrderDate = ToDate(h["OrderDate"]);
            rv.RequiredDate = ToDate(h["RequiredDate"]);
            rv.ShippedDate = ToDate(h["ShippedDate"]);
            rv.ShipperName = ToText(h["ShipperName"]);
            rv.ShipName = ToText(h["ShipName"]);
            rv.ShipAddress = ToText(h["ShipAddress"]);
            rv.ShipCity = ToText(h["ShipCity"]);
            rv.ShipRegion = ToText(h["ShipRegion"]);
            rv.ShipPostalCode = ToText(h["ShipPostalCode"]);
            rv.ShipCountry = ToText(h["ShipCountry"]);
            rv.Freight = h["Freight"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(h["Freight"]);
            rv.RowVersion = Convert.ToInt32(h["RowVersion"]);                  // 手順 7
            rv.Status = JudgeStatus(rv.RequiredDate, rv.ShippedDate, DateTime.Today);   // 手順 5
            rv.CanEdit = !rv.ShippedDate.HasValue;                              // 手順 8（ORD-T4）

            // 2・3. 明細（商品名の昇順。廃番は付記する＝手順 6）と小計・合計
            this.FillLines(rv, pv.OrderID, true);

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>受注の削除（EV-ORD-203）。1 トランザクション（業務例外でフレームワークがロールバックする）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfDelete(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 出荷済の受注は削除できない（DEC-ORD-78）：同じトランザクションの中で DB の ShippedDate を更新ロック付きで読む。
            // 画面の活性・画面が送る値は根拠にしない。受注が無ければ（0 件）従来どおり下の手順で ERR-NOTFOUND になる
            CmnDao chk = new CmnDao(this.GetDam());
            chk.SQLFileName = "OrdTfLockOrderShipped.sql";
            chk.SetParameter("OrderID", pv.OrderID);
            DataTable dtShipped = new DataTable();
            chk.ExecSelectFill_DT(dtShipped);
            if (dtShipped.Rows.Count > 0 && dtShipped.Rows[0]["ShippedDate"] != DBNull.Value)
            {
                throw new BusinessApplicationException(MsgIdDeleteShipped, MsgDeleteShipped, "");
            }

            // 手順 3：明細をすべて削除（ORD-T8：明細 → 受注の順）
            // （自動生成の Dao：D4_Delete は設定した列だけが条件になる。PK_OrderID を必ず設定する）
            DaoOrder_Details delDetails = new DaoOrder_Details(this.GetDam());
            delDetails.PK_OrderID = pv.OrderID;
            delDetails.D4_Delete();

            // 手順 4：受注を、主キーと保持していた行バージョンで削除（削除では RowVersion を更新しない）
            DaoOrders delOrder = new DaoOrders(this.GetDam());
            delOrder.PK_OrderID = pv.OrderID;
            delOrder.RowVersion = pv.RowVersion;   // 生成物の WHERE の RowVersion は <IF>。渡し忘れると競合を検知できない
            int deleted = delOrder.S4_Delete();

            if (deleted == 0)
            {
                // 0 件：ロールバック（業務例外でフレームワークが行う）し、受注の有無で ERR-CONFLICT と ERR-NOTFOUND を分ける
                if (this.OrderExists(pv.OrderID))
                {
                    throw new BusinessApplicationException(MsgIdConflict, MsgConflict, "");
                }
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>出荷ダイアログの表示（初期化。EV-ORD-401）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfShipInit(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 手順 1・2：受注 1 件（顧客は外部結合）。0 件は ERR-NOTFOUND
            DataTable dt = this.ReadShipHeader(pv.OrderID);
            if (dt.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow h = dt.Rows[0];

            // 手順 3：受注 ID・顧客名・要求納期・状況（状況の判定）
            rv.OrderID = Convert.ToInt32(h["OrderID"]);
            rv.CustomerName = ToText(h["CustomerName"]);
            rv.RequiredDate = ToDate(h["RequiredDate"]);
            rv.ShippedDate = ToDate(h["ShippedDate"]);
            rv.Status = JudgeStatus(rv.RequiredDate, rv.ShippedDate, DateTime.Today);

            // 手順 5-2・5-3・6-1：配送業者・送料は受注の値（NULL は未選択・空）。手順 7：行バージョン
            rv.ShipViaID = h["ShipVia"] == DBNull.Value ? (int?)null : Convert.ToInt32(h["ShipVia"]);
            rv.Freight = h["Freight"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(h["Freight"]);
            rv.RowVersion = Convert.ToInt32(h["RowVersion"]);

            // 手順 4：配送業者の選択肢（先頭に空白の選択肢。会社名の昇順）
            rv.ShipperOptions = this.BuildOptions("OrdTfShippers.sql", true, "ShipperID", "CompanyName", null);

            rv.ShipIsShipped = rv.ShippedDate.HasValue;
            if (rv.ShipIsShipped)
            {
                // 手順 6-1・6-2：出荷済は出荷日を表示し、在庫引落の内訳は表示しない
                rv.ShipDate = rv.ShippedDate;
                return;
            }

            // 手順 5-1：未出荷の出荷日は当日
            rv.ShipDate = DateTime.Today;

            // 手順 5-4：在庫引落の内訳（Products は内部結合）。Quantity > UnitsInStock の行は強調（Short）。在庫が NULL の行の Short は定めない（DEC-ORD-62）
            // 商品マスタに無い明細も内訳に出す（DEC-ORD-77。在庫の検査・引き落とし・戻しは ReadShipLines＝内部結合で、対象外）
            foreach (DataRow dr in this.ReadShipDisplayLines(pv.OrderID).Rows)
            {
                OrdTfShipStockLine line = new OrdTfShipStockLine();
                line.ProductName = Convert.ToInt32(dr["Missing"]) == 1 ? MissingProductName(Convert.ToInt32(dr["ProductID"])) : ToText(dr["ProductName"]);
                line.Quantity = Convert.ToInt32(dr["Quantity"]);
                line.UnitsInStock = dr["UnitsInStock"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["UnitsInStock"]);
                line.Short = line.UnitsInStock.HasValue && line.Quantity > line.UnitsInStock.Value;
                rv.StockLines.Add(line);
            }

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>出荷の確定・情報更新（EV-ORD-402）。1 トランザクション（業務例外でフレームワークがロールバックする）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfShipSave(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 手順 1：入力値の検証（全項目をまとめて。1 件でも違反があれば更新しない。受注の取得・排他より先）
            DataTable dtHeader = this.ReadShipHeader(pv.OrderID);
            DateTime? orderDate = dtHeader.Rows.Count > 0 ? ToDate(dtHeader.Rows[0]["OrderDate"]) : null;   // 無い受注・受注日が NULL は比べない（手順 3 の ERR-NOTFOUND・DEC-ORD-63）

            DateTime shippedDate = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(pv.ShippedDateText))
            {
                AddFieldError(rv, FieldShippedDate, "出荷日は必須です。");   // VAL-REQUIRED（文言は DEC-ORD-56 により定めない）
            }
            else if (!DateTime.TryParseExact(pv.ShippedDateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out shippedDate))
            {
                AddFieldError(rv, FieldShippedDate, "出荷日は yyyy/MM/dd の形式で指定してください。");   // VAL-DATE（DEC-ORD-56）
            }
            else if (orderDate.HasValue && shippedDate.Date < orderDate.Value.Date)
            {
                AddFieldError(rv, FieldShippedDate, MsgShippedBeforeOrder);   // VAL-DATE・ORD-T3（項目の直下。DEC-ORD-57。未来の日付も受け付ける＝DEC-ORD-58）
            }

            int shipVia = 0;
            if (string.IsNullOrWhiteSpace(pv.ShipViaText))
            {
                AddFieldError(rv, FieldShipVia, "配送業者は必須です。");   // VAL-REQUIRED
            }
            else if (!TryParseInt(pv.ShipViaText, out shipVia) || !this.ShipperExists(shipVia))
            {
                AddFieldError(rv, FieldShipVia, "指定された配送業者は存在しません。");   // VAL-EXISTS
            }

            decimal freight = 0m;   // 空は 0（DEC-ORD-01）
            if (!string.IsNullOrWhiteSpace(pv.FreightText) && (!TryParseDecimal(pv.FreightText, out freight) || freight < 0m || freight > MaxMoney))
            {
                AddFieldError(rv, FieldFreight, "送料は 0 以上の数値で指定してください。");   // VAL-NUMERIC（上限は DEC-ORD-103：整数 922337203685477 を超えたら違反。登録・編集の MaxMoney と同じ）
            }

            if (rv.ErrorFields.Count > 0)
            {
                throw new BusinessApplicationException(MsgIdValidation, rv.ErrorFieldMessages[0], "");
            }

            // 手順 3：受注を、主キーと保持していた行バージョンで取得する（更新ロック）。0 件は ERR-CONFLICT か ERR-NOTFOUND
            bool shippedInDb = this.LockShipOrder(pv.OrderID, pv.RowVersion);

            // 手順 4・5：出荷済か未出荷かは、画面が送る「表示時点の別」（pv.DisplayedShipped）でなく、DB の ShippedDate で決める（DEC-ORD-60）
            if (!shippedInDb)
            {
                this.DecreaseStock(pv.OrderID);   // 手順 4：在庫の検査と引き落とし（OD-T5・PRD-T5）
            }

            // 手順 6：出荷日・配送業者・送料を更新する（RowVersion + 1）。0 件は手順 3 と同じ分岐
            DaoOrders upd = new DaoOrders(this.GetDam());
            upd.Set_ShippedDate_forUPD = shippedDate;
            upd.Set_ShipVia_forUPD = shipVia;
            upd.Set_Freight_forUPD = freight;
            upd.PK_OrderID = pv.OrderID;
            upd.RowVersion = pv.RowVersion;   // 生成物の WHERE の RowVersion は <IF>。必ず渡す
            if (upd.S3_Update() == 0)
            {
                this.ThrowConflictOrNotFound(pv.OrderID);
            }

            rv.OrderID = pv.OrderID;

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>出荷の取消（EV-ORD-403）。1 トランザクション（業務例外でフレームワークがロールバックする）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfShipCancel(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 手順 3：受注を、主キーと保持していた行バージョンで取得する（更新ロック）。0 件は ERR-CONFLICT か ERR-NOTFOUND
            bool shippedInDb = this.LockShipOrder(pv.OrderID, pv.RowVersion);

            // 手順 4：出荷されていなければ ERR-BIZ
            if (!shippedInDb)
            {
                throw new BusinessApplicationException(MsgIdNotShipped, MsgNotShipped, "");
            }

            // 手順 5：明細ごとに在庫を戻す（UnitsInStock + Quantity。OD-T5）
            foreach (DataRow dr in this.ReadShipLines(pv.OrderID).Rows)
            {
                CmnDao inc = new CmnDao(this.GetDam());
                inc.SQLFileName = "OrdTfShipIncreaseStock.sql";
                inc.SetParameter("Quantity", Convert.ToInt32(dr["Quantity"]));
                inc.SetParameter("ProductID", Convert.ToInt32(dr["ProductID"]));
                inc.ExecInsUpDel_NonQuery();
            }

            // 手順 6：出荷日を NULL に戻す（ShipVia・Freight は変更しない。RowVersion + 1）。0 件は手順 3 と同じ分岐
            DaoOrders upd = new DaoOrders(this.GetDam());
            upd.Set_ShippedDate_forUPD = DBNull.Value;   // NULL に戻す（C# の null でなく DBNull。null だと <IF> が ELSE を探して例外になる）
            upd.PK_OrderID = pv.OrderID;
            upd.RowVersion = pv.RowVersion;   // 生成物の WHERE の RowVersion は <IF>。必ず渡す
            if (upd.S3_Update() == 0)
            {
                this.ThrowConflictOrNotFound(pv.OrderID);
            }

            rv.OrderID = pv.OrderID;

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>出荷ダイアログの受注 1 件（顧客は外部結合）を読む。0 件なら行が無い</summary>
        private DataTable ReadShipHeader(int orderId)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfShipHeader.sql";
            dao.SetParameter("OrderID", orderId);
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);
            return dt;
        }

        /// <summary>出荷ダイアログの内訳の明細（Products は外部結合。商品名の昇順、商品マスタに無い明細は最後に商品 ID の昇順。DEC-ORD-75・77）を読む</summary>
        private DataTable ReadShipDisplayLines(int orderId)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfShipDisplayLines.sql";
            dao.SetParameter("OrderID", orderId);
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);
            return dt;
        }

        /// <summary>受注の明細（商品名・数量・在庫。Products は内部結合＝在庫の検査・引き落とし・戻しの対象。商品 ID の昇順）を読む</summary>
        private DataTable ReadShipLines(int orderId)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfShipStockLines.sql";
            dao.SetParameter("OrderID", orderId);
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);
            return dt;
        }

        /// <summary>
        /// 受注を、主キーと保持していた行バージョンで更新ロック付きで取得する（EV-ORD-402・403 手順 3）。
        /// 0 件は ERR-CONFLICT か ERR-NOTFOUND（業務例外）。出荷済（ShippedDate が NULL でない）かを返す
        /// </summary>
        private bool LockShipOrder(int orderId, int rowVersion)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfShipLockOrder.sql";
            dao.SetParameter("OrderID", orderId);
            dao.SetParameter("RowVersion", rowVersion);
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);
            if (dt.Rows.Count == 0)
            {
                this.ThrowConflictOrNotFound(orderId);
            }
            return dt.Rows[0]["ShippedDate"] != DBNull.Value;
        }

        /// <summary>更新件数 0 件のとき：受注の有無で ERR-CONFLICT と ERR-NOTFOUND を分けて業務例外を投げる（共通仕様 9.1）</summary>
        private void ThrowConflictOrNotFound(int orderId)
        {
            if (this.OrderExists(orderId))
            {
                throw new BusinessApplicationException(MsgIdConflict, MsgConflict, "");
            }
            throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
        }

        /// <summary>
        /// 出荷確定の在庫の検査と引き落とし（EV-ORD-402 手順 4。OD-T5・PRD-T5）。
        /// 不足する商品は、全商品名を列挙して ERR-BIZ（何も更新しない）。在庫が NULL の商品は不足にしない。在庫は NULL のまま、Products.RowVersion だけ +1 する（DEC-ORD-62 は定めない）
        /// </summary>
        private void DecreaseStock(int orderId)
        {
            DataTable lines = this.ReadShipLines(orderId);

            List<string> shortNames = new List<string>();
            foreach (DataRow dr in lines.Rows)
            {
                if (dr["UnitsInStock"] != DBNull.Value && Convert.ToInt32(dr["Quantity"]) > Convert.ToInt32(dr["UnitsInStock"]))
                {
                    shortNames.Add(ToText(dr["ProductName"]));
                }
            }
            if (shortNames.Count > 0)
            {
                throw new BusinessApplicationException(MsgIdShort, MsgShort + string.Join(MsgShortSeparator, shortNames), "");   // 区切り・並びは定めない（DEC-ORD-61）
            }

            // 引き落とし：UnitsInStock - Quantity の加減算（読んだ値で書き戻さない）。検査の後に他の要求が在庫を変えても、負にしない（条件付き更新）
            foreach (DataRow dr in lines.Rows)
            {
                CmnDao dec = new CmnDao(this.GetDam());
                dec.SQLFileName = "OrdTfShipDecreaseStock.sql";
                dec.SetParameter("Quantity", Convert.ToInt32(dr["Quantity"]));
                dec.SetParameter("ProductID", Convert.ToInt32(dr["ProductID"]));
                if (dec.ExecInsUpDel_NonQuery() == 0)
                {
                    throw new BusinessApplicationException(MsgIdShort, MsgShort + ToText(dr["ProductName"]), "");
                }
            }
        }

        /// <summary>受注詳細（登録・編集）のページ読み込み（EV-ORD-301）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfEditInit(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 手順 1：選択肢の構築（顧客・担当者・配送業者・商品。先頭に空白の選択肢。商品は廃番でないものだけ＝OD-T3）
            rv.CustomerOptions = this.BuildOptions("OrdTfCustomers.sql", true, "CustomerID", "CompanyName", null);
            rv.EmployeeOptions = this.BuildOptions("OrdTfEmployees.sql", true, "EmployeeID", "LastName", "FirstName");
            rv.ShipperOptions = this.BuildOptions("OrdTfShippers.sql", true, "ShipperID", "CompanyName", null);
            rv.ProductOptions = this.BuildOptions("OrdTfProducts.sql", true, "ProductID", "ProductName", null);

            if (pv.Mode != "edit")
            {
                // 手順 2（登録モード）：初期値は画面（P層）が持つ。選択肢だけ返す
                return;
            }

            // 手順 3-1：受注 1 件。0 件は ERR-NOTFOUND
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfEditHeader.sql";
            dao.SetParameter("OrderID", pv.OrderID);
            DataTable dtHeader = new DataTable();
            dao.ExecSelectFill_DT(dtHeader);
            if (dtHeader.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow h = dtHeader.Rows[0];

            // 手順 3-2：出荷済は編集させない（ORD-T4。ERR-BIZ）
            if (h["ShippedDate"] != DBNull.Value)
            {
                throw new BusinessApplicationException(MsgIdShipped, MsgShipped, "");
            }

            // 手順 3-3・4：受注の値と顧客情報、行バージョン
            rv.OrderID = Convert.ToInt32(h["OrderID"]);
            rv.EditCustomerID = h["CustomerID"] == DBNull.Value ? null : Convert.ToString(h["CustomerID"]).Trim();
            rv.EditEmployeeID = h["EmployeeID"] == DBNull.Value ? (int?)null : Convert.ToInt32(h["EmployeeID"]);
            rv.EditShipVia = h["ShipVia"] == DBNull.Value ? (int?)null : Convert.ToInt32(h["ShipVia"]);
            rv.CustomerName = ToText(h["CustomerName"]);
            rv.CustomerPhone = ToText(h["CustomerPhone"]);
            rv.CustomerAddress = JoinAddress(h["CustomerAddress"], h["CustomerCity"], h["CustomerRegion"],
                h["CustomerPostalCode"], h["CustomerCountry"]);
            rv.OrderDate = ToDate(h["OrderDate"]);
            rv.RequiredDate = ToDate(h["RequiredDate"]);
            rv.ShipName = ToText(h["ShipName"]);
            rv.ShipAddress = ToText(h["ShipAddress"]);
            rv.ShipCity = ToText(h["ShipCity"]);
            rv.ShipRegion = ToText(h["ShipRegion"]);
            rv.ShipPostalCode = ToText(h["ShipPostalCode"]);
            rv.ShipCountry = ToText(h["ShipCountry"]);
            rv.Freight = h["Freight"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(h["Freight"]);
            rv.RowVersion = Convert.ToInt32(h["RowVersion"]);

            // 手順 3-4・3-5：明細（商品名の昇順。各行の行バージョンも。廃番の行は Discontinued = true で返す）
            dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfEditLines.sql";
            dao.SetParameter("OrderID", pv.OrderID);
            DataTable dtLines = new DataTable();
            dao.ExecSelectFill_DT(dtLines);

            decimal subtotal = 0m;
            foreach (DataRow dr in dtLines.Rows)
            {
                OrdTfEditLine line = new OrdTfEditLine();
                line.ProductID = Convert.ToInt32(dr["ProductID"]);
                line.MissingProduct = Convert.ToInt32(dr["Missing"]) == 1;   // 商品マスタに無い明細も出す（DEC-ORD-76）
                line.ProductName = line.MissingProduct ? MissingProductName(line.ProductID) : ToText(dr["ProductName"]);
                line.Discontinued = !line.MissingProduct && Convert.ToBoolean(dr["Discontinued"]);
                line.UnitPrice = Convert.ToDecimal(dr["UnitPrice"]);
                line.Discount = Convert.ToDecimal(dr["Discount"]);
                line.Quantity = Convert.ToInt32(dr["Quantity"]);
                line.UnitsInStock = dr["UnitsInStock"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["UnitsInStock"]);
                line.RowVersion = Convert.ToInt32(dr["RowVersion"]);
                subtotal += Amount(line.UnitPrice, line.Discount, line.Quantity);
                rv.EditLines.Add(line);
            }

            // 手順 5：金額の再計算
            rv.Subtotal = subtotal;
            rv.Total = subtotal + (rv.Freight ?? 0m);

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>顧客選択の変更（EV-ORD-302 手順 2〜4）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfCustomer(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            DaoCustomers dao = new DaoCustomers(this.GetDam());
            dao.PK_CustomerID = pv.CustomerID;
            DataTable dt = new DataTable();
            dao.S2_Select(dt);
            if (dt.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow c = dt.Rows[0];

            // 手順 3：電話・住所（空の要素を詰めて連結）
            rv.CustomerName = ToText(c["CompanyName"]);
            rv.CustomerPhone = ToText(c["Phone"]);
            rv.CustomerAddress = JoinAddress(c["Address"], c["City"], c["Region"], c["PostalCode"], c["Country"]);

            // 手順 4：出荷先の既定値（ORD-T6。住所の連結でなく各項目）
            rv.ShipName = ToText(c["CompanyName"]);
            rv.ShipAddress = ToText(c["Address"]);
            rv.ShipCity = ToText(c["City"]);
            rv.ShipRegion = ToText(c["Region"]);
            rv.ShipPostalCode = ToText(c["PostalCode"]);
            rv.ShipCountry = ToText(c["Country"]);

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>明細の商品選択の変更（EV-ORD-306 手順 3・4）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfProduct(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            DaoProducts dao = new DaoProducts(this.GetDam());
            dao.PK_ProductID = pv.ProductID;
            DataTable dt = new DataTable();
            dao.S2_Select(dt);
            if (dt.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow p = dt.Rows[0];

            // 手順 4：単価（OD-T2）・在庫
            rv.ProductName = ToText(p["ProductName"]);
            rv.UnitPrice = p["UnitPrice"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(p["UnitPrice"]);
            rv.UnitsInStock = p["UnitsInStock"] == DBNull.Value ? (int?)null : Convert.ToInt32(p["UnitsInStock"]);

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>受注の保存（EV-ORD-308）。検証 → 1 トランザクションで登録または更新（業務例外でフレームワークがロールバックする）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfSave(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            bool isEdit = pv.Mode == "edit";
            List<OrdTfSaveLine> lines = pv.SaveLines ?? new List<OrdTfSaveLine>();

            // 手順 1：全項目の検証をまとめて実施する（1 件でも違反があれば更新しない）
            // 読み込み時から存在する行は、画面が送る値（OriginalProductID）でなく、保存のトランザクションの中の DB で決める（OD-T3・DEC-ORD-49）。
            // 登録モードに読み込み時の行は無い（OriginalProductID は無視する）
            HashSet<int> existing = isEdit ? this.LoadExistingProducts(pv.OrderID) : null;

            SaveValues v = this.ValidateSave(pv, lines, rv, existing);
            if (rv.ErrorFields.Count > 0 || rv.ErrorMessages.Count > 0)
            {
                string msg = rv.ErrorMessages.Count > 0 ? rv.ErrorMessages[0] : rv.ErrorFieldMessages[0];
                throw new BusinessApplicationException(MsgIdValidation, msg, "");
            }

            if (!isEdit)
            {
                // 手順 3：登録（受注 → 採番された OrderID → 明細）
                CmnDao dao = new CmnDao(this.GetDam());
                dao.SQLFileName = "OrdTfInsertOrder.sql";
                SetOrderParameters(dao, v);
                int newId = Convert.ToInt32(dao.ExecSelectScalar());
                rv.OrderID = newId;
                rv.RowVersion = 1;

                foreach (SaveLineValues l in v.Lines) this.InsertDetail(newId, l);
                return;
            }

            // 手順 4-1：受注を、主キーと保持していた行バージョンで更新する（RowVersion + 1。出荷日は更新しない）
            DaoOrders upd = new DaoOrders(this.GetDam());
            SetOrderColumns(upd, v);
            upd.PK_OrderID = pv.OrderID;
            upd.RowVersion = pv.RowVersion;   // 生成物の WHERE の RowVersion は <IF>。必ず渡す（競合の検知）
            int updated = upd.S3_Update();
            if (updated == 0)
            {
                // 手順 4-2：0 件はロールバック（業務例外でフレームワークが行う）し、受注の有無で ERR-CONFLICT と ERR-NOTFOUND を分ける
                if (this.OrderExists(pv.OrderID))
                {
                    throw new BusinessApplicationException(MsgIdConflict, MsgConflict, "");
                }
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }

            // 出荷済の受注の編集の保存は止める（DEC-ORD-100。ORD-T4）：版が一致して更新できた（＝受注があり、版が古くない）ときだけ、同じトランザクションの中で
            // DB の ShippedDate を更新ロック付きで読み（削除の DEC-ORD-78 と同じ SQL）、NULL でなければ ERR-BIZ にする（業務例外でフレームワークがロールバックし、受注・明細は何も更新されない）。
            // 版の確かめ（ERR-CONFLICT・ERR-NOTFOUND）を先にするので、版が古く出荷済のときは ERR-CONFLICT のまま（DEC-ORD-87）。画面の活性・画面が送る値は根拠にしない（DEC-ORD-60）。登録は対象外
            CmnDao chkShipped = new CmnDao(this.GetDam());
            chkShipped.SQLFileName = "OrdTfLockOrderShipped.sql";
            chkShipped.SetParameter("OrderID", pv.OrderID);
            DataTable dtShipped = new DataTable();
            chkShipped.ExecSelectFill_DT(dtShipped);
            if (dtShipped.Rows.Count > 0 && dtShipped.Rows[0]["ShippedDate"] != DBNull.Value)
            {
                throw new BusinessApplicationException(MsgIdShipped, MsgShipped, "");
            }

            // 手順 4-3：明細を行ごとに適用する（全削除・再登録にしない。OD-T6）。削除 → 更新 → 挿入の順
            // （商品を入れ替えた行の主キーが衝突しないよう、削除を先に行う）
            // 削除の印は、同じ行が残る（商品が同じ既存の行）ときは無視する。印と残す行が食い違う入力でも、明細が 0 行になる・残す行が消えることは無い（ORD-T5・DEC-ORD-49）
            HashSet<int> kept = new HashSet<int>();
            foreach (SaveLineValues l in v.Lines)
            {
                if (l.OriginalProductID.HasValue && l.OriginalProductID.Value == l.ProductID) kept.Add(l.ProductID);
            }
            foreach (int deleted in v.DeletedProductIDs)
            {
                if (!kept.Contains(deleted)) this.DeleteDetail(pv.OrderID, deleted);
            }
            foreach (SaveLineValues l in v.Lines)
            {
                if (l.OriginalProductID.HasValue && l.OriginalProductID.Value != l.ProductID)
                {
                    this.DeleteDetail(pv.OrderID, l.OriginalProductID.Value);   // 商品が変更された既存行：変更前を削除
                }
            }
            foreach (SaveLineValues l in v.Lines)
            {
                if (l.OriginalProductID.HasValue && l.OriginalProductID.Value == l.ProductID && l.Changed)
                {
                    // 明細の RowVersion は条件にしない（EV-ORD-308 手順 4-3。RowVersion を渡さない）
                    DaoOrder_Details ud = new DaoOrder_Details(this.GetDam());
                    ud.PK_OrderID = pv.OrderID;
                    ud.PK_ProductID = l.ProductID;
                    ud.Set_UnitPrice_forUPD = l.UnitPrice;
                    ud.Set_Quantity_forUPD = l.Quantity;
                    ud.Set_Discount_forUPD = l.Discount;
                    ud.S3_Update();
                }
            }
            foreach (SaveLineValues l in v.Lines)
            {
                if (!l.OriginalProductID.HasValue || l.OriginalProductID.Value != l.ProductID)
                {
                    this.InsertDetail(pv.OrderID, l);   // 読み込み時に無かった行・商品が変更された行
                }
            }

            rv.OrderID = pv.OrderID;
            rv.RowVersion = pv.RowVersion + 1;

            // ↑業務処理-----------------------------------------------------
        }

        /// <summary>受注帳票プレビューの読み込み（EV-ORD-501）。読むだけ（手順 8：保存・ファイル出力・非同期処理は行わない）</summary>
        /// <param name="pv">引数クラス</param>
        private void UOC_OrdTfReport(OrdTfParameterValue pv)
        {
            // 戻り値クラスを生成して、事前に戻り値に設定しておく。
            OrdTfReturnValue rv = new OrdTfReturnValue();
            this.ReturnValue = rv;

            // ↓業務処理-----------------------------------------------------

            // 1・2. 受注 1 件（担当者・配送業者は外部結合）。0 件は ERR-NOTFOUND（手順 1・2。受注 ID で読み直す）
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfDetailHeader.sql";
            dao.SetParameter("OrderID", pv.OrderID);
            DataTable dtHeader = new DataTable();
            dao.ExecSelectFill_DT(dtHeader);
            if (dtHeader.Rows.Count == 0)
            {
                throw new BusinessApplicationException(MsgIdNotFound, MsgNotFound, "");
            }
            DataRow h = dtHeader.Rows[0];

            rv.OrderID = Convert.ToInt32(h["OrderID"]);
            rv.EmployeeName = (h["LastName"] == DBNull.Value && h["FirstName"] == DBNull.Value)
                ? "" : ToText(h["LastName"]) + " " + ToText(h["FirstName"]);   // EMP-T1
            rv.OrderDate = ToDate(h["OrderDate"]);
            rv.ShippedDate = ToDate(h["ShippedDate"]);
            rv.ShipperName = ToText(h["ShipperName"]);
            rv.ShipName = ToText(h["ShipName"]);
            rv.ShipAddress = ToText(h["ShipAddress"]);
            rv.ShipCity = ToText(h["ShipCity"]);
            rv.ShipRegion = ToText(h["ShipRegion"]);
            rv.ShipPostalCode = ToText(h["ShipPostalCode"]);
            rv.ShipCountry = ToText(h["ShipCountry"]);
            rv.Freight = h["Freight"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(h["Freight"]);

            // 6. 宛先は出荷先情報（顧客マスタの住所は使わない）。空の要素を詰めて連結する（DEC-ORD-65）
            rv.ShipToText = JoinAddress(h["ShipName"], h["ShipAddress"], h["ShipCity"], h["ShipRegion"],
                h["ShipPostalCode"], h["ShipCountry"]);

            // 3・4. 明細（商品名の昇順）と小計・合計。廃番は付記しない（DEC-ORD-67）
            this.FillLines(rv, pv.OrderID, false);

            // 5. 発行日（null は当日）と支払期限（発行日の翌月の末日。帳票種別によらず返す）
            DateTime issue = (pv.IssueDate ?? DateTime.Today).Date;
            rv.IssueDate = issue;
            rv.DueDate = new DateTime(issue.Year, issue.Month, 1).AddMonths(2).AddDays(-1);

            // ↑業務処理-----------------------------------------------------
        }

        #endregion

        #region 検証・共通処理

        /// <summary>
        /// 受注日の検証（VAL-DATE・DEC-ORD-09・DEC-CMN-04・DEC-CMN-05）。
        /// 形式違反は項目名を ErrorFields に入れて投げる。前後関係の違反は ErrorFields を空で投げる。
        /// </summary>
        private void Validate(OrdTfParameterValue pv, OrdTfReturnValue rv, out DateTime? from, out DateTime? to)
        {
            bool okFrom = TryParseDate(pv.OrderDateFrom, out from);
            bool okTo = TryParseDate(pv.OrderDateTo, out to);

            if (!okFrom) rv.ErrorFields.Add(FieldFrom);
            if (!okTo) rv.ErrorFields.Add(FieldTo);
            if (!okFrom || !okTo)
            {
                throw new BusinessApplicationException(MsgIdFormat, MsgFormat, "");
            }

            if (from.HasValue && to.HasValue && from.Value > to.Value)
            {
                throw new BusinessApplicationException(MsgIdRelation, MsgRelation, "");
            }
        }

        /// <summary>日付の解釈。空白だけ・null は未指定（true・null）。yyyy/MM/dd の存在する日付だけを受け付ける</summary>
        private static bool TryParseDate(string text, out DateTime? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text)) return true;

            DateTime d;
            if (DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                value = d;
                return true;
            }
            return false;
        }

        /// <summary>出荷状況（画面の値）を SQL 定義の分岐値に写す。「すべて」・未指定は null（条件に加えない）</summary>
        private static string MapStatus(string status)
        {
            switch (status)
            {
                case "未出荷": return "NOTSHIPPED";
                case "出荷済": return "SHIPPED";
                case "納期遅延": return "LATE";
                default: return null;
            }
        }

        /// <summary>抽出条件のパラメタを設定する（未指定の条件は設定しない）</summary>
        private static void SetConditions(CmnDao dao, OrdTfParameterValue pv,
            DateTime? from, DateTime? to, string status, DateTime today)
        {
            if (!string.IsNullOrEmpty(pv.CustomerID)) dao.SetParameter("CustomerID", pv.CustomerID);
            if (pv.EmployeeID.HasValue) dao.SetParameter("EmployeeID", pv.EmployeeID.Value);
            if (from.HasValue) dao.SetParameter("OrderDateFrom", from.Value);
            // 終了日は日付の単位で比べ、当日の時刻付きを含める（DEC-ORD-07）。翌日を作らない（9999/12/31 でも例外にならない）
            if (to.HasValue) dao.SetParameter("OrderDateTo", to.Value);
            if (status != null)
            {
                dao.SetParameter("ShippedStatus", status);
                if (status == "LATE") dao.SetParameter("Today", today);
            }
        }

        /// <summary>状況の判定（EventSpec「状況の判定」・ORD-T7）</summary>
        private static string JudgeStatus(DateTime? required, DateTime? shipped, DateTime today)
        {
            if (!shipped.HasValue)
            {
                // 未出荷：要求納期が当日より前なら納期遅延（要求納期が NULL なら遅延としない）
                // DEC-ORD-27：日付の単位で比べる
                return (required.HasValue && required.Value.Date < today.Date) ? "納期遅延" : "未出荷";
            }

            // 出荷済：出荷日の日付 > 要求納期の日付なら納期遅延（同じ日は時刻に関係なく遅延にしない。DEC-ORD-27）
            return (required.HasValue && shipped.Value.Date > required.Value.Date) ? "納期遅延" : "出荷済";
        }

        /// <summary>明細（商品名の昇順。Products は外部結合＝商品マスタに無い明細も含める。DEC-ORD-24・DEC-ORD-66・DEC-ORD-75）を読み、小計・合計を求める（受注詳細・帳票で共用）</summary>
        /// <param name="rv">戻り値クラス（Freight を設定済みであること。Lines・Subtotal・Total を設定する）</param>
        /// <param name="orderId">受注 ID</param>
        /// <param name="markDiscontinued">廃番商品の商品名に「（廃番）」を付記するか（受注詳細は true、帳票は false＝DEC-ORD-67）</param>
        private void FillLines(OrdTfReturnValue rv, int orderId, bool markDiscontinued)
        {
            // 明細（商品名の昇順）
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfDetailLines.sql";
            dao.SetParameter("OrderID", orderId);
            DataTable dtLines = new DataTable();
            dao.ExecSelectFill_DT(dtLines);

            decimal subtotal = 0m;
            foreach (DataRow dr in dtLines.Rows)
            {
                OrdTfDetailLine line = new OrdTfDetailLine();
                // 商品マスタに無い明細も出す（DEC-ORD-24・66）。商品名の欄は、受注詳細は「（商品マスタに無い：ID n）」（DEC-ORD-73）、帳票は商品 ID だけ（DEC-ORD-74）
                line.MissingProduct = Convert.ToInt32(dr["Missing"]) == 1;
                if (line.MissingProduct)
                {
                    int missingId = Convert.ToInt32(dr["ProductID"]);
                    line.ProductName = markDiscontinued ? MissingProductName(missingId) : missingId.ToString();
                }
                else
                {
                    line.ProductName = ToText(dr["ProductName"]) + (markDiscontinued && Convert.ToBoolean(dr["Discontinued"]) ? DiscontinuedMark : "");   // 手順 6
                }
                line.UnitPrice = Convert.ToDecimal(dr["UnitPrice"]);
                line.Discount = Convert.ToDecimal(dr["Discount"]);   // real は SQL 側で 10 進数へ変換済み
                line.Price = line.UnitPrice * (1m - line.Discount);   // 丸めない
                line.Quantity = Convert.ToInt32(dr["Quantity"]);
                line.UnitsInStock = dr["UnitsInStock"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["UnitsInStock"]);
                // 明細金額は、価格に数量を掛けた後で小数第 3 位を四捨五入する（共通仕様 3 節）
                line.Amount = Math.Round(line.Price * line.Quantity, 2, MidpointRounding.AwayFromZero);
                subtotal += line.Amount;
                rv.Lines.Add(line);
            }

            // 3. 小計・合計（明細が無ければ小計 0＝DEC-CMN-02、送料 NULL は 0＝DEC-CMN-03）
            rv.Subtotal = subtotal;
            rv.Total = subtotal + (rv.Freight ?? 0m);
        }

        /// <summary>顧客住所：Address・City・Region・PostalCode・Country の空（NULL・空白だけ）の要素を詰めて連結（SC-ORD-02-I05）</summary>
        private static string JoinAddress(params object[] parts)
        {
            System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
            foreach (object p in parts)
            {
                string s = ToText(p);
                if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
            }
            return string.Join(AddressSeparator, list);
        }

        /// <summary>NULL は空文字（共通仕様 4 節）</summary>
        private static string ToText(object o)
        {
            return o == DBNull.Value ? "" : Convert.ToString(o);
        }

        /// <summary>NULL は null</summary>
        private static DateTime? ToDate(object o)
        {
            return o == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(o);
        }

        #endregion

        #region 受注詳細（登録・編集）の検証・部品

        /// <summary>保存の検証を通った受注の値</summary>
        private sealed class SaveValues
        {
            public string CustomerID;
            public int EmployeeID;
            public DateTime OrderDate;
            public DateTime? RequiredDate;
            public int? ShipVia;
            public decimal Freight;
            public string ShipName, ShipAddress, ShipCity, ShipRegion, ShipPostalCode, ShipCountry;
            public List<SaveLineValues> Lines = new List<SaveLineValues>();
            public List<int> DeletedProductIDs = new List<int>();
        }

        /// <summary>保存の検証を通った明細 1 行の値</summary>
        private sealed class SaveLineValues
        {
            public int ProductID;
            public decimal UnitPrice;
            public decimal Discount;
            public int Quantity;
            public int? OriginalProductID;

            /// <summary>読み込み時から値が変わっているか（商品が同じ行の単価・割引率・数量）</summary>
            public bool Changed;
        }

        /// <summary>選択肢を構築する（会社名・商品名などの昇順の SQL 定義。先頭に空白の選択肢）</summary>
        private List<OrdTfOption> BuildOptions(string sqlFile, bool blankFirst, string idColumn, string textColumn, string textColumn2)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = sqlFile;
            DataTable dt = new DataTable();
            dao.ExecSelectFill_DT(dt);

            List<OrdTfOption> list = new List<OrdTfOption>();
            if (blankFirst) list.Add(new OrdTfOption { Value = "", Text = "" });
            foreach (DataRow dr in dt.Rows)
            {
                string text = ToText(dr[textColumn]);
                if (textColumn2 != null) text = text + " " + ToText(dr[textColumn2]);
                list.Add(new OrdTfOption { Value = Convert.ToString(dr[idColumn]), Text = text });
            }
            return list;
        }

        /// <summary>明細金額（価格 × 数量を小数第 3 位で四捨五入。共通仕様 3 節）</summary>
        private static decimal Amount(decimal unitPrice, decimal discount, int quantity)
        {
            return Math.Round(unitPrice * (1m - discount) * quantity, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>検証の違反（項目単位）を足す</summary>
        private static void AddFieldError(OrdTfReturnValue rv, string field, string message)
        {
            rv.ErrorFields.Add(field);
            rv.ErrorFieldMessages.Add(message);
        }

        /// <summary>受注が（受注 ID だけで）存在するか。自動生成 Dao の D5_SelCnt（主キーだけを設定する）</summary>
        private bool OrderExists(int orderId)
        {
            DaoOrders dao = new DaoOrders(this.GetDam());
            dao.PK_OrderID = orderId;
            return Convert.ToInt32(dao.D5_SelCnt()) > 0;
        }

        /// <summary>顧客が存在するか（VAL-EXISTS）。D5_SelCnt（主キーだけ）</summary>
        private bool CustomerExists(string customerId)
        {
            DaoCustomers dao = new DaoCustomers(this.GetDam());
            dao.PK_CustomerID = customerId;
            return Convert.ToInt32(dao.D5_SelCnt()) > 0;
        }

        /// <summary>担当者が存在するか（VAL-EXISTS）。D5_SelCnt（主キーだけ）</summary>
        private bool EmployeeExists(int employeeId)
        {
            DaoEmployees dao = new DaoEmployees(this.GetDam());
            dao.PK_EmployeeID = employeeId;
            return Convert.ToInt32(dao.D5_SelCnt()) > 0;
        }

        /// <summary>配送業者が存在するか（VAL-EXISTS）。既存の DaoShippers の D5_SelCnt（主キーだけ）</summary>
        private bool ShipperExists(int shipperId)
        {
            DaoShippers dao = new DaoShippers(this.GetDam());
            dao.PK_ShipperID = shipperId;
            return Convert.ToInt32(dao.D5_SelCnt()) > 0;
        }

        /// <summary>数値（10 進数）の解釈。符号と小数点だけを許す（通貨記号・桁区切りは受け付けない）</summary>
        private static bool TryParseDecimal(string text, out decimal value)
        {
            return decimal.TryParse((text ?? "").Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out value);
        }

        /// <summary>整数の解釈</summary>
        private static bool TryParseInt(string text, out int value)
        {
            return int.TryParse((text ?? "").Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// 保存の入力の検証（EV-ORD-308 検証内容。VAL-REQUIRED・VAL-DATE・VAL-NUMERIC・VAL-LENGTH・VAL-EXISTS・VAL-DUP・ORD-T5・OD-T3）。
        /// 項目単位の違反は ErrorFields（と ErrorFieldMessages）、関連チェック・個別の違反は ErrorMessages に集める（DEC-CMN-04・05）。
        /// </summary>
        private SaveValues ValidateSave(OrdTfParameterValue pv, List<OrdTfSaveLine> lines, OrdTfReturnValue rv, HashSet<int> existing)
        {
            SaveValues v = new SaveValues();
            int?[] origins = ResolveOrigins(lines, existing);

            // 顧客（必須・存在）
            if (string.IsNullOrWhiteSpace(pv.CustomerID)) AddFieldError(rv, "CustomerID", "顧客は必須です。");
            else if (!this.CustomerExists(pv.CustomerID.Trim())) AddFieldError(rv, "CustomerID", "指定された顧客は存在しません。");
            else v.CustomerID = pv.CustomerID.Trim();

            // 担当者（必須・存在）
            int employeeId;
            if (string.IsNullOrWhiteSpace(pv.EmployeeIDText)) AddFieldError(rv, "EmployeeID", "担当者は必須です。");
            else if (!TryParseInt(pv.EmployeeIDText, out employeeId) || !this.EmployeeExists(employeeId))
                AddFieldError(rv, "EmployeeID", "指定された担当者は存在しません。");
            else v.EmployeeID = employeeId;

            // 受注日（必須・形式）・要求納期（形式）
            DateTime? orderDate = null, requiredDate = null;
            if (string.IsNullOrWhiteSpace(pv.OrderDateText)) AddFieldError(rv, "OrderDate", "受注日は必須です。");
            else if (!TryParseDate(pv.OrderDateText, out orderDate) || !orderDate.HasValue) AddFieldError(rv, "OrderDate", MsgOrderDateFormat);
            if (!TryParseDate(pv.RequiredDateText, out requiredDate)) AddFieldError(rv, "RequiredDate", MsgRequiredDateFormat);
            if (orderDate.HasValue) v.OrderDate = orderDate.Value;
            v.RequiredDate = requiredDate;

            // 受注日 <= 要求納期（関連チェック。共通メッセージ領域だけ。ORD-T3・DEC-CMN-04）
            if (orderDate.HasValue && requiredDate.HasValue && orderDate.Value > requiredDate.Value)
            {
                rv.ErrorMessages.Add(MsgDateRelation);
            }

            // 配送業者（任意・存在）
            if (!string.IsNullOrWhiteSpace(pv.ShipViaText))
            {
                int shipVia;
                if (!TryParseInt(pv.ShipViaText, out shipVia) || !this.ShipperExists(shipVia))
                    AddFieldError(rv, "ShipVia", "指定された配送業者は存在しません。");
                else v.ShipVia = shipVia;
            }

            // 送料（空は 0。DEC-ORD-01。0 以上の数値）
            if (string.IsNullOrWhiteSpace(pv.FreightText)) v.Freight = 0m;
            else
            {
                decimal freight;
                if (!TryParseDecimal(pv.FreightText, out freight) || freight < 0m || freight > MaxMoney)
                    AddFieldError(rv, "Freight", "送料は 0 以上の数値で指定してください。");
                else v.Freight = freight;
            }

            // 出荷先（桁数。空は NULL。DEC-ORD-36）
            v.ShipName = this.CheckLength(rv, "ShipName", pv.ShipName, 40);
            v.ShipAddress = this.CheckLength(rv, "ShipAddress", pv.ShipAddress, 60);
            v.ShipCity = this.CheckLength(rv, "ShipCity", pv.ShipCity, 15);
            v.ShipRegion = this.CheckLength(rv, "ShipRegion", pv.ShipRegion, 15);
            v.ShipPostalCode = this.CheckLength(rv, "ShipPostalCode", pv.ShipPostalCode, 10);
            v.ShipCountry = this.CheckLength(rv, "ShipCountry", pv.ShipCountry, 15);

            // 明細（各行：商品・単価・割引率・数量）
            // 重複（VAL-DUP・OD-T1）は、送られた行どうしに加えて、保存のあとも DB に残る既存の明細とも数える（DEC-ORD-49：検証を外さない）。
            // 残る既存の明細 ＝ 今ある明細 − 名乗りが認められた行の商品（商品が同じ行はその行が数え、商品を変えた行の変更前の商品は保存で削除される）− 削除の印の商品
            HashSet<int> seen = new HashSet<int>();
            if (existing != null)
            {
                foreach (int e in existing) seen.Add(e);
                foreach (int? o in origins) { if (o.HasValue) seen.Remove(o.Value); }
                if (pv.DeletedProductIDs != null) { foreach (int d in pv.DeletedProductIDs) seen.Remove(d); }
            }
            bool duplicated = false, discontinued = false;
            for (int i = 0; i < lines.Count; i++)
            {
                OrdTfSaveLine l = lines[i];
                string key = "Lines[" + i + "].";
                SaveLineValues lv = new SaveLineValues();
                bool ok = true;

                int productId;
                if (string.IsNullOrWhiteSpace(l.ProductIDText)) { AddFieldError(rv, key + "ProductID", "商品は必須です。"); ok = false; }
                else if (!TryParseInt(l.ProductIDText, out productId)) { AddFieldError(rv, key + "ProductID", "指定された商品は存在しません。"); ok = false; }
                else
                {
                    DaoProducts dao = new DaoProducts(this.GetDam());
                    dao.PK_ProductID = productId;
                    DataTable dt = new DataTable();
                    dao.S2_Select(dt);
                    if (dt.Rows.Count == 0)
                    {
                        // 商品マスタに無い商品。読み込み時から存在し、商品を変えていない行（DB の Order Details で確かめた origins）には当てない（DEC-ORD-76）
                        if (origins[i].HasValue && origins[i].Value == productId)
                        {
                            lv.ProductID = productId;
                            if (!seen.Add(productId)) duplicated = true;   // VAL-DUP（OD-T1）
                        }
                        else { AddFieldError(rv, key + "ProductID", "指定された商品は存在しません。"); ok = false; }
                    }
                    else
                    {
                        lv.ProductID = productId;
                        if (!seen.Add(productId)) duplicated = true;   // VAL-DUP（OD-T1）
                        // 新規の廃番商品は指定できない。読み込み時から存在する行（商品が同じ）は対象外（OD-T3）
                        if (Convert.ToBoolean(dt.Rows[0]["Discontinued"]) && !(origins[i].HasValue && origins[i].Value == productId))
                            discontinued = true;
                    }
                }

                decimal unitPrice, discount;
                int quantity;
                if (string.IsNullOrWhiteSpace(l.UnitPriceText)) { AddFieldError(rv, key + "UnitPrice", "単価は必須です。"); ok = false; }
                else if (!TryParseDecimal(l.UnitPriceText, out unitPrice) || unitPrice < 0m || unitPrice > MaxMoney)
                { AddFieldError(rv, key + "UnitPrice", "単価は 0 以上の数値で指定してください。"); ok = false; }
                else lv.UnitPrice = unitPrice;

                if (string.IsNullOrWhiteSpace(l.DiscountText)) { AddFieldError(rv, key + "Discount", "割引率は必須です。"); ok = false; }
                else if (!TryParseDecimal(l.DiscountText, out discount) || discount < 0m || discount > 1m)
                { AddFieldError(rv, key + "Discount", "割引率は 0 以上 1 以下の数値で指定してください。"); ok = false; }
                else lv.Discount = discount;

                if (string.IsNullOrWhiteSpace(l.QuantityText)) { AddFieldError(rv, key + "Quantity", "数量は必須です。"); ok = false; }
                else if (!TryParseInt(l.QuantityText, out quantity) || quantity < 1 || quantity > MaxQuantity)
                { AddFieldError(rv, key + "Quantity", "数量は 1 以上の整数で指定してください。"); ok = false; }
                else lv.Quantity = quantity;

                lv.OriginalProductID = origins[i];
                lv.Changed = !(l.OriginalUnitPrice.HasValue && l.OriginalDiscount.HasValue && l.OriginalQuantity.HasValue)
                    || lv.UnitPrice != l.OriginalUnitPrice.Value || lv.Discount != l.OriginalDiscount.Value || lv.Quantity != l.OriginalQuantity.Value;
                if (ok) v.Lines.Add(lv);
            }

            if (duplicated) rv.ErrorMessages.Add(MsgDuplicated);
            if (lines.Count == 0) rv.ErrorMessages.Add(MsgNoLine);          // ORD-T5
            if (discontinued) rv.ErrorMessages.Add(MsgDiscontinued);        // OD-T3

            if (pv.DeletedProductIDs != null) v.DeletedProductIDs.AddRange(pv.DeletedProductIDs);
            return v;
        }

        /// <summary>
        /// 各行が「読み込み時から存在する行」として名乗る商品 ID を、DB に今ある行（existing）と照らして決める。
        /// 登録モード（existing = null）・DB に無い商品 ID・既に別の行が名乗った商品 ID は、名乗りを認めない（null＝新規の行として扱う）。
        /// 商品が同じ行（変更の無い行）の名乗りを先に認め、次に商品を変えた行を、先に来た順に認める（DEC-ORD-49：行の扱いは定めないが、検証は外さない）
        /// </summary>
        private static int?[] ResolveOrigins(List<OrdTfSaveLine> lines, HashSet<int> existing)
        {
            int?[] result = new int?[lines.Count];
            if (existing == null) return result;
            HashSet<int> claimed = new HashSet<int>();
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    if (result[i].HasValue || !lines[i].OriginalProductID.HasValue) continue;
                    int orig = lines[i].OriginalProductID.Value;
                    int product;
                    bool same = TryParseInt(lines[i].ProductIDText, out product) && product == orig;
                    if (pass == 0 && !same) continue;
                    if (!existing.Contains(orig) || claimed.Contains(orig)) continue;
                    claimed.Add(orig);
                    result[i] = orig;
                }
            }
            return result;
        }

        /// <summary>受注が今持っている明細の商品 ID（編集の保存のトランザクションの中で読む）</summary>
        private HashSet<int> LoadExistingProducts(int orderId)
        {
            DaoOrder_Details dao = new DaoOrder_Details(this.GetDam());
            dao.PK_OrderID = orderId;   // D2_Select は設定した列だけが条件になる。受注の絞りに必須
            DataTable dt = new DataTable();
            dao.D2_Select(dt);
            HashSet<int> set = new HashSet<int>();
            foreach (DataRow dr in dt.Rows) set.Add(Convert.ToInt32(dr["ProductID"]));
            return set;
        }

        /// <summary>桁数の検査（VAL-LENGTH）。空は NULL（null）を返す。空白だけは入力のまま（DEC-ORD-36 が決めているのは空のとき）</summary>
        private string CheckLength(OrdTfReturnValue rv, string field, string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return null;
            if (value.Length > max)
            {
                AddFieldError(rv, field, "最大 " + max + " 文字で入力してください。");
                return null;
            }
            return value;
        }

        /// <summary>受注の列のパラメタを設定する（NULL は DBNull）</summary>
        private static void SetOrderParameters(CmnDao dao, SaveValues v)
        {
            dao.SetParameter("CustomerID", v.CustomerID);
            dao.SetParameter("EmployeeID", v.EmployeeID);
            dao.SetParameter("OrderDate", v.OrderDate);
            dao.SetParameter("RequiredDate", v.RequiredDate.HasValue ? (object)v.RequiredDate.Value : DBNull.Value);
            dao.SetParameter("ShipVia", v.ShipVia.HasValue ? (object)v.ShipVia.Value : DBNull.Value);
            dao.SetParameter("Freight", v.Freight);
            dao.SetParameter("ShipName", (object)v.ShipName ?? DBNull.Value);
            dao.SetParameter("ShipAddress", (object)v.ShipAddress ?? DBNull.Value);
            dao.SetParameter("ShipCity", (object)v.ShipCity ?? DBNull.Value);
            dao.SetParameter("ShipRegion", (object)v.ShipRegion ?? DBNull.Value);
            dao.SetParameter("ShipPostalCode", (object)v.ShipPostalCode ?? DBNull.Value);
            dao.SetParameter("ShipCountry", (object)v.ShipCountry ?? DBNull.Value);
        }

        /// <summary>受注の更新の SET 列を設定する（NULL は DBNull。ShippedDate は設定しない＝更新しない）</summary>
        private static void SetOrderColumns(DaoOrders dao, SaveValues v)
        {
            dao.Set_CustomerID_forUPD = v.CustomerID;
            dao.Set_EmployeeID_forUPD = v.EmployeeID;
            dao.Set_OrderDate_forUPD = v.OrderDate;
            dao.Set_RequiredDate_forUPD = v.RequiredDate.HasValue ? (object)v.RequiredDate.Value : DBNull.Value;
            dao.Set_ShipVia_forUPD = v.ShipVia.HasValue ? (object)v.ShipVia.Value : DBNull.Value;
            dao.Set_Freight_forUPD = v.Freight;
            dao.Set_ShipName_forUPD = (object)v.ShipName ?? DBNull.Value;
            dao.Set_ShipAddress_forUPD = (object)v.ShipAddress ?? DBNull.Value;
            dao.Set_ShipCity_forUPD = (object)v.ShipCity ?? DBNull.Value;
            dao.Set_ShipRegion_forUPD = (object)v.ShipRegion ?? DBNull.Value;
            dao.Set_ShipPostalCode_forUPD = (object)v.ShipPostalCode ?? DBNull.Value;
            dao.Set_ShipCountry_forUPD = (object)v.ShipCountry ?? DBNull.Value;
        }

        /// <summary>明細 1 行を挿入する（RowVersion は列に含めない）</summary>
        private void InsertDetail(int orderId, SaveLineValues l)
        {
            CmnDao dao = new CmnDao(this.GetDam());
            dao.SQLFileName = "OrdTfInsertDetail.sql";
            dao.SetParameter("OrderID", orderId);
            dao.SetParameter("ProductID", l.ProductID);
            dao.SetParameter("UnitPrice", l.UnitPrice);
            dao.SetParameter("Quantity", l.Quantity);
            dao.SetParameter("Discount", l.Discount);
            dao.ExecInsUpDel_NonQuery();
        }

        /// <summary>明細 1 行を、受注 ID と商品 ID の一致で削除する</summary>
        private void DeleteDetail(int orderId, int productId)
        {
            DaoOrder_Details dao = new DaoOrder_Details(this.GetDam());
            dao.PK_OrderID = orderId;
            dao.PK_ProductID = productId;
            dao.S4_Delete();
        }

        #endregion
    }
}
