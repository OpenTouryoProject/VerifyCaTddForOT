# 受注管理の後の回の候補を片付ける 3（OrdTfTidy3）
[共通の決まり](./cmn-testfirst.md)に従い、28 回目（OrdTfTidy2）の要レビューに残った 2 つの候補を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 29 回目。作者の指示）。

## 作るケース
**ケース3（WebForms_Sample）だけ**。どちらも E2E の補助（テストの準備）の直しで、実装（`Aspx\`・B層・SQL・`Shared\`）と期待は変えない。

| 作ること | 直す所 |
| --- | --- |
| A. SetUp のログインで、ボタンを押した後の画面の移りを、5 秒でなくナビゲーションの待ち（60 秒）で待つ | 5 つの E2E のクラスの `[SetUp]`（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`） |
| B. 温めのやり直しで、ブラウザの起こし直しが落ちたときの例外の文言を直す | `AppHost.cs` |

範囲を書く前に、代行役が今の作りと記録を確かめた：
- **A**：
  - 28 回目のケース 3 の段 4 で、一覧のクラスの 1 ケースが `SetUp : System.TimeoutException : Timeout 5000ms exceeded.` で落ちた。落ちたのは、SetUp のログインで `[id$='btnButton1']` を押した後の `waiting for scheduled navigations to finish`。単独で流し直すと通った（決定のレポート `docs/spec/test3-testfirst-OrdTfTidy2-decisions.md` の「E2E の揺れ」）。
  - SetUp は `page.SetDefaultTimeout(5000)`・`page.SetDefaultNavigationTimeout(60000)` にしている。ボタンの押下（`ClickAsync`）は、押した後に始まった画面の移り（ポストバック → ログイン → `menu.aspx` へのリダイレクト）を、操作の待ち（5 秒）で待つ。その後の `WaitForURLAsync(menu.aspx)` はナビゲーションの待ち（60 秒）。サーバの応答が 5 秒を超えると、60 秒の待ちに届く前に押下で落ちる。
  - 同じ SetUp のログインは、5 つのクラスに同じ形で書かれている（`AppHost.cs` の温めは 180 秒で、別）。
  - 似た揺れの記録：12 回目に、同じ SetUp のログインの後の `WaitForURLAsync(menu.aspx)` が 60 秒で時間切れ（`Reporting.md`。読み込みは終わったのに移らなかった。今回とは別の形）。
- **B**：
  - 28 回目に `AppHost.cs` の温めにやり直し（1 回だけ・ブラウザを起こし直す）を足した。ブラウザの起こし直しが落ちたとき、`WarmUpFailure("ブラウザの起動", "", …)` で URL を空にして投げるので、ログと例外の文言が「画面「ブラウザの起動」（）」になる。28 回目のレビュー役の低い指摘で、直していない。

## 回し方
1. **段 1（テスト仕様）**：テスト仕様 `docs/spec/test3-testfirst-OrdTfTidy3-webforms-tests.md` に書き、レビュー役の承認を受ける。テストのケースではなく、準備の節（表）に書く（`docs/spec/test3-testfirst-OrdTfEditFollowup-webforms-tests.md` 2.2 の WU-1 と同じ形）。
   - A：SetUp のログインで、ボタンを押した後の画面の移りを、操作の待ち（5 秒）でなくナビゲーションの待ち（60 秒）で待つこと。
     - 変えるのはこの 1 か所の待ちだけ。ほかの待ち（`ToBeVisibleAsync` など、操作の 5 秒）と、各テストの中の待ち・期待は変えない。
     - 5 つのクラスで同じ形にする（ログインの手順を 1 か所の部品にまとめるかは計画で決め、理由を書く）。
   - B：ブラウザの起こし直しが落ちたときの文言を、画面の名前と URL の括弧が空にならない形に決める（例：URL の欄を「—」にする、括弧ごと出さない）。ログ（`TestContext.Progress`）と例外の文言の両方。
2. **段 2（Red）**：今の作りが落ちることを、一時の壊し方で確かめる（実装は変えない。壊し方はテストの補助の側の一時の変更）。
   - A：ログインの応答を 5 秒より長く・60 秒より短く遅らせる一時の仕掛け（Playwright の route で login.aspx の POST の応答を 8 秒ほど遅らせる、など）で、今の SetUp が `Timeout 5000ms exceeded` で落ちることを確かめる。
   - B：ブラウザの起こし直しを一時的に落とし（温めの 1 回目も一時的に落とす）、今の文言の括弧が空になることを確かめる。IIS Express が残らないことも確かめる。
   - どちらも戻す。
3. **段 3（実装）**：
   - A：5 つのクラスの SetUp のログインを直す。
   - B：`AppHost.cs` を直す。
   - 段 2 と同じ一時の壊し方で、A は SetUp が通ること、B は文言が決めた形になることを確かめてから戻す。
4. **段 4（全件）**：
   - ケース 3 の E2E の全件を、1 クラスずつ別のコマンドで流す。大きいクラスは 1 回 2 分ほどに分ける（`docs/plan/cmn-testfirst.md`）。
   - SetUp のログインにかかった時間が分かる記録があれば、揺れとあわせて書く。
   - B 層は変えないので、B 層のテストは流さなくてよい（流したら書く）。
   - レビュー役の承認の後、**司令役がコミットする**（`Tested-with:`・`Reviewed-with:`。期待は変えないので `Expectation-Change:` は要らない。`TESTING.md` 4）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfTidy3-review.md`）。

あわせて読む：
- 28 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfTidy2-decisions.md`）の終わり 6 と「E2E の揺れ」。
- 28 回目のケース 3 のテスト仕様（`docs/spec/test3-testfirst-OrdTfTidy2-webforms-tests.md`）の、温めのやり直しの節。

範囲外（作らない）：
- ケース 1・2 の E2E のログイン・起動の補助。
- 温めの待ち（180 秒）と、やり直しの回数。
- 各テストの中の待ち・期待。
- ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

## 期待値の変更
- 無い。A・B はテストの準備の変更で、期待を確かめる行と `[Basis]` は変えない。

## データを書き換えるテスト
- この回の変更はデータを書き換えない。全件の流しは、既存のテストがテストの作った行を書き換える。**既存の受注（830 件）・商品（77 件）は書き換えない**。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。
  - 始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。
  - 受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（重ねては流さない。合わせて 60 分で終わらなければ人に上げる）。

接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
| 対象 | 名前 |
| --- | --- |
| 直すファイル | `WebForms_Sample\WebForms_Sample.E2ETests\` の 5 つのクラス（上の表）と `AppHost.cs`。部品にまとめるなら同じフォルダに置く |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfTidy3-webforms-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfTidy3-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfTidy3-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
