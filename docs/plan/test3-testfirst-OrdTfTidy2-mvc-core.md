# 計画：受注管理の後の回の候補を片付ける 2・ケース 2 OrdTfTidy2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC。A だけ）

仕様：NorthwindDbSampleSpec@afa8439（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy2-mvc-core-tests.md](../spec/test3-testfirst-OrdTfTidy2-mvc-core-tests.md)（`TD-1`）。
B 層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2・テストは変えない。

## 1. 直すもの

**作りは変えない**。`DEC-ORD-102`（出荷済で保存が止まり〔`DEC-ORD-100`〕受注詳細へ戻したが〔`DEC-ORD-101`〕受注が消えていたときは、一覧に `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない）は、今の作りと同じである。

| # | 今（段 2 で確かめ済み） | 直す |
| --- | --- | --- |
| A | `OrdTfController.Detail` の `ERR-NOTFOUND` の分岐は、運んだ行（`TempDetailMessage`）のうち情報の行と `ERR-CONFLICT` だけを `TempMessage` へ移し、`TempData.Remove(TempDetailMessage)` で残りを捨てて、`BackWithMessage(rv.ErrorMessage, true)` で一覧へ戻す。出荷済のエラーは移さない。`TD-1` は最初から通り、壊す確かめ 4 つ（仕掛けを外す・出荷済の行を移す・運んだ行を次の画面へ残す・`ERR-NOTFOUND` の行を出さない）で期待どおりの理由で落ちた（テスト仕様 9.1） | 変えない |

## 2. 対象と実装の決定

| 対象 | 扱い |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` | 変えない |
| テスト（`OrdTfEditScreenTests.cs` の `TD-1`）・ビュー・B層 | 変えない（段 4 はテストを編集しない） |

- 実装の決定：無し（作りを変えないため）。

## 3. 古い計画への追記（古い計画は書き換えない）

[27 回目のケース 2 の計画](./test3-testfirst-OrdTfTidy-mvc-core.md)の 2 章は、出荷済の行を詳細の `ERR-NOTFOUND` で一覧へ移さない根拠を `DEC-ORD-95` のように書いている。`DEC-ORD-95` は詳細の「編集」の経路の決定で、`DEC-ORD-101` の経路は名指しされていなかった。この経路の根拠は **`DEC-ORD-102`**（NorthwindDbSampleSpec@afa8439）である（`DEC-ORD-94` (ii)・`95` と同じ理由）。古い計画は書き換えない（ケース 1 の計画 [OrdTfTidy2-mvc](./test3-testfirst-OrdTfTidy2-mvc.md) の 3 章と同じ扱い）。

## 4. 使用スキル・設計事項
`opentouryo-test-e2e-web`（E2E の流し方）。作りは変えないので、実装のスキルは使わない。

## 5. 手順（段 4）
1. Web は変えていない（段 2 の壊す確かめの後に戻して組み直し済み）。E2E を `dotnet build` で組む。
2. E2E の全件を、クラスごと（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）に、**1 クラスずつ別の前面のコマンド**で流す（10 分を超えそうなクラスは `--filter` で分ける）。起動の前の確かめ（テストと外の E2E のプロセスが無いこと。Core の E2E が起こす `dotnet` と MSBuild の常駐ノードは区別して読む）は別のコマンドで行い、外の E2E が動いていたら流さずに返す。出力は一時ファイルにすべて残す。
3. 件数（`scripts/db-counts.ps1`）を各クラスの前後に確かめる。B層のテストは、この回はケース 1 で net10 を流したので流さない（B層は変えていない）。
4. `git status` で、変えたのがテスト仕様・計画・`TD-1` だけであることを確かめる。
