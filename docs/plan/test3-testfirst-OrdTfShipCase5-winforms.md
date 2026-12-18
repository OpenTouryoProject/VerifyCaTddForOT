# 計画：出荷ステータス更新ダイアログ・ケース 5（OrdTfShipCase5。WSClientWin_sample）

対象：[テスト仕様](../spec/test3-testfirst-OrdTfShipCase5-winforms-tests.md)（承認済み。コミット b7cfab6）。規約：`docs/spec/cmn-framework.md`「WindowsForms」38 回目の決定 1・2（コミット 640a386）。
使用スキル：`opentouryo-layer-p-winforms-screen`（画面コード・BaseForm）・`opentouryo-layer-p-winforms-event`（隠しボタン・自動結線）・`opentouryo-winforms-crud-screens`（子画面 `ShowDialog(this)`）・`opentouryo-screen-transition`・`opentouryo-p-call-business`（3 層は `CallController.Invoke`）・`opentouryo-comment-convention`（ファイルヘッダ・XML doc）・`opentouryo-app-design`（設計事項の漏れ防止）。

**計画を書き終えた時刻：2026-12-18 19:30:43（実装に着手する前）**

## 1. 範囲と対象ファイル（変えるのは P層の 3 ファイルだけ。B層・ケース 1〜3・親クラス 1・2・app.config・Program.cs は変えない）
| ファイル | 内容 |
| --- | --- |
| `WSClientWin_sample\OrdTfShip.cs`（書き直し） | 出荷ダイアログ（`SC-ORD-04`）。`OrdTfBaseForm` を継承した子 Form。`ShowDialog(this)` で開く |
| `WSClientWin_sample\OrdTfList.cs` | 操作列（10 列目。`DataGridViewButtonColumn`）・隠しボタン `btnHdnShip`・ダイアログを開く UOC・閉じた後の再検索。窓を広げる（M2） |
| `WSClientWin_sample\OrdTfDetail.cs` | `btnShip`（画面上部）・ダイアログを開く UOC・閉じた後の最新化。**先頭の BOM の 2 重を 1 つに直す** |

## 2. 設計事項（`opentouryo-app-design` の漏れ防止）
- **層**：P層だけ。B層（`OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel`）は作成済みで、`CallBusiness`（3 層 C/S。`CallController.Invoke(論理名, pv)`。分離レベルはサーバ側）で呼ぶ。トランザクション境界は B層。
- **例外・エラー**：業務エラーは `ErrorFlag`（`ErrorMessageID` で分岐：`MsgIdNotFound`・`MsgIdConflict`・`MsgIdShort`・`MsgIdValidation`・`MsgIdNotShipped`）。システム例外は `UOC_ABEND`（基盤）を通って再スローされ、`Application.ThreadException` が受ける（残す）。
- **結線（規約 36 回目の決定 7・37 回目の決定 1・38 回目の決定 2）**：
  - 一覧の行のボタン（自動結線の対象外）は、`CellContentClick` で `IsBusy` の判定と行の識別（受注 ID）のフィールド設定だけを行い、隠しボタン `btnHdnShip.DoClick()` で `UOC_btnHdnShip_Click` に渡す。UOC の中（`RunGuarded`）で `ShowDialog(this)` し、閉じた後の再検索（`DoSearchRetained`）もその UOC の中で行う。隠しボタンはコンストラクタで足す。
  - 詳細の `btnShip`・ダイアログの `btnMain1`・`btnMain2`・`btnClose` は接頭辞 `btn` の通常のボタン（`UOC_btn…_Click`）。
  - **子画面の B層（初期表示・確定・取消）は、子画面自身の UOC**（`UOC_FormInit`・`UOC_btnMain1_Click`・`UOC_btnMain2_Click`）で行う。元画面の UOC から子画面の B層を直接呼ばない。
  - 取消の確認（`MessageBox`・YES/NO）は `UOC_btnMain2_Click` の中で出し、「はい」で B層を呼ぶ（`BeginInvoke` で遅らせない）。確定は確認なし。
- **多重クリックの抑止（規約 31 回目の決定 2）**：`RunGuarded`・`IsBusy`（`OrdTfBaseForm`）を使う。取消は `IsBusy` なら確認を出さずに捨てる。
- **画面の遷移（規約 32 回目の決定 4・7）**：ダイアログは子画面（主画面を切り替えない）。詳細が `ERR-NOTFOUND` で一覧へ戻るときだけ `OrdTfState.Pending` に積んで `OrdTfNavigator.Switch(this, new OrdTfList())`（DEC-ORD-28・52・91）。サービス論理名は `OrdTfState.Transmission` を引き継ぐ（ダイアログも `InitTransmission()`）。
- **メッセージ（規約 31 回目の決定 1・DEC-CMN-05）**：共通メッセージ領域は BaseForm の `SetMessages`。完了・`ERR-NOTFOUND` は**元画面**の領域（一覧は `DoSearchRetained` の prefix、詳細は `ShowDetail` の errors）。ダイアログに留まるエラー（在庫不足・競合）はダイアログの領域。項目単位の違反は `lblShippedDateError`・`lblShipViaError`・`lblFreightError`（共通領域に出さない）。
- **日付（規約 31 回目の決定 3）**：`TextBox` に `yyyy/MM/dd`。入力をそのまま B層に送る（検証は B層）。
- **キー（規約 38 回目の決定 1）**：`CancelButton = btnClose`（Esc）。`AcceptButton` は置かない（Enter は何もしない）。
- **一覧状態・ページ**：再検索は保持した条件（`p*` のフィールド）と `pPageNo`（ページが無くなれば B層が最終ページへ。DEC-ORD-23）。入力欄は触らない。
- **画面の体裁**：ダイアログ `FormBorderStyle = FixedDialog`・`CenterParent`・最大化/最小化なし・タスクバーに出さない。内訳は読み取り専用の `DataGridView`（`DataSource` に `DataTable`）。不足の行は背景色（一覧の納期遅延と同じ `LateColor`）。出荷済のときは `Visible = false`。詳細は目で見る確認（38-x）。
- **セッション・認証・ログ・国際化**：変更なし（既存の基盤。ACCESS ログは基盤が結線で出す）。
- **コメント規約**：新規・書き直しの `.cs` は UTF-8 BOM 1 つ・ファイルヘッダ（バナー＋更新履歴）・XML doc。

## 3. 実装の決定（テスト仕様 5.3 の写し。人に上げない）
1. ダイアログの結果の受け渡し：公開プロパティ `Outcome`（`Closed`／`Done`／`NotFound`）と `ResultMessage`。元画面は `ShowDialog` の戻りの後で読む。
2. `OrdTfShipInit` はダイアログ自身の `UOC_FormInit` で呼ぶ。`ERR-NOTFOUND` のときは `Outcome = NotFound`・`ResultMessage` を置いて、自分を閉じる（`BeginInvoke` で `Close()`。B層の呼び出しではないので `BeginInvoke` でよい）。競合の再表示も自分で `OrdTfShipInit`。
3. 一覧：操作列 `colShip`（幅 90）・表示名は行ごと（`ShippedDate` がある行は「出荷変更」。DEC-ORD-50）・`SortableColumns` に入れない。**窓を広げる**（`ClientSize` 1100 × 760。列 0〜8 の幅は変えない。M2）。
4. 詳細：`btnShip` を `btnEdit` の下（860, 186）に置く。
5. ダイアログの入力と表示の更新は 1 つの `Render(rv)` にまとめ、競合の再表示も通す。

## 4. 手順
1. 計画（この文書）→ 2. `OrdTfShip.cs` → 3. `OrdTfList.cs` → 4. `OrdTfDetail.cs`（BOM 修正含む）→ 5. msbuild → 6. 影響するクラスを流す（新しい 4 クラスと、一覧・詳細を開く既存クラス）→ 7. 壊す確かめ（K1〜K24）→ 8. 目で見る確認 38-x を `docs/plan/test3-testfirst-OrdTf-visual-check.md` に足す。
