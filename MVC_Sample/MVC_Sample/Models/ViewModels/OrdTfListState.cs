//**********************************************************************************
//* サンプル アプリ・モデル
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfListState
//* クラス日本語名  ：受注一覧の一覧状態（Session に保持）
//*
//* 作成日時        ：2026/12/04
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/04  実装役            新規作成（EV-ORD-206・EV-ORD-107。OrdTfDetailCase13）
//**********************************************************************************

using System;

namespace MVC_Sample.Models.ViewModels
{
    /// <summary>
    /// 受注一覧の一覧状態（最後に実行した検索の条件・現在ページ・並べ替え。DEC-ORD-04・DEC-ORD-19・DEC-ORD-86）。
    /// 一覧の操作（初期表示・検索・ページ移動・並べ替え）のたびに Session へ保持し、
    /// 詳細・新規登録から戻る（/OrdTf/Back）ときに復元する。Session は StateServer なので Serializable。
    /// </summary>
    [Serializable]
    public class OrdTfListState
    {
        /// <summary>顧客</summary>
        public string CustomerID { get; set; }

        /// <summary>担当者</summary>
        public string EmployeeID { get; set; }

        /// <summary>受注日（開始）</summary>
        public string OrderDateFrom { get; set; }

        /// <summary>受注日（終了）</summary>
        public string OrderDateTo { get; set; }

        /// <summary>出荷状況</summary>
        public string ShippedStatus { get; set; }

        /// <summary>並べ替えの列のキー（空は既定の並び）</summary>
        public string SortColumn { get; set; }

        /// <summary>並べ替えの方向（true = 降順）</summary>
        public bool SortDescending { get; set; }

        /// <summary>現在ページ</summary>
        public int PageNo { get; set; }
    }
}
