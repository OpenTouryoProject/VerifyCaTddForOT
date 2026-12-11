//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfState・OrdTfNavigator
//* クラス日本語名  ：受注管理の画面状態の保持（Web の Session に当たるもの）・画面の切り替え
//*
//* 作成日時        ：2026/12/11
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/11  実装役            新規作成（決定 4：一覧状態の保持を 1 か所にまとめる。決定 7：論理名の選択も同じ所。
//*                                主画面を切り替える画面遷移）
//**********************************************************************************

using System.Collections.Generic;
using System.Windows.Forms;

namespace WSClientWin_sample
{
    /// <summary>
    /// 受注管理の画面をまたいで保持する状態（プロセスの中。Web の Session に当たるもの。画面ごとに散らさず、ここ 1 か所に持つ）。
    /// 一覧状態（F-2・EV-ORD-106 手順 1）、サービス論理名の選択（決定 7）、次に開く一覧の共通メッセージ領域に出す知らせ。
    /// </summary>
    public static class OrdTfState
    {
        /// <summary>一覧状態を保持しているか（復帰のときだけ復元する。DEC-ORD-20）</summary>
        public static bool HasList = false;

        /// <summary>顧客（Customers.CustomerID。空はすべて）</summary>
        public static string CustomerID = "";

        /// <summary>担当者（EmployeeID。空はすべて）</summary>
        public static string EmployeeID = "";

        /// <summary>受注日の開始（入力の文字）</summary>
        public static string OrderDateFrom = "";

        /// <summary>受注日の終了（入力の文字）</summary>
        public static string OrderDateTo = "";

        /// <summary>出荷状況（すべて・未出荷・出荷済・納期遅延）</summary>
        public static string ShippedStatus = "すべて";

        /// <summary>現在ページ</summary>
        public static int PageNo = 1;

        /// <summary>並べ替えの列のキー（null は既定の並び）</summary>
        public static string SortColumn = null;

        /// <summary>降順か</summary>
        public static bool SortDescending = false;

        /// <summary>選んだサービス論理名（null は構成の既定）</summary>
        public static string Transmission = null;

        /// <summary>次に開く一覧の共通メッセージ領域に出す知らせ（削除の完了・ERR-NOTFOUND）。一覧が 1 回だけ取り出す</summary>
        public static List<KeyValuePair<OrdTfMessageKind, string>> Pending = new List<KeyValuePair<OrdTfMessageKind, string>>();

        /// <summary>知らせを取り出して消す（DEC-CMN-17：一覧での次の操作の応答には出さない）</summary>
        /// <returns>取り出した知らせ</returns>
        public static List<KeyValuePair<OrdTfMessageKind, string>> TakePending()
        {
            List<KeyValuePair<OrdTfMessageKind, string>> taken = Pending;
            Pending = new List<KeyValuePair<OrdTfMessageKind, string>>();
            return taken;
        }
    }

    /// <summary>画面の切り替え（主画面を切り替える。決定 4・案 1）</summary>
    public static class OrdTfNavigator
    {
        /// <summary>起動の振り分け（Program.cs の StartContext）。主画面の切り替えに使う</summary>
        public static ApplicationContext Context = null;

        /// <summary>
        /// 前の窓を閉じて、次の窓を開く。先に主画面を替えるので、前の窓を閉じてもプロセスは終わらない。
        /// 利用者が最後の窓を閉じたときは、主画面が閉じるので終わる。
        /// </summary>
        /// <param name="from">前の窓</param>
        /// <param name="to">次の窓</param>
        public static void Switch(Form from, Form to)
        {
            if (Context != null) Context.MainForm = to;
            to.Show();
            from.Close();
        }
    }
}
