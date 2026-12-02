# 受注一覧の 10 回目の決定への追随・ケース 2（OrdTfListCase2Catchup）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 2 の作成済みの受注一覧（`SC-ORD-01`）に、10 回目（OrdTfListCase13）に決まった `DEC-CMN-12`・`DEC-CMN-13` のケースを足す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 11 回目）。
10 回目は、ケース 1・3 だけにケースを足した。ケース 2 の今の振る舞いは、コードの読みでは決定と合う見込みだが、テストの期待にしていない。
**新しい画面は作らない。前の回までのテストの期待は変えない見込み（足すだけ）。**

## 作るケース
**ケース2（MVC_Sample_Core）だけ。** ケース 1・3 は 10 回目で作った。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**仕様（本文・決定記録）は変えていない。**

1. **`DEC-CMN-12`（前の検索のエラーは、次の操作の後に消す）**：前の検索で出たエラー（共通メッセージ領域の関連チェックの違反、項目の直下の項目単位の違反）が、次の操作（ページ移動・ページ番号の入力・並べ替え）の応答で消えること。入力欄は入れた値のまま。0 件なら 0 件の知らせは出し続ける（`DEC-ORD-17`・`DEC-CMN-10`・`11`）。
   ケース 2 の日付の入力は `<input type="date">` で、項目単位の違反の一部は画面の script が送信の前に止める（規約「画面共通」の日付の入力）。どの違反がサーバの応答で出て、どれが script で出るかを段 1 で確かめ、それぞれについて次の操作の後を期待にする。
2. **`DEC-CMN-13`（ページが 1 つ以下でもページ番号の入力欄は活性）**：1 ページ・0 件でも入力欄が活性。0 件で Enter → 共通メッセージ領域に 0 件の知らせ（情報 1 行）・全 0 件・「1 / 1 ページ」・入力欄 = 1。1 ページ（1 件以上）で Enter したときは `DEC-CMN-08` の範囲外の扱いのとおり。
3. **足りないケースの洗い出し**：ケース 1・3 のテスト仕様（`docs/spec/test3-testfirst-OrdTfListCase13-mvc-tests.md` など）にあって、ケース 2 の受注一覧のテスト仕様に無い期待を段 1 で洗い出す（例：並べ替え・ページ番号の入力の後の二重送信の防止）。仕様（本文・決定記録・規約）で決まるものだけを足し、ケース 1・3 の実装の作りは期待にしない。

確かめ方：E2E のスキルの `references/submit-guard.md`（ページ番号の空・整数でない値で移らないときに処理中ダイアログが出ないこと・その後の操作ができることを、時間を過ぎた後まで確かめる。7 回目のケースを壊さない）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」、スキル `opentouryo-layer-p-mvc`、`LLD/Decisions/Common.md`（`DEC-CMN-08`〜`13`）、`LLD/Decisions/Orders.md`（`DEC-ORD-02`・`03`・`04`・`06`・`17`）、10 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfListCase13-decisions.md`。決定 1・2 と終わり 3）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 1・3、受注一覧のほかの画面（詳細・編集・出荷・帳票）、`common.js`・`_Layout.cshtml` の変更。

## 期待値の変更
無い見込み（足すだけ）。前の回までのケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 無い見込み（受注一覧は検索・並べ替え・ページ移動だけ）。0 件の検索は、受注の無い顧客（例 `FISSA`）で作れる。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| P層（MVC） | `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`・`Views\OrdTf\Index.cshtml`（作成済み。直す必要があれば）。`common.js`・`_Layout.cshtml` は直さない |
| テストのクラス | 作成済みの `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfScreenTests.cs` に足す（補助は作成済みの `SubmitGuard.cs`・`MessageRows.cs`・`DateInput.cs` を使う） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md`（この回の差分） |
| 計画 | `docs/plan/test3-testfirst-OrdTfListCase2Catchup-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
