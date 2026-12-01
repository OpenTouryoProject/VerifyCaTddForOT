# 受注管理の二重送信の防止（OrdTfDoubleSubmit）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 2 の作成済みの受注管理の画面（`SC-ORD-01`〜`05`）のフォームの送信を、P層のスキル `opentouryo-layer-p-mvc`（「MVC に無い Web Forms 専用のP層機能」）の多重クリックの抑止（`return Fx_OnSubmit();`）に合わせて直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 9 回目）。
あわせて、8 回目に決めた `DEC-CMN-11` のケースを、ケース 2 の受注一覧に足す。
**新しい画面は作らない。前の回までのテストの期待は変えない見込み（足すだけ）。**

## 作るケース
**ケース2（MVC_Sample_Core）だけ。** ケース 1 の受注一覧は 8 回目で直した。ケース 3 は基底クラスが付けている（8 回目に確かめた）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。**

1. **フォームの送信（ページの移動を伴う POST）の二重送信の防止**（MVC。スキル `opentouryo-layer-p-mvc`。MVC は各画面のフォームに自分で付ける。Web Forms〔ケース 3〕は `FxDoubleTransmissionCheck` が on のとき基底クラスが付けるので対象外）：
   - 受注詳細の削除のフォーム（`Detail.cshtml` の `#OrdTfDeleteForm`。確認ダイアログの後に送る）：今は `Fx_OnSubmit` が無い。
   - 受注詳細（登録・編集）の保存のフォーム（`Edit.cshtml` の `#OrdTfEditForm`。日付の検証の listener がある）：今は `Fx_OnSubmit` が無い。検証があるので、規約「画面共通」の日付の入力のとおり、検証の後に呼び、`false` が返ったら送信を止める。
   - 受注一覧のフォーム（`Index.cshtml`）：7 回目で検証の後に `Fx_OnSubmit()` を呼ぶ形にしたが、**戻り値を使っていない**ので 2 回目の送信を止めていない。`false` が返ったら止める。
   - そのほかのフォーム：段 1 で洗い出す（帳票プレビューなど）。
2. **Ajax の送信（ページの移動を伴わない）**：出荷ダイアログ（`ordtf-ship.js` の `fetch` の POST。出荷の確定・取消は在庫を変える）は、スキルの多重クリックの抑止（フォームの送信）の外。段 1 で、今の作りで 2 回目の送信が起こりうるかを確かめ、起こりうるなら仕様の決定（または規約の問い）として上げる。
3. **`DEC-CMN-11`（受注一覧）**：0 件の知らせ → 項目単位の違反（受注日の入力途中の値など）で検索したとき、領域に 0 件の知らせが残り、違反は項目の直下（ケース 2 は今この振る舞いで、期待が無い）。ケースを足す。

確かめ方：スキル `opentouryo-layer-p-mvc`・E2E のスキルの `references/submit-guard.md`（「二重送信の防止：2 回目が送られないこと」。POST の件数を route で数え、2 回目は 1 回目の POST が出てから位置を `Mouse.ClickAsync` で押す）。止めない送信には処理中ダイアログが出ること、検証で止めた送信には出ないこと（7 回目のケース）も壊さない。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」、スキル `opentouryo-layer-p-mvc`、`LLD/Decisions/Common.md`（`DEC-CMN-05`・`10`・`11`）、`LLD/Decisions/Orders.md`（`DEC-ORD-78`〔出荷済の削除〕ほか、削除・保存・出荷の決定）、7 回目・8 回目の決定のレポート。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 1・3、`common.js`・`_Layout.cshtml` の変更（OpenTouryo の配布物・すべての画面に効く）、ケース 1・3 を最新の仕様に合わせる直し（次の回）。

## 期待値の変更
無い見込み（足すだけ）。前の回までのケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 削除・保存の二重送信のケースは、**テストが自分で作った受注**で行い、後片付けで消す。既存の行は書き換えない。
- 2 回目が送られたときに起こること（同じ受注の二重の登録・削除の 2 回目のエラー）を、テストのデータで起こさないよう、件数の確かめを計画に入れる。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（MVC） | `Views\OrdTf\Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`（作成済み）、必要なら `wwwroot\js\app\ordtf-ship.js`。`common.js`・`_Layout.cshtml` は直さない |
| テストのクラス | 作成済みの各 `OrdTf*ScreenTests`（`MVC_Sample_Core\MVC_Sample.E2ETests\`）に足す。補助は作成済みの `SubmitGuard.cs` を使う・足す |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md`（この回の差分） |
| 計画 | `docs/plan/test3-testfirst-OrdTfDoubleSubmit-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
