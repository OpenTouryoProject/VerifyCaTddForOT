# 計画：受注詳細（登録・編集）の明細入力表を、編集できる DataGridView に作り直す（ケース 5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）OrdTfEditGridCase5

テスト仕様：[test3-testfirst-OrdTfEditGridCase5-winforms-tests.md](../spec/test3-testfirst-OrdTfEditGridCase5-winforms-tests.md)（仕様 NorthwindDbSampleSpec@5c92f0d。規約 `cmn-framework.md`「WindowsForms」36 回目の決定 2〜6）。対象の仕様：[test3-testfirst-OrdTfEditGridCase5.md](../spec/test3-testfirst-OrdTfEditGridCase5.md)。

## 対象ファイル
- 変更：`WS_sample\WSClient_sample\WSClientWin_sample\OrdTfEdit.cs`（明細の部分だけ。明細の外の項目・顧客の選択・保存・キャンセルの流れは 35 回目のまま）。
- 変えない：B層（`Shared\`）・SQL・`OrdTfBaseForm.cs`（親クラス）・`OrdTfList`・`OrdTfDetail`・`app.config`・テスト（`WSClientWin_sample.E2ETests`）・テスト仕様の期待。

## 使用スキル
`opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`（編集できる `DataGridView`・`DataError` の握りつぶし・グリッド内ボタン列は自動結線の対象外）・`opentouryo-batch-update`・`opentouryo-p-call-business`・`opentouryo-comment-convention`。**注：最初の実装では、スキルを着手の前に読み込み直していなかった（段 2 の土台の作りと実測を土台に進めた）。段 4 の差し戻し（指摘 4）の後に、上の 6 つのスキルを読み、下の「スキルと違う作り」に整理した。**

## 手順（段 2 の土台から、段 4 で足したもの）
1. **商品列**：`DataGridViewComboBoxColumn`（`DisplayMember` ＝商品名・`ValueMember` ＝商品 ID。**値の型は int**＝規約 36 回目の決定 6）。選択肢は、先頭が空の項目＋B層が返した廃番でない商品。**廃番の既存明細・商品マスタに無い明細は、その行のセルにだけ**選択肢を足す（セルごとの `DataSource`）。
2. **確定の受け方**（規約 36 回目の決定 5）：商品の選択は `CurrentCellDirtyStateChanged` で `CommitEdit` して選んだ時点で確定。反映・再計算は `CellValueChanged` を起点にする。読み込み・行の追加はバインドで入れる（`loading`・`suppress` の間は処理しない。読み込みで `EV-ORD-306` を走らせない）。自動入力は行（`DataRow`）へ書き、再計算は 1 回。同じ値では処理しない（`PrevProductId` と比べる）。
3. **商品の選択**（`EV-ORD-306`）：空→行の値を空に／重複→直前の選択へ戻してエラー／読み込み時に商品マスタに無かった商品の選び直し→読み込み時の行に戻す（サーバを呼ばない）／それ以外→B層 `OrdTfProduct` を呼び、単価・在庫を反映。**呼び出しの間は、表全体（`Enabled`）と `btnAddLine` を止め**、`finally` で戻す（決定 4）。
4. **単価・割引率・数量の確定**（`EV-ORD-307`）：違反（数値でない入力を含む。列は文字列）は、そのセルの `ErrorText` と、表のすぐ下の `Label`（`pnlLinesError`・`lblLinesError<k>`。「行 N の<項目>：…」）に出し、再計算しない。直すと消える（決定 A-2・DEC-CMN-19）。表の下の文は、行の追加・削除のたびに振り直す。
5. **行削除**：ボタン列（`DataGridViewButtonColumn`）。明細が 1 行のときは、`CellPainting` で灰色（非活性）に描き、押されたら削除せず `EV-ORD-305` 手順 1 のメッセージを出す（決定 3）。削除した既存行は `deletedOriginals` に記録して保存の削除対象にする。
6. **空の選択肢を利用者が確定できる作り**（テスト仕様 9 章 8）：空の選択肢の値は **0**（NULL の項目は、コンボボックス列の確定で選べなかった：実測）。`CellParsing` で、表示の文字が空なら 0 にする。保存・変更あり判定へは、0 を空として扱う（`Cell`）。
7. **保存・キャンセル**：表のセルを `SaveLines` に詰める（`OriginalProductID`・元の単価・割引・数量を持つ）。変更あり判定は行数・各セルの文字を読み込み時と比べる。サーバが返す `Lines[i].*` の違反は、該当の行・項目の違反として持ち、表の下に出す。
8. **メッセージ領域**：サーバの行＋重複のエラー＋1 行のときの行削除のエラー＋在庫超過・商品マスタに無い明細の警告（同じ文言は重ねない）。

## 実装の決定（仕様に無い作り）
- 行の識別は、行番号でなく行のデータ（`DataRow`）。画面の状態（現在の商品・在庫・直前の選択・元の商品・違反）は `RowInfo` に持ち、`DataRow` をキーにする。
- 商品の選択の処理は、`CellValueChanged` から `BeginInvoke` で、編集の確定が終わってから行う（呼び出しの間に表を止める・直前の選択へ戻すため）。直前の選択へ戻すのも、編集を終えてから行のデータへ書く。
- 空の選択肢の値を 0 にする（上の 6）。

## 確かめ
- テスト：`OrdTfEdit*Tests`（`WSClientWin_sample.E2ETests`）。影響するクラス＝足した・変えたテストのクラス（Screen・Save・Message・Nav）。全件は段 4 のレビュー役の 1 回。
- 壊す確かめ：実装の該当箇所を 1 か所ずつ壊し、落ちるケースと落ち方を確かめて戻す（報告に書く）。
- 目で見る確認：36-1〜36-7（`docs/plan/test3-testfirst-OrdTf-visual-check.md`）。

## スキルと違う作り（段 4 の差し戻し 指摘 4 で整理）
スキル `opentouryo-winforms-crud-screens`・`opentouryo-layer-p-winforms-event`・`opentouryo-batch-update`・`opentouryo-p-call-business`・`opentouryo-layer-p-winforms-screen`・`opentouryo-comment-convention` を読み直した。

- **直した**：保存の詰め（`DoSave`）・変更あり判定（`Snapshot`。キャンセルの確認の前に使う）・「明細行追加」・行削除の前の確定を、`EndEdit()` だけから **`CommitGridEdits()`**（`EndEdit()`＋`BindingContext[linesTable].EndCurrentEdit()`）に直した。`EndEdit()` はセルの編集しか確定せず、行の保留の編集を確定しないため（スキル）。商品の処理の中（`CellValueChanged` から呼ぶ `OnProductChanged`）の `EndEdit()` は、再入を避けるため、セルの確定だけにとどめた。
- **スキルと違うが、理由があって変えない**：
  - **`BindingSource` を挟まず、`DataTable` を `DataGridView.DataSource` に直接バインドする**。`CurrencyManager` は `BindingContext[linesTable]` で取れるので、確定の効果はスキルと同じ。明細の行は、B層へ表（`DataTable`）で渡さず、`OrdTfSaveLine` の一覧に詰めて渡す（元の値を持つ）ので、`RowState` のバッチ更新（`opentouryo-batch-update`）は使わない。このため、行削除は `DataRowView.Delete()`（`Deleted`）でなく `Rows.Remove()` で行い、削除した既存の行は `deletedOriginals`（元の商品）に記録して保存で渡す（楽観排他・削除の対象を B層が決められる）。
  - **B層を呼ぶ商品の選択を、`CellValueChanged`（標準の .NET イベント）から呼ぶ**。スキル `opentouryo-layer-p-winforms-event` は、B層を呼ぶイベントはフレームワークの結線に載せる（対応外のイベントは隠しボタンの `DoClick`）ことを勧める。この画面群は、一覧の `DataGridView`（見出し・リンクの押下。`OrdTfList.cs`）が、同じく標準の .NET イベントから B層を呼ぶ作りで、アプリの `Application.ThreadException`（`Program.cs`）が例外を受ける。同じ作りにそろえた。隠しボタンへの切り替えは、`IsBusy`・2 回目の選択の戻し（決定 3）・呼び出しの間の表の停止（決定 4）の前提を組み直すことになる。**決定 7 の答え（人〔作者〕）：方針は案 1（隠しボタン〔`HiddenButton.DoClick()`〕でフレームワークの結線に載せる。スキルどおり）。ただし直しは別の回で行い、この 36 回目は今の作り（標準のイベントから直接呼ぶ）のまま Green を終える**（今の画面は、31・32・35・36 回目の顧客の選択・一覧の見出しと受注 ID の押下・商品の選択。まだ直していない。規約 `cmn-framework.md`「WindowsForms」36 回目の決定 7）。
  - **接頭辞の自動結線の対象外の `DataGridView`・ボタン列**：スキルのとおり、`CellContentClick` で拾う（行削除）。`DataError` は握りつぶす（スキルのとおり）。
- **行削除のボタン列は、`DataGridViewButtonColumn` で、1 行のとき灰色に描く**（`CellPainting`。決定 3）。スキル「行内ボタンは原則不要」に対し、仕様（`SC-ORD-03-B02`）が行ごとの削除ボタンを決めているので、置く。

## 呼び出しの間の表の停止とフォーカス（段 4 の差し戻し 指摘 5）
表を無効にすると、Windows Forms はフォーカスを次のコントロールへ移す。**呼び出しの前に、表にフォーカスがあったか・今のセルを覚え、有効に戻した後（`finally`）に、表へフォーカスと今のセルを戻す**（`SetGridBusy`）。呼び出しの間に行が減っていたり、閉じていたら戻さない。目で見る確認 36-5 に「選んだ後、フォーカスが表のそのセルに残る」を足した。

## 表の下の違反の領域の高さ（段 4 の後の直し）
表の下の違反の `Label` は 1 件 18 の高さで縦に並ぶ。領域（`pnlLinesError`）の高さは、違反の件数に合わせて伸ばす（最低 60）。下のキャンセル（`btnCancel`）は、領域の下 10 に置き直して重ねない。画面の内容の領域（`pnlContent`）は `AutoScroll` にして、伸びても全件を見られる。DEC-CMN-19（違反の文言は操作せずに見える形で出す）による。目で見る確認 36-3 に「4 件以上でも、すべて見える」を足した。
**スクロールの座標（段 4 の後の直し）**：`pnlContent` を `AutoScroll` にすると、子の `Top` は表示の座標になる。キャンセルの下限の 700 に、スクロールの分（`AutoScrollPosition.Y`。0 以下）を足した。`pnlLinesError.Top` も同じ表示の座標なので、そのまま足してよい。実機では試していない（目で見る確認 36-3 に足した）。
