# 計画：受注詳細の 14 回目の申し送りの片付け・ケース 1 OrdTfDetailFollowup（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5。ボタンの配置の確かめ）

仕様：[docs/spec/test3-testfirst-OrdTfDetailFollowup.md](../spec/test3-testfirst-OrdTfDetailFollowup.md)（「直す範囲」1）、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailFollowup-mvc-tests.md](../spec/test3-testfirst-OrdTfDetailFollowup-mvc-tests.md)（承認済み。段 2 は d71a025）。規約：[docs/spec/cmn-framework.md](../spec/cmn-framework.md)「画面共通」「MVC」。使うスキル：`opentouryo-test-e2e-web`（テストの流し方）、`opentouryo-layer-p-mvc`（ビュー。変えない見込み）。

## 1. 作るもの：**変えるコードは無い**

段 2 で、足した確かめ（A-1〜A-4・B-1〜B-3）が HEAD の実装で**最初から通った**。今の作りが画面定義書の配置（`SC-ORD-02-B01`＝明細一覧より前、`SC-ORD-02-B06`＝明細一覧より後、`SC-ORD-01-B03`＝一覧より前）を満たしている。

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\`（P層・ビュー・設定）、B層・SQL・`Shared\` | **変えない**（`Detail.cshtml` の `#btnEdit` は `#detailList` の前、`#btnBack` は後。`Index.cshtml` の `#btnNew` は `#orderList` の前。いずれも既にそうなっている） |
| テスト（`MVC_Sample.E2ETests\`） | 変えない（段 2 で承認済み） |

- 壊す確かめ（8 通り）は段 2 で済み（テスト仕様 9 章）。ビューは壊した後に元へ戻してあり、`git status` で未変更を確かめてある。

## 2. 設計事項（`opentouryo-app-design` の漏れ防止）

変更が無いので、新しく決めることは無い。レイヤ分割・例外・トランザクション・データアクセス・セッション・セキュリティ・設定・親クラスは、14 回目（`docs/plan/test3-testfirst-OrdTfDetailCase13-mvc.md`）のまま。出力のエンコード（レビューの観点の段 4）は、この回で触るビューの出力（`@d.…`）が Razor の HTML エンコードを通るままで、変わらない。

## 3. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、ポート 8090 の未使用・テストのプロセスが無いことを確かめる（確かめた：830・2155・91・77・3119・21・11077、8090 は未使用、`iisexpress`・`testhost` 無し）。
2. ビュー・P層は変えないので、ビルド（msbuild）と `aspnet_compiler` は要らない（`git status` で、`MVC_Sample\MVC_Sample\` に変更が無いことを確かめる）。
3. E2E の全件を、クラスで分けて（`OrdTfDetailScreenTests` 31 件・`OrdTfScreenTests` 85 件。合計 116 テストケース）、trx 付きで、途中で止めずに流す。全件が合格すること。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。
4. 終わりに、Northwind2 の件数（始めと同じ）と、8090 の未使用・テストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 4. 仮・未決

なし（仕様の決定は無い。テスト仕様 6 章）。
