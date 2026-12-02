# 受注一覧の 11 回目の決定への追随（OrdTfListCmn15）の仕様の決定

対象：[対象の仕様](./test3-testfirst-OrdTfListCmn15.md)。テスト仕様：[ケース 1（MVC_Sample）](./test3-testfirst-OrdTfListCmn15-mvc-tests.md)・[ケース 3（WebForms_Sample）](./test3-testfirst-OrdTfListCmn15-webforms-tests.md)。ケース 2（MVC_Sample_Core）は段 3・4 だけ（[計画](../plan/test3-testfirst-OrdTfListCmn15-mvc-core.md)）。
仕様：NorthwindDbSampleSpec@40d235c（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 12 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（ケース 1：`MVC_Sample\MVC_Sample\Views\OrdTf\Index.cshtml`・`Controllers\OrdTfController.cs`、ケース 3：`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx(.cs)`。いずれも直す必要があれば。ケース 2：`MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml` の `formnovalidate` への差し替え） | 中 | 入力の検証（ページ番号の空・整数でない値を止める。`DEC-CMN-08`）、共通メッセージ領域の 0 件の知らせ（`DEC-CMN-13`・`15`）、状態を変える要求の CSRF 対策を外していないこと、二重送信の防止（ケース 2 の差し替えで jQuery Validation を通さない送信の範囲） |
| すべての画面に効く共通の部分（`_Layout.cshtml`・`common.js`・マスタ ページ） | 中〜高 | 直さない範囲（対象の仕様「範囲外」）。触れていないことを確かめる。親クラス 1・2 を直していないか |
| B層の業務ロジック（`OrdTfBusiness`。共用の `Shared\`） | 高 | 変えない見込み。変えたら：業務エラーの判定（`ErrorFlag`・メッセージ ID）、検索の条件とページの範囲。B層のテストを net10.0 → net48 の順に全件流す |

期待値の変更：無い見込み（足すだけ・作りの差し替えだけ）。

テストのデータ：書き換えるテストは無い見込み（検索・並べ替え・ページ移動だけ）。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の `UnitsInStock` の合計 3119、未出荷 21 件、受注 ID の最大 11077、`FISSA` の受注 0 件（2026-12-02 22:32 に確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 4 時間。DB を使うほかのテストのプロセスは無し）。

## 前の回から引き継ぐこと（[OrdTfListCase2Catchup の決定のレポート](./test3-testfirst-OrdTfListCase2Catchup-mvc-core-decisions.md)）

- 終わり 3（E2E の揺れ）：前の回に、ケース 2 の編集の画面の 2 件（`保存_登録の後に詳細を再読み込みしても二重登録しない`・`保存_正しい入力は送信され処理中ダイアログが出る("登録")`）がそれぞれ 1 回落ち、単独で流し直して合格した。
  この回は、ケース 2 の全件で編集の画面のテストが揺れたら、待ちを延ばさず、単独で流し直した結果とあわせてこのレポートに書く（実装役・レビュー役への指示にも書く）。
- 終わり 2：ケース 1・3 への `DEC-CMN-15` のケースは、この回で足す（対象の仕様「直す範囲」1）。
- 10 回目からの引き継ぎ（各段の始めにコンテナと件数を確かめる・テストのデータが残っていたら実装役は止まって報告する・実装役とレビュー役が同時にテストを流さない・使用量の上限から戻ったら止まったエージェントを確かめる・30 分進まなければ人に知らせる）は、そのまま続ける。

## 仕様の決定

- ケース 1（段 1）：無し。実装役は「`DEC-CMN-15` で答えが決まり、仕様の決定は要らない」と報告し、レビュー役が分類を確かめた（漏れ無し。`DEC-CMN-14` は日付が `type="text"` のケース 1 に場面が無い。画面の script で止めるかサーバが同じ画面を返すかは実装の決定で、期待にしない）。

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-02 22:32:44 → 22:33 | 手順・前の回のレポートを読む → DB の件数（始めの値どおり）・コンテナ（Up 4 時間）・DB を使うほかのテストのプロセスが無いこと |
| ケース 1 段 0・1（テスト仕様） | 12-02 22:33 → 22:39:45 | 実装役 22:33〜22:36:09（モデル claude-sonnet-5-5。N-8 の 1 メソッド 2 件〔abc・空〕。仕様の決定の候補 0）→ レビュー役 1 回目 22:36〜22:38（承認。低 1〔N-8 の根拠の列に submit-guard.md の確かめること 2・EV-ORD-101 手順 7・DEC-ORD-17 が無い〕）→ 実装役の直し 22:38〜22:38:20 → レビュー役（直しの確かめとセルフレビューの残り 5 件）22:38〜22:39:40（承認。指摘無し。問題なし 5）→ テスト仕様と決定のレポートをコミット |
