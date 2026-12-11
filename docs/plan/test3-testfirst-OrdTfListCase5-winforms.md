# 計画：受注一覧・ケース 5 OrdTfListCase5（ケース5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）

仕様：[docs/spec/test3-testfirst-OrdTfListCase5.md](../spec/test3-testfirst-OrdTfListCase5.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfListCase5-winforms-tests.md](../spec/test3-testfirst-OrdTfListCase5-winforms-tests.md)（NorthwindDbSampleSpec@5a118fa。段 2 承認済み・コミット c2f95c2）、決定のレポート：[test3-testfirst-OrdTfListCase5-decisions.md](../spec/test3-testfirst-OrdTfListCase5-decisions.md)（規約の決定 1〜4。代行が GO）。規約：`docs/spec/cmn-framework.md`「画面共通」・「WindowsForms」。
B層（`Shared\`）・SQL・ケース 1〜3・親クラス 1・2・テスト（`WSClientWin_sample.E2ETests\`）は**変えない**。

## 1. 作るもの（P層と、通信制御の定義だけ）

| # | 作るもの | 内容 |
| --- | --- | --- |
| 1 | 受注一覧の画面 `OrdTfList` | 検索条件（顧客・担当者・受注日の開始/終了・出荷状況・条件クリア）、一覧（`DataGridView`・9 列・表示のみ）、総件数・ページ情報、ページ移動（先頭・前・ページ番号・次・末尾）、見出しでの並べ替え（サーバの検索）、共通メッセージ領域への表示。`EV-ORD-101`〜`105` |
| 2 | BaseForm `OrdTfBaseForm`（`MyBaseControllerWin` を継承） | 規約「WindowsForms」：フッタの 5 つのメインボタン（`btnMain1`〜`btnMain5`）、画面端のサービス論理名のドロップダウン（`ddlTransmission`。フッタの外）、共通メッセージ領域（`pnlMessageArea`。決定 1）、多重クリックの抑止（決定 2） |
| 3 | 通信制御の定義 | クライアント：`TMProtocolDefinition2.xml` に `ordTfInProcess`（`protocol="1"`）・`ordTfWebApi`（`protocol="5"`・`http://localhost:8096/WebAPIControllerForFx`＝E2E の中継）、`TMInProcessDefinition.xml` に `ordTfInProcess`（`OrdTfBusiness`）。ホスト：**`resource\Xml\TMInProcessDefinition.xml`** に `ordTfWebApi`（`OrdTfBusiness`）。クライアントの `app.config` に `OrdTfDefaultTransmission`（既定 `ordTfInProcess`） |
| 4 | 起動 | 段 2 で置いた `Program.cs` の `StartContext`・`SelectScreenDialog` のまま（`OrdTfList` を開く） |

## 2. 対象ファイルと実装の決定

| 対象（`WS_sample\WSClient_sample\WSClientWin_sample\`） | 直し方 |
| --- | --- |
| `OrdTfBaseForm.cs`（新規） | `OrdTfComboItem`（表示と値）・`OrdTfMessageKind`・`OrdTfBaseForm`。レイアウト：`pnlTransmission`（上端・`ddlTransmission`）→ `pnlMessageArea`（`Label` を 1 行 1 つ。`Name` が `msgError<n>`・`msgWarning<n>`・`msgInfo<n>`）→ `pnlContent`（`Dock = Fill`）→ `pnlFooter`（`btnMain1`〜`5`。既定で非活性）。フッタ・画面端は BaseForm に置き、各画面は `pnlContent` に内容を置く（`Dock` の配置の順に悩まない） |
| `OrdTfList.cs`（段 2 の土台を置き換え） | コントロールは**コンストラクタで**作る（`btn` の自動結線は Load の時点で走査するため。`opentouryo-layer-p-winforms-event`）。`UOC_FormInit` でメインボタンの制御・論理名の選択・選択肢の構築・初期表示。ハンドラは `UOC_btnMain1_Click`・`UOC_btnClear_Click`・`UOC_btnPageFirst/Prev/Next/Last_Click`（`protected void ...(RcFxEventArgs)`）。ページ番号の Enter・列見出しの選択は標準の .NET イベント（`TextBox.KeyDown`・`DataGridView.MouseDown`・`MouseUp`〔見出しの選択。下の実測の項〕。接頭辞の結線の対象外） |
| `WSClientWin_sample.csproj` | `<Compile Include="OrdTfBaseForm.cs" />` を足す |
| `TMProtocolDefinition2.xml`・`TMInProcessDefinition.xml`・`app.config` | 上の 3 のとおり（足すだけ。既存の論理名・URL は変えない） |
| `resource\Xml\TMInProcessDefinition.xml`（共有） | `ordTfWebApi` を足す（**共有の設定の変更**。QUALITY.md 1 節「共通の部分」。報告の冒頭に書く） |

**実装の決定（作り方。人に上げない）**

- **呼び出し**：`new CallController(MyBaseControllerWin.UserInfo).Invoke(<ddlTransmission の論理名>, pv)`（同期。3 層 C/S なので分離レベルはサーバ側で決まる）。Form1 のような非同期（`MyBaseAsyncFunc`）にしない：X-1 が「サーバの呼び出しの間に 2 回目を送らない」を同期呼び出しで確かめる（テスト仕様 1.8 の 2・9）。
- **初期表示の論理名（案 (a)）**：起動時の構成 `OrdTfDefaultTransmission`（環境変数 → `app.config` → `ordTfInProcess`）の論理名を `ddlTransmission` の既定の選択にし、その選択で初期表示を呼ぶ。`ddlTransmission` の項目は `ordTfInProcess`（表示「InProcess呼出（受注一覧）」）と `ordTfWebApi`（表示「ASP.NET WebAPI呼出（E2E 中継）」）の 2 つだけ（`testInProcess` は `LayerB` に解決されるので置かない）。論理名を後から替えたときは、再検索（`btnMain1`）で新しい論理名が使われる。
- **共通メッセージ領域（決定 1）**：BaseForm に 1 か所。`SetMessages` が、前の行（`Label`）を取り除いて破棄し、新しい行を 1 行 1 つの `Label` で足す（`Name` の接頭辞が種類。色も付ける）。呼び出し側が、エラー → 警告 → 情報の順に並べる。
- **多重クリックの抑止（決定 2）**：`RunGuarded`＝「呼び出しの最中」の旗（`busy`）。旗が立っている間の操作は何もせずに戻る。同期呼び出しの間に積まれた操作は、呼び出しの後に処理されるので、**`Application.DoEvents()` で、旗を戻す前に処理して捨てる**（「非活性にする → 呼ぶ → 活性に戻す」だけでは、積まれた 2 回目が活性に戻った後に処理されて送られる。テスト仕様 1.5）。旗は `finally` で必ず戻す（X-2）。
- **日付（決定 3）**：`TextBox`（`yyyy/MM/dd`）。入力の検証は B層が行い、項目単位の違反（`ErrorFields` に `OrderDateFrom`・`OrderDateTo`）は該当欄の直下の `Label`（`lblOrderDateFromError`・`lblOrderDateToError`）だけ、関連チェックの違反は共通メッセージ領域だけ（`DEC-CMN-04`・`05`）。**直下の `Label` は、文字が空でも大きさを持たせる**（`AutoSize = false`。大きさが 0 の `Label` は UIA の木に出ない：段 4 で実測）。
- **納期遅延の強調（決定 4）**：該当行の `DefaultCellStyle.BackColor`（`255,182,193`）。表示の後に `CurrentCell = null`・`ClearSelection()`（選択色が強調の比べに混ざらない）。
- **並べ替え**：列は `SortMode = Programmatic`（基盤の既定の並べ替えは使わない）。見出しの選択（`MouseDown`・`MouseUp` の対。下の項）でサーバの検索（`SortColumn`・`SortDescending`）を呼ぶ。同じ列なら方向を反転、異なれば昇順。ページは 1 に戻す。不可の列（合計金額・状況）は何もしない（送らない）。現在の並べ替えは見出しの `SortGlyphDirection` で示す（`DEC-ORD-16`。形は期待にしない）。**並べ替えを指定していない既定の状態（初期表示・条件クリアの後。`pSortColumn` が null）は、受注日（`colOrderDate`）に降順の印を付ける**（`EV-ORD-101` 手順 3：既定は受注日の降順。表示だけの扱いで、`pSortColumn`・`pSortDescending`・`DoSort` の反転の判定は変えない。見出しを押したときの最初の受注日は昇順のまま）。
- **ページ番号の Enter**：`AcceptButton` を置かない（Enter が検索に取られない）。`KeyDown` の Enter で `Handled`・`SuppressKeyPress` にして、ページ移動を呼ぶ。`DEC-CMN-08`：整数（大きさは限らない＝`BigInteger`）で、総ページ数より大きければ最終ページ、1 未満なら 1。空・整数でない値は移らず、入力欄を今のページ番号に戻すだけ（`RunGuarded`・サーバの呼び出しは行わない。`ParsePageNo` は整数でなければ `null` を返す）。範囲外の整数は `ParsePageNo` が詰めた値（0 件のときは B層が総ページ数 1 を返す：DEC-ORD-02）で移る。`DoMove` の範囲外（呼び出しの側の誤り）は何もしない。
- **保持する状態**：最後に実行した検索の条件・並べ替え・ページ・総ページ数を画面のフィールドに持つ。検証エラーのときは更新せず、一覧・ページ情報は直前のまま（直前の一覧が 0 件なら 0 件の知らせも出し続ける。`DEC-CMN-10`・`11`）。ページ移動・並べ替えは保持した条件で検索し、入力欄は入力のまま（`DEC-ORD-04`）。条件クリアは入力欄・保持する条件・並べ替え・ページを初期に戻し、条件なしで検索し直す（検証なし。前のエラーは残さない）。
- **前の検索のエラー**：どの操作も、前の項目単位のエラー（直下の `Label`）と共通メッセージ領域を、操作の応答で作り直す（`DEC-CMN-12`・`16`）。
- **窓の題名**：基盤（`MyBaseControllerWin`）が `Text` を括弧で囲む（「（受注一覧）」。段 4 の実測）ので、`UOC_FormInit` で「受注一覧」に戻す（E-1 の期待は題名「受注一覧」）。
- **一覧の高さ**：`DataGridView` が 20 行を一度に見せる高さ（フォームの `ClientSize` 1000 × 760。行の高さ 22・見出し 24）。
- **見出しの選択の処理は、グリッドのマウス処理が終わってから動かす**（段 4 の実測）：`ColumnHeaderMouseClick` の中でそのまま検索（再束縛）すると、次のクリックの `ColumnHeaderMouseClick` が起きない（`MouseDown`・`MouseUp` は来るがクリックにならない）ことが 2〜6 割で起きた。`BeginInvoke` で処理をメッセージ ループへ回すと 7 件・21 クリックとも取りこぼさなかった。
- **見出しの選択は、`ColumnHeaderMouseClick` ではなく `DataGridView` の `MouseDown`・`MouseUp` の対で判断する**（段 4 の実測。実装の決定）：上の `BeginInvoke` でも、再束縛の後に `ColumnHeaderMouseClick` が起きないことが残った（アプリのログで確かめた：`MouseDown`・`MouseUp` は届き、busy ではないが、`ColumnHeaderMouseClick` が起きない。B 前の版の流しで W-4・N-3 が `中継の完了件数が増えない` で繰り返し落ちた）。そこで `MouseDown` で左ボタンの押された見出しの列を覚え（`headerDownColumn`）、`MouseUp` で同じ見出しの上（`HitTest` が `ColumnHeader` で同じ列）なら `OnHeaderSelected(列)` を呼ぶ。処理は従来どおり `BeginInvoke` → `RunGuarded(DoSort)`。列の幅の境界のドラッグは、`HitTest` だけでは見出しと区別できない（プローブで、右へ 40 px のドラッグの後の MouseUp が同じ列の見出しと判定され、並べ替えの検索が走った）ので、`MouseDown` の時の列の幅（`headerDownWidth`）を覚え、`MouseUp` で幅が変わっていたら並べ替えにしない（プローブで 3 回中 2 回、幅 70→110 になり検索は走らず、見出しの中央のクリックでは走った）。この版で W-4・P-6・N-3 の 9 件が 9/9。
- **項目の直下の `Label` は、文字と同時に `AccessibleName` も書く**（段 4 の実測）：文字が空のラベルの UIA の `Name` は、隣のラベルの文字になる（開始側にだけ違反を出すと、終了側の空のラベルが開始側と同じ文言を返した）。`AccessibleName` に同じ文字（空なら空）を入れると、空のラベルは空を返す。`SetFieldError(label, text)` に集めた。
- **列の幅の境界の上の押下は、見出しの選択にしない**（段 4 の再レビューの指摘への直し。実装の決定）：探り（実クライアント・実マウス。直す前の版）で、境界の上（`SizeWE` のカーソルが出る位置）を**ドラッグせずに 1 回クリック**すると並べ替えの検索が走った（先頭の受注 ID が `11077|11076|11075` → `11011|10952|10835`。幅は変わらず）。ダブルクリックでは並べ替えが走り、幅も自動調整で変わった（170 → 176）。ドラッグ（40 px）では並べ替えは走らない（幅の比較。170 → 210）。`SizeWE` のカーソルは UIA の列の右端の 5 px 手前から 5 px 先まで（探りで 1 px ずつ測った。−6 以前は出ない）。`DataGridView.HitTest` は境界と見出しを区別しないので、`MouseDown` で押した x が、いずれかの列の右端の前後 6 px の中なら、見出しの選択にしない（`IsOnColumnDivider`。カーソルの値に頼らない：テストは `PostMessage` で押し、カーソルが動かない）。
- **`RunGuarded` の `DoEvents`**：正常の道では呼ばず、`finally` の中・`busy = false` の前に `try { Application.DoEvents(); } catch (Exception) { }` で行う（呼び出しの間に積まれた操作を、旗が立っている間に捨てる。`DoEvents` の例外で旗が戻らないことを防ぐ）。
- **範囲外（作らない）**：`SC-ORD-01-B03`・`B04`・「操作」列・受注 ID の選択、確認・知らせのダイアログ（この画面は出さない。出たら不具合：テスト仕様 1.6）、一覧状態の復元。
- 更新履歴：新規の `.cs` はファイルヘッダ（バナー・クラス情報・更新履歴の表）と XML doc、UTF-8 BOM（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-winforms-screen`（BaseForm・`UOC_FormInit`・static `UserInfo`）、`opentouryo-layer-p-winforms-event`（接頭辞の自動結線・`RcFxEventArgs`・標準イベント）、`opentouryo-winforms-crud-screens`（`DataGridView`・`DataTable` のバインド。この画面は表示のみ）、`opentouryo-transmission`（`CallController`・論理名・2 つの定義ファイル）、`opentouryo-p-call-business`（引数クラス・戻り値の `ErrorFlag`）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（流し方の決まりの参考）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路 | P層は B層を `CallController.Invoke(論理名, pv)` で呼ぶ（3 層 C/S の既定）。D層は呼ばない |
| 例外・エラー方式 | 業務エラーは `ErrorFlag`（例外ではない）。未処理の例外は基盤の `ShowErrorMessageWin`（`Program.cs`）。エラーは共通メッセージ領域か項目の直下 |
| トランザクション境界 | B層（サーバ側）。読み取りだけで、P層は持たない |
| データアクセス方式 | 変えない（B層のまま） |
| 画面設計 | 共通メッセージ領域・フッタの 5 つのメインボタン（不要なボタンは非活性）・多重クリックの抑止・ページ番号の入力 |
| セッション・セキュリティ | static `UserInfo`。画面の入力は B層が検証（日付）。SQL は B層・D層でパラメタ化済み |
| 設定 | `app.config`（`OrdTfDefaultTransmission`）と通信制御の定義を**足すだけ**。`FxPrefixOf*` は変えない |
| 親クラス 1・2 | 触らない（`MyBaseControllerWin` を継承するだけ） |

## 4. 手順

1. 始めに、Northwind2 の件数（`scripts\db-counts.ps1`。受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21・最大 11077）と、外の E2E・残った IIS Express が無いことを確かめる。
2. 上のファイルを作る・直す。`WSClientWin_sample.csproj`・`ASPNETWebService.csproj` を msbuild（`-restore -nr:false`）で組む。テストのプロジェクトを組む。
3. 小さな流しで、E-1・I-1〜I-4 などから確かめる。**全件の流しは、始める前に司令役へ返す**（人に知らせてから）。全件は、クラスごと・1 回 2 分ほどの `--filter` で分け、件数の合計が `--list-tests` と一致することを確かめる。
4. 壊す確かめ（テスト仕様 6 章の表）：1 か所ずつ壊して該当ケースが落ちることを確かめ、戻す（戻したファイルの更新時刻を今にして組み直す）。戻した後に全件を流し直す。
5. 終わりに、件数と、残った IIS Express・クライアントが無いことを確かめる。
6. **テストのファイルは変えない。** 直す必要があれば理由を書いて止まる。テストの途中で環境の事故が起きてデータが残ったら、自分で消さずに止まって報告する。

## 5. 仮・未決

- Q-10（強調の画素の比べ）は、窓が人の画面にあり、前面で隠れていないことを前提とする（テスト仕様 1.4・1.7）。揺れるときは、決定 4 の選択肢 1 に戻して Q-10 を外す（テスト仕様に書いてある）。
