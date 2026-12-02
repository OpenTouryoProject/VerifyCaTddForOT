# 計画：受注一覧の 13 回目 OrdTfListGuardGaps・ケース 2（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：[docs/spec/test3-testfirst-OrdTfListGuardGaps.md](../spec/test3-testfirst-OrdTfListGuardGaps.md)「直す範囲」2、テスト仕様：[docs/spec/test3-testfirst-OrdTfListGuardGaps-mvc-core-tests.md](../spec/test3-testfirst-OrdTfListGuardGaps-mvc-core-tests.md)（NorthwindDbSampleSpec@40d235c）。

## 1. 直す点

**無い。実装のファイルに差分を出さない。** 足したケースは G-1（先頭・前へ・末尾を 5 桁の年が残った状態で押す。3 件）だけで、段 2 で HEAD の実装に対して最初から通った（合格 3。壊す確かめは 3 通りで、テスト仕様 4 節「段 2 の結果」）。

HEAD の作りが G-1 を満たす箇所：

| G-1 の期待 | 満たす箇所 |
| --- | --- |
| 先頭・前へ・末尾が 5 桁の年の残った入力欄でも直前の検索条件で移る | `MVC_Sample\Views\OrdTf\Index.cshtml` の `#btnPageFirst`・`#btnPagePrev`・`#btnPageLast`（178・179・183 行）に `formnovalidate` が付いている（jQuery Validation に止められない）。移動の要求（`Move`）は保持した条件（`P*` の hidden）で検索する |
| 前の検索のエラーが消える・入力欄は 12345-01-02 のまま | `Move` が要求ごとにモデルを作り直し、`Messages` を作り直す（検証エラーを持ち越さない）。日付の入力欄はブラウザが `value` に保つ |
| エラーの直後は直前の表示のまま（DEC-ORD-03） | 検索の送信の受け口（198〜211 行）が、5 桁の年を `#OrderDateFromError` に出して送信を止める（要求は出ない） |
| 処理中ダイアログが残らない | 受け口が、止めないときだけ `Fx_OnSubmit` を呼ぶ。止めたときは呼ばない |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml`・`Controllers\OrdTfController.cs` | 変えない |
| B層・SQL・`Shared\`・`_Layout.cshtml`・`common.js`・`appsettings.json`・親クラス 1・2 | 変えない（B層のテストは流さない） |
| テスト（`MVC_Sample.E2ETests\`） | 段 4 では変えない（段 2 で承認・コミット済み） |

- **実装の決定**：無い（作りを変えない）。ファイルヘッダの履歴表も、変えないので足さない。

## 3. 使用スキル
`opentouryo-test-e2e-web`（E2E の流し方）、`opentouryo-layer-p-mvc`（読むだけ）。設計事項（`opentouryo-app-design`）は、P層・B層・D層・例外・トランザクション・設定のどれも変えないので、該当なし。

## 4. 手順
1. 始めに Northwind2 の件数を確かめる（`sqlcmd`。受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119〔`ProductID <= 77`〕・未出荷 21・受注 ID の最大 11077）。変わっていたら消さずに止まって報告する。テストのプロセス（iisexpress・testhost・vstest）が残っていたら止まって報告する（ほかのセッションの dotnet は、重なった時刻を報告に書く）。
2. E2E を組む（`dotnet build`）。
3. E2E を全件、テストのクラスごとに流す：`dotnet test MVC_Sample.E2ETests.csproj --no-build --filter "FullyQualifiedName~.<クラス>" --logger "trx;LogFileName=<クラス>.trx" --results-directory <リポジトリの外の一時フォルダ>`（5 クラス。時間の上限で止めない。揺れは待ちを延ばさず、単独で流し直した結果を書く）。
4. 終わりに、同じ件数を確かめる（始めの値と同じ）。
5. 実装のファイルに差分が無いことを `git status`・`git diff` で確かめる。コミットはしない。
