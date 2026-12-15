# 計画：受注詳細（登録・編集）と一覧・詳細からの遷移・ケース 5（OrdTfEditCase5。WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）

対象の仕様：[test3-testfirst-OrdTfEditCase5.md](../spec/test3-testfirst-OrdTfEditCase5.md)。テスト仕様：[test3-testfirst-OrdTfEditCase5-winforms-tests.md](../spec/test3-testfirst-OrdTfEditCase5-winforms-tests.md)（承認済み。2 章の契約に従う）。規約：[cmn-framework.md](../spec/cmn-framework.md)「WindowsForms」（35 回目の決定 1〜3 を含む）。仕様：NorthwindDbSampleSpec@e4cb4ad。
段 3（計画）・段 4（実装〔Green〕）。**B層・SQL・`Shared\` は変えない**（`OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave`・`OrdTfDetail` は作成済み）。親クラス 1・2 は直さない。`OrdTfBaseForm`・`OrdTfState`・`app.config`・通信制御の定義・起動の振り分け・テストの基盤は**変えない**（変えると全件に当たるため）。

## 1. 使うスキル
`opentouryo-layer-p-winforms-screen`（画面コードクラス。`UOC_FormInit`）・`opentouryo-layer-p-winforms-event`（`btn` の自動結線。`UOC_btnXxx_Click`）・`opentouryo-winforms-crud-screens`（編集の画面・確認の `MessageBox`）・`opentouryo-screen-transition`（主画面の切り替え。`OrdTfNavigator.Switch`）・`opentouryo-transmission`（サービス論理名の呼び出し。`CallController`）・`opentouryo-p-call-business`（引数クラス・`ErrorFlag`）・`opentouryo-comment-convention`（ファイルヘッダ・XML doc）・`opentouryo-app-design`（設計事項の漏れ防止。3 章）。

## 2. 対象ファイル（`WS_sample\WSClient_sample\WSClientWin_sample\`）
| ファイル | 内容 |
| --- | --- |
| `OrdTfEdit.cs`（新規・BOM 付き） | 受注詳細（登録・編集）の Form。`OrdTfDetailCarry`（次に開く詳細の知らせ）も同じファイル |
| `OrdTfList.cs`（変更） | `btnNew` の処理：最後に実行した検索の条件を保持（`SaveState`）し、`OrdTfEditInit`（`Mode` = `new`）を読んで `OrdTfEdit` へ（`EV-ORD-107`） |
| `OrdTfDetail.cs`（変更） | `btnEdit` の処理（`EV-ORD-202`・`DEC-ORD-107`）。`btnEdit` の活性（出荷日が NULL のとき）。詳細の表示のとき `OrdTfDetailCarry` の知らせを出す |
| `WSClientWin_sample.csproj`（変更済み） | `OrdTfEdit.cs` を `Compile` に |

## 3. 手順
1. 画面を組み立てる（`OrdTfEdit` のコンストラクタ）：2.1 の名前（受注情報・出荷先・項目の直下の違反の `Label`・明細の見出し・`btnAddLine`・`btnCancel`・小計・合計）を置く。**明細の行は行ごとのコントロール**（決定 1）で、行の領域（`pnlLines`）に動的に作る。
2. 読み込み（`Populate`）：呼び出し側が読んだ `OrdTfEditInit` の戻り値で、選択肢・値・明細の行を設定する。**最後に `lblOrderId` を設定する**（読み込みの終わりの印）。登録の初期値は受注日＝当日・送料＝0・空行 1 行（割引率 0・数量 1）。
3. 顧客・商品の選択（`SelectedIndexChanged`）：サーバ（`OrdTfCustomer`・`OrdTfProduct`）を `RunGuarded` の中で呼ぶ。`ERR-NOTFOUND` は保持された一覧状態の一覧へ。呼び出しの間の 2 回目の選択は、1 回目の選択に戻す（決定 3）。同じ選択の通知が続けて来ても 1 回だけ処理する。
4. 金額の再計算・在庫の警告・重複の検査・変更の有無は P層（`decimal`・四捨五入）。違反は項目の直下の `Label` に出す（決定 2）。サーバが出した行（保存の結果）と、画面が足し引きする行（重複・在庫超過・商品マスタに無い明細）を別に持ち、共通メッセージ領域へ合わせて出す。
5. 保存（`OrdTfSave`）：入力の文字列と、読み込み時の値（`Original*`）・削除した既存の行を渡す。結果で、詳細（照会）へ（完了の情報を運ぶ）・一覧へ（`ERR-NOTFOUND`）・画面に留まる（検証エラー・競合の再表示）・詳細へ（出荷済）に分ける。
6. キャンセル：読み込んだ入力の値と今の値を比べ、違えば確認（`MessageBox`・`YesNo`）。編集は詳細へ、登録は一覧へ。

## 4. 実装の決定（仕様の振る舞いは変えない。作り方だけが変わること）
- **モードの渡し方**：`new OrdTfEdit(mode, orderId, init)`。呼び出し側が読み込み（`OrdTfEditInit`）を先に行う（一覧の `btnNew`・詳細の `btnEdit`）。窓は `OrdTfNavigator.Switch`（32 回目の決定 4）。
- **次に開く詳細の知らせ**：**`OrdTfState` を変えず**（変えると全件に当たる）、`OrdTfDetailCarry`（`OrdTfEdit.cs` の静的クラス）に持つ。`OrdTfDetail` が `UOC_FormInit` で 1 回だけ取り出す。
- **値の確定**：`TextChanged` で再計算・検証する（テスト仕様 1.1。`ValuePattern.SetValue` はフォーカスを動かさないので、フォーカスの移動に頼る作り〔`Validated`〕は通らない）。入力の途中の値でも検証の違反が出る（`-` だけ、など）。
- **確認ダイアログ**（出荷先の上書き・キャンセル）：UIA の呼び出しの中でなく、`BeginInvoke` でメッセージ ループから出す（32 回目の実測）。
- **同じ選択の通知**：`ddlCustomer`・`ddlLineProduct<N>` は、UIA の選択で `SelectedIndexChanged` が続けて 2 回来た（実測）。**確定した選択のインデックス（`lastCustomerIndex`・`Line.PrevIndex`）と同じなら無視する**（2 回目の要求・確認が二重に出ない）。
- **詳細の「編集」**：押した時点で `OrdTfDetail` を読み直して判定し、出荷済なら詳細を最新に表示し直してエラーを出す（`DEC-ORD-107`）。未出荷なら `OrdTfEditInit`（`edit`）を読んで編集画面へ。読み込みで出荷済・`ERR-NOTFOUND` と分かったら、それぞれ詳細・一覧へ。
- **競合の再表示**：`ERR-CONFLICT` は `OrdTfEditInit`（`edit`）で最新を読み直す。再表示で出荷済と分かれば詳細へ（エラー 2 行。`DEC-ORD-87`）、消えていれば一覧へ（エラー 2 行。`DEC-ORD-93`）、そうでなければ画面を組み直してエラー 1 行を出す（入力は捨てる。`DEC-ORD-34`）。
- **行の名前**：上から 1 始まりで詰めて振る（削除・追加のたびに振り直す）。行削除は `cmdLineRemove<N>`（`btn` を接頭辞にしない＝自動結線の対象外）。明細が 1 行のとき非活性。
- **既定のボタン（Enter）**：保存を割り当てない。
- **詳細の「編集」の出荷済の分岐で読み直しが失敗したとき**（段 4 の承認後の直し）：`OrdTfEditInit` が出荷済を返した後の詳細の読み直しが `ErrorFlag` なら、出荷済のエラーは出さず、`ErrorMessage` を `OrdTfState.Pending` に足して一覧へ戻す（`DEC-ORD-95`・`DEC-ORD-94` (ii)）。2 回の呼び出しの間の競合でしか起きず、E2E では時機を固定できないので、ケースは作らない（テスト仕様 8 章）。

## 5. 設計事項の漏れ防止（`opentouryo-app-design`）
層：P層だけ（B層・D層は変えない）／例外：業務エラーは戻り値の `ErrorFlag`・`ErrorMessageID`（`MsgIdNotFound`・`MsgIdConflict`・`MsgIdShipped`）／トランザクション：B層（保存の 1 トランザクション。分離レベルはサーバ側）／メッセージ：文言は仕様のとおり（`DEC-CMN-01`）／多重クリック：`RunGuarded`（31 回目の決定 2）／画面遷移：主画面の切り替え・一覧状態は `OrdTfState`（32 回目の決定 4・7）／国際化・ログ：変更なし（B層の既存のログ）。
