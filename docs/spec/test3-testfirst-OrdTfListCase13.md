# 受注一覧の最新の仕様への追随・ケース 1・3（OrdTfListCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 の作成済みの受注一覧（`SC-ORD-01`）を、ケース 1・3 を作った後に決まった仕様に合わせる（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 10 回目）。
ケース 1・3 の受注一覧は仕様 `2240ab3` から起こした。その後に決まった並べ替え（`EV-ORD-105`・`DEC-ORD-12`〜`17`）とページ番号の入力（`DEC-CMN-08`・`09`）は、ケース 2 にだけ作った（8 回目の終わり 3）。
**新しい画面は作らない。前の回までのテストの期待は変えない見込み（足すだけ）。**

## 作るケース
**ケース1（MVC_Sample・net48）とケース3（WebForms_Sample・net48）。** ケース 1 → ケース 3 の順に回す（同時にでなく）。ケース 2 は直さない。
ケース 1・3 にあるのは受注一覧だけ（受注詳細・編集・出荷・帳票は無い）。
B層は変えない見込み（並べ替えは、ケース 2 の回で `Shared\` の `OrdTfBusiness` に足してある）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。**

1. **一覧の並べ替え**（`EV-ORD-105`、`DEC-ORD-12`〜`17`）：列見出しで並べ替える。並べ替えられる列は `LLD/UI_ElementsAndEventList/Orders.md` の `SC-ORD-01-I06` の列の表の「並べ替え」が「可」の列。
   [受注一覧の対象の仕様](./test3-testfirst-OrdTf.md)の「`EV-ORD-105` はケース 2 だけに作る。ケース 1・3 には作らない」は、この回で解く。
2. **ページ番号の入力**（`DEC-CMN-08`。`DEC-CMN-09` は「定めない」）：ページングに、ページ番号の入力欄（Enter で移動。範囲外は端のページへ、空・整数でない値は移らず今のページ番号に戻す）。
3. **ほかの決定の洗い出し**：ケース 1・3 のテスト仕様の後（`2240ab3` より後）に足された決定記録のうち、受注一覧に当たるもの（`LLD/Decisions/Common.md`・`Orders.md`）を段 1 で洗い出す。受注一覧に無い画面（詳細・出荷など）にだけ当たる決定は対象外（理由をテスト仕様に書く）。
4. **操作をまたいだメッセージの持ち越し**（8 回目の終わり 2 で「ページ移動に触れる回で決める」とした）：前の操作で共通メッセージ領域に出たメッセージ（関連チェックの違反のエラー・0 件の知らせなど）が、次の操作（ページ移動・ページ番号の入力・並べ替え）の後に残るか。段 1 で、期待が仕様（`EV-ORD-104`・`EV-ORD-105` の出力、`DEC-ORD-17`、`DEC-CMN-10`・`11` の理由）で決まるかを確かめ、決まらなければ仕様の決定に上げる。
5. **新しい送信の二重送信の防止**：並べ替え・ページ番号の入力で足す送信も、ケース 1 はスキル `opentouryo-layer-p-mvc` の多重クリックの抑止（`return Fx_OnSubmit();`。script の検証で止めるときは検証の後に呼ぶ）に合わせる。ケース 3 は `FxDoubleTransmissionCheck` が on で基底クラスが付ける（確かめる）。

確かめ方：E2E のスキルの `references/submit-guard.md`。止めない送信には処理中ダイアログが出ること、止めた送信（ページ番号の空・整数でない値）には出ないこと・その後の操作ができることを、時間（2000 ms）を過ぎた後まで確かめる。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」・「WebForms」、スキル `opentouryo-layer-p-mvc`、`LLD/Decisions/Common.md`（`DEC-CMN-08`〜`11`）、`LLD/Decisions/Orders.md`（`DEC-ORD-02`・`06`・`12`〜`17`）、ケース 2 のテスト仕様（`docs/spec/test3-testfirst-OrdTf-mvc-core-tests.md`。並べ替え）・5 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfRevise-mvc-core-decisions.md`。ページ番号の入力）、8 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfMessagesCase13-decisions.md`。終わり 2・3）。
**テストの期待はケース 2 の実装ではなく、仕様と規約から起こす**（ケース 2 のテスト仕様は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 2 の画面、ケース 1・3 に無い画面（詳細・編集・出荷・帳票）と、そこへの遷移（`SC-ORD-01` の新規・詳細・出荷のボタン、`EV-ORD-106` など）、Windows Forms、`_Layout.cshtml`・マスタページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。ページングの並びが変わる（「先頭・前・［ページ番号］・次・末尾」）ので、段 1 で、前の回までの E2E（ケース 1・3 各 24 件）のうち期待が変わるケースが無いかを確かめる。変わるなら、変えるコミットに `Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 無い見込み（受注一覧は検索・並べ替え・ページ移動だけ）。並べ替えの NULL の行（`DEC-ORD-13`）などに要るデータを足すなら、テストが作って後片付けで消す。既存の行は書き換えない。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`・`Views\OrdTf\Index.cshtml`（作成済み）。`_Layout.cshtml`・共通の JS・CSS は直さない |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs`（作成済み）。マスタページ・共通の JS・CSS は直さない |
| テストのクラス | 作成済みの `MVC_Sample\MVC_Sample.E2ETests\OrdTfScreenTests.cs`・`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` に足す（全件の時間を見てクラスを分けてよい。補助は作成済みの `SubmitGuard.cs` を使う） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfListCase13-mvc-tests.md`・`docs/spec/test3-testfirst-OrdTfListCase13-webforms-tests.md`（この回の差分） |
| 計画 | `docs/plan/test3-testfirst-OrdTfListCase13-mvc.md`・`docs/plan/test3-testfirst-OrdTfListCase13-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfListCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
