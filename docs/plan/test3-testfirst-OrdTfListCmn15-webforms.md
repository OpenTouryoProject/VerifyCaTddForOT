# 計画：受注一覧の 11 回目の決定への追随・ケース 3 OrdTfListCmn15（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfListCmn15.md](../spec/test3-testfirst-OrdTfListCmn15.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfListCmn15-webforms-tests.md](../spec/test3-testfirst-OrdTfListCmn15-webforms-tests.md)（NorthwindDbSampleSpec@40d235c）。

## 1. 直す点

**無い。実装のファイルに差分を出さない。** 足したケースは N-8（`DEC-CMN-15`。0 件で空・整数でない値を Enter しても 0 件の知らせを残す）だけで、段 2 で HEAD の実装に対して最初から通った（2 件合格。壊す確かめは 5 通りで、テスト仕様 6 章）。

HEAD の作りが N-8 を満たす箇所：

| N-8 の期待 | 満たす箇所 |
| --- | --- |
| 0 件の知らせ（情報 1 行）・「全 0 件」・「1 / 1 ページ」が残る | `Aspx\OrdTf\OrdTf.aspx` の `cphFooterScripts` の `#pageNo` の keydown が、空・整数でない値（`!/^-?[0-9]+$/.test(box.value)`）のとき `return` するだけで `go.click()` を呼ばない。ポストバックが無く、前の応答の `#messageArea`（コードビハインドが `InnerHtml` に出した行）・`#totalCount`・`#pageInfo` に触れない |
| `#pageNo` = 1 | 同じ分岐で `box.value = box.getAttribute('data-current')`（0 件のとき、サーバの描画は `ShowList` が `pageNo.Text`・`data-current` に `1` を出す〔`OrdTf.aspx.cs`〕） |
| 処理中ダイアログが残らない | 止める分岐で `Fx_OnSubmit` を呼ばない（`app.config` の `FxDoubleTransmissionCheck` は `on`。基底クラスが付けるフォームの onSubmit の `Fx_OnSubmit` は、`go.click()` の送信のときだけ動く） |
| その後の操作（L の検索）が送れる | 送信済みの印が付かないので、次の送信が通る |

サーバ側（`UOC_btnPageGo_Click` → `MovePage(…, true)` → `ShowList`）も、0 件のとき `AddMessage(false, MsgNone)` が 0 件の知らせを作り直すので、止めずに送る作りでも通る（テスト仕様 6 章の B4・B5）。

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs` | 変えない |
| B層・SQL・`Shared\`・マスタページ（`footerScreen.master`）・`common.js`・`Web.config`・`app.config`・親クラス 1・2 | 変えない（B層のテストは流さない） |
| テスト（`WebForms_Sample.E2ETests\`） | 段 4 では変えない |

- **実装の決定**：無い（作りを変えない）。ファイルヘッダの履歴表も、変えないので足さない。

## 3. 使用スキル

`opentouryo-test-e2e-web`（E2E の流し方）、`opentouryo-layer-p-webforms-event`・`opentouryo-layer-p-webforms-screen`（読むだけ）。設計事項（`opentouryo-app-design`）は、P層・B層・D層・例外・トランザクション・設定のどれも変えないので、該当なし。

## 4. 手順

1. 始めに Northwind2 の件数を確かめる（`sqlcmd`。受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119〔`ProductID <= 77`〕・未出荷 21・受注 ID の最大 11077）。変わっていたら消さずに止まって報告する。
2. Web を MSBuild（`-nr:false`）で組む（変更が無ければ組み直しは不要）。E2E も組む。
3. 受注一覧の E2E（`OrdTfScreenTests`）を全件流す：`dotnet test WebForms_Sample.E2ETests.csproj --no-build --logger "trx;LogFileName=<ファイル名>" --results-directory <リポジトリの外の一時フォルダ>`（失敗したテスト名と落ち方を残す。時間の上限で止めない）。落ちたテストがあれば、待ちを延ばさず、単独で流し直した結果を書く。
4. 終わりに、同じ件数を確かめる（始めの値と同じ）。
5. 実装のファイルに差分が無いことを `git status`・`git diff` で確かめる。
