# 受注帳票プレビュー・ケース 1・3（OrdTfReportCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 に受注帳票プレビュー（`SC-ORD-05`）を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 23 回目）。
ケース 2 は 4 回目（[OrdTfReport](./test3-testfirst-OrdTfReport.md)）で作り、その後の回で直した。ケース 1・3 は受注一覧・受注詳細（照会・削除・登録・編集）・出荷ダイアログがある。この回で、3 ケースとも受注管理の画面（`SC-ORD-01`〜`05`）がそろう。

## 作るケース
**ケース1（MVC_Sample・net48）→ ケース3（WebForms_Sample・net48）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。ケース 2 は直さない。
B層は変えない見込み（`OrdTfReport` は `Shared\` の `OrdTfBusiness` に作成済み。発行日は引数 `IssueDate`〔null は当日〕）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた：ケース 1・3 には、帳票の画面（ケース 1 の `Views\OrdTf\` は Index・Detail・Edit・Ship だけ、ケース 3 の `Aspx\OrdTf\` は OrdTf・OrdTfDetail・OrdTfEdit・OrdTfShip だけ）も、詳細の「納品書」「請求書」（`SC-ORD-02-B04`・`B05`）も無い。ケース 2 は作成済み（`Views\OrdTf\Report.cshtml`・`wwwroot\js\app\ordtf-report.js`、E2E `OrdTfReportScreenTests`）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。
- 画面：`SC-ORD-05`（`I01`〜`I14`、`B01`・`B02`）。`SC-ORD-02` に `B04`（納品書）・`B05`（請求書）を足す。
- イベント：`EV-ORD-501`（ページ読み込み。納品書・請求書の両方。`ERR-NOTFOUND` を含む）・`EV-ORD-502`（帳票種別の切替。DB を読み直さない）・`EV-ORD-503`（印刷。操作用の要素とヘッダ・メニューを印刷の対象から除き、ブラウザの印刷機能を呼ぶ）・`EV-ORD-504`（受注詳細への復帰）・`EV-ORD-204`（受注詳細の「納品書」「請求書」から、帳票種別を渡して遷移）。
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、帳票・その呼び出し元（詳細の `B04`・`B05`）に当たるもの（DEC-ORD-64〜70 と、ケース 2 の 4 回目の後に決まったものを含む）。段 1 で洗い出し、当たらないものは理由をテスト仕様に書く。ケース 2 の 4 回目の決定のレポート（`test3-testfirst-OrdTfReport-mvc-core-decisions.md`）の決定のうち、決定記録に入らなかったもの（印刷をメインボタンに含めるかなど、規約の適用）は、このケースでも同じ読みにするかを段 1 で確かめる。
- これまでの回で 3 ケースに入れた、画面をまたぐ扱い（一覧へ戻るときのメッセージ・古いメッセージが残らないこと・保持された一覧状態など）は、帳票の `ERR-NOTFOUND`（DEC-ORD-70）と詳細との行き来にも当てる。当て方は段 1 で洗い出す。
- 支払期限（`I14`）は当日に依存する。E2E で境界（月の日数・年またぎ・うるう年）を確かめる必要は無い（B層のテストで確かめ済み）。E2E は当日を基準に期待を起こす。
- 印刷（`EV-ORD-503`）：
  - ケース 1・3 とも、印刷の対象から除くのは画面の中で行う（共通のレイアウト・マスタ ページ・共通の CSS は変えない）。できない作りなら、規約の適用として決定のレポートに上げる。
  - ブラウザの印刷のダイアログは開かずに、印刷を呼んだことと、印刷の媒体での表示を確かめる（スキル `opentouryo-test-e2e-web`）。
- 種別の切替（`EV-ORD-502`）：ケース 3 で、サーバへ要求を出さずに切り替える作りにするか（ポストバックにするなら「DB を読み直さない」をどう守るか）を、計画で決める。仕様と Web Forms の作りが合わないときは、規約の適用として決定のレポートに上げる。
- 画面の出力：DB から来る文字列は、エンコードして出す（共通のレビューの観点の段 4）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（金額の再計算）、`LLD/TableSchema/Orders.md` の業務ルール（`OD-T4`）、`HLD/Common.md`（1 節の帳票は同期処理、3 節の金額の算出式、4 節、5〜7 節の `PRE-*`・`ERR-*`）、`HLD/UI_FlowList.md`、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
- **テストの期待はケース 2 の実装ではなく、仕様と規約から起こす**。ケース 2 のテスト仕様（`test3-testfirst-OrdTfReport-mvc-core-tests.md` と、その後に帳票を直した回のテスト仕様）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ほかのモジュールの帳票（`SC-SUP-05` など）。ブラウザの印刷のダイアログそのものの操作。ケース 2 の変更、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。21・22 回目の要レビュー（運ぶ行の見分け方・仕掛けの写し）と、ケース 3 の一覧のクラスの揺れ（22 回目の終わり 2）は、この回では扱わない（受注管理を終えた後の、3 ケースをまとめた片付けで扱う）。

## 期待値の変更
無い見込み（足すだけ）。詳細にボタンを足すので、既存のケースの期待（ボタンの数・配置の確かめ・レイアウトの確かめなど）が変わるなら、`Expectation-Change:` を付けて突き合わせ役に通す。段 1 で、足すボタンに触れる既存の期待を洗い出す。

## データを書き換えるテスト
- この回の画面は DB を書き換えない（`EV-ORD-501` 手順 8）。テストが期待を決めるための受注・明細・商品（と顧客・担当者・配送業者）を作るときは、**テストが自分で作り、後片付けで消す**。既存の行は書き換えない。作った行は、テストが落ちても後片付けで消す。
- 既存の E2E（出荷・編集など）は DB を書き換えるので、全件の流しでは今までどおり。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` にアクションを足す。ビューは `Views\OrdTf\Report.cshtml` |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfReport.aspx`・`.aspx.cs` |
| テストのクラス | E2E `OrdTfReportScreenTests`（`MVC_Sample\MVC_Sample.E2ETests\`・`WebForms_Sample\WebForms_Sample.E2ETests\`）。詳細に足すケースは作成済みのクラスに |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfReportCase13-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3） |
| 計画 | `docs/plan/test3-testfirst-OrdTfReportCase13-mvc.md`・`-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfReportCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
