# 受注一覧の 12 回目の申し送りの片付け（OrdTfListGuardGaps）
[共通の決まり](./cmn-testfirst.md)に従い、12 回目（OrdTfListCmn15）の終わり 2・4 を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 13 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。作り（P層・B層）も変えない見込み。**

## 作るケース
1. **ケース3（WebForms_Sample）**：既存のテストの `[Basis]` の誤りを直す（テストのコードだけ。段 3・4 の計画と直し。段 1・2 は無い）。下の「直す範囲」1。
2. **ケース2（MVC_Sample_Core）**：先頭・前へ・末尾に 5 桁の年のケースを足す（段 1〜4）。下の「直す範囲」2。

この順に回す。B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **ケース 3：S-3・S-4・S-5 の `[Basis]`**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` の 3 か所が、根拠に「スキル opentouryo-layer-p-mvc：多重クリックの抑止」（MVC のスキル）を書いている。
   テスト仕様（`docs/spec/test3-testfirst-OrdTfListCase13-webforms-tests.md` の S-3・S-4・S-5）の根拠の列は「規約：WebForms 二重送信の防止」。**テスト仕様の根拠の列に合わせる**（`EV-*`・`DEC-*` はそのまま）。
   - 期待（操作・確かめること・`TestCase`）は変えない。テストの名前も変えない。
   - 既存のテストの行を変えるので、コミットに `Expectation-Change:` を付けて突き合わせ役に通す（期待は変わらず、根拠の表記だけを直す、と書く）。
   - 同じ形の誤り（ケース 3 の E2E で、根拠に MVC のスキルを書いているもの）がほかにあれば、あわせて直す。
2. **ケース 2：先頭・前へ・末尾を 5 桁の年のケースで守る**：12 回目に、送信元の 6 か所に `formnovalidate` を付けた。今の E2E は、次へ・並べ替え・ページ番号の Enter の 3 つ（11 回目の P-6・N-3 の 5 桁の年の 4 件）だけを守り、先頭・前へ・末尾は `formnovalidate` を外しても気付かない。
   - 受注日に 5 桁の年（`12345-01-02`）が残った状態で、先頭・前へ・末尾を押すと、直前の検索条件で移り、前の検索のエラーが消え、処理中ダイアログが残らないケースを足す。根拠は 11 回目の P-6・N-3 と同じ（`DEC-CMN-08`・`DEC-CMN-12`・`DEC-ORD-03`・`DEC-ORD-04`・`EV-ORD-104`）。
   - 先頭・前へは 2 ページ目以降でしか押せない。5 桁の年を入れる前に、正しい条件で検索して移っておく。5 桁の年の入れ方は 11 回目のテスト仕様（`docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md`）の「5 桁の年を入れる」と同じ。
   - 今の作りが最初から満たす見込み。**壊す確かめ**：先頭・前へ・末尾の `formnovalidate` をそれぞれ外すと、足したケースが落ちること（3 通り）。
   - 既存のケース（P-6・N-3）と重複しない（同じボタンを足さない）。

確かめ方：E2E のスキルの `references/submit-guard.md`。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、スキル `opentouryo-layer-p-mvc`、`LLD/Decisions/Common.md`（`DEC-CMN-08`〜`15`）、`LLD/Decisions/Orders.md`（`DEC-ORD-03`・`04`・`17`）、12 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfListCmn15-decisions.md`。終わり 2・4）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：受注一覧のほかの画面（詳細・編集・出荷・帳票）、`common.js`・`_Layout.cshtml`・マスタ ページの変更、ケース 1 の変更、作り（P層・B層）の変更。

## 期待値の変更
無い見込み。ケース 3 は根拠の表記だけを直す（期待は変えない）が、既存のテストの行を変えるので `Expectation-Change:` を付ける。ケース 2 は足すだけ。

## データを書き換えるテスト
- 無い見込み（受注一覧は検索・並べ替え・ページ移動だけ）。
- 始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件を確かめる手順を、計画に入れる。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス（ケース 3） | `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs`（`[Basis]` だけ） |
| テストのクラス（ケース 2） | 作成済みの受注一覧の E2E のクラスに足す（11 回目と同じ） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfListGuardGaps-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfListGuardGaps-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfListGuardGaps-decisions.md`（2 つのケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
