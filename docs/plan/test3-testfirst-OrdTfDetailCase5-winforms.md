# 計画：受注詳細（照会・削除）と一覧からの遷移・復帰・ケース 5 OrdTfDetailCase5（ケース5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCase5.md](../spec/test3-testfirst-OrdTfDetailCase5.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCase5-winforms-tests.md](../spec/test3-testfirst-OrdTfDetailCase5-winforms-tests.md)（NorthwindDbSampleSpec@fe9d46c。段 2 承認済み・コミット 0e62a25）、決定のレポート：[test3-testfirst-OrdTfDetailCase5-decisions.md](../spec/test3-testfirst-OrdTfDetailCase5-decisions.md)。
B層（`Shared\`）・SQL・ケース 1〜3・親クラス 1・2・テスト（`WSClientWin_sample.E2ETests\`）は**変えない**。作るのは P層（`WSClientWin_sample`）だけ。

## 1. 作るもの

| # | 作るもの | 内容 |
| --- | --- | --- |
| 1 | 受注詳細 `OrdTfDetail`（SC-ORD-02） | `OrdTfBaseForm` を継承。受注情報（I01〜I16）・明細 `dgvDetailList`（I17。7 列）・小計・送料・合計（I18〜I20）・削除（`btnMain1`。確認は `MessageBox` の `YesNo`）・`btnBack`（一覧へ戻る）。`EV-ORD-201`・`203`・`206` |
| 2 | 一覧の変更 `OrdTfList` | 受注 ID の列を `DataGridViewLinkColumn`、`CellContentClick` で詳細へ（`EV-ORD-106`。決定 5）。遷移の前に一覧状態を保持。復帰は、保持した状態で一覧を開き直して再検索（`EV-ORD-101` 手順 3・4、`EV-ORD-206`） |
| 3 | 画面の切り替えと一覧状態の保持 | `OrdTfState`（新規。静的な保持オブジェクト 1 か所）：一覧状態（検索条件・並べ替え・ページ）・サービス論理名の選択・次の一覧に出す知らせ。`OrdTfNavigator`（`Program` の主画面の切り替え）。決定 4（案 1）・決定 7 |
| 4 | BaseForm の変更 `OrdTfBaseForm` | サービス論理名の初期化（項目・既定・保持した選択）を BaseForm に移す（一覧と詳細で共通。選択が変わったら `OrdTfState` へ保存。決定 7）。共通メッセージ領域を、エラー → 警告 → 情報の順に並べる（安定。`SetMessages` に足す） |
| 5 | `Program.cs` | `StartContext` を、画面の切り替え（`MainForm` を替えてから前の窓を閉じる）に使えるよう、静的に参照できるようにする（最後の窓を閉じたら終了する挙動は変えない） |
| 6 | `WSClientWin_sample.csproj` | `OrdTfDetail.cs`（段 2 で足した）に加え、`OrdTfState.cs` を足す |

## 2. 対象ファイルと実装の決定（作り方。人に上げない）

| 対象 | 直し方 |
| --- | --- |
| `OrdTfState.cs`（新規） | 静的クラス。`HasList`・`CustomerID`・`EmployeeID`・`OrderDateFrom`・`OrderDateTo`・`ShippedStatus`・`PageNo`・`SortColumn`・`SortDescending`（最後に実行した検索の状態）、`Transmission`（選んだ論理名。未選択は null＝構成の既定）、`Pending`（次に開く一覧の共通メッセージ領域に出す知らせ。一覧が 1 回だけ取り出して消す＝`DEC-CMN-17`：次の操作の応答では出さない）。Web の Session に当たるもの（決定 4 の条件 1）。画面ごとに散らさない |
| `Program.cs` | `StartContext` のコンストラクタで静的な参照を持つ。`OrdTfNavigator.Switch(from, to)`：`MainForm = to` → `to.Show()` → `from.Close()`（主画面を替えてから閉じるので、プロセスは終わらない。利用者が最後の窓を閉じたときは終わる＝決定 4 の条件 3） |
| `OrdTfBaseForm.cs` | `InitTransmission()`：項目の追加（`ordTfInProcess`・`ordTfWebApi`）、選択（`OrdTfState.Transmission`、無ければ環境変数 `OrdTfDefaultTransmission` → `app.config` → `ordTfInProcess`）、`SelectedIndexChanged` で `OrdTfState.Transmission` へ保存（ユーザの選択も E2E の `SelectCombo` も同じイベント）。`CallBusiness`（共通。選択中の論理名で同期呼び出し）を一覧から移す。**共通メッセージの並べ替え**（エラー → 警告 → 情報。安定）を足す |
| `OrdTfList.cs` | ① 先頭列は `DataGridViewLinkColumn`（段 2 の土台のとおり）。`CellContentClick`（`e.ColumnIndex == 0`）で `RunGuarded(DoOpenDetail)`：`SaveState()`（実行した検索の状態を `OrdTfState` へ。検証エラーで中断した検索は保持を更新しない＝`p*` は成功したときだけ更新。`DEC-ORD-03`・`04`・`19`）→ B層 `OrdTfDetail` を呼ぶ → 成功なら `OrdTfNavigator.Switch(this, new OrdTfDetail(rv))`、`ERR-NOTFOUND` なら `Pending` に（エラー）を入れて新しい一覧へ（保持した状態で戻る。`DEC-ORD-28`）、それ以外のエラーはこの画面のメッセージ領域に出す。② `UOC_FormInit`：`InitTransmission`、選択肢の構築、**`HasList` なら保持した状態を入力欄・`p*` に戻して**から `DoSearchRetained(保持したページ, Pending)`（ページが無くなっていたら B層が最終ページにする→`ShowList` が `p*` を更新＝保持するページ番号も最終ページ。`DEC-ORD-104`）。③ メッセージは、`Pending` と検索の結果（0 件の知らせ）を合わせ、エラー → 警告 → 情報の順に出す |
| `OrdTfDetail.cs`（段 2 の土台を置き換え） | コントロールは**コンストラクタで**作る（`btn` の自動結線のため）。受け取った B層の戻り値（`OrdTfReturnValue`）で表示：日付 `yyyy/MM/dd`、金額 `#,##0.00`、割引率は百分率（整数なら `15%`・端数があれば `12.5%`。`DEC-ORD-25`）、価格は小数第 3 位を四捨五入して 2 桁（`DEC-ORD-26`）、在庫 NULL は空、送料 NULL は空。**ラベルは文字と `AccessibleName` を同時に書く**（空のラベルの UIA の `Name` が隣のラベルになるのを防ぐ。31 回目の実測）。警告：商品マスタに無い明細が 1 行以上あれば `MsgMissing`（`DEC-ORD-73`）を 1 つ。`btnMain1`＝削除（キャプション「削除」。`ShippedDate` が NULL のとき活性＝`DEC-ORD-78`）。`btnMain2`〜`5` は非活性（既定）。`UOC_btnMain1_Click`：呼び出しの最中・確認の最中（`deletePending`）なら何もせず、そうでなければ**`BeginInvoke` でメッセージ ループから出し、その中で `RunGuarded`**（UIA の `Invoke` の中で `MessageBox` を出すと、閉じるまで外から読めないため。実装の決定の項）。`RunGuarded` の中で `MessageBox.Show(this, "受注 ID n を削除します。よろしいですか？", "削除の確認", YesNo, Question)`（「いいえ」なら何もしない）→ 「はい」なら `OrdTfDelete`（受注 ID と、読み込んだときの `RowVersion`）。成功：`Pending` に（情報「受注 ID n を削除しました。」）→ 新しい一覧へ。`ERR-NOTFOUND`：`Pending` に（エラー）→ 新しい一覧へ。`ERR-CONFLICT`・出荷済の `ERR-BIZ`：詳細を読み直して表示し（`RowVersion` も更新）、メッセージ領域をエラー → 警告（`MsgMissing`）の順に作り直す（警告は重ねない）。読み直しで `ERR-NOTFOUND` なら、保持した状態の一覧へ戻り、**(i) `ERR-CONFLICT` で止まったときは `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行、(ii) 出荷済の `ERR-BIZ` で止まったときは `ERR-NOTFOUND` の 1 行だけ**を運ぶ（出荷済のエラーは出さない。`DEC-ORD-105`・決定 8。段 4 の追随で直した）。`UOC_btnBack_Click`：`RunGuarded` で新しい一覧へ。**確認と削除を `BeginInvoke` の中の `RunGuarded` に置く**のは、サーバの呼び出しの間に積まれた 2 回目の押下が、呼び出しの後に確認を再び出さないため（旗が立っている間に `DoEvents` で捨てる。入口の `deletePending`・`IsBusy` も二重に捨てる。`ERR-CONFLICT` で詳細に留まる道。XD-4） |
| `WSClientWin_sample.csproj` | `OrdTfState.cs` を足す |

**実装の決定（作り方）**

- **画面の切り替え（決定 4・案 1）**：詳細へ行くときは一覧を閉じ、戻るときは詳細を閉じて**新しい一覧**を開く。窓は閉じる（隠さない）ので、E2E の「操作できる一覧の窓が残らない」を満たす。閉じる前に `MainForm` を替える（閉じて終わりにならない）。
- **多重クリックの抑止（31 回目の決定 2）**：詳細の読み込み・削除・一覧への復帰は `RunGuarded`（既存。`finally` で `DoEvents`・旗を戻す）。窓が閉じる道は、積まれた 2 回目が破棄された窓宛てで捨てられる（テスト仕様 8 章）。
- **削除の確認は、メッセージ ループから出す**（段 4 の実測。実装の決定）：`UOC_btnMain1_Click` は、呼び出しの最中・確認の最中（`deletePending`）なら何もせず、そうでなければ `BeginInvoke` で確認と削除（`RunGuarded` の中）を回して、すぐ戻る。`MessageBox` を UIA の `Invoke` の呼び出しの中で出すと、閉じるまで外からの UIA の読みが時間切れになり、テストが確認ダイアログを読めない。サーバの呼び出しの間に積まれた 2 回目の押下は、呼び出しの後（旗が立っている間の `DoEvents`）にハンドラへ来て、`deletePending` で捨てる（確認を再び出さない）。
- **窓の題名**：基盤が `Text` を括弧で囲むので、`UOC_FormInit` で「受注詳細」「受注一覧」に戻す（E-1 の期待は一覧の題名）。
- **受注 ID のクリックの点**：リンク列の文字（右寄せ）。列の幅 70 px・右寄せ・フォントは変えない（段 2 の実測：右端から 15 px）。変えるときは、テスト仕様 1.4 と `OpenDetail` を見直す。
- **詳細の高さ**：`dgvDetailList` は、**テスト仕様 2.1 の契約どおり、20 行が一度に見える高さ**（見出し 24 px ＋ 22 px × 20 行 ＝ 464 px。実装は 466 px。UIA の読み取りのため。31 回目 2.5）。BaseForm の既定（`ClientSize` 1000 × 760）に収まらないので、詳細の `ClientSize` を 1000 × 960 にする（1920 × 1080 の画面に収まる）。小計・送料・合計と `btnBack` は表の下（`btnBack` は `dgvDetailList` より下）。段 4 のレビューの指摘（実装が契約と食い違っていた）で直した。
- **既定のボタン**：`AcceptButton` を置かない（Enter が削除を押さない。テスト仕様 8 章の実装の決定）。
- **メッセージの文言**：`MsgMissing`・削除の完了は P層の定数。`ERR-*` の文言は B層の戻り値（`ErrorMessage`）をそのまま出す。判定は B層のメッセージ ID（`OrdTfBusiness.MsgIdNotFound`・`MsgIdConflict`・`MsgIdDeleteShipped`。クライアントは `WSServer_sample` を参照している）。
- 新規の `.cs` はファイルヘッダ（バナー・クラス情報・更新履歴の表）と XML doc、UTF-8 BOM（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-winforms-screen`（BaseForm・`UOC_FormInit`・static `UserInfo`）、`opentouryo-layer-p-winforms-event`（接頭辞の自動結線・`RcFxEventArgs`・標準イベント）、`opentouryo-screen-transition`（画面遷移・戻り先）、`opentouryo-transmission`（`CallController`・論理名）、`opentouryo-p-call-business`（引数クラス・`ErrorFlag`）、`opentouryo-app-design`（設計事項の確認：下の表）、`opentouryo-comment-convention`、`opentouryo-test-e2e-desktop`（確かめ方）。

| 設計事項（`opentouryo-app-design`） | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路 | P層は B層（`OrdTfDetail`・`OrdTfDelete`）を `CallController.Invoke(論理名, pv)`。D層は呼ばない。B層は変えない |
| 例外・エラー方式 | 業務エラーは `ErrorFlag`（`ErrorMessageID` で分岐）。エラーは共通メッセージ領域。未処理の例外は基盤のエラー画面（`Program.cs`）。ダイアログは削除の確認だけ |
| トランザクション境界 | B層（`OrdTfDelete` が 1 トランザクション）。P層は持たない |
| データアクセス方式 | 変えない |
| 共有情報・設定 | `OrdTfState`（静的。プロセスの中。保持するのは画面状態と論理名の選択だけ。ユーザ情報は `MyBaseControllerWin.UserInfo` のまま）。設定は変えない |
| 画面設計 | 共通メッセージ領域・フッタの 5 つのメインボタン・遷移だけのボタン（`btnBack`）はフッタの外・削除の確認・多重クリックの抑止・一覧状態の復元 |
| セッション・セキュリティ | 状態は静的（Web の Session に当たる）。削除の可否は B層が DB で確かめる（画面の活性は根拠にしない＝`DEC-ORD-78`） |
| 親クラス 1・2 | 触らない（`MyBaseControllerWin` を継承するだけ） |

## 4. 手順

1. 始めに、Northwind2 の件数と、外の E2E・残った IIS Express が無いことを確かめる。
2. 上のファイルを作る・直す。`WSClientWin_sample.csproj` を msbuild（`-restore -nr:false`）で組む。テストのプロジェクトを組む。
3. 小さな流しで、T-1・D-1・DEL-2 などから確かめる。**全件の流しは、始める前に司令役へ返す**。全件は、クラスごと・1 回 2 分ほど（6 件以下）の `--filter` で分け、件数の合計が `--list-tests` と一致することを確かめる。
4. 未測を実測してテスト仕様 1.5 に書き戻す：実クライアントの `MessageBox`、確認の「はい」の同期 `Invoke` のブロック、隠した・閉じた Form の UIA、XD-4 の参照の増分、受注 ID の押す点。
5. 壊す確かめ（テスト仕様 6 章）：1 か所ずつ壊して該当ケースが落ちることを確かめ、戻す（戻したファイルの更新時刻を今にして組み直す）。XD-4 は多重クリックの抑止を外して「予期しないダイアログが出ている：…」で落ちることも。戻した後に全件を流し直す（返してから）。
6. 終わりに、件数と、残った IIS Express・クライアントが無いことを確かめる。
7. **テストのファイルは変えない。** 直す必要があれば理由を書いて止まる。B層に足りないものが見つかったら、止めて返す。環境の事故でデータが残ったら、自分で消さずに止まって報告する。

## 5. 仮・未決

- なし（決定 1〜7 で決まっている）。規約「WindowsForms」への書き写しは、纏め者・次の回への引き継ぎ（テスト仕様 9 章）。
- 一覧状態（`OrdTfState`）は静的（プロセスに 1 つ）なので、将来、同じプロセスで複数の一覧を開く作りに変えるときは見直す。
