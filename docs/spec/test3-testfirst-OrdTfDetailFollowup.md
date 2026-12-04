# 受注詳細の 14 回目の申し送りの片付け（OrdTfDetailFollowup）
[共通の決まり](./cmn-testfirst.md)に従い、14 回目（OrdTfDetailCase13）の終わり 3・4 を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 15 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。**

## 作るケース
1. **ケース1（MVC_Sample）**：ボタンの配置の確かめを足す（段 1〜4）。下の「直す範囲」1。
2. **ケース3（WebForms_Sample）**：受注一覧の出力のエンコードを直す（段 3・4 の計画と直し。段 1・2 は無い）。下の「直す範囲」2。

この順に回す。B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **ケース 1：画面定義書の配置を確かめる**：14 回目に作った部品の配置を、ケース 3 と同じ強さで確かめる（14 回目の終わり 3）。
   - `SC-ORD-02-B01`（編集）は画面上部（明細一覧より前）、`B06`（一覧へ戻る）は画面下部（明細一覧より後）、`SC-ORD-01-B03`（新規登録）は一覧の上部（一覧より前）。どれもメインボタンの外（規約「画面共通」の遷移だけのボタン）。
   - 確かめ方は、ケース 3 のテスト仕様（`docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md` の #3・#31 など）と同じく、要素の文書の順で確かめる。ケース 3 のテスト仕様は参考。期待は画面定義書（`LLD/UI_ElementsAndEventList/Orders.md`）と規約から起こす。
   - 既存のケースに確かめを足す形でも、ケースを足す形でもよい（段 1 で決める）。既存のケースに足すなら、期待を足すだけで変えない。
   - 今の作りが満たす見込み。**壊す確かめ**：配置を崩すと（例：`#btnEdit` を明細一覧の後に移す）、足した確かめが落ちること。
2. **ケース 3：受注一覧の項目の直下のエラーの出力をエンコードする**：`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs` の受注日のエラー（`OrderDateFromError`・`OrderDateToError`。`asp:Label` の `Text` に B層のメッセージを入れる 2 行）を、14 回目の受注詳細と同じく `HttpUtility.HtmlEncode` を通す。
   - 今入るのは B層の固定の文言だけで、利用者の入力は入らない（14 回目のレビュー役が確かめた）。テストの期待は変わらない（文言に HTML の特殊文字が無い）ので、テストは足さない。既存の E2E（ケース 3 の全件）が通ること。
   - あわせて、ケース 3 の受注一覧・受注詳細の画面のコードで、ほかに同じ書き方（DB・B層・利用者の入力から来る文字列を、エンコードせずに `asp:Label` の `Text`・`Literal` に入れる）が無いかを探し、あれば同じく直す。

確かめ方：レビューの観点 `docs/plan/cmn-testfirst-review.md` の段 4（出力のエンコード。14 回目の後に足した）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、14 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfDetailCase13-decisions.md`。終わり 3・4）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：受注一覧・受注詳細のほかの直し、`SC-ORD-03`〜`05`、ケース 2 の変更、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み。ケース 1 は確かめを足すだけ（既存のケースに足すなら、`Expectation-Change:` は要らないが、変えた行が期待を弱めていないことを段 2 でレビュー役が確かめる）。ケース 3 はテストを変えない。

## データを書き換えるテスト
- 無い見込み（足す確かめは表示の順だけ）。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス（ケース 1） | 作成済みの `MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`・`OrdTfScreenTests.cs` に足す |
| P層（ケース 3） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs`（ほかに同じ書き方があればそのファイル） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfDetailFollowup-mvc-tests.md`（ケース 1） |
| 計画 | `docs/plan/test3-testfirst-OrdTfDetailFollowup-mvc.md`・`-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfDetailFollowup-decisions.md`（2 つのケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
