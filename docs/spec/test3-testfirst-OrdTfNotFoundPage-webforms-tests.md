# テスト仕様：出荷ダイアログの ERR-NOTFOUND の戻りで、保持したページが無くなっている道（DEC-ORD-51・52・91・111）・ケース 3 OrdTfNotFoundPage（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@ea5860d（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-108`・`201`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-06`・`23`・`28`・`51`・`52`・`91`・`96`・`104`・`106`・`111`・`112`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「WebForms」（子画面表示は ShowModalScreen の別のウィンドウ）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）・`opentouryo-webforms-dialog`、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfNotFoundPage.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は「ケース 1 との違い」の列で、このケースの画面の作り・テストのクラスに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)（NP-1〜NP-9・壊す確かめの型。ケース 1 の実装は期待の根拠にしていない）と、39 回目のケース 3 の [OrdTfEditCatchup](./test3-testfirst-OrdTfEditCatchup-webforms-tests.md)（ページが無くなる道・「前へ」と「復帰」の分け方・子画面の操作）。決定のレポート：[test3-testfirst-OrdTfNotFoundPage-decisions.md](./test3-testfirst-OrdTfNotFoundPage-decisions.md)（司令役が書く）。

対象：(a) 出荷ダイアログの `ERR-NOTFOUND`（`DEC-ORD-52`）で一覧へ戻るとき、**保持したページが無くなっていたら最終ページの一覧へ戻り、エラーを出す**（一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`。表示するページは一覧の起点で `DEC-ORD-51`）。ケース 3 の `OrdTfShipScreenTests` に足す。
(b) はケース 2 だけ（この文書では作らない）。範囲外は対象の仕様のとおり（ケース 5、新しい画面、マスタ ページ・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-205`（手順 2）・`201`・`401`（手順 1）・`402`（手順 3・8・9）・`403`（手順 3・8・9）・`404`（手順 2）、`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4・F-5、決定記録（`DEC-ORD-06`・`28`・`51`・`52`・`91`・`104`・`111`・`112`、`DEC-CMN-08`・`17`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-111`（出荷ダイアログの戻りのページ）・`DEC-ORD-112`（検証の違反と消えた受注の先後は定めない）は、ケース 1 の段 1 で決まった（決めた者：代行。決定記録の「出どころ」のとおり）。ケース 1 の決定 3（依頼 111）：`DEC-ORD-112` は画面の先後だけで、B層の確定が検証の違反を先に返すことは含まない（B層のテスト `OrdTfShipSave_検証が先` の `deleted` は残す）。この文書で人に上げる仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`）。**テストの補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` など）は変えない**。足すのはテストのクラスの中の private なメソッドだけ（4.1）。新しいクラスは作らない。
- **P層・B層・SQL・`Shared\` は変えない**（対象の仕様のとおり。代行役が作りは合っている見込みと読んだ）。段 1 で `Aspx\OrdTf\OrdTfShip.aspx.cs`・`OrdTf.aspx.cs`・`OrdTfDetail.aspx.cs` を読み、4.2 の表のとおり、出荷の `ERR-NOTFOUND` が一覧の復元（`OrdTf.aspx?back=1`）を通ることを確かめた（**読んだだけで、流していない**）。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。最初から通ったケースは、**壊す確かめ**（`TESTING.md` 4）で、意図した行で落ちることを示す（8 章に「期待 → それを落とす壊し方」の対応を書いた）。
- 作りが合っていなかった（足したテストが落ちた）ときは、段 3・4 で直す。直す見込みの場所は `Aspx\OrdTf\OrdTfShip.aspx.cs`（`UOC_FormInit`・`UOC_dialogScreen_btnMain1_Click`・`UOC_YesNoDialog_Yes_Click`・`NotFound`・`Done`）・`OrdTf.aspx.cs`（`UOC_FormInit`・`UOC_ModalDialog_End`・`MovePage`・`ShowList`）・`OrdTfDetail.aspx.cs`（`UOC_FormInit`・`UOC_ModalDialog_End`）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。**出荷ダイアログは別のウィンドウ（ポップアップ）の子画面**で、テストは親（`page`）と子（`dlg`）を分けて持つ。子画面にも `#btnMain1`・`#btnMain2`・`#messageArea` がある（子画面のマスタ）ので、**戻った一覧の確かめは必ず `page`（親）の要素を読む**（4.1・8 章）。
- 表示のメッセージ・文言は、既存の定数を使う（`MsgNotFound`「対象のデータは存在しません。」・`MsgCancelConfirm`「出荷を取り消し、在庫を戻します。よろしいですか？」）。出荷の完了の知らせは「受注 ID nnn の出荷情報を更新しました。」・取消は「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。`DEC-ORD-91`）。
- **データを書き換えるテスト**（受注の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品・配送業者だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件を消す）。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（NP-8・NP-9 の P）で行う。後片付けは落ちても行う（`TearDown` の `CleanUp`）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけで、既存のケースの `Expect`・`Assert` は 1 行も変えず消さない。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

### 1.1 画面の id・class（新しいものは足さない）

親の一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（検索）・`#messageArea`、一覧の行の受注 ID の `<a>`・行の `button.btn-ship`。親の詳細：`#orderId`・`#btnShip`・`#btnBack`・`#messageArea`。**子画面（出荷ダイアログ。`dlg`）**：`#shipOrderId`・`#shipShippedDate`・`#shipShipVia`・`#shipFreight`・`#btnMain1`（確定）・`#btnMain2`（取消）・`#btnShipClose`・YES/NO 擬似ダイアログ（`#AjaxYesNoPseudoDialog` の中の `#btnYes`）。**新しい id・class・URL は足さない**。子画面の `#btnMain1`・`#messageArea` は親の同名の要素と別のウィンドウにあるので、**親の確かめは `page`、子の操作は `dlg`** と分ける（既存の `Loc`＝`page.Locator`、`dlg.Locator`）。

### 1.2 「ページが無くなる」の作り方（ケース 1 の 1.2 と同じ。補助のファイルは足さない）

- K（テストが作った顧客）の受注 41 件（`NewOrdersSequence(k, 41, Start2198)`。i = 1〜41、受注日 = `2198/01/01` + i 日）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**。
- 「最後のページへ」（`#btnPageLast`）で「3 / 3 ページ」・「全 41 件」・1 行 = i = 1 にした後（この時点で一覧状態〔Session〕のページは 3）、**テストが i = 1 の受注を `DeleteOrder` で消す**（総件数 40・2 ページ）。その後に各道（4 章）で一覧へ戻る。**保持しているページは 3、取り直した総ページ数は 2**。
- 戻った一覧の「最終ページ」の確かめ（共通。4.1 の `ExpectLastPageReturnAsync`）：一覧が見える（`Long` の待ち）・`#orderId` が 0 件／`#messageArea`（道ごとに 4.3 の表）／`#CustomerID` = K／**`#pageInfo` =「2 / 2 ページ」**・`#totalCount` =「全 40 件」・一覧 20 行（i = 21 から i = 2）・**`#pageNo` = `2`**（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる。`DEC-CMN-08`：入力欄に今のページ番号を出す）。
- **保持するページ番号が 2 か所ある**（`OrdTf.aspx.cs` の ViewState `PPageNo`＝「前へ」が使う／Session の一覧状態 `OrdTfListState`＝復帰が使う）。「最終ページ」＝保持しているページ番号も最終ページ（一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`）を両方で確かめるため、各道を **TestCase「前へ」・「復帰」**に分ける（ケース 1・39 回目と同じ）。
  - **「前へ」**：戻った一覧の確かめの後、`#btnPagePrev`（ポストバックの応答を待つ）→ `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行（i = 41 から i = 22）・`#messageArea` が空（ViewState が 3 のままだと「前へ」で 2 ページ目になる。`DEC-CMN-17`：知らせは次の操作で消える）。
  - **「復帰」（手順 R）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20〕。総件数 60・3 ページ）→ **一覧の先頭行の受注 ID を選ぶ**（画面は 2 ページ目のままで先頭行 = i = 21。リンクは詳細への遷移で、Session を書き換えない）→ `#orderId` = i = 21 の受注 ID → `#btnBack`（詳細の戻る）→ `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 60 件」・一覧 20 行（i = 41 から i = 22）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが最終ページ〔2〕に直っていること。「3」のままは「3 / 3 ページ」になる）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。**既存のケースの期待を弱める・外すものは無い**。既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`・`…_詳細から`・`確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND`・`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`・`閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（**ページが残る形**）は触らない。段 2（足した後）に、`OrdTfShipScreenTests` の既存のケースがすべて通り続けることを、`--filter` で分けて流して確かめる（9 章）。**既存のケースの期待を弱める・外す変更が要ると思ったら、止まって理由を書く**。

## 3. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-52（出荷ダイアログの表示・確定・取消で `ERR-NOTFOUND` のとき、ダイアログを閉じ、保持された一覧状態の一覧へ戻りエラーを出す） | 当たる | NP-1〜NP-6 |
| DEC-ORD-51（保持された一覧状態で再検索する。ページが無くなっていれば最終ページ〔DEC-ORD-23〕） | 当たる | NP-1・NP-3・NP-5（一覧の起点。`EV-ORD-108` の再検索） |
| DEC-ORD-111（出荷ダイアログの `ERR-NOTFOUND` で一覧へ戻るとき、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ。一覧から・詳細から） | 当たる | NP-1〜NP-6（表示するページは一覧の起点で `DEC-ORD-51` も） |
| DEC-ORD-104（詳細の読み込み・削除の `ERR-NOTFOUND` で一覧へ戻るとき、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ） | 当たる | NP-7〜NP-9（詳細の再読み込みの `ERR-NOTFOUND`。作りも `OrdTfDetail.aspx.cs` の `UOC_FormInit`）。NP-2・4・6 も、ケース 3 では子画面が閉じた後に詳細の再読み込みを通る（4.2） |
| DEC-ORD-91（確定・取消が成功した後、詳細の再読み込みで受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行） | 当たる | NP-8・NP-9 |
| EV-ORD-205 手順 2・EV-ORD-404 手順 2（閉じた後に呼び出し元〔詳細〕を再読み込みする）・DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態） | 当たる | NP-7 |
| DEC-ORD-23・96・106（保持したページが無くなっていたら最終ページ。対象は `EV-ORD-203`・`206`・帳票・登録・編集の戻り） | 出荷ダイアログの道は対象に含まない（`DEC-ORD-111` が同じ決めにした） | — |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | NP-1〜NP-9（`#pageNo`） |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | NP-1〜NP-9（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-ORD-112（検証の違反と消えた受注が重なったときの先後は定めない。画面の先後だけで、B層の確定が検証の違反を先に返すことは含まない） | 当たる（期待にしない） | ケースを作らない（4.2 の 12） |
| DEC-CMN-20（詳細での次の操作の応答に、前の操作の完了の知らせを出さない） | 当たらない（この回は一覧への戻り） | 作成済み（`閉じる_詳細の完了の知らせは次の操作の後に残らない`） |

## 4. 画面の E2E（足す）

### 4.1 テストのクラスに足す private なメソッド（補助のファイルは変えない）

**共通にするか写すかの決め（実装の決定）**：ケース 1 と同じく、**`OrdTfShipScreenTests` の private なメソッドとして写す**。理由：共通のファイルに出すと、全クラスが使う補助（テストの基盤）を変えることになり、全クラスの流しが要る（`docs/plan/cmn-testfirst.md`）。ケース 3 は、39 回目に `OrdTfEditScreenTests` に写している（Detail の既存を変えずに）。共通にするかは、決定のレポートの「次の回へ引き継ぐこと」に書く。写しは、**このケースの表（4.3）と 1 件ずつ突き合わせて**書く（写し元の `ExpectLastPageReturnAsync` は `#messageArea` を決め打ち〔Detail〕か、あり・なし〔Edit〕で、NP-8・NP-9 の「エラーと完了の 2 行」を持てないので、行を引数で受ける形にする）。ケース 3 の作りに合わせた違いは、**「戻った一覧は親（`page`）の画面で、子画面（`dlg`）の同名の要素と取り違えない」**こと・**ポストバックの待ち方**（`ClickAsync`＝POST の応答を待つ）。

| 足すもの（`OrdTfShipScreenTests`） | 内容 |
| --- | --- |
| `Range(List<int> ids, int topI, int bottomI)` | i 番目（1 から）の受注 = `ids[i - 1]`。新しい順（i の降順）で topI から bottomI まで（`OrdTfDetailScreenTests` の同名の写し） |
| `ExpectListAsync(IList<int> ids)` | 親の一覧の行が ids のとおり（件数と、各行の 1 列目の受注 ID。`ListRows`・`ListCell`＝`page`） |
| `OpenLastPageAsync(string k, List<int> ids)` | 既存の `ListSearchAsync(k)` → `ClickAsync("#btnPageLast")`（ポストバックの応答を待つ）→「3 / 3 ページ」・「全 41 件」・1 行 = i = 1（`ExpectListAsync`）まで。**削除の前に、戻りの確かめと同じ要素（`#pageInfo`・`#totalCount`・一覧の行）を既存の画面で読むので、読む先の確かめを兼ねる**（8 章） |
| `OpenDetailFromLastPageAsync(List<int> ids)` | 最後のページの先頭行（i = 1）のリンクを既存の `ClickOrderIdLinkAsync(ids[0])` で押して詳細を開き、`#btnShip` が活性になるまで待つ（NP-2・4・6・7・8・9 が使う） |
| `ExpectLastPageReturnAsync(string k, List<int> ids, string check, params MsgRow[] rows)` | 1.2 の共通の確かめ（**すべて親の `page`**）。先頭で `#orderList` が見える（`Long`）・`#orderId` が 0 件。`#messageArea` は `rows` が無ければ空（`ExpectNoRowsAsync`）、あればその行（`ExpectRowsAsync`）。`#CustomerID` = K・`#pageInfo`・`#totalCount`・`ExpectListAsync(Range(ids, 21, 2))`・`#pageNo` = `2`。「前へ」は `ClickAsync("#btnPagePrev")` の後の確かめ、「復帰」は受注を 20 件足し、`ClickOrderIdLinkAsync(ids[20])`（詳細が出る）→ `#btnBack` を押し、`#orderList` が見える〔`Long`〕のを待ち（詳細に `#orderList` は無いので、新しい画面を待つ）、`#pageInfo` =「2 / 3 ページ」（**段 2 で、`#pageInfo` に 60 秒の待ちを付けていたのを、この形に替えた**：落ちる 1 ケースが 65 秒かかり、1 回の流しが 5 分を超えたため） |
| `RouteDeleteAfterFirstPostAsync(IPage dlg, int orderId, int postNo)` | NP-8・NP-9 の route の仕掛け：**子画面（`dlg`）**の `RouteAsync("**/*", …)` で、`postNo` 番目の POST だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す（確定は子画面の 1 回目の POST、取消は確認の後の 2 回目の POST。既存の `確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない` と同じ仕掛け。`hook`・`routed`・`HookGuard` を使い、route の中の例外は `hook` に控える） |

`NewEs`・`NewEsOrder`・`OpenByAsync`・`OpenRowDialogAsync`・`PostAsync`・`AskCancelAsync`・`AnswerAsync`・`CloseDialogAsync`・`ExpectDialogClosedAsync`・`ExpectNoDialogAsync`・`ExpectParentReloadedAsync` などの既存の private は変えず、そのまま使う。

**NP-1 の印の付与（`window.__shipBefore`）と待ち（`WaitForFunctionAsync`。30 秒）は、NP-1 のメソッドの中に書いた（補助にしていない。4.3 の表のとおり）。**段 2 で足した補助は、この表の 6 つで、増減は無い**（「復帰」の待ちの形だけ、段 2 で直した。11.4 の 2）。

### 4.2 出荷ダイアログに関わる `ERR-NOTFOUND` の戻りの洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：ケース 1 と同じ `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。**Web Forms は、出荷ダイアログが別のウィンドウの子画面（`OrdTfShip.aspx`）で、`ERR-NOTFOUND` は子画面が `NotFound()`（`OrdTfShip.aspx.cs:299-303`）でエラーを Session（`OrdTfListState.ErrorKey`）に持たせて自分を閉じる。閉じたことを親が `UOC_ModalDialog_End` で受け、親が再読み込みする**（ケース 1 の JSON の `redirect` と違う）。親が一覧なら `OrdTf.aspx.cs:328-331` が `?back=1` へ `FxRedirect` し、親が詳細なら `OrdTfDetail.aspx.cs:167-171` が詳細（`OrdTfDetail.aspx?id=`）へ `FxRedirect` し、**受注が無ければ詳細の `UOC_FormInit`（`:100-115`）が `ERR-NOTFOUND` で `BackUrl`（`?back=1`）へ戻す**。つまり**詳細の起点は、子画面が閉じた後、詳細の再読み込みの `ERR-NOTFOUND`（NP-7 と同じ場所）を通る**（ケース 1 で `Ship`・`ShipSave`・`ShipCancel` が直接 `Back` へ戻したのと違う）。

| # | 道 | 入口（作りのファイル:行） | 戻りの処理 | 判断 |
| --- | --- | --- | --- | --- |
| 1 | 表示（`EV-ORD-401`）・**一覧から**（`from=list`） | 子画面 `OrdTfShip.aspx.cs` の `UOC_FormInit`（`:105` が `NotFound`） | 子画面が閉じる → 親の一覧 `UOC_ModalDialog_End`（`OrdTf.aspx.cs:328-331`）→ `OrdTf.aspx?back=1`（`UOC_FormInit` `:105-150`） | **確かめる（NP-1）** |
| 2 | 表示・**詳細から**（`from=detail`） | 同じ `UOC_FormInit`（`:105`）。親が詳細 | 子画面が閉じる → 親の詳細 `UOC_ModalDialog_End`（`OrdTfDetail.aspx.cs:167-171`）→ 詳細の再読み込みが `ERR-NOTFOUND`（`:100-115`）→ `?back=1` | **確かめる（NP-2）**。子画面の入口は 1 と同じだが、親の `UOC_ModalDialog_End` が別（一覧／詳細）で、戻り先の組み立てが別。`DEC-ORD-52` が起点で書き分けている。代表にしない |
| 3 | 確定（`EV-ORD-402` 手順 3）・一覧から | 子画面 `UOC_dialogScreen_btnMain1_Click`（`:153` が `NotFound`） | 同 1 | **確かめる（NP-3）** |
| 4 | 確定・詳細から | 同じ `:153` | 同 2 | **確かめる（NP-4）**。2 と同じ理由 |
| 5 | 取消（`EV-ORD-403` 手順 3）・一覧から | 子画面 `UOC_YesNoDialog_Yes_Click`（`:239` が `NotFound`。確認の「はい」の別のポストバック） | 同 1 | **確かめる（NP-5）** |
| 6 | 取消・詳細から | 同じ `:239` | 同 2 | **確かめる（NP-6）** |
| 7 | 閉じた後の詳細の再読み込み（`EV-ORD-205` 手順 2・`404` 手順 2。`from=detail`）で受注が消えていた | 子画面 `UOC_btnShipClose_Click`（`:213` の `CloseModalScreen`。何も持たせない）→ 親の詳細 `UOC_ModalDialog_End`（`:167-171`）→ 詳細の `UOC_FormInit`（`:100-115`） | `?back=1` | **確かめる（NP-7）**。子画面が持たせるエラーが無く、詳細が `PutMessages` で `ERR-NOTFOUND` を持たせる（1〜6 は子画面の `NotFound()` が先に持たせ、詳細〔2・4・6〕がそれを置き換える） |
| 8 | 確定が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | 子画面 `btnMain1_Click` の成功 → `Done`（`:293` が `OrdTfDetailNotice.Put(false, message)`）→ 親の詳細 `UOC_ModalDialog_End` → 詳細の `UOC_FormInit`（`:100-115`。`:110` が完了を `InfoKey` に移す） | `?back=1`（エラー＋完了の 2 行） | **確かめる（NP-8）**。完了の情報を一覧へ運ぶ行（`:106-111`）が 7 にない |
| 9 | 取消が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | 子画面 `UOC_YesNoDialog_Yes_Click` の成功 → `Done` → 詳細 | 同 8 | **確かめる（NP-9）**。8 と同じ形で、積む側（取消の「はい」）が別 |
| 10 | 確定・取消が成功した後の**一覧**の再読み込みで、保持したページが無くなる（受注は `ERR-NOTFOUND` にならない。一覧が再検索するだけ） | 子画面 `Done`（`:294` が `InfoKey`）→ 親の一覧 `UOC_ModalDialog_End` | `OrdTf.aspx?back=1` | **作らない（範囲外。7 章 O-1）**。`ERR-NOTFOUND` の戻りでない。`DEC-ORD-51` の別の道 |
| 11 | 閉じた後の**一覧**の再読み込みでページが無くなる（`ERR-NOTFOUND` にならない） | 子画面 `UOC_btnShipClose_Click` → 親の一覧 `UOC_ModalDialog_End` | `?back=1` | **作らない（範囲外。7 章 O-1）** |
| 12 | 確定・取消が `ERR-CONFLICT`・`ERR-BIZ`・検証違反で子画面に留まる再表示（`CallInit`）で、受注が消えていた | 子画面 `:161`（確定）・`:246`（取消）の `latest.ErrorFlag` → `NotFound` | 1〜6 と同じ `NotFound()` | **作らない**。(i) `ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の 2 回の間に受注を消す必要があり、E2E から確定的に起こせない。(ii) 検証違反の後は、起こせるが先後は `DEC-ORD-112`（定めない）で期待にしない。7 章 O-2 |
| 13 | 配送管理の出荷追跡画面から開いたダイアログ（`EV-ORD-401` の 3 つ目の入口） | この画面（OrdTf）に無い | — | 範囲外（OrdTf の画面でない） |

**1〜9 の 9 つを 1 本ずつケースにし、どれも代表で済ませない**。子画面の `NotFound()` は共通の関数だが、**呼び出しの場所が別**（`:105`・`:153`・`:239`）で、親の一覧・詳細の `UOC_ModalDialog_End`・詳細の再読み込みの入口も別なので、1 か所だけ戻り先を変える変更（8 章の W-16〜W-25）に気付くには、場所ごとのケースが要る。**1 と 2、3 と 4、5 と 6 は、子画面の同じ場所を通るが親（一覧・詳細）が別**で、親の戻り方が別の処理（`OrdTf.aspx.cs:328-331`／`OrdTfDetail.aspx.cs:167-171`）なので、代表にしない。ケース 3 の詳細の起点（2・4・6）は、**子画面が持たせた `ERR-NOTFOUND` を、詳細の再読み込みが `PutMessages` で置き換える**（`OrdTfDetail.aspx.cs:113`。同じ文言の 1 行）ので、子画面の `NotFound()` の呼び出し 1 か所で「エラーを持たせない」壊し方（8 章 W-22a・W-23a・W-24a）は、詳細の起点では 1 行のエラーが詳細から出て落ちない（落ちるのは一覧の起点だけ）。詳細の起点で子画面の入口を区別するのは「子画面が閉じること」（W-22b・W-23b・W-24b）。重くなる分（受注の作成 41〜61 件）は、受注の作成だけで DB の読み書きは軽いので、許す（39 回目と同じ重さ）。**「前へ」と「復帰」の分け方（ViewState と Session の 2 か所）は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（9 メソッド × 2 = 18 ケース）。

### 4.3 ケース（足す）

共通の前提：`[SetUp]` でログイン（既存）、テストが作ったデータ（2198 年）を使う。K は `data.NewCustomer('K')`、`ids = data.NewOrdersSequence(k, 41, Start2198)`（`ids[0]` = i = 1）。**消す受注は i = 1（最後のページのただ 1 件）**。ページが減るのは、受注を 1 件消したときだけ（既存の受注を消さない）。子画面は `OpenByAsync`・`OpenRowDialogAsync`（`#shipOrderId` が見えるまで待つ。親の古い画面に `window.__shipBefore` の印を付ける）で開く。**表示の `ERR-NOTFOUND`（NP-1・NP-2）は子画面が開いてすぐ閉じるので、既存の `表示_消された受注は…` と同じく、子画面の開閉は待たず、親の新しい画面を待つ**（NP-1：押す前に古い一覧へ `window.__shipBefore` の印を付け、押した後に印が消える〔`WaitForFunctionAsync("() => !window.__shipBefore")`。30 秒〕のを待つ。NP-2：`#orderList` が見える〔`Long`〕のを待つ）。確定・取消・閉じる・NP-8・NP-9 は、子画面が閉じるのを待ち（`ExpectDialogClosedAsync`）、親が再読み込みされた新しい画面を待つ（`ExpectParentReloadedAsync`）。

| # | ケース（TestCase：前へ／復帰） | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| NP-1 | 表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → **i = 1 を `DeleteOrder`**（行はまだ画面に残る）→ i = 1 の行の `button.btn-ship` が活性なのを待って押す（子画面の取得が `ERR-NOTFOUND`。**子画面の開閉は待たない**）→ 印が消える（親が再読み込みされた新しい画面）のを待つ（`page.WaitForFunctionAsync("() => !window.__shipBefore")`。待ちは 30 秒。**押す前、`#btnPageLast` の後に、`page.EvaluateAsync("() => { window.__shipBefore = true; }")` で古い一覧に印を付ける**。既存の `ExpectParentReloadedAsync` と同じ印・同じ待ちで、子画面の開閉を含むので待ちを 30 秒にする。`#messageArea` の中身には依らない）→ 戻った一覧で「前へ」／「復帰」 | 戻った一覧：1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**。`#CustomerID` = K（保持された一覧状態で戻る）。**子画面が残っていない**（`ExpectNoDialogAsync`） | ケース 1 は `fetch` の JSON の戻りで同じ画面を置き換える。**ケース 3 は子画面が閉じ、親が `?back=1` へ `FxRedirect`**（古い画面に `#orderList` も `#CustomerID` = K もあるので、印が消えるのを待って新しい画面に入る）。既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目が残る）の形で、違いは受注の数（41 件）と、消すのが最後のページの 1 件（ページが減る）であること |
| NP-2 | 表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync`（詳細。`#orderId` = i = 1・`#btnShip` が活性）→ **i = 1 を `DeleteOrder`** → `#btnShip`（子画面の取得が `ERR-NOTFOUND`。**開閉は待たない**）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ）。**詳細ではなく一覧が出る**（`#orderList` が見え `#orderId` が 0 件）。子画面が残っていない | 既存の `表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から`（25 件）の形。NP-1 から写し、違いは起点が詳細（先頭行のリンクで詳細へ。**戻りは子画面が閉じた後の詳細の再読み込みの `ERR-NOTFOUND` を通る**。4.2）であること（1 件ずつ突き合わせた） |
| NP-3 | 確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S（`data.NewShipper()`） | `OpenLastPageAsync` → `dlg = OpenRowDialogAsync(ids[0])` → `FillShipAsync(dlg, "2198-05-01", S, null)`（出荷日は受注日 2198/01/02 以降。検証を通す）→ **i = 1 を `DeleteOrder`** → `PostAsync(dlg, "#btnMain1")`（確定が `ERR-NOTFOUND`）→ `ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**完了の情報は出ない**〔確定は成立していない〕）。子画面が閉じている | 既存の `確定_消されていたら一覧へERR_NOTFOUND`（`NewEs`・1 ページ）の形。違いは K の 41 件と最後のページの 1 件を消すこと。検証を通す入力（出荷日・配送業者）は既存の呼び方 |
| NP-4 | 確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `dlg = OpenByAsync(Loc("#btnShip"))` → `FillShipAsync(dlg, "2198-05-01", S, null)` → **i = 1 を `DeleteOrder`** → `PostAsync(dlg, "#btnMain1")` → `ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ。**詳細ではなく一覧が出る** | NP-3 から写した。違いは起点が詳細（NP-2 と同じ違い）。1 件ずつ突き合わせた |
| NP-5 | 取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件。**i = 1 を出荷済にする**（`TestData.SetShippedDate(ids[0], Shipped0405)`。取消が活性になる） | `OpenLastPageAsync` → `dlg = OpenRowDialogAsync(ids[0])` → `#btnMain2` が活性 → **i = 1 を `DeleteOrder`** → `AskCancelAsync(dlg)`（確認を出す送信は DB を読まないので、確認が出る）→ `AnswerAsync(dlg, true)`（「はい」の別のポストバックが `ERR-NOTFOUND`）→ `ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**取消の完了の情報は出ない**） | 既存の `取消_消されていたら一覧へERR_NOTFOUND`（`NewEs`・出荷済・1 ページ）の形。**ケース 1 の確認は `window.confirm` だが、ケース 3 は YES/NO 擬似ダイアログ**（`AskCancelAsync`・`AnswerAsync` が既存の操作） |
| NP-6 | 取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | NP-5 と同じ（i = 1 が出荷済） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `dlg = OpenByAsync(Loc("#btnShip"))`（`#btnMain2` が活性）→ **i = 1 を `DeleteOrder`** → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-5 と同じ。**詳細ではなく一覧が出る** | NP-5 から写した。違いは起点が詳細。1 件ずつ突き合わせた |
| NP-7 | 閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-205, EV-ORD-404, EV-ORD-201, ERR-NOTFOUND, F-4, F-5, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `dlg = OpenByAsync(Loc("#btnShip"))` → **i = 1 を `DeleteOrder`** → `CloseDialogAsync(dlg)`（詳細の再読み込みが `ERR-NOTFOUND`）→ `ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**閉じるは更新しないので、ほかの知らせは出ない**） | 既存の `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（`NewEs`・1 ページ）の形。違いは K の 41 件で最後のページの 1 件を消すこと |
| NP-8 | 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-402, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | K の受注 41 件、配送業者 S、商品 P（`data.NewProduct(mark: 'A', unitsInStock: 10)`）。**i = 1 に明細 1 行**（`data.NewDetail(ids[0], P, 10.00m, 1, 0f)`。在庫の引落が通る） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `dlg = OpenByAsync(Loc("#btnShip"))` → `FillShipAsync(dlg, "2198-05-01", S, null)` → `RouteDeleteAfterFirstPostAsync(dlg, ids[0], 1)`（確定の POST の 1 回目をコミットさせてから i = 1 を消し、成功の応答を返す）→ `PostAsync(dlg, "#btnMain1")`（確定は成功し、その後の詳細の再読み込みが `ERR-NOTFOUND`）→ `ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | 1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (情報, 「受注 ID {ids[0]} の出荷情報を更新しました。」))` の 2 行**（エラーが先・完了が後。既存の `確定_取消_再読み込みの前に受注が消されても…` と同じ並び）。完了の情報が出ること自体が、確定がコミットされた前提の確かめ | 既存の `確定_取消_再読み込みの前に受注が消されても…`（`NewEs`・1 ページ・消した後に別の受注の詳細へ）の仕掛けを写した。違いは K の 41 件の最後のページの 1 件を消すこと・消した後は「前へ」「復帰」で見ること。**route は子画面（`dlg`）に掛ける**（既存と同じ）。在庫の Assert は足さない（完了の情報の行が前提を守る） |
| NP-9 | 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-403, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | NP-8 と同じ（商品 P・i = 1 の明細）。**i = 1 を出荷済にする**（`SetShippedDate`） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `dlg = OpenByAsync(Loc("#btnShip"))` → `RouteDeleteAfterFirstPostAsync(dlg, ids[0], 2)`（取消は、確認を出す送信の POST が 1 回目、「はい」の POST が 2 回目）→ `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()` → 戻った一覧で「前へ」／「復帰」 | NP-8 と同じ（2 行）。完了の情報は「受注 ID {ids[0]} の出荷を取り消しました。」 | NP-8 から写した。違いは取消（確認の擬似ダイアログ・出荷済から始める・route が 2 番目の POST・完了の文言）。1 件ずつ突き合わせた |

- **「前へ」「復帰」の確かめは、共通のメソッド 1 つ**（4.1）。NP-1〜NP-9 の期待の違いは、`#messageArea` の行（NP-1〜NP-7 は `MsgNotFound` の 1 行、NP-8・NP-9 は 2 行）だけ。
- どの道も `ids[0]` を消すが、**戻る前の保持したページは 3**（`OpenLastPageAsync` の `#btnPageLast` が `RetainPage` で Session に 3 を保持する）。

### 4.4 数

- **追加：E2E 9 メソッド・18 テストケース**（NP-1〜NP-9 が各 2 ケース）。強める既存のメソッドは無い。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 根拠はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`・画面遷移 `F-*`・規約）。**仕様に無い期待は無い**。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 4.2 の 10・11（確定・取消・閉じるの**一覧**の再読み込みでページが無くなる道） | `ERR-NOTFOUND` の戻りでない（この回の範囲外）。7 章 O-1 に書いた |
| 4.2 の 12（再表示で受注が消えていた） | 確定的に起こせない／先後は `DEC-ORD-112`（定めない）。7 章 O-2 |
| 出荷ダイアログの `ERR-NOTFOUND` のうち、ページが残る形 | 作成済み（上の 6 つの既存のケース。2 章） |
| 配送管理の出荷追跡画面からの入口 | この画面（OrdTf）に無い（4.2 の 13） |

## 6. 仕様の決定（人に上げる）

**0 件。** ケース 1 の段 1 で決まった `DEC-ORD-111`（出荷ダイアログの戻りのページ）・`DEC-ORD-112`（検証の違反と消えた受注の先後は定めない）が、ケース 3 にもそのまま当たる（決めた者：代行。決定記録の「出どころ」のとおり）。作るケースは、すべて根拠の ID（`EV-*`・`DEC-*`・規約）を付けられる。ケース 3 の作りで新しく仕様で決まらない期待は見つからなかった。

## 7. 申告（表に無い条件・期待・範囲外の気付き）

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **範囲外で見つけたこと（作らない。決定のレポートで司令役が判断する）**
  - **O-1（`DEC-ORD-51` の、出荷ダイアログの確定・取消・閉じるが成功したときの一覧の再読み込みで、保持したページが無くなる道）**：確定・取消の成功（元画面が一覧）と閉じる（元画面が一覧）は、親の一覧が `?back=1` へ戻して、保持された一覧状態で再検索し、**ページが無くなっていれば最終ページ**（`DEC-ORD-51`）。`OrdTfShipScreenTests` には、**ページが残る**形の `確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする`（25 件・2 ページ目のまま）はあるが、**ページが無くなる**形は `3 / 3`・「最終ページ」を探しても見つからない（`grep` で確かめた）。作りは同じ一覧の復元（`OrdTf.aspx.cs` の `UOC_FormInit` `?back=1`）を通る見込みで、NP-1・3・5 と同じ形で守られるが、E2E が無い。この回（`ERR-NOTFOUND` の戻り）の範囲外なので作らない。
  - **O-2（確定・取消のダイアログに留まる再表示で受注が消えていた道）**：`ERR-CONFLICT`・`ERR-BIZ`（取消の「出荷されていません」）・検証の違反の後の `CallInit` が `ERR-NOTFOUND` になると `NotFound()` へ行く（`OrdTfShip.aspx.cs:161`・`246`）。`ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の間に受注を消す必要があり、E2E から確定的に起こせない（`DeleteRace` のような DB のロックの順番づけが要る）。検証の違反の後は起こせるが、`DEC-ORD-112`（定めない）で期待にしない。E2E では守られていない（既存にも無い）。
  - **O-3（詳細の `ERR-NOTFOUND` が運ぶ行）**：`OrdTfDetail.aspx.cs` の `UOC_FormInit`（`:100-115`）は、運ばれた完了（情報）を `InfoKey` に移し、`ERR-CONFLICT` だけをエラーに足す（`DEC-ORD-94 (ii)`・`95`）。NP-8・NP-9 は完了の情報（`DEC-ORD-91`）だけを確かめる。ほかの運ぶ行は 39 回目以前のケースが守る。この回の不足ではない。
  - **O-4（`DEC-ORD-112`〔定めない〕と、既存のケースの確かめ）**：検証の違反の入力と消えた受注が重なる形を期待にしている既存のケースを探した。ケース 3 の E2E（`OrdTfShipScreenTests`）：`DeleteOrder` を使う 6 か所（`:760`・`:784`・`:1178`・`:1484`・`:1808`・`:1869`）は、どれも入力が有効（入力なし・出荷日 `2198-05-01`・既定の送料）で、検証の違反と重ならない。検証の違反の入力（`-1`・空の出荷日など）を使うケース（`:930`・`:996`・`:1015`・`:1687`）は、受注を消さない。**ケース 3 の E2E には無い**。B層のテスト `OrdTfShipSave_検証が先` の `deleted` は、ケース 1 の決定 3（依頼 111。代行）で残す（`DEC-ORD-112` の「定めない」は画面の先後だけ）。この回も B層を変えない。
  - **O-5（作りの気付き。不足ではない）**：詳細の起点（NP-2・4・6）では、子画面が持たせた `ERR-NOTFOUND`（`OrdTfShip.aspx.cs:299-303`）を、詳細の再読み込みが `PutMessages`（`OrdTfDetail.aspx.cs:113`）で同じ文言に置き換える。したがって詳細の起点の子画面の `NotFound()` の「エラーを持たせる」行は、詳細の起点の結果には現れない（一覧の起点だけが読む）。壊す確かめの設計（8 章）はこれに合わせた。
- **補助を写したことの影響**：`OrdTfShipScreenTests` に `Range`・`ExpectListAsync`・`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`・`RouteDeleteAfterFirstPostAsync` を足す。同じ名前の写しが Detail・Edit クラスにある（Ship は 3 つ目）。共通にするかは次の回に引き継ぐ（4.1）。

## 8. 段 2 の確かめ方（予定）

- **最初から通る見込み**：NP-1〜NP-9 の 18 ケースの全部（`OrdTfShip.aspx.cs`・`OrdTf.aspx.cs`・`OrdTfDetail.aspx.cs` を読んで、4.2 の表のとおり、すべて一覧の復元〔`?back=1`〕を通ると確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らないものがあれば、作りの誤りとして段 3・4 で直す。通ったケースは、**壊す確かめで、意図した行で落ちることを示す**（`TESTING.md` 4。壊す箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の結果を 11 章に書く。**壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方の値が意図した壊し方の値かを見る**）。
- **壊し方を組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりと、ケース 1 の学びを、ケース 3 の作りに合わせて使う：(1) **前提で先に落ちない**：一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`?back=1`）のときだけ**壊す（`OpenLastPageAsync` は `?back=1` を通らない。ケース 3 の 39 回目に、常に壊すと前提の `#totalCount` で先に落ちた）。(2) **「前へ」「復帰」の値は、その操作のときだけ壊す**：「前へ」は `UOC_btnPagePrev_Click` だけ（`OpenLastPageAsync` は `#btnPageLast` しか使わない）、「復帰」は **2 回目の `?back=1` だけ**を、TempData に当たる Session の `ErrorKey`・`InfoKey` がどちらも空であることで見分ける（1 回目の戻りは `NotFound()`／`Detail` が必ず持たせる）。(3) **エラーだけを積まずに同じ戻り先へ移す**（子画面の `NotFound()` を `CloseModalScreen()` だけにする。戻り先は変えず、`#messageArea` の行だけが落ちる）。(4) **戻った画面にだけ印を出して、要素の 0 件を落とす**（`?back=1` の一覧に空の `<span id="orderId">` を出す）。(5) **一覧の起点では「古い画面で通る」行が移動の前に通りうる**：子画面が閉じ、親の一覧が `?back=1` へ移る前の古い一覧（`#orderList`・`#CustomerID` = K が見える・`#orderId` が無い）は、1.2 の先頭の確かめ（`#orderList`・`#orderId` の 0 件）を満たすので、**これらの行は詳細の起点でだけ移動の完了を確かめる**（段 2 の実測：W-15 は一覧の起点でも落ちた。一覧の起点も、先に印の待ち・`ExpectParentReloadedAsync` を経てから 1.2 に入るため。11 章）。一覧の起点で移動を待つのは、親の再読み込みの印（`window.__shipBefore`。NP-3・5 は子画面を開いたときに `OpenByAsync` が付け、NP-1 は押す前にテストが付けて、消えるのを待つ。`#messageArea` の中身に依らない）と、古い画面と値が違う `#pageInfo`（「3 / 3」と「2 / 2」）。(6) 壊したのに通ったら、まず壊し方が効いたか（`.aspx.cs` は組み直したか・後の処理に上書きされていないか）を疑う。**`.aspx` は組み直しが要らないが、`.aspx.cs` は組み直しが要る**。

### 8.1 期待 → それを落とす壊し方

壊すのは `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfShip.aspx.cs`（C）・`OrdTf.aspx.cs`（L）・`OrdTfDetail.aspx.cs`（D）を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻す（戻したファイルは更新時刻を今にして組み直す。組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す）。**足した期待のどれもが、いずれかの壊し方で落ちる**ように対応を書いた（下の対応表）。行番号は壊す前のもの。**範囲＝全：18 ケース。代表：表示_一覧から（NP-1）と 確定_詳細の再読み込み（NP-8）の「前へ」「復帰」の 4 ケース（期待の行は共通のメソッド 1 つなので、道ごとに同じ値になる）。その道だけ：壊した場所を通る道の 2〜12 ケース**。多くのケースが落ちる壊し方は、落ちる 1 ケースが約 8 秒かかるので、**1 回 2 分ほどに収まるように分けて流す**（W-1・W-2・W-3・W-13・W-14 の全 18 は 9 ケースずつ〔`Name~表示_`＋`Name~確定_` と `Name~取消_`＋`Name~閉じる_` など。段 2 で名前を確かめて分け、各回の件数を `--list-tests --filter` で数える〕）。

| 壊す箇所 | 壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| W-1：一覧の復元のページ（L:128） | `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` を `pageNo = 1;` にする | 全 18。戻った一覧の `#pageInfo`：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| W-2：ViewState の保持ページ（L:150 の次） | `this.ExecuteSearch(pageNo);` の後に `if (st != null) this.PPageNo = st.PageNo;`（ViewState だけ元のページ 3。Session は `RetainPage` が直す） | 「前へ」9 ケースが「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」9 は通る |
| W-3：Session の保持ページ（L:150 の次） | `this.ExecuteSearch(pageNo);` の後に `if (st != null) OrdTfListState.Save(st);`（`RetainPage` が保存した新しい状態を、元のページ 3 の状態で上書きする） | 「復帰」9 ケースが足した受注の後の復帰の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」9 は通る |
| W-4：入力欄の顧客の復元（L:120） | `SelectIfExists(this.CustomerID, st.CustomerID);` を外す（`Retain` が検索条件を持つので、一覧の行は K のまま。入力欄だけ既定に戻る） | 代表 4 ケースが `#CustomerID`：`expected value '<K>'／But was: ''` |
| W-5：戻った一覧の総件数（L の `ShowList`。`?back=1` のときだけ） | `ShowList` の `this.totalCount.Text = "全 " + rv.TotalCount … + " 件";` の件数を、`this.Request.QueryString["back"] == "1"` のときだけ 1 つ増やす | 代表 4 ケースが `#totalCount`：`expected '全 40 件'／But was: '全 41 件'`（`#pageInfo` の行は通ってから） |
| W-6：戻った一覧の行（`?back=1` のときだけ） | `ShowList` の `DataBind` の後に、`?back=1` のときだけ `this.orderList.Rows[0].Visible = false;`（先頭の 1 行を描かない） | 代表 4 ケースが `ExpectListAsync` の行の数：`Expected: 20 … But was: 19`（`#pageInfo`・`#totalCount` は通ってから） |
| W-7：戻った一覧の入力欄のページ番号（`?back=1` のときだけ） | `ShowList` の `this.pageNo.Text = rv.PageNo…;` を、`?back=1` のときだけ `"1"` に固定する | 代表 4 ケースが `#pageNo`：`expected value '2'／But was: '1'`（手前の行は通ってから） |
| W-8：「前へ」の総件数（L:305 の `UOC_btnPagePrev_Click`） | `return this.MovePage(this.PPageNo - 1);` を、`string r = this.MovePage(this.PPageNo - 1); this.totalCount.Text = "全 41 件"; return r;` にする（`#btnPageLast` の `MovePage` は壊れないので前提で先に落ちない） | 「前へ」の代表 2 ケースが「前へ」の後の `#totalCount`：`expected '全 40 件'／But was: '全 41 件'`。「復帰」は通る |
| W-9：「前へ」の行（L:305） | 同じ場所で `this.orderList.Rows[0].Visible = false;` | 「前へ」の代表 2 ケースが「前へ」の後の `ExpectListAsync`：`Expected: 20 … But was: 19`。「復帰」は通る |
| W-10：「復帰」の総件数（L:150 の次。2 回目の `?back=1` だけ） | `UOC_FormInit` の `if (back)` の中で `bool again = string.IsNullOrEmpty(error) && string.IsNullOrEmpty(info);` を取り（1 回目の戻りはエラーが入っている）、`ExecuteSearch(pageNo)` の後に `if (again) this.totalCount.Text = "全 61 件";` | 「復帰」の代表 2 ケースが復帰の後の `#totalCount`：`expected '全 60 件'／But was: '全 61 件'`。「前へ」・1 回目の戻りは通る |
| W-11：「復帰」の行（同上） | `if (again) this.orderList.Rows[0].Visible = false;` | 「復帰」の代表 2 ケースが復帰の後の `ExpectListAsync`：`Expected: 20 … But was: 19` |
| W-12：「復帰」の `#pageNo`（同上） | `if (again) this.pageNo.Text = (this.PPageNo + 1).ToString();` | 「復帰」の代表 2 ケースが復帰の後の `#pageNo`：`expected value '2'／But was: '3'`（1 回目の戻りは通る） |
| W-13：「前へ」の知らせが残る（L:347 の `MovePage` の `ClearMessages`） | `MovePage(int, bool)` の先頭の `this.ClearMessages();` を外す（`messageArea.InnerHtml` は ViewState で持ち越されるので、戻りの知らせが残る。`#btnPageLast` を押す前の `#messageArea` は空なので、前提で先に落ちない） | 「前へ」9 ケースが「前へ」の後の `#messageArea`：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`（NP-8・NP-9 は実際 2 行）。「復帰」は通る |
| W-14：「復帰」の知らせが残る（L:141-148 の `back` の中） | 取り出した `error`・`info` を、`OrdTfListState.PutMessage` で**もう一度** Session に持たせ直す（取り出し側が消さない別の置き場＝同じキーを積み直す。1 回目の戻りは 1 回だけ出る） | 「復帰」9 ケースが復帰の後の `#messageArea`：`期待 0／実際 1`（NP-8・NP-9 は 2）。戻った一覧の確かめ（1 回目）は通る |
| W-15：戻った一覧に `#orderId`（L の `?back=1` のときだけ） | `ExecuteSearch(pageNo)` の後、`?back=1` のときだけ `this.messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"));` | **実測**（11 章）：**18 ケース全部**が 1.2 の先頭の `#orderId` の 0 件：`Locator expected to have count '0'／But was: '1'`。一覧の起点（NP-1・3・5）も落ちた（ケース 1 と違い、ケース 3 は一覧の起点でも、先に親の再読み込みの印が消える〔`ExpectParentReloadedAsync`・NP-1 の印の待ち〕のを待ってから 1.2 に入るので、`#orderId` の確かめは新しい画面で行われる） |
| W-16：一覧の `UOC_ModalDialog_End` の戻り先（L:330） | `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` を `?back=1` なしにする | 一覧の起点 NP-1・3・5（6 ケース）が `#messageArea`（行の数。期待 1／実際 0。一覧の復元を通らず、持たせた `ErrorKey` も出ない。**親は再読み込みされ印が消えるので、NP-1 の待ちは通り、`#messageArea` の行で落ちる**） |
| W-17：一覧の `UOC_ModalDialog_End` が再読み込みしない（L:330） | `FxRedirect(...)` を外す | **実測**（11 章）：一覧の起点 NP-1・3・5 の 6 ケースが、1.2 の先頭の `#orderList` が見える（`Long`。`Locator expected to be visible`。1 ケース約 65 秒）で落ちた。**子画面が閉じた後の親のポストバックの応答で文書が入れ替わり、`window.__shipBefore` は消える**（`ExpectParentReloadedAsync`・NP-1 の印の待ちは通る）が、移った先に `#orderList` が出ない |
| W-18：詳細の `ERR-NOTFOUND` の戻り先（D:114） | `this.FxRedirect(BackUrl);` を `?back=1` なしの一覧にする（`UOC_FormInit` の `ERR-NOTFOUND` の分岐だけ） | 詳細の起点 NP-2・4・6・7・8・9（12 ケース）が `#messageArea`（行の数。期待 1〔NP-8・9 は 2〕／実際 0） |
| W-19：詳細が運ぶ完了の情報（D:110） | `if (!n.Key) OrdTfListState.PutMessage(OrdTfListState.InfoKey, n.Value);` を外す | NP-8・NP-9（4 ケース）が `#messageArea`：`期待 2：Error:…, Info:…／実際 1：[(text-danger) 対象のデータは存在しません。]`。NP-7 は通る |
| W-20：詳細の `UOC_ModalDialog_End` が詳細を読み直さない（D:167-171） | 詳細の再読み込み（`OrdTfDetail.aspx?id=`）でなく `BackUrl` へ `FxRedirect` する | NP-7（期待 1／実際 0）・NP-8・NP-9（期待 2／実際 0。完了は `OrdTfDetailNotice` に残り、一覧へ運ばれない）。NP-2・4・6 は子画面が持たせた `ErrorKey` が出るので通る |
| W-21：詳細の `UOC_ModalDialog_End` が再読み込みしない（D:167-171） | `FxRedirect(...)` を外す | **実測**（11 章。「前へ」の 6 ケースを流した）：詳細の起点 NP-2・4・6・7・8・9 が、1.2 の先頭の `#orderList` が見える（`Long`。`Locator expected to be visible`。1 ケース約 65 秒）で落ちた。W-17 と同じく、ポストバックの応答で文書が入れ替わり印は消える（`ExpectParentReloadedAsync` は通る）が、詳細が残る |
| W-22a：表示の入口がエラーを持たせない（C:105） | `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();`（持たせずに閉じる） | **NP-1（一覧の起点）の 2 ケース**が `#messageArea`（行の数。期待 1／実際 0。**親は再読み込みされ印が消えるので、NP-1 の待ちは通り、`#messageArea` の行で落ちる**）。NP-2 は詳細が `ERR-NOTFOUND` を持たせるので通る（7 章 O-5） |
| W-22b：表示の入口が閉じない（C:105） | `this.NotFound(rv.ErrorMessage);` を外す（`return` は残る） | **実測**（11 章。「前へ」の 2 ケース）：NP-1 は押した後の印が消える待ち（`WaitForFunctionAsync`。30 秒）の `System.TimeoutException : Timeout 30000ms exceeded.`、NP-2 は 1.2 の先頭の `#orderList` が見える（`Long`。60 秒）で落ちた |
| W-23a：確定の入口がエラーを持たせない（C:153） | `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();` | NP-3（一覧の起点）の 2 ケースが `#messageArea`（期待 1／実際 0）。NP-4 は通る |
| W-23b：確定の入口が閉じない（C:153） | `this.NotFound(rv.ErrorMessage);` を外す | **実測**（11 章。「前へ」の 2 ケース）：NP-3・NP-4 が `ExpectDialogClosedAsync(dlg)`：`子画面が閉じていない／Assert.That(dlg.IsClosed, Is.True) Expected: True But was: False` |
| W-24a：取消の入口がエラーを持たせない（C:239） | `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();` | NP-5（一覧の起点）の 2 ケースが `#messageArea`（期待 1／実際 0）。NP-6 は通る |
| W-24b：取消の入口が閉じない（C:239） | `this.NotFound(rv.ErrorMessage);` を外す | **実測**（11 章。「前へ」の 2 ケース）：NP-5・NP-6 が `ExpectDialogClosedAsync(dlg)`（W-23b と同じ値） |
| W-25：確定・取消の完了を詳細へ運ばない（C:293） | `if (this.PFrom == "detail") OrdTfDetailNotice.Put(false, message);` の `Put` を外す | NP-8・NP-9（4 ケース）が `#messageArea`：`期待 2／実際 1：[(text-danger) 対象のデータは存在しません。]`（W-19 とは落ちる側が別：運ぶ側／受ける側） |

- **期待 → 壊し方の対応（足した期待のどれもが落ちる）**

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| 子画面が閉じる（NP-3〜NP-9。`ExpectDialogClosedAsync`）・子画面が残っていない（NP-1・NP-2。`ExpectNoDialogAsync`） | W-22b・W-23b・W-24b（NP-1・2 は先に待ちが落ちる） |
| 親が再読み込みされる（NP-1 の印が消える待ち／NP-2 の `#orderList` の `Long`／`ExpectParentReloadedAsync`） | **W-22b**（NP-1 は印の待ちの時間切れ・NP-2 は `#orderList`）。W-17・W-21 は、実測では印は消え、`#orderList` が見えない（`Long`）で落ちた |
| `#orderList` が見える（詳細の起点の戻り） | W-21・W-22b（NP-2）。W-16〜W-20 は一覧は出るので通る |
| `#orderId` が 0 件（詳細が残らない） | W-15（実測：18 ケース全部で落ちた） |
| `#messageArea` が `MsgNotFound` の 1 行（NP-1〜NP-7） | 一覧の起点：W-22a・W-23a・W-24a（持たせない）・W-16。詳細の起点：W-18（戻り先）・W-20（NP-7）。NP-7 の閉じるは子画面が持たせない（詳細が持たせる）ので W-18・W-20 |
| `#messageArea` の 2 行目＝完了の情報（NP-8・NP-9） | W-19（受ける側）・W-25（運ぶ側） |
| `#CustomerID` = K | W-4 |
| `#pageInfo` =「2 / 2 ページ」 | W-1 |
| `#totalCount` =「全 40 件」 | W-5 |
| 一覧 20 行（i = 21〜2） | W-6 |
| `#pageNo` = `2` | W-7 |
| 「前へ」：`#pageInfo` =「1 / 2 ページ」 | W-2 |
| 「前へ」：総件数・一覧 20 行 | W-8・W-9 |
| 「前へ」：`#messageArea` が空 | W-13 |
| 「復帰」：`#pageInfo` =「2 / 3 ページ」 | W-3 |
| 「復帰」：総件数・一覧 20 行・`#pageNo` = `2` | W-10・W-11・W-12 |
| 「復帰」：`#messageArea` が空 | W-14 |
| NP-8・NP-9 の完了の情報の行（確定・取消が成功した前提） | W-19・W-25。**成功しなかった実装は、完了の情報が出ず、同じ行で落ちる** |

- **既存のケースへの影響**：壊す確かめのたびに、壊した箇所を通る既存のケースが落ちるのは当然。見るのは、**足したケースが意図した行で落ちること**。W-5〜W-7・W-10〜W-12 を代表の 4 ケースで流すのは、期待の行が共通のメソッド 1 つ（4.1）で、一覧の表示は 9 道とも同じ処理だから（W-1〜W-3・W-13・W-14 は 18 ケース全部を見る）。
- **補助を写したことの確かめ（「読む先が正しいこと」を Red の段で既存の画面を使って確かめる計画）**：補助のファイルは変えず、`OrdTfShipScreenTests` に足す private なメソッド（4.1）が読む要素は、次のとおり正しい先を読んでいることを、既存の画面で確かめる。
  - **削除の前**：`OpenLastPageAsync` が `#pageInfo`・`#totalCount`・一覧の行を、**既存の一覧**（K を検索して最後のページへ。ケース 3 の既存の画面そのもの）で「3 / 3 ページ」・「全 41 件」・i = 1 の 1 行と読む。ここで読めない・値が違うなら、補助が読む先を取り違えている（Red の最初の確かめ）。
  - **親と子の取り違え**：`ExpectLastPageReturnAsync` が読む `#orderList`・`#orderId`・`#messageArea`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo` は**親（`page`）のもの**（子画面〔`dlg`〕にも `#messageArea`・`#btnMain1`・`#btnMain2` がある）。W-4・W-5・W-6・W-7・W-1・W-16〜W-20 が、それぞれの行**だけ**を親の一覧で落とす（手前の行は通る）ことで、読んでいる先が戻った親の一覧の要素だと示す。`dlg` を渡さないシグネチャ（親だけ）にして、取り違えが起きない形にする。
  - **既存の補助の写し元との突き合わせ**：写し元（Detail・Edit の同名のメソッド）が `#messageArea` を決め打ちしていた部分は、引数の行（4.1）にした。引数の行が空のとき `ExpectNoRowsAsync`、あるとき `ExpectRowsAsync`。**Ship クラスの既存の `ExpectListMessageAsync`（完了の情報 1 行だけ）とは別**で、使わない。
- **探り（段 1 では流していない。画面を開いて振る舞いを見る確かめは、段 2 の最初に行う）**：(1) 出荷済の i = 1 で子画面の `#btnMain2` が活性なこと（NP-5・6・9）。(2) 確定の入力（出荷日 2198-05-01・配送業者 S・送料は受注の 0.00 のまま）で、受注が無ければ子画面が閉じ、親が `?back=1` へ移ること（NP-3・NP-4）。(3) i = 1 に `ShipVia` が無くても、`#shipShipVia` に S を選べば確定が通ること（NP-8）。(4) K の i = 1 に明細を足しても、一覧の行（20 行・1 行）が変わらないこと。(5) 表示の `ERR-NOTFOUND`（NP-1・NP-2）で、子画面が開いて閉じる間に `ExpectNoDialogAsync`（`context.Pages.Count == 1`）が安定して通ること。(6) 取消の route（NP-9）：確認を出す送信が 1 番目の POST、「はい」が 2 番目の POST になること（既存の `確定_取消_再読み込みの前に受注が消されても…` の `target`）。
- **既存のケース**：足した後に、`OrdTfShipScreenTests` の既存のケースを（`--filter` で分けて）流して、1 件も落ちないことを確かめる（2 章）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`（NP-1〜NP-9 と 4.1 の private なメソッド 6 つ）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` は変えない。

## 9. 流し方（段 2 の実装役）

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`）だけ（Red の確かめ・壊す確かめ）。
- 全件の流しは 1 回だけ起動し、**起動の前に、同じテストのプロセス（`testhost`・`vstest`・`iisexpress`）が残っていないことを確かめる**。このリポジトリの外の E2E（`MultiPurposeAuthSite`・`BrowserE2E`・`ASPNETWebService`・`vite`・`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）が動いていたら、**起動しないで返す**（司令役の再開の指示を待つ。自分で待って流し始めない）。物理メモリの空きも確かめ、2 GB を切っていたら起動せず、待って確かめ直す。
- **起動の前の確かめは、起動と別のコマンドで行い、結果を読んでから起動する**（確かめのスクリプトを流しのコマンドの前に付けない。`--filter` で分けた回ごとにも行う）。**スクリプト・ループ・`&&` などで複数の流しをつないで 1 つのコマンドにしない。1 回の起動で 1 組だけ流す**。バックグラウンドの長い待ちも使わない。
- 大きいクラスは、1 回 2 分ほどに `--filter` で分け、分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。`--filter` の `Name~` は部分一致なので、分けた回が重ならない書き方（`Name!~` で除くなど）にし、**各回の件数を `--list-tests --filter` で数えてから流す**。足した 18 ケースは、たとえば `Name~保持したページが無くなっていたら最終ページ` で全体を数え、`Name~からERR_NOTFOUNDで保持した…`（NP-1〜NP-6 の 12 件）と `Name~再読み込みのERR_NOTFOUNDで保持した…`（NP-7〜NP-9 の 6 件）に分ける（段 2 で名前を確かめて決める。既存の 6 つの `ERR_NOTFOUND` のケースは名前が違う）。**ケース 3 は、子画面を開く・親が再読み込みされるのを待つので、1 ケースが 1 分近くかかることがある**（39 回目に、全件で約 25〜29 分）。**分けた回が 2 分ほどに収まるように件数を決める**。
- **一時の変更（壊す確かめなど）の後と、それを戻した後は、組み直してから流す**（`--no-build` で古い DLL を流さない）。壊し方の組み立てのコマンドの終了コードと `BUILD OK`／エラーの数を読んでから流す（組み立ての失敗に気付かず古い DLL を流すと、壊したのに通ったように見える）。戻したファイルは更新時刻を今にしてから組み直す。壊す前後で `md5` を取る。
- **各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べ、途中に始まったものがあれば、その回を無効として記録し、外の E2E の終わりを待って流し直す**（外の E2E で止まったときは返して待つ）。メモリ不足などで止められたら流し直さず、どこで止まったかと件数を返す（**残ったテストのデータは消さずに、その行を報告に書く**）。
- **テストのデータ**：始めと終わりに `powershell -NoProfile -File scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。

## 10. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。
- **最初から通る見込み**の期待に、8.1 の「期待 → 壊し方」の対応を書いた。W-17・W-21（親の `FxRedirect` を外す形）は、ポストバックの応答で文書が入れ替わるなら待ちは通り別の行で落ちる。W-22b（子画面が閉じない）は待ちの時間切れで落ちる。どちらで落ちたかを段 2 で記録する（39 回目の M-15 に、前提の行で先に落ちたものがあった）。W-15 は、実測では一覧の起点でも落ちた（11 章）。段 2 の実測で見込みと違ったところは、テスト仕様に実測を書き、8.1 の表を直す。

## 11. 壊す確かめの結果（段 2。実装役。2026-12-19。仕様 NorthwindDbSampleSpec@ea5860d）

### 11.1 結論

- **足した 18 ケース（NP-1〜NP-9）は、最初から全部通った**（Red の落ちるテストは無い。作りは合っている。段 3・4 は無い）。最初の流し（15:45:33〜15:48:32）：8 件＋4 件＋6 件、すべて合格。その後、`ExpectLastPageReturnAsync` の「復帰」の待ちを直したので（11.4 の 2）、直した後のテストで 18 件を流し直した：8 件（16:03:50〜16:05:07）＋10 件（16:05:24〜16:06:46）、すべて合格。
- **8.1 の W-1〜W-25（W-22・23・24 は a・b）を 1 つずつ当て、足した期待のどれもが意図した行で落ちた**（起動の失敗・前提の行で先に落ちていない）。実測が見込みと違ったのは W-15（一覧の起点でも落ちた）・W-17・W-21（`#orderList` が見えないで落ちた。時間切れの待ちではない）。8.1 の表は実測に直した。
- 戻した後：`OrdTfShip.aspx.cs`・`OrdTf.aspx.cs`・`OrdTfDetail.aspx.cs` の md5 が壊す前と同じ（`d36af2639c3c1569b3a38ef4a433e356`・`b663515e98055565221b46f74c04f6ba`・`485621eb633b0eca161c1214e6d2d290`）。更新時刻を新しくして Web を組み直した（17:06:56。`BUILD_EXIT=0`・エラー 0・`WebForms_Sample -> …bin\WebForms_Sample.dll`）。git status は `OrdTfShipScreenTests.cs` だけが変更。
- 行の対応（`OrdTfShipScreenTests.cs`。`ExpectLastPageReturnAsync` は 2092 行から）：2094 `#orderList` が見える／2095 `#orderId` が 0 件／2097 `#messageArea` の行（`MessageRows.cs`）／2098 `#CustomerID`／2099 `#pageInfo`／2100 `#totalCount`／2101 一覧の行（`ExpectListAsync`:2065 の件数）／2102 `#pageNo`／「前へ」2107 `#pageInfo`・2108 総件数・2109 行・2110 `#messageArea` が空／「復帰」2119 `#orderList` が見える・2120 `#pageInfo`・2121 総件数・2122 行・2123 `#pageNo`・2124 `#messageArea` が空。`ExpectDialogClosedAsync`:285（子画面が閉じる）。NP-1 の印の待ちは NP-1 のメソッド内 2169 行。

### 11.2 壊す確かめの表

壊したのは `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\` の `OrdTfShip.aspx.cs`（C）・`OrdTf.aspx.cs`（L）・`OrdTfDetail.aspx.cs`（D）。行番号は壊す前のもの。**範囲＝全：新 18 ケースの全部（8 件と 10 件に分けて流した）。代表：表示_一覧から（NP-1）と 確定_詳細の再読み込み（NP-8）の「前へ」「復帰」の 4 ケース。その道だけ：壊した場所を通る道**。**時間切れで落ちる壊し方（W-21・W-22b・W-23b・W-24b）は、落ちる 1 ケースが約 65 秒かかるので、「前へ」だけを流した**（「復帰」は、落ちる行より後でしか違わない）。壊す・組み直す・流すは別のコマンドで、組み立ては終了コード 0 とエラー 0 を読んでから流した。各回の前に、テストのプロセス（`iisexpress`・`testhost`・`vstest`・`MSBuild`）と外の E2E が 0 件・メモリの空きが 8 GB 前後であることを別のコマンドで確かめた。

| 壊し方 | 壊した箇所と壊し方 | 流した範囲と件数 | 落ちた行と期待 | 落ち方の例（実際の値） | 流した時刻 |
| --- | --- | --- | --- | --- | --- |
| W-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` を `pageNo = 1;` | 全・8＋10 件。18 失敗 | 18 ケース全部 2099 `#pageInfo` = 「2 / 2 ページ」 | `Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 15:49:51〜15:51:37・15:51:45〜15:53:46（組み立て 15:49:26。**補助の修正前のテストで流した**。11.4 の 2） |
| W-2 | L:150 の `ExecuteSearch(pageNo)` の後に `if (st != null) this.PPageNo = st.PageNo;` | 全。9 失敗・9 合格 | 「前へ」9 ケースが 2107 `#pageInfo` = 「1 / 2 ページ」。「復帰」9 は合格 | `Locator expected to have text '1 / 2 ページ'／But was: '2 / 2 ページ'` | 15:53:59〜15:55:32・15:55:40〜15:57:24（組み立て 15:53:53。補助の修正前のテスト） |
| W-3 | L:150 の `ExecuteSearch(pageNo)` の後に `if (st != null) OrdTfListState.Save(st);` | 全。9 失敗・9 合格 | 「復帰」9 ケースが 2120 `#pageInfo` = 「2 / 3 ページ」。「前へ」9 は合格 | `Locator expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'` | 16:06:59〜16:08:31・16:08:40〜16:10:23（組み立て 16:06:52。補助の修正後。**修正前の流し 15:57:38〜16:02:50 では、同じ値で落ち、落ちる 1 ケースが 65 秒**だった） |
| W-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` を外す | 代表 4。4 失敗 | 4 ケースが 2098 `#CustomerID` = K | `Locator expected to have value '<K>'／But was: ''` | 16:10:40〜16:11:50（組み立て 16:10:31） |
| W-5 | L `ShowList` の `totalCount` を、`?back=1` のときだけ 1 つ増やす | 代表 4。4 失敗 | 4 ケースが 2100 `#totalCount` = 「全 40 件」 | `Locator expected to have text '全 40 件'／But was: '全 41 件'` | 16:12:03〜16:13:14（組み立て 16:11:57） |
| W-6 | L `ShowList` の `DataBind` の後に、`?back=1` のときだけ `this.orderList.Rows[0].Visible = false;` | 代表 4。4 失敗 | 4 ケースが 2101（`ExpectListAsync`:2065）一覧の行 20 | `Locator expected to have count '20'／But was: '19'` | 16:13:25〜16:14:35（組み立て 16:13:20） |
| W-7 | L `ShowList` の `pageNo` を、`?back=1` のときだけ `"1"` に固定 | 代表 4。4 失敗 | 4 ケースが 2102 `#pageNo` = 2 | `Locator expected to have value '2'／But was: '1'` | 16:14:47〜16:15:57（組み立て 16:14:42） |
| W-8 | L:305 `UOC_btnPagePrev_Click` で `MovePage` の後に `this.totalCount.Text = "全 41 件";` | 代表 4。2 失敗・2 合格 | 「前へ」2 ケースが 2108 `#totalCount`。「復帰」2 は合格 | `Locator expected to have text '全 40 件'／But was: '全 41 件'` | 16:16:10〜16:17:12（組み立て 16:16:04） |
| W-9 | 同じ場所で `this.orderList.Rows[0].Visible = false;` | 代表 4。2 失敗・2 合格 | 「前へ」2 ケースが 2109（`ExpectListAsync`:2065） | `Locator expected to have count '20'／But was: '19'` | 16:17:23〜16:18:26（組み立て 16:17:17） |
| W-10 | L:150 の `ExecuteSearch(pageNo)` の後に、2 回目の `?back=1`（取り出した `error`・`info` がどちらも空）だけ `this.totalCount.Text = "全 61 件";` | 代表 4。2 失敗・2 合格 | 「復帰」2 ケースが 2121 `#totalCount`。「前へ」2 は合格 | `Locator expected to have text '全 60 件'／But was: '全 61 件'` | 16:18:38〜16:19:41（組み立て 16:18:33） |
| W-11 | 同じ条件で `this.orderList.Rows[0].Visible = false;` | 代表 4。2 失敗・2 合格 | 「復帰」2 ケースが 2122（`ExpectListAsync`:2065） | `Locator expected to have count '20'／But was: '19'` | 16:19:52〜16:20:55（組み立て 16:19:46） |
| W-12 | 同じ条件で `this.pageNo.Text = (this.PPageNo + 1).ToString();` | 代表 4。2 失敗・2 合格 | 「復帰」2 ケースが 2123 `#pageNo` = 2 | `Locator expected to have value '2'／But was: '3'` | 16:21:06〜16:22:08（組み立て 16:21:00） |
| W-13 | L:347（`MovePage(int, bool)` の先頭）の `this.ClearMessages();` を外す | 全・8＋10 件。9 失敗・9 合格 | 「前へ」9 ケースが 2110 `#messageArea` が空。「復帰」9 は合格 | NP-1〜NP-7：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。NP-8：`実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID <id> の出荷情報を更新しました。]`、NP-9：同じ形で「の出荷を取り消しました。」 | 16:22:21〜16:23:56・16:24:04〜16:25:49（組み立て 16:22:15） |
| W-14 | L の `back` の中で、取り出した `error`・`info` を `OrdTfListState.PutMessage` で持たせ直す | 全。9 失敗・9 合格 | 「復帰」9 ケースが 2124 `#messageArea` が空。戻った一覧の確かめ（2097）は通った | W-13 と同じ形の値（期待 0／実際 1。NP-8・NP-9 は実際 2） | 16:26:01〜16:27:36・16:27:44〜16:29:31（組み立て 16:25:56） |
| W-15 | L の `?back=1` のとき、`ExecuteSearch(pageNo)` の後に `messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"))` | 全。18 失敗 | **18 ケース全部**が 2095 `#orderId` が 0 件（一覧の起点も） | `Locator expected to have count '0'／But was: '1'` | 16:29:42〜16:31:30・16:31:40〜16:33:42（組み立て 16:29:37） |
| W-16 | L:330 `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` を `?back=1` なしに | その道・6 件（NP-1・3・5）。6 失敗 | 6 ケースが 2097 `#messageArea` の行 | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 16:33:57〜16:35:25（組み立て 16:33:51） |
| W-17 | L:330 の `FxRedirect(...)` を外す | その道・6 件。6 失敗 | 6 ケースが 2094 `#orderList` が見える（`Long`。1 ケース 1 分 4〜6 秒） | `Locator expected to be visible／Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 60000ms`（ポストバックの応答で文書が替わり、印は消え、移動の待ちは通った） | 16:35:37〜16:42:36（組み立て 16:35:31。約 7 分） |
| W-18 | D:114 `this.FxRedirect(BackUrl);`（`ERR-NOTFOUND` の分岐）を `?back=1` なしに | その道・12 件（NP-2・4・6・7・8・9）。12 失敗 | NP-2・4・6 の 6 ケースが 2097（期待 1／実際 0）。NP-7（2 ケース）が 2097（期待 1／実際 0）。NP-8・9 の 4 ケースが 2097（期待 2／実際 0） | NP-2・4・6・7：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。NP-8・9：`期待 2：Error:対象のデータは存在しません。, Info:受注 ID <id> の出荷情報を更新しました。（取消は「の出荷を取り消しました。」）／実際 0：[]` | 16:42:57〜16:44:27・16:44:35〜16:45:58（組み立て 16:42:52） |
| W-19 | D:110 `if (!n.Key) OrdTfListState.PutMessage(OrdTfListState.InfoKey, n.Value);` を `if (!n.Key) { }` | その道・4 件（NP-8・9）。4 失敗 | 4 ケースが 2097（期待 2／実際 1） | `期待 2：Error:対象のデータは存在しません。, Info:受注 ID <id> の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]`（取消は「の出荷を取り消しました。」） | 16:46:10〜16:47:22（組み立て 16:46:04） |
| W-20 | D:169-171 `FxRedirect(...)` を `this.FxRedirect(BackUrl);` に | その道・6 件（NP-7・8・9）。6 失敗 | NP-7（2）が 2097（期待 1／実際 0）。NP-8・9（4）が 2097（期待 2／実際 0） | NP-7：`期待 1：Error:対象のデータは存在しません。／実際 0：[]`。NP-8・9：`期待 2：…／実際 0：[]` | 16:47:34〜16:49:06（組み立て 16:47:28） |
| W-21 | D:169-171 の `FxRedirect(...)` を外す | その道・「前へ」6 件（NP-2・4・6 と NP-7・8・9）。6 失敗 | 6 ケースが 2094 `#orderList` が見える（`Long`。1 ケース約 65 秒） | `Locator expected to be visible／Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 60000ms` | 16:49:19〜16:53:02・16:53:12〜16:56:50（組み立て 16:49:12） |
| W-22a | C:105 `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();` | その道・4 件（NP-1・2）。2 失敗・2 合格 | NP-1 の 2 ケースが 2097（期待 1／実際 0）。NP-2 は合格（7 章 O-5） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 16:57:04〜16:58:11（組み立て 16:56:58） |
| W-22b | C:105 `this.NotFound(rv.ErrorMessage);` を外す | その道・「前へ」2 件。2 失敗 | NP-1：印が消える待ち（NP-1 のメソッド内 2169。30 秒）。NP-2：2094 `#orderList` が見える（`Long`） | NP-1：`System.TimeoutException : Timeout 30000ms exceeded.`。NP-2：`Locator expected to be visible／… with timeout 60000ms` | 16:58:28〜17:00:40（組み立て 16:58:18） |
| W-23a | C:153 の `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();` | その道・4 件（NP-3・4）。2 失敗・2 合格 | NP-3 の 2 ケースが 2097（期待 1／実際 0）。NP-4 は合格 | W-22a と同じ値 | 17:00:53〜17:01:51（組み立て 17:00:46） |
| W-23b | C:153 の `this.NotFound(rv.ErrorMessage);` を外す | その道・「前へ」2 件。2 失敗 | NP-3・NP-4 が `ExpectDialogClosedAsync`:285 | `子画面が閉じていない／Assert.That(dlg.IsClosed, Is.True) Expected: True But was: False` | 17:02:03〜17:03:01（組み立て 17:01:57） |
| W-24a | C:239 の `this.NotFound(rv.ErrorMessage);` を `this.CloseModalScreen();` | その道・4 件（NP-5・6）。2 失敗・2 合格 | NP-5 の 2 ケースが 2097（期待 1／実際 0）。NP-6 は合格 | W-22a と同じ値 | 17:03:13〜17:04:14（組み立て 17:03:07） |
| W-24b | C:239 の `this.NotFound(rv.ErrorMessage);` を外す | その道・「前へ」2 件。2 失敗 | NP-5・NP-6 が `ExpectDialogClosedAsync`:285 | W-23b と同じ値 | 17:04:25〜17:05:25（組み立て 17:04:20） |
| W-25 | C:293 `if (this.PFrom == "detail") OrdTfDetailNotice.Put(false, message);` の `Put` を外す | その道・4 件（NP-8・9）。4 失敗 | 4 ケースが 2097（期待 2／実際 1） | `期待 2：Error:対象のデータは存在しません。, Info:受注 ID <id> の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]`（取消は「の出荷を取り消しました。」） | 17:05:37〜17:06:51（組み立て 17:05:32） |

- **W-22a・W-23a・W-24a が詳細の起点で通った理由**（7 章 O-5）：詳細の起点（NP-2・4・6）は、子画面が持たせたエラーを詳細の再読み込みが同じ文言で置き換えるので、子画面の「エラーを持たせる」行は、詳細の起点の結果に現れない。子画面が閉じることは W-22b・W-23b・W-24b が見た。
- **W-17・W-21（再読み込みしない形）の実測**：見込みは「ポストバックの応答で文書が入れ替わるなら、`ExpectParentReloadedAsync` は通り、別の行で落ちる」の方で、**`window.__shipBefore` は消え（待ちは通り）、`#orderList` が見えない（`Long`）で落ちた**。
- **期待 → 壊し方の対応（8.1）は、すべての足した期待がいずれかの壊し方で落ちた**。

### 11.3 戻した後の流し

壊した 3 ファイルを元に戻し（md5 一致）、Web を組み直してから、`OrdTfShipScreenTests` を 1 回 2 分ほどに分けて流した（分けた回の件数の合計 27 + 18 + 28 + 3 + 8 + 10 = 94 が `--list-tests` の全体 94 と一致。既存は新 18 を除く 76 件）。

| 回 | フィルター | 結果 | 時刻 |
| --- | --- | --- | --- |
| 既存 1 | `.確定_`（`Name!~保持したページが無くなっていたら`） | 27 件中 27 合格 | 17:07:08〜17:09:24 |
| 既存 2 | `.取消_`・`.一覧_`・`.詳細_`・`.出荷_`（同） | 18 件中 18 合格 | 17:09:32〜17:10:59 |
| 既存 3 | `.閉じる_`・`.表示_`（同） | 28 件中 28 合格 | 17:11:08〜17:13:08 |
| 既存 4 | `.子画面_` | 3 件中 3 合格 | 17:13:16〜17:13:44 |
| 新 1 | `Name~保持したページが無くなっていたら`＆（`表示_`・`確定_一覧から`・`確定_詳細からERR`） | 8 件中 8 合格 | 17:13:51〜17:14:55 |
| 新 2 | 同＆（`取消_`・`閉じる_`・`確定_詳細の再読み込み`） | 10 件中 10 合格 | 17:15:03〜17:16:23 |

- 件数（`scripts/db-counts.ps1`）：段の始め（15:4x）・壊す確かめの途中・戻した後（17:16）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（`MaxOrderID` は 11077 のまま）。残ったテストのデータなし。
- 各回の後の外の E2E の確認（`CreationDate`）：途中に始まったものは 0。メモリの空き 7.8〜8.3 GB。

### 11.4 流し方の逸脱・補助の修正

1. **回の長さ**：W-17（約 7 分）・W-21（3.7 分ずつ 2 回）・W-3 の最初の流し（約 5 分）は、落ちる 1 ケースが約 65 秒かかり、「1 回 2 分ほど」を超えた（ツールが自動でバックグラウンドに回した。自分では長い待ちを使っていない）。W-21・W-22b・W-23b・W-24b は「前へ」だけに絞って、1 回の件数を減らした。
2. **補助の修正**：W-3 の最初の流しで、「復帰」の `#pageInfo` に付けていた 60 秒の待ち（`Timeout = 60000`）が、落ちる 1 ケースを 65 秒にした。**「復帰」の待ちを、`#orderList` が見える（`Long`）→ `#pageInfo`（既定の待ち）に替えた**（4.1 の表のとおり。意味は同じで、詳細から一覧へ戻る移動を `#orderList` で待つ）。テストを組み直し、最初の Red（18 件）と戻した後の 18 件を直した後のテストで流した。**W-1・W-2 は、この修正の前のテストで流した**（落ちた行は 2099・2107 で、修正した「復帰」の待ち〔2119〜2120〕より前。値と行番号は同じ）。
3. **起動の前の確かめ**：毎回、起動と別のコマンドで行い、結果を読んでから起動した。並列の呼び出しはしていない。
