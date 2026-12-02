# 受注一覧の 12 回目の申し送りの片付け（OrdTfListGuardGaps）の仕様の決定

対象：[対象の仕様](./test3-testfirst-OrdTfListGuardGaps.md)。ケース 3（WebForms_Sample）は段 3・4 だけ（[計画](../plan/test3-testfirst-OrdTfListGuardGaps-webforms.md)）。ケース 2（MVC_Sample_Core）は段 1〜4（[テスト仕様](./test3-testfirst-OrdTfListGuardGaps-mvc-core-tests.md)・[計画](../plan/test3-testfirst-OrdTfListGuardGaps-mvc-core.md)）。
仕様：NorthwindDbSampleSpec@40d235c（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 13 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面のテスト（ケース 3：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` の `[Basis]`、ケース 2：`MVC_Sample_Core` の受注一覧の E2E のクラスへのケースの追加） | 中 | 入力の検証（5 桁の年が残っても直前の条件で移る。`DEC-CMN-08`・`12`）、二重送信の防止（`formnovalidate` の範囲）。ケース 3 は期待を変えず根拠の表記だけを直す（`Expectation-Change:`） |
| P層の画面・共通の部分・B層（`Index.cshtml`・`OrdTf.aspx`・`common.js`・`_Layout.cshtml`・マスタ ページ・`Shared\`） | 中〜高（共通）・高（B層） | 変えない見込み（対象の仕様「範囲外」）。触れていないことを確かめる。親クラス 1・2 を直していないか |

期待値の変更：ケース 3 の `[Basis]` 3 か所（根拠の表記だけ。期待は変えない）。ケース 2 は足すだけ。

テストのデータ：書き換えるテストは無い見込み（検索・並べ替え・ページ移動だけ）。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の `UnitsInStock` の合計 3119、未出荷 21 件、受注 ID の最大 11077、`FISSA` の受注 0 件（2026-12-03 02:51 に確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 30 分〔02:20 に、ほかの作業が作り直した。下の「時間」〕。DB を使うほかのテストのプロセスは無し）。

## 前の回から引き継ぐこと（[OrdTfListCmn15 の決定のレポート](./test3-testfirst-OrdTfListCmn15-decisions.md)）

- 終わり 4：ケース 3 の S-3・S-4・S-5 の `[Basis]` をテスト仕様の根拠の列に合わせる（この回のケース 3）。
- 終わり 2：ケース 2 の先頭・前へ・末尾を 5 桁の年のケースで守る（この回のケース 2）。
- 終わり 3（E2E の揺れ）：ケース 3 で、組の最初のテストのログインの待ちが時間切れで落ちた（2 回）。この回は、各段の始めにテストのプロセスが残っていないことを確かめる（手順に足された）。揺れたら、待ちを延ばさず、単独で流し直した結果とあわせてこのレポートに書く。レビュー役・実装役は trx を付けて流す。
- 10 回目からの引き継ぎ（各段の始めにコンテナと件数を確かめる・テストのデータが残っていたら実装役は止まって報告する・実装役とレビュー役が同時にテストを流さない・使用量の上限から戻ったら止まったエージェントを確かめる・30 分進まなければ人に知らせる）は、そのまま続ける。

## 仕様の決定

（段 1 の後に書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-03 02:18:39 → 02:51 | 手順・取り決め・対象の仕様を読む → テストのプロセスを確かめる：ほかのセッションの E2E（iisexpress PID 22240〔`applicationhost_MVC_Sample__net48_.config` `/site:E2E`〕、親 powershell PID 16256 `ExternalLoginE2E.ps1`。02:18:44 起動）が残っていた → 人に上げて止まる（02:19:09。代行しないもの）→ 答え 02:50:56 → プロセスが無いこと・コンテナ（Up 30 分）・件数（始めの値どおり）を確かめた |

人の判断・対応の待ち：
- ほかのセッションのテストのプロセス：12-03 02:19:09 → 02:50:56（約 32 分）。人が 02:39 に確かめた時点で PID 22240・16256 はどちらも終わっていた。あわせて人から：02:20 に、ほかの作業が SQL Server のコンテナを作り直し、Northwind2 が消えた。代行役が 02:35 ごろに `cmn-framework.md` の手順で作り直し、件数は始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077）。司令役も 02:51 に同じ値を確かめた。
