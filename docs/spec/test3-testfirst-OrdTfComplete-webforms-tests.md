# テスト仕様：受注管理の残りを作り終える・ケース 3 OrdTfComplete（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@529ce4d（ブランチ proxy/ord-management。**初版は d535620 から起こし、529ce4d に追随した。d535620..529ce4d の差分は `LLD/Decisions.md` の件数と `LLD/Decisions/Common.md` の `DEC-CMN-17` の追加だけで、本文は変わっていない。`DEC-CMN-17` は、このテスト仕様の 4 章の D-1 に答えたもの（影響は CL-8 と 4 章だけ）。** `DEC-CMN-16` を含む）。以下は初版の起こし方：起こしたのは `LLD/EventSpec/Orders.md` の `EV-ORD-103`・`EV-ORD-206`・`EV-ORD-101`・`EV-ORD-102`、`LLD/UI_ElementsAndEventList/Orders.md` の `SC-ORD-01-B02`、`LLD/Decisions/Orders.md` の `DEC-ORD-03`・`DEC-ORD-19`・`DEC-ORD-22`、`LLD/Decisions/Common.md` の `DEC-CMN-04`・`DEC-CMN-05`・`DEC-CMN-12`・`DEC-CMN-16`・`DEC-CMN-17`。本文と決定記録を合わせて読んだ。食い違いは見つけていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」「WebForms」（VerifyCaTddForOT@e2e3050）・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfComplete](./test3-testfirst-OrdTfComplete.md)（**このケースは A だけ**。B はケース 1 の回で 3 ケース共通の B 層に作った〔3bdfc2d。テストは `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`〕ので、このケースでは作らない・テストしない。C はケース 2 だけ）。決定のレポート：[test3-testfirst-OrdTfComplete-decisions.md](./test3-testfirst-OrdTfComplete-decisions.md)（司令役が書く）。
前の回のテスト仕様：[受注一覧（ケース3）](./test3-testfirst-OrdTf-webforms-tests.md)・[メッセージの重なり（ケース3）](./test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)・[一覧の最新の仕様への追随（ケース3）](./test3-testfirst-OrdTfListCase13-webforms-tests.md)。同じ内容のケース 1 の回：[OrdTfComplete（ケース1）](./test3-testfirst-OrdTfComplete-mvc-tests.md)（承認・実装済み〔3bdfc2d〕。**期待の形の参考**。**この文書はその差分**で、書いていないケースは変えない）。**期待は仕様から起こし、ケース 1 から写したところは、このケースの作り（2 章・1.2 章）と 1 件ずつ突き合わせた**（突き合わせて変えた点は 2 章の表の下にまとめた）。

対象：`SC-ORD-01-B02`（条件クリア）と `EV-ORD-103`（受注一覧。E2E）。
範囲外：ケース 1・2、B（ケース 1 で済み）、C、一覧の条件検索の SQL（`OrdTfSearch.xml`・`OrdTfCount.xml`）、`footerScreen.master`・共通の JS・CSS、画面からの `DEC-ORD-100` の E2E、Windows Forms。

> **この回の根拠の ID**：`EV-ORD-103`（手順 1〜3）、`SC-ORD-01-B02`（表示名「条件クリア」・配置「検索条件領域」・活性「常時」）、`SC-ORD-01-I01`〜`I08`、`EV-ORD-102`（手順 2 以降・手順 3 の並べ替えの維持・手順 5 の条件の保持）、`EV-ORD-101`（手順 7 の 0 件の知らせ）、`EV-ORD-104`（保持された条件でのページ移動）、`EV-ORD-106`・`EV-ORD-206`（詳細へ行って戻る）、`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-03`、`DEC-CMN-12` の理由（0 件の知らせは操作ごとに当たり直す）、`DEC-CMN-16`（前の検索のエラーを、条件クリアの後に残さない）、`DEC-CMN-17`（一覧へ戻ったときに出ている操作の結果の知らせを、一覧での次の操作の後に残さない）、`DEC-ORD-22`、`EV-ORD-203`（手順 6）、`DEC-CMN-04`・`DEC-CMN-05`（違反の表示先）、`DEC-ORD-09`（`MsgFormat`）、規約「画面共通」（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う）、規約「WebForms」（二重送信の防止：`FxDoubleTransmissionCheck` を on にする）。
> **決まっていること（テストの前提。ケース 1 と同じ）**：
> - `EV-ORD-103`：`I01`〜`I04` を未指定に、`I05` を「すべて」に戻す。並べ替えを既定（受注日の降順、同日は受注 ID の降順）に、ページを 1 に戻す。`EV-ORD-102` の手順 2 以降を条件なしで実行する（検証は無い）。
> - `SC-ORD-01-B02`：表示名「条件クリア」、配置「検索条件領域」、活性「常時」。規約により、メインボタン（フッタの 5 つ）に含めない。
> - 一覧状態（条件・並べ替え・ページ）は、実行した検索のたびに Session（`OrdTfListState`）に保持され、詳細から戻ったときに復元される（`EV-ORD-206`・`DEC-ORD-19`）。クリアは、その一覧状態も「条件なし・既定の並び・1 ページ目」にする（対象の仕様）。
> - `DEC-CMN-16`：クリアの応答では、共通メッセージ領域にも項目の直下にも前の検索のエラーを出さない。0 件なら `EV-ORD-101` 手順 7 のとおり 0 件の知らせ。
> - ボタンの id は `btnClear`（ケース 3 は `ClientIDMode="Static"`。対象の仕様「名前（固定）」）。

## 0. 進め方の前提

- 作るのは、**E2E（A）の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` に足す。**CL-8 だけは、削除の操作の部品〔`AskDeleteAsync`・`AnswerAsync`・`ExpectConfirmMessageAsync`〕がある `OrdTfDetailScreenTests.cs` に足す**）。P層の直し（`Aspx\OrdTf\OrdTf.aspx`・`OrdTf.aspx.cs`・`OrdTf.aspx.designer.cs`）は段 4。B層・SQL・`Shared\`・マスタページは変えない。**この段（段 1）ではテストのコードも実装も書かない。**
- 既存の補助（`Loc`・`Rows`・`Cell`・`SelectAsync`・`FillAsync`・`ClickAsync`〔押した後に POST の応答と読み込みの完了を待つ〕・`OpenAsync`・`SearchAsync`・`SortAsync`・`GoPageAsync`・`ExpectListAsync`・`Range`・`OpenBackAsync`・`ClickOrderIdAsync`・`MessageRows`・`SubmitGuard`・`TestData`・`Start2198`）を使う。テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・逐次実行・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は前の回のとおり。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる（始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。**在庫の合計と未出荷が始めと同じか**を必ず見る。
- **この段の確かめ**（2026-12-09 に、読むだけで行った）：`scripts/db-counts.ps1` の値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）で始めの値どおり。テストは流していない。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgNone` =「該当するデータがありません。」、`MsgFormat` =「受注日は yyyy/MM/dd の形式で指定してください。」（`DEC-ORD-09`）、`MsgRelation` =「受注日の開始は終了以前を指定してください。」。
- **設定（`WebForms_Sample\WebForms_Sample\app.config` の実物を読んだ）**：`FxDoubleTransmissionCheck` = `on`（41 行。基底クラスがフォームの onSubmit に `return Fx_OnSubmit();` を付ける）。`FxPrefixOfButton` = `btn`（9 行。接頭辞 `btn` で始まる id のコントロールは、フレームワークが Click を自動結線する。ボタンの id が `btnClear` なので、ハンドラは `UOC_btnClear_Click`）。`FxScreenTransitionMode` = `off`（51 行。この回に関係しない）。名前の似た設定（`FxPrefixOfLinkButton` など）を取り違えない。
- **マスタページ `footerScreen.master`（実物を読んだ）**：フォーム `form1` は `defaultbutton="btnMain1"`（62 行）。フッタ部は `<div id="footer-buttons">`（94 行）の中に `btnMain1`〜`btnMain5`（`ClientIDMode="Static"`）。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 画面の id・class（P層。受注一覧 `OrdTf.aspx`）

前の回の表への**追加**（既存の指定は変えない）。ケース 1 の 1.1 との違いを太字にした。

| 対象 | 指定 |
| --- | --- |
| 条件クリアのボタン | `<cc1:WebCustomButton ID="btnClear" ClientIDMode="Static" runat="server" Text="条件クリア" ...>`（アクセシブル名が「条件クリア」。常時活性。`btnNew` と同じ種類のボタン）。**接頭辞 `btn` で Click が自動結線される**（`UOC_btnClear_Click`）。**フッタ部のメインボタンにしない**（`#footer-buttons` の中に置かない。`#btnMain1`〜`#btnMain5` の 5 つは変えない） |
| 検索条件の領域 | `<div id="searchArea">` が、条件の 5 つの入力（`#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo`・`#ShippedStatus`）と `#btnClear` を含む。**検索結果（`#orderList`・`#totalCount`・`#pageInfo`・`#pageNo`）は含まない**。領域の見た目・並びは実装に任せる（仕様の「検索条件領域」を、テストが確かめられる形にした） |
| 暗黙の送信（**ケース 1 と違う**。テストは確かめない） | マスタのフォームが `defaultbutton="btnMain1"` なので、入力欄の Enter は検索になり、**`#btnClear` の DOM の位置に左右されない**（ケース 1 の「見えない検索ボタンより後ろに置く」は要らない）。**`#btnClear` を `defaultbutton` にしない・`btnMain1` の指定を変えない**（実装の決定） |
| 二重送信の防止 | `#btnClear` の送信も、フォームの `onSubmit="return Fx_OnSubmit();"`（`FxDoubleTransmissionCheck` = on で基底クラスが付ける）を通す。`UseSubmitBehavior="false"` で `__doPostBack` にする場合も、`__doPostBack` は onSubmit を呼んでから送るので外れない。`form.submit()` を直接呼ばない |
| クリアのハンドラの動き（実装の決定） | `UOC_btnClear_Click` が、(1) **`ClearMessages()` を先頭で呼ぶ**（`#messageArea` の `InnerHtml`・`#OrderDateFromError`・`#OrderDateToError` の `Text` は ViewState で次のポストバックへ持ち越されるため。1.2 の経路 M）、(2) **入力欄を未指定にする**（`CustomerID`・`EmployeeID` を空白の選択肢、`OrderDateFrom`・`OrderDateTo` を空、`ShippedStatus` を「すべて」。ポストバックで入力された値が戻ってくるため、明示的に設定する。経路 I）、(3) **保持する条件を未指定にする**（`Retain`、`PSortColumn` を空、`PSortDescending` を false。経路 V）、(4) 今の検索をページ 1 で呼んで表示し、`RetainPage` で ViewState のページと **Session の一覧状態を更新する**（`ShowList`・`RetainPage`。経路 S）。検証はしない。`Page_Load` の初回表示（`UOC_FormInit`）・`btnMain1`・`btnSortGo`・`btnPageGo`・ページ移動のボタンは変えない |

### 1.2 Web Forms の状態の持ち方と、クリアの後に前の条件が残る経路（今の `OrdTf.aspx.cs` を読んで確かめた）

Web Forms は、MVC と違い、**要求をまたいで状態が自動で持ち越される**（ViewState・ポストバックの入力値）。クリアの後に前の条件・前のエラーが残りうる経路を、すべて挙げ、各経路を確かめるケースを 2 章に置いた。

| 経路 | 状態の持ち方（今の作り） | クリアの後に何が残りうるか | 確かめるケース |
| --- | --- | --- | --- |
| V：保持する条件（ViewState） | `PCustomerID`・`PEmployeeID`・`POrderDateFrom`・`POrderDateTo`・`PShippedStatus`（`Retain`）、`PSortColumn`・`PSortDescending`、`PPageNo`・`PTotalPages`（`RetainPage`）。**ページ移動・並べ替えはこの値で検索する**（`MovePage`・`UOC_btnSortGo_Click`）。入力欄の今の値ではない（DEC-ORD-04） | クリアが入力欄だけ戻して ViewState を直さないと、クリアの応答の一覧は条件なしでも、**次のページ移動・並べ替え・検索の後で前の条件が戻る**。項目ごとに直し忘れうる（顧客・担当者・日付の開始・終了・出荷状況・並べ替えの列と方向） | CL-2（5 つの条件を全部入れて、クリア後に次へ）・CL-3（並べ替え） |
| I：入力欄（ポストバックの値） | `TextBox.Text`・`DropDownList.SelectedValue` は、ポストバックで入力された値・選んだ値が自動で戻る（ViewState） | ハンドラが設定しないと、クリアの応答でも入れた値のまま | CL-2・CL-4 |
| P：ページ番号の入力欄 `#pageNo` | `ShowList` が毎回今のページ番号を設定する（入力された値を上書き） | Enter を押さずに値だけ入れてクリアしたとき、入れた値が残る作りになりうる | CL-2 |
| M：メッセージ（ViewState） | `#messageArea`（`runat="server"` の `div`）の `InnerHtml` と、`#OrderDateFromError`・`#OrderDateToError`（`Label.Text`）。`ClearMessages` が消すまで次のポストバックにも出る | ハンドラが `ClearMessages` を呼ばないと、**前の検索のエラーも 0 件の知らせも、クリアの応答に残る**（`DEC-CMN-16`・`EV-ORD-101` 手順 7） | CL-4（3 ケース） |
| S：Session の一覧状態 | `OrdTfListState`。`RetainPage` が実行した検索のたびに保存する。詳細から戻る（`?back=1`）と復元される | クリアが `RetainPage` を通らないと、Session は前の条件のまま。詳細から戻ると前の条件・並べ替え・ページが復元される | CL-5 |
| H：見えない hidden（`sortKey`・`openId`） | `HiddenField`。ポストバックで値が戻る | `sortKey` はクリアの後も前の列キーが残る。ただし読むのは `UOC_btnSortGo_Click` だけで、**押すたびに画面の script が値を入れてから送る**ので、前の値は使われない。`openId` も同じ（`UOC_btnOpenGo_Click`） | **経路にならない**（読んで確かめた。ケースにしない。8 章） |
| B：戻ったときのメッセージ（Session） | `OrdTfBackError`・`OrdTfBackInfo`。`?back=1` の初期表示が取り出して消し、`AddMessage` で `#messageArea` に出す（以後は ViewState で持ち越される） | 削除の完了・ERR-NOTFOUND などの知らせが出ている一覧でクリアすると、**知らせがクリアの応答に残るか**は、`ClearMessages` を呼ぶかで決まる | CL-8（`DEC-CMN-17` で決まった。4 章） |

## 2. A：検索条件のクリア（E2E。CL-1〜CL-7 は `OrdTfScreenTests`、CL-8 は `OrdTfDetailScreenTests` に足す。8 メソッド・10 ケース）

**足す補助（テストのコード。仕様ではない）**：`ClearAsync()`（`ClickAsync("#btnClear")`）、`BaselineAsync()`（20 行の受注 ID の並び・`#totalCount` の文字・`#pageInfo` の文字を、`Expect(Rows).ToHaveCountAsync(20)` の後に読む）、`ExpectInitialInputsAsync()`（5 つの入力が初期：`#CustomerID`・`#EmployeeID` の値が空、`#OrderDateFrom`・`#OrderDateTo` が空、`#ShippedStatus option:checked` のテキストが「すべて」）、`ExpectBaselineAsync(b)`（`#totalCount`・`#pageInfo` が b と同じ、一覧が b の並び、`#pageNo` の値が 1）。

**「条件なしの検索と同じ結果」の確かめ方**（対象の仕様「データを書き換えるテスト」）：件数そのものを決め打ちにしない。**テストの始め（条件を入れる前）に、`/Aspx/OrdTf/OrdTf.aspx` を開いた初期表示の 20 行・総件数・ページ情報を基準 b として読み**、クリアの後が b と同じになることで確かめる（E2E は逐次で、b を読んだ後に受注を足す所は無い）。ページ数 `M` も b から読む。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| CL-1 | クリア_ボタンの配置と表示名と活性 | SC-ORD-01-B02, EV-ORD-103, 規約：画面共通（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う）, DEC-CMN-10, EV-ORD-101（手順 7） | 顧客 K（受注 0 件） | (1) 一覧を開く。(2) K で検索（0 件）→ 0 件の知らせの情報 1 行を待つ。(3) 受注日の開始 `2198/03/11`・終了 `2198/03/10` で検索（関連チェックの違反）→ 共通メッセージ領域がエラー → 0 件の知らせの 2 行になるのを待つ（`DEC-CMN-10`。直前の一覧が 0 件なので両方出る）。各状態で確かめる | 各状態（初期・0 件・検証エラーの後）で：`#btnClear` が 1 つあり、アクセシブル名が「条件クリア」、見えて、活性（`SC-ORD-01-B02` 活性「常時」）。**配置**（初期の状態で）：`#searchArea #btnClear` が 1、`#searchArea` が `#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo`・`#ShippedStatus` を含む（各 1）、`#searchArea #orderList` が 0、`#searchArea #pageInfo` が 0。`#footer-buttons #btnClear` が 0、`#footer-buttons [id^='btnMain']` が 5（メインボタンに含まれない・フッタの 5 つは変わらない） |
| CL-2 | クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる | EV-ORD-103（手順 1・3）, SC-ORD-01-I01〜I05, EV-ORD-102（手順 2 以降）, SC-ORD-01-I06〜I08, EV-ORD-102（手順 5：条件を一覧状態として保持）, EV-ORD-104（入力：保持された検索条件）, DEC-ORD-04 | 顧客 K・担当者 E（テストが作る）。K・E の受注 45 件（`NewOrdersSequence(k, 45, Start2198, employeeId: e)`。i 番目の受注日は 2198/01/01 の i 日後＝2198/01/02〜2198/02/15。未出荷） | (1) 一覧を開き、基準 b を読む。(2) 5 つの条件を入れる：`#CustomerID` = K、`#EmployeeID` = E、`#OrderDateFrom` = `2198/01/02`、`#OrderDateTo` = `2198/02/05`（35 番目の受注日）、出荷状況「未出荷」。(3) 検索 → 「全 35 件」・「1 / 2 ページ」を確かめる。(4) `#pageNo` に `2` を入れる（**Enter は押さない**）。(5) `#btnClear` を押す → 下の期待を確かめる。(6) `#btnPageNext`（次へ）を押す | (5) の後：5 つの入力がすべて初期（`ExpectInitialInputsAsync`）。**一覧が b と同じ**（`ExpectBaselineAsync(b)`：総件数・ページ情報・20 行の並び・**`#pageNo` = 1**＝入れただけの値が残らない。経路 P）。`#messageArea` に行が無い。`#OrderDateFromError`・`#OrderDateToError` が空。待ち方：総件数が「全 35 件」でなくなるのを待つ（`Expect` の再試行）。**(6) の後**：`#pageInfo` が「2 / M ページ」、`#totalCount` が b の総件数と同じ（「全 35 件」でも、条件の一部が残った件数でもない）。理由：`EV-ORD-103` 手順 3 → `EV-ORD-102` 手順 5 で保持される条件は「条件なし」で、次のページ移動はその条件で動く（`DEC-ORD-04`。経路 V）。**条件の値は、どの 1 つが ViewState に残っても総件数が b とずれるよう選んだ**：顧客 K・担当者 E は 45 件に絞る、開始 `2198/01/02` は既存の古い受注を外す、**終了 `2198/02/05` は K・E の 36〜45 番目（10 件）を外す**（終了を `2198/12/31` にすると、残っても b と同じ総件数になり見逃す）、「未出荷」は出荷済を外す。K の 45 件は条件なしの一覧でも先頭に並ぶので、2 ページ目の受注 ID の並びでは見分けられない。総件数とページ情報で確かめる |
| CL-3 | クリア_並べ替えとページが既定に戻りその後の検索も既定の並び | EV-ORD-103（手順 2・3）, EV-ORD-102（手順 3：並べ替えは現在の指定を維持する）, SC-ORD-01-I06 | 顧客 K の受注 21 件（2198 年。ページが 2 つ以上あることの保証。条件なしの一覧は既存の受注と合わせて元から 2 ページ以上） | (1) 一覧を開き、基準 b を読む。(2) 見出し「受注 ID」（`#sortOrderID`）を押す（昇順）→ 1 行目の受注 ID が b の 1 行目と異なることを待つ。(3) `#btnPageNext`（次へ）→ 「2 / M ページ」。(4) `#btnClear` を押す。(5) 検索（`#btnMain1`。条件は無いまま） | (4) の後：`ExpectBaselineAsync(b)`（受注日の降順・同日は受注 ID の降順＝基準 b の並びに戻り、「1 / M ページ」・`#pageNo` = 1）。**(5) の後も b と同じ並び**（`EV-ORD-102` 手順 3 は並べ替えを現在の指定のまま維持するので、クリアが `PSortColumn`・`PSortDescending`〔ViewState〕を既定に戻していなければ、受注 ID の昇順に戻ってしまう。経路 V） |
| CL-4 | クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る（3 ケース：`"0件"`・`"関連チェック"`・`"項目の違反"`） | EV-ORD-103（手順 1・3）, SC-ORD-01-B02（活性「常時」）, EV-ORD-101（手順 7：0 件の知らせは 0 件のときだけ）, DEC-CMN-12（理由：0 件の知らせは一覧の状態の知らせで、操作ごとに当たり直す）, DEC-CMN-16（前の検索のエラーを、条件クリアの後に残さない）, DEC-CMN-04・DEC-CMN-05（違反の表示先）, DEC-ORD-03（検証エラーでは直前の一覧を残す）, DEC-ORD-09（`"項目の違反"` の前段の文言 `MsgFormat`） | 顧客 K（受注 0 件）、別のテスト用の顧客 L の受注 1 件（2198 年。`NewOrdersSequence(l, 1, Start2198)`）。基準 b は、その受注を含む一覧の初期表示で読む（b が 0 件でないことを、テストが自分で入れた行で保証する） | `"0件"`：K で検索 → `MsgNone` の情報 1 行・「全 0 件」を確かめ、`#btnClear`。`"関連チェック"`：受注日の開始 `2198/03/11`・終了 `2198/03/10` で検索 → `MsgRelation` のエラー 1 行（共通メッセージ領域）を確かめ、`#btnClear`。`"項目の違反"`：受注日の開始に `abc` を入れて検索 → `#OrderDateFromError` が `MsgFormat`（項目の直下）を確かめ、`#btnClear` | 3 ケースとも：5 つの入力が初期、一覧が b と同じ（`ExpectBaselineAsync(b)`）、**`#messageArea` に行が無い**（`MessageRows.ExpectNoRowsAsync`。0 件の知らせも前のエラーも残らない。クリアの結果は 0 件でない）、**`#OrderDateFromError`・`#OrderDateToError` が空**。**前のエラーは、関連チェック（共通メッセージ領域）と項目単位の違反（項目の直下）の両方で確かめる**（片方だけだと、もう片方を持ち回る作りを見逃すため。Web Forms では、どちらも ViewState で持ち越される。経路 M）。**確かめる順と待ち方（ケースで違う）**：`"0件"` は、総件数が「全 0 件」でなくなる（一覧が b と同じになる）のを待ってから、入力・メッセージを確かめる。**`"関連チェック"`・`"項目の違反"` は、検証エラーの後も一覧が b のまま残る（`DEC-ORD-03`）ので、一覧ではクリアの応答の画面に替わったことが分からない**。そこで、**先に `ExpectInitialInputsAsync()` で、入れた値（`2198/03/11`・`2198/03/10`、または `abc`）が消えて入力が初期になるのを待つ → 一覧が b と同じ → `#messageArea` に行が無い・`#OrderDateFromError`・`#OrderDateToError` が空**の順で確かめる。理由：`"項目の違反"` では `#messageArea` がクリアの前から空（`DEC-CMN-05`）なので、新しい画面を待たずに確かめると、エラーを共通メッセージ領域へ持ち回る作りを見逃す（`ClickAsync` は POST の応答と読み込みの完了を待つが、待ち方を頼りにしない） |
| CL-5 | クリア_詳細から戻っても一覧はクリアした状態のまま | EV-ORD-103（手順 2・3：一覧状態もクリア）, EV-ORD-206, DEC-ORD-19, 画面遷移 F-2（一覧状態の保持）, EV-ORD-106 | 顧客 K の受注 45 件（2198 年） | (1) 一覧を開き、基準 b を読む。(2) 顧客 K で検索 → 「全 45 件」。(3) 見出し「受注 ID」で並べ替え → `#pageNo` に `2` を入れて Enter → 「2 / 3 ページ」。(4) `#btnClear` → `ExpectBaselineAsync(b)` を待つ。(5) 1 行目の受注 ID のリンクを押す（`ClickOrderIdAsync(0)`）→ 詳細（`#orderId` が押した ID）。(6) `#btnBack`（一覧へ戻る）を押す | 戻った一覧：5 つの入力が初期（顧客・担当者・日付が空、出荷状況「すべて」）、`ExpectBaselineAsync(b)`（条件なし・既定の並び・「1 / M ページ」・`#pageNo` = 1。クリアが Session の一覧状態〔`RetainPage` の `OrdTfListState.Save`。経路 S〕を更新していなければ、顧客 K・受注 ID の昇順・2 ページ目が復元される）。`#messageArea` に行が無い |
| CL-6 | 送信_条件クリアの送信中の2回目の送信は止める | 規約：WebForms 二重送信の防止（`FxDoubleTransmissionCheck` = on）, EV-ORD-103 | 顧客 K の受注 2 件（2198 年）。基準 b は一覧の初期表示で読む | (1) 一覧を開き、b を読む。(2) K で検索 → 2 行を待つ。(3) `SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs)` → `SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnClear", posts)` | 応答の後（待ちは 10 秒）に一覧が 20 行になり（`ExpectBaselineAsync(b)`）、**`posts.Count` が 1**（2 回目の送信が止められた）。既存の `送信_送信中の2回目の送信は止める` と同じ形 |
| CL-7 | 送信_条件クリアの送信で処理中ダイアログが出る | 規約：WebForms 二重送信の防止, EV-ORD-103 | CL-6 と同じ | (1)(2) は CL-6 と同じ。(3) `SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs)`・`WatchProgressDialogAsync` → `#btnClear` を `NoWaitAfter` で押す | `SubmitGuard.ExpectProgressDialogAsync` が通る（処理中ダイアログが出る。`Fx_OnSubmit` を通っている）。応答の後に `ExpectBaselineAsync(b)` |
| CL-8 | クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない（`OrdTfDetailScreenTests`） | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-103 | 顧客 K の受注 2 件（`ids = NewOrdersSequence(k, 2, Start2198)`。`ids[1]` が新しい＝1 行目） | (1) 一覧を開き、K で検索 → 2 行。(2) 1 行目（`ids[1]`）の受注 ID を選び、詳細へ（`#orderId` = `ids[1]`）。(3) 削除（`AskDeleteAsync`）→ 確認メッセージ（`ExpectConfirmMessageAsync`）→ 承認（`AnswerAsync(true)`）→ 一覧へ戻る。(4) 戻った一覧で、`#messageArea` が「受注 ID `ids[1]` を削除しました。」の情報 1 行・`#CustomerID` が K・総件数「全 1 件」であることを確かめる。(5) `#btnClear` を押す | **待ち方：先に `#CustomerID` が空に戻る（入力が初期になる）のを待つ**（K の検索条件が戻った画面から、クリアの応答の画面に替わったことの印。戻った一覧の削除の完了の知らせは、クリアの前から出ているので、新しい画面を待たずに不在を確かめると見逃す）。その後：5 つの入力が初期（`#OrderDateFrom`・`#OrderDateTo` が空、出荷状況「すべて」）、一覧が条件なしの 1 ページ目（20 行・`#pageNo` = 1・総件数が「全 1 件」でない・1 行目が `ids[0]`＝残った K の受注。2198 年の受注は新しい順で先頭に並ぶ）、**`#messageArea` に行が無い**（`DEC-CMN-17`：削除の完了の知らせは、クリアの応答に出ない。クリアの結果は 0 件でないので、0 件の知らせも無い）、`#OrderDateFromError`・`#OrderDateToError` が空。DB：`ids[1]` の受注は 0 件（削除は済み。読むだけで書き換えない）。**ほかの操作（検索・ページ移動・並べ替え）で知らせが消えることは、この回の範囲が条件クリアなので、新しい期待にしない**（`DEC-CMN-17` は 3 つとも消すと決めた。既存のテストが見ていない分は、この回では足さない） |

**ケース 1（MVC）の表との突き合わせで変えた点**：

- CL-2：**条件の値**（開始 `2198/01/02`・終了 `2198/02/05`・「全 35 件」「1 / 2 ページ」）と、**(4)「`#pageNo` に入れただけで Enter を押さずにクリア」と `#pageNo` = 1 の確かめ**を足した（経路 P。MVC は `#pageNo` がモデルの値で、この経路が無い）。MVC は終了 `2198/12/31`・「全 45 件」だったが、終了が残っても総件数が b と同じになり、ViewState の `POrderDateTo` の直し忘れを見逃すので変えた。
- CL-1・CL-5・CL-6・CL-7：URL（`/OrdTf` → 一覧の `.aspx`）と、二重送信の根拠（スキル `opentouryo-layer-p-mvc` → 規約「WebForms」の `FxDoubleTransmissionCheck`）に合わせた。期待は同じ。
- CL-4：期待・待ち方は同じ。**確かめる対象の持ち越しの経路が違う**（MVC は要求ごとにモデルを作り直すので、持ち越す仕組みを足さない限り出ない。Web Forms は ViewState で持ち越すので、`ClearMessages` を呼ばないと出る）。ケースは同じで、落ちる原因が違う。
- MVC の CL-1 の「`#btnClear` を見えない検索ボタンより後ろ」は、Web Forms では契約にしない（`defaultbutton="btnMain1"`。1.1）。

- **CL-8 はケース 1 の表に無い**（MVC は要求ごとにモデルを作り直すので、戻ったときの知らせはクリアの応答に出ない。Web Forms は `#messageArea` の `InnerHtml` が ViewState で持ち越されるので、`ClearMessages` を呼ばないと残る。経路 B）。ケース 1・2 には、`DEC-CMN-17` の結果として、同じ期待を足す回があるかを司令役が決める。
- 範囲：CL-1〜CL-5・CL-8 は仕様の振る舞い、CL-6・7 は送信の決まり（足した送信元を二重送信の防止から外さない）。**前の検索のエラーが残っているときのクリアの扱いは `DEC-CMN-16`（消す）で決まった**（CL-4 の `"関連チェック"`・`"項目の違反"` が確かめる）。
- 受注 ID のリンク（CL-5 の 5）が指す受注は、基準 b の 1 行目。詳細は読むだけで、DB を書き換えない。
- 状態を変える要求の CSRF 対策：条件クリアが変えるのは、その利用者の一覧状態（ViewState・Session）だけで、DB は書き換えない。Web Forms の既存のボタン（`btnNew`・`btnMain1` など）と同じ仕組み（`WebCustomButton`・フォームのポストバック）に乗せる。**今の作りに `ViewStateUserKey` などの設定は見つけていない**（`WebForms_Sample` の `.cs`・`.config`・`.master` を検索した）ので、既存のボタンと同じ水準で、この回で足さない（ケースにしない）。**段 4 のレビューで、`#btnClear` が既存のボタンと同じ経路に乗っていて、`GET` で状態を変えていないことを実装を読んで確かめる**（`QUALITY.md` 4 節）。

## 3. 守りの表（既存のテストに守らせるもの）

足すのは、ボタン・領域（`#searchArea`）・`UOC_btnClear_Click` で、`UOC_FormInit`・`btnMain1`・`btnSortGo`・`btnPageGo`・ページ移動は変えない。壊れうるのは、フォームの中の DOM の並び・送信元の増加・`#contents` 内のレイアウト。

| 守る振る舞い | 守っている既存のテスト | 実際に値を変えて確かめているか | 足りないところ |
| --- | --- | --- | --- |
| フッタのメインボタンは 5 つ（検索だけ活性）で、条件クリアが入らない | `初期表示_ボタン`（`#footer-buttons #btnMain1`〜`5`・アクセシブル名・活性） | 確かめている（ただし `#btnClear` が無いことは見ない） | → CL-1（`#footer-buttons #btnClear` が 0・`btnMain*` が 5） |
| 見出しは並べ替えのリンクと表示名のまま | `初期表示_一覧とページ情報`（`#orderList thead th` のテキスト）、`並べ替え_*` | 確かめている | 領域を足しても `th` を変えない（`#searchArea` は結果の外） |
| 検索・並べ替え・ページ移動が、保持された条件・入力欄の今の値で動き分ける | `検索_*`・`ページ切替_入力欄だけ変えても最後に検索した条件で移る`・`並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える` | 確かめている（入力欄だけ変えて、保持された条件で動くことを見る） | クリアが ViewState の条件を直すか → CL-2 (6)・CL-3 (5) |
| 前の検索のエラーは次の操作（ページ移動・ページ番号の入力・並べ替え）の後に消える | `メッセージ_前の検索のエラーは次の操作の後に消える`（関連チェック・項目の違反 × 操作） | 確かめている（ViewState の持ち越しを `ClearMessages` が消すことを見る） | クリアが同じ扱いか → CL-4。**`DEC-CMN-12` の「次の操作」にクリアは入らない**ので、既存のテストは見ない |
| 二重送信の防止（`return Fx_OnSubmit();` が付いたフォーム） | `送信_送信中の2回目の送信は止める`・`送信_並べ替えとページ番号の...` | 確かめている | → CL-6・CL-7（`#btnClear` の送信） |
| 一覧状態の保持・復元（Session `OrdTfListState`） | `一覧_ページ番号の入力で移ったページが詳細から戻ると復元される`（`OrdTfScreenTests`）、`一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`（`OrdTfDetailScreenTests`） | 確かめている（検索・ページ番号の入力のあとの Session の復元） | → CL-5（クリアのあとの Session の復元） |
| 新規登録・受注 ID の選択の送信元（見えないボタン・`btnNew`）が動く | `一覧_受注IDを選ぶと詳細へ遷移する`・`新規登録_*` | 確かめている | 領域を足しても `#btnNew` が `#orderList` より前・フッタの外のまま（`新規登録_一覧状態を保持して登録のURLへ遷移する` が見る） |
| 入力欄の Enter は検索（`defaultbutton="btnMain1"`） | — | 確かめていない（ケースが無い） | 仕様に Enter の決まりが無いので、ケースにしない（8 章）。マスタページは変えない |

## 4. 仕様の決定の候補

### D-1：受注一覧へ戻ったときに出ている知らせ（削除の完了・ERR-NOTFOUND など）が、条件クリアの応答に残るか（**決まった：`DEC-CMN-17`＝1. 消す**。NorthwindDbSampleSpec@529ce4d。決めた者：代行。以下は上げたときの表）

| 項目 | 内容 |
| --- | --- |
| 仕様の ID | `EV-ORD-206`・`EV-ORD-101`（`?back=1` の復帰）、`DEC-ORD-22`（削除の完了メッセージは情報）、`DEC-ORD-28`（ERR-NOTFOUND で一覧へ戻る）、`DEC-CMN-12`・`DEC-CMN-16`（前の**検索の**エラーを次の操作・条件クリアの後に消す）、`EV-ORD-103`（検証内容「なし」。出力 `I01`〜`I08`） |
| 問い | 受注の削除の後に一覧へ戻ると「受注 ID nnn を削除しました。」（情報）が出る（編集の ERR-CONFLICT・ERR-NOTFOUND でも戻りのエラーが出る）。この知らせが出ている一覧で条件クリアを押したとき、クリアの応答に、その知らせを出し続けるか。`DEC-CMN-12`・`DEC-CMN-16` は**前の検索のエラー**だけを決めていて、**操作の結果の知らせは決めていない** |
| 起こる経路 | **実際に起こる**（Web Forms）。詳細で削除 → `OrdTfListState.PutMessage` → `?back=1` の初期表示が取り出して `AddMessage` で `#messageArea` に出す（`InnerHtml` は ViewState で持ち越される）→ 条件クリアのハンドラが `ClearMessages` を呼ぶかで、残る・消えるが決まる。今の `btnMain1`・並べ替え・ページ移動は先頭で `ClearMessages` を呼ぶ。MVC（ケース 1・2）は要求ごとにモデルを作り直すので、クリアの応答には出ない |
| 選択肢 | 1. 消す ／ 2. 残す（次に検索を実行するまで出し続ける） ／ 3. 定めない |
| 推奨と理由 | 1（上げたときの推奨）。クリアの結果は条件なしの検索の結果で、出すのは結果の知らせ（0 件の知らせ）だけ。ほかの操作が今も消すので、クリアだけ残すと不揃いになる |
| 決定（`DEC-CMN-17`） | **1. 消す**。一覧での次の操作（検索・条件クリア・ページ移動・ページ番号の入力・並べ替え）の応答では、共通メッセージ領域に、戻ったときの知らせを出さない（出すのは、その操作の結果に当たる知らせ〔検証の違反・0 件の知らせ〕だけ）。**推奨と同じ** |
| 影響するケース | **CL-8**（足した。条件クリアについて。ほかの操作は、この回の範囲が条件クリアなので、新しい期待にしない） |

**この回で人に上げた仕様の決定は D-1 の 1 件**（決まった）。次の 2 点は、仕様から決まると読んだので候補にしない（読み違いならこの章に足す）：

- 条件クリアの後に 0 件の知らせが残るか：`EV-ORD-101` 手順 7（0 件のときだけ出す）と `DEC-CMN-12` の理由から、残らない（CL-4 の `"0件"`）。
- 前の検索のエラーが残るか：`DEC-CMN-16` が決めた（消す。CL-4 の `"関連チェック"`・`"項目の違反"`）。

## 5. 段 2（Red）の見込みと確かめ方

**E2E 8 メソッド・10 ケースすべて Red。** 今の作りには `#btnClear` が無い。どのケースも `#btnClear` を押す前の `ClickAsync` 補助の `Expect(Loc("#btnClear")).ToBeEnabledAsync()`（CL-1 は `ToHaveCountAsync(1)`）で、**アサーションで落ちる**（`TimeoutException` でなく `Expect` の失敗。操作は必ず `Expect` で待ってから行う）。CL-2〜CL-5・CL-8 は、基準 b を読み、条件を入れて検索する（CL-8 は削除して一覧へ戻る）ところまでは今の作りで通り、`#btnClear` の `Expect` で落ちる。B 層のテストは流さない（変えない）。

**段 2 は Red だけを確かめる**（`#btnClear` が無いために、10 件が `Expect` で落ちること）。段 2 で実装を一時的に書かない。

**壊す確かめ（段 4。Green の後、実装の `UOC_btnClear_Click` から 1 か所ずつ欠いて流し、狙ったケースが落ちることを見て戻す）**：Red は 1 つの理由（ボタンが無い）で落ちるだけで、クリアの中身を確かめられないため、**どのケースが、どの欠けで落ちるか**を、実際の実装に対して見る（ケース 1 の B-2〜B-5 の壊す確かめと同じ考え）。次の欠けを 1 つずつ入れた版で流し、戻す（戻したら更新時刻を今にし、`git diff` が 0 行であることを確かめる）。落ちた例（`But was:` の実際の値）は、段 4 で表の下に書く。

| 一時的な欠け（案） | 落ちるはずのケース |
| --- | --- |
| `ClearMessages()` を呼ばない | CL-4（3 ケースとも。0 件の知らせ・関連チェック・項目の違反が残る）・CL-8（削除の完了の知らせが残る） |
| 入力欄を設定しない（ポストバックの値のまま） | CL-2・CL-4（`ExpectInitialInputsAsync`） |
| `Retain(...)` で条件を未指定に直さない（入力欄だけ戻す） | CL-2 (6)（総件数が b と違う） |
| `POrderDateTo` だけ直さない（ほかの P* は直す） | CL-2 (6)（総件数が b−10） |
| `PSortColumn`・`PSortDescending` を直さない | CL-3 (5)（並びが受注 ID の昇順） |
| `RetainPage`（Session の保存）を通さず、ViewState だけ直す | CL-5（戻った一覧が K・昇順・2 ページ目） |
| ページ番号の入力欄を設定しない（`ShowList` の外で表示する） | CL-2 (5)（`#pageNo` が 2 のまま） |

**実測（段 4。2026-12-09 15:05〜15:20。実装 `UOC_btnClear_Click` に欠けを 1 つずつ入れ、MSBuild で組み直し、`Name~クリア_`〔CL-1〜CL-5・CL-8 の 8 件〕を流した。流した後に元の版を戻し、更新時刻を今にして、バックアップと一致〔`fc /b` で差なし〕・件数が始めの値どおりであることを確かめた）**：7 つとも、狙ったケースが落ちた。

| 欠け | 時刻 | 落ちたケース（失敗/8 件） | 落ち方（`But was:`） |
| --- | --- | --- | --- |
| 1：`ClearMessages()` を呼ばない | 15:05:52〜15:07:27 | CL-4 の 3 ケース・CL-8（4/8） | CL-4 `"項目の違反"`：`#OrderDateFromError` が空でない。`But was: '受注日は yyyy/MM/dd の形式で指定してください。'`。CL-4 の `"0件"`・`"関連チェック"` と CL-8 は、`#messageArea` に前の知らせの行が残って `ExpectNoRowsAsync` で落ちた |
| 2：入力欄を設定しない | 15:07:32〜15:09:09 | CL-2・CL-4 の 3 ケース・CL-8（5/8） | `#CustomerID` が空でない（CL-2 は `But was: 'ULTFW'`〔K〕、CL-8 は `'DZVWI'`）。CL-4 `"関連チェック"` は `#OrderDateFrom` が `'2198/03/11'`、`"項目の違反"` は `'abc'` のまま |
| 3：`Retain(...)` を呼ばない | 15:09:12〜15:10:31 | CL-2・CL-4（`"0件"`）・CL-5・CL-8（4/8） | CL-2：`#totalCount` が `全 875 件` でなく `But was: '全 35 件'`（入れた条件のまま）。CL-4 `"0件"`：`全 831 件` ／ `But was: '全 0 件'`。CL-5：`全 875 件` ／ `But was: '全 45 件'`（K のまま）。CL-8 も条件なしの一覧にならず落ちた |
| 4：`POrderDateTo` だけ直さない | 15:10:36〜15:12:00 | CL-2 だけ（1/8） | `#totalCount` が `全 875 件` でなく `But was: '全 865 件'`（終了が残って 36〜45 番目の 10 件が外れる） |
| 5：`PSortColumn`・`PSortDescending` を直さない | 15:13:19〜15:14:58 | CL-3・CL-5（2/8） | 1 行目の受注 ID が基準と違う。CL-3：`Expected: '76163'` ／ `But was: '10248'`（受注 ID の昇順の先頭）、CL-5：`'76229'` ／ `'10248'` |
| 6：`RetainPage`（Session の保存）を通さず ViewState だけ直す | 15:15:05〜15:17:42 | CL-5 だけ（1/8） | 詳細から戻った一覧の `#pageInfo` が `1 / 44 ページ` でなく `But was: '2 / 3 ページ'`（`ExpectBaselineAsync` の前の待ち。Session に残った K・昇順・2 ページ目が復元された） |
| 7：`#pageNo` に入れた値を `ExecuteSearch` の後に書き戻す | 15:18:14〜15:19:47 | CL-2・CL-3・CL-5（3/8） | `#pageNo` が `'1'` でなく `But was: '2'`（CL-2 は入れただけの値、CL-3・CL-5 は直前のページ番号が残る） |

- 欠け 3 では、狙った CL-2 のほかに CL-4（`"0件"`）・CL-5・CL-8 も落ちた。保持する条件を直さないと、クリア後の一覧が条件つきのまま残る（想定内の副次的な落ち）。
- 欠け 7 の CL-3・CL-5 は、`#pageNo` に直前のページ番号が入っているときの書き戻しでも落ちた（想定内。CL-2 が狙い）。
- 件数（`scripts/db-counts.ps1`）：各欠けの後とも Orders=830・OrderDetails=2155・Customers=91・Products=77・UnitsInStock=3119・Unshipped=21（MaxOrderID=11077）。

## 6. データ・流し方

- 件数：流す前後に `scripts/db-counts.ps1`。**在庫の合計と未出荷が始めと同じか**。受注 ID の最大は進むので比べない。
- 全件の流しは 1 回だけ起動する。起動の前に、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外の E2E（`C:\MultiPurposeAuthSite`）が動いていたら起動せず、司令役へ返す**（終わるまで待つのは司令役。30 分まで）。前の流しの IIS Express が終わってから次を起動する。
- 段 2 の確かめの流し：`OrdTfScreenTests` の `クリア_`・`送信_条件クリア` と、`OrdTfDetailScreenTests` の `クリア_` だけ。全件（5 クラス）は段 4。Web アプリは、E2E の前に MSBuild で組み直す（net48 の `.aspx` は `aspnet_compiler` でも事前検証する）。

## 7. 期待値の変更

**無い。** 足すだけ（既存のテストの `[Test]`・`[Basis]`・アサーションは変えない）。コミットは `Expectation-Change:` を要らない見込み（検出器の判定は司令役が確かめる）。

## 8. 作らなかったケース（確かめて、足さないと決めたもの）

- **hidden（`sortKey`・`openId`）に前の値が残る経路**：読むのは押す直前に画面の script が値を入れるハンドラだけで、前の値は使われない（1.2 の経路 H）。ケースにしない。
- **条件の入力欄の Enter が検索になる**（`defaultbutton="btnMain1"`）：仕様に決まりが無い。ケースにしない。
- **条件クリアが B 層に何を渡すか**：クリアは条件なしで今の検索を呼ぶだけ（対象の仕様）。検索の SQL・B 層のテストは変えない。
- **出荷更新の子画面を閉じた後の再読み込み（`UOC_ModalDialog_End` → `?back=1`）がクリアした状態になること**：一覧状態を Session から読む点は CL-5（詳細から戻る）と同じ経路（`OrdTfListState.Load`）。子画面を開く操作の複雑さに見合う新しい経路が無いので足さない。
- **ブラウザの戻る・再読み込みで条件クリアの POST が再送される**：Web Forms のポストバック全般の挙動で、この回の範囲外。
