# 受注管理のメッセージの重なり（OrdTfMessages）
[共通の決まり](./cmn-testfirst.md)に従い、作成済みの受注管理の画面（`SC-ORD-01`〜`05`）の共通メッセージ領域を、[規約](./cmn-framework.md)「画面共通」に足した「同時に当たるメッセージをすべて出す」に合わせて直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 6 回目）。
**新しい画面は作らない。前の回までのテストの期待を変える回**（期待値の変更。`TESTING.md` 3 節「テストの保護（期待値の変更）」と `AGENTS.md` のコミットのトレーラー `Expectation-Change:`）。

## 作るケース
**ケース2（MVC_Sample_Core）だけ。** ケース1・ケース3 の画面は直さない（#22 の進め方 1）。
規約はケース1・3 の画面にも当たるが、この回は直さない（範囲外。下の「範囲外」）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。** 決定記録が「重なりは定めない」とした所（`DEC-ORD-44`・`DEC-ORD-82` (a)・(c)）は、仕様が技術に依らず残したもので、出し方は規約が決める（規約は実装の入力。日付の入力と同じ置き方）。テストの根拠は `[Basis]` に規約「画面共通」と、重なる元のメッセージの ID を書く。

1. **領域の形**：受注一覧・受注詳細・受注詳細（登録・編集）・受注帳票プレビューの `#messageArea` と、出荷ダイアログの `#shipMessage` を、1 件 1 行にする。種類は行ごとの class（エラー `text-danger`・警告 `text-warning`・情報 `text-info`）。並びはエラー → 警告 → 情報。同じ種類の中の順は定めない。同じ文言は重ねない。
2. **重なる組（今は 1 つだけ出すか、1 行にまとめている所）**：
   - 受注詳細：保存の完了（情報。`DEC-ORD-35`）と、商品マスタに無い明細の警告（`DEC-ORD-73`）。今は警告を出さない。
   - 受注詳細：削除が出荷済で止まった `ERR-BIZ`（エラー。`DEC-ORD-78`・`81`）と、商品マスタに無い明細の警告。今は警告を出さない。
   - 受注詳細（編集）：在庫超過の警告（`DEC-ORD-44`）と、商品マスタに無い明細の警告（`DEC-ORD-73`・`82`）。今は在庫超過だけを出す。
   - 受注詳細（編集）：サーバのエラー（`ERR-CONFLICT` など。読み込み後・保存の失敗の後）と、画面の script の警告。今は警告で上書きしない（サーバのメッセージを出し、警告を出さない）。
   - 受注詳細（編集）：保存の失敗で業務のエラーが複数あるとき（`OrdTfController` の `string.Join(" ", rv.ErrorMessages)`）。今は 1 行にまとめている。
   - 出荷ダイアログ・受注一覧・帳票：重なる組が仕様から出るかを段 1 で洗い出す。出なければ、領域の形（1.）だけを直す。
3. **画面の script の警告**：在庫超過・商品マスタに無い明細の警告は、その警告の行だけを足し引きする。サーバが出したメッセージの行は消さない。警告を消す時機は今のまま（`DEC-ORD-44`・`82` (b)）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」、`LLD/Decisions/Orders.md`（`DEC-ORD-35`・`44`・`73`・`78`・`81`・`82`）、`HLD/Common.md`（4 節「メッセージ表示」・7 節）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース1・3 の画面の直し（規約には当たるので、ケース1・3 を直す回で行う）、Windows Forms、メッセージの文言の変更。

## 期待値の変更
前の回までのテストのうち、次は期待が変わる（変えるコミットには `Expectation-Change:` を付け、`AGENTS.md` のとおり突き合わせ役に通す。理由には規約「画面共通」の追加と OpenTouryoProject/OpenTouryoCodingAgentAssets#22 を書く）。段 1 で、変わるケースを漏れなく挙げる。
- 領域の class を確かめている E2E（`#messageArea`・`#shipMessage` に `ToHaveClassAsync`。2026-11-30 時点で約 56 か所）：行ごとの class を確かめる形に変わる。意味は変えない（エラーはエラーのまま）。
- 業務のエラーが複数のとき、1 行にまとめた文字を確かめているケース。
- 重なる組で、片方だけが出ることを確かめているケースがあれば（`DEC-ORD-44`・`82` (c) は定めないだったので、無い見込み。段 1 で確かめる）。
1 件だけ出るケースの文言の期待は変わらない（領域の文字の全体を比べている期待は、そのまま通る見込み）。

## データを書き換えるテスト
- 重なりを作るための受注・明細（商品マスタに無い明細、在庫を超える数量、出荷済の受注など）は、**テストが自分で作り、後片付けで消す**。既存の行は書き換えない。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（クラス・アクション・ビューは作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（MVC） | `OrdTfController`、`Views\OrdTf\*.cshtml`、`wwwroot\js\app\ordtf-ship.js`（作成済み）。領域を描く部分を共通にするなら、`Views\OrdTf\` の中に置く（`_Layout.cshtml` などすべての画面に効く共通の部分は直さない） |
| テストのクラス | E2E は作成済みの各 `OrdTf*ScreenTests`（`MVC_Sample_Core\MVC_Sample.E2ETests\`）を直す・足す。B層を変えたときは `OrdTfBusinessTests` |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md`（この回の差分。前の回のテスト仕様のどのケースを変えるかを書く） |
| 計画 | `docs/plan/test3-testfirst-OrdTfMessages-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfMessages-mvc-core-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
