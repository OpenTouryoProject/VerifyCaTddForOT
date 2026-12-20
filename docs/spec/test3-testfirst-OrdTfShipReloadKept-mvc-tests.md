# テスト仕様：出荷ダイアログの確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-91・28）・ケース 1 OrdTfShipReloadKept（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-201`・`205`・`402`・`403`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）・`HLD/UI_FlowList.md`（F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`19`・`28`・`51`・`52`・`55`・`91`・`104`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」（同時に当たるメッセージ）・「MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipReloadKept.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は 4 章の「写し元との違い」で 1 件ずつ突き合わせた）：42 回目 [OrdTfShipNotFoundKept のケース 1](./test3-testfirst-OrdTfShipNotFoundKept-mvc-tests.md)（ページが残る形の作り方・補助・壊す確かめの書き方）・40 回目の既存のケース `確定_詳細の再読み込みのERR_NOTFOUND…`（成功の後に消す仕掛け）。決定のレポート：[test3-testfirst-OrdTfShipReloadKept-decisions.md](./test3-testfirst-OrdTfShipReloadKept-decisions.md)（司令役が書く）。

対象：詳細から開いた出荷ダイアログの確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が**成功**し（手順 7 のコミット・8 の完了メッセージ）、呼び出し元の詳細の再読み込み（手順 9・`EV-ORD-201`）の前に受注が消えていて `ERR-NOTFOUND` になって一覧へ戻るとき、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2・エラーと完了の情報の 2 行）を、**確定・取消の 2 つの道**で確かめる。ケース 1 の `OrdTfShipScreenTests` に足す（4 ケース）。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、太字の 2 つ以外の道（11 章）。

> **この回の根拠の ID**：`EV-ORD-402`・`403`（手順 7〜9）・`EV-ORD-201`（手順 1 の `ERR-NOTFOUND`）・`ERR-NOTFOUND`（共通仕様 7 節）・F-4・`DEC-ORD-91`（成功の後の詳細の再読み込みの `ERR-NOTFOUND`：エラーと完了の情報の 2 行）・`DEC-ORD-28`（保持された一覧状態で戻る）・`DEC-ORD-04`・`19`（保持する条件）・`DEC-ORD-55`（完了は情報）・`DEC-CMN-08`・`17`、規約「同時に当たるメッセージ」。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（確定・取消がコミットされた確かめ方・補助を足さないこと）は 4・8 章に書いた。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` に 2 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）と、そのクラスの private な補助 1 つ。**`ListPageReturn.cs` には足さない**（8 章。既存の補助を変えない）。
- **P層・B層・SQL・`Shared\`・JS・CSS は変えない**。段 1 で `Controllers\OrdTfController.cs`（`ShipSave`〔:444〕・`ShipCancel`〔:510〕・`ShipDone`〔:567〕・`Detail`〔:246〕・`Back`〔:331〕）を読み、**詳細から開いた確定・取消の成功**が `ShipDone(from = "detail")`（`PushRow(TempDetailMessage, 情報)` を積み、JSON の redirect は `Detail`）→ script が移る → `Detail` が `ERR-NOTFOUND`（受注が無い）→ `TempDetailMessage` の情報行を `TempData[TempInfo]` へ移し、`BackWithErrors`（`TempData[TempError]`）→ `Back`（保持した一覧状態〔Session〕で再検索）を通ると確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Detail`・`Back`）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S（確定だけ使う）・商品 P（在庫 10）・K の受注 25 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 5。`ids[4]`）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 5**＝テストが作った行（消す仕掛けは 5 章）。「復帰」で足す受注 20 件は `data.NewOrder` で作る（後片付けは `data`）。取消の対象は出荷済（`TestData.SetShippedDate(target, Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。2026-12-20 の段 1 の始めに取った値は同じ。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧 `#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnMain1`・`#messageArea`。詳細 `#orderId`・`#btnShip`・`#btnBack`。出荷ダイアログ `#shipDialog`・`#shipMain1`（確定）・`#shipMain2`（取消）。
- `ERR-NOTFOUND` のメッセージ `対象のデータは存在しません。`（`MsgNotFound`）。完了の情報：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。テストは承認する）。
- **盤面**（42 回目と同じ）：K の受注 25 件（ページの大きさ 20。1 ページ目 = i = 25〜6、**2 ページ目 = i = 5〜1 の 5 行**）。「次へ」で「2 / 2 ページ」・「全 25 件」にして、2 ページ目の先頭（i = 5）の詳細を開き、出荷ダイアログを開く。**確定・取消が成功した後、詳細の再読み込みの前に** i = 5 が消える。消えた後は総件数 24・2 ページ（1 ページ目 = i = 25〜6、2 ページ目 = i = 4〜1 の 4 行）で、**保持した 2 ページ目は残る**。**盤面は 42 回目から変えていない**（範囲の取り決めの変更は無い）。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-20。`verify` の `b3ee6ce`）

メソッド名を確かめた表。**代行役の表（対象の仕様）と違う箇所が 1 つある**（下の ※）。

| 道（詳細から開いた出荷ダイアログ） | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（41 件・3 ページ目。40 回目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| **確定の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い**（`grep` で確かめた。「残っていたら」を名前に持つのは 42 回目の KP-1〜KP-4＝確定・取消そのものの `ERR-NOTFOUND` だけ） | ある：`確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:1884`。前へ・復帰） | ある（※）：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（`:1520`。`確定`） |
| **取消の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い** | ある：`取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:1907`。前へ・復帰） | ある（※）：同上の `取消` |
| 閉じるの後の詳細の再読み込みの ERR-NOTFOUND（参考。範囲外） | **無い**（ケース 1：`閉じる_詳細の再読み込みのERR_NOTFOUNDで…`〔`:1866`〕は無くなる形だけ。ケース 2 の O-6 に当たる形はケース 1 に無い） | ある：`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（`:1866`） | ある：`閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（`:1588`） |

- ※ 代行役の表は「1 ページ・全 1 件の形」と書いたが、`:1520` は K の受注 2 件（`e.O` と `o2`）で、消した後に残る 1 件（`o2`）の詳細へ進めて次の画面に完了の知らせが残らないことを見るケースである。**`#totalCount`・`#pageInfo`・保持したページの確かめは無く**（`#messageArea` の 2 行・`#CustomerID`・在庫・次の画面の知らせだけ）、「全 1 件」を確かめていない。呼び方は同じ道（`ShipDone(from = "detail")` → `Detail` が `ERR-NOTFOUND`）。ケースの趣旨（古い完了メッセージが残らない）は変えない。
- このケースの足す範囲（太字の 2 つ）は、残る形が**どちらも無い**ので、**2 つとも足す**。
- **閉じるの後の残る形はケース 1 に無い**（範囲外。11 章に書く）。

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
| DEC-ORD-52 | **確定・取消そのものが** `ERR-NOTFOUND` になったときの戻り先（DEC-ORD-91 の理由に「成功の後の再読み込みはこの決定で補う」とある） | 当たらない（この回は確定・取消が成功する。ただし戻り先の一覧・保持された一覧状態は DEC-ORD-28 と同じ） | `[Basis]` には付けない（40 回目の既存ケースも付けていない）。42 回目の KP との**入り方の違い**（完了の行が出る）の確かめに使う |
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
**盤面を開く**：`OpenKeptSecondPageAsync(page, k, ids)` → `OpenDetailFromKeptPageAsync(page, ids)`（2 ページ目の先頭の受注 ID のリンク → `#orderId` = `target`・`#btnShip` が活性）→ `#btnShip` → `#shipDialog` が見える。確定は `FillShipAsync("2198-05-01", s, null)`、取消は `#shipMain2` が活性。
**成功の後に受注を消す仕掛け**：`RouteDeleteAfterFirstPostAsync(page, hook, target)`（`ListPageReturn.cs` の既存。確定・取消の POST の最初の 1 回をサーバにコミットさせてから受注を消し、成功の応答を返す。1 つの page に 1 回だけ呼ぶ。ダイアログを開いた**後**・確定（取消）を押す**前**に仕込む）。

**補助の呼び出し**：`ExpectKeptPageReturnAsync(page, data, k, ids, check, true, afterDisplay, ErrorRow(MsgNotFound), InfoRow(完了))`（既存。`rows` に 2 行を渡せる＝ケース 1 は `params MsgRow[] rows`）。戻った一覧の期待（42 回目の H-1〜H-18 と同じ。**変えるのは H-4 の行だけ**）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | `#shipDialog` が閉じている | EV-ORD-402・403 手順 8 |
| H-2 | `#orderList` が見える（詳細でなく一覧） | EV-ORD-201（`ERR-NOTFOUND`）・F-4・DEC-ORD-91 |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| **H-4** | `#messageArea` = `ErrorRow(MsgNotFound)` と `InfoRow(完了)` の **2 行だけ**（種類・並びはエラー → 情報。警告・0 件の知らせは出ない） | **DEC-ORD-91**・DEC-ORD-55・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28 |
| H-6 | `#pageInfo` =「2 / 2 ページ」（保持したページが残る） | DEC-ORD-28 |
| H-7 | `#totalCount` =「全 24 件」（1 減る） | EV-ORD-201 手順 1（消された）・DEC-ORD-28（再検索） |
| H-8 | 一覧 4 行 = i = 4〜1（消した受注 i = 5 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 20 行 = i = 25〜6・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | 受注を 20 件足す（総件数 44・3 ページ）→ 先頭行（画面はまだ 2 ページ目の 4 行なので i = 4）の詳細 → `#orderId` = i = 4 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 25〜6・`#pageNo` = `2`・`#messageArea` が空 | DEC-ORD-19（Session に保持したページが 2）・DEC-CMN-08・17 |

`afterDisplay`（H-9 の直後。「前へ」「復帰」の前。**新しい private な補助 `AssertKeptCommittedAfter(KeptData d, bool cancel)`** が行う）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| **H-19'** | `TestData.GetUnitsInStock(p)` = **確定 9／取消 11**（確定は引き落とし、取消は戻し。**確定・取消がコミットされた**ことの確かめ。消した受注は DB に無いので、テストが作った商品で見る） | EV-ORD-402 手順 4-3・7／EV-ORD-403 手順 5・7（OD-T5）・DEC-ORD-91（「コミットされ在庫も変わっている」） |
| H-20 | `CountOrdersOfCustomer(k)` = 24・`CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（成功の後の消去）の確かめ |
| H-21 | **取消だけ**：`dialogs`（確認ダイアログの記録）= `[MsgCancelConfirm]` の 1 件 | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| RK-1 | `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(false)` → `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync` → `#btnShip` → `#shipDialog` が見える | `FillShipAsync("2198-05-01", s, null)` → `RouteDeleteAfterFirstPostAsync` → `#shipMain1` | `EV-ORD-402`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| RK-2 | `取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(true)` → 同じ → `#shipMain2` が活性 | `RouteDeleteAfterFirstPostAsync` → `#shipMain2`（確認は承認） | `EV-ORD-403`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**。`DEC-ORD-52` は付けない（3 章）。取消の `dialogs` の確かめの根拠は `EV-ORD-403`（手順 1）。
- **確定・取消そのものの `ERR-NOTFOUND` の道（42 回目の KP-1〜KP-4）に入っていないことが、戻りの `#messageArea` の完了の行（H-4）と在庫の変化（H-19'）で分かる**：KP では完了の行が出ず（エラー 1 行）、在庫は 10 のまま。ここは 2 行で、在庫は 9／11。
- **写し元との違い（1 件ずつ突き合わせた）**：
  - 42 回目の KP-2（確定・詳細から）との違い：(1) 消すのが押す**前**（`TestData.DeleteOrder` を直接）→ **押した後のコミット後**（`RouteDeleteAfterFirstPostAsync`。確定の POST は成功し、応答の後の詳細の再読み込みの前に消える）、(2) `rows` が `ErrorRow` 1 行 → `ErrorRow`＋`InfoRow(完了)` の 2 行、(3) `afterDisplay` の在庫が 10 のまま（KP では受動の期待）→ **9／11（コミットされた。受動でない）**、(4) 消した直後の `Assert`（`CountOrdersOfCustomer` = 24）は**無い**（仕掛けが POST の応答の途中で消すので、その時点の `Assert` を置けない。H-20 が戻りの後に見る）、(5) 一覧から開く道は**無い**（成功の後の詳細の再読み込みは詳細から開いたときだけ。一覧から開いた成功の後は再検索で、`ERR-NOTFOUND` にならない）。
  - 40 回目の `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら…`（NP）との違い：(1) 盤面が 41 件・3 ページ目の 1 行（`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`）→ **25 件・2 ページ目の先頭（5 行）**（`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`。戻りは「2 / 2 ページ」「全 24 件」・一覧 4 行・`#pageNo` = 2 で、最終ページへの寄せではない）、(2) 取消の `afterDisplay` に `dialogs` の確かめ（H-21）が**加わる**（40 回目の NP は `dialogs` を見ない。41 回目の OP-2 が持つ期待）、(3) `afterDisplay`（在庫・件数・`dialogs`）が**加わる**（40 回目の NP は `afterDisplay` を取らない）。
- 件数：足すケース 4（RK-1・RK-2 × 2）。`OrdTfShipScreenTests` は 103 → 107 ケース、E2E の全体は 388 → 392（42 回目の記録。段 2 で `--list-tests` で数える）。

## 5. 仕掛け（意図した道を通り、確定・取消そのものの ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 5）だけ**。**確定・取消の POST の最初の 1 回がサーバでコミットされた後**・応答をページへ返す前に消す（`RouteDeleteAfterFirstPostAsync`）。したがって確定・取消そのものは成功し（`ShipDone`）、その後の詳細の再読み込み（`Detail`）が `ERR-NOTFOUND` になる。
2. 取消は、`#shipMain2` が活性なのを確かめてから仕掛ける（出荷済で開いたことの確かめ）。
3. **意図した道に入ったことの確かめ**：戻りの `#messageArea` が**エラー＋完了の情報の 2 行**（H-4。確定・取消そのものの `ERR-NOTFOUND` なら完了の行が無い）・在庫が 9／11（H-19'。確定・取消が `ERR-NOTFOUND` ならロールバックされ在庫は 10）・`CountOrders(target)` = 0（H-20）。
4. **コミットの確かめ方（実装の決定）**：消した受注は DB に無いので、**テストが作った商品 P の在庫**（確定 10 → 9・取消（出荷済）10 → 11。数量 1・`EV-ORD-402` 手順 4-3・`403` 手順 5）で確かめる。受注の `ShippedDate`・`RowVersion` は読めない（行が無い）。**H-19' は 42 回目の H-19 と違い受動の期待でない**（確定・取消がコミットされなければ在庫が動かない）。
5. **消すのが成功の応答の後ろで、消す前にコミットされていること**：`route.FetchAsync` が実行するサーバの確定・取消は、`DeleteOrder` より前に終わる（`RouteDeleteAfterFirstPostAsync` の作り）。route の中の例外は `hook` に控え、`TearDown` で失敗にする（既存）。

## 6. 道の選び方（39 回目の線：入口が道ごとに別なら代表で済ませない）

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 詳細から × 成功の後の詳細の再読み込みの `ERR-NOTFOUND` | 詳細の `#btnShip` → `Ship`（from = detail）→ `#shipMain1` → `ShipSave`（`OrdTfController.cs:444`。成功は `:458` の `ShipDone`）→ `from == "detail"` なら `PushRow(TempDetailMessage, 情報)`＋JSON の redirect（`Detail`。`:569〜572`）→ `Detail`（`:246`）が `ERR-NOTFOUND` → 情報行を `TempInfo` へ移し `BackWithErrors` | `Back`（`:331`） | **確かめる（RK-1）** |
| 2 | 取消 × 詳細から × 同上 | `#shipMain2` → script の確認（`ordtf-ship.js:95`）→ `ShipCancel`（`:510`。成功は `:519` の `ShipDone`）→ 同じ | `Back` | **確かめる（RK-2）**（確定と**別のメソッド・別の確認の経路・別の文言**。`ShipDone` と `Detail` は共通だが、完了の文言と呼び出し元が別なので代表で済ませない。12 章の Z-3・Z-4） |
| 3 | 確定・取消 × 一覧から × 成功の後 | `ShipDone(from = "list")` → `TempInfo`＋redirect（`Back`） | `Back` | **作らない**（成功の後の再読み込みは再検索で、`ERR-NOTFOUND` にならない。保持したページが無くなる形は 41 回目の `確定_一覧からの成功の後に…`） |
| 4 | 閉じる × 詳細から × 詳細の再読み込みの `ERR-NOTFOUND` | `閉じる`（script が `data-detail-url`）→ `Detail` | `Back` | **作らない**（範囲外。2 章・11 章） |
| 5 | 確定・取消そのものの `ERR-NOTFOUND` | `ShipNotFound` | `Back` | **作らない**（既存：42 回目の KP） |
| 6 | 詳細の再読み込みの `ERR-NOTFOUND`（出荷以外：編集の保存・削除） | `Save`・`Delete` | `Back` | **作らない**（範囲外：出荷ダイアログではない） |

**代表で済ませたものは無い**（確定・取消の 2 道とも別のケース。計 4 ケース）。

## 7. 作らないケースと理由

6 章の 3〜6 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形に `#totalCount`・保持したページを足す**：既存（`:1520`）の趣旨（古い完了メッセージが残らない）と別。範囲外。
- **「復帰」の途中の詳細（i = 4）に、古い完了メッセージが出ないこと**：helper の `ExpectKeptPageReturnAsync` が詳細の `#messageArea` を見ない。`Detail` の `ERR-NOTFOUND` の枝が `TempData.Remove(TempDetailMessage)`（`OrdTfController.cs:259`）で消してからリダイレクトする経路は、既存の `:1520` が次の詳細で確かめている（`:1578`〜`1581`。ページの形に依らない）。足すなら新しい補助が要り、範囲の期待の例に無いので**作らない**（11 章）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」**：未出荷からの確定を代表にする（`ShipSave` は同じ `:458`。表示時点の別は B層に渡るだけ。`EV-ORD-402` 手順 8・9 は表示時点の別に依らず同じ）。範囲の外。

## 8. 補助

- **`ListPageReturn.cs` には足さない。既存の補助だけを使う**：`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`（42 回目に足した。ケース 1 は `params MsgRow[] rows` を取るので 2 行を渡せる）・`RouteDeleteAfterFirstPostAsync`（41 回目からの既存）。**既存の補助の振る舞いは 1 行も変えない**。
- **クラスの private な補助を 1 つ足す**：`AssertKeptCommittedAfter(KeptData d, bool cancel)`（H-19'・H-20・H-21 をまとめる。**在庫が `cancel ? 11 : 9`**。42 回目の `AssertKeptAfter`〔在庫 10 のまま〕は KP が使うので変えない）。`NewKept`・`KeptData` は既存を使う。新しい名前は、クラスのどの private なメソッドとも重ならない（`grep` で確かめた）。
- **変える必要が出たら、作らずに申告する**。今のところ出ていない。

## 9. 申告・仕様の決定

- **仕様の決定は 0 件**（10 章）。**表に無い条件・期待を足す必要は、今のところ無い**。
- 実装の決定：(1) 確定・取消のコミットの確かめは在庫（9／11）、(2) `DEC-ORD-52` は `[Basis]` に付けない（確定・取消そのものの決定。補う側が `DEC-ORD-91`）、(3) 補助は足さず、private な補助 1 つ。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-91`・`28`・`04`・`19`・`55`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`201`・`205`・`ERR-NOTFOUND`・F-4）と規約（同時に当たるメッセージ）から起こせた（戻り先・表示するページ・保持しているページ番号〔2〕・エラーと完了の情報の 2 行・エラー → 情報の並び）。`DEC-ORD-91` は「戻った一覧の共通メッセージ領域に、エラーと完了の情報の 2 行を出す」と決めるが、**ページが残るか無くなるかは決めていない**。残る形は `DEC-ORD-28`（保持された一覧状態で戻る。対象に `EV-ORD-201`）がそのまま決める（無くなる形だけ `DEC-ORD-104`・`23`）。

## 11. 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

- **閉じるの後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形がケース 1 に無い**（2 章。ケース 2 の O-6 にはある）。`ListPageReturn.cs` の補助で足せる見込み（42・41 回目の補助）。
- **ページが残る形の詳細の再読み込みの `ERR-NOTFOUND` で、「復帰」の途中の詳細に古い完了メッセージが出ないことの確かめが無い**：同じ経路（`OrdTfController.cs:259` の `Remove`）を既存の `:1520` が確かめていて、ページの形に依らない。足すなら新しい補助が要り（`ExpectKeptPageReturnAsync` は詳細の `#messageArea` を見ない）、範囲の期待の例に無い（7 章）。
- **既存の `確定_取消_再読み込みの前に受注が消されても…`（`:1520`）は、「全 1 件」「ページ」を確かめない**（2 章の ※）。呼び出しの趣旨の確かめは足りている。変えない。
- **範囲の表に無い補助の写し**（`ExpectPageAsync`・`ClickOrderIdAsync` など）は、今回も変えない。
- **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。既存の `一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される` が確かめている）。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **RK-1・RK-2 の 4 ケースは、最初から通る見込み**（`OrdTfController.cs` を読んで、6 章のとおり、成功の後の詳細の再読み込みの `ERR-NOTFOUND` が `Back` を通ると確かめた。40 回目の同じ道の既存のケースが、最終ページの形で通っている）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりを次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenKeptSecondPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らないので前提で先に落ちない）。(2) 知らせが次の操作で消えることの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（W-13）。(3) 「復帰」の 2 回目以降の `Back` だけ壊す形は、`Back` の呼び出し回数（Session のカウンタ）で分ける。(4) 時間切れで落ちる壊し方（Z-7・Z-8）は 1 ケース約 8〜9 秒で、4 ケースなら約 40 秒。(5) V に Razor を書くときは、コードのブロックの中に `@` を付けない（41 回目の実測）。(6) **この回の道は 42 回目の `Back` に加えて、`ShipDone`・`Detail` の経路を通る**ので、その経路だけを壊す壊し方（Z-1〜Z-6）を足す。

### 12.2 期待 → それを落とす壊し方

壊すのは `Controllers\OrdTfController.cs`（C）・`Scripts\app\ordtf-ship.js`（J）・`Views\OrdTf\Index.cshtml`（V）を一時的に（**B層 `Shared\` は壊さない**。在庫の確かめも P層だけで落とす＝Z-S1'・Z-S2'）。行番号は HEAD（`b3ee6ce`）のもの（C・J・V は 42 回目から変わっていない）。壊す前後で `md5`。戻したファイルは更新時刻を今にして組み直し、組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す。**J・V は組み立てを待たずに効く**が、C を壊す回は `MSBuild MVC_Sample.csproj` で組み直す。C の改行は CRLF。

**詳細の再読み込みの経路を壊す（この回で足す）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| Z-1 | C `Detail` の `ERR-NOTFOUND` の枝（:256）`if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text;` の代入を空文に（`if (r.Css == OrdTfMessageRow.ClassInfo) { }`。次の行が `else if` なので、コメントにすると構文エラー。完了の情報を一覧へ移さない） | 4 ケースが H-4：`行の数が違う（期待 2：…／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| Z-2 | C:253 `new List<string> { rv.ErrorMessage }` の行は `Edit`（:651）にも同じ文があり（2 か所一致）、置き換えられない。実際は C:254 の `foreach (OrdTfMessageRow r in this.PopRows(TempDetailMessage))` の前に `errors.Clear();` を足した（`ERR-NOTFOUND` のエラーを運ばない） | 4 ケースが H-4：`行の数が違う（期待 2／実際 1：[(text-info) 受注 ID …]）` |
| Z-3＋Z-4 | C:458（`ShipSave` の `ShipDone` の文言）を「…の出荷を取り消しました。」に・C:519（`ShipCancel`）を「…の出荷情報を更新しました。」に（1 回の組み立てで 2 か所。確定は Z-3、取消は Z-4 で落ちる） | 確定 2 ケースと取消 2 ケースがそれぞれ H-4（行の数・種類は合い、文言だけ違う）：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：…）：…`（`MessageRows.cs:167` の形。段 2 では実測の値を省略せずに書く。入口ごとに別のケースが落ちる。**確定・取消を代表で済ませないことの確かめ**） |
| Z-5 | C:260 `return this.BackWithErrors(errors);` の前に `this.Session.Remove(StateKey);`（`Detail` の `ERR-NOTFOUND` で保持した一覧状態を捨てる。`Back` は既定の一覧になる） | 4 ケースが H-5：`expected value '<K>'／But was: ''`（H-4 を通ってから。`Back` は誤りの 2 行を出す） |
| Z-6 | C:260 の前に、Session の一覧状態の `PageNo` を 1 にする（`OrdTfListState st = this.LoadState(); if (st != null) { st.PageNo = 1; this.Session[StateKey] = st; }`。段 2 で型に合わせて書く）（保持したページだけを捨てる） | 4 ケースが H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| Z-7 | C:260 `return this.BackWithErrors(errors);` → `return this.Redirect(Url.Action("Login", "Home"));`（戻り先が一覧でない画面） | 4 ケースが H-2 `#orderList` が見える（`Locator expected to be visible`。時間切れの形。`#shipDialog` は消えて H-1 は通る） |
| Z-8 | C:256 を `errors.Add(r.Text);` に（完了の情報を、エラーの行として運ぶ。種類の確かめ） | 4 ケースが H-4：`種類 Error の行の数が違う（期待 1／実際 2）` |

**42 回目から使う壊し方（`Back`・J・V。足した 4 ケースで、戻りの一覧の共通の確かめが落ちること）**：番号は 42 回目のテスト仕様の 12.2 の W-n と同じ。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| W-1 | C:362 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 4 ケースが H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| W-4 | C:362 の次に `model.TotalCount += 1;` | 4 ケースが H-7：`expected '全 24 件'／But was: '全 25 件'` |
| W-5 | C:362 の次に `model.Rows.RemoveAt(0);` | 4 ケースが H-8（一覧の行）：`expected count '4'／But was: '3'` |
| W-6 | C:343 `model.CustomerID = st.CustomerID;` をコメントに | 4 ケースが H-5：`expected value '<K>'／But was: ''` |
| W-7 | V:173 `value="@Model.PageNo"` → `value="@(Model.PageNo + 1)"` | 4 ケースが H-9：`expected '2'／But was: '3'` |
| W-2＋W-3 | C `Back`：`SaveState(model)` の前に `model.PPageNo = st.PageNo + 1;`（hidden も Session も 3） | 前へ 2 ケースが H-10、復帰 2 ケースが H-14 |
| W-8＋W-10 | C `Move`：`RetainPage` の前に `if (dir == "prev") model.TotalCount += 1;`・`Back`：Session のカウンタが 2 以上のとき `model.TotalCount += 1;` | 前へ 2 ケースが H-11、復帰 2 ケースが H-15 |
| W-9＋W-11 | 同じ場所に `model.Rows.RemoveAt(0);` | 前へ 2 ケースが H-12、復帰 2 ケースが H-16 |
| W-12 | `Back`：カウンタが 2 以上のとき `ViewBag.StalePageNo = true;`、V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` | 復帰 2 ケースが H-17（前へは通る） |
| W-13 | `Back`：読んだ `error`・`info` を Session の別のキーにも書き、TempData が空のときそこから補う。`Move` も同じキーから足す | 4 ケースが「前へ」の後の H-13 か「復帰」の後の H-18 |
| W-17 | `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V の `#orderList`（:131）より前に、印があるときだけ空の `<span id="orderId"></span>` | 4 ケースが H-3：`expected 0／But was: '1'` |
| W-18 | J:41 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 4 ケースが H-1：`unexpected value "visible"`（時間切れの形。**ただし成功の道では `handle` が `ShipDone` の redirect を移さないので、`#shipDialog` が残る**） |
| W-23 | J:95 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {` | 取消 2 ケースが H-21：`Expected is <String[1]>, actual is <List<String>> with 0 elements`（確定の 2 ケースは通る） |

**在庫の確かめ（H-19'）を落とす壊し方（P層だけ。B層は壊さない）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| Z-S1' | C `ShipSave` の `OrdTfParameterValue pv = new …("OrdTfShipSave", …);`（:447）の直後（`DoBusinessLogic` を呼ぶ前）に `return this.ShipDone(from, id, "受注 ID " + id + " の出荷情報を更新しました。");` を置く（B層を呼ばないので、コミットも在庫の引き落としも起きない。route は受注を消し、`Detail` が `ERR-NOTFOUND` になって 2 行が出る。到達しないコードの警告は出る） | 確定 2 ケースが H-19'：`Expected: 9／But was: 10`（`afterDisplay`。H-1〜H-9 は通る。取消は通る） |
| Z-S2' | C `ShipCancel` の `OrdTfParameterValue pv = new …("OrdTfShipCancel", …);`（:512）の直後（`DoBusinessLogic` を呼ぶ前）に `return this.ShipDone(from, id, "受注 ID " + id + " の出荷を取り消しました。");` を置く | 取消 2 ケースが H-19'：`Expected: 11／But was: 10`（確定は通る） |

Z-S1'・Z-S2' は**別の行を 1 回の組み立てで同時に壊す**（確定は Z-S1'、取消は Z-S2' で落ちる）。**P層（C）だけの一時の変更で、B層（`Shared\`）は壊さない**（司令役の答え：範囲の「B層は変えない」を壊す確かめにも当てる）。**P層だけで H-19' が落ちないと分かったら、B層を変えずに報告で上げる**。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 `#shipDialog` が閉じる | W-18 |
| H-2 `#orderList` が見える | Z-7 |
| H-3 `#orderId` が 0 件 | W-17（落ちなければ「落とせない」と申告） |
| **H-4 `#messageArea` = エラー＋完了の情報の 2 行（有無・種類・文言）** | Z-1・Z-2・Z-8（入口ごとは Z-3＋Z-4） |
| H-5 `#CustomerID` = K | W-6・Z-5 |
| H-6 `#pageInfo` =「2 / 2 ページ」 | W-1・Z-6 |
| H-7 `#totalCount` =「全 24 件」 | W-4 |
| H-8 一覧 4 行 | W-5 |
| H-9 `#pageNo` = `2` | W-7 |
| 「前へ」H-10〜13 | W-2＋W-3・W-8・W-9・W-13 |
| 「復帰」H-14〜18 | W-2＋W-3・W-10・W-11・W-12・W-13 |
| **H-19' 在庫 = 確定 9／取消 11（コミットされた）** | **Z-S1'（確定）・Z-S2'（取消）**（P層だけ。42 回目の H-19 と違い、アプリを壊して落とせる）。読む先は V-R1 |
| H-20 K の受注 24 件・`CountOrders(target)` = 0 | V-R4（テスト側。読む先の確かめ）。仕掛けが意図した道を作ること自体は V-R2 |
| H-21 取消の確認 1 件 | W-23 |
| 2 つの入口（RK-1・RK-2） | Z-3＋Z-4 |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。Web は組み直さない。既存の画面を使う）

**足した補助は private な `AssertKeptCommittedAfter` だけ**で、`ListPageReturn.cs` の補助は変えない（42 回目に読む先〔`#messageArea`・`#orderId`・`#shipDialog`〕を既存の画面で確かめ済み）。この回の補助が**読む先**は商品 P の在庫と件数（DB）だけで、画面の要素ではない。そこで、**読む先が正しいこと**と、**仕掛けが意図した道に入ること**を確かめる：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-R1 | **RK-1「復帰」だけ**：`AssertKeptCommittedAfter` の在庫の期待を、確定 9 → 10 に（`check == "復帰"` かつ確定のときだけ。`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す） | 1 ケースが `Expected: 10／But was: 9`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる）。取消の在庫の読む先は Z-S2' が示す |
| V-R2 | **RK-2「前へ」だけ**：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す（受注は消えないので、`Detail` が成功して詳細に留まる） | 1 ケースが `ExpectKeptPageReturnAsync` の H-2 `#orderList` が見えるで落ちる（`Locator expected to be visible`）。**仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っていること**を示す |
| V-R3 | **RK-1「前へ」だけ**：`#shipMain1` の押下の前に `TestData.DeleteOrder(target);` を足す（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 1 ケースが完了の行が出ないので H-4 で落ちる：`行の数が違う（期待 2／実際 1：[(text-danger) 対象のデータは存在しません。]）`。**42 回目の道と入り方が違うことを、H-4 の完了の行が見分ける**ことを示す |
| V-R4 | **RK-2「復帰」だけ**：`AssertKeptCommittedAfter` の `CountOrdersOfCustomer(d.K)` の期待を 24 → 25 に | 1 ケースが `Expected: 25／But was: 24`（`afterDisplay` の `Assert`。H-19' の在庫の確かめは通ってから落ちる）。H-20 を読んでいること・`afterDisplay` が H-9 の直後に実行されることを示す |

**4 つの一時の変更は、それぞれ別のケースに当てる**（どの 2 つも同じケースに重ならない。`Assert` は最初の失敗で止まり、V-R2・V-R3 は `afterDisplay` の前に落ちるため）。4 ケースとも別の行で落ちるので、**1 回の組み立て・1 回の流し（4 件）**にまとめる。

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは `OrdTfShipScreenTests` だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない・壊さない）。`ListPageReturn.cs` を変えないので、ほかのクラスは影響しない。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 42 回目の 12.4 と同じ。
- **足した 4 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`（件数は `--list-tests --filter` で数える。4 の見込み）。1 回（約 40〜50 秒）。**既存のケース名の `Name~保持したページが残っていたら` は 42 回目の KP の 8 ケースにも当たる**ので、4 ケースだけを選ぶときは上の「詳細の再読み込みの」を含む絞りにする。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 103 ケース＋足した 4 ＝ 107）：1 回 2 分ほどに分ける。42 回目の分け方（A＝`確定_`かつ `Name!~保持したページが残っていたら`〔34〕／B＝`取消_`・`一覧_`・`詳細_`・`出荷_` かつ `Name!~確定_` かつ `Name!~保持したページが残っていたら`〔25〕／C＝`閉じる_`かつ `Name!~確定_`〔20〕／D＝`表示_`〔16〕／E＝`Name~保持したページが残っていたら`〔8〕〕）は、足した 4 ケースが `確定_`・`取消_` で始まり名前に「保持したページが残っていたら」を含むので、**A・B から外れ E に入る**（E は 8 → 12）。**34＋25＋20＋16＋12＝107**（段 2 で `--list-tests --filter` で数え、全体と一致することを確かめる。**`Name~` は部分一致なので、重ならない書き方に**する）。
- **壊す確かめの流しの分け方**：1 回の流しは**足した 4 ケース**（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順。42 回目の実測：8 ケース全部が落ちる壊し方で約 70〜75 秒）。**4 ケース全部が落ちる壊し方で約 40〜45 秒**（起動を含む）、一部だけが落ちる壊し方はそれより短い。**時間切れで落ちる壊し方**（Z-7・W-18）は 1 ケースが `Expect` の待ちの上限だけかかり、4 ケースで約 40〜50 秒。**どの流しも 2 分未満に収まる見込み**。段 2 の最初の流しで 2 分を超えたら、`--filter` で確定（RK-1）と取消（RK-2）の 2 回に分ける。
  - **組み立て（Web）と流し**：壊し方を、落ちるケースが重ならない（または同じ入口の違う行の）ものを同じ組み立てにまとめて **20 回**（R1〜R20）、P層の一時の変更（Z-S1'＋Z-S2'）**1 回**、テスト側の一時の変更（12.3）**1 回**＝**22 回の流し**。
    - R1＝Z-1／R2＝Z-2／R3＝Z-3＋Z-4／R4＝Z-5／R5＝Z-6／R6＝Z-7／R7＝Z-8／R8＝W-1／R9＝W-4／R10＝W-5／R11＝W-6／R12＝W-7／R13＝W-17／R14＝W-2＋W-3／R15＝W-8＋W-10／R16＝W-9＋W-11／R17＝W-12／R18＝W-13／R19＝W-18／R20＝W-23／R21＝Z-S1'＋Z-S2'（C を壊すので組み直す）／R22＝12.3 の V-R1〜V-R4（テストの側。Web は組み直さない。4 つを別のケースに当てて 1 回）。
  - 壊す確かめ全体で約 40〜50 分の見込み（組み立て約 1 分＋流し約 1 分 × 22。42 回目の 18 回より多いが、1 回が短い）。
  - 戻した後：壊したファイル（C・J・V）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 4 ケース＋触った既存のケース（`確定_詳細の再読み込みのERR_NOTFOUND…無くなっていたら…`・`取消_…`・`確定_取消_再読み込みの前に受注が消されても…`・42 回目の KP の 8 ケースなど、壊し方が通る既存のケース）を流し直す。B層は壊さないので B層のテストは流さない。`git diff` で `Shared\` に差分が無いことを確かめる。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（始めの値のとおり：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：コミットの確かめは在庫（9／11）・補助は足さない・`DEC-ORD-52` は `[Basis]` に付けない・確定と取消を別のケースにする（6 章）。
- **範囲の取り決めを変える必要は無い**（盤面・件数・補助の形は 42 回目のとおり）。在庫の確かめ（H-19'）を落とす壊し方は、司令役の答えどおり**P層（C）だけ**（Z-S1'・Z-S2'）で、B層は壊さない。P層だけで落ちないと分かったら、B層を変えずに報告で上げる。
- 範囲の表（代行役の読み）と食い違う箇所は 1 つ（2 章の ※：`:1520` は全 1 件を確かめていない）。範囲外の不足は 11 章に書いた。

## 14. 段 2 の記録（実装役。2026-12-21。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `b3ee6ce` の上）

### 14.1 変えたファイル

- `MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：**54 行の追加だけ（`git diff` の削除行 0）**。private な `AssertKeptCommittedAfter`・`RK-1`・`RK-2`（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）をファイルの末尾に足し、ヘッダの更新履歴に 1 行足した。`[Basis]` は 4 章の根拠の列のとおり（`DEC-ORD-52` は付けない）。UTF-8 BOM は保っている（`ef bb bf`）。
- **`ListPageReturn.cs` は変えていない**（`git status` に出ない）。**P層・B層（`Shared\`）・SQL・JS・CSS は変えていない**（壊す確かめで一時に変えた C・J・V は戻した。14.4）。テスト仕様の 4・8 章とコードの違い：**なし**。
- 補助の読む先（12.3）：補助は足さず、既存の `ListPageReturn.cs` の補助も変えていない。この回の private な補助が読むのは商品 P の在庫と件数（DB）で、読む先は V-R1・V-R4（14.3）で示した。

### 14.2 件数と最初の流し

- `--list-tests`（組み立ての後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **107**（103＋4）・足した 4（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`）。12.4 の見込みどおり。
- **足した 4 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：00:15:12〜00:15:59、合格 4（22 s）。起動の前の確かめ：テストのプロセス 0・外の E2E 0・空き 約 6.4 GB・件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。

### 14.3 壊す確かめの結果

壊したのは `OrdTfController.cs`（C）・`ordtf-ship.js`（J）・`Index.cshtml`（V）と、V-R の回だけ `OrdTfShipScreenTests.cs`（テスト）。**B層（`Shared\`）は一時にも変えていない**。**流したのは、毎回、足した 4 ケース**（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら`）。C を壊した回は `MSBuild MVC_Sample.csproj`（`BUILD_EXIT=0 errors=0` を読んでから流した。J・V の回も同じ手順で組み直した）。落ちた行は `ListPageReturn.cs` の行（178＝H-1／179＝H-2／180＝H-3／182＝H-4／183＝H-5／184＝H-6／185＝H-7／186・50＝H-8／187＝H-9／188＝`afterDisplay`／「前へ」193〜196＝H-10〜13／「復帰」205〜209＝H-14〜18）。「所要」は壁（起動から終了。テストの所要は括弧）。外の E2E の `CreationDate` が流しの範囲に入るものは、どの回も 0。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実際の値） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| Z-1 | C:256 の `if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text;` の代入を空文に（`{ }`） | 4/4 | 182（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。` | 00:17:12〜00:18:11（59 s） |
| Z-2 | C:254 の `foreach (… PopRows(TempDetailMessage))` の前に `errors.Clear();`（`new List<string> { rv.ErrorMessage }` の行は `Edit`（:651）にも同じ文があり一意でないため） | 4/4 | 182（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-info) 受注 ID n の出荷情報を更新しました。]）領域の文字：受注 ID n の出荷情報を更新しました。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-info) 受注 ID n の出荷を取り消しました。]）領域の文字：受注 ID n の出荷を取り消しました。` | 00:18:49〜00:19:50（61 s。テスト 38 s） |
| Z-3＋Z-4 | C:458（`ShipSave`）の完了の文言を「…の出荷を取り消しました。」に・C:519（`ShipCancel`）を「…の出荷情報を更新しました。」に | 4/4（確定 2・取消 2 が、それぞれの入口で） | 182（H-4） | 確定：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷情報を更新しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷を取り消しました。]`。取消：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷を取り消しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷情報を更新しました。]` | 00:20:36〜00:21:36（61 s。テスト 37 s） |
| Z-5 | C:259 の `TempData.Remove(TempDetailMessage);` の後に `this.Session.Remove(StateKey);` | 4/4 | 183（H-5） | `Locator expected to have value '<K>'／But was: ''` | 00:21:55〜00:22:54（59 s。テスト 37 s） |
| Z-6 | 同じ場所に、`LoadState()` の `PageNo` を 1 にして Session へ戻す（`OrdTfListState.PageNo` は `{ get; set; }`＝Models\ViewModels\OrdTfListState.cs:52。書き込める） | 4/4 | 184（H-6） | `Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 00:23:22〜00:24:23（61 s。テスト 38 s） |
| Z-7 | 同じ場所に `return this.Redirect(Url.Action("Login", "Home"));` | 4/4 | 179（H-2。`#shipDialog` は消えて H-1 は通る） | `Locator expected to be visible／Error: element(s) not found`（時間切れの形。1 ケース 約 8 s） | 00:24:41〜00:25:41（60 s。約 37 s） |
| Z-8 | C:256 の代入を `errors.Add(r.Text);` に | 4/4 | 182（H-4。種類） | 確定：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 受注 ID n の出荷情報を更新しました。]`。取消：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 受注 ID n の出荷を取り消しました。]` | 00:25:57〜00:26:57（60 s） |
| Z-S1'＋Z-S2' | C `ShipSave`・`ShipCancel` の `pv` 生成の直後に、`return this.ShipDone(from, id, <同じ完了の文言>);`（B層を呼ばない。**P層だけ。B層は壊していない**） | 4/4（確定 2・取消 2 が別々に） | `OrdTfShipScreenTests.cs:2158`（`AssertKeptCommittedAfter` の在庫の `Assert`＝H-19'）← `ListPageReturn.cs:188`（`afterDisplay`）。H-1〜H-9 は通った | 確定 `Expected: 9／But was: 10`・取消 `Expected: 11／But was: 10` | 00:27:16〜00:27:57（41 s。テスト 18 s） |
| W-1 | C:362 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 4/4 | 184（H-6） | `expected text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 00:28:15〜00:29:14（59 s） |
| W-4 | C:362 の次に `model.TotalCount += 1;` | 4/4 | 185（H-7） | `expected text '全 24 件'／But was: '全 25 件'` | 00:29:42〜00:30:42（60 s。テスト 38 s） |
| W-5 | C:362 の次に `model.Rows.RemoveAt(0);` | 4/4 | 50（`ExpectListAsync` の件数）←186（H-8） | `expected count '4'／But was: '3'` | 00:30:55〜00:31:55（61 s） |
| W-6 | C:343 `model.CustomerID = st.CustomerID;` をコメントに | 4/4 | 183（H-5） | `expected value '<K>'／But was: ''` | 00:32:10〜00:33:10（60 s） |
| W-7 | V:173 `value="@Model.PageNo"` → `value="@(Model.PageNo + 1)"` | 4/4 | 187（H-9） | `expected value '2'／But was: '3'` | 00:33:22〜00:34:21（59 s） |
| W-17 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V:82（`#messageArea`）の直前に、印があるときだけ `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（**コードのブロックの中なので `@` を付けない**） | 4/4（**落とせた**。「落とせない」の申告は不要） | 180（H-3） | `expected count '0'／But was: '1'` | 00:36:29〜00:37:29（60 s）。**最初の試行**（00:34:34〜00:35:27）は V に `@if` と書いたため Razor のコンパイルエラー（「`@` 文字の後に予期しない `if` キーワードがあります」。開発用エラー画面）で、4 ケースとも `OpenKeptSecondPageAsync` の `#CustomerID`（150）で落ちた＝**この試行は無効**（12.1 (5) の注意を、段 2 で自分が破った）。直して再実行したのが上の結果 |
| W-2＋W-3 | C `Back`：`ExecuteSearch` の後に `model.PPageNo = st.PageNo + 1;`（hidden も Session も 3。42 回目と同じ 1 行にまとめた） | 4/4（前へ 2・復帰 2） | 前へ：193（H-10）／復帰：205（H-14） | 前へ：`expected text '1 / 2 ページ'／But was: '2 / 2 ページ'`。復帰：`expected text '2 / 3 ページ'／But was: '3 / 3 ページ'` | 00:37:44〜00:38:46（62 s。テスト 40 s） |
| W-8＋W-10 | C `Move`（:160）：`RetainPage` の前に `if (dir == "prev") model.TotalCount += 1;`。`Back`：Session のカウンタ（`BackCnt`）が 2 以上のとき `model.TotalCount += 1;` | 4/4 | 前へ：194（H-11）／復帰：206（H-15） | 前へ：`expected text '全 24 件'／But was: '全 25 件'`。復帰：`expected text '全 44 件'／But was: '全 45 件'` | 00:39:01〜00:40:04（63 s） |
| W-9＋W-11 | 同じ場所に `model.Rows.RemoveAt(0);`（`prev`／`BackCnt` ≥ 2） | 4/4 | 前へ：50←195（H-12）／復帰：50←207（H-16） | `expected count '20'／But was: '19'` | 00:40:17〜00:41:18（61 s） |
| W-12 | C `Back`：`BackCnt` ≥ 2 のとき `ViewBag.StalePageNo = true;`。V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` | **2/4**（復帰 2。前へ 2 は合格） | 208（H-17） | `expected value '2'／But was: '3'` | 00:41:31〜00:42:23（52 s） |
| W-13 | C `Back`：読んだ `error` を Session の別のキー（`StaleErr`）にも書き、TempData が空のときそこから補う。`Move`（`RetainPage` の前）も同じキーから足す | 4/4 | 前へ：196（H-13）／復帰：209（H-18） | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。` | 00:42:38〜00:43:40（62 s） |
| W-18 | J:41 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }`（**成功の道でも `handle` が `ShipDone` の redirect を移さないので、`#shipDialog` が残る＝推定どおり**） | 4/4 | 178（H-1） | `Locator expected to be hidden／unexpected value "visible"`（時間切れの形。1 ケース 7〜13 s） | 00:43:53〜00:44:50（58 s） |
| W-23 | J:95 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {` | **2/4**（取消 2。確定 2 は合格） | 188（`afterDisplay` の `dialogs`＝H-21） | `Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }))／Expected is <System.String[1]>, actual is <System.Collections.Generic.List`1[System.String]> with 0 elements／Values differ at index [0]` | 00:45:02〜00:45:44（42 s） |

**読む先・仕掛けの確かめ（V-R1〜V-R4。12.3。Red の段）**：テストの側の一時の変更（`AssertKeptCommittedAfter` に一時の引数 `stockDelta`・`countDelta` を足し、呼び出しで当てる。RK-2「前へ」の仕掛けの呼び出しを `check != "前へ"` に、RK-1「前へ」の押す前に `DeleteOrder` を足す。戻した）。**4 つの変更を別のケースに当てて、1 回の組み立て・1 回の流し（4 件）**。00:46:23〜00:47:08（所要 44 s。テスト 30 s）。

| # | 一時の変更を当てたケース | 結果 |
| --- | --- | --- |
| V-R1 | RK-1「復帰」：確定の在庫の期待 9 → 10 | 落ちた：`ListPageReturn.cs:188`（`afterDisplay`）の `Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo((cancel ? 11 : 9) + stockDelta))／Expected: 10／But was: 9`（`GetUnitsInStock(p)` が、テストの作った P を読んでいる） |
| V-R2 | RK-2「前へ」：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す | 落ちた：`ListPageReturn.cs:179`（H-2）`Locator expected to be visible／Error: element(s) not found`（受注が消えず、`Detail` が成功して詳細に留まる。仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っている） |
| V-R3 | RK-1「前へ」：押す前に `TestData.DeleteOrder(target)`（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 落ちた：`ListPageReturn.cs:182`（H-4）`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 344880 の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`（42 回目の道と入り方が違うことを、完了の行が見分ける） |
| V-R4 | RK-2「復帰」：`CountOrdersOfCustomer(d.K)` の期待 24 → 25 | 落ちた：`ListPageReturn.cs:188`（`afterDisplay`）`Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(24 + countDelta))／Expected: 25／But was: 24`（H-20。在庫の確かめは通ってから） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**H-19'（在庫）は P層だけで落とせた**（Z-S1'・Z-S2'。B層の変更は要らなかった）。**壊し方が手前の前提（開く画面・件数）で先に落ちたものは、無効にした W-17 の最初の試行（Razor の誤り）だけ**。2 分を超えた流しは無い。
- 壊し方の増えた回数：実際の流しは R1〜R20 のうち W-18・W-23 を含む 20 回（Z-3＋Z-4・Z-S1'＋Z-S2'・W-2＋3・8＋10・9＋11 をまとめた）＋ W-17 の無効な 1 回＋V-R の 1 回＝**22 回**。12.4 の見込み（22 回）と同じ。1 回の壁は約 1 分（起動を含む）。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`7ca024172f07f4ea5df9097fa23d448d`・`03f71758aff65e00cb21f98272557255`・`ed8a42cc5a9a7680dc90bcf74ca1df43`）。更新時刻を今にして組み直した（`BUILD_EXIT=0 errors=0`）。テストのファイルは、V-R の一時の変更の前の版（`md5` `be89e45a78957e0e8b8e0ec8afd94113`）に戻し、`stockDelta`・`countDelta` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `OrdTfShipScreenTests.cs` だけ（P層・`Shared\` は無変更）。
- `OrdTfShipScreenTests` を 5 回に分けて流した（`--list-tests --filter` で数えて 34＋25＋20＋16＋12＝107＝クラスの全体。名前の和集合も 107 で、漏れ・重なり無し）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_`かつ `Name!~保持したページが残っていたら` | 34 | 合格 34 | 00:48:11〜00:50:17（2 m 6 s。テスト 1 m 44 s） |
| B | `取消_`・`一覧_`・`詳細_`・`出荷_` かつ `Name!~確定_`・`Name!~保持したページが残っていたら` | 25 | 合格 25 | 00:50:27〜00:51:58（1 m 31 s。テスト 1 m 17 s） |
| C | `閉じる_`かつ `Name!~確定_` | 20 | 合格 20 | 00:52:07〜00:53:17（1 m 10 s。テスト 56 s） |
| D | `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 16 | 合格 16 | 00:53:28〜00:54:25（57 s。テスト 43 s） |
| E | `Name~保持したページが残っていたら`（42 回目の 8＋足した 4） | 12 | 合格 12 | 00:54:34〜00:55:36（62 s。テスト 48 s） |

- 起動の前の確かめ（各回の前。別のコマンド）：テストのプロセス（iisexpress・testhost・vstest・node・dotnet・msbuild）0・外の E2E 0・物理メモリの空き 約 6.4 GB。各回の後に外の E2E の `CreationDate` を流しの範囲と比べ、途中に始まったものは 0。揺れ：0。
- 件数（`scripts/db-counts.ps1`）：始め（00:15）・終わり（00:56）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **Z-2 の置き換えの箇所**：C:253 の文が `Edit`（:651）にも同じ形であり（2 か所一致）、`foreach` の前の `errors.Clear();` にした（12.2 の行を直した）。
2. **Z-S1'・Z-S2' の位置**：`pv` 生成の直後（12.2 の行を直した）。到達しないコードの警告は出たが、組み立ては通った。
3. **W-17 の最初の試行は無効**（V に `@if` を書いて Razor のコンパイルエラー）。12.1 (5) に書いた注意を段 2 の最初の組み立てで破った。結果は上のとおり、`@` を外して再実行した値を採った。
4. 壊す回の整形スクリプトの最初の版は、日本語のパターンが文字化けして何も拾えなかった（スクリプトの文字コード）。ログのファイルから読み直した（流しは無効にしていない）。
5. 壊す回の C のファイルの改行は CRLF（一時の変更は 1 行内の置き換えにして、改行は変えなかった）。
