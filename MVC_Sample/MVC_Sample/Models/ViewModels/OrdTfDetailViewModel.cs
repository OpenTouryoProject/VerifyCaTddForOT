//**********************************************************************************
//* サンプル アプリ・モデル
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfDetailViewModel
//* クラス日本語名  ：受注詳細・照会（SC-ORD-02）のビュー モデル
//*
//* 作成日時        ：2026/12/04
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/04  実装役            新規作成（EV-ORD-201・203。OrdTfDetailCase13）
//**********************************************************************************

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using WSIFType_sample;

namespace MVC_Sample.Models.ViewModels
{
    /// <summary>受注詳細・照会（SC-ORD-02）のビュー モデル。表示の書式（共通仕様 3・4 節）も持つ</summary>
    public class OrdTfDetailViewModel
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>B層（OrdTfDetail）の戻り値（I01〜I20・RowVersion・CanEdit）</summary>
        public OrdTfReturnValue Data { get; set; }

        /// <summary>共通メッセージ領域の行（サーバが出した行。商品マスタに無い明細の警告は Rows で足す）</summary>
        public List<OrdTfMessageRow> Messages { get; set; }

        /// <summary>コンストラクタ</summary>
        public OrdTfDetailViewModel()
        {
            this.Messages = new List<OrdTfMessageRow>();
        }

        /// <summary>
        /// 共通メッセージ領域に出す行。商品マスタに無い商品の明細があれば警告（DEC-ORD-73）を足し、
        /// 同じ文言は重ねず、種類の順（エラー → 警告 → 情報。同じ種類の中は入力順）に並べる（規約「画面共通」）
        /// </summary>
        public List<OrdTfMessageRow> Rows
        {
            get
            {
                List<OrdTfMessageRow> rows = new List<OrdTfMessageRow>(this.Messages);
                if (this.Data != null && this.Data.Lines.Any(l => l.MissingProduct))
                {
                    rows.Add(OrdTfMessageRow.Warning("商品マスタに無い商品の明細があります。"));
                }
                return rows.GroupBy(r => r.Css + "|" + r.Text).Select(g => g.First()).OrderBy(r => r.Rank).ToList();
            }
        }

        /// <summary>日付 yyyy/MM/dd（NULL は空）</summary>
        public static string Date(DateTime? v)
        {
            return v.HasValue ? v.Value.ToString("yyyy/MM/dd", Inv) : "";
        }

        /// <summary>金額（千区切り・小数 2 桁。小数第 3 位を四捨五入。NULL は空）</summary>
        public static string Money(decimal? v)
        {
            return v.HasValue ? Math.Round(v.Value, 2, MidpointRounding.AwayFromZero).ToString("#,##0.00", Inv) : "";
        }

        /// <summary>割引率の百分率（0.15 → 15%。端数があれば小数で 12.5%。DEC-ORD-25）</summary>
        public static string Percent(decimal v)
        {
            return (v * 100m).ToString("0.##", Inv) + "%";
        }

        /// <summary>在庫（整数。NULL は空）</summary>
        public static string Stock(int? v)
        {
            return v.HasValue ? v.Value.ToString(Inv) : "";
        }
    }
}
