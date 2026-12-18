# 計画：B層を呼ぶ標準のイベントを、隠しボタン経由に直す（ケース 5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）OrdTfHiddenBtnCase5

テスト仕様：[test3-testfirst-OrdTfHiddenBtnCase5-winforms-tests.md](../spec/test3-testfirst-OrdTfHiddenBtnCase5-winforms-tests.md)（仕様 NorthwindDbSampleSpec@5c92f0d。規約 `cmn-framework.md`「WindowsForms」36 回目の決定 7・37 回目の決定 1）。Red のコミット：b8e12bc。

## 対象ファイル
- 変更：`WS_sample\WSClient_sample\WSClientWin_sample\` の `OrdTfBaseForm.cs`（隠しボタンを足す共通の補助 `AddHiddenButton`）・`OrdTfList.cs`（見出し・受注 ID・ページ番号の Enter）・`OrdTfEdit.cs`（顧客の選択・明細の商品の選択・キャンセル）・`OrdTfDetail.cs`（削除）。
- 変えない：B層（`Shared\`）・SQL・親クラス 1・2・`app.config`・`Program.cs`・ケース 1〜3・テスト（`WSClientWin_sample.E2ETests`）・テスト仕様の期待。

## 使用スキル
`opentouryo-layer-p-winforms-event`（`references/snippets.md` を含む。隠しボタン `HiddenButton.DoClick()`・接頭辞 `btn`・コンストラクタで足す）・`opentouryo-layer-p-winforms-screen`・`opentouryo-winforms-crud-screens`・`opentouryo-p-call-business`・`opentouryo-exception`・`opentouryo-comment-convention`（ファイルヘッダの更新履歴）。サンプル `WSClientWin2_sample` の `btnHdnBtn1.DoClick()`（読むだけ）。

## 手順
1. **共通の補助**：`OrdTfBaseForm.AddHiddenButton(name)`（`HiddenButton` を `Visible = false`・`TabStop = false` で `Controls` に足す）。各画面の**コンストラクタ**で呼ぶ（接頭辞 `btn` の結線の走査は `Form_Load` の 1 回きり。`UOC_FormInit` で足すと結線されない）。
2. **標準のイベント → 隠しボタン**（テスト仕様 4 章の対応）：標準のイベントでは、B層を呼ぶかの判定（呼び出しの間の 2 回目・同じ値・空・重複・検証）と、行の識別のフィールドへの設定だけを行い、`DoClick()` で `UOC_btn…_Click` に渡す。**B層の呼び出しは `UOC_` の中で `RunGuarded` に入れる**。
   - 受注一覧：`btnHdnSort`（見出し。`MouseUp` → `BeginInvoke` の中で `IsBusy` を見て列のキーをフィールドへ）・`btnHdnOpenDetail`（受注 ID の `CellContentClick`）・`btnHdnPageNo`（ページ番号の `KeyDown` の Enter。整数の判定・詰め・入力欄の戻しは標準のまま）。
   - 受注詳細（登録・編集）：`btnHdnCustomer`（`ddlCustomer.SelectedIndexChanged`。入口の判定の後、顧客 ID をフィールドへ。戻り値は `customerResult` で標準のイベントへ戻し、出荷先の上書き〔B層を呼ばない〕に使う）・`btnHdnProduct`（`CellValueChanged` → **`BeginInvoke` の今の形を残し**、その中の `OnProductChanged` から、行と商品 ID をフィールドへ → `SetGridBusy(true)` → `DoClick()` → `finally` で `SetGridBusy(false)`）。
3. **決定 1（規約 37 回目の決定 1。D-1・案 2）**：受注詳細の削除（`UOC_btnMain1_Click`）・登録/編集のキャンセル（`UOC_btnCancel_Click`）は、**`BeginInvoke` をやめ**、UOC の中で確認（`MessageBox`）して B層を呼ぶ（隠しボタンは要らない）。入口で `IsBusy` を見て捨てる（多重の押下の抑止。31 回目の決定 2）。`deletePending`・`cancelPending` は廃止。削除は `DoDelete`（確認を中に持つ）を `RunGuarded` に入れ、キャンセルは確認の後に `RunGuarded(DoLeave)`。
4. **例外**：`Program.cs` の `Application.ThreadException` は**残す**（`CMN_Event_Handler` は `UOC_ABEND` でログに残した後、システム例外・一般の例外を再スローするので、画面で受けるのは `ThreadException`。テスト仕様 1.2）。

## 実装の決定（テスト仕様 3 章末・11 章 4 から移した）
- 隠しボタンの数と名前：標準のイベント 1 種類につき 1 つ（`btnHdnSort`・`btnHdnOpenDetail`・`btnHdnPageNo`・`btnHdnCustomer`・`btnHdnProduct`）。契約は接頭辞 `btn` だけ（E2E は見えるボタンの名前を除いて数える）。
- 行の識別の受け渡し：フィールド（`DoClick()` は引数を渡せない）。UOC の先頭で読んで消す。標準のイベントの入口で `IsBusy` を見るので、呼び出しの間の 2 回目がフィールドを上書きしない。
- `cbb`（`FxPrefixOfComboBox`）の自動結線は使わない（規約 決定 7 がドロップダウンの選択を隠しボタン経由と決めている。`ddlCustomer` の名前は変えない）。
- 注意（テスト仕様 11 章 4）：(a) `UOC_` の中で窓を替える（`OrdTfNavigator.Switch` が `Close()` する）ので、`UOC_AfterAction`・`RunGuarded` の `finally`・`SetGridBusy(false)` が閉じた窓の上で走る（ERR-NOTFOUND の道）。`SetGridBusy` は `IsDisposed` を見ている。(b) `DoClick()` の中から別の `DoClick()` を呼ばない（`UOC_PreAction`・`UOC_AfterAction` は `perfRec` をフィールドで持つ）。(c) 商品の選択は、`CellValueChanged` から `BeginInvoke` で遅らせる今の形を残し、その中（`OnProductChanged`）で `DoClick()` する。編集の確定（コンボボックス列の `CommitEdit`）が終わってから処理し、呼び出しの間に表を止めるため（規約 36 回目の決定 4・5）。結果として、`CellValueChanged` の中で同期に `DoClick()` すると、E2E の UIA の `SetValue` が呼び出しの間ずっと戻らなくなる。

## 確かめ
- テスト：`OrdTfHiddenBtnTests`（HB1〜HB5・HB8〜HB12）と、変えた画面を開く既存のクラス。全件は段 4 のレビュー役の 1 回。
- 壊す確かめ：テスト仕様 7 章（K1〜K9）。
- 目で見る確認：37-1〜37-5（テスト仕様 9 章。一覧への足し込みは司令役）。
