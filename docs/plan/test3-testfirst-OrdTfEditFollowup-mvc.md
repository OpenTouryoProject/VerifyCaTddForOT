# 計画：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 1 OrdTfEditFollowup（MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup.md](../spec/test3-testfirst-OrdTfEditFollowup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup-mvc-tests.md](../spec/test3-testfirst-OrdTfEditFollowup-mvc-tests.md)（NorthwindDbSampleSpec@80dbe49。段 2 承認済み・コミット a817731）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfEditFollowup-decisions.md)。

## 1. 作るもの（P層のビュー 1 か所だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `Edit.cshtml` の `btnCancel` は、入力欄の値の比較（`snapshot() !== initial`）だけで変更ありを判定する。入力途中の日付（`validity.badInput`。`value` は空）だけを入れて押すと、要求納期のように初期値が空の欄では確認なしで捨てる | キャンセルの変更の判定に「`#OrderDate`・`#RequiredDate` が入力途中」を足す（FU-1・FU-2・FU-3）。確認で取り消したら、入力途中の欄の直下の `#<欄>Error` に、保存を止めたときと同じ定数 `MSG_DATE` を出す（FU-3）。入力途中の値は消さない（送信しない）。空に戻せば `badInput` が false で値の比較に戻る（FU-4） |

## 2. 対象ファイル

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Edit.cshtml` | `badDateFields()`（入力途中の日付の欄の id の配列）を足し、`btnCancel` の click を `(snapshot() !== initial \|\| bad.length > 0) && !confirm` にする。取り消したら `bad` の各欄の `Error` に `MSG_DATE` を入れて戻る。ファイルヘッダの更新履歴に 1 行足した。UTF-8 BOM 付きのまま |
| テスト（`MVC_Sample.E2ETests\`・`Shared\WSServer_sample.Tests\`） | **変えない**（段 2 で承認済み） |
| B層・SQL・`Shared\`・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 | 変えない（B層の期待の直し〔顧客住所〕は段 2 で済み、実装は既に合っていた） |

## 3. 実装の決定（作り方。人に上げない）

- **入力途中の判定は `validity.badInput`**（`DateInput.TypePartialAsync` の前提と同じ。`value` は空になる）。保存を止める submit のハンドラと同じ判定の一部だが、submit は 5 桁の年（`yyyy-MM-dd` に合わない値）も止める。**キャンセルでは `badInput` だけ**を見る（5 桁の年は値が空でないので、値の比較で変更ありになる）。
- **確認が `window.confirm` であることは変えない**（規約「MVC」）。文言も変えない（`MSG_CANCEL`）。
- 文言は保存を止めたときの `MSG_DATE` を使う（同じ欄に 2 種類の文言を出さない。決定 9 (1)）。
- 取り消したときに、もう一方の日付の `Error` は触らない（その欄が入力途中のときだけ出す）。
- **送信しない**ので、`Fx_OnSubmit` は呼ばない（キャンセルは元から `location.href`）。

## 4. 確かめ

- `aspnet_compiler -v / -p MVC_Sample\MVC_Sample <一時フォルダ>` でビューを事前に確かめる。
- E2E は全件をテストのクラスで分けて流す（`OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfScreenTests`）。B層は実装を変えていないので、段 2 の流し（net10.0・net48 とも 355 件合格）から変わらない。
