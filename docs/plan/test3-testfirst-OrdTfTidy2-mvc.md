# 計画：受注管理の後の回の候補を片付ける 2・ケース 1 OrdTfTidy2（MVC_Sample ＝ net48 ASP.NET MVC 5。A だけ）

仕様：NorthwindDbSampleSpec@afa8439（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy2-mvc-tests.md](../spec/test3-testfirst-OrdTfTidy2-mvc-tests.md)（`TD-1`）。
B 層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2・テストは変えない。

## 1. 直すもの

**作りは変えない**。`DEC-ORD-102`（出荷済で保存が止まり〔`DEC-ORD-101`〕受注詳細へ戻したが受注が消えていたときは、一覧に `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない）は、今の作りと同じである。

| # | 今（段 2 で確かめ済み） | 直す |
| --- | --- | --- |
| A | `OrdTfController.Detail` の `ERR-NOTFOUND` の分岐は、運んだ行のうち情報の行と `ERR-CONFLICT` だけを一覧へ移し、出荷済のエラーは移さない。`TD-1` は最初から通り、壊す確かめ 4 つ（仕掛けを外す・出荷済の行を移す・運んだ行を次の画面へ残す・`ERR-NOTFOUND` の行を出さない）で期待どおりの理由で落ちた | 変えない |

## 2. 対象と実装の決定

| 対象 | 扱い |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | 変えない |
| テスト（`OrdTfEditScreenTests.cs` の `TD-1`）・ビュー・B層 | 変えない（段 4 はテストを編集しない） |

- 実装の決定：無し（作りを変えないため）。

## 3. 27 回目の計画への追記（古い計画は書き換えない）

[27 回目のケース 1 の計画](./test3-testfirst-OrdTfTidy-mvc.md)の 2 章は、出荷済の行を詳細の `ERR-NOTFOUND` で一覧へ移さない根拠を `DEC-ORD-95` のように書いている。`DEC-ORD-95` は詳細の「編集」の経路の決定で、`DEC-ORD-101` の経路は名指しされていなかった。この経路の根拠は **`DEC-ORD-102`**（NorthwindDbSampleSpec@afa8439）である（`DEC-ORD-94` (ii)・`95` と同じ理由）。古い計画は書き換えない。

## 4. 使用スキル・設計事項
`opentouryo-test-e2e-web`（E2E の流し方）、`opentouryo-test-layer-b`（B 層のテストの流し方）。作りは変えないので、実装のスキルは使わない。

## 5. 手順（段 4）
1. E2E のプロジェクトを MSBuild で組む（Web は変えていないので組み直し不要。壊す確かめの後に戻して組み直し済み）。
2. E2E の全件を、クラスごと（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）に、**1 クラスずつ別のコマンド**で流す。起動の前の確かめ（テストのプロセスが無いこと）は別のコマンドで行う。
3. B 層のテストを 1 回だけ流す：net48（`MVC_Sample\MVC_Sample.Tests`。MSBuild で組み、`dotnet test --no-build`）と net10（`MVC_Sample_Core\MVC_Sample.Tests`。`dotnet test`）。
4. 件数（`scripts/db-counts.ps1`）を前後に確かめる。`git status` で、変えたのがテスト仕様・計画・`TD-1` の追加だけであることを確かめる。
