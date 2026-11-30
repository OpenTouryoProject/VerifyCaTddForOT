# 受注一覧のメッセージの重なり・ケース 1・3（OrdTfMessagesCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 の作成済みの受注一覧（`SC-ORD-01`）の共通メッセージ領域を、[規約](./cmn-framework.md)「画面共通」の「同時に当たるメッセージをすべて出す」に合わせて直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 8 回目）。
ケース 2 は 6 回目（OrdTfMessages）で直した。**新しい画面は作らない。前の回までのテストの期待を変える回**（期待値の変更。`TESTING.md` 3 節と `AGENTS.md` のトレーラー `Expectation-Change:`）。

## 作るケース
**ケース1（MVC_Sample・net48）とケース3（WebForms_Sample・net48）。** ケース 1 → ケース 3 の順に回す（同時にでなく）。ケース 2 は直さない。
ケース 1・3 にあるのは受注一覧だけ（受注詳細・編集・出荷・帳票は無い）。日付の入力は文字の入力（`yyyy/MM/dd`）で、検証はサーバ（5 回目の作者判断で `<input type="date">` は入れていない）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。** 6 回目に決めた `DEC-CMN-10` は、ケースに依らず当たる。

1. **領域の形**：受注一覧の `#messageArea` を、1 件 1 行にする。種類は行ごとの class（エラー `text-danger`・警告 `text-warning`・情報 `text-info`）。並びはエラー → 警告 → 情報。同じ種類の中の順は定めない。同じ文言は重ねない。
   MVC はビュー、Web Forms は `asp:Label` 1 つをやめ、行を描く形にする（行の要素と class の付け方は、ケース 2 の `_OrdTfMessages.cshtml` を参考にしてよいが、テストの期待はケース 2 の実装ではなく規約と仕様から起こす）。
2. **重なる組**：
   - 関連チェックの違反（エラー）と、直前の 0 件の知らせ（情報）：`DEC-CMN-10`（両方出す）。今は エラーだけ。
   - 項目単位の検証の違反（項目の直下）と、直前の 0 件の知らせ：6 回目の終わり 2 で「記録して残す」とした組（ケース 2 は両方出す振る舞いで、期待にはしていない）。ケース 1・3 は検証がサーバなので、0 件の知らせを残すかが画面の作りで変わる。段 1 で、期待が仕様（`DEC-CMN-05`・`DEC-CMN-10` の理由）で決まるかを確かめ、決まらなければ仕様の決定に上げる。
   - そのほかの組：段 1 で、受注一覧の仕様（`EV-ORD-101`〜）から重なる組が出るかを洗い出す。出なければ、領域の形（1.）だけを直す。
3. **二重送信の防止（ケース 1 だけ）**：規約「MVC」に足した「`return Fx_OnSubmit();`」に合わせ、受注一覧のフォームの `onsubmit="Fx_OnSubmit();"` に `return` を付ける（今は 2 回目の送信を止めていない）。ケース 3 は `FxDoubleTransmissionCheck` が on で、基底クラスが付けている（確かめるだけ）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」・「WebForms」、`LLD/Decisions/Common.md`（`DEC-CMN-04`・`05`・`06`〔取り消し〕・`10`）、`LLD/Decisions/Orders.md`（`DEC-ORD-03`・`09`・`17`）、`HLD/Common.md`（4 節「メッセージ表示」）、6 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfMessages-mvc-core-decisions.md`）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 2 の画面、ケース 1・3 に無い画面（詳細・編集など）、Windows Forms、メッセージの文言の変更、ケース 2 の保存・削除のフォームの二重送信の防止（別の回）。

## 期待値の変更
前の回までのケース 1・3 の受注一覧の E2E（各 19 件）のうち、次は期待が変わる（変えるコミットには `Expectation-Change:` を付け、突き合わせ役に通す。理由には規約「画面共通」・`DEC-CMN-10` と OpenTouryoProject/OpenTouryoCodingAgentAssets#22 を書く）。段 1 で、変わるケースを漏れなく挙げる。
- 領域の class・文字を確かめている E2E（`#messageArea` に `ToHaveClassAsync`・`ToHaveTextAsync`）：行ごとの確かめに変わる。意味は変えない。
- 関連チェックの違反のケースで、エラーだけが出ることを確かめているもの（`DEC-CMN-10` で 0 件の知らせも出る場面があれば）。
1 件だけ出るケースの文言の期待は変わらない。

## データを書き換えるテスト
- 無い見込み（受注一覧は検索だけ）。重なりに要る 0 件の検索は、受注の無い顧客（例 `FISSA`）で作れる。テストが顧客を足すなら、テストが作って後片付けで消す。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`・`Views\OrdTf\Index.cshtml`（作成済み）。`_Layout.cshtml`・共通の JS・CSS は直さない |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs`（作成済み）。マスタページ・共通の JS・CSS は直さない |
| テストのクラス | 作成済みの `MVC_Sample\MVC_Sample.E2ETests\OrdTfScreenTests.cs`・`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` を直す・足す |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfMessagesCase13-mvc-tests.md`・`docs/spec/test3-testfirst-OrdTfMessagesCase13-webforms-tests.md`（この回の差分。前の回のテスト仕様のどのケースを変えるかを書く） |
| 計画 | `docs/plan/test3-testfirst-OrdTfMessagesCase13-mvc.md`・`docs/plan/test3-testfirst-OrdTfMessagesCase13-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfMessagesCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
