# 受注一覧の 11 回目の決定への追随（OrdTfListCmn15）
[共通の決まり](./cmn-testfirst.md)に従い、11 回目（OrdTfListCase2Catchup）の結果を、受注一覧（`SC-ORD-01`）のほかのケースと作りに広げる（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 12 回目）。
**新しい画面は作らない。前の回までのテストの期待は変えない見込み（足すだけ）。**

## 作るケース
1. **ケース1（MVC_Sample）・ケース3（WebForms_Sample）**：`DEC-CMN-15` のケースを足す（段 1〜4）。この順に、ケースごとに回す（10 回目と同じ）。
2. **ケース2（MVC_Sample_Core）**：テストは足さない。作りの差し替えだけ（段 3・4 の計画と Green。段 1・2 は無い）。下の「直す範囲」2。

B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。**

1. **ケース 1・3：`DEC-CMN-15`（0 件で空・整数でない値を Enter しても 0 件の知らせは残す）**：0 件の一覧で、ページ番号の入力欄に空・`abc` を入れて Enter → 共通メッセージ領域に 0 件の知らせ（情報 1 行）・全 0 件・「1 / 1 ページ」・入力欄 = 1。
   ケース 1・3 は 10 回目に、空・整数でない値を画面の script で止める（処理中ダイアログを出さない。S-5）作りにした。0 件のときも同じ止め方で、前の応答の 0 件の知らせが残るかを確かめる。処理中ダイアログ・送信の件数の期待は、S-5 と同じ形にする（ケース 2 の N-8 と同じ考え）。
2. **ケース 2：検索以外の送信を jQuery Validation に止めさせない作りを、`formnovalidate` に差し替える**：11 回目は、受注一覧のビューの submit の受け口を捕捉の段階に移し、`stopImmediatePropagation()` で jQuery Validation に止めさせない作りにした（16caf49）。
   スキル `opentouryo-layer-p-mvc` は、直前の条件で動く送信（ページ移動・並べ替え）の送信元ボタンに `formnovalidate` を付ける形を求めるようになった（ソースでだけ確かめた規則。この回の実測で裏を取る）。
   - 送信元のボタン（先頭・前へ・次へ・末尾・ページ番号の Enter で押す見えないボタン・並べ替えの見出し）に `formnovalidate` を付け、11 回目の捕捉の段階の受け口と `stopImmediatePropagation()` をやめる（submit の受け口は 11 回目より前の形に戻す）。
   - 既存の E2E（特に 11 回目の 5 桁の年の 4 件と、二重送信の防止）が、そのまま通ること。
   - 壊す確かめ：`formnovalidate` を外すと、5 桁の年の 4 件が落ちること。
   - 差し替えで既存のテストが通らないとき、または `formnovalidate` では足りない場面が見つかったときは、作りを 11 回目のまま戻し、何が足りないかを決定のレポートに書く（スキルの規則を直す材料にする）。

確かめ方：E2E のスキルの `references/submit-guard.md`。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、スキル `opentouryo-layer-p-mvc`、`LLD/Decisions/Common.md`（`DEC-CMN-08`〜`15`）、`LLD/Decisions/Orders.md`（`DEC-ORD-17`）、11 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-decisions.md`。決定 2 と終わり 2・3）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：受注一覧のほかの画面（詳細・編集・出荷・帳票）、`common.js`・`_Layout.cshtml`・マスタ ページの変更、ケース 2 へのテストの追加。

## 期待値の変更
無い見込み（足すだけ・作りの差し替えだけ）。前の回までのケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 無い見込み（受注一覧は検索・並べ替え・ページ移動だけ）。0 件の検索は、受注の無い顧客（例 `FISSA`）で作れる。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`・`Views\OrdTf\Index.cshtml`（直す必要があれば） |
| P層（ケース 3） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs`（直す必要があれば） |
| P層（ケース 2） | `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml`（`formnovalidate` への差し替え） |
| テストのクラス | ケース 1・3 の作成済みの受注一覧の E2E のクラスに足す（10 回目と同じ） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfListCmn15-mvc-tests.md`（ケース 1）・`docs/spec/test3-testfirst-OrdTfListCmn15-webforms-tests.md`（ケース 3） |
| 計画 | `docs/plan/test3-testfirst-OrdTfListCmn15-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfListCmn15-decisions.md`（3 つのケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
