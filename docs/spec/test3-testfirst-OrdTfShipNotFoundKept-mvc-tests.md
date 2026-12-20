# テスト仕様：出荷ダイアログの確定・取消の ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-52・28・51）・ケース 1 OrdTfShipNotFoundKept（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`06`・`19`・`23`・`28`・`51`・`52`・`55`・`91`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipNotFoundKept.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は「写し元との違い」で 1 件ずつ突き合わせた）：40 回目 [OrdTfNotFoundPage のケース 1](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)（ページが無くなる形の作り方・壊す確かめ）・41 回目 [OrdTfPageReturn のケース 1](./test3-testfirst-OrdTfPageReturn-mvc-tests.md)（共通の補助 `ListPageReturn.cs`・壊す確かめの落ち方の実測）。決定のレポート：[test3-testfirst-OrdTfShipNotFoundKept-decisions.md](./test3-testfirst-OrdTfShipNotFoundKept-decisions.md)（司令役が書く）。

対象：出荷ダイアログの確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が `ERR-NOTFOUND` になって一覧へ戻るとき（`DEC-ORD-52`）、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2）を、**一覧から開いた・詳細から開いたの 4 つの道**で確かめる。ケース 1 の `OrdTfShipScreenTests` に足す。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、上の 4 つ以外の道（例：成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形）。

> **この回の根拠の ID**：`EV-ORD-402`（手順 3）・`403`（手順 3）・`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4・F-5、決定記録（`DEC-ORD-52`（戻り先）・`28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態）・`19`・`04`（保持する条件）・`111`（ページが無くなる形。**この回の対象外の形の対**）・`DEC-CMN-08`（ページ番号の表示）・`DEC-CMN-17`（知らせを次の操作に残さない）、規約「同時に当たるメッセージ」）。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（保持ページ番号を「前へ」「復帰」でも確かめる・補助を足す場所）は 5・8 章に書いた。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` に 4 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）と、共通の補助 `ListPageReturn.cs` に**足すだけ**の 3 つのメソッド（8 章。既存のメソッドは 1 行も変えない）。
- **P層・B層・SQL・`Shared\`・JS・CSS は変えない**。段 1 で `Controllers\OrdTfController.cs`（`ShipSave`〔:462〕・`ShipCancel`〔:523〕・`ShipNotFound`〔:579〕・`Back`〔:331〕）・`Scripts\app\ordtf-ship.js`（`handle`〔:36〜45〕・確認〔:95〕）・`Views\OrdTf\Index.cshtml` を読み、確定・取消の `ERR-NOTFOUND` が `ShipNotFound`（`TempData[TempError]` を積み、`Url.Action("Back")` への redirect の JSON を返す）→ script が移る → `Back`（保持した一覧状態〔Session〕で再検索）を通ると確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Back`・`ShipNotFound`）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注 25 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 5）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 5（`ids[4]`）**＝テストが作った行。「復帰」で足す受注 20 件は `data.NewOrder` で作る（後片付けは `data`）。確定・取消は `Products.UnitsInStock` を書き換えうるので、テストが作った P で行う。取消の対象は出荷済（`TestData.SetShippedDate(ids[4], Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。段 1 の始め 2026-12-20 に取った値は同じ）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧 `#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細 `#orderId`・`#btnShip`・`#btnBack`。出荷ダイアログ `#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipMain1`（確定）・`#shipMain2`（取消）。
- `ERR-NOTFOUND` のメッセージ：`対象のデータは存在しません。`（`OrdTfShipScreenTests` の `MsgNotFound`）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。テストは承認する）。
- **「ページが残る」の盤面**：K の受注 25 件（ページの大きさ 20。1 ページ目 = i = 25〜6、**2 ページ目 = i = 5〜1 の 5 行**）。「次へ」で「2 / 2 ページ」・「全 25 件」にして、2 ページ目の先頭（i = 5）の出荷ダイアログを開き、確定・取消の**前に** i = 5 を消す。消した後は総件数 24・2 ページ（1 ページ目 = i = 25〜6、2 ページ目 = i = 4〜1 の 4 行）で、**保持した 2 ページ目は残る**。表示の 2 ケース（`表示_消された受注は一覧へERR_NOTFOUND_一覧から`・同 `_詳細から`）と同じく、25 件・2 ページ目・対象は 2 ページ目の先頭。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-20。`verify` の `7ab690b`）

代行役の表（対象の仕様）と**同じ**だった（違う箇所は無い。確かめたメソッドの名前を添える）：

| 道 | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（40 回目。41 件・3 ページ目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| 表示 × 一覧から | ある：`表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目。`:564`） | ある：`表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（前へ・復帰） | — |
| 表示 × 詳細から | ある：`表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から`（`:587`） | ある：`表示_詳細からERR_NOTFOUND…`（前へ・復帰） | — |
| **確定 × 一覧から** | **無い** | ある：`確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` | ある：`確定_消されていたら一覧へERR_NOTFOUND`（`:977`。K の受注は `NewEs` の 1 件と o2 の 2 件で、**1 ページ**。`#CustomerID` と `全 1 件` を見るだけで、ページの保持は見ない） |
| **確定 × 詳細から** | **無い** | ある：`確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` | **無い**（`grep` で確かめた。詳細から開いた確定の ERR-NOTFOUND は、無くなる形と、成功の後の詳細の再読み込み〔`確定_詳細の再読み込みのERR_NOTFOUND…`・`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`＝成功の後〕だけ） |
| **取消 × 一覧から** | **無い** | ある：`取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` | ある：`取消_消されていたら一覧へERR_NOTFOUND`（`:1247`） |
| **取消 × 詳細から** | **無い** | ある：`取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` | **無い**（同上） |

- 表は**対象の仕様と同じ**。4 つの道のすべてで、保持したページが残る形が無い。**足すのは 4 つの道すべて**。
- 「1 ページ・全 1 件」の形（`確定_消されていたら…`・`取消_消されていたら…`）は、ページを保持していることを確かめていない（1 ページしか無いので、保持しても既定でも同じ表示）。これは変えない（足すだけ）。
- 詳細から開いた形の 1 ページの形が無いのは、**足さない**（ページを保持していることを確かめない形で、この回の目的と別。範囲の表の「1 ページ・全 1 件の形」の列は埋めない）。

## 3. 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-402 手順 3・EV-ORD-403 手順 3 | 更新用に取得した行が 0 件なら、ロールバックし、`Orders` に当該 `OrderID` が存在すれば `ERR-CONFLICT`、存在しなければ `ERR-NOTFOUND` | 当たる | KP-1〜KP-4（受注が消えた確定・取消） |
| EV-ORD-402・403 エラーハンドリング（`ERR-NOTFOUND`） | 確定・取消のエラーに `ERR-NOTFOUND` がある | 当たる | KP-1〜KP-4 |
| EV-ORD-108・205 | 出荷ダイアログを開く（一覧の B04・詳細の B03）。`EV-ORD-401` に委ねる。108 手順 2：閉じた後に `EV-ORD-102` と同じ条件で再検索（F-5） | 当たる（入口） | 108＝KP-1・KP-3、205＝KP-2・KP-4 |
| 共通仕様 7 節 `ERR-NOTFOUND` | 当該モジュールの一覧画面へ戻る | 当たる | KP-1〜KP-4 |
| **DEC-ORD-52** | 確定・取消が `ERR-NOTFOUND` なら**ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す**（元画面が一覧なら DEC-ORD-51 の状態で再読み込み、詳細なら保持された一覧状態の一覧へ遷移）。エラーは一覧のメッセージ領域に「対象のデータは存在しません。」 | 当たる（期待の主な根拠） | KP-1〜KP-4（ダイアログが閉じる・詳細でなく一覧・エラー 1 行） |
| **DEC-ORD-28** | `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態（条件・ページ・並べ替え）で戻る | 当たる | KP-1〜KP-4（`#CustomerID`・2 ページ目・`#pageNo`） |
| DEC-ORD-51 | ダイアログを閉じた後（`ERR-NOTFOUND` を含む）の再検索は、保持された一覧状態で行う。ページが無くなっていれば最終ページ（DEC-ORD-23） | 当たる（残る形は「ページが無くなっていない」側） | KP-1〜KP-4 |
| DEC-ORD-04・19 | 保持する条件は最後に実行した検索の条件・ページ | 当たる（保持の根拠） | KP-1〜KP-4（「前へ」「復帰」） |
| DEC-ORD-06・23 | ページが無くなっていれば最終ページ・保持しているページ番号も最終ページ | **この回は「無くならない」形**（41 件の最終ページの形は 40 回目が確かめた）。ただし**ページ番号は保持したページ（2）のまま**という確かめの理由の参考（食い違わない） | KP-1〜KP-4 の `#pageNo`・「前へ」「復帰」 |
| DEC-ORD-111 | 出荷ダイアログの `ERR-NOTFOUND` で保持したページが**無くなっていたら**最終ページ | 当たらない（この回は残る形）。残る形と無くなる形で、同じ道の戻りを分けて確かめる位置づけの参考 | — |
| DEC-ORD-112 | 受注が消された後に検証の違反になる入力で押したときの先後は定めない | 当たらない（入力は有効：出荷日 2198-05-01 は受注日 2198/01/06 以降・送料は変えない。**違反になる入力を使わない**） | — |
| DEC-ORD-91 | 確定・取消が**成功した後**、呼び出し元の再読み込みで受注が消えたときの完了の知らせも出す | 当たらない（この回の確定・取消そのものが `ERR-NOTFOUND`。成功しない。**完了の知らせは出ない**） | — |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たらない（完了の知らせは出ない。エラー 1 行だけ） | — |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | KP-1〜KP-4 |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作（ページ移動・詳細からの復帰）の後に残さない | 当たる | 「前へ」「復帰」の後に `#messageArea` が空 |
| DEC-CMN-20・21 | 詳細の知らせを次の操作の後に残さない | 当たらない（戻り先は一覧） | — |
| 規約「同時に当たるメッセージ」 | 同時に当たるメッセージをすべて出す | 当たる（`ERR-NOTFOUND` だけ。完了の知らせ・0 件の知らせ・ほかのエラーは同時に当たらない。**領域は 1 行だけ**） | KP-1〜KP-4 の `#messageArea` |

## 4. ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`（確定だけ）・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 25, Start2198)`・`target = ids[4]`（2 ページ目の先頭。i = 5）・`data.NewDetail(target, p, 10.00m, 1, 0f)`。取消は `TestData.SetShippedDate(target, Shipped0405)`（出荷済）。
**盤面を開く**：`OpenKeptSecondPageAsync(page, k, ids)`（8 章。検索 → 「次へ」→「2 / 2 ページ」「全 25 件」・一覧 5 行 = i = 5〜1）。
**ページを残したまま受注を消す仕掛け**：ダイアログを開いた**後**・確定（取消）を押す**前**に `TestData.DeleteOrder(target)`。その直後の「状況を作れたことの確かめ」：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(24))`・`#pageInfo` が「2 / 2 ページ」のまま（ダイアログは再検索しない）。**なぜ押す前に消すか**：確定・取消の `ShipSave`・`ShipCancel` が、更新用に取得した行が 0 件になって `ERR-NOTFOUND` になる（`EV-ORD-402・403` 手順 3）道を通すため。**ダイアログを開く前に消すと、表示（`EV-ORD-401`）の `ERR-NOTFOUND` の道に入る**（表示の 2 ケースが確かめ済み。ダイアログが出ないので、`OpenRowDialogAsync` の `#shipDialog` が見えるまでの確かめで落ちる）。

**補助の呼び出し**：`ExpectKeptPageReturnAsync(page, data, k, ids, check, true, afterDisplay, ErrorRow(MsgNotFound))`（8 章）。戻った一覧の期待（共通。`dialogClosed: true`）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | `#shipDialog` が閉じている | DEC-ORD-52 |
| H-2 | `#orderList` が見える（詳細でなく一覧） | DEC-ORD-52（詳細から開いたときも一覧へ） |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| H-4 | `#messageArea` = `ErrorRow(MsgNotFound)` の **1 行だけ**（完了の情報・警告・0 件の知らせは出ない） | DEC-ORD-52・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28・51 |
| H-6 | `#pageInfo` =「2 / 2 ページ」（保持したページが残る） | DEC-ORD-28・51 |
| H-7 | `#totalCount` =「全 24 件」（1 減る） | EV-ORD-402・403 手順 3（消された）・DEC-ORD-51（再検索） |
| H-8 | 一覧 4 行 = i = 4〜1（消した受注 i = 5 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 20 行 = i = 25〜6・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | 受注を 20 件足す（総件数 44・3 ページ）→ 先頭行（画面はまだ 2 ページ目の 4 行なので i = 4）の詳細 → `#orderId` = i = 4 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 25〜6・`#pageNo` = `2`・`#messageArea` が空 | DEC-ORD-19（Session に保持したページが 2）・DEC-CMN-08・17 |

`afterDisplay`（戻った一覧の確かめ H-1〜H-9 の直後。「前へ」「復帰」の前）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-19 | `TestData.GetUnitsInStock(p)` = 10（在庫は変わらない） | EV-ORD-402 手順 3（ロールバック）・403 手順 3 |
| H-20 | `TestData.CountOrdersOfCustomer(k)` = 24・`TestData.CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（ERR-NOTFOUND）の確かめ |
| H-21 | **取消だけ**：`dialogs`（確認ダイアログの記録）= `[MsgCancelConfirm]` の 1 件（確認が出て、承認して取消が送られた） | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| KP-1 | `確定_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenKeptSecondPageAsync` → `OpenRowDialogAsync(target)`（一覧の行の `button.btn-ship`） | `FillShipAsync("2198-05-01", s, null)` → 消す → `#shipMain1` | `EV-ORD-402`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-2 | `確定_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync`（2 ページ目の先頭行の受注 ID のリンク → `#orderId` = `target`・`#btnShip` が活性）→ `#btnShip` → `#shipDialog` が見える | `FillShipAsync("2198-05-01", s, null)` → 消す → `#shipMain1` | `EV-ORD-402`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-3 | `取消_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenKeptSecondPageAsync` → `OpenRowDialogAsync(target)` → `#shipMain2` が活性 | 消す → `#shipMain2`（確認は承認） | `EV-ORD-403`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-4 | `取消_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync` → `#btnShip` → `#shipDialog` が見える → `#shipMain2` が活性 | 消す → `#shipMain2`（確認は承認） | `EV-ORD-403`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**。取消の `afterDisplay` の `dialogs` の確かめの根拠は `EV-ORD-403`（手順 1）。
- **写し元との違い（1 件ずつ突き合わせた）**：40 回目の `確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら…`（NP-3）との違い：(1) 盤面が 41 件・3 ページ目の 1 行 → **25 件・2 ページ目の先頭（5 行）**、(2) 補助が `OpenLastPageAsync`・`ExpectLastPageReturnAsync` → **`OpenKeptSecondPageAsync`・`ExpectKeptPageReturnAsync`**（期待が違う：戻りは「2 / 2 ページ」「全 24 件」・一覧 4 行・`#pageNo` = 2 で、最終ページへの寄せではない）、(3) 「前へ」は 1 ページ目（20 行 i = 25〜6）、「復帰」は 3 ページ（総件数 44）の 2 ページ目、(4) **40 回目の NP-3 は `dialogs` を見ないが、取消だけ `dialogs` の確認の 1 件を確かめる**（これは写し元に無い期待。41 回目の OP-2 が持つ）、(5) 受注の明細と商品 P を足す（在庫の確かめ H-19。40 回目は在庫を見ない）。表示の 2 ケース（`:564`・`:587`）との違い：確定・取消の POST を通すこと・保持したページの確かめ（`#pageNo`・「前へ」「復帰」）・`dialogs`。
- 件数：足すケース 8（KP-1〜KP-4 × 2）。`OrdTfShipScreenTests` は 95 → 103 ケース、E2E の全体は 380 → 388（41 回目の記録。段 2 で `--list-tests` で数える）。

## 5. 保持しているページ番号を「前へ」・「復帰」でも確かめるか（決めた：確かめる）

**決めた（実装の決定。理由）**：4 つの道すべてで、「前へ」と「復帰」の 2 ケースを作る（40・41 回目と同じ。計 8 ケース）。

- 戻った一覧の**表示**は、保持したページが残る形では「2 / 2 ページ」で、表示を見るだけでは**保持しているページ番号が 2 か、ほかの値か**が分からない（保持がどの値でも、B層の検索が総ページ数に寄せるので同じ表示になりうる：例えば保持が 3 のとき、24 件・2 ページなら 2 ページ目に寄る）。**保持は 2 つある**：画面の hidden（`PPageNo`。「前へ」「次へ」はこの値から移る）と Session の一覧状態（詳細から「戻る」・`Back` が読む値）。別々の状態なので、片方の確かめでは、もう片方の食い違いを見逃す。
  - 「前へ」：hidden が 2 → 1 ページ目に移る（保持が 3 なら 2 ページ目のまま。「2 / 2」）。**hidden が 2 であることの確かめ**。
  - 「復帰」：Session の 2 を、**受注を 20 件足して総ページ数を 3 にしてから**、詳細を経て `#btnBack`（`Back`）で戻して「2 / 3 ページ」と見る。**足さないと、総ページ数が 2 のままなので、保持が 3 でも 2 に寄って同じ表示になり、見分けられない**（41 回目の「復帰」と同じ理由。手順 R）。
- 費用は小さい（1 ケースあたり、「前へ」の 1 回の押下か、詳細を経る数手順）。**どちらも確かめない案は退けた**：表示だけでは、保持の食い違い（hidden か Session のどちらかが 2 でない形）が通ってしまう。

## 6. 道の選び方（39 回目の DEC-ORD-106 の線）

入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由（作りのファイル:行）を書く。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 一覧から | 一覧の行の `button.btn-ship` → `Ship`（from = list）→ `#shipMain1` → `ShipSave`（`OrdTfController.cs:444`。受注が無いと B層が `MsgNotFound` → `:462` の `ShipNotFound`）→ JSON の redirect（`Back`）→ `ordtf-ship.js:41` の `handle` が移る | `Back`（`:331`。保持した一覧状態で再検索） | **確かめる（KP-1）** |
| 2 | 確定 × 詳細から | 詳細の `#btnShip` → `Ship`（from = detail）→ `#shipMain1` → `ShipSave`（同じメソッド。`:462`）→ 同じ | `Back` | **確かめる（KP-2）**：サーバの `ShipNotFound`（`:579`）は `from` を見ないが、**入口が別**（開く経路・Session の一覧状態を詳細の GET を経て保つ・`ShipSave` の `from` の受け渡し〔`:444`〕）で、**`from` による分岐が将来入っても落とせる**ように代表で済ませない（12 章の W-19・W-20） |
| 3 | 取消 × 一覧から | `#shipMain2` → script の確認（`ordtf-ship.js:95`）→ `ShipCancel`（`:510`。`:523` の `ShipNotFound`）→ 同じ | `Back` | **確かめる（KP-3）**（確定と**別のメソッド・別の確認の経路**） |
| 4 | 取消 × 詳細から | 同上（from = detail） | `Back` | **確かめる（KP-4）** |
| 5 | 表示（`Ship`）の `ERR-NOTFOUND` | `Ship`（`:425`）→ `ShipNotFound` | `Back` | **作らない**（既存：`表示_消された受注は…`〔`:564`・`:587`〕。この回は確定・取消） |
| 6 | ダイアログに留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `ShipSave`・`ShipCancel` が部分ビューを返す | 一覧へ戻らない | **作らない**（範囲外。戻りが無い） |
| 7 | 閉じる・成功の後の詳細の再読み込みの `ERR-NOTFOUND` | `閉じる`（script が `data-detail-url`）・`ShipDone(from = detail)` → `Detail` | 一覧（`Detail` が `ERR-NOTFOUND` で `Back`） | **作らない**（範囲外：4 つ以外の道。成功の後の再読み込みでページが残る形は、次の回へ引き継ぐ。11 章） |

**代表で済ませたものは無い**（4 道とも別の入口で、8 ケース）。

## 7. 仕掛け（意図した道を通り、表示の ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 5）だけ**。**ダイアログが見えてから**（`OpenRowDialogAsync`・詳細からは `#shipDialog` が見えるまで）消すので、表示（`Ship`）の `ERR-NOTFOUND` に入れば、ダイアログが出ずに**前提で落ちる**（`Expect(#shipDialog).ToBeVisibleAsync`）。
2. 取消は、`#shipMain2` が活性なのを確かめてから消す（出荷済で開いたことの確かめ）。
3. 消した直後に `CountOrdersOfCustomer(k)` = 24・`#pageInfo` が「2 / 2 ページ」のまま（ダイアログは再検索しない）。**`#pageInfo` の確かめは一覧から開いた道（KP-1・KP-3）だけ。詳細から開いた道（KP-2・KP-4）は詳細の画面に `#pageInfo` が無いので、件数だけを確かめる。**
4. 戻りの `#messageArea` が**エラー 1 行だけ**（完了の情報が無い）で、成功の道（`ShipDone`）に入っていないこと。
5. 確定・取消が `ERR-NOTFOUND` で、**対象の受注に対する更新が起きていない**こと：受注が無い（`CountOrders(target)` = 0）・在庫は 10（H-19）。**H-19 は受動的**：`DeleteOrder` が明細も消すので、在庫を更新する SQL は対象の行を持たず、どの実装でも 10 のまま（落とす壊し方は B層の SQL を壊す必要があり範囲外）。**司令役の答え（範囲の取り決め）：受動の期待として残す**（11 章）。`GetUnitsInStock(p)` がテストの作った商品 P を読んでいることは V-K5 で示す。

## 8. 補助（`ListPageReturn.cs` に**足す**。既存のメソッドの振る舞いは変えない）

| 足すもの（`ListPageReturn`） | 内容 |
| --- | --- |
| `OpenKeptSecondPageAsync(IPage page, string k, List<int> ids)` | `/OrdTf` → `#CustomerID` = K → `#btnMain1` → `#btnPageNext` →「2 / 2 ページ」「全 25 件」・一覧 5 行 = i = 5〜1（`ExpectListAsync(page, Range(ids, 5, 1))`）まで。`OpenLastPageAsync` の 2 ページ目版。**削除の前に、戻りの確かめと同じ要素（`#pageInfo`・`#totalCount`・一覧の行）を読むので、読む先の確かめを兼ねる**（12 章） |
| `OpenDetailFromKeptPageAsync(IPage page, List<int> ids)` | 2 ページ目の先頭行（i = 5）の受注 ID のリンクを押して詳細を開き、`#orderId` = `ids[4]` と `#btnShip` が活性になるまで待つ（`OpenDetailFromLastPageAsync` の写し。先頭行の位置と ID だけ違う） |
| `ExpectKeptPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, bool dialogClosed, Action afterDisplay, params MsgRow[] rows)` | 4 章の H-1〜H-18（`afterDisplay` は H-9 の直後に実行。無ければ `null`）。`check` は「前へ」「復帰」以外は `Assert.Fail`。`rows` が無ければ `#messageArea` が空・あればその行（`ExpectLastPageReturnAsync` と同じ書き方）。「復帰」で足す受注 20 件は `data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j))`（後片付けは `data`） |

- **共通にするか写すか（実装の決定）**：**`ListPageReturn.cs` に足す**（クラスに写さない。対象の仕様 3）。既存の `ExpectLastPageReturnAsync` などは**呼び出し元の 5 クラスが使うので変えない**。足すだけなので、ほかの 4 クラスに影響しない（新しい名前は、どのクラスの private なメソッドとも重ならない：`grep` で確かめた）。
- **変える必要が出たら、作らずに申告する**（既存の補助の振る舞いを変えると、使う全クラスを流す）。今のところ出ていない。
- テストのクラスに足す private なメソッドは、**要るなら 1 つ**（4 つのテストに共通の確定・取消の準備〔ids の作成・対象の明細・出荷済にする〕をまとめるときだけ。名前は段 2 で決める。補助にしなくてよい）。

## 9. 作らないケースと理由

6 章の 5〜7 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形**（2 章の表で無い）：ページの保持を確かめない形。この回の目的（ページが残る形）と別なので作らない（範囲の表の対象外）。
- **ページが残る形の `表示_`（`Ship`）**：既存（`:564`・`:587`）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」の `ERR-NOTFOUND`**：未出荷からの確定を代表にする（`ShipSave` は同じ `:462` で、`displayedShipped` の別は B層に渡るだけ。`EV-ORD-402` 手順 3 は表示時点の別に依らず同じ分岐）。範囲の外。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-52`・`28`・`51`・`04`・`19`・`06`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`ERR-NOTFOUND`）から起こせた（残る形で戻る先・表示するページ・保持しているページ番号〔2〕・エラー 1 行）。`DEC-ORD-52` は「ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す」と決めており、**残る形の戻りを分けて書いた決定は無い**が、`DEC-ORD-28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態）が、ページが無くならないときは**保持したページのまま**になることをそのまま決めている（無くなったときだけ `DEC-ORD-23`・`111` で最終ページ）。

## 11. 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **問い（レビュー役の指摘を受けて書き直した）**：H-19（在庫は 10 のまま）は、範囲の「直す範囲」2 が求める期待だが、`TestData.DeleteOrder` が `[Order Details]` を消してから `Orders` を消す（`TestData.cs:210〜214`）ので、受注が無くなれば在庫を動かす元の行がどの実装にも残らず、**どの実装でも通る期待**になる（落とす壊し方は B層の SQL を壊す必要があり範囲外）。受動の期待として残すか、外すか。既存の `確定_消されていたら一覧へERR_NOTFOUND`（`:977`）の在庫の確かめも同じ形。
  - **司令役の答え（範囲の取り決め。仕様の決定ではない）：受動の期待として残す**。理由：範囲の「直す範囲」2 が求める期待で、41 回目にも「落とせない期待」として記録した同じ形。残すので、`GetUnitsInStock(p)` が**テストの作った商品 P を読んでいる**ことを、テスト側の一時の確かめ V-K5（12.3）で示す。
- **H-4 の行（エラー 1 行）以外の知らせが出ないこと**（完了の情報・0 件の知らせ）は、H-4 の「1 行だけ」で確かめる（`MessageRows` が行の数・種類を確かめる）。
- **範囲外で見つけたもの**（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）：
  - **詳細から開いた確定・取消の `ERR-NOTFOUND` の「1 ページ・全 1 件」の形が無い**（2 章）。ページを保持していることを確かめない形で、この回の目的の外。
  - **成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形**（範囲外に例示された道）：既存は無くなる形（`確定_詳細の再読み込みのERR_NOTFOUND…`・`取消_詳細の再読み込みのERR_NOTFOUND…`）だけ。残る形は無い。
  - **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。ShipNotFound の戻りも `Back` を通り、既存の `一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` が確かめている。決定のレポートに司令役が記録する）。
  - **範囲の表に無い補助の写し**（`ExpectPageAsync`・`ClickOrderIdAsync` など）は、今回も変えない。
  - **`ShipNotFound`（`:579`）は `from` を見ない**：`from = list`・`detail` の戻りが同じ `Back` になるのは、作りでそう決まっているため（`DEC-ORD-52`・`28`）。これは申告であって問題ではない（6 章の 2）。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **KP-1〜KP-4 の 8 ケースは、最初から通る見込み**（`OrdTfController.cs` を読んで、6 章のとおり、確定・取消の `ERR-NOTFOUND` が `Back` を通ると確かめた）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりを次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenKeptSecondPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らないので前提で先に落ちない）。(2) 知らせが次の操作で消えることの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（W-13）。(3) 「復帰」の 2 回目以降の `Back` だけ壊す形は、`Back` の呼び出し回数（Session のカウンタ）で分ける（W-10〜W-12）。(4) 時間切れで落ちる壊し方（W-16・W-18）は 1 ケース約 8〜9 秒で、8 ケースでも約 75 秒。(5) V に Razor を書くときは、コードのブロックの中に `@` を付けない（41 回目の実測）。

### 12.2 期待 → それを落とす壊し方

壊すのは `Controllers\OrdTfController.cs`（C）・`Scripts\app\ordtf-ship.js`（J）・`Views\OrdTf\Index.cshtml`（V）を一時的に。行番号は HEAD（`7ab690b`）のもの（3 ファイルは 41 回目から変わっていない）。壊す前後で `md5`。戻したファイルは更新時刻を今にして組み直し、組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す。**J・V は組み立てを待たずに効く**が、C を壊す回は `MSBuild MVC_Sample.csproj` で組み直す。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| W-1 | C:362 の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 8 ケース全部が H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| W-2 | C:363 の `SaveState(model)` の後に `model.PPageNo = st.PageNo + 1;`（hidden だけ 3） | 「前へ」4 ケースが H-10：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」4 ケースは通る |
| W-3 | C:363 の前に `model.PPageNo = st.PageNo + 1;`・`SaveState(model)` の後に `model.PPageNo = st.PageNo;`（Session にだけ 3） | 「復帰」4 ケースが H-14：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」4 ケースは通る（**「復帰」が受注を足す理由の確かめ**） |
| W-4 | C:362 の次に `model.TotalCount += 1;` | 8 ケースが H-7：`expected '全 24 件'／But was: '全 25 件'` |
| W-5 | C:362 の次に `model.Rows.RemoveAt(0);` | 8 ケースが H-8（一覧の行）：`expected to have count '4'／But was: '3'` |
| W-6 | C:343 `model.CustomerID = st.CustomerID;` をコメントに | 8 ケースが H-5：`expected value '<K>'／But was: ''`（H-4 を通ってから） |
| W-7 | V:173 `value="@Model.PageNo"` → `value="@(Model.PageNo + 1)"` | 8 ケースが H-9：`expected '2'／But was: '3'` |
| W-8 | C `Move`（`RetainPage` の後。:160）に `if (dir == "prev") model.TotalCount += 1;` | 「前へ」4 ケースが H-11：`expected '全 24 件'／But was: '全 25 件'`。「復帰」は通る |
| W-9 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 「前へ」4 ケースが H-12（一覧の行）：`expected count '20'／But was: '19'` |
| W-10 | C `Back`：Session のカウンタが 2 以上（2 回目以降の `Back`）のとき、`ExecuteSearch` の直後に `model.TotalCount += 1;` | 「復帰」4 ケースが H-15：`expected '全 44 件'／But was: '全 45 件'`。1 回目の `Back` と「前へ」は通る |
| W-11 | 同じ条件で `model.Rows.RemoveAt(0);` | 「復帰」4 ケースが H-16（一覧の行）：`expected count '20'／But was: '19'` |
| W-12 | 同じ条件で `ViewBag.StalePageNo = true;`、V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` | 「復帰」4 ケースが H-17：`expected '2'／But was: '3'` |
| W-13 | C `Back`：読んだ `error`・`info` を Session の別のキー（`OrdTfStaleErr`）にも書き、TempData が空のときそこから `model.ErrorMessages` に補う。`Move`（`RetainPage` の後）も同じキーから足す（キーは消さない） | 8 ケースが「前へ」の後の H-13（`期待 0／実際 1：[(text-danger) 対象のデータは存在しません。]`）か、「復帰」の後の H-18 |
| W-14 | C:581 `ShipNotFound` の `TempData[TempError] = message;` をコメントに | 8 ケースが H-4：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| W-15 | C:581 の `TempData[TempError]` → `TempData[TempInfo]`（エラーを情報として運ぶ。「種類」の確かめ） | 8 ケースが H-4：`種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]` |
| W-16 | C:582 `ShipNotFound` の `Url.Action("Back")` → `Url.Action("Login", "Home")`（戻り先が一覧でない画面） | 8 ケースが H-2 `#orderList` が見える（`Locator expected to be visible`。時間切れの形。`#shipDialog` は消えて H-1 は通る） |
| W-17 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V の **`#orderList`（:131）より前**（`#messageArea`〔:82〕の直前）に、印があるときだけ空の `<span id="orderId"></span>`（コードのブロックの中なので `@` を付けない） | 8 ケースが H-3：`expected 0／But was: '1'`（41 回目の S-20 で、ダイアログを開いたまま `window.location.href` で移る道でも落ちた。落ちなければ「落とせない」と申告） |
| W-18 | J:41 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 8 ケースが H-1 `#shipDialog` が閉じる：`unexpected value "visible"`（時間切れの形） |
| W-19 | C:462（`ShipSave` の `ShipNotFound` の呼び出し）の前に `if (from == "list") return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);`（一覧起点の確定が、エラーを積まずに戻る） | KP-1 の 2 ケースが H-4：`行の数が違う（期待 1／実際 0）`。ほかは通る |
| W-20 | C:462 の前に `if (from == "detail") { TempData[TempError] = rv.ErrorMessage; return Json(new { redirect = Url.Action("Index") }, JsonRequestBehavior.AllowGet); }`（詳細起点の確定が、保持した一覧状態を使わない `Index` へ戻る。`Index` は `TempData` を読まない） | KP-2 の 2 ケースが H-4（`Index` はエラーを出さない）。ほかは通る |
| W-21 | C:523（`ShipCancel`）の前に W-19 と同じ `from == "list"` の分岐 | KP-3 の 2 ケースが H-4。ほかは通る |
| W-22 | C:523 の前に W-20 と同じ `from == "detail"` の分岐 | KP-4 の 2 ケースが H-4。ほかは通る |
| W-23 | J:95 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {`（確認を出さずに取消を送る） | KP-3・KP-4 の 4 ケースが H-21：`Expected: <MsgCancelConfirm の 1 件>／But was: <空>`（`afterDisplay`。表示の確かめを通ってから） |

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 `#shipDialog` が閉じる | W-18 |
| H-2 `#orderList` が見える | W-16 |
| H-3 `#orderId` が 0 件 | W-17（通るなら「落とせない」と申告） |
| H-4 `#messageArea` = エラー 1 行（有無・種類） | W-14・W-15（入口ごとは W-19〜W-22） |
| H-5 `#CustomerID` = K | W-6 |
| H-6 `#pageInfo` =「2 / 2 ページ」 | W-1 |
| H-7 `#totalCount` =「全 24 件」 | W-4 |
| H-8 一覧 4 行 | W-5 |
| H-9 `#pageNo` = `2` | W-7 |
| 「前へ」H-10〜13（`#pageInfo`・`#totalCount`・一覧 20 行・`#messageArea` が空） | W-2・W-8・W-9・W-13 |
| 「復帰」H-14〜18（`#pageInfo`・`#totalCount`・一覧 20 行・`#pageNo`・`#messageArea` が空） | W-3・W-10・W-11・W-12・W-13 |
| H-19 在庫 = 10 | **アプリを壊して落とす方法は無い**（受動の期待として残す。司令役の答え。7 章の 5・11 章）。読む先（テストの作った P）は V-K5（テスト側）で落とす |
| H-20 K の受注 24 件・`CountOrders(target)` = 0 | V-K3（テスト側。読む先の確かめ） |
| H-21 取消の確認 1 件 | W-23 |
| 4 つの入口（KP-1〜KP-4） | W-19〜W-22 |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。Web は組み直さない。既存の画面を使う）

**補助（`ListPageReturn.cs` に足したもの）が、意図した先を読んでいること**（`#messageArea`・`#orderId` は詳細・編集・帳票・一覧に同名があり、`#shipDialog` は重なる別の窓）を、Red の段で確かめる。Red では新しいケースが最初の手順で落ちるのではなく、作りが合っていれば最初から通るので、**読み違いが「通る」に隠れる**。そこで、**既存の画面（一覧の `Back`）に対して補助を直接呼ぶ一時のテスト**を使い、読む先が正しいこと（通る：陽性の対照）と、読む先を間違えると落ちること（陰性の対照）を示す。**1 回の組み立て・1 回の流しにまとめる**：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-K1 | 一時のテスト（25 件・2 ページ目を開く → 対象 i = 5 を消す → `page.GotoAsync("/OrdTf/Back")`＝既存の復帰の道）の末尾で、`ExpectKeptPageReturnAsync(page, data, k, ids, check, false, null)`（`rows` なし。`dialogClosed: false`）を「前へ」「復帰」の 2 ケースで呼ぶ | **2 ケースとも通る**。`Back` の GET は保持した一覧状態（2 ページ目）で再検索し、知らせは出ない（`TempData` が空）ので、補助が **一覧の `#pageInfo`・`#totalCount`・一覧の行・`#pageNo`・`#messageArea` を正しく読んでいること**・「前へ」「復帰」の分岐が正しい値を期待していること（1 / 2・2 / 3・全 44 件）を示す |
| V-K2 | V-K1 と同じで、`rows` に `ErrorRow(MsgNotFound)` を渡す | **2 ケースとも H-4 で落ちる**：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。`#messageArea` を一覧の領域として正しく読んでいる（ほかの画面の同名の領域を読んでいない）ことを示す |
| V-K3 | KP-1 の本体（「前へ」）の `afterDisplay` の `CountOrdersOfCustomer(k)` の期待を 24 → 25 に | `Expected: 25／But was: 24`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる）。`afterDisplay` が H-9 の直後に実行されること・意図した盤面の確かめ（H-20）を示す |
| V-K4 | KP-1 の本体：`OpenRowDialogAsync(target)` の**前**に `TestData.DeleteOrder(target);`（表示の `ERR-NOTFOUND` の道へ） | 前提の `#shipDialog` が見えるで落ちる（`OpenRowDialogAsync` の `Expect(#shipDialog).ToBeVisibleAsync`。ダイアログが出ない）。**意図した道（確定・取消の `ERR-NOTFOUND`）に入ったことを、操作の前の確かめが見分ける**ことを示す |
| V-K5 | KP-3 の本体（「前へ」）の `afterDisplay` の H-19 の期待を 10 → 9 に（`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す。H-19 は受動の期待なので、アプリを壊しては落とせない） | `Expected: 9／But was: 10`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる）。V-K3（KP-1 の H-20）とは別のケースに当て、`Assert` は最初の失敗で止まるので、同じ流しにまとめてよい |

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足したテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない）。`ListPageReturn.cs` に足しただけなので、ほかのクラスは影響しない（既存のメソッドは変えない）。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 41 回目の B.10.4 と同じ。
- **足した 8 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~保持したページが残っていたら`（件数は `--list-tests --filter` で数える。8 の見込み）。1 回（約 1 分 30 秒）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 95 ケース＋足した 8 ＝ 103）：`--filter` で 1 回 2 分ほどに分ける。分け方（件数は `--list-tests --filter` で数え、合計が全体と一致することを確かめる。**`Name~` は部分一致なので、重ならない書き方に**する）：1＝`確定_`かつ `Name!~保持したページが残っていたら`（34）／2＝`取消_`・`一覧_`・`詳細_`・`出荷_` かつ `Name!~確定_` かつ `Name!~保持したページが残っていたら`（25）／3＝`閉じる_`かつ `Name!~確定_`（20）／4＝`表示_`（16）／5＝足した 8（`Name~保持したページが残っていたら`）。**34＋25＋20＋16＋8＝103**（段 2 で数える）。
- **壊す確かめの流しの分け方**：1 回の流しは**足した 8 ケース**（`Name~保持したページが残っていたら`）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順。41 回目の実測：6 ケース全部が落ちる壊し方で約 50〜55 秒、うち起動を含む）。**8 ケース全部が落ちる壊し方で約 75〜90 秒**、一部だけが落ちる壊し方はそれより短い。**時間切れで落ちる壊し方**（W-16・W-18：`#orderList` が見えない・ダイアログが閉じない）は 8 ケースとも 1 ケースが `Expect` の待ちの上限（5 秒）だけかかり、約 8〜10 秒 × 8＝約 80 秒＋起動で、**2 分未満に収まる見込み**。段 2 の最初の流しで時間切れの形が 2 分を超えたら、`--filter` で確定（KP-1・KP-2）と取消（KP-3・KP-4）の 2 回に分ける。
  - **組み立て（Web）と流し**：S・N 系（W-1〜W-23）を、影響するケースが重ならない（または同じ入口の違う行の）ものを同じ組み立てにまとめて **17 回**、テスト側の一時の変更（12.3）**1 回**＝**18 回の流し**（組み立ては J・V だけの回が約 6 回で組み直し不要、C を壊す回は組み直し）。
    - R1＝W-1／R2＝W-4／R3＝W-5／R4＝W-6／R5＝W-7／R6＝W-17／R7＝W-2＋W-3（前へ 4 と復帰 4 で落ちるケースが重ならない）／R8＝W-8＋W-10／R9＝W-9＋W-11／R10＝W-12／R11＝W-13／R12＝W-14／R13＝W-15／R14＝W-16／R15＝W-18／R16＝W-19＋W-20＋W-21＋W-22（入口ごとに別のケースが落ちる）／R17＝W-23／R18＝12.3 の V-K1〜V-K5（テストの側。Web は組み直さない）。
  - 壊す確かめ全体で約 40〜45 分の見込み（組み立て約 1 分＋流し約 1〜1.5 分 × 18。41 回目の壊す確かめ 約 25 件分より少し短い）。**1 回の流しは 2 分未満**。
  - 戻した後：壊した 3 ファイル（C・J・V）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 8 ケース＋触った既存のケース（`確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする`・`取消_消されていたら一覧へERR_NOTFOUND`・`確定_消されていたら一覧へERR_NOTFOUND` など、壊し方が通る既存のケース）を流し直す。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（始めの値のとおり：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：保持ページ番号を「前へ」「復帰」の両方で確かめる（5 章）・補助は `ListPageReturn.cs` に足す（8 章）・4 つの道すべてを別のケースにする（6 章）。
- **アプリを壊して落とす方法が無い期待が 1 つ**ある：H-19（在庫が変わらない）。受動の期待として残す（司令役の答え。11 章）。読む先は V-K5（12.3）で確かめる。
- 補助（`ListPageReturn.cs`）の**既存の振る舞いを変える必要は出ていない**。
- 範囲の表と食い違う箇所は無かった（2 章）。範囲外の不足は 11 章に書いた。

## 14. 段 2 の記録（実装役。2026-12-20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `7ab690b` の上）

### 14.1 変えたファイル

- `MVC_Sample.E2ETests\ListPageReturn.cs`：`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`（8 章）を足した。**既存のメソッドは 1 行も変えていない**（`git diff` は追加だけ）。ヘッダの更新履歴に 1 行足した。
- `MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：4 メソッド（KP-1〜KP-4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）と、private な補助 4 つ（入れ物のクラス `KeptData` と、メソッド 3 つ＝`NewKept`・`VanishTargetAsync`・`AssertKeptAfter`）を、ファイルの末尾に足した。`[Basis]` は 4 章の根拠の列のとおり。既存のケースの `Expect`・`Assert`・`[Basis]` は変えていない。ヘッダの更新履歴に 1 行足した。
- P層（`OrdTfController.cs`・`ordtf-ship.js`・`Index.cshtml`）は壊す確かめで一時に変えたが、戻した（14.4）。テスト仕様の 4 章・8 章とコードの違い：**なし**（`AssertKeptAfter` は 4 章の H-19〜H-21 をまとめた private なメソッド。8 章の「要るなら 1 つ」の準備のまとめは `NewKept`・`VanishTargetAsync`）。

### 14.2 件数と最初の流し

- `--list-tests`（組み立ての後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **103**（95＋8）・E2E の全体 **388**（380＋8）・足した 8（`Name~保持したページが残っていたら`）。12.4 の見込みどおり。
- **足した 8 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：08:54:27〜08:55:21、合格 8（36 秒）。起動の前の確かめ（08:54）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 8.2 GB・件数は始めの値。

### 14.3 壊す確かめの結果

壊したのは `OrdTfController.cs`（C）・`ordtf-ship.js`（J）・`Index.cshtml`（V）。**流したのは、毎回、足した 8 ケース**（`Name~保持したページが残っていたら`）。C を壊した回は `MSBuild MVC_Sample.csproj`（`BUILD_EXIT=0` を読んでから流した）。落ちた行は `ListPageReturn.cs` の行（178＝H-1 `#shipDialog` が閉じる／179＝H-2 `#orderList`／180＝H-3 `#orderId` が 0 件／182＝H-4 `#messageArea`／183＝H-5 `#CustomerID`／184＝H-6 `#pageInfo`／185＝H-7 `#totalCount`／186・50＝H-8 一覧の行／187＝H-9 `#pageNo`／188＝`afterDisplay`／「前へ」193〜196＝H-10〜13／「復帰」205〜209＝H-14〜18）。「所要」はテストの所要、時刻は壁。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実際の値） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| W-1 | C:362 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 8/8 | 184（H-6） | `expected '2 / 2 ページ'／But was: '1 / 2 ページ'` | 08:56:12〜08:57:45（1 m 9 s） |
| W-4 | C:362 の次に `model.TotalCount += 1;` | 8/8 | 185（H-7） | `expected '全 24 件'／But was: '全 25 件'` | 08:58:19〜08:59:52（1 m 10 s） |
| W-5 | C:362 の次に `model.Rows.RemoveAt(0);` | 8/8 | 50（`ExpectListAsync` の件数。186＝H-8 から） | `expected count '4'／But was: '3'` | 09:00:11〜09:01:43（1 m 10 s） |
| W-6 | C:343 `model.CustomerID = st.CustomerID;` をコメントに | 8/8 | 183（H-5） | `expected value '<K>'／But was: ''` | 09:01:54〜09:03:27（1 m 9 s） |
| W-7 | V:173 `value="@Model.PageNo"` → `value="@(Model.PageNo + 1)"` | 8/8 | 187（H-9） | `expected '2'／But was: '3'` | 09:03:38〜09:05:11（1 m 9 s） |
| W-17 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V：`#messageArea` の div の直前（`#orderList` より前）に、印があるときだけ `<span id="orderId"></span>`（C# ブロックの中なので `@` を付けず `if (…) { <span …></span> }`） | **8/8** | 180（H-3）。**落とせた**（「落とせない」の申告は不要） | `expected count '0'／But was: '1'` | 09:05:28〜09:06:59（1 m 9 s） |
| W-2＋W-3 | C `Back`：`SaveState(model)` の前に `model.PPageNo = st.PageNo + 1;`（**1 か所の変更で hidden も Session も 3 になる**。計画の W-2・W-3 を 1 行にまとめた。「前へ」は hidden だけ、「復帰」は Session だけを読むので、落ちる行で分かる） | 8/8（前へ 4・復帰 4） | 前へ：193（H-10）／復帰：205（H-14） | 前へ：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 09:07:37〜09:09:13（1 m 13 s） |
| W-8＋W-10 | C `Move`：`RetainPage` の前に `if (dir == "prev") model.TotalCount += 1;`。C `Back`：Session のカウンタ（`BackCnt`）が 2 以上のとき `model.TotalCount += 1;` | 8/8 | 前へ：194（H-11）／復帰：206（H-15） | 前へ：`expected '全 24 件'／But was: '全 25 件'`。復帰：`expected '全 44 件'／But was: '全 45 件'` | 09:09:31〜09:11:07（1 m 14 s） |
| W-9＋W-11 | 同じ場所に `model.Rows.RemoveAt(0);`（`prev`／`BackCnt` ≥ 2） | 8/8 | 前へ：195（H-12）／復帰：207（H-16）（ともに 50 から） | `expected count '20'／But was: '19'` | 09:11:18〜09:12:55（1 m 14 s） |
| W-12 | C `Back`：`BackCnt` ≥ 2 のとき `ViewBag.StalePageNo = true;`。V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` | **4/8**（復帰 4。前へ 4 は合格） | 208（H-17） | `expected value '2'／But was: '3'` | 09:13:06〜09:14:23（54 s） |
| W-13 | C `Back`：読んだ `error` を Session の別のキー（`StaleErr`）にも書き、TempData が空のときそこから補う。`Move`（`RetainPage` の前）も同じキーから足す | 8/8 | 前へ：196（H-13）／復帰：209（H-18） | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | 09:14:36〜09:16:15（1 m 15 s） |
| W-14 | C:581 `ShipNotFound` の `TempData[TempError] = message;` をコメントに | 8/8 | 182（H-4） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 09:16:30〜09:18:03（1 m 9 s） |
| W-15 | C:581 の `TempData[TempError]` → `TempData[TempInfo]` | 8/8 | 182（H-4。種類） | `種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]` | 09:18:13〜09:19:45（1 m 9 s） |
| W-16 | C:582 `ShipNotFound` の `Url.Action("Back")` → `Url.Action("Login", "Home")` | 8/8 | 179（H-2。`#shipDialog` は消えて H-1 は通る） | `Locator expected to be visible`（`#orderList`。時間切れの形だが 1 ケース約 8 秒） | 09:19:56〜09:21:28（1 m 8 s） |
| W-18 | J:41 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 8/8 | 178（H-1） | `Locator expected to be hidden／unexpected value "visible"` | 09:21:38〜09:23:11（1 m 9 s） |
| W-19〜W-22 | C `ShipSave`（:462）・`ShipCancel`（:523）の `ShipNotFound` の前に、`from == "list"` なら `Back` へ（エラーを積まない）・`from == "detail"` なら `TempError` を積んで `Index` へ（同じ分岐を 2 か所） | 8/8（4 つの入口とも別のケースが落ちた） | 182（H-4）。KP-1＝W-19、KP-2＝W-20、KP-3＝W-21、KP-4＝W-22 のケースが落ちた（4 入口 × 前へ・復帰） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 09:23:26〜09:24:59（1 m 10 s） |
| W-23 | J:95 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {` | 4/8（KP-3・KP-4 の 4） | `afterDisplay` の `dialogs`（`OrdTfShipScreenTests.cs` の `AssertKeptAfter`。188 から） | `Expected is <System.String[1]>, actual is <List<String>> with 0 elements` | 09:25:10〜09:26:05（32 s） |

**読む先・仕掛けの確かめ（V-K。12.3。Red の段）**：テストの側の一時の変更（`OrdTfShipScreenTests.cs` に一時のテスト `VKtmp_K1`・`VKtmp_K2`・`VKtmp_K4` と、`AssertKeptAfter` の期待の一時の変更。戻した）。**1 回の組み立て・1 回の流し（13 件）**。09:26:52〜09:28:13（所要 59 s）。

| # | 一時の変更 | 結果 |
| --- | --- | --- |
| V-K1 | 25 件・2 ページ目 → 対象を消す → `/OrdTf/Back` の GET → `ExpectKeptPageReturnAsync(..., false, null)`（前へ・復帰） | **2 ケースとも合格**（補助が一覧の要素を正しく読む。陽性の対照） |
| V-K2 | 同じで `rows` に `ErrorRow(MsgNotFound)` | **2 ケースとも落ちた**：`ListPageReturn.cs:182`（H-4）`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| V-K3 | `AssertKeptAfter` の `CountOrdersOfCustomer` の期待を 24 → 25 | KP-1・KP-2 の 4 ケースが `Expected: 25／But was: 24`（`afterDisplay`。表示の確かめを通ってから）。**計画は KP-1「前へ」1 件だったが、4 ケースで確かめた**（一時の変更が `AssertKeptAfter` で共通のため） |
| V-K4 | 一時のテスト：対象を消してから `OpenRowDialogAsync(target)`（表示の `ERR-NOTFOUND` の道へ） | **落ちた**：`Locator expected to be visible`（`#shipDialog`。`OpenRowDialogAsync` の前提で落ち、確定・取消の道に入らない） |
| V-K5 | `AssertKeptAfter` の在庫の期待を 10 → 9（取消のときだけ） | KP-3・KP-4 の 4 ケースが `Expected: 9／But was: 10`（`GetUnitsInStock(p)` がテストの作った P を読んでいる。**計画は KP-3「前へ」1 件だったが 4 ケース**。確定のケースは在庫の期待を変えていないので通る分は 10 のまま、KP-1・KP-2 は V-K3 の行で落ちた） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**H-19（在庫 = 10）はアプリを壊して落とす方法が無い**（受動の期待として残す。司令役の答え）が、読む先は V-K5 で示した。**W-2 と W-3 は 1 行の変更にまとめた**（hidden も Session も 3 になる。「前へ」と「復帰」は別の値を読むので、落ちた行〔193／205〕で分かる）。壊し方が手前の前提（開く画面・件数）で先に落ちたものは無い。1 ケース 約 8 秒（最初の 1 ケースだけ 12〜13 秒）。**2 分を超えた流しは無い**。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`7ca024172f07f4ea5df9097fa23d448d`・`03f71758aff65e00cb21f98272557255`・`ed8a42cc5a9a7680dc90bcf74ca1df43`）。更新時刻を今にして組み直した（`BUILD_EXIT=0`）。テストのファイルは、V-K の一時の変更の前の版（`md5` `ac2a2d8a1fb7cc2321669fec0470bfe4`）に戻し、`VKtmp`・`TEMP-VK` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `ListPageReturn.cs`・`OrdTfShipScreenTests.cs` だけ（P層は無変更）。
- `OrdTfShipScreenTests` を 5 回に分けて流した（`--list-tests --filter` で数えて 34＋25＋20＋16＋8＝103＝クラスの全体。名前の和集合も 103 で、漏れ・重なり無し）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_`かつ `Name!~保持したページが残っていたら` | 34 | 合格 34 | 09:29:07〜09:31:05（1 m 44 s） |
| B | `取消_`・`一覧_`・`詳細_`・`出荷_` かつ `Name!~確定_`・`Name!~保持したページが残っていたら` | 25 | 合格 25 | 09:31:13〜09:32:47（1 m 19 s） |
| C | `閉じる_`かつ `Name!~確定_` | 20 | 合格 20 | 09:32:55〜09:34:06（57 s） |
| D | `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 16 | 合格 16 | 09:34:14〜09:35:12（44 s） |
| E | `Name~保持したページが残っていたら`（足した 8） | 8 | 合格 8 | 09:35:20〜09:36:07（33 s） |

- 起動の前の確かめ（各回の前。別のコマンド）：テストのプロセス（iisexpress・testhost・vstest・node）0・外の E2E 0・物理メモリの空き 約 7.9〜8.4 GB（残っていたのは、組み立てで使った自分の `MSBuild.exe` の待機のプロセスだけ）。各回の後・各壊す回の前に同じ確かめをして、途中に始まった外のプロセスは無かった（外の E2E の `CreationDate` が流しの範囲に入るものは 0）。揺れ：0。
- 件数（`scripts/db-counts.ps1`）：始め（08:54）・終わり（09:36）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **W-2 と W-3 を 1 行の変更にまとめた**（14.3）。計画は別の変更だったが、落ちた行（193／205）が「前へ」「復帰」で別なので、attribution は変わらない。
2. **V-K3・V-K5 は、一時の変更が `AssertKeptAfter` で共通なので、計画の 1 ケースでなく 4 ケースで確かめた**（14.3）。
3. 壊す回の整形スクリプトの最初の版が、日本語のパターンを文字化けして一部の見出しを拾えなかった（W-4 の最初の画面表示）。結果はログのファイルから読み直した（流しは無効にしていない）。
4. C のファイルの改行は CRLF（`grep -P '\r$'` が 0 件を返したので LF と誤って、W-2＋W-3 の最初の適用が「見つからない」で止まった。何も壊れず、改行を直して適用し直した）。
