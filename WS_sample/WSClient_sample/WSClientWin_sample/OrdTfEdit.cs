//**********************************************************************************
//* ３層型 サンプル アプリ（受注管理）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：OrdTfEdit
//* クラス日本語名  ：受注詳細（登録・編集。SC-ORD-03）
//*
//* 作成日時        ：2026/12/15
//* 作成者          ：実装役
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/15  実装役            新規作成（テスト先行の Red 用の土台。要素なし。機能は段 4 で作る）
//**********************************************************************************

using System.Windows.Forms;

namespace WSClientWin_sample
{
    /// <summary>
    /// 受注詳細（登録・編集。SC-ORD-03）。<b>土台（要素なし）</b>：窓を開けるだけで、入力欄・明細・ボタン・サーバの呼び出しは持たない。
    /// 一覧の新規登録（EV-ORD-107）・詳細の編集（EV-ORD-202）から、モードと受注 ID を渡して開く。
    /// </summary>
    public class OrdTfEdit : OrdTfBaseForm
    {
        private readonly string mode;
        private readonly int orderId;

        /// <summary>コンストラクタ</summary>
        /// <param name="mode">モード（new＝登録、edit＝編集）</param>
        /// <param name="orderId">受注 ID（編集のみ）</param>
        public OrdTfEdit(string mode, int orderId)
        {
            this.mode = mode;
            this.orderId = orderId;
            this.Name = "OrdTfEdit";
            this.Text = "受注詳細（登録・編集）";
        }

        /// <summary>フォームの初期処理（土台：何もしない）</summary>
        protected override void UOC_FormInit()
        {
            this.Text = "受注詳細（登録・編集）";
        }
    }
}
