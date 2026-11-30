# 受注管理のメッセージの重なり（OrdTfMessages）・MVC_Sample_Core の仕様の決定

対象：[テスト仕様](./test3-testfirst-OrdTfMessages-mvc-core-tests.md)。仕様：NorthwindDbSampleSpec@2388fa0（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」（6f1d7bd）。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 6 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（`OrdTfController`・`Views\OrdTf\*.cshtml`・`wwwroot\js\app\ordtf-ship.js`：共通メッセージ領域 `#messageArea`・出荷ダイアログの `#shipMessage` の形、複数の業務のエラーの出し方、画面の script の警告の足し引き） | 中 | エラーの表示（`ERR-*`。エラーがエラーのまま・文言が変わらないこと）、入力の検証（`VAL-*`）のメッセージが落ちないこと、状態を変える要求の CSRF 対策を外していないこと |
| すべての画面に効く共通の部分（`_Layout.cshtml`・共通の JS・CSS） | 中〜高 | 直さない範囲（対象の仕様「名前」）。触れていないことを確かめる。親クラス 1・2 を直していないか |
| B層の業務ロジック（`OrdTfBusiness`。共用の `Shared\`） | 高 | 変えない見込み。変えたら：業務エラーの判定（`ErrorFlag`・メッセージ ID・複数のエラーの返し方）。B層のテストを net10.0 → net48 の順に全件流す |

テストのデータ：重なりを作る受注・明細（商品マスタに無い明細・在庫を超える数量・出荷済の受注など）はテストが作って消す。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の `UnitsInStock` の合計 3119、未出荷 21 件（2026-11-30 10:47 に確かめた。SQL Server はコンテナ）。

前の回から引き継ぐこと（[OrdTfRevise の決定のレポート](./test3-testfirst-OrdTfRevise-mvc-core-decisions.md)「終わり 6」）：
- 実装の選び方：警告の優先（在庫超過 → 商品マスタに無い。DEC-ORD-82 (c) の範囲）は、この回の規約（同時に当たるメッセージをすべて出す）で置き換わる。`FillLines` の `markDiscontinued` の流用、`ToSlashDate`・`ParsePageNo` がコントローラの private static であることは、この回で触れるなら計画で扱う。
- 環境：SQL Server はコンテナ。`sqlcmd` は SQL 認証。
- 未コミットの作業を長く残さない：段の承認ごとにコミット・push し、このレポートも区切りごとにコミット・push する。
この回の計画（段 3）で、実装役に計画の設計事項として渡す。

## 仕様の決定

（段 1 の後に書く）

## 終わりの判断

（終わりに書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 段 0・1（テスト仕様） | 11-30 10:47:24 → | 着手の確かめ（DB の件数）10:47:54 → 実装役 10:49〜 |
