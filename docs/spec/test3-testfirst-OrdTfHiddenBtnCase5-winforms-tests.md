# テスト仕様：B層を呼ぶ標準のイベントを、隠しボタン経由に直す（ケース 5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）OrdTfHiddenBtnCase5

起こした仕様の版：NorthwindDbSampleSpec@5c92f0d（ブランチ proxy/ord-management。クローンで `git log -1`・`git branch --show-current` を確かめた。クローンは読み取りだけ）。**この回で、仕様（本文・決定記録）の変更は無い**（振る舞いを変えない回。EventSpec・UI_ElementsAndEventList・Decisions から、新しい期待は起こさない）。
規約：`docs/spec/cmn-framework.md`「WindowsForms」（最終の変更コミット 7d96ec2）。**根拠にする規約は 36 回目の決定 7**（自動結線の対象外のイベントから B層を呼ぶときは、隠しボタン〔`HiddenButton.DoClick()`〕でフレームワークの結線に載せ、`UOC_ABEND` とアクセスログを通す）と、**31 回目の決定 2・35 回目の決定 3・36 回目の決定 4**（多重クリックの抑止・2 回目の選択・呼び出しの間の表の操作。どれも作りを縛らない）。
スキル：`opentouryo-layer-p-winforms-event`（`references/snippets.md` を含む）・`opentouryo-layer-p-winforms-screen`・`opentouryo-winforms-crud-screens`・`opentouryo-test-e2e-desktop`（`references/inputs-and-grids.md`）・`opentouryo-p-call-business`・`opentouryo-exception`。フレームワークの実ソース（読むだけ）：`BaseControllerWin.cs`（`CMN_Event_Handler`）・`MyBaseControllerWin.cs`（`UOC_PreAction`・`UOC_AfterAction`・`UOC_ABEND`）・`HiddenButton.cs`。サンプル：`WSClientWin2_sample` の `btnHdnBtn1.DoClick()`（読むだけ）。
前の回：[36 回目のテスト仕様](./test3-testfirst-OrdTfEditGridCase5-winforms-tests.md)（以下「36」）・[35](./test3-testfirst-OrdTfEditCase5-winforms-tests.md)・[32](./test3-testfirst-OrdTfDetailCase5-winforms-tests.md)・[31](./test3-testfirst-OrdTfListCase5-winforms-tests.md)・[36 回目の決定のレポート](./test3-testfirst-OrdTfEditGridCase5-decisions.md)（決定 7・「次の回へ引き継ぐこと」）。決定のレポート：[test3-testfirst-OrdTfHiddenBtnCase5-decisions.md](./test3-testfirst-OrdTfHiddenBtnCase5-decisions.md)（司令役が書く）。
対象の仕様：[test3-testfirst-OrdTfHiddenBtnCase5.md](./test3-testfirst-OrdTfHiddenBtnCase5.md)。目で見る確認の一覧：`docs/plan/test3-testfirst-OrdTf-visual-check.md`（この回は 37-x を足す案を 9 章に書いた。一覧そのものは段 1 では直していない）。

> **この回の決まり（作者の方針）**：作りは仕様・規約・性能・保守で決め、**E2E（UIA）で読めるかを作りを選ぶ理由にしない**。読めない所は目で見る確認に回す。
> **この回の性質**：**振る舞い（仕様）も期待も変えない。変えるのは、B層を呼ぶイベントの受け方だけ**（HEAD 871bf41 では、標準の .NET のイベントから B層を直接呼び、フレームワークの結線〔`UOC_ABEND`・アクセスログ〕を通っていない）。したがって、**今ある E2E は「直した後も同じに通ること」を確かめる回帰**で、最初から通る（HEAD の実装で、36 回目の全件が B層 382 件×2・E2E 231 件すべて合格）。**直したことそのものを確かめる新しいケースは 5 章の HB 系**（アクセスログを読む）で、これが段 2 の Red になる。

---

## 1. 段 1 の調べ（HEAD 871bf41 の実コードと、フレームワークの実ソースの読み・実測）

### 1.1 B層を呼ぶ所の仕分け（結線の経路で 1 つずつ）

見つけ方：`CallBusiness`（`OrdTfBaseForm.cs`。`CallController.Invoke` の唯一の呼び口）の呼び出し元を、`WSClientWin_sample` の全 `.cs` で探し、そこへ至るイベントの経路を `UOC_*`（フレームワークの結線）か標準の .NET のイベントかで分けた。`CallController` を直接使う所は、`OrdTfBaseForm.CallBusiness` のほかは `Form1.cs`（別の見本の画面）・`AsyncFunc.cs`（基盤の非同期）だけ。

行は HEAD の行番号。**「経路」の `UOC` は、接頭辞 `btn` の自動結線（`UOC_btn…_Click`）か `UOC_FormInit`。**

| # | 画面 | 呼び出し元（B層のメソッド名） | 経路 | 直すか |
| --- | --- | --- | --- | --- |
| 1 | 受注一覧 | `UOC_FormInit`（`OrdTfInit`・L325）、初期の `DoSearchRetained`（L337） | UOC | 直さない |
| 2 | 受注一覧 | `UOC_btnMain1_Click` → `DoSearch`（検索・L428）／`UOC_btnClear_Click` → `DoClear`（L456）／`UOC_btnPageFirst・Prev・Next・Last_Click` → `DoMove`（L463〜484）／`UOC_btnNew_Click`（`OrdTfEditInit`・L440） | UOC | 直さない |
| 3 | 受注一覧 | **見出しの押下**：`dgvOrderList_MouseDown`・`MouseUp`（標準）→ `OnHeaderSelected` → `BeginInvoke` → `RunGuarded(DoSort)`（L556）→ `DoSearchRetained` → `CallSearch`（L728） | **標準のイベント** | **直す**（対象の仕様に在る） |
| 4 | 受注一覧 | **受注 ID の押下**：`dgvOrderList_CellContentClick`（標準・L301）→ `RunGuarded(DoOpenDetail)`（L307）→ `OrdTfDetail`（L392） | **標準のイベント** | **直す**（同上） |
| 5 | 受注一覧 | **ページ番号の入力欄の Enter**：`txtPageNo_KeyDown`（`TextBox.KeyDown`。標準・L488）→ `RunGuarded(DoMove)`（L502）→ `DoSearchRetained` | **標準のイベント** | **直す（対象の仕様の一覧に無く、この調べで見つけた。「ほかに見つかれば足す」に当たる）** |
| 6 | 受注詳細（登録・編集） | **顧客の選択**：`ddlCustomer.SelectedIndexChanged`（標準・L269 で結線、L874）→ `RunGuarded`（`OrdTfCustomer`・L891〜895） | **標準のイベント** | **直す**（同上） |
| 7 | 受注詳細（登録・編集） | **明細の商品の選択**：`dgvLines.CellValueChanged`（標準・L454）→ `BeginInvoke` → `OnProductChanged`（L632）→ `RunGuarded`（`OrdTfProduct`・L680〜684） | **標準のイベント** | **直す**（同上） |
| 8 | 受注詳細（登録・編集） | 保存：`UOC_btnMain1_Click` → `DoSave`（`OrdTfSave`・L1055、競合後の再読み込み・L1087） | UOC | 直さない |
| 9 | 受注詳細（登録・編集） | **キャンセル**：`UOC_btnCancel_Click`（UOC）→ **`BeginInvoke` の中**で確認（`MessageBox`）→ `RunGuarded(DoLeave)` → `ToDetail`（`OrdTfDetail`・L1008。編集のとき。登録のときは B層を呼ばず、`OrdTfList` の `UOC_FormInit` が呼ぶ） | **UOC の入口だが、B層の呼び出しは `BeginInvoke` の中（UOC の外）** | **決定 D-1** |
| 10 | 受注詳細（照会） | **削除**：`UOC_btnMain1_Click`（UOC）→ **`BeginInvoke` の中**で確認 → `RunGuarded(DoDelete)`（`OrdTfDelete`・L321、再読み込み・L345） | **UOC の入口だが、B層の呼び出しは `BeginInvoke` の中（UOC の外）** | **決定 D-1** |
| 11 | 受注詳細（照会） | 編集：`UOC_btnEdit_Click` → `DoEdit`（`OrdTfDetail`・L265、`OrdTfEditInit`・L283、L290）／戻る：`UOC_btnBack_Click`（B層を呼ばない。一覧の `UOC_FormInit` が呼ぶ） | UOC | 直さない |
| 12 | 受注詳細（登録・編集） | `OnFreightChanged`（`txtFreight.TextChanged`）・`dgvLines_CellContentClick`（行削除）・`UOC_btnAddLine_Click`・`dgvLines` の `CellValueChanged` の単価・割引率・数量・`OnLineText`・`RecalcAll` | 標準のイベント | **直さない（B層を呼ばない。検証・再計算・表の編集）** |
| 13 | 受注一覧 | `ddlTransmission.SelectedIndexChanged`（保持する論理名を替えるだけ。`OrdTfBaseForm.cs` L203） | 標準のイベント | **直さない（B層を呼ばない）** |
| 14 | `Form1`（`Form1.cs`。別の見本の画面） | `UOC_FormInit`・`UOC_btnButton1_Click` 内の `CallController` | UOC | 範囲外（受注管理の画面ではない。UOC 経由） |
| 15 | `Login`・`AsyncFunc` | `Login.UOC_btnButton2_Click`（`async void`。外部ログイン。`CallController` ではない）・`AsyncFunc`（基盤の非同期機能の見本） | UOC／基盤 | 範囲外（受注管理の画面ではない） |

- **直す対象の標準のイベントは 5 つ**：#3 見出し・#4 受注 ID・#5 ページ番号 Enter・#6 顧客・#7 商品。対象の仕様に在った 4 つ（#3・#4・#6・#7）に、**#5 を足す**（スキルの規則「B層を呼ぶイベントだけ結線に載せる」「標準のイベントから B層を直接呼ばない」。#5 は B層〔`OrdTfSearch`〕を呼ぶ）。
- **#9・#10 は標準のイベントではない**が、**B層の呼び出しが `UOC_*` の戻りの後（`BeginInvoke` の中）で行われ、`UOC_ABEND`・アクセスログの範囲の外になっている**（同じ目的に反する）。32 回目の実測（確認ダイアログを UIA の呼び出しの中で出すと、閉じるまで外からの読みが時間切れになる）で、確認をメッセージ ループから出しているため。**直すかは仕様・規約が決めていないので決定 D-1 にする**（3 章）。
- #1・#2・#8・#11 は、すでにフレームワークの結線（`UOC_*`）の中で `RunGuarded` を通って B層を呼ぶ。**直さない**。ただし、直した後も同じに動くこと（隠しボタンの追加で結線・多重の抑止が変わらない）は、4 章の回帰で確かめる。

### 1.2 フレームワークの実ソースの読み（`Application.ThreadException` を残すか）

`BaseControllerWin.CMN_Event_Handler`（`BaseControllerWin.cs` L676〜）は、`UOC_PreAction` → `LateBind`（`UOC_*` の呼び出し）→ `UOC_AfterAction` を `try` に入れ、`catch` は次のとおり。

- `BusinessApplicationException`：`UOC_ABEND` を呼び、**再スローしない**（B層の業務例外は戻り値の `ErrorFlag` で返るので、P層には飛んでこない）。
- `BusinessSystemException`：`UOC_ABEND` を呼び、**`throw;` で再スロー**。
- その他の `Exception`：`UOC_ABEND` を呼び、**`throw;` で再スロー**。

`MyBaseControllerWin.UOC_ABEND`（親クラス 2）は、**ACCESS ログに ERROR 行を出すだけ**（`<-----`・画面名・コントロール名・実行時間・CPU 時間・`other Exception`〔または `messageID`〕・メッセージ・スタック）で、画面には何も出さない。

**したがって、システム例外・一般の例外は、隠しボタン経由にしても、`UOC_ABEND` でログに残った後に再スローされ、結局 `Application.ThreadException`（`Program.cs` L55・L77・L88 の登録。`Application_ThreadException` → `RcMyCmnFunction.ShowErrorMessageWin`）で受ける。** `ThreadException` を外すと、未処理例外の既定の画面（.NET の例外ダイアログ・場合によりプロセスの終了）になり、振る舞いが変わる。**残す**（実装の決定。規約・スキルは `ThreadException` に触れていないが、フレームワークの実ソースが決める。人に上げない）。**変わるのは、例外が `UOC_ABEND` を通って ACCESS ログに ERROR 行が残る点だけ。**

### 1.3 アクセスログを E2E で読めるかの測り（対象の仕様「測ってから決める」）

測った（2026-12-18 09:37〜09:39。HEAD の実装。外の E2E は無し・テストのプロセスは残っていない・物理メモリの空き約 8.1 GB・RDP の窓は出したまま）。

- **ログの場所**：クライアントの exe のフォルダ（`WS_sample/WSClient_sample/WSClientWin_sample/bin/Debug/ACCESS_2CS.yyyy-MM-dd.log`。`E2EFixture.ClientExe` のフォルダ。log4net の `RollingFileAppender`・日付で切り替え）。既存の行：`[日時],[INFO ],[1],,e2e,----->,OrdTfList,btnMain1`（開始。`UOC_PreAction`）、`[日時],[INFO ],[1],,e2e,<-----,OrdTfList,btnMain1,<実行時間>,<CPU 時間>`（終了。`UOC_AfterAction`）。ユーザ名は `e2e`。`Form_Load`・`Form_Closed` の行もある。
- **標準のイベントから呼んだ操作の行は、今は出ない**（見出し・受注 ID・顧客・商品。今日の ACCESS ログの `OrdTfList` の行は `btnMain1`・`btnNew`・`btnPage*`・`btnClear` だけ。`OrdTf` を含む 4119 行を画面・コントロール名で集計して確かめた）。**これが直す目的**。
- **読めるか**：クライアントが動いている間（`dotnet test --filter "Name~Q4_検索"` の 1 件・約 12 秒）に、別プロセスの PowerShell が `FileShare.ReadWrite` で 0.2 秒おきに開いて読んだ。**246 回すべて成功（失敗 0）**。行は出来事の直後（約 0.2 秒以内。`ImmediateFlush`）に見えた（`btnMain1` の `<-----` の行を 2 回確認）。文字は ASCII の部分（`----->`・画面名・コントロール名）が読める（日本語の記号〔`－`〕は ANSI で書かれて文字化けするので、読まない）。
- **決める**：**読める → E2E で読む**（5 章の HB 系）。読み方：操作の前にログの長さ（ファイルの末尾の位置）を覚え、操作の後に増えた分だけを `FileShare.ReadWrite` で読み、ASCII の正規表現で数える。**日付またぎ（0 時）でファイルが替わる**と読めないので、覚えたファイルの名前と長さを使い、名前が替わったら `Inconclusive`（その日だけの揺れ。実害は低い）。ログは 1 つのクライアントのプロセスだけが書く（テストごとに起動・停止。残りのクライアントは無い）。
- **契約にするのは、結線に要る接頭辞 `btn` だけ**（規約 決定 7・スキルの接頭辞の表。隠しボタンの名前は実装が決める。`btnHdn` はサンプルの命名にすぎず、規約に無いので、期待にしない）。E2E は、`----->,<画面名>,btn[^,]*` と `<-----,<画面名>,btn[^,]*,<数字>,<数字>` の行のうち、**その画面の見える（隠しでない）ボタンの名前**（受注一覧：`btnMain1`・`btnClear`・`btnNew`・`btnPageFirst`・`btnPagePrev`・`btnPageNext`・`btnPageLast`、受注詳細：`btnMain1`・`btnEdit`・`btnBack`、登録・編集：`btnMain1`・`btnAddLine`・`btnCancel`。`btnMain2〜5` は非活性）**を除いたものを数える**。操作で押していない見えるボタンの行は出ないので、残る行は隠しボタンの行になる。

### 1.4 中継の件数・順は変わらないか

- **件数**：隠しボタン経由でも、B層の呼び出しの回数は変えない（呼び出しの前の判定〔多重・同じ値・重複・検証〕は標準のイベントの側に残し、B層を呼ぶ道だけ `DoClick()` に渡す。呼ばない道は渡さない）。今の E2E が読む中継の件数（`Received`・`Completed`・`Responded`。全 `OrdTf*` のクラスで `Act`・`PressTwiceWhileHeld`・`DoubleUp`・`PickCustomer`・`PickProduct`・`OpenDetail`・`EI-8`・`LN-12` が読む）は、**変わらない**ことが期待（直す前後で同じ値）。
- **順**：1 つの操作の中の B層の呼び出しの順は変えない（顧客の選択 → B層 → 電話・住所 → 出荷先の確認。詳細の削除 → B層 → 一覧）。
- **ACCESS ログの行は増える**（B層を呼ぶ 1 回の操作につき、`----->`・`<-----` が 1 組。今までは 0 組）。ログの行数を読む既存のケースは無い（`ACCESS` を読む行は E2E のコードに無い。grep で確かめた）。

---

## 2. テストの契約・補助（段 2 で作る）

| 項目 | 内容 |
| --- | --- |
| アクセスログの読み | `OrdTfTestBase` に補助を足す：`AccessLogMark()`（今のログのファイル名と長さ）、`AccessLogSince(mark)`（増えた分の行。`FileShare.ReadWrite`・文字は ISO-8859-1 で読む〔日本語の記号の文字化けで例外にしない〕）。行の数え方：`----->,<画面名>,btn[^,]*` と `<-----,<画面名>,btn[^,]*,<数字>,<数字>`（正規表現。1.3 の見えるボタンの名前を除く。ログのレベルは `[INFO ]`、例外の行は `[ERROR]`） |
| 待ち・数える時点 | ログは出来事の直後に見える（1.3）。**同じコントロール名の `<-----` の行が出るまで `Eventually` で最大 10 秒待ち、その時点で増えた分を数える**（`UOC_ABEND` は `UOC_AfterAction` の代わりに出るので、その後に同じ操作の `[ERROR]` の行は出ない）。**期待が出ない「無い」の確かめは作らない**（HB10・HB11 の、応答を止めている間に読む「まだ無い」は除く。止めている時点で読むので揺れない） |
| 隠しボタンの名前 | 契約にしない（接頭辞 `btn` だけが結線の条件）。個々の名前は実装の決定（計画に書く） |
| 失敗の注入（実装〔テスト〕の決定。段 2 で測って、足せるときだけ） | `CountingProxy` に、次の 1 要求を失敗の応答（HTTP 500 など。段 2 で、クライアントが例外として扱う応答の形を測る）にする指定（`FailNext`）を足す。ほかのクラスの動きは変えない（既定は無し）。**失敗のときのダイアログ（出るか・文言・形）・クライアントが動き続けるかは、`DEC-CMN-07`（定めない）なので、期待にしない。ダイアログを閉じる操作は手順として行う** |
| 変えない | 既存の補助（`Act`・`PressTwiceWhileHeld`・`DoubleUp`・`PickCustomer`・`PickProduct`・`OpenDetail`・`HeaderPress`・`IdPress`・`EnterPress` など）。**直した後も、同じ操作・同じ読み方で通る** |

---

## 3. 決まっていないこと・決定の候補（仕様・規約が決めていないので、推測で期待にしない）

**人に上げるのは D-1 の 1 件**（決まるまで、その部分のケースは作らない）。選択肢は間引かない（「定めない」を含む）。旧 D-2（失敗の道）は、仕様の決定でなくなった（下の「D-2（旧）」）。

### 決定 D-1：UOC の入口から `BeginInvoke` で遅らせて B層を呼ぶもの（詳細の削除・登録/編集のキャンセル）も、隠しボタン経由に直すか（規約の決定。受注詳細 `SC-ORD-02-B02`・`EV-ORD-203`、受注詳細（登録・編集）`SC-ORD-03-B04`・`EV-ORD-309`）

- 仕様の ID：規約「WindowsForms」36 回目の決定 7（B層を呼ぶ所は、`UOC_ABEND` とアクセスログを通す）。仕様（`EV-ORD-203`・`309`）は、確認のあとに B層を呼ぶことだけを決め、受け方は決めない。
- 背景：1.1 の #9・#10。これらは `UOC_btnMain1_Click`・`UOC_btnCancel_Click`（フレームワークの結線）で始まるが、確認の `MessageBox` と B層の呼び出しを `BeginInvoke` の中（UOC の戻りの後）で行っている。**この `BeginInvoke` は、E2E で確認ダイアログを読むために入れた作り**（`OrdTfDetail.cs` L229〜231 のコメント「Invoke の中で出すと…テストが確認ダイアログを読めない」、`OrdTfEdit.cs` L960 も同趣旨。32 回目の実測）で、規約・仕様が求めた作りではない（作者の方針：E2E で読めるかを作りを選ぶ理由にしない）。このため、(a) B層の呼び出しは `UOC_AfterAction`（終了の ACCESS の行）より後で、行の実行時間に入らない、(b) B層の例外は `UOC_ABEND` を通らず、`ThreadException` に直接届く。標準のイベントではないが、規約 決定 7 の目的（`UOC_ABEND` とアクセスログを通す）は満たしていない。
- 問い：#9・#10 を、どう受けるか。
- 選択肢と選択肢ごとの結果：
  1. **今の `BeginInvoke` を残し、確認の後に隠しボタンの `DoClick()` を呼ぶ**（`UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） の中で `RunGuarded` → B層）：B層の例外も `UOC_ABEND`・ACCESS ログを通る。直す所が 2 か所増え、`BeginInvoke`・`deletePending`・`cancelPending` の仕組みが残る。確認ダイアログは今と同じく E2E で読める。テスト：期待は変わらない。`DEL1〜DEL15`・詳細の `XD4`・`CN1〜CN9` を確かめ直し、HB6・HB7 を足す。
  2. **`BeginInvoke` をやめ、`UOC_btnMain1_Click`・`UOC_btnCancel_Click` の中で確認（`MessageBox`）して B層を呼ぶ**（隠しボタンは要らない。スキルの型どおりの UOC）：仕組みが減る（`BeginInvoke`・`deletePending`・`cancelPending` が要らなくなる）。B層の例外は `UOC_ABEND` を通る。**ACCESS の実行時間に、確認ダイアログを人が待つ時間が入る**。結果として、**確認ダイアログが UIA の呼び出し（`Invoke`）の中で開くので、閉じるまで外からの UIA の読みが時間切れになり、E2E が確認ダイアログを読めなくなるおそれ**がある（HEAD の実測。段 2 で、読めるか測れる）。**案 2 を選んだときは、5 章の HB10・HB11（要求が届く前に終了の行が出ていないこと）を作る**（HB6・HB7 は案 1 のとき）。読めなければ、確認ダイアログを読む次のケースの期待（文言・「はい」「いいえ」で何が起きるか）が E2E から外れ、**期待値の変更**になる（外す Assert ごとに理由と代わりの目で見る確認を足し、`Expectation-Change:` を付ける）：削除の `DEL1`・`DEL2`・`DEL10`（確認を取り消す・承認する・「いいえ」の後の再削除）ほか、確認を出す削除の道のケース（`DEL3〜DEL9`・`DEL12〜DEL15`・詳細の `XD4`）、キャンセルの `CN2`・`CN3`・`CN5`・`CN7`・`CN8`。読めれば、期待は変わらない。
  3. **直さない**（今のまま。UOC の入口は ACCESS に残るが、B層の呼び出しは UOC の外）：変更は要らない。B層の例外は `UOC_ABEND` を通らず `ThreadException` に直接届き、ACCESS の行の実行時間に B層の時間が入らない。テスト：変更なし（HB6・HB7 は作らない）。
  4. **定めない**：画面ごとに受け方が分かれる。新しい画面で毎回決めることになる。
- 推奨：2。理由（規約・保守の側だけ）：`BeginInvoke` は規約・仕様が求めた作りでなく、`UOC_` の中で確認して B層を呼ぶ形は、スキルの型どおりで、隠しボタンも二重の仕組み（`deletePending`・`cancelPending`）も要らず、保守する所が減る。規約 決定 7 の目的（`UOC_ABEND`・アクセスログ）も、そのまま満たす。弱みは、ACCESS の実行時間に確認の待ちが入ること（実行時間は性能の指針で、人の待ちが混ざる）。1 は、E2E のための作りを前提に残す。**E2E で確認が読めなくなるおそれは、選択肢の結果であって、推奨の理由にしていない**。
- 影響するケース：5（`DEL1〜DEL15`・詳細の `XD4`（削除の多重。UOC の道で、案 1・2 では直す側に入る）・`CN1〜CN9`。案 1 は HB6・HB7）。案 1・2 のとき、規約 決定 7 の書き直し（10 章）にも関わる。案 2 で確認が読めないとき、期待値の変更（8 章）。
- 判断：**GO（案 2。`BeginInvoke` をやめ、`UOC_btnMain1_Click`・`UOC_btnCancel_Click` の中で確認して B層を呼ぶ。隠しボタンは要らない）**。推奨と同じ。決めた者：代行（依頼 102。決定のレポートの決定 1）。**根拠は規約「WindowsForms」37 回目の決定 1**（司令役が書いた）。
  - **これに合わせた整理**：HB6・HB7（案 1 用）は**作らない**。**HB10・HB11 を作り**（失敗の注入が足せたら HB12 も）、7 章の **K9** を使う（K8 は使わない）。4 章の経路の表の削除・キャンセルは案 2 の経路。
  - **答えに付いた条件**：(a) 確認ダイアログが E2E で読めなくなったら、**先に E2E の側で吸収できないかを試す**（押下の `Invoke` を別のスレッドで呼んで待たずに確認ダイアログを探す・実際のマウスでクリック・ボタンの窓ハンドルへ `BM_CLICK` を `PostMessage`）。**作りを `BeginInvoke` に戻さない**。試したことと結果は、この節（段 2 で書く）に残す。(b) それでも読めず期待を E2E から外す（期待値の変更。8 章）ときは、**外す前に止まって司令役に返す**（外す Assert の一覧と、代わりの 37-x の案を添える）。(c) `deletePending`・`cancelPending` を消しても、**多重の押下の抑止（31 回目の決定 2・`IsBusy`）は保つ**（詳細の `XD4`・`CN` 系で確かめ直す）。

**D-2（旧）は、仕様の決定ではないので、決定から外した。** 失敗のときの画面での振る舞い（エラーのダイアログが出るか・文言・形・クライアントが動き続けるか）は、決定記録 `DEC-CMN-07`（`LLD/Decisions/Common.md`。`ERR-DB` と「上記いずれにも当てはまらない例外」。決定：定めない。実装に任せ、テストの期待にしない）が決めている。**テストの期待にするのは、規約が決めた次の 2 つだけ**：(1) ACCESS ログに `[ERROR]` の `<-----,<画面名>,<隠しボタン>` の行が出る（規約 36 回目の決定 7）、(2) 商品の選択の失敗のあとに `btnAddLine` が活性に戻る（同 36 回目の決定 4「失敗したときも表の操作を戻す」）。ダイアログが出ること・文言・形・動き続けることは期待にしない（ダイアログを閉じる操作は、テストの手順）。
残る問いは「失敗を起こすために、テストの補助 `CountingProxy` に `FailNext`（次の 1 要求を失敗の応答にする。既定は無し）を足すか」というテストの作りの話で、**実装（テスト）の決定として、段 2 で測って決める**（人に上げない）：足せて、クライアントが失敗を例外として扱う応答の形が測れれば、2 章・5 章の HB8・HB9 を作る。測れなければ、HB8・HB9 は作らず、目で見る確認 37-3 に回す。

**決定ではないもの（実装の決定。人に上げない。計画に書く）**：`Application.ThreadException` を残す（1.2）／**`cbb`（`FxPrefixOfComboBox`。`app.config` L16）の自動結線もあるが、規約 決定 7 がドロップダウンの選択を隠しボタン経由と決めているので使わない（`ddlCustomer` の名前は変えない）**／隠しボタンの数と名前（1 つの標準のイベントにつき 1 つか、画面で 1 つか。接頭辞 `btn` だけが結線の条件）／行の識別の受け渡し（フィールド。`DoClick()` は引数を渡せない）／隠しボタンはコンストラクタで足す（`UOC_FormInit` では結線されない。スキル）／標準のイベントの入口で `IsBusy`・同じ値・重複などの判定をしてから、フィールドを設定して `DoClick()` する（呼び出しの間の 2 回目の操作が、フィールドを上書きしない・B層を呼ばない道で `DoClick()` しない）。

---

## 4. 確かめ直すケース：直す前後の経路の対応

**期待は変えない**。表の「期待」は、今のテストの期待のとおり（36 までのテスト仕様と、テストのコードのまま）で、ここには写さない。HEAD で通る（36 回目の全件の合格）。段 2 でテストのコードは変えない（HB 系を足すだけ）。

経路の凡例（**直す前**＝HEAD。**直す後**＝この回の作り）：

| 対象 | 直す前（HEAD） | 直す後 |
| --- | --- | --- |
| 見出しの押下（#3） | `MouseDown`・`MouseUp`（標準）→ `BeginInvoke` → `RunGuarded(DoSort)` → B層（ACCESS の行無し） | `MouseDown`・`MouseUp`（標準。列の境界・並べ替え不可の列の判定は標準のまま）→ `BeginInvoke` → 入口の判定 → 列のキーをフィールドへ → 隠しボタンの `DoClick()` → `UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） → `RunGuarded(DoSort)` → B層（ACCESS に `----->`・`<-----`） |
| 受注 ID の押下（#4） | `CellContentClick`（標準）→ `RunGuarded(DoOpenDetail)` → B層 | `CellContentClick`（標準。列・行・値の判定は標準のまま）→ 受注 ID をフィールドへ → `DoClick()` → `UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） → `RunGuarded(DoOpenDetail)` → B層 |
| ページ番号の Enter（#5） | `KeyDown`（標準）→ 整数の判定・詰め → `RunGuarded(DoMove)` → B層 | `KeyDown`（標準。判定・詰め・入力欄の戻しは標準のまま）→ ページ番号をフィールドへ → `DoClick()` → `UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） → `RunGuarded(DoMove)` → B層 |
| 顧客の選択（#6） | `SelectedIndexChanged`（標準）→ 入口の判定（呼び出しの間の 2 回目は戻す・同じ選択・空）→ `RunGuarded` → B層 → 電話・住所・出荷先の上書き | 入口の判定は標準のまま → 顧客 ID をフィールドへ → `DoClick()` → `UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） → `RunGuarded` → B層 → 電話・住所 → （出荷先の上書きの確認は、今と同じく `BeginInvoke` の中。B層を呼ばない） |
| 商品の選択（#7） | `CellValueChanged`（標準）→ `BeginInvoke` → `OnProductChanged`（入口の判定：呼び出しの間の 2 回目の選択は戻す・同じ値・空・重複・読み込み時に無かった商品）→ `SetGridBusy(true)` → `RunGuarded` → B層 → 反映 → `SetGridBusy(false)` | 入口の判定は標準のまま → 行・商品 ID をフィールドへ → `SetGridBusy(true)` → `DoClick()` → `UOC_btn…_Click`（隠しボタン。名前は `btn` で始める） → `RunGuarded` → B層 → 反映 → `finally` で `SetGridBusy(false)`（失敗でも戻す。36 回目の決定 4） |
| 詳細の削除・キャンセル（#9・#10。**決定 D-1 による**） | `UOC_*` の入口 → `BeginInvoke` → 確認 → `RunGuarded` → B層 | 案 1：`UOC_*` の入口 → `BeginInvoke` → 確認 → `DoClick()` → `UOC_btn…_Click`（隠しボタン）→ `RunGuarded` → B層。案 2：`UOC_*` の中で確認 → `RunGuarded` → B層（隠しボタン無し）。案 3：今のまま |

**事前に「B層を呼ぶ件数」が変わらないこと**は、次の対応表の「読み」の列の中継の件数で確かめる（1.4）。

### 4.1 見出しの押下（#3）

| ケース（クラス・メソッド） | 根拠 | 直す前後で確かめること |
| --- | --- | --- |
| `OrdTfSortTests`：`W1`（7 列）・`W2`・`W4`・`W5`・`W6`・`W7`・`W8` | 各ケースの `[Basis]` のとおり（31 のテスト仕様。例：`W1` は EV-ORD-105・SC-ORD-01-I06・DEC-ORD-15） | 並べ替わる。中継の完了件数が 1 増える（`Act`。`OrdTfTestBase.cs` L187） |
| `OrdTfSortTests`：`W3`（並べ替え不可の列） | EV-ORD-105 手順 2 | **呼ばない道**：サーバを呼ばず、並びは変わらない（隠しボタンへ渡さない） |
| `OrdTfClearMessageTests`：`X1`（見出し）・`N3`・`N4`・`CL3` | 各ケースの `[Basis]` のとおり（例：`X1` は決定 2・DEC-ORD-85・EV-ORD-102〜105・DEC-CMN-08、`N4` は DEC-CMN-12・DEC-ORD-17・DEC-CMN-10・EV-ORD-105、`CL3` は EV-ORD-103・102・SC-ORD-01-I06） | 1 回の要求・知らせの出し方 |
| `OrdTfPagingTests`：`P5` | EV-ORD-104 | 見出しを押した後の並びが保たれる |
| ほか（見出しを準備に使う）：`OrdTfDetailReturnTests.R1`・`OrdTfDetailMessageTests.DEL11`・`OrdTfDetailScreenTests.D6`・`OrdTfEditSaveTests.SV3` | EV-ORD-206 ほか | 同じ操作で通る |

### 4.2 受注 ID の押下（#4）

| ケース | 根拠 | 確かめること |
| --- | --- | --- |
| `OrdTfDetailScreenTests`：`T1`・`T3`・`T4`・`DDL1` | EV-ORD-106・F-4・DEC-ORD-28・32 回目の決定 5・7 | 遷移・ERR-NOTFOUND で一覧へ戻る・論理名の引き継ぎ |
| `OrdTfDetailScreenTests`：`T2`（受注 ID 以外のセル） | EV-ORD-106 | **呼ばない道**：遷移しない・サーバを呼ばない（隠しボタンへ渡さない） |
| `OrdTfDetailReturnTests`：`R1`〜`R7` | EV-ORD-206・DEC-ORD-23・104・106 | 一覧状態の保持と復帰 |
| 準備に受注 ID の押下（`OpenDetail`）を使う：`OrdTfDetailDeleteTests.DEL1〜DEL15`（14 件）・`OrdTfDetailMessageTests`（`DEL11`・`XD4`）・`OrdTfDetailScreenTests.D1〜D8`・`OrdTfEditNavTests.ED2〜ED5`・`OrdTfEditScreenTests`（`EI3〜EI8`・`CU7`）・`OrdTfEditSaveTests`（`CN1〜CN4`・`CN7`・`CN8`・`MS1〜MS5`・`SV3〜SV7`・`SV11`）・`OrdTfEditMessageTests`（`RC2`・`RC4`・`RC5`・`WR2`・`WR5〜WR8`・`XD4`） | 各ケースの根拠のとおり | 同じ操作・同じ期待で通る（`OpenDetail` の「遷移しない：OrdTfDetail の窓が出ない」〔`OrdTfDetailTestBase.cs` L94〕・中継の完了件数〔L95〕） |

### 4.3 ページ番号の Enter（#5。**対象の仕様に無く、この調べで足した**）

| ケース | 根拠 | 確かめること |
| --- | --- | --- |
| `OrdTfPagingTests`：`P2`・`P3`・`P5`・`P6`・`P7`・`P9` | EV-ORD-104・DEC-CMN-08 | Enter で移る・範囲外の詰め・直前の検索条件で移る |
| `OrdTfPagingTests`：`P10`・`P11`（0 件・1 ページで範囲外・整数でない値） | DEC-CMN-08 | **サーバを呼ぶか呼ばないかは、HEAD の中継の件数と同じ**（段 2 で、直す前の件数を測って、直した後と同じであることを確かめる。判定〔整数でない値は呼ばない〕は標準のまま） |
| `OrdTfPagingTests`：`P4`（整数でない値） | DEC-CMN-08 | **呼ばない道**：サーバを呼ばず、入力欄が今のページ番号に戻る（隠しボタンへ渡さない） |
| `OrdTfClearMessageTests`：`X1`（ページ番号）・`N3`、`OrdTfDetailReturnTests.R5`、`OrdTfDetailMessageTests.DEL11` | 決定 2（31）・EV-ORD-206 | 1 回の要求・復帰 |

### 4.4 顧客の選択（#6）

| ケース | 根拠 | 確かめること |
| --- | --- | --- |
| `OrdTfEditScreenTests`：`CU1`〜`CU9`（`CU6`＝空へ戻す〔呼ばない道〕、`CU8`＝ERR-NOTFOUND） | EV-ORD-302・ORD-T6・DEC-ORD-18・32・40・45 | 顧客情報・出荷先の上書き・確認ダイアログ・保持した一覧へ戻る |
| `OrdTfEditMessageTests`：`XD2`（送信中の 2 回目の選択） | 規約 35 回目の決定 3・EV-ORD-302 | 2 回目の選択を戻し、表示は 1 回目の顧客・受信件数は止めない同じ流れと同じ |
| `OrdTfEditNavTests`：`NF1` | DEC-ORD-40・F-4 | ERR-NOTFOUND で最終ページの一覧へ |
| `OrdTfEditScreenTests.LN14`・`OrdTfEditMessageTests`（`RC1`・`WR9`・`XD1`）・`OrdTfEditSaveTests`（`CN5`・`SV1`・`SV2`・`SV8〜SV10`・`SV12`・`SV13`） | 各ケースの根拠 | 準備に顧客の選択（`PickCustomer`）を使う。同じ操作で通る |

### 4.5 明細の商品の選択（#7）

| ケース | 根拠 | 確かめること |
| --- | --- | --- |
| `OrdTfEditScreenTests`：`LN12`（36 の LN-12）・`LN13`・`LN15`・`EI8` | 各ケースの `[Basis]` のとおり（EI8 は DEC-ORD-73・76、LN15 は規約 36 回目の決定 4） | LN-12：選んだ直後に単価・在庫が反映され、完了件数がちょうど n + 1（自動入力で商品の処理を繰り返さない。L632）。LN-13：打って確定すると再計算。LN-15：呼び出しの間は行追加が非活性・応答の後に戻る（**同期の呼び出しなので、読めないときは今と同じく `Inconclusive`**。36-5）。EI-8：編集の読み込みで商品を取り直さない（完了件数が増えない） |
| `OrdTfEditScreenTests`：`LN1`・`LN2`・`LN4`〜`LN6`・`LN8`〜`LN11`・`EI2`・`FR1`・`FR2`（`LN8`＝ERR-NOTFOUND） | 各ケースの `[Basis]` のとおり（例：`LN1` は EV-ORD-304・DEC-ORD-39・SC-ORD-03-B01、`LN4` は EV-ORD-306・OD-T2・共通仕様 3 節、`LN6` は EV-ORD-306・OD-T1・ERR-BIZ・DEC-ORD-84、`LN8` は EV-ORD-306・ERR-NOTFOUND・DEC-ORD-40・DEC-ORD-28） | 商品の選択（`PickProduct`）を使う。同じ操作・同じ期待 |
| `OrdTfEditMessageTests`：`WR1`・`WR3`・`WR4`・`WR5` | 各ケースの `[Basis]` のとおり（`WR1`・`WR3` は DEC-ORD-44、`WR4` は DEC-ORD-84・OD-T1・EV-ORD-306・DEC-ORD-44、`WR5` は DEC-ORD-84・OD-T1・DEC-ORD-73・DEC-ORD-82） | 在庫超過・重複のエラー（**重複は元に戻してサーバを呼ばない道**） |
| `OrdTfEditSaveTests`：`SV4`・`SV11`・`MS3`〜`MS5`（商品の付け替え・同じ値の選択〔`ExpectOptionPresent`〕）・`SV1`・`SV2`・`SV8〜SV10`・`SV12`・`SV13` | 各ケースの根拠 | **同じ値の選択はサーバを呼ばない**（完了件数が増えない。規約 36 回目の決定 5。`OrdTfEditTestBase.cs` L343・L356） |

### 4.6 そのほか（直さない画面。**結線・多重の抑止が変わらないことの回帰**）

`OrdTfScreenTests`（検索・ページ切替・`I1〜I4`・`E1`・`NW1`）・`OrdTfClearMessageTests`（`CL1`・`CL2`・`CL4`・`N1`・`N2`・`X1`〔検索・次へ・条件クリア〕・`X2`）・`OrdTfPagingTests.P1`・`P8`・`OrdTfEditSaveTests`（保存・キャンセル：`SV*`・`CN*`）・`OrdTfEditMessageTests`（`XD1`＝保存の多重・`XD4`＝編集への遷移の多重）。（`OrdTfDetailMessageTests.XD4`〔削除の多重〕は、決定 D-1 の案 1・2 では直す側に入るので、ここでなく D-1 の影響するケース。）**直さない所に、隠しボタンの追加（コンストラクタでコントロールを足す）が影響しない**ことの確かめ（結線の走査・メインボタン 5 つの数え方・`OrdTfDetailScreenTests.D8`〔基底フォームの部品〕・`I3`〔ボタン〕。隠しボタンは `Visible = false` なので UIA の木に出ない見込み）。

---

## 5. 新しいケース（HB 系。**直したこと自体を確かめる。HEAD では失敗する＝段 2 の Red**）

**根拠は、すべて規約「WindowsForms」36 回目の決定 7**（B層を呼ぶ所は、隠しボタンでフレームワークの結線に載せ、`UOC_ABEND` とアクセスログを通す）。仕様（EventSpec・Decisions）に、これらの期待は無い（受け方は仕様の対象外）。**テストのクラスは `OrdTfHiddenBtnTests`（`OrdTfTestBase` を継承。画面ごとの準備は `OrdTfDetailTestBase`・`OrdTfEditTestBase` の補助を使う）**。1 件ごとに 1 組（`----->`・`<-----`）を数える。

共通の期待（HB1〜HB5。**成功の道**）：操作の前の `AccessLogMark()` から、**同じコントロール名の `<-----` の行が出るまで `Eventually` で待った時点**で増えた行に、(1) `----->,<画面名>,btn…`（1.3 の見えるボタンの名前を除く）が **1 行以上**、(2) `<-----,<画面名>,btn…,<数字>,<数字>`（(1) と同じコントロール名）が 1 行以上。（行の数は、規約が決めていないので「ちょうど 1 行」にしない。HEAD との区別には 1 行以上で足りる。）かつ、中継の完了件数が **1 以上増える**（`Act` と同じ。削除〔HB6〕は一覧の再検索で複数増える）。操作の読みは今のケースと同じ補助。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| HB1_見出しの押下の B層の呼び出しがアクセスログに残る | 規約 36 回目の決定 7・EV-ORD-105 | 一覧を開き、検索した後（テストが作った受注 3 件〔`NewOrdersSequence`〕。`OrdTfSortTests` の型） | 受注日の見出しを押す | 共通の期待（画面名 `OrdTfList`）。並びが受注日の昇順に替わる（`ExpectRows`。全行の順） |
| HB2_受注 ID の押下の B層の呼び出しがアクセスログに残る | 規約 36 回目の決定 7・EV-ORD-106 | テストが作った受注を一覧に出す | 受注 ID を押す | 共通の期待（画面名 `OrdTfList`。呼び出しは一覧の画面の中）。詳細が開く |
| HB3_ページ番号の Enter の B層の呼び出しがアクセスログに残る | 規約 36 回目の決定 7・EV-ORD-104・DEC-CMN-08 | テストが作った 45 件で 3 ページ | ページ番号に 2 を入れて Enter | 共通の期待（画面名 `OrdTfList`）。2 ページ目が出る |
| HB4_顧客の選択の B層の呼び出しがアクセスログに残る | 規約 36 回目の決定 7・EV-ORD-302 | 登録画面（テストが作った顧客 K） | 顧客 K を選ぶ | 共通の期待（画面名 `OrdTfEdit`）。顧客の電話が出る |
| HB5_商品の選択の B層の呼び出しがアクセスログに残る | 規約 36 回目の決定 7・EV-ORD-306 | 登録画面（テストが作った商品 P1） | 明細 1 行目で P1 を選ぶ | 共通の期待（画面名 `OrdTfEdit`）。単価・在庫が出る |
| ~~HB6~~ 削除の B層の呼び出しがアクセスログに残る（**D-1 は案 2 に決まったので作らない**。案 1 用の記録：案 2 は隠しボタンが無く、`btnMain1` の行は今もあるので HB6 は作らず、代わりに HB10 を作る） | 規約 36 回目の決定 7・EV-ORD-203 | 詳細（テストが作った受注） | 削除 →「はい」 | 共通の期待（画面名 `OrdTfDetail`）。一覧へ戻る・DB から消える |
| ~~HB7~~ キャンセルの B層の呼び出しがアクセスログに残る（**作らない**。HB11 が代わり） | 規約 36 回目の決定 7・EV-ORD-309 | 編集画面（テストが作った受注。値を替えた） | キャンセル →「はい」 | 共通の期待（画面名 `OrdTfEdit`）。詳細へ戻る |
| HB8_B層の呼び出しの失敗が `UOC_ABEND` を通る（**失敗の注入が測れて足せたときだけ作る**。一覧の見出しで代表する） | 規約 36 回目の決定 7 | HB1 と同じ。次の 1 要求を失敗の応答にする（`FailNext`） | 受注日の見出しを押す（出たダイアログは、手順として閉じる） | ACCESS に `[ERROR]` の `<-----,OrdTfList,btn…`（見えるボタンの名前を除く）の行が 1 行以上。**ダイアログ・クライアントの動きは期待にしない**（`DEC-CMN-07`） |
| HB9_商品の選択が失敗しても表の操作が戻る（**同上**） | 規約 36 回目の決定 4（失敗したときも戻す）・同 7・EV-ORD-306 | 登録画面（商品 P1・P2） | 次の 1 要求を失敗にし、明細 1 行目で P1 を選ぶ（出たダイアログは、手順として閉じる）→ 同じ行で P2 を選ぶ | (1) **`btnAddLine` が活性に戻る**（表の操作が止まったままでない。同 36 回目の決定 4）。(2) ACCESS に `[ERROR]` の `<-----,OrdTfEdit,btn…` の行が 1 行以上。(3) P2 を選ぶと、**P2 の単価・在庫**になる（失敗の後に、古い行・商品の識別を残さない。EV-ORD-306）。ダイアログ・クライアントの動きは期待にしない |
| HB10_削除の B層の呼び出しが UOC の中で行われる（**D-1 は案 2 に決まったので作る**） | 規約「WindowsForms」37 回目の決定 1・規約「WindowsForms」36 回目の決定 7（`UOC_ABEND`・アクセスログを通す。`<-----` は UOC が戻ったときに出る＝B層の呼び出しは UOC の中）・EV-ORD-203 | 詳細（テストが作った受注）。削除の確認を読めるときだけ（読めず作れないときは目で見る確認 37-5 に回す） | 削除を押し、**確認ダイアログの本文が EV-ORD-203 手順 1 の文であることを確かめてから**、中継の `HoldMs` で応答を止めて「はい」 | `Responded` が増え（B層が処理し終え）、`Completed` が増えていない間、その押下の `<-----,OrdTfDetail,btnMain1,…` の行が**まだ無い**。止めを外した後（応答の後）に、その行が出る（1 行以上）。**あわせて、一覧へ戻り、DB から受注が消える**（EV-ORD-203 手順 4・6）。**HEAD は B層の呼び出しが UOC の戻りの後なので、要求が届く前に行が出て落ちる** |
| HB11_キャンセル（編集の道）の B層の呼び出しが UOC の中で行われる（**D-1 は案 2 に決まったので作る**） | 規約「WindowsForms」37 回目の決定 1・規約「WindowsForms」36 回目の決定 7・EV-ORD-309 | 編集画面（テストが作った受注。値を替えた） | キャンセルを押し、**確認ダイアログの本文が EV-ORD-309 手順 1 の文であることを確かめてから**、中継の `HoldMs` で応答を止めて「はい」 | `Responded` が増え（B層が処理し終え）、`Completed` が増えていない間、`<-----,OrdTfEdit,btnCancel,…` の行がまだ無い。応答の後に出る（1 行以上）。**あわせて、詳細へ戻る**（EV-ORD-309 手順 2） |
| HB12_削除の失敗が UOC の中で `UOC_ABEND` を通る（**案 2 で、失敗の注入が足せたので作る**） | 規約「WindowsForms」37 回目の決定 1・規約「WindowsForms」36 回目の決定 7・EV-ORD-203 | 詳細（テストが作った受注）。次の 1 要求を失敗にする | 削除を押し、**確認ダイアログの本文が EV-ORD-203 手順 1 の文であることを確かめてから**「はい」（出たダイアログは手順として閉じる） | `[ERROR]` の `<-----,OrdTfDetail,btnMain1,…` の行が 1 行以上（ダイアログ・クライアントの動きは期待にしない。`DEC-CMN-07`） |

- **作らないケース**：**受注 ID の 2 回目の押下（多重）**。1 回目で窓が替わり（`Switch`）、2 回目の押下は閉じた窓に届くので、止めない実装でも結果が同じ（要求は 1 回）になり、止めることを区別できない（「どの実装でも通る期待は書かない」）。作りの保証は、実装の入口の判定と、目で見る確認 37-2 に回す。**「呼ばない道で隠しボタンを使わない」ことのケース**（`W3`・`T2`・`P4`・`CU6`・重複）：規約は、B層を呼ぶ所を結線に載せると決めるだけで、呼ばない道の扱いは決めない（隠しボタンを経由しても、B層を呼ばなければ規約に反しない）。呼ばないことは、4 章の回帰（中継の件数が増えない）で確かめる。**アクセスログの行の「内容」（実行時間・CPU 時間の値）**：読み取りの揺れが大きく、仕様でない。

---

## 6. 組み直すものと、守るケース

| 組み直すもの | 守るケース（HEAD で通る。直した後も同じ期待で通る） | 守れないもの（E2E で確かめない）→ 目で見る確認 |
| --- | --- | --- |
| **多重の抑止**（`RunGuarded`・`IsBusy`）：呼び出しの間の 2 回目の操作を送らない（要求は 1 回） | 見出し・ページ番号：`OrdTfClearMessageTests.X1`（見出し・ページ番号）・`X2`（`ExpectSingleRequest` の `受信件数（送信は 1 件）`・`完了件数（送信は 1 件）`。`OrdTfClearMessageTests.cs` L311・L312）。顧客：`OrdTfEditMessageTests.XD2`（`DoubleUp` の `受信件数の増分`。`OrdTfEditTestBase.cs` L532）。保存・編集：`XD1`・`OrdTfEditMessageTests.XD4`（UOC のまま。直さないことの回帰）。削除：`OrdTfDetailMessageTests.XD4`（決定 D-1 の案 1・2 では直す側。案 3 では直さないことの回帰） | **受注 ID の 2 回目の押下**（作らない理由：5 章）→ 37-2。商品の 2 回目の選択の止まり方 → 36-5（XD-3。E2E に無い） |
| **削除・キャンセルの多重の抑止（D-1 案 2。`deletePending`・`cancelPending` を消しても、31 回目の決定 2・`IsBusy` は保つ）** | B層の呼び出しの間に積まれた 2 回目の押下で、確認ダイアログを重ねて出さず、要求は 1 回（詳細の削除：`OrdTfDetailMessageTests.XD4`。入口の `IsBusy` の判定）。`DEL10` は、`deletePending` を消しても「いいえ」の後に削除できることの回帰。編集のキャンセル：`CN` 系（`CN2`・`CN3`・`CN5`・`CN7`・`CN8`）は確認の流れの回帰 | 確認ダイアログが読めず期待を外すとき → 8 章の条件 (b)（外す前に司令役へ） |
| **2 回目の選択の戻し**（規約 35 回目の決定 3。顧客の `SetIndex(lastCustomerIndex)`・商品の `RevertProduct`） | 顧客：`XD2`（表示は 1 回目の顧客のまま）。商品：（E2E に無い。XD-3 は積み方が見つからず作っていない） | 商品 → 36-5（直した後の画面で見直す） |
| **呼び出しの間の表の停止とフォーカスの戻し**（規約 36 回目の決定 4。`SetGridBusy`） | `LN15`（呼び出しの間 `btnAddLine` 非活性・応答の後に活性に戻る。読めなければ `Inconclusive`）。失敗でも戻す：**HB9（失敗の注入が足せたとき）** | フォーカスの戻し・失敗のときの戻し → 36-5・36-6・36-8（直した後の画面で見直す）、失敗の注入が足せないとき 37-3 |
| **行の識別の受け渡し**（`DoClick()` は引数を渡せない。フィールド：見出しの列のキー・受注 ID・ページ番号・顧客 ID・商品の行と ID） | 見出し：`W1`・`W2`（列ごとに並びが違う）。受注 ID：`T1`・`R1〜R7`（`lblOrderId` が押した受注の ID。`OrdTfDetailTestBase.cs` L97）。ページ番号：`P2`・`P3`。顧客：`CU1`〜（電話・出荷先が選んだ顧客のもの。`OrdTfEditTestBase.cs` L305）。商品：`LN4`・`LN12`・`EI8`（行・単価・在庫が選んだ商品・行のもの） | — |
| **例外が `UOC_ABEND` を通る**（新しい） | HB8（失敗の注入が足せたとき） | 足せないとき 37-3 |

---

## 7. 壊す確かめ（段 4。HEAD ではなく、直した後の実装を一時的に壊して失敗を確かめる）

直した後は、4 章の既存のケースは最初から通る。**新しい HB 系は、段 2 で HEAD に対して失敗する**（Red）。段 4 では、直した実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめ、戻す（`TESTING.md` 4。落ち方の例は段 4 の実測で書く。**ここは見込み**）。壊すたびに組み直してから流し、戻した後も更新時刻を今にして組み直す。

| # | 壊し方 | 落ちる見込みのケース・期待の行 |
| --- | --- | --- |
| K1 | **隠しボタンの結線を外す**（名前の接頭辞を `btn` でなくする。`DoClick()` を呼んでも `UOC_` が呼ばれない） | **見出し**：`W1`・`W2`ほか（`Act`：「中継の完了件数が増えない（サーバが呼ばれていない）」`OrdTfTestBase.cs` L187）。**受注 ID**：`T1`（`OpenDetail`：「遷移しない：OrdTfDetail の窓が出ない」`OrdTfDetailTestBase.cs` L94）。**ページ番号**：`P2`（`Act`・L187）。**顧客**：`CU1`（`PickCustomer`：「中継の完了件数が増えない（顧客の選択）」`OrdTfEditTestBase.cs` L304）。**商品**：`LN4`・`LN12`（`PickProduct`：「中継の完了件数が増えない（商品の選択）」L321、`LN12`・L628）。HB1〜HB5（`----->` の行が 0 行） |
| K2 | **`DoClick()` をやめて、元の直接呼び（HEAD の作り）に戻す** | HB1〜HB5（隠しボタンの `----->`・`<-----` が 0 行）。HB8（`[ERROR]` の行が 0 行）・HB9 (2)（同上）。**既存のケースは通る**（HEAD と同じ） |
| K3 | **多重の抑止を外す**（標準のイベントの入口の `IsBusy` の判定と、`UOC_` の中の `RunGuarded` の `busy` を外す） | **見出し・ページ番号**：`X1`（見出し・ページ番号）の `ExpectSingleRequest`「受信件数（送信は 1 件）」（`OrdTfClearMessageTests.cs` L311）。**顧客**：`XD2` の `DoubleUp`「受信件数の増分」（`OrdTfEditTestBase.cs` L532）または最終の状態の `ExpectText`（`lblCustomerPhone`）。**商品**：落ちるケースが無い（XD-3 は E2E に無い。36-5）。**受注 ID**：落ちるケースが無い（5 章。37-2） |
| K4 | **行の識別を渡さない**（フィールドを設定しない・古い値のまま） | **見出し**：`W1`（`ExpectHead`：並びが期待と違う）。**受注 ID**：`T1`（`lblOrderId` の期待・L97、または押した受注が開かない L94）。**ページ番号**：`P2`（`ExpectView`）。**顧客**：`CU1`（`ExpectText("lblCustomerPhone", …)`・L305）。**商品**：`LN4`・`LN12`（`ExpectLine` の単価・在庫） |
| K5 | **呼び出しの間の表の停止を外す**（`SetGridBusy(true)` を呼ばない） | `LN15`（`Is.False`：「呼び出しの間の btnAddLine（非活性）」`OrdTfEditScreenTests.cs` L703。**同期の呼び出しで読めず `Inconclusive` になるなら、落ちない。HEAD での実績は段 2 の流しで確かめる**）。落ちなければ 36-5 に回す |
| K6 | **失敗でも表を戻さない**（`SetGridBusy(false)` を `finally` から外す。失敗の注入が足せたとき） | HB9 (1)（「`btnAddLine` が活性に戻る」の `Eventually`） |
| K7 | **失敗の後は、入口でフィールド（行・商品の識別）を設定しない**（前の呼び出しの値から読む。失敗の注入が足せたとき。**段 4 で、これで HB9 (3) が落ちるかを確かめ、落ちなければ K7 を消す**） | HB9 (3)（P2 の単価・在庫でなく、P1 のものになる）。※`Application.ThreadException` を外す壊し方は、ダイアログの期待が無いので落ちるケースが無く、置かない |
| K8 | **確認の後の `DoClick()` を外す**（D-1 は案 2 に決まったので使わない。案 1 用の記録） | HB6・HB7（`----->` の行が 0 行）。`DEL2`（削除が行われない：DB に残る）・`CN3`（詳細へ戻らない） |
| K9 | **確認と B層の呼び出しを `BeginInvoke` に戻す**（D-1 が案 2 のとき） | HB10・HB11（要求が届く前に `<-----` の行が出ている：「まだ無い」の Assert）。確認が読めず HB10・HB11 を作れないときは、落ちるケースが無い（37-5 で見る） |

**戻した後**：各壊しの後、影響するクラスの結果を書く（全件は段 4 のレビュー役の 1 回。`TESTING.md` 4 の「戻した後の全件」は影響するクラスでよい）。

---

## 8. 期待値の変更

**無い。** 今の E2E の `Assert`・`Expect` を外す・弱める必要は出ていない（隠しボタン経由でも、利用者に見える振る舞い・DB・中継の件数は変わらない。1.4）。**足すのは HB 系の新しいケースだけ**（ケースの追加は期待値の変更ではない）。
外す・弱める必要が出たら、`Assert` ごとに、理由と代わりの確かめ（目で見る確認 37-x）を、この表に足してレビュー役の承認を受け、コミットに `Expectation-Change:`（理由に `OpenTouryoProject/OpenTouryoCodingAgentAssets#22`）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。段 4 で、テストを直す必要が出たら、直さずに理由を書いて止まる。
**D-1 の答え（案 2）に付いた条件 (a)(b)**：確認ダイアログが E2E で読めなくなったら、先に E2E の側で吸収できないかを試す（押下の `Invoke` を別のスレッドで呼んで待たずに確認ダイアログを探す・実際のマウスでクリック・ボタンの窓ハンドルへ `BM_CLICK` を `PostMessage`）。作りを `BeginInvoke` に戻さない。試したことと結果は、段 2 で D-1 の節に書く。それでも読めず期待を E2E から外す（期待値の変更）ときは、**外す前に止まって司令役に返す**（外す Assert の一覧と、代わりの 37-x の案を添える）。外す Assert の候補（読めないとき）：削除の `DEL1`・`DEL2`・`DEL10` ほか、確認を出す削除の道、キャンセルの `CN2`・`CN3`・`CN5`・`CN7`・`CN8` の、確認ダイアログの文言・「はい」「いいえ」の読み。

| # | ケース | 外す Assert | 理由 | 代わりの確かめ |
| --- | --- | --- | --- | --- |
| （無し） | — | — | — | — |

---

## 9. 目で見る確認に回すもの（案。`docs/plan/test3-testfirst-OrdTf-visual-check.md` に「37 回目」として足す。段 1 では一覧を直していない）

| # | 何を見るか | 期待 |
| --- | --- | --- |
| 37-1 | 36 回目の 36-5（商品を選んだ直後）・36-6・36-8 と、31・32・35 回目の見出し（31-3・31-4）・受注 ID（32-1）・顧客の選択（35-5）を、**直した後の画面で見直す** | 見た目・フォーカス・操作の感じが直す前と同じ（表の停止と戻し・フォーカスの戻し・見出しの列の境界で並べ替わらない・出荷先の上書きの確認） |
| 37-2 | 受注一覧で、受注 ID を**素早く 2 回押す**（ダブルクリック） | 詳細が 1 回だけ開き、エラーのダイアログが出ない（5 章：E2E で区別できない） |
| 37-3 | （失敗の注入が足せなかったとき）ホスト（ASPNETWebService）を止めてから、見出し・商品の選択を操作する | `ACCESS_2CS.<日付>.log` に `[ERROR]` の行（`<-----,画面名,<隠しボタン>`）が残る。商品のとき、表と「明細行追加」が操作できるように戻り、同じ行で別の商品を選ぶとその商品の単価・在庫になる。**ダイアログの出方・クライアントの動きは見ない**（`DEC-CMN-07`：定めない） |
| 37-4 | 実際の画面で、見出し・受注 ID・ページ番号・顧客・商品を 1 回ずつ操作し、`ACCESS_2CS.<日付>.log` を開く | 操作ごとに `----->`・`<-----` が 1 組ずつ（隠しボタンの名前で）出る（HB1〜HB5 の目での確認。人は 1 回だけ） |
| 37-5 | （D-1 が案 2 で、確認が読めず HB10・HB11 を作れないとき）削除・キャンセルの確認で「はい」を押す前後に `ACCESS_2CS.<日付>.log` を見る | 「はい」の後（B層の応答の後）に `<-----,OrdTfDetail,btnMain1`（キャンセルは `OrdTfEdit,btnCancel`）の行が出る。確認を出している間は、その行が無い |

---

## 10. 規約の書き直しの要否（段 1 の申告。**規約そのものはここでは書き換えない**。司令役が決定の後に直す）

| 箇所 | 要否 | 内容 |
| --- | --- | --- |
| 36 回目の決定 7 の「今の画面はまだ直していない」（`cmn-framework.md` L79） | **要** | 直した後の状態に書き直す。案文：「31・32・35・36 回目の画面（受注一覧の見出し・受注 ID・ページ番号の Enter、受注詳細〔登録・編集〕の顧客の選択・明細の商品の選択〔決定 D-1 の結果により、受注詳細の削除・登録/編集のキャンセルも〕）は、37 回目に隠しボタン経由に直した。標準のイベントでは、B層を呼ぶかの判定（多重・同じ値・重複・検証）と、行の識別のフィールドへの設定だけを行い、隠しボタン（`HiddenButton`。コンストラクタで足す。名前は `btn` で始める）の `DoClick()` で `UOC_btn…_Click` に渡す。B層の呼び出しは `UOC_` の中で `RunGuarded` に入れる。例外は `UOC_ABEND`（ACCESS ログの ERROR 行）を通り、基盤が再スローして `Program.cs` の `Application.ThreadException` が受ける（残す）。」 |
| **37 回目の決定 1（D-1。代行が GO・案 2。規約に司令役が書く）** | **要（新しい項）** | 案文：「確認（`MessageBox`）とその後の B層の呼び出しは、`UOC_` の中で行う。E2E の都合で `BeginInvoke` などでメッセージ ループへ遅らせない（遅らせると B層の呼び出しが `UOC_AfterAction` の後になり、`UOC_ABEND`・アクセスログの範囲の外になる）。アクセスログの実行時間には、確認の待ちが入る。」同じ 36 回目の決定 7 の「今の画面はまだ直していない」の書き直し（上の行）で、削除・キャンセルは、隠しボタンでなく `UOC_` の中で確認して呼ぶ形に直した、と書く（隠しボタンは、標準のイベントから B層を呼ぶ 5 つだけ）。HB6・HB7 の案 1 の書きぶり（削除・キャンセルも隠しボタン）は使わない |
| 35 回目の決定 3（呼び出しの間の 2 回目の選択） | **不要** | 「作り（2 回目を戻す・呼び出しの間は操作できなくする）は縛らない」。隠しボタンの前提でも成り立つ（標準のイベントの入口で戻す）。中身を変えない |
| 36 回目の決定 4（呼び出しの間の表の停止） | **不要** | 「応答が来ない・失敗したときも、表の操作を戻す」は隠しボタン経由でも同じ（`finally` で戻す）。任意の補足：「失敗は `UOC_ABEND` で再スローされるので、`finally` で戻す」。**決定の中身は変えない** |
| 31 回目の決定 2（多重クリックの抑止） | **不要** | 作りを縛らない |
| 隠しボタンの名前 | **足さない** | 規約が求めるのは隠しボタンで結線に載せることだけで、結線に要るのは接頭辞 `btn`（スキル）。名前（`btnHdn`）は規約にもテストの契約にもしない（E2E は見えるボタンの名前を除いて数える。1.3） |

決定の中身を変える書き直しは無い（規約の決定の候補にしていない）。

---

## 11. 申告・気付いたこと

1. **標準のイベントから B層を呼ぶ所が、対象の仕様の一覧にもう 1 つあった**：ページ番号の入力欄の Enter（`txtPageNo_KeyDown`・#5）。「ほかに見つかれば段 1 で足す」に当たるので、直す対象に足した（4.3・HB3）。
2. **`UOC` の入口から `BeginInvoke` で B層を呼ぶ所が 2 つある**（詳細の削除・登録/編集のキャンセル。#9・#10）。標準のイベントではないが、目的を満たさないので、決定 D-1 に上げた（選択肢に「BeginInvoke をやめて UOC の中で確認する」を足した）。
3. **今の E2E に、アクセスログを読むものは無かった**（HB 系の根拠は規約 決定 7 だけ）。測って、読める（1.3）ので足す。**HB 系は期待値の変更ではなく、ケースの追加**。
4. **直した後に注意が要る作り（計画へ）**：(a) **`UOC_` の中で窓を替える**（`OrdTfNavigator.Switch` が `Close()` する）ので、`UOC_AfterAction`・`RunGuarded` の `finally` が、閉じた窓の上で走る（ERR-NOTFOUND の道：`LN8`・`CU8`・`NF1`・`T3`）。HEAD でも `RunGuarded` の中で `Switch` しているが、`UOC_AfterAction` は新しい。`SetGridBusy(false)` は `IsDisposed` を見ている。(b) 標準のイベントの入口で `IsBusy` を見て、B層を呼ぶ道だけ `DoClick()` する（呼び出しの間の 2 回目が、フィールドを上書きしない・ACCESS に余分な行を出さない）。(c) `UOC_PreAction`・`UOC_AfterAction` は `perfRec` をフィールドで持つので、**`DoClick()` の中から別の `DoClick()` を呼ばない**（入れ子にしない）。(d) `UOC_FormInit` の後に走る結線の走査（1 回）に載るよう、隠しボタンはコンストラクタで足す。
5. **目で見る確認 37-x の一覧は、段 1 では直していない**（9 章は案。司令役の指示があれば足す）。
6. **XD-1（保存の多重クリック。`OrdTfEditMessageTests`）の揺れの候補**：この回は保存（UOC）を直さないので、直接の影響は無い（全件で落ちたら、そのテストだけを流し直す。決定のレポートの「既知の揺れ」）。
7. **ケース 1〜3（Web）・B層・`Shared\` は変えない**（B層のテストは流さない見込み。変えたら、net10.0 → net48 の順に全件）。

---

## 12. 段 2 の測りと Red（2026-12-18 10:09〜10:20。HEAD 1730c05 の実装。クライアントは作り直していない＝プロダクトのコードは変えていない）

**流した環境**：RDP の窓は出したまま。外の E2E は無し（流す前に iisexpress・testhost・vstest・node・テストの dotnet が無いことを確かめた。`MSBuild.exe` が 1 つ残っていたが、自分の `dotnet build` のノード〔`/nodemode:8`・10:09:34〕）。物理メモリの空きは約 7.6〜8.0 GB。DB の件数は、HB 系の流しの前後・各回の後で、始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21。`MaxOrderID=11077` も増えていない）。

### 12.1 作ったもの

| ファイル | 内容 |
| --- | --- |
| `OrdTfHiddenBtnTests.cs`（新規） | HB1〜HB5・HB8〜HB12（HB6・HB7 は D-1 が案 2 に決まったので作らない）。画面名・隠しボタンの名前は固定せず、5 章の共通の期待（見えるボタンの名前を除く `btn…`）で数える |
| `OrdTfTestBase.cs`（変更。追加のみ） | ACCESS ログの読み（`AccessLogMark`・`AccessLogSince`・`AccessLines`・`ExpectHiddenButtonRows`・`VisibleButtons`・`IsHiddenButton`。`FileShare.ReadWrite`・ISO-8859-1）。`using System.IO;`・`using System.Text;`。`BaseSetUp`・`BaseTearDown` に `this.Proxy.FailNext = 0;` を 1 行ずつ。**既存の補助の振る舞いは変えていない** |
| `CountingProxy.cs`（変更。追加のみ） | `FailNext`（次の n 件の要求を、ホストへ送らず HTTP 500 で返す。**既定は 0＝無し**）。失敗の注入は、受信件数を数えた後・ホストへ送る前に返す（完了件数は増える・`Responded` は増えない） |

**変えた範囲**：`OrdTfTestBase` を継承する全クラスが、変えた補助の対象（`BaseSetUp`・`BaseTearDown`・using・追加のメソッド）。振る舞いの変更は無い（`FailNext` の既定は 0）。プロダクトのコード（`OrdTf*.cs`）・B層・設定は変えていない。

### 12.2 測り（HEAD）

| 測るもの | 結果 |
| --- | --- |
| **P9・P10・P11 の HEAD の件数**（Enter の後 3 秒で、受信・完了の増え） | 0 件で `5`（P9）：**+1**。1 ページ（2 件）で `99`・`0`（P10）：**+1**。0 件で `abc`・空（P11）、1 ページで `abc`：**+0**（判定で止まり、サーバを呼ばない）。→ 4.3 の P10・P11 は「P10 は呼ぶ・P11 は呼ばない」。**直した後も、この件数と同じであること**（P9・P10：1、P11：0）を、段 4 の確かめ直しで見る（既存のケースは件数を読まない〔`call = false`〕ので、E2E は落ちない。段 4 の実装役は、直した後の件数を同じ手順で測って比べる） |
| **失敗の注入の応答の形**（`FailNext`＝HTTP 500） | **足せた**。クライアントは失敗を例外として扱い、**モーダルな MessageBox（`#32770`）が出る**（`ThreadException` の受け皿）。ボタンの AutomationId は `1` ではなかった（`Close` 以外の最初のボタンを押して閉じる手順にした）。ダイアログの文言・形は期待にしない（DEC-CMN-07） |
| **HB10・HB11 が HEAD で落ちること** | **落ちた**（応答を止めている間に、`<-----,OrdTfDetail,btnMain1`〔HB11 は `OrdTfEdit,btnCancel`〕の行がもう 1 行出ている：`Expected: 0 But was: 1`。HEAD は B層の呼び出しが UOC の戻りの後） |
| **LN15 の HEAD の実績** | **合格**（`Inconclusive` でなく通った。10:19 の単独の流し・18 秒）。→ 7 章 K5 は、`SetGridBusy(true)` を外すと `LN15` の `Is.False`（`OrdTfEditScreenTests.cs` L703）で落ちうる（段 4 で確かめる） |
| **確認ダイアログの読み方（D-1 の案 2 のとき読めるか。段 2 は作りが HEAD のまま）** | HEAD で、すでに**押下を `Ui.InvokeAsync`（戻りを待たない）で行っている**（`OrdTfDetailTestBase.Delete`・`DeleteThenRemoveWhileHeld`・`OrdTfEditTestBase.CancelPress`）。これは条件 (a) の「押下の `Invoke` を別のスレッドで呼んで待たずに確認ダイアログを探す」と同じ形で、案 2（`Invoke` の中で確認が開く）でも、同じ補助で読める見込み。**本当に読めるかは、作りを直した段 4 でしか測れない**（HB10・HB11 も、確認を `InvokeAsync`＋`Task.Run` で押す形で書いた）。読めなければ、条件 (a) の残りの手（実際のマウス・`BM_CLICK`）を試し、それでも駄目なら、期待を外す前に止まる（条件 (b)） |
| **ACCESS ログを E2E から読む**（1.3 の再確認） | テストの中で読めた（`FileShare.ReadWrite`。HB1〜HB5 が、操作の後のログの行を数えて、期待の行が無いことで落ちる） |

### 12.3 Red（HEAD の実装に対して、足したケースがアサーションで失敗することの確かめ）

**すべて HEAD で失敗し、落ちた期待の行は意図どおり（ACCESS ログの期待）**。操作・画面の準備の Assert（並び・ページ・電話・単価・在庫・遷移・詳細の表示）は、HEAD で通っている（HB1・HB2・HB3・HB4・HB5・HB10・HB11・HB9 の (1)(3)）。

| ケース | 流した時刻・結果 | 落ちた期待（`OrdTfTestBase.cs`・`OrdTfHiddenBtnTests.cs` の行） |
| --- | --- | --- |
| HB1〜HB5 | 10:09:59〜10:11:50（5 件）・10:16:21〜10:17:09（HB1・HB2 の再流し）：失敗 5／合格 0 | `ExpectHiddenButtonRows`（`OrdTfTestBase.cs` L467）：「ACCESS ログに、隠しボタンの終了の行（`<-----,画面名,btn…,実行時間,CPU 時間`）が出ない」`Expected: >= 1 But was: 0`（10 秒待った後） |
| HB10・HB11 | 10:11:56〜10:12:41：失敗 2 | `OrdTfHiddenBtnTests.cs`：HB10 L125・HB11 L155「応答が止まっている間に、…の終了の行がもう出ている」`Expected: 0 But was: 1` |
| HB8・HB9・HB12 | 10:12:45〜10:13:57（初回：ダイアログを閉じる補助の Assert で別の落ち方→補助を直した）／10:14:17〜10:15:29（失敗 3）／HB9 を 10:15:39〜10:16:16 に再流し：失敗 1 | `ExpectErrorRow`：「ACCESS ログに `[ERROR]` の終了の行が出ない（例外が `UOC_ABEND` を通っていない）」`Expected: >= 1 But was: 0`。HB9 は、その前の (1)（`btnAddLine` が活性に戻る）と (3)（P2 の単価・在庫）が HEAD で通っていることも確かめた（`ExpectErrorRow` を最後に回した） |

**期待値の変更は無い**（今あるテストの Assert を外す・弱める必要は出ていない）。8 章の表は「無し」のまま。

### 12.4 申告・気付いたこと（段 2）

1. **差し戻し（段 2 の 1 往復目）で、テストのコードにあった条件・期待を、5 章の表に足して合わせた**：HB10〜HB12 の確認ダイアログの本文の確かめ（EV-ORD-203 手順 1・EV-ORD-309 手順 1）、待ちの条件を `Responded` が増え `Completed` が増えていない間にしたこと、HB10 の一覧へ戻り DB から消える・HB11 の詳細へ戻ること、根拠の列（37 回目の決定 1 を足した）、HB1 を 3 件・`ExpectRows` にしたこと。HB9 の順序（`ExpectErrorRow` を最後）は、(1)(3) が HEAD で通ることを見えるようにするためで、期待は同じ。
2. **既存のクラスの確かめ**：補助（`OrdTfTestBase`・`CountingProxy`）を追加で変えたので、それを使うクラスが対象になる（全クラス）。全件は段 4 のレビュー役の 1 回に任せ、段 2 の実装役は、影響の代表として下の「12.5」のクラスを流した。
3. **K5・K6・K7 の見込み**：K5 は LN15 が通るので落ちうる。K6・K7 は HB9 で確かめる（段 4）。

### 12.5 既存クラスの回帰（補助を追加で変えたことの確かめ。代表）

`OrdTfPagingTests`（24 件。`OrdTfTestBase` の `BaseSetUp`・`BaseTearDown` を通る。10:19:44〜10:24:17）：**合格 24・失敗 0・スキップ 0**（外の E2E との重なり無し：流す前後に iisexpress・testhost・vstest・node・テストの dotnet のプロセスが無い）。DB の件数は始めの値のまま。ほかのクラスは、全件の流し（段 4 のレビュー役の 1 回）に任せる。

---

## 13. 段 4（Green）の途中の測り（2026-12-18 10:43〜11:10。直した実装〔HEAD b8e12bc＋ワーキング ツリー〕。**確認ダイアログが E2E で読めない：決定 1 の条件 (a)(b) で止まった**）

**実装**：計画 `docs/plan/test3-testfirst-OrdTfHiddenBtnCase5-winforms.md` のとおり（`OrdTfBaseForm.AddHiddenButton`、`OrdTfList` の `btnHdnSort`・`btnHdnOpenDetail`・`btnHdnPageNo`、`OrdTfEdit` の `btnHdnCustomer`・`btnHdnProduct`、削除・キャンセルは `BeginInvoke` をやめて UOC の中で確認して B層を呼ぶ〔`deletePending`・`cancelPending` を廃止。入口の `IsBusy` は保つ〕）。クライアントは `MSBuild -restore -nr:false` で組んだ（エラー 0）。テストのファイルは編集していない。

### 13.1 流した結果（外の E2E との重なり無し〔各回の前後に iisexpress・testhost・vstest・node・テストの dotnet が無いことを確かめた〕・RDP の窓は出したまま・DB の件数は終わりも始めの値のまま）

| 流し | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfHiddenBtnTests`（10 件） | 10:43:40〜10:46:35 | **合格 7（HB1〜HB5・HB8・HB9）・失敗 3（HB10・HB11・HB12）**。HB1〜HB5（隠しボタン経由で `----->`・`<-----` が出る）・HB8・HB9（失敗が `UOC_ABEND` を通り `[ERROR]` の行が出る・`btnAddLine` が戻る・P2 の単価・在庫）は **Green** |
| `OrdTfSortTests`（20 件） | 10:48:35〜10:52:39 | 合格 20 |
| `OrdTfDetailScreenTests`＋`OrdTfDetailReturnTests`（22 件） | 10:54:55〜10:59:51 | 合格 22（受注 ID の押下・復帰） |
| `OrdTfDetailDeleteTests`（15 件） | 11:00:58〜11:08:44 | **失敗 15**（すべて「期待するダイアログが出ない」。`OrdTfDetailTestBase.Delete`・`DeleteThenRemoveWhileHeld` の `WaitDialog`） |

HB10・HB11・HB12 も同じ「期待するダイアログが出ない」（`ClientApp.WaitDialog`）で失敗した。**直した実装の削除・キャンセルは、HB10・HB11 が見る「B層の呼び出しが UOC の中」までまだ届いていない（確認ダイアログを読めず、そこで止まる）**。ほかのクラス（ページ番号の `OrdTfPagingTests`、`OrdTfClearMessageTests`、`OrdTfEdit*Tests`、`OrdTfScreenTests`）は、止まったので流していない。

### 13.2 原因の切り分け（決定 1 の条件 (a)）

- **原因**：削除（`btnMain1`）・キャンセル（`btnCancel`）の押下を、テストの補助が **UIA の `Invoke`（`Ui.InvokeAsync(this.C("btnMain1"))`・`CancelPress()`）で行っている**。直した実装では確認ダイアログが `Invoke` の呼び出しの中（UI スレッドが `Invoke` を処理している間）で開くので、**`Invoke` が戻るまで外からの UIA の読みが通らず**、`FindDialog`（UIA）がダイアログを見つけられない（`BeginInvoke` を使っていた HEAD では、`Invoke` が先に戻るので読めた）。`InvokeAsync` は戻りを待たないだけで、UIA 側の呼び出しは進行中のまま。
- **試した吸収（小さな試し。`ProbeTemp.cs`＝一時のテスト 2 件。測った後に削除した。テストのファイルは編集していない）**：押下を **メッセージ（`WM_LBUTTONDOWN`/`UP`。既存の補助 `ButtonPress(id)`＝`Ui.PostClick`）で行う**と、**ダイアログが読めた**。
  - 削除：`PostClick(btnMain1)` の後、確認ダイアログが **85 ms** で見つかり、本文は「受注 ID … を削除します。よろしいですか？」（`ConfirmText` と一致）。
  - キャンセル：`PostClick(btnCancel)` の後、**96 ms** で見つかり、本文は「入力内容は保存されません。よろしいですか？」（`MsgCancel` と一致）。
  - 実際のマウス・`BM_CLICK` の `PostMessage` は、上で足りたので試していない。
- **作りは `BeginInvoke` に戻さない**（決定 1）。

### 13.3 止まった理由と、司令役への求め（条件 (b)・TESTING.md 6）

**E2E の側で吸収できる**（押下の送り方を `Invoke` から `PostClick` に替えるだけ）が、**そのためにテストのファイルの編集が要る**（段 4 の実装役は編集しない）。**外す `Assert` は無い**（期待は変わらない。期待値の変更に当たらない見込み）。編集の候補（すべて押下の送り方だけ）：
1. `OrdTfDetailTestBase.cs`：`Delete`（`Ui.InvokeAsync(this.C("btnMain1"))`）・`DeleteThenRemoveWhileHeld`（同）→ `this.ButtonPress("btnMain1")()`。
2. `OrdTfEditTestBase.cs`：`CancelPress()`（`Ui.InvokeAsync(this.C("btnCancel"))`）→ `this.ButtonPress("btnCancel")()`。
3. `OrdTfHiddenBtnTests.cs`：HB10・HB12 の `Ui.InvokeAsync(this.C("btnMain1"))`（HB11 は `CancelPress()` 経由）→ 同じ。
4. 影響を受けるクラス（押下の送り方を替えたものを使う）：`OrdTfDetailDeleteTests`（15）・`OrdTfDetailMessageTests`（6。`DEL11`・`XD4`）・`OrdTfEditSaveTests`（`CN1〜CN9` の 9 件）・`OrdTfHiddenBtnTests`（HB10〜HB12）。**期待（`Assert`・`Expect`）は変えない**。この編集は、決定 1（案 2）でダイアログを `Invoke` の中で開く作りにした結果の、操作の送り方の変更で、期待値の変更ではない（検出器の規則〔`Assert.`・`Expect(` の削除〕にも当たらない見込み。`Reviewed-with` の突き合わせは司令役の判断）。

---

## 14. 段 4 の途中の段 2 の直し（テストの直し。実装とは別のコミットにする。2026-12-18 11:12。司令役が許した。レビュー役が直し方を認め〔前の回〕、差分を承認した〔今回〕）

**何を・なぜ替えたか**：削除・キャンセルの押下の経路を、UIA の `Invoke`（`Ui.InvokeAsync(this.C("btnMain1"))`・`CancelPress()`）から、**`ButtonPress`（ボタンの窓へのマウスのメッセージ〔`WM_LBUTTONDOWN`・`WM_LBUTTONUP`。実際のクリックと同じメッセージがメッセージ ループを通る〕）**に替えた。理由は、規約 37 回目の決定 1 で確認（`MessageBox`）が UOC の中、つまり UIA の `Invoke` の中で開くようになり、`Invoke` が戻るまで外からの UIA の読みが通らないので、`Invoke` で押すと確認ダイアログが読めないため（13.2）。決定 1 の条件 (a) による吸収で、**作りは `BeginInvoke` に戻していない**。**期待（Assert・待ち・`[Basis]`）は変えていない**（8 章の「外す Assert」は無しのまま。条件 (b) には当たらない）。

**替えた箇所**（押下の送り方だけ）：
| ファイル | 箇所 |
| --- | --- |
| `OrdTfDetailTestBase.cs` | `Delete`（L132）・`DeleteThenRemoveWhileHeld`（L161）：`Ui.InvokeAsync(this.C("btnMain1"))` → `this.ButtonPress("btnMain1")()`。L132 のコメントも、新しい理由に書き直した |
| `OrdTfEditTestBase.cs` | `CancelPress`（L450）：→ `this.ButtonPress("btnCancel")()` |
| `OrdTfDetailMessageTests.cs` | `XD4` の 1 回目の削除の押下（L74）：同じく替えた（直さないと、直した作りで「期待するダイアログが出ない」で落ちる） |
| `OrdTfHiddenBtnTests.cs` | HB10（L120）・HB12（L242）：同じく替えた。HB11 は `CancelPress` を通る |
| `OrdTfTestBase.cs` | `ButtonPress`：**位置が読めないときの落とし方（選んだ方：(a)）**。押す前に、矩形が空か画面の外のときは `Assert` で「押せない：<id> の位置が読めない（矩形が空か、画面の外）」と落とす（押下が届かず、確認ダイアログの待ちの時間切れという別の形で落ちて原因が見えなくならないように）。BM_CLICK の補助 (b) は足していない |

**替えなかったもの**：登録・編集の保存（`btnMain1`。`OrdTfEditTestBase.cs` L441・`SaveStay`・`SaveToDetail`・`OrdTfEditMessageTests`・`OrdTfEditSaveTests` の `InvokeAsync(btnMain1)`）・`btnEdit`・`btnBack`・`btnNew` の押下：確認を UOC の中で出す作りに変わっていない。

**測ったこと**：一時のテスト（削除済み）で、メッセージで押すと、削除の確認が 85 ms・キャンセルの確認が 96 ms で見つかり、本文が `ConfirmText`・`MsgCancel` と一致した（13.2）。実際のマウスと `BM_CLICK` は試していない（(a) を選んだので）。

**前提が変わるケース（押下の送り方だけ。期待は同じ）**：`OrdTfDetailDeleteTests` の `DEL1`〜`DEL15`（14 件。`DEL11` は `OrdTfDetailMessageTests`）、`OrdTfDetailMessageTests` の `DEL11`・`XD4`、`OrdTfEditSaveTests` の `CancelPress` を使う `CN` 系（`CN1`〜`CN9`）、`OrdTfEditNavTests` の `NW3`・`NF2`、`OrdTfEditMessageTests` の `DDL2`、`OrdTfHiddenBtnTests` の `HB10`・`HB11`・`HB12`。

**メッセージで押す経路の違い**：非活性のボタンには届かない（`Invoke` は例外になった）。届かなければ確認ダイアログの待ちで落ちるので、通ってしまう側には揺れない（押せたのに押せなかったことになるだけ）。

**`ButtonPress` に足した位置の `Assert` は、ほかに `ButtonPress` を使うクラスにも効く**：`OrdTfClearMessageTests`（`X1` と、`PressTwiceWhileHeld` を通るケース）・`OrdTfEditMessageTests`（`XD1`）。`OrdTfClearMessageTests`（21 件）は 15.1 のとおり 12:01〜12:06 に流して合格、`OrdTfEditMessageTests`（19 件）も 11:37〜11:43 に合格。

**確かめ**：影響するクラスの結果と、新しい押下の経路での K9（`HB10`・`HB11` が `Expected: 0 But was: 1` で落ちる）は 15 章。

## 15. 段 4（Green）の結果（直した実装＋14 章のテストの直し）

### 15.1 流した結果（外の E2E との重なり無し〔各回の前後に iisexpress・testhost・vstest・node・テストの dotnet が 0 件〕・RDP の窓は出したまま・DB の件数は始めの値のまま）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfHiddenBtnTests`（10） | 11:13:32〜11:15:33 | **合格 10**（HB1〜HB5・HB8〜HB12） |
| `OrdTfDetailDeleteTests`（15） | 11:15:37〜11:19:09 | 合格 15 |
| `OrdTfDetailMessageTests`（6） | 11:21:38〜11:23:20 | 合格 6 |
| `OrdTfEditSaveTests` の `CN` 系（9）／残り（25） | 11:23:33〜11:25:59／11:26:03〜11:33:43 | 合格 9／合格 25 |
| `OrdTfEditNavTests`（8） | 11:35:04〜11:37:27 | 合格 8 |
| `OrdTfEditMessageTests`（19） | 11:37:31〜11:43:01 | 合格 19 |
| `OrdTfEditScreenTests` の `LN` 系（17）／残り（20） | 11:43:47〜11:48:22／11:49:46〜11:55:29 | 合格 17／合格 20 |
| `OrdTfPagingTests`（24） | 11:55:50〜12:00:16 | 合格 24 |
| `OrdTfClearMessageTests`（21） | 12:01:55〜12:06:41 | 合格 21 |
| `OrdTfScreenTests`（25） | 12:06:53〜12:10:46 | 合格 25 |
| 13 章の流し（実装だけ。押下の送り方を替える前）：`OrdTfSortTests`（20）・`OrdTfDetailScreenTests`＋`OrdTfDetailReturnTests`（22） | 10:48〜10:59 | 合格 20・22（押下の経路が変わらないので、再流しはしていない） |

**影響するクラス＝受注一覧・受注詳細・受注詳細（登録・編集）を開く全クラス（テストのクラスは 12 個）を、1 組ずつ流した**（隠しボタンの追加〔コンストラクタでコントロールを足す〕が、どの画面でも結線・ボタンの数え方を変えないことの確かめも兼ねる）。全件の流しではない（全件は段 4 のレビュー役の 1 回）。**失敗 0・揺れ 0**。

### 15.2 P9〜P11 の件数（直した後。12:13〜12:14。13 章の前の測り〔HEAD〕と同じ手順・同じ臨時のテスト〔削除済み〕）

0 件で `5`（P9）：Received+1・Completed+1。1 ページで `99`・`0`（P10）：+1・+1。0 件で `abc`・空、1 ページで `abc`（P11 ほか）：+0・+0。**HEAD と同じ**（12.2）。

### 15.3 壊す確かめ（直した実装を 1 か所ずつ一時的に壊し、組み直して流し、戻して組み直した。壊した版は `/tmp` に退避した正本から戻し、更新時刻を今にした）

| # | 壊し方 | 流したケース・結果（落ち方の例） |
| --- | --- | --- |
| K1 | 隠しボタンの結線を外す（名前を `btnHdn…` → `hdn…`。接頭辞 `btn` が無いので結線されない） | 失敗 12／12：`T1` 「遷移しない：OrdTfDetail の窓が出ない」`Expected: True But was: False`、`CU1` 「中継の完了件数が増えない（顧客の選択）」`Expected: >= 7 But was: 6`、`LN4`・`LN12`（商品の選択）、`HB1`・`HB3`（「…サーバが呼ばれていない」）・`HB4`・`HB5`、`P2`（2 件）・`W2`（2 件）（各 `n+1` に届かない） |
| K2 | `DoClick()` をやめて UOC の直接呼びに戻す | 失敗 5／5（HB1・HB4・HB5・HB8・HB9）：HB1・HB4・HB5「ACCESS ログに、隠しボタンの終了の行（`<-----,…,btn…`）が出ない」`Expected: >= 1 But was: 0`。HB8・HB9「ACCESS ログに `[ERROR]` の終了の行が出ない」`>= 1 But was: 0` |
| K3 | 多重の抑止を外す（標準のイベントの入口の `IsBusy` の判定・`RunGuarded` の `busy`・詳細の入口の判定） | 失敗 7／8：`X1`（検索・次へ・見出し・条件クリア・ページ番号の 5 件）「受信件数（送信は 1 件）」`Expected: 5 But was: 6`（以下 10→11・15→16・20→21・25→26）、`XD2`「lblCustomerPhone」`Expected: "03-1111-1111" But was: "03-2222-2222"`、`XD4`（詳細の削除の多重）。合格 1＝`XD4`〔`OrdTfEditMessageTests`〕 |
| K4 | 行の識別（フィールド）を設定しない（`pending…` への代入を外す。UOC は null・0 で何もせず戻る） | 失敗 6／6：`T1`（窓が出ない）・`CU1`（`Expected: >= 7 But was: 6`）・`LN4`・`HB1`・`P2`（2 件）。※K1 と同じ落ち方（B層が呼ばれない）。**古い値を読む壊し方は K7** |
| K5 | 呼び出しの間の表の停止を外す（`SetGridBusy(true)` を呼ばない） | `LN15`：「呼び出しの間の btnAddLine（非活性）」`Is.False`（`OrdTfEditScreenTests.cs` L703）`Expected: False But was: True`（HEAD で `LN15` は `Inconclusive` でなく通るので、落ちる） |
| K6 | 失敗でも表を戻さない（`SetGridBusy(false)` を `finally` から外す） | `HB9`：「btnAddLine（失敗の後に活性に戻る）」`Expected: True But was: False` |
| K7 | 失敗の後に古い行・商品の識別を残す（入口で設定せず、`finally` で消さない） | **効いた**：`HB9`(3)「txtLineUnitPrice1（数値）」`Expected: 20m But was: 10m`（P2 を選んでも P1 の単価）。消さずに残す（テスト仕様の「効くかを確かめ、効かなければ消す」は、効いたので残した） |
| K8 | （案 1 用の記録。使わない） | — |
| K9 | 確認と B層の呼び出しを `BeginInvoke` に戻す（`ButtonPress` の新しい経路で流した。HEAD での再流しの代わり） | 失敗 2／2：`HB10`・`HB11`「応答が止まっている間に、…の終了の行がもう出ている」`Expected: 0 But was: 1`（`OrdTfHiddenBtnTests.cs` L125・L155） |

**戻した後**（12:32〜12:35）：4 ファイルを退避した正本から戻し（`git diff --stat` が壊す前と同じ 183 挿入・66 削除。K9 の後は `OrdTfEdit.cs`・`OrdTfDetail.cs` が正本と一致することを `diff` で確認）、クライアントを組み直し、`OrdTfHiddenBtnTests` を流して **合格 10**。K3・K5・K9 に関わる `X1`・`XD2`・`XD4`・`LN15`・`T1` の戻した後の結果は 15.4。

### 15.4 戻した後の結果（12:34:46〜12:37:51）

`X1`（5 件）・`XD2`・`XD4`（詳細・登録/編集の 2 件）・`LN15`・`T1`（計 10 件）：**合格 10・失敗 0**。DB の件数は始めの値のまま。外の E2E との重なり無し。

### 15.5 壊す確かめの追加（Green のコミット bdc4108 の後。14:00〜14:09。外の E2E との重なり無し〔各回の前に iisexpress・testhost・vstest・node・テストの dotnet が 0 件。メモリの空き約 4.6 GB〕・RDP の窓は出したまま・DB の件数は前後とも始めの値のまま。壊した後と戻した後は、クライアントを組み直した）

**K4'（古い値を読む壊し方。K4 は UOC の先頭の null の守りで早く抜け、K1 と同じ「B層が呼ばれない」で落ちたので、行の識別の期待で落ちる形に直した）**：UOC の先頭でフィールドを消さず、標準のイベントの側では、フィールドがまだ null のときだけ設定する（2 回目以降は 1 回目の値が残る）。受注 ID とページ番号は、2 回目で窓や状態が替わり古い値の確かめが作りにくいので、見出しと顧客の 2 つで代表した。

| 壊し方 | 流したもの・時刻 | 落ちた期待の行と Expected/But was |
| --- | --- | --- |
| 見出し（`pendingSortKey`） | `OrdTfSortTests` の `W2`（2 件）14:00:30〜14:01:23 | 失敗 2／2。「一覧の受注 ID の並び」：`W2("受注日を1回")` `Expected: < "110493", "110494", "110495" > But was: < "110494", "110493", "110495" >`、`W2("受注日を2回")` `Expected: < "110496", "110497", "110498" > But was: < "110498", "110496", "110497" >`（別の列を押したのに、1 回目の列で並べ替わる） |
| 顧客（`pendingCustomerId`） | `OrdTfEditScreenTests` の `CU` 系（9 件）14:01:26〜14:04:04 | 失敗 3／9（`CU2`・`CU3`・`CU9`。顧客を 2 回選ぶケース）。「lblCustomerPhone」：`Expected: "03-2222-2222" But was: "03-1111-1111"`（2 回目の顧客を選んでも、1 回目の顧客の電話のまま）。合格 6（顧客を 1 回しか選ばないケース〔`CU1`・`CU6`・`CU7`・`CU8`〕と `CU4`・`CU5`） |

戻した後：`W2`（2 件）14:04:12〜14:04:44 合格 2、`CU` 系（9 件）14:04:48〜14:07:05 合格 9。

**K3（`XD4`〔詳細の削除の多重の押下〕だけをもう一度。`--logger "console;verbosity=normal"` で出力を残した）**：入口の `IsBusy` の判定と `RunGuarded` の `busy` を外した（K3 と同じ壊し方）。**2 回流した**：14:07:14〜14:07:57 の 1 回目は、出力を `head -40` で切ってしまい（log4net の行が多く）、結果の行が残らなかった（落ちたかどうかも記録に残っていない）。そこで、14:08:03〜14:08:38 に、同じ壊した版を同じ条件で流し直し、結果の行だけを絞って残した。2 回目の記録だけがある（1 回目と同じ落ち方だったかは、出力が残っていないので分からない）。`XD4` 失敗。**落ちた Assert は、予期しないダイアログの検知**（`ClientApp.AssertNoDialog`。出力のスタックの行は `OrdTfDetailMessageTests.cs` L85＝待ちの後の `Thread.Sleep(2000)` の直後の検知。L82 の `Eventually` の中の同じ検知ではなく）：「予期しないダイアログが出ている：削除の確認：受注 ID <テストが作った受注> を削除します。よろしいですか？」（積まれた 2 回目の押下で、削除の確認が重ねて出る。受信件数の Assert の前に落ちる）。意図した壊し方（入口の `IsBusy` を外す）で、意図した形（確認の重なり）で落ちた。

戻した後：`XD4`（14:08:46〜14:09:21）合格 1。戻した後の `git diff`（WS_sample）は空、`git status` も空（Green のコミット bdc4108 と差分無し。テスト仕様を除く）。
