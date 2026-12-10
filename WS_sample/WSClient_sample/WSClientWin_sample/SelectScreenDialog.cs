//**********************************************************************************
//* ３層型 サンプル アプリ（受注一覧）
//**********************************************************************************

//**********************************************************************************
//* クラス名        ：SelectScreenDialog
//* クラス日本語名  ：初期画面の選択ダイアログ
//*
//* 作成日時        ：2026/12/10
//* 作成者          ：段 2 の Red の土台
//* 更新履歴        ：
//*
//*  日時        更新者            内容
//*  ----------  ----------------  -------------------------------------------------
//*  2026/12/10  段 2              新規（Red の土台。要素なし。段 4 で実装する）
//**********************************************************************************

using System;
using System.Windows.Forms;

namespace WSClientWin_sample
{
    /// <summary>初期画面の選択ダイアログ（Program.cs がログインの後に表示する）</summary>
    public class SelectScreenDialog : Form
    {
        /// <summary>選ばれた画面</summary>
        public enum Choice { None, OrdTfList, Form1 }

        /// <summary>選ばれた画面</summary>
        public Choice Selected = Choice.None;

        /// <summary>コンストラクタ</summary>
        public SelectScreenDialog()
        {
            this.Name = "SelectScreenDialog";
            this.Text = "画面の選択";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new System.Drawing.Size(300, 120);

            Button btnOrdTf = new Button();
            btnOrdTf.Name = "btnSelectOrdTf";
            btnOrdTf.Text = "受注一覧";
            btnOrdTf.SetBounds(20, 20, 120, 40);
            btnOrdTf.Click += delegate { this.Selected = Choice.OrdTfList; this.Close(); };
            this.Controls.Add(btnOrdTf);

            Button btnForm1 = new Button();
            btnForm1.Name = "btnSelectForm1";
            btnForm1.Text = "サンプル画面";
            btnForm1.SetBounds(160, 20, 120, 40);
            btnForm1.Click += delegate { this.Selected = Choice.Form1; this.Close(); };
            this.Controls.Add(btnForm1);
        }
    }
}
