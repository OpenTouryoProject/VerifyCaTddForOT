//**********************************************************************************
//* サンプル アプリ・ＵＩ層
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfDetail
//* クラス日本語名  ：受注詳細（SC-ORD-02）の画面コード
//*
//* 作成日時        ：2026/12/04
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/04  実装役            新規作成（OrdTfDetailCase13 段 2：開ける最小の土台）
//**********************************************************************************

using Touryo.Infrastructure.Business.Presentation;

namespace WebForms_Sample.Aspx.OrdTf
{
    /// <summary>受注詳細（SC-ORD-02）の画面コード（段 2：要素の無い土台）</summary>
    public partial class OrdTfDetail : MyBaseController
    {
        /// <summary>Page LoadのUOCメソッド（個別：初回Load）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit()
        {
        }

        /// <summary>Page LoadのUOCメソッド（個別：ポストバック）</summary>
        /// <remarks>実装必須</remarks>
        protected override void UOC_FormInit_PostBack()
        {
        }
    }
}
