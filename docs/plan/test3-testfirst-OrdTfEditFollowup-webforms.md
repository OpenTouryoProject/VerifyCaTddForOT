# 計画：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 3 OrdTfEditFollowup（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup.md](../spec/test3-testfirst-OrdTfEditFollowup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup-webforms-tests.md](../spec/test3-testfirst-OrdTfEditFollowup-webforms-tests.md)（NorthwindDbSampleSpec@80dbe49。段 2 承認済み・コミット 9b8466e）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfEditFollowup-decisions.md)（決定 1）。

## 1. 作りを変える必要があるか：**無い**

| 対象 | 変える必要 | 理由 |
| --- | --- | --- |
| WF-1（顧客住所の期待。`OrdTfDetailScreenTests.cs`） | 無い | テストの期待を、決定記録（DEC-ORD-18・45）に合わせて直しただけ。HEAD の実装は、空の要素を詰めて 1 種類の区切りで連結する（`Shared\Business\OrdTfBusiness.cs` の `JoinAddress`）ので、最初から通る（段 2 で確かめ済み。`JoinAddress` を壊すと WF-1 が落ちる） |
| WU-1（流しの始めの温め。`AppHost.cs`） | 無い | テストの準備の変更。サイト（`Aspx\`・設定）は変えない |
| 受注詳細・登録・編集の画面、B層、SQL、`Shared\`、`app.config`・`Web.config`、マスタ ページ、共通の JS・CSS、親クラス 1・2 | 変えない | 対象の仕様の範囲外 |

**よって、ケース 3 の段 4 で変えるファイルは無い**（このケースの成果物は、段 2 のテストの変更と、この計画だけ）。段 3・4 で行うのは、全件の流しでの確認（Green と、温めの後の流しの始めの揺れの記録）。

## 2. 実装の決定（人に上げない）

- 実装（サイト）に変更が要らない理由は上のとおり。**テストの側の誤りと分かったことは無い**（WF-1・WU-1 とも、HEAD で通る）。
- 温めの画面の選び方（受注 ID `0`）は、段 1 の実装の決定のまま。流しの記録で、存在する受注の詳細・編集の最初の 1 回が遅いかを見て、遅ければ次の回の候補にする。

## 3. 確かめ

- E2E をテストのクラスごとに流す（`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests`。trx 付き）。流しの前後に `scripts/db-counts.ps1`。
- 温めの時間と、流しの始めの揺れ（17 回目は 8 件）を記録する。
- B層は変えていないので流さない。
