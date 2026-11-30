//**********************************************************************************
//* サンプル アプリ・モデル
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfMessageRow
//* クラス日本語名  ：共通メッセージ領域の 1 行（種類と文言）
//*
//* 作成日時        ：2026/11/30
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/11/30  実装役            新規作成（受注管理のメッセージの重なり。同時に当たるメッセージをすべて出す）
//**********************************************************************************

namespace MVC_Sample.Models.ViewModels
{
    /// <summary>共通メッセージ領域の 1 件のメッセージ（1 件 1 行。種類は行ごとの class で区別する）</summary>
    public class OrdTfMessageRow
    {
        /// <summary>種類の class：エラー</summary>
        public const string ClassError = "text-danger";

        /// <summary>種類の class：警告</summary>
        public const string ClassWarning = "text-warning";

        /// <summary>種類の class：情報</summary>
        public const string ClassInfo = "text-info";

        /// <summary>種類の class（text-danger・text-warning・text-info）</summary>
        public string Css { get; set; }

        /// <summary>メッセージの文言（1 件だけ）</summary>
        public string Text { get; set; }

        /// <summary>エラーの行</summary>
        public static OrdTfMessageRow Error(string text) { return new OrdTfMessageRow { Css = ClassError, Text = text }; }

        /// <summary>警告の行</summary>
        public static OrdTfMessageRow Warning(string text) { return new OrdTfMessageRow { Css = ClassWarning, Text = text }; }

        /// <summary>情報の行</summary>
        public static OrdTfMessageRow Info(string text) { return new OrdTfMessageRow { Css = ClassInfo, Text = text }; }

        /// <summary>種類の順位（エラー 0・警告 1・情報 2）</summary>
        public int Rank
        {
            get { return Css == ClassError ? 0 : (Css == ClassWarning ? 1 : 2); }
        }
    }
}
