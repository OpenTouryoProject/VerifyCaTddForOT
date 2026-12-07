//**********************************************************************************
//* サンプル アプリ・モデル
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfReportViewModel
//* クラス日本語名  ：受注帳票プレビュー（SC-ORD-05）のビュー モデル
//*
//* 作成日時        ：2026/12/07
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/07  実装役            新規作成（EV-ORD-501〜504。OrdTfReportCase13）
//**********************************************************************************

using WSIFType_sample;

namespace MVC_Sample.Models.ViewModels
{
    /// <summary>受注帳票プレビュー（SC-ORD-05）のビュー モデル。表示の書式は OrdTfDetailViewModel の静的メソッドを使う（共通仕様 3・4 節）</summary>
    public class OrdTfReportViewModel
    {
        /// <summary>B層（OrdTfReport）の戻り値（I02〜I14）</summary>
        public OrdTfReturnValue Data { get; set; }

        /// <summary>帳票種別（delivery｜invoice）</summary>
        public string Type { get; set; }

        /// <summary>請求書か</summary>
        public bool IsInvoice
        {
            get { return this.Type == "invoice"; }
        }
    }
}
