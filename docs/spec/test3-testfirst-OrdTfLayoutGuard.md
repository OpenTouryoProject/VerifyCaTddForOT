# 配置の確かめの穴とナビゲーションの待ちの片付け（OrdTfLayoutGuard）
[共通の決まり](./cmn-testfirst.md)に従い、15 回目（OrdTfDetailFollowup）の終わり 2・3・4 を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 16 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。作り（P層・B層）も変えない見込み。前の回までのテストの期待は弱めない（強めるか、足すだけ）。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **ナビゲーションの待ち（ケース 1・2）**：E2E のスキル `opentouryo-test-e2e-web` は、`page.SetDefaultTimeout(5000)` を置くなら `page.SetDefaultNavigationTimeout(60000)` を合わせて置くとする（初回のビューのコンパイルで、ナビゲーションが 5 秒を超える。実測 MVC net48）。
   ケース 1（2 クラス）・ケース 2（5 クラス）の E2E は `SetDefaultTimeout(5000)` だけで、ケース 1 の受注一覧 `/OrdTf` を開く `GotoAsync` が 14・15 回目に 7 回時間切れになった（15 回目の終わり 4）。ケース 3 は置いてある。
   - ケース 1・2 の E2E のすべてのクラスの準備に `SetDefaultNavigationTimeout(60000)` を足す。`Expect` の待ち（既定 5000 ms・明示の待ち）は変えない。
   - テストの期待は変わらない（ナビゲーションの待ちだけ）。`Expectation-Change:` は要らないが、変えたのが待ちの行だけであることを段 2 でレビュー役が確かめる。
2. **順の確かめの穴（ケース 3）**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs` の `ExpectBeforeAsync` は `DOCUMENT_POSITION_FOLLOWING` だけを見るので、後ろの要素が前の要素の中にあっても通る（15 回目の終わり 2）。
   - ケース 1 と同じく、包含の関係が無いことも求める形にする。ケース 3 のテスト仕様（`docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md`）の確かめ方の記述も合わせる。
   - **壊す確かめ**：`#btnBack` を `#detailList` の中に移すと落ちること。
   - ほかのケース（ケース 2）に同じ形の補助メソッドがあれば、同じく直す。
3. **メインボタンがフッタの中にあること（ケース 1・3・2）**：規約「画面共通」は、機能トランザクションを起動するボタンをコンテンツのフッタ部のメインボタン（5 つ）に置くとする。ケース 1 の受注詳細の #3 は `#contents #btnMain1` だけを見ており、`#contents` はフッタ `#footer-buttons` を含むので、削除のボタンが本文に置かれても通る（15 回目の終わり 3）。
   - 3 つのケースの、メインボタンを持つすべての画面（受注一覧・受注詳細、ケース 2 は編集・出荷・帳票も）で、メインボタンが `#footer-buttons` の中にあること・使うメインボタンが見えることを確かめているかを段 1 で洗い出し、無いものを足す。
   - 遷移だけのボタンがフッタに無いこと（`#footer-buttons` の中に 0 個）は既存の確かめがある。重複して足さない。
   - **壊す確かめ**：ケースごとに 1 つ、メインボタンを本文に移すと（例：削除のボタンを `#footer-buttons` の外に置く）足した確かめが落ちること。

確かめ方：E2E のスキル `opentouryo-test-e2e-web`（ナビゲーションの待ち）・`references/submit-guard.md`。期待は画面定義書（`LLD/UI_ElementsAndEventList/Orders.md`）と規約から起こす。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：作り（P層・B層）の変更（足した確かめが落ちたら、作りの誤りとして決定のレポートに書いて止まる）、`SC-ORD-03`〜`05` のケース 1・3 への追加、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（強めるか、足すだけ）。既存のケースに確かめを足すときは、元の期待を残す。補助メソッドを強めるのは期待を強める変更で、`Expectation-Change:` は要らない（レビュー役が弱めていないことを確かめる）。

## データを書き換えるテスト
- 無い見込み。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのテストのクラスを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの各ケースの `OrdTf*ScreenTests.cs` |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfLayoutGuard-mvc-tests.md`・`-webforms-tests.md`・`-mvc-core-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfLayoutGuard-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfLayoutGuard-decisions.md`（3 つのケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
