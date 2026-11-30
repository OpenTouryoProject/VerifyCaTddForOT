# 受注一覧の送信の止め方の直し（OrdTfSubmitGuard）
[共通の決まり](./cmn-testfirst.md)に従い、作成済みの受注一覧（`SC-ORD-01`）で、日付の形式の違反で送信を止めたときに処理中ダイアログが出たまま消えない不具合を直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 7 回目）。
**新しい画面は作らない。前の回までのテストの期待は変えない（足すだけ）。**

## 作るケース
**ケース2（MVC_Sample_Core）だけ。** ケース1・ケース3 の受注一覧には日付の入力が無い（5 回目の作者判断）ので、この不具合は無い（範囲外）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
人の画面の確認（2026-11-30）で見つかった。受注一覧で、受注日に入力途中の値（年だけ入れた等）を入れて検索すると、項目の直下に「受注日は yyyy/MM/dd の形式で指定してください。」が出た後、約 2 秒で処理中ダイアログ（「処理中です。しばらくお待ち下さい・・・」）が出て、消えない。以後、日付を直して検索しても送信されない。

- 規約：[cmn-framework.md](./cmn-framework.md)「画面共通」の日付の入力に、この回の前に足した：
  「送信を止める画面のscriptの検証は、フレームワークの送信の処理（二重送信の防止・処理中ダイアログの `Fx_OnSubmit`。MVC はフォームの onsubmit に付ける。…）より先に行い、止めたときはそれを呼ばない」。
- 仕様：`VAL-DATE`・`ERR-VALIDATION`、`DEC-CMN-05`（項目単位の検証は項目の直下だけ）、`DEC-ORD-09`。仕様（本文・決定記録）は変えていない。仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。
- 確かめること（段 1 で、テスト仕様に書く）：
  1. 形式の違反で送信を止めたとき、処理中ダイアログが出ない（ダイアログを出すまでの時間〔今の実装で約 2 秒〕を過ぎても）。検索ボタンと、入力欄の Enter の両方。開始・終了の両方。
  2. その後に日付を直して（または空にして）検索すると、送信され、結果が出る（二重送信の防止の印が残っていない）。
  3. 送信を止めない操作（検索の正しい入力・ページ移動・並べ替え）は、今までどおり送信される。二重送信の防止を外していない（`Fx_OnSubmit` を呼ぶ）。
- 作者の画面の確認で見つかった不具合で、前の回までの E2E は、項目の直下の文言を時間の内に確かめるだけだった。**時間を過ぎた後の状態と、その後の操作を確かめるテスト**を足す。
- 同じ形（送信を止める画面のscriptと `Fx_OnSubmit`）が、ケース 2 の受注管理のほかの画面に無いかを段 1 で洗い出す（代行役の見立て：`Fx_OnSubmit` を付けたフォームは受注一覧だけ。編集のフォームには付いていない、出荷ダイアログは `onsubmit="return false;"`）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」、`wwwroot/js/touryo/common.js` の `Fx_OnSubmit`・`Fx_SetProgressDialog`（OpenTouryo の配布物。**直さない**）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース1・3、`common.js`・`_Layout.cshtml` の変更（OpenTouryo の配布物・すべての画面に効く）、二重送信の防止そのものの見直し。

## 期待値の変更
無い見込み（足すだけ）。前の回までのケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
無い見込み（検索だけ）。始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（MVC） | `Views\OrdTf\Index.cshtml`（作成済み）。`wwwroot\js\touryo\common.js`・`_Layout.cshtml` は直さない |
| テストのクラス | E2E は作成済みの `OrdTfScreenTests`（`MVC_Sample_Core\MVC_Sample.E2ETests\`）に足す |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md`（この回の差分） |
| 計画 | `docs/plan/test3-testfirst-OrdTfSubmitGuard-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
