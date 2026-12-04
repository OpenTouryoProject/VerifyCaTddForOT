# 計画：配置の確かめの穴とナビゲーションの待ちの片付け・ケース 2 OrdTfLayoutGuard（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：[docs/spec/test3-testfirst-OrdTfLayoutGuard.md](../spec/test3-testfirst-OrdTfLayoutGuard.md)（「直す範囲」1〜3）、テスト仕様：[docs/spec/test3-testfirst-OrdTfLayoutGuard-mvc-core-tests.md](../spec/test3-testfirst-OrdTfLayoutGuard-mvc-core-tests.md)（承認済み。段 2 は 29bbbc3）。規約：[docs/spec/cmn-framework.md](../spec/cmn-framework.md)「画面共通」「MVC」。使うスキル：`opentouryo-test-e2e-web`（ナビゲーションの待ち・テストの流し方）、`opentouryo-layer-p-mvc`（ビュー。変えない見込み）。

## 1. 作るもの：**変えるコードは無い**

段 2 で、足した確かめ（C-I・C-D・C-E・C-S・C-R）が HEAD の実装で**最初から通った**。今の作りが規約「画面共通」（メインボタンはコンテンツのフッタ部に 5 つ。ダイアログはダイアログのフッタ部に 5 つ）を満たしている（`Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`・`Report.cshtml` が `@section FooterButtonsSection` に `#btnMain1`〜`#btnMain5` を置き、`_Layout.cshtml` の `#footer-buttons` が描画する。`Ship.cshtml` は `#shipDialog` の中に `#shipMain1`〜`#shipMain5` を置く）。ナビゲーションの待ちは、テスト側の準備の 1 行（段 2 で足した）で、作りの問題ではない。文書の順の補助メソッドはケース 2 に無い（テスト仕様 2 章）。

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\`（P層・ビュー・設定）、B層・SQL・`Shared\` | **変えない** |
| テスト（`MVC_Sample_Core\MVC_Sample.E2ETests\`） | 変えない（段 2 で承認済み） |

- 壊す確かめ（9 通り）は段 2 で済み（テスト仕様 9 章）。ビューは壊した後に元へ戻してあり、`git status` で未変更を確かめてある。

## 2. 設計事項（`opentouryo-app-design` の漏れ防止）

変更が無いので、新しく決めることは無い。レイヤ分割・例外・トランザクション・データアクセス・セッション・セキュリティ・設定・親クラスは、前の回のまま。

## 3. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、動いているテストのプロセス（iisexpress・testhost・dotnet test・vstest・`dotnet run` のアプリ。このリポジトリの外のものも）を確かめる。
2. ビュー・P層は変えないので、Web のビルドの確認は要らない（`dotnet run` が起動のときにビルドする。`git status` で、`MVC_Sample_Core\MVC_Sample\` に変更が無いことを確かめる）。
3. E2E の全件を、クラスで分けて（`OrdTfDetailScreenTests` 29 件・`OrdTfScreenTests` 106 件・`OrdTfEditScreenTests` 75 件・`OrdTfShipScreenTests` 51 件・`OrdTfReportScreenTests` 21 件。合計 282 テストケース）、trx 付きで、途中で止めずに流す。全件が合格することを確かめる。揺れ（時間切れ）が出たら、待ちを延ばさず単独で流し直し、時刻と重なっていたプロセスを書く。
4. 終わりに、Northwind2 の件数（始めと同じ）と、テストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 4. 仮・未決

なし（仕様の決定は無い。テスト仕様 7 章）。
