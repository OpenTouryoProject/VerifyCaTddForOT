# テスト仕様：出荷ダイアログの確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-91・28）・ケース 3 OrdTfShipReloadKept（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-201`・`205`・`402`・`403`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）・`HLD/UI_FlowList.md`（F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`19`・`28`・`51`・`52`・`55`・`91`・`104`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」（同時に当たるメッセージ）・「Web Forms」（確認は `ShowYesNoMessageDialog`〔YES/NO 擬似ダイアログ〕・子画面は `ShowModalScreen`）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` はケース 1 で読んだ。この回も同じ決まりを使う）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipReloadKept.md`。
形の参考（**期待は仕様と規約から起こした**）：42 回目の [OrdTfShipNotFoundKept のケース 3](./test3-testfirst-OrdTfShipNotFoundKept-webforms-tests.md)（ページが残る形の作り方・補助・壊す確かめ・冗長な 2 経路）と、40 回目の既存のケース `確定_詳細の再読み込みのERR_NOTFOUND…`（成功の後に消す仕掛け。Web Forms の子画面）。ケース 1 のテスト仕様〔[mvc-tests.md](./test3-testfirst-OrdTfShipReloadKept-mvc-tests.md)〕は**書き方（壊す確かめの当て方・落ち方を省略しない・表の `|` の逃がし）だけ**を使い、Web Forms の作り〔子画面＝別ウィンドウ・親の `UOC_ModalDialog_End`・`OrdTfDetailNotice`・`?back=1`・取消の確認の別のポストバック〕は、このケースの E2E と P層を読んで 1 件ずつ突き合わせた。決定のレポート：[test3-testfirst-OrdTfShipReloadKept-decisions.md](./test3-testfirst-OrdTfShipReloadKept-decisions.md)（司令役が書く）。

対象：詳細から開いた出荷ダイアログ（子画面）の確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が**成功**し（手順 7 のコミット・8 の完了メッセージ）、呼び出し元の詳細の再読み込み（手順 9・`EV-ORD-201`）の前に受注が消えていて `ERR-NOTFOUND` になって一覧へ戻るとき、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2・エラーと完了の情報の 2 行）を、**確定・取消の 2 つの道**で確かめる。ケース 3 の `OrdTfShipScreenTests` に足す（4 ケース）。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS・`.aspx` の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、太字の 2 つ以外の道（11 章）。

> **この回の根拠の ID**：`EV-ORD-402`・`403`（手順 7〜9）・`EV-ORD-201`（手順 1 の `ERR-NOTFOUND`）・`ERR-NOTFOUND`（共通仕様 7 節）・F-4・`DEC-ORD-91`（成功の後の詳細の再読み込みの `ERR-NOTFOUND`：エラーと完了の情報の 2 行）・`DEC-ORD-28`（保持された一覧状態で戻る）・`DEC-ORD-04`・`19`（保持する条件）・`DEC-ORD-55`（完了は情報）・`DEC-CMN-08`・`17`、規約「同時に当たるメッセージ」。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（確定・取消がコミットされた確かめ方・補助を足さないこと・route の POST の番号）は 4・7・8 章に書いた。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs` に 2 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）と、そのクラスの private な補助 1 つ。**`ListPageReturn.cs` には足さない**（8 章。既存の補助を変えない）。
- **P層・B層・SQL・`Shared\`・JS・CSS・`.aspx` は変えない**。段 1 で `Aspx\OrdTf\OrdTfShip.aspx.cs`（`UOC_dialogScreen_btnMain1_Click`〔確定。:148 の `Done`〕・`UOC_dialogScreen_btnMain2_Click`〔取消の確認を出す送信。DB は読まない〕・`UOC_YesNoDialog_Yes_Click`〔取消の「はい」。:234 の `Done`〕・`Done`〔:291〜296〕）・`OrdTfDetail.aspx.cs`（`UOC_FormInit`〔:86〜〕の `ERR-NOTFOUND` の枝〔:101〜115〕・`UOC_ModalDialog_End`〔:167〕）・`OrdTf.aspx.cs`（`UOC_FormInit` の `?back=1` の復元〔:105〜150〕）を読み、**詳細から開いた確定・取消の成功は、子画面の `Done` が `OrdTfDetailNotice.Put(false, 完了)` を持たせて閉じる（`PFrom == "detail"`）→ 親の詳細の `UOC_ModalDialog_End` が詳細を再読み込み（`FxRedirect(OrdTfDetail.aspx?id=)`）→ 詳細の `UOC_FormInit` が `OrdTfDetailNotice.Take()` で完了を取り出し、`CallDetail` が `ERR-NOTFOUND`（受注が無い）→ 完了の情報を `OrdTfListState.PutMessage(InfoKey, …)`・エラーを `PutMessages(ErrorKey, …)` で持たせて `FxRedirect(BackUrl)`（`?back=1`）→ 一覧の `UOC_FormInit` が保持した一覧状態〔Session〕を復元して再検索し、`TakeMessage(ErrorKey)`・`TakeMessage(InfoKey)` を出す** と確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfDetail.aspx.cs` の `UOC_FormInit`・`OrdTf.aspx.cs` の `UOC_FormInit`）。
- **Web Forms の作りがケース 1 と違うところ（このケースのコードで確かめた）**：(1) ダイアログは**別のウィンドウ**（`dlg`＝子画面。親は `page`）。子画面にも `#messageArea`・`#btnMain1`・`#btnMain2` があるので、**戻りの確かめは親の `page` だけが読む**。(2) 子画面が閉じたことは `ExpectDialogClosedAsync(dlg)`、親が再読み込みされたことは `ExpectParentReloadedAsync()` で呼び出し側が待つ（補助の外）。(3) **取消は 2 回のポストバック**（`#btnMain2` が確認を出すだけで DB を読まない＝1 番目の POST、「はい」が 2 番目の POST で、**コミットされるのは 2 番目**）。確定は 1 番目の POST。**route の POST の番号は 確定 = 1・取消 = 2**（40 回目の既存のケースと同じ）。(4) **完了メッセージは子画面が `OrdTfDetailNotice`（詳細向けの置き場）に持たせ、詳細の再読み込みが一覧の `InfoKey` へ移す**（ケース 1 は `TempData`＋`Back`）。エラーは詳細の再読み込みが `ErrorKey` に持たせる（確定・取消そのものの `ERR-NOTFOUND`〔42 回目〕は子画面の `NotFound` も `ErrorKey` に持たせる冗長な 2 経路だったが、**この回の道は詳細の再読み込みだけがエラーを持たせる**）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S（確定だけ）・商品 P（在庫 10）・K の受注 25 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 5。`ids[4]`）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 5**＝テストが作った行（消す仕掛けは 7 章）。「復帰」で足す受注 20 件は `data.NewOrder` で作る（後片付けは `data`）。取消の対象は出荷済（`TestData.SetShippedDate(target, Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。2026-12-21 01:35 に取った値は同じ。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。ASP.NET State Service（`aspnet_state`）は Running が要る（Session を使う。段 2 の始めに確かめる）。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧（親）`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnMain1`・`#messageArea`。詳細（親）`#orderId`・`#btnShip`・`#btnBack`。子画面（`dlg`）`#shipOrderId`・`#btnMain1`（確定）・`#btnMain2`（取消）・`#btnShipClose`。取消の確認：子画面の YES/NO 擬似ダイアログ（`AskCancelAsync`・`AnswerAsync`）。
- `ERR-NOTFOUND` のメッセージ `対象のデータは存在しません。`（`MsgNotFound`）。完了の情報：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。擬似ダイアログ。`AskCancelAsync` が文言を確かめる）。
- **盤面**（42 回目・ケース 1 と同じ）：K の受注 25 件（ページの大きさ 20。1 ページ目 = i = 25〜6、**2 ページ目 = i = 5〜1 の 5 行**）。「次へ」で「2 / 2 ページ」・「全 25 件」にして、2 ページ目の先頭（i = 5）の詳細を開き、出荷ダイアログ（子画面）を開く。**確定・取消が成功した後、詳細の再読み込みの前に** i = 5 が消える。消えた後は総件数 24・2 ページ（1 ページ目 = i = 25〜6、2 ページ目 = i = 4〜1 の 4 行）で、**保持した 2 ページ目は残る**。**盤面は 42 回目から変えていない**（範囲の取り決めの変更は無い）。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-21。`verify` の `48a7151`）

メソッド名を `grep` で拾い、:1787・:1863・:2179・:2197・:2221 と 42 回目に足した KP の 4 メソッド（:2407〜）を読んだ。**代行役の表と同じだった。ただし 1 か所、記述が足りない点がある（下の ※）**。

| 道（詳細から開いた出荷ダイアログ） | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（41 件・3 ページ目。40 回目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| **確定の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い**（42 回目の KP-1〜KP-4＝確定・取消そのものの `ERR-NOTFOUND` だけが「残っていたら」を名前に持つ） | ある：`確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:2197`。前へ・復帰） | ある（※）：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（`:1787`。`確定`） |
| **取消の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い** | ある：`取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:2221`。前へ・復帰） | ある（※）：同上の `取消` |
| 閉じるの後の詳細の再読み込みの ERR-NOTFOUND（参考。範囲外） | **無い**（ケース 3：`閉じる_詳細の再読み込みのERR_NOTFOUNDで…`〔`:2179`〕は無くなる形だけ） | ある：`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（`:2179`） | ある：`閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（`:1863`） |

- ※ `:1787` は K の受注 2 件（`e.O` と `o2`）で、消した後に残る 1 件の詳細へ進めて次の画面に完了の知らせが残らないことを見るケースである。**`#totalCount`・`#pageInfo`・保持したページの確かめは無く**（`#messageArea` の 2 行・`#CustomerID`・在庫・次の画面の知らせだけ）、「全 1 件」を確かめていない（`:1863` の閉じるは `全 1 件` を確かめる）。呼び方は同じ道（`Done` → 詳細 `UOC_FormInit` が `ERR-NOTFOUND`）。ケースの趣旨は変えない。
- このケースの足す範囲（太字の 2 つ）は、残る形が**どちらも無い**ので、**2 つとも足す**。
- **閉じるの後の残る形はケース 3 に無い**（範囲外。11 章に書く）。

## 3. 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-402 手順 7〜9・EV-ORD-403 手順 7〜9 | コミットする（7）→ 完了メッセージを表示しダイアログを閉じる（8）→ 呼び出し元画面を再読み込みする（9） | 当たる | RK-1・RK-2（確定・取消はコミットされ在庫が変わっている） |
| EV-ORD-201 手順 1・エラーハンドリング | 受注が 0 件なら `ERR-NOTFOUND` | 当たる（詳細の再読み込み） | RK-1・RK-2 |
| EV-ORD-205 手順 2 | ダイアログが閉じられた後 `EV-ORD-201` を実行して詳細表示を最新化する | 当たる（入口） | RK-1・RK-2 |
| 共通仕様 7 節 `ERR-NOTFOUND`・F-4 | 「対象のデータは存在しません。」を表示し、当該モジュールの一覧画面へ戻る | 当たる | RK-1・RK-2 |
| **DEC-ORD-91** | 詳細から開いた確定・取消が成功した後、詳細の再読み込みの前に受注が消えていて `ERR-NOTFOUND` で一覧へ戻るとき、戻った一覧の共通メッセージ領域に、エラーと完了の情報（確定は「受注 ID nnn の出荷情報を更新しました。」、取消は「受注 ID nnn の出荷を取り消しました。」）の 2 行を出す（選択肢 1。理由：確定・取消はコミットされ在庫も変わっているので、成功を伝えないと利用者が誤解する） | 当たる（期待の主な根拠） | RK-1・RK-2 の `#messageArea` の 2 行・在庫の変化 |
| **DEC-ORD-28** | `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態（条件・ページ・並べ替え）で戻る（対象に `EV-ORD-201`） | 当たる | RK-1・RK-2（`#CustomerID`・2 ページ目・`#pageNo`） |
| DEC-ORD-04・19 | 保持する条件は最後に実行した検索の条件・ページ | 当たる（保持の根拠） | 「前へ」「復帰」 |
| DEC-ORD-52 | **確定・取消そのものが** `ERR-NOTFOUND` になったときの戻り先（DEC-ORD-91 の理由に「成功の後の再読み込みはこの決定で補う」とある） | 当たらない（この回は確定・取消が成功する。戻り先の一覧・保持された一覧状態は DEC-ORD-28 と同じ） | `[Basis]` には付けない（40 回目の既存ケースも付けていない。ケース 1 と同じ）。42 回目の KP との**入り方の違い**（完了の行が出る）の確かめに使う |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たる | 完了の行が `Info` |
| DEC-ORD-06・23・104・111 | ページが無くなっていたら最終ページ | **当たらない**（この回は残る形。無くなる形は 40 回目が確かめた） | — |
| DEC-ORD-51 | ダイアログを閉じた後の再検索（一覧から開いた形）は保持された一覧状態 | 当たらない（詳細から開いた形） | — |
| DEC-ORD-112 | 受注が消された後に検証の違反になる入力で押したときの先後は定めない | 当たらない（入力は有効：出荷日 2198-05-01 は受注日 2198/01/06 以降。送料は変えない） | — |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | `#pageNo` |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作（ページ移動・詳細からの復帰）の後に残さない | 当たる | 「前へ」「復帰」の後に `#messageArea` が空 |
| DEC-CMN-20 | 詳細の知らせを詳細での次の操作の後に残さない | 当たらない（戻り先は一覧。詳細の完了の知らせは一覧へ移る＝DEC-ORD-91） | — |
| 規約「同時に当たるメッセージ」 | 同時に当たるメッセージをすべて出す。1 件 1 行・**エラー → 警告 → 情報の順**・同じ文言は重ねない | 当たる（`ERR-NOTFOUND` のエラーと完了の情報の 2 行。警告・0 件の知らせは当たらない） | `#messageArea` = `ErrorRow(MsgNotFound)`・`InfoRow(完了)` の **2 行だけ** |

## 4. ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：既存の private な `NewKept(shipped)`（42 回目）をそのまま使う：`k`・`s`・`p`（在庫 10）・`ids`（25 件）・`target = ids[4]`・`data.NewDetail(target, p, 10.00m, 1, 0f)`、取消は `shipped = true`（出荷済）。
**盤面を開く**：`OpenKeptSecondPageAsync(page, k, ids)` → `OpenDetailFromKeptPageAsync(page, ids)`（2 ページ目の先頭の受注 ID のリンク → 詳細。`#btnShip` が活性）→ `OpenByAsync(Loc("#btnShip"))`（`dlg`）。確定は `FillShipAsync(dlg, "2198-05-01", s, null)`、取消は `dlg` の `#btnMain2` が活性。
**成功の後に受注を消す仕掛け**：`RouteDeleteAfterFirstPostAsync(dlg, hook, target, postNo)`（`ListPageReturn.cs` の既存。子画面の `postNo` 番目の POST だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す。**確定 = 1・取消 = 2**。1 つの `dlg` に 1 回だけ呼ぶ。`dlg` を開いた**後**・確定（取消）を押す**前**に仕込む）。

**呼び出しの順**（40 回目の同じ道と同じ順に）：確定＝`PostAsync(dlg, "#btnMain1")` → `ExpectDialogClosedAsync(dlg)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。取消＝`AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()`（取消は、`AnswerAsync(dlg, true)` が「はい」を押した後に中で `ExpectDialogClosedAsync(dlg)` を呼ぶので、呼び出し側に足さない。40 回目の取消・42 回目の KP の取消と同じ形）→ 補助 → `ExpectNoDialogAsync()`。**補助へ渡すのは親の `page`**。

**補助の呼び出し**：`ExpectKeptPageReturnAsync(page, data, k, ids, check, afterDisplay, ErrorRow(MsgNotFound), InfoRow(完了))`（既存。`rows` に 2 行を渡せる）。戻った一覧の期待（42 回目の H-2〜H-18 と同じ。**変えるのは H-4 の行だけ**。すべて親）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | 子画面が閉じている・残っていない（確定は呼び出し元の `ExpectDialogClosedAsync(dlg)`、取消は `AnswerAsync(dlg, true)` の中の `ExpectDialogClosedAsync(dlg)`。どちらも `ExpectNoDialogAsync()`）。**補助の外** | EV-ORD-402・403 手順 8 |
| H-2 | `#orderList` が見える（`Long`＝60 秒。詳細でなく一覧） | EV-ORD-201（`ERR-NOTFOUND`）・F-4・DEC-ORD-91 |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| **H-4** | `#messageArea` = `ErrorRow(MsgNotFound)` と `InfoRow(完了)` の **2 行だけ**（種類・並びはエラー → 情報。警告・0 件の知らせは出ない） | **DEC-ORD-91**・DEC-ORD-55・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28 |
| H-6 | `#pageInfo` =「2 / 2 ページ」（保持したページが残る） | DEC-ORD-28 |
| H-7 | `#totalCount` =「全 24 件」（1 減る） | EV-ORD-201 手順 1（消された）・DEC-ORD-28（再検索） |
| H-8 | 一覧 4 行 = i = 4〜1（消した受注 i = 5 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 20 行 = i = 25〜6・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | 受注を 20 件足す（総件数 44・3 ページ）→ 先頭行（画面はまだ 2 ページ目の 4 行なので i = 4）の詳細 → `#btnBack`（GET のリンク）→ `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 25〜6・`#pageNo` = `2`・`#messageArea` が空 | DEC-ORD-19（Session に保持したページが 2）・DEC-CMN-08・17 |

`afterDisplay`（H-9 の直後。「前へ」「復帰」の前。**新しい private な補助 `AssertKeptCommittedAfter(KeptData d, bool cancel)`** が行う）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| **H-19'** | `TestData.GetUnitsInStock(p)` = **確定 9／取消 11**（確定は引き落とし、取消は戻し。**確定・取消がコミットされた**ことの確かめ。消した受注は DB に無いので、テストが作った商品で見る） | EV-ORD-402 手順 4-3・7／EV-ORD-403 手順 5・7（OD-T5）・DEC-ORD-91（「コミットされ在庫も変わっている」） |
| H-20 | `CountOrdersOfCustomer(k)` = 24・`CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（成功の後の消去）の確かめ |
| H-21 | **取消だけ**：確認が出て承認したこと（呼び出し元の `AskCancelAsync` が擬似ダイアログのメッセージ = `MsgCancelConfirm` を確かめる。**補助の外**） | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| RK-1 | `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(false)` → `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync` → `OpenByAsync(Loc("#btnShip"))`（`dlg`） | `FillShipAsync` → `RouteDeleteAfterFirstPostAsync(dlg, hook, target, 1)` → `PostAsync(dlg, "#btnMain1")` | `EV-ORD-402`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| RK-2 | `取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(true)` → 同じ → `dlg` の `#btnMain2` が活性 | `RouteDeleteAfterFirstPostAsync(dlg, hook, target, 2)` → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` | `EV-ORD-403`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**。`DEC-ORD-52` は付けない（3 章）。取消の確認の確かめの根拠は `EV-ORD-403`（手順 1）。
- **確定・取消そのものの `ERR-NOTFOUND` の道（42 回目の KP）に入っていないことが、戻りの `#messageArea` の完了の行（H-4）と在庫の変化（H-19'）で分かる**：KP では完了の行が出ず（エラー 1 行）、在庫は 10 のまま。ここは 2 行で、在庫は 9／11。
- **写し元との違い（1 件ずつ突き合わせた）**：
  - 42 回目のケース 3 の KP-2（確定・詳細から）との違い：(1) 消すのが押す**前**（`TestData.DeleteOrder` を直接）→ **コミット後**（`RouteDeleteAfterFirstPostAsync`。確定の POST は成功し、応答の後の詳細の再読み込みの前に消える）、(2) `rows` が `ErrorRow` 1 行 → `ErrorRow`＋`InfoRow(完了)` の 2 行、(3) `afterDisplay` の在庫が 10 のまま（受動の期待）→ **9／11（コミットされた。受動でない）**、(4) 消した直後の `Assert`（`CountOrdersOfCustomer` = 24）は**無い**（仕掛けが POST の応答の途中で消すので置けない。H-20 が戻りの後に見る）、(5) 一覧から開く道は**無い**（成功の後の詳細の再読み込みは詳細から開いたときだけ。一覧から開いた成功の後は再検索で `ERR-NOTFOUND` にならない）、(6) route の POST の番号（確定 1・取消 2）が加わる。
  - 40 回目のケース 3 の `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら…`（`:2197`）との違い：(1) 盤面が 41 件・3 ページ目の 1 行（`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`）→ **25 件・2 ページ目の先頭（5 行）**（`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`。戻りは「2 / 2 ページ」「全 24 件」・一覧 4 行・`#pageNo` = 2 で、最終ページへの寄せではない）、(2) `afterDisplay`（在庫・件数）が**加わる**（40 回目は `afterDisplay` を取らず在庫も見ない）、(3) `ExpectNoDialogAsync()` が**加わる**（40 回目は持たない。子画面が閉じたことの確かめは、確定は呼び出し側の `ExpectDialogClosedAsync`、取消は `AnswerAsync` の中で、40 回目と同じ）、(4) 商品 P の `mark` が 'A' → 'P'（名前の違いだけ）。
  - ケース 1 のテスト仕様との違い（形を写していない確かめ）：ケース 1 は `#shipDialog` が同じ文書の中の重なりで H-1 が補助の中、ケース 3 は別のウィンドウで H-1 が補助の外。ケース 1 の取消の確認は `window.confirm`（`dialogs`）、ケース 3 は擬似ダイアログ（`AskCancelAsync`）。ケース 1 の確定・取消は 1 回の POST、ケース 3 の取消は 2 回の POST（コミットは 2 番目）。ケース 1 の戻りは `Back` 1 本、ケース 3 は `OrdTfDetailNotice` → 詳細 `UOC_FormInit` → `OrdTfListState` → `?back=1` の経路。
- 件数：足すケース 4（RK-1・RK-2 × 2）。`OrdTfShipScreenTests` は 108 → 112 ケース、E2E の全体は 392 → 396（**段 1 で `--list-tests` を数えた：クラス 108・全体 392**。足した 4 の後の値は段 2 で数える）。

## 5. 保持しているページ番号を「前へ」・「復帰」でも確かめるか（決めた：確かめる）

**決めた（実装の決定。理由）**：2 つの道とも、「前へ」と「復帰」の 2 ケースを作る（40・42 回目と同じ。計 4 ケース）。

- 戻った一覧の**表示**は、保持したページが残る形では「2 / 2 ページ」で、表示を見るだけでは**保持しているページ番号が 2 か、ほかの値か**が分からない（保持がどの値でも、B層の検索が総ページ数に寄せるので、保持が 3 なら 24 件・2 ページの一覧は 2 ページ目に寄って同じ表示になりうる）。**保持は 2 つある**：画面の ViewState（`PPageNo`。「前へ」「次へ」はこの値から移る）と Session の一覧状態（`OrdTfListState.Save`。`?back=1` の復元と詳細から「戻る」が読む値）。別々の状態なので、片方の確かめでは、もう片方の食い違いを見逃す。
  - 「前へ」：ViewState が 2 → 1 ページ目に移る（保持が 3 なら 2 ページ目のまま）。
  - 「復帰」：Session の 2 を、**受注を 20 件足して総ページ数を 3 にしてから**、詳細を経て `#btnBack`（`?back=1`）で戻して「2 / 3 ページ」と見る。**足さないと、総ページ数が 2 のままなので、保持が 3 でも 2 に寄って同じ表示になり、見分けられない**。
- 費用は小さい。**どちらも確かめない案は退けた**：表示だけでは、保持の食い違いが通ってしまう。

## 6. 道の選び方（39 回目の線：入口が道ごとに別なら代表で済ませない）

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 詳細から × 成功の後の詳細の再読み込みの `ERR-NOTFOUND` | 詳細の `#btnShip` → 子画面（`from` = detail）→ `#btnMain1` → `UOC_dialogScreen_btnMain1_Click`（`OrdTfShip.aspx.cs`。成功は :148 の `Done`）→ `PFrom == "detail"` なら `OrdTfDetailNotice.Put(false, 完了)`（:293）＋`CloseModalScreen` → 親の詳細 `UOC_ModalDialog_End`（`OrdTfDetail.aspx.cs:167`）が詳細を再読み込み → `UOC_FormInit`（:86〜）が `ERR-NOTFOUND` → 完了を `PutMessage(InfoKey)`（:110）・エラーを `PutMessages(ErrorKey)`（:113）→ `FxRedirect(BackUrl)`（:114。`?back=1`） | 一覧 `UOC_FormInit`（`OrdTf.aspx.cs:105`）が保持した一覧状態で再検索し、`TakeMessage` を出す | **確かめる（RK-1）** |
| 2 | 取消 × 詳細から × 同上 | `#btnMain2`（確認を出す。DB は読まない）→ 「はい」`UOC_YesNoDialog_Yes_Click`（成功は :234 の `Done`）→ 同じ | 同じ | **確かめる（RK-2）**（確定と**別のメソッド・別の POST の経路・別の文言**。`Done`・詳細の `UOC_FormInit` は共通だが、完了の文言・呼び出し元・コミットする POST の番号が別なので代表で済ませない。12 章の Z-3・Z-4） |
| 3 | 確定・取消 × 一覧から × 成功の後 | `Done`（`PFrom == "list"`）→ `OrdTfListState.PutMessage(InfoKey)` → 親の一覧 `UOC_ModalDialog_End`（`OrdTf.aspx.cs:328`）→ `?back=1` | 一覧 | **作らない**（成功の後の再読み込みは再検索で、`ERR-NOTFOUND` にならない。保持したページが無くなる形は 41 回目の `確定_一覧からの成功の後に…`） |
| 4 | 閉じる × 詳細から × 詳細の再読み込みの `ERR-NOTFOUND` | `UOC_btnShipClose_Click`（`CloseModalScreen`）→ 詳細 `UOC_ModalDialog_End` → `UOC_FormInit` | 一覧 | **作らない**（範囲外。2 章・11 章） |
| 5 | 確定・取消そのものの `ERR-NOTFOUND` | `NotFound` | 一覧 | **作らない**（既存：42 回目の KP） |
| 6 | 詳細の再読み込みの `ERR-NOTFOUND`（出荷以外：編集の保存・削除） | 詳細・編集の `UOC_…` | 一覧 | **作らない**（範囲外：出荷ダイアログではない） |

**代表で済ませたものは無い**（確定・取消の 2 道とも別のケース。計 4 ケース）。

## 7. 仕掛け（意図した道を通り、確定・取消そのものの ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 5）だけ**。**確定・取消の POST（確定は 1 番目・取消は「はい」の 2 番目）がサーバでコミットされた後**・応答を子画面へ返す前に消す（`RouteDeleteAfterFirstPostAsync(dlg, hook, target, postNo)`）。したがって確定・取消そのものは成功し（`Done`）、その後の詳細の再読み込み（`UOC_FormInit`）が `ERR-NOTFOUND` になる。**Web Forms で子画面（別のウィンドウ）の POST を捕まえられること**は、40 回目の既存の同じ道（`:2197`・`:2221`）が通っているので、作りで確かめ済み。
2. 取消は、`dlg` の `#btnMain2` が活性なのを確かめてから仕掛ける（出荷済で開いたことの確かめ）。確認を出す 1 番目の POST は DB を読まないので、route の番号は 2。
3. **意図した道に入ったことの確かめ**：戻りの `#messageArea` が**エラー＋完了の情報の 2 行**（H-4。確定・取消そのものの `ERR-NOTFOUND` なら完了の行が無い）・在庫が 9／11（H-19'。確定・取消が `ERR-NOTFOUND` ならロールバックされ在庫は 10）・`CountOrders(target)` = 0（H-20）。
4. **コミットの確かめ方（実装の決定）**：消した受注は DB に無いので、**テストが作った商品 P の在庫**（確定 10 → 9・取消（出荷済）10 → 11。数量 1・`EV-ORD-402` 手順 4-3・`403` 手順 5）で確かめる。**H-19' は 42 回目の H-19 と違い受動の期待でない**（確定・取消がコミットされなければ在庫が動かない）。
5. **route の中の例外は `hook` に控え、`TearDown` で失敗にする**（既存）。

## 8. 補助

- **`ListPageReturn.cs` には足さない。既存の補助だけを使う**：`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`（42 回目に足した。ケース 3 は `params MsgRow[] rows` を取るので 2 行を渡せる）・`RouteDeleteAfterFirstPostAsync`（40 回目からの既存）。**既存の補助の振る舞いは 1 行も変えない**。
- **クラスの private な補助を 1 つ足す**：`AssertKeptCommittedAfter(KeptData d, bool cancel)`（H-19'・H-20 をまとめる。**在庫が `cancel ? 11 : 9`**。42 回目の `AssertKeptAfter`〔在庫 10 のまま〕は KP が使うので変えない）。`NewKept`・`KeptData` は既存を使う。新しい名前は、クラスのどの private なメソッドとも重ならない（段 2 で `grep` して確かめる）。
- **変える必要が出たら、作らずに申告する**。今のところ出ていない。

## 9. 作らないケースと理由

6 章の 3〜6 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形に `#totalCount`・保持したページを足す**：既存（`:1787`）の趣旨（古い完了メッセージが残らない）と別。範囲外。
- **「復帰」の途中の詳細（i = 4）に、古い完了メッセージが出ないこと**：作らない。同じ経路（`OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の枝が `OrdTfDetailNotice.Take()` で完了を取り出して一覧へ移す。:89・:110）を既存の `:1787` が次の詳細で確かめている（`:1854`〜`1855`。ページの形に依らない）。足すなら新しい補助が要り（`ExpectKeptPageReturnAsync` は詳細の `#messageArea` を見ない）、範囲の期待の例に無い（11 章）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」**：未出荷からの確定を代表にする（`Done` は同じ :148。表示時点の別は B層に渡るだけ。`EV-ORD-402` 手順 8・9 は表示時点の別に依らず同じ）。範囲の外。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-91`・`28`・`04`・`19`・`55`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`201`・`205`・`ERR-NOTFOUND`・F-4）と規約（同時に当たるメッセージ）から起こせた（戻り先・表示するページ・保持しているページ番号〔2〕・エラーと完了の情報の 2 行・エラー → 情報の並び）。`DEC-ORD-91` は「戻った一覧の共通メッセージ領域に、エラーと完了の情報の 2 行を出す」と決めるが、**ページが残るか無くなるかは決めていない**。残る形は `DEC-ORD-28`（保持された一覧状態で戻る。対象に `EV-ORD-201`）がそのまま決める（無くなる形だけ `DEC-ORD-104`・`23`）。

## 11. 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

- **閉じるの後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形がケース 3 に無い**（2 章。ケース 2 の O-6 にはある。ケース 1 にも無い）。`ListPageReturn.cs` の既存の補助で足せる見込み。
- **ページが残る形の詳細の再読み込みの `ERR-NOTFOUND` で、「復帰」の途中の詳細に古い完了メッセージが出ないことの確かめが無い**：同じ経路（`OrdTfDetail.aspx.cs:89`・`:110`）を既存の `:1787` が確かめていて、ページの形に依らない。足すなら新しい補助が要り（`ExpectKeptPageReturnAsync` は詳細の `#messageArea` を見ない）、範囲の期待の例に無い（9 章）。
- **既存の `確定_取消_再読み込みの前に受注が消されても…`（`:1787`）は、「全 1 件」「ページ」を確かめない**（2 章の ※）。趣旨の確かめは足りている。変えない。
- **範囲の表に無い補助の写し**（`ClickAsync` の待ち方の差・`ExpectPageAsync` など）は、今回も変えない。
- **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。戻りは `?back=1` の復元で、既存の `閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` などが確かめている）。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **RK-1・RK-2 の 4 ケースは、最初から通る見込み**（`OrdTfShip.aspx.cs`・`OrdTfDetail.aspx.cs`・`OrdTf.aspx.cs` を読んで、6 章のとおり、成功の後の詳細の再読み込みの `ERR-NOTFOUND` が `?back=1` の復元を通ると確かめた。40 回目の同じ道の既存のケースが、最終ページの形で通っている）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめの決まり**（`references/break-checks.md`。ケース 1 で読んだ）：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`?back=1`）のときだけ**壊す（`OpenKeptSecondPageAsync` は `?back=1` を通らないので前提で先に落ちない）。(2) 知らせが次の操作で消えることの壊し方は、積み直しでなく**別の置き場（Session の別のキー）**に置き換える（W-13）。(3) 「復帰」の 2 回目以降の `?back=1` だけ壊す形は、Session のカウンタで分ける（W-10〜W-12）。(4) **時間切れで落ちる壊し方**（親が一覧へ戻らない〔`#orderList` が見えない。`Long`＝60 秒。1 ケース約 65 秒〕）は 4 ケースだと 1 回 2 分を超えるので、**1 ケースに絞る**（Z-7・V-R2）。(5) **`.aspx` は変えず**、code-behind の `LiteralControl` で印を足す（W-18。ビューが開かない無効が起きない）。(6) **B層（`Shared\`）は一時にも変えない**（在庫の確かめは P層だけで落とす。Z-S1'・Z-S2'）。(7) **この回の道は 42 回目の `?back=1` に加えて、`Done`・`OrdTfDetailNotice`・詳細の `UOC_FormInit` の経路を通る**ので、その経路だけを壊す壊し方（Z-1〜Z-8）を足す。**42 回目と違い、確定・取消そのものの `NotFound` の `ErrorKey`（子画面）は通らず、詳細の `PutMessages(ErrorKey)`〔:113〕だけがエラーを持たせる**ので、冗長な 2 経路の対策（両方を壊す）は要らない。

### 12.2 期待 → それを落とす壊し方

壊すのは `WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs`（L）・`OrdTfShip.aspx.cs`（C）・`OrdTfDetail.aspx.cs`（D）を一時的に（**B層 `Shared\` は壊さない**）。Web を組み直して流し（`MSBuild WebForms_Sample.csproj`。終了コードとエラーの数を読んでから流す）、戻す（戻したファイルは更新時刻を今にして組み直す。壊す前後で `md5`）。行番号は HEAD（`48a7151`）のもの（P層の 3 ファイルは 42 回目から変わっていない。`md5`：L `b663515e…`・C `d36af263…`・D `485621eb…`）。**流すのは足した 4 ケース**（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`。時間切れの形は 1 ケースに絞る）。「`?back=1` のとき」は `this.Request.QueryString["back"] == "1"` で分ける。

**詳細の再読み込みの経路を壊す（この回で足す）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| Z-1 | D:110 `if (!n.Key) OrdTfListState.PutMessage(OrdTfListState.InfoKey, n.Value);` の代入を空文に（`if (!n.Key) { }`。次の行が `else if` なので、コメントにすると構文エラー。完了の情報を一覧へ移さない） | 4 ケースが H-4：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の…／実際 1：[(text-danger) 対象のデータは存在しません。]）…`（確定・取消の値は段 2 で省略せずに書く） |
| Z-2 | D:107 `errors.Add(rv.ErrorMessage);` は D:227 にも同じ文があり（2 か所一致）、置き換えられない。実際は D:108 の `foreach (KeyValuePair<bool, string> n in notices)` の中、D:110 の `if (!n.Key) …PutMessage(InfoKey…)` の前に `errors.Clear();` を足した（運ばれた知らせが 1 件あるので、1 回だけ働く。`ERR-NOTFOUND` のエラーを運ばない。`errors` は空になる） | 4 ケースが H-4：`行の数が違う（期待 2…／実際 1：[(text-info) 受注 ID n の…]）…` |
| Z-3＋Z-4 | C:148（`Done` の確定の文言）を「…の出荷を取り消しました。」に・C:234（取消の文言）を「…の出荷情報を更新しました。」に（1 回の組み立てで 2 か所。確定は Z-3、取消は Z-4 で落ちる。同じ文を置き換えると 2 か所一致になるので、片方を一度別の文字列にしてから置き換える） | 確定 2・取消 2 がそれぞれ H-4（行の数・種類は合い、文言だけ違う）：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：…）：…`（`MessageRows` の形。**確定・取消を代表で済ませないことの確かめ**。実測の値は省略せずに書く） |
| Z-5 | D:106 `List<string> errors = new List<string>();` の直後に（D:113 の `PutMessages` の行は D:228 にも同じ文があり一意でない）`OrdTfListState.Save(null);`（`Detail` の `ERR-NOTFOUND` で保持した一覧状態を捨てる。一覧は既定の一覧になる） | 4 ケースが H-5：`expected value '<K>'／But was: ''`（H-4 を通ってから。`?back=1` は Session が空でもメッセージを出す） |
| Z-6 | 同じ場所（D:106 の直後）に `OrdTfListState st0 = OrdTfListState.Load(); if (st0 != null) { st0.PageNo = 1; OrdTfListState.Save(st0); }`（保持したページだけを捨てる） | 4 ケースが H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| Z-7 | D:169 `this.FxRedirect(this.POrderId > 0` の前に `if (this.POrderId > 0) return;` を足す（詳細が再読み込みされない＝親が一覧へ戻らない）。**RK-1「前へ」の 1 ケースに絞って流す** | 時間切れの形：H-2 `#orderList` が見える（`Long`）：`Locator expected to be visible`（約 65 秒） |
| Z-8 | D:110 の代入を `errors.Add(n.Value);` に（完了の情報を、エラーの行として運ぶ。種類の確かめ） | 4 ケースが H-4：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) … \| (text-danger) 受注 ID n の…]` |
| Z-9 | C:294（`else OrdTfListState.PutMessage(OrdTfListState.InfoKey, message);`）の次、C:295 の `this.CloseModalScreen();` の前に `return;` を置く（:293 の `if (…) OrdTfDetailNotice.Put(…)` と :294 の `else …` の間には置かない＝組み立てが通らない。子画面が閉じない＝`CloseModalScreen` に届かない） | 4 ケースが H-1：確定は呼び出し元の `ExpectDialogClosedAsync(dlg)`、取消は `AnswerAsync(dlg, true)` の中の `ExpectDialogClosedAsync(dlg)`：`Expected: True／But was: False`（子画面が閉じていない。確定 2・取消 2 の 2 回に分けて流す。1 ケース 13〜16 秒） |

**在庫の確かめ（H-19'）を落とす壊し方（P層だけ。B層は壊さない）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| Z-S1' | C `UOC_dialogScreen_btnMain1_Click` の `OrdTfParameterValue pv = new …("OrdTfShipSave", …);` の直後（`DoBusinessLogic` を呼ぶ前）に `this.Done("受注 ID " + id.ToString(CultureInfo.InvariantCulture) + " の出荷情報を更新しました。"); return string.Empty;`（B層を呼ばないので、コミットも在庫の引き落としも起きない。route は 1 番目の POST の後に受注を消し、詳細が `ERR-NOTFOUND` になって 2 行が出る。到達しないコードの警告は出る） | 確定 2 ケースが H-19'：`Expected: 9／But was: 10`（`afterDisplay`。H-1〜H-9 は通る。取消は通る） |
| Z-S2' | C `UOC_YesNoDialog_Yes_Click` の `pv` 生成の直後に `this.Done("受注 ID " + id.ToString(CultureInfo.InvariantCulture) + " の出荷を取り消しました。"); return;` | 取消 2 ケースが H-19'：`Expected: 11／But was: 10`（確定は通る） |

Z-S1'・Z-S2' は**別の行を 1 回の組み立てで同時に壊す**（確定は Z-S1'、取消は Z-S2' で落ちる）。**P層（C）だけの一時の変更で、B層（`Shared\`）は壊さない**。**P層だけで H-19' が落ちないと分かったら、B層を変えずに報告で上げる**。

**42 回目から使う壊し方（L・C。足した 4 ケースで、戻りの一覧の共通の確かめが落ちること）**：番号は 42 回目のテスト仕様の 12.2 の W-n と同じ。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| W-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 4 ケースが H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| W-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` をコメントに | 4 ケースが H-5：`expected value '<K>'／But was: ''` |
| W-5 | L:596 `totalCount.Text` の件数を、`?back=1` のときだけ +1 | 4 ケースが H-7：`expected '全 24 件'／But was: '全 25 件'` |
| W-6 | L:545 `orderList.DataBind()` の後に、`?back=1` のときだけ `Rows[0].Visible = false;` | 4 ケースが H-8（一覧の行）：`expected count '4'／But was: '3'` |
| W-7 | L:599 `pageNo.Text` を、`?back=1` のときだけ `(rv.PageNo + 1).ToString(inv)` | 4 ケースが H-9：`expected value '2'／But was: '3'` |
| W-18 | L:150 `ExecuteSearch(pageNo);` の後に、`?back=1` のときだけ `messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"))`（`.aspx` は変えない） | 4 ケースが H-3：`expected count '0'／But was: '1'`（落ちなければ「落とせない」と申告） |
| W-2＋W-3 | L:150 の後に `if (st != null) { PPageNo = st.PageNo + 1; st.PageNo = st.PageNo + 1; OrdTfListState.Save(st); }`（ViewState も Session も 3） | 前へ 2：H-10、復帰 2：H-14 |
| W-8＋W-10 | `UOC_btnPagePrev_Click` の `MovePage` の後に `totalCount.Text = "全 25 件";`。L:150 の後（`?back=1`）に Session のカウンタが 2 以上のとき `"全 45 件"` | 前へ 2：H-11、復帰 2：H-15 |
| W-9＋W-11 | 同じ場所で `Rows[0].Visible = false;`（`prev`／カウンタ ≥ 2） | 前へ 2：H-12、復帰 2：H-16 |
| W-12 | L:150 の後（`?back=1`・カウンタ ≥ 2）に `pageNo.Text = (PPageNo + 1).ToString();` | 復帰 2：H-17（前へは通る） |
| W-13 | `TakeMessage` で読んだエラーを Session の別のキー（`StaleErr`）にも書き、空のときそこから補う。`MovePage`（`ClearMessages()` の後）も同じキーから `AddMessage(true, …)` | 4 ケースが「前へ」の後の H-13・「復帰」の後の H-18 |
| W-25 | C:204 `ShowYesNoMessageDialog(…, MsgCancelConfirm, "確認")` の `MsgCancelConfirm` → `"x"`（確認の文言）。**取消 2 ケースだけ流す** | 取消 2 ケースが `AskCancelAsync` の `#lblmessage`（H-21）：`expected '出荷を取り消し、在庫を戻します。よろしいですか？'／But was: 'x'` |

（42 回目の W-14〜W-17・W-19〜W-24 は、確定・取消そのものの `NotFound`・`ErrorKey` の 2 経路・一覧から開く道の `?back=1`〔L:330〕の壊し方で、この回の道〔成功の後・詳細から〕は通らないので使わない。一覧から開く道の `UOC_ModalDialog_End`〔L:330〕は、この回の道では詳細の `UOC_ModalDialog_End`〔D:167〕が通る）。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 子画面が閉じる・残っていない（呼び出し元） | Z-9 |
| H-2 `#orderList` が見える | Z-7（1 ケースに絞る）・V-R2 |
| H-3 `#orderId` が 0 件 | W-18（通るなら「落とせない」と申告） |
| **H-4 `#messageArea` = エラー＋完了の情報の 2 行（有無・種類・文言）** | Z-1・Z-2・Z-8（入口ごとは Z-3＋Z-4） |
| H-5 `#CustomerID` = K | W-4・Z-5 |
| H-6 `#pageInfo` =「2 / 2 ページ」 | W-1・Z-6 |
| H-7 `#totalCount` =「全 24 件」 | W-5 |
| H-8 一覧 4 行 | W-6 |
| H-9 `#pageNo` = `2` | W-7 |
| 「前へ」H-10〜13 | W-2＋W-3・W-8＋W-10・W-9＋W-11・W-13 |
| 「復帰」H-14〜18 | W-2＋W-3・W-8＋W-10・W-9＋W-11・W-12・W-13 |
| **H-19' 在庫 = 確定 9／取消 11（コミットされた）** | **Z-S1'（確定）・Z-S2'（取消）**（P層だけ。42 回目の H-19 と違い、アプリを壊して落とせる）。読む先は V-R1 |
| H-20 K の受注 24 件・`CountOrders(target)` = 0 | V-R4（テスト側。読む先の確かめ）。仕掛けが意図した道を作ること自体は V-R2 |
| H-21 取消の確認の文言 | W-25 |
| 2 つの入口（RK-1・RK-2） | Z-3＋Z-4・Z-S1'・Z-S2' |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。Web は組み直さない。既存の画面を使う）

**足した補助は private な `AssertKeptCommittedAfter` だけ**で、`ListPageReturn.cs` の補助は変えない（42 回目に、親の要素〔`#messageArea`・`#orderId`・一覧〕を読み、子画面の同名の要素を取り違えないことを、既存の画面で確かめ済み：V-K1・V-K2・V-K6）。この回の private な補助が**読む先**は商品 P の在庫と件数（DB）だけで、画面の要素ではない。そこで、**読む先が正しいこと**と、**仕掛けが意図した道に入ること**を確かめる。**4 つの一時の変更は、それぞれ別のケースに当てる**（どの 2 つも同じケースに重ならない。`Assert` は最初の失敗で止まり、V-R2・V-R3 は `afterDisplay` の前に落ちるため）：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-R1 | **RK-1「復帰」だけ**：`AssertKeptCommittedAfter` の在庫の期待を、確定 9 → 10 に（`check == "復帰"` かつ確定のときだけ。`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す） | 1 ケースが `Expected: 10／But was: 9`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる）。取消の在庫の読む先は Z-S2' が示す |
| V-R2 | **RK-2「前へ」だけ**：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す（受注は消えないので、詳細が成功して詳細に留まる） | 1 ケースが `ExpectKeptPageReturnAsync` の H-2 `#orderList` が見える（`Long`）で落ちる（`Locator expected to be visible`。**約 65 秒**）。仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っている |
| V-R3 | **RK-1「前へ」だけ**：`PostAsync(dlg, "#btnMain1")` の前に `TestData.DeleteOrder(target);` を足す（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 1 ケースが完了の行が出ないので H-4 で落ちる：`行の数が違う（期待 2：Error:…, Info:…／実際 1：[(text-danger) 対象のデータは存在しません。]）`。42 回目の道と入り方が違うことを、完了の行が見分ける |
| V-R4 | **RK-2「復帰」だけ**：`AssertKeptCommittedAfter` の `CountOrdersOfCustomer(d.K)` の期待を 24 → 25 に | 1 ケースが `Expected: 25／But was: 24`（`afterDisplay`。H-19' の在庫の確かめは通ってから落ちる） |

V-R2 が時間切れの形（約 65 秒）なので、**V-R の 1 回の流しは約 90〜100 秒**（V-R2 の 65 秒＋ほかの 3 ケース約 30 秒＋起動）。2 分を超えたら V-R2 だけを別の流しに分ける。

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは `OrdTfShipScreenTests` だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない・壊さない）。`ListPageReturn.cs` を変えないので、ほかのクラスは影響しない。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 42 回目の 12.4 と同じ。
- **足した 4 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`（件数は `--list-tests --filter` で数える。4 の見込み）。1 回（約 40〜60 秒。Web を組み直した直後の `.aspx` の動的コンパイルで、最初の流しは壁が数分かかることがある。42 回目は 4 分 10 秒）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 108 ケース＋足した 4 ＝ 112）：42 回目の分け方（A＝`確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含み、`Name!~保持したページが残っていたら`〔16〕／B＝`確定_` の残りで `Name!~保持したページが残っていたら`〔19〕／C＝`取消_`・`子画面_`・`出荷_`（`Name!~確定_`・`Name!~保持したページが残っていたら`）〔22〕／D＝`閉じる_`（`Name!~確定_`）〔20〕／E＝`一覧_`・`詳細_`・`表示_`〔23〕／F＝`Name~保持したページが残っていたら`〔8〕）は、足した 4 ケースが `確定_`・`取消_` で始まり名前に「保持したページが残っていたら」を含むので、**A・B・C から外れ F に入る**（F は 8 → 12）。**16＋19＋22＋20＋23＋12＝112**（段 2 で `--list-tests --filter` で数え、全体と一致することを確かめる。**`Name~` は部分一致なので、重ならない書き方に**する）。C は壁で 2 分を超えた（42 回目は 2 分 6 秒）ので、段 2 で実測して分け直すか決め、記録する。
- **壊す確かめの流しの分け方**：1 回の流しは**足した 4 ケース**（時間切れの形の Z-7・V-R2 は 1 ケース）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順）＋起動の約 20〜30 秒（Web Forms。42 回目の実測：8 ケース全部が落ちる壊し方で壁 約 1 m 17 s）。**4 ケース全部が落ちる壊し方で約 60 秒**、一部だけが落ちる壊し方はそれより短い。**時間切れの形**（Z-7：1 ケース約 65 秒＋起動で約 90 秒）は 1 ケースに絞る。「子画面が閉じていない」（Z-9）は 1 ケース 13〜16 秒 × 4 ＋起動で約 90 秒（2 分未満の見込み。超えたら確定 2・取消 2 の 2 回に分ける）。
  - **組み立て（Web。`WebForms_Sample.csproj` を MSBuild で）と流し**：影響するケースが重ならない（または同じ入口の違う行の）ものを同じ組み立てにまとめて、**Z-1 / Z-2 / Z-3＋Z-4 / Z-5 / Z-6 / Z-7 / Z-8 / Z-9 / Z-S1'＋Z-S2' / W-1 / W-4 / W-5 / W-6 / W-7 / W-18 / W-2＋W-3 / W-8＋W-10 / W-9＋W-11 / W-12 / W-13 / W-25 = 21 回の組み立て・21 回の流し**、テスト側の一時の変更（V-R1〜V-R4。4 つを別のケースに当てて 1 回。組み直さない）**1 回**＝**22 回の流し**（Z-9 を 2 回に分けたら 23 回）。壊す確かめ全体で約 40〜50 分の見込み（組み立て約 1 分＋流し約 1〜1.5 分 × 22）。**1 回の流しは 2 分未満**。
  - 戻した後：壊した 3 ファイル（L・C・D）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 4 ケース＋触った既存のケース（`確定_詳細の再読み込みのERR_NOTFOUND…無くなっていたら…`・`取消_…`・`確定_取消_再読み込みの前に受注が消されても…`・42 回目の KP の 8 ケースなど、壊し方が通る既存のケース）を流し直す。`git diff` で `Shared\` に差分が無いことを確かめる。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（2026-12-21 01:35：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。始めの値のとおり）。`--list-tests` を 1 回ずつ流した（`--no-build`。クラス 108・全体 392。テストは流していない）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：コミットの確かめは在庫（確定 9／取消 11）・補助は足さず private を 1 つ・`DEC-ORD-52` は `[Basis]` に付けない・確定と取消を別のケースにする（6 章）・取消の子画面が閉じた確かめは `AnswerAsync` の中のものを使い、呼び出し側に足さない（4 章。40 回目・42 回目と同じ形）。
- **範囲の取り決めを変える必要は無い**（盤面・件数・補助の形は 42 回目のとおり）。在庫の確かめ（H-19'）を落とす壊し方は**P層だけ**（Z-S1'・Z-S2'）で、B層は壊さない。P層だけで落ちないと分かったら、B層を変えずに報告で上げる。
- 範囲の表（代行役の読み）と食い違う箇所は 1 つ（2 章の ※：`:1787` は全 1 件・ページを確かめない）。範囲外の不足は 11 章に書いた。
- **Web Forms 固有の申告**：42 回目の冗長な 2 経路（子画面の `NotFound` と詳細の再読み込みが両方 `ErrorKey` を持たせる）は、この回の道（成功の後）では**詳細の再読み込みだけ**がエラーを持たせる（子画面の `Done` は完了の情報だけを `OrdTfDetailNotice` に持たせる）。したがって、エラーの行を落とす壊し方（Z-2）は 1 か所で足りる。

## 14. 段 2 の記録（実装役。2026-12-21。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `48a7151` の上）

### 14.1 変えたファイル

- `WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`：**58 行の追加だけ（`git diff` の削除行 0）**。private な `AssertKeptCommittedAfter`・`RK-1`・`RK-2`（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）をファイルの末尾に足し、ヘッダの更新履歴に 1 行足した。`[Basis]` は 4 章の根拠の列のとおり（`DEC-ORD-52` は付けない）。UTF-8 BOM は保っている（`ef bb bf`）。取消の閉じた確かめは `AnswerAsync` の中のものを使った（仕様のとおり）。
- **`ListPageReturn.cs` は変えていない**（`git status` に出ない）。**P層（`OrdTf.aspx.cs`・`OrdTfShip.aspx.cs`・`OrdTfDetail.aspx.cs`）・B層（`Shared\`）・`.aspx` は変えていない**（壊す確かめで一時に変えた P層は戻した。14.4）。テスト仕様の 4・8 章とコードの違い：**なし**。
- 補助の読む先（12.3）：補助は足さず、既存の `ListPageReturn.cs` の補助も変えていない。この回の private な補助が読むのは商品 P の在庫と件数（DB）だけで、画面の要素ではない。読む先は V-R1・V-R4（14.3）で示した。

### 14.2 件数と最初の流し

- `--list-tests`（組み立ての後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **112**（108＋4）・足した 4（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`）。12.4 の見込みどおり。
- **足した 4 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：01:45:51〜01:46:47（壁 56 s）、合格 4（テストの所要 25 s）。起動の前の確かめ：テストのプロセス 0・外の E2E 0・空き 約 6.2 GB・`aspnet_state` Running・件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。Web は、流す前に組み直した（`BUILD_EXIT=0 errors=0`）。

### 14.3 壊す確かめの結果

壊したのは `OrdTfDetail.aspx.cs`（D）・`OrdTfShip.aspx.cs`（C）・`OrdTf.aspx.cs`（L）と、V-R の回だけ `OrdTfShipScreenTests.cs`（テスト）。**B層（`Shared\`）は一時にも変えていない**。**流したのは、毎回、足した 4 ケース**（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`。Z-7 は RK-1「前へ」の 1 ケース、W-25 は取消 2 ケース）。Web は `MSBuild WebForms_Sample.csproj`（`BUILD_EXIT=0 errors=0` を読んでから流した）。落ちた行は `ListPageReturn.cs` の行（203＝H-2 `#orderList`／204＝H-3 `#orderId`／206＝H-4 `#messageArea`／207＝H-5 `#CustomerID`／208＝H-6 `#pageInfo`／209＝H-7 `#totalCount`／210・58＝H-8 一覧の行／211＝H-9 `#pageNo`／212＝`afterDisplay`／「前へ」217〜220＝H-10〜13／「復帰」231〜235＝H-14〜18）と、`OrdTfShipScreenTests.cs` の行（288＝`ExpectDialogClosedAsync`・317＝`AskCancelAsync` の文言・329＝`AnswerAsync` の中の `ExpectDialogClosedAsync`・2493＝`AssertKeptCommittedAfter` の在庫）。「所要」は壁（括弧はテストの所要）。外の E2E の `CreationDate` が流しの範囲に入るものは、どの回も 0。起動の前の確かめ（各回の前。別のコマンド）は、テストのプロセス 0・外の E2E 0・空き 約 6.0〜6.6 GB。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実測。確定と取消の 1 行ずつ） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| Z-1 | D:110 の `if (!n.Key) OrdTfListState.PutMessage(OrdTfListState.InfoKey, n.Value);` を `if (!n.Key) { }` に | 4/4 | 206（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。` | 01:47:38〜01:48:48（70 s。41 s） |
| Z-2 | D:108 の `foreach (KeyValuePair<bool, string> n in notices)` の中、D:110 の前に `errors.Clear();`（運ばれた知らせが 1 件あるので、1 回だけ働く。D:107 の `errors.Add(rv.ErrorMessage);` は D:227 にも同じ文があり一意でない） | 4/4 | 206（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-info) 受注 ID n の出荷情報を更新しました。]）領域の文字：受注 ID n の出荷情報を更新しました。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-info) 受注 ID n の出荷を取り消しました。]）領域の文字：受注 ID n の出荷を取り消しました。` | 01:49:14〜01:50:24（70 s。41 s） |
| Z-3＋Z-4 | C:148（確定の `Done`）の文言を「…の出荷を取り消しました。」に・C:234（取消）を「…の出荷情報を更新しました。」に | 4/4（確定 2・取消 2 が、それぞれの入口で） | 206（H-4） | 確定：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷情報を更新しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷を取り消しました。]`。取消：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷を取り消しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷情報を更新しました。]` | 01:50:39〜01:51:49（70 s。41 s） |
| Z-5 | D:106 `List<string> errors = new List<string>();` の直後に `OrdTfListState.Save(null);` | 4/4 | 207（H-5） | `Locator expected to have value '<K>'／But was: ''` | 01:52:04〜01:53:18（74 s。45 s） |
| Z-6 | 同じ場所に `OrdTfListState st0 = OrdTfListState.Load(); if (st0 != null) { st0.PageNo = 1; OrdTfListState.Save(st0); }` | 4/4 | 208（H-6） | `Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 01:53:32〜01:54:48（75 s。43 s） |
| Z-7 | D:169 `this.FxRedirect(this.POrderId > 0` の前に `if (this.POrderId > 0) return;`。**RK-1「前へ」の 1 ケース** | 1/1 | 203（H-2。`Long`） | `Locator expected to be visible／Error: element(s) not found`（時間切れの形。**1 m 6 s**） | 01:55:15〜01:56:53（98 s） |
| Z-8 | D:110 の代入を `errors.Add(n.Value);` に | 4/4 | 206（H-4。種類） | 確定：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 受注 ID n の出荷情報を更新しました。]`。取消：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 受注 ID n の出荷を取り消しました。]` | 01:57:08〜01:58:25（77 s。44 s） |
| Z-9 | C:294 の `else OrdTfListState.PutMessage(OrdTfListState.InfoKey, message);` の後に `return;`（:295 の `CloseModalScreen();` の前） | 4/4（確定 2・取消 2。**確定 4・取消 4 に分けずに 1 回で流して 2 分未満**） | 確定：`OrdTfShipScreenTests.cs:288`（呼び出し元の `ExpectDialogClosedAsync`。2512 から）。取消：288←329（`AnswerAsync` の中。2532 から） | `子画面が閉じていない／Assert.That(dlg.IsClosed, Is.True)／Expected: True`（1 ケース 14〜18 s） | 01:58:42〜02:00:24（102 s。1 m 3 s） |
| Z-S1'＋Z-S2' | C の確定ハンドラ・取消の「はい」で、`pv` 生成の直後に `this.Done(同じ完了の文言); return …;`（B層を呼ばない。**P層だけ。B層は壊していない**） | 4/4（確定 2・取消 2 が別々に） | 2493（`AssertKeptCommittedAfter` の在庫の `Assert`＝H-19'）← `ListPageReturn.cs:212`（`afterDisplay`）。H-1〜H-9 は通った | 確定：`Expected: 9／But was: 10`。取消：`Expected: 11／But was: 10` | 02:00:44〜02:01:43（60 s。28 s） |
| W-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 4/4 | 208（H-6） | `expected '2 / 2 ページ'／But was: '1 / 2 ページ'` | 02:02:00〜02:03:13（73 s。44 s） |
| W-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` をコメントに | 4/4 | 207（H-5） | `expected value '<K>'／But was: ''` | 02:03:28〜02:04:39（70 s。41 s） |
| W-5 | L:596 `totalCount.Text` の件数を、`?back=1` のときだけ +1 | 4/4 | 209（H-7） | `expected '全 24 件'／But was: '全 25 件'` | 02:04:52〜02:06:01（69 s。42 s） |
| W-6 | L:545 `orderList.DataBind()` の後に、`?back=1` のときだけ `Rows[0].Visible = false;` | 4/4 | 58（H-8 の件数）←210 | `expected count '4'／But was: '3'` | 02:06:15〜02:07:25（70 s。42 s） |
| W-7 | L:599 `pageNo.Text` を、`?back=1` のときだけ `(rv.PageNo + 1)` | 4/4 | 211（H-9） | `expected value '2'／But was: '3'` | 02:07:40〜02:08:49（69 s。42 s） |
| W-18 | L:150 `ExecuteSearch(pageNo);` の後に、`?back=1` のときだけ `messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"))`（`.aspx` は変えない） | 4/4（**落とせた**） | 204（H-3） | `expected count '0'／But was: '1'` | 02:09:04〜02:10:16（71 s。43 s） |
| W-2＋W-3 | L:150 の後に `if (st != null) { PPageNo = st.PageNo + 1; st.PageNo = st.PageNo + 1; OrdTfListState.Save(st); }`（ViewState も Session も 3） | 4/4（前へ 2・復帰 2） | 前へ：217（H-10）／復帰：231（H-14） | 前へ：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 02:10:30〜02:11:42（72 s。44 s） |
| W-8＋W-10 | `UOC_btnPagePrev_Click` の `MovePage` の後に `totalCount.Text = "全 25 件";`。L:150 の後（`?back=1`）に Session のカウンタ（`BackCnt`）≥ 2 のとき `totalCount.Text = "全 45 件";` | 4/4 | 前へ：218（H-11）／復帰：232（H-15） | 前へ：`expected '全 24 件'／But was: '全 25 件'`。復帰：`expected '全 44 件'／But was: '全 45 件'` | 02:11:58〜02:13:13（74 s。45 s） |
| W-9＋W-11 | 同じ場所で `orderList.Rows[0].Visible = false;`（`prev`／`BackCnt` ≥ 2） | 4/4 | 前へ：58←219（H-12）／復帰：58←233（H-16） | `expected count '20'／But was: '19'` | 02:13:27〜02:14:41（73 s。45 s） |
| W-12 | L:150 の後（`?back=1`・`BackCnt` ≥ 2）に `pageNo.Text = (PPageNo + 1).ToString();` | **2/4**（復帰 2。前へ 2 は合格） | 234（H-17） | `expected value '2'／But was: '3'` | 02:14:55〜02:15:59（64 s。34 s） |
| W-13 | L:142 の `TakeMessage(InfoKey)` の後で、読んだエラーを Session の別のキー（`StaleErr`）にも書き、空のときそこから補う。`MovePage`（L:350 の前）も同じキーから `AddMessage(true, …)` | 4/4 | 前へ：220（H-13）／復帰：235（H-18） | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。` | 02:16:16〜02:17:29（73 s。45 s） |
| W-25 | C:204 `ShowYesNoMessageDialog(…, MsgCancelConfirm, …)` の `MsgCancelConfirm` → `"x"`。**取消 2 ケースだけ** | 2/2 | `OrdTfShipScreenTests.cs:317`（`AskCancelAsync` の `#lblmessage`＝H-21）←2531 | `Locator expected to have text '出荷を取り消し、在庫を戻します。よろしいですか？'／But was: 'x'` | 02:17:48〜02:18:34（47 s。19 s） |

**読む先・仕掛けの確かめ（V-R1〜V-R4。12.3。Red の段）**：テストの側の一時の変更（`AssertKeptCommittedAfter` に一時の引数 `stockDelta`・`countDelta` を足し、呼び出しで当てる。RK-2「前へ」の `RouteDeleteAfterFirstPostAsync` の呼び出しを `check != "前へ"` に、RK-1「前へ」の `PostAsync` の前に `DeleteOrder` を足す。戻した）。**4 つの変更を別のケースに当てて、1 回の組み立て・1 回の流し（4 件）**。02:19:10〜02:21:06（壁 116 s。テスト 1 m 27 s）。

| # | 一時の変更を当てたケース | 結果 |
| --- | --- | --- |
| V-R1 | RK-1「復帰」：確定の在庫の期待 9 → 10 | 落ちた：`ListPageReturn.cs:212`（`afterDisplay`）の `Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo((cancel ? 11 : 9) + stockDelta))／Expected: 10／But was: 9`（`GetUnitsInStock(p)` が、テストの作った P を読んでいる） |
| V-R2 | RK-2「前へ」：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す | 落ちた：`ListPageReturn.cs:203`（H-2）`Locator expected to be visible／Error: element(s) not found`（受注が消えず、詳細が成功して詳細に留まる。時間切れの形。仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っている） |
| V-R3 | RK-1「前へ」：`PostAsync` の前に `TestData.DeleteOrder(target)`（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 落ちた：`ListPageReturn.cs:206`（H-4）`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`（42 回目の道と入り方が違うことを、完了の行が見分ける） |
| V-R4 | RK-2「復帰」：`CountOrdersOfCustomer(d.K)` の期待 24 → 25 | 落ちた：`ListPageReturn.cs:212`（`afterDisplay`）`Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24 + countDelta))／Expected: 25／But was: 24`（H-20。在庫の確かめは通ってから） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**H-19'（在庫）は P層だけで落とせた**（Z-S1'・Z-S2'。B層の変更は要らなかった）。落とせなかったものは無い。2 分を超えた流しは無い（最長は Z-7 の 98 s と V-R の 116 s。どちらも時間切れの形を含む）。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`b663515e98055565221b46f74c04f6ba`〔L〕・`d36af2639c3c1569b3a38ef4a433e356`〔C〕・`485621eb633b0eca161c1214e6d2d290`〔D〕）。更新時刻を今にして Web を MSBuild で組み直した（`BUILD_EXIT=0 errors=0`）。テストのファイルは、V-R の一時の変更の前の版（`md5` `6bb9b375e71dd999eae724f70a5a14fb`）に戻し、`stockDelta`・`countDelta` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `OrdTfShipScreenTests.cs`（58 行の追加だけ）だけ（P層・`Shared\`・`ListPageReturn.cs` は無変更）。
- `OrdTfShipScreenTests` を 6 回に分けて流した（`--list-tests --filter` で数えて 16＋19＋22＋20＋23＋12＝112＝クラスの全体。名前の和集合も 112 で、漏れ・重なり無し）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含む（`Name!~保持したページが残っていたら`） | 16 | 合格 16 | 02:22:35〜02:24:11（1 m 36 s。テスト 1 m 8 s） |
| B | `確定_` の残り（`Name!~保持したページが残っていたら`） | 19 | 合格 19 | 02:24:22〜02:26:02（1 m 40 s。テスト 1 m 20 s） |
| C | `取消_`・`子画面_`・`出荷_`（`Name!~確定_`・`Name!~保持したページが残っていたら`） | 22 | 合格 22 | 02:26:14〜02:28:20（**2 m 6 s**。テスト 1 m 47 s） |
| D | `閉じる_`（`Name!~確定_`） | 20 | 合格 20 | 02:28:32〜02:30:16（1 m 44 s。テスト 1 m 24 s） |
| E | `一覧_`・`詳細_`・`表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 23 | 合格 23 | 02:30:28〜02:31:56（1 m 29 s。テスト 1 m 10 s） |
| F | `Name~保持したページが残っていたら`（42 回目の 8＋足した 4） | 12 | 合格 12 | 02:32:08〜02:33:34（1 m 25 s。テスト 1 m 5 s） |

- 回 C は壁で 2 分 6 秒（42 回目の記録〔2 分 6 秒〕と同じ。テストの所要は 1 m 47 s で 2 分未満）。分け直さなかった（記録する）。
- 起動の前の確かめ（各回の前。別のコマンド）：テストのプロセス（iisexpress・testhost・vstest・node・dotnet・msbuild）0・外の E2E 0・空き 約 6.3〜6.6 GB。各回の後に外の E2E の `CreationDate` を流しの範囲と比べ、途中に始まったものは 0。揺れ：0。
- 件数（`scripts/db-counts.ps1`）：始め（01:45）・終わり（02:33）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **Z-2 の置き換えの箇所**：D:107 の `errors.Add(rv.ErrorMessage);` は D:227 にも同じ文があり（2 か所一致）、置き換えられない。D:108 の `foreach (KeyValuePair<bool, string> n in notices)` の中、D:110 の `if (!n.Key) …` の前に `errors.Clear();` を足した（運ばれた知らせが 1 件あるので、1 回だけ働く。12.2 の行を直した）。
2. **Z-5・Z-6 の位置**：D:113 の `PutMessages(...)` の行は D:228 にも同じ文があり一意でないので、D:106 `List<string> errors = new List<string>();` の直後に足した（12.2 の行を直した）。効果は同じ（D の `ERR-NOTFOUND` の枝の中で、一覧状態を捨てる・ページを 1 にする）。
3. **Z-9 を 1 回の流しにした**：計画は確定 2・取消 2 の 2 回に分ける（超えたら）だったが、4 ケースで 102 s（テスト 1 m 3 s）で 2 分未満に収まった。
4. **V-R の流しの最初の組み立てで、Web を組み直し忘れた**：W-25（`"x"`）の壊しの後に P層のソースだけを戻して V-R を組み立てると、Web の DLL が W-25 のままになる。V-R の流しの前に気付き、Web を組み直してから流した（結果は上の 1 回だけ。無効な流しは無い）。
5. 壊す回の整形スクリプトの文字化け（ケース 1 と同じ原因）は、bash の整形スクリプトに移して避けた（流しは無効にしていない）。
