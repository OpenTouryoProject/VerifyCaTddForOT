# テスト仕様：出荷ダイアログの確定・取消の ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-52・28・51）・ケース 2 OrdTfShipNotFoundKept（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`06`・`19`・`23`・`28`・`51`・`52`・`55`・`91`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読み直した）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipNotFoundKept.md`。
形の参考（**期待は仕様と規約から起こした**。ケース 1・3 のテスト仕様〔[mvc-tests.md](./test3-testfirst-OrdTfShipNotFoundKept-mvc-tests.md)・[webforms-tests.md](./test3-testfirst-OrdTfShipNotFoundKept-webforms-tests.md)〕は**形だけ**を参考にし、Core の作り〔非同期・`TempData`〔Cookie〕に JSON の行の一覧・Session に JSON の一覧状態・`ModelState.Clear`〕は、このケースの E2E と P層を読んで 1 件ずつ突き合わせた）：40 回目 [OrdTfNotFoundPage のケース 2](./test3-testfirst-OrdTfNotFoundPage-mvc-core-tests.md)・41 回目 [OrdTfPageReturn のケース 2](./test3-testfirst-OrdTfPageReturn-mvc-core-tests.md)（共通の補助 `ListPageReturn.cs`・O-6 の `ExpectKeptPageReturnAsync`・壊す確かめの実測）。決定のレポート：[test3-testfirst-OrdTfShipNotFoundKept-decisions.md](./test3-testfirst-OrdTfShipNotFoundKept-decisions.md)（司令役が書く）。

対象：出荷ダイアログの確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が `ERR-NOTFOUND` になって一覧へ戻るとき（`DEC-ORD-52`）、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2）を、**一覧から開いた・詳細から開いたの 4 つの道**で確かめる。ケース 2 の `OrdTfShipScreenTests` に足す。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、上の 4 つ以外の道（例：成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形）。

> **この回の根拠の ID**（**保持したページが残る形に当たるものだけ**）：`EV-ORD-402`（手順 3）・`403`（手順 3）・`108`・`205`（入口）・`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4、決定記録（`DEC-ORD-52`（戻り先）・`28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態。一覧から開いた道）・`04`・`19`（保持する条件・ページ）・`DEC-CMN-08`（ページ番号の表示）・`DEC-CMN-17`（知らせを次の操作に残さない）、規約「同時に当たるメッセージ」）。**`DEC-ORD-104`・`111`・`113`・`06`・`23` は、保持したページが無くなっていたときの決定で、この形には当たらない**（3 章）。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（保持ページ番号を「前へ」「復帰」でも確かめる・既存の補助を使い、補助のファイルは変えない・4 道とも別ケース）は 5・6・8 章に書いた。**盤面を 45 件・3 ページにすること（ケース 1・3 の 25 件と違う）は、決めた（範囲の取り決め。決定のレポートの決定 1。依頼 115）**（11 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` に 4 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）。**共通の補助 `ListPageReturn.cs` は変えない**（8 章。41 回目にケース 2 の `ListPageReturn.cs` へ足した `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` が、この回の形にそのまま使える）。
- **P層・B層・SQL・`Shared\`・JS・CSS・`.cshtml` は変えない**。段 1 で `Controllers\OrdTfController.cs`（`Ship`〔:925〕・`ShipSave`〔:961 が `ShipNotFound`〕・`ShipCancel`〔:1022〕・`ShipNotFound`〔:1078〜1082〕・`Back`〔:480〜508〕）・`wwwroot\js\app\ordtf-ship.js`（`handle`〔:35〜45〕・確認〔:94〕）・`Views\OrdTf\Index.cshtml` を読み、確定・取消の `ERR-NOTFOUND` が **`ShipNotFound`（`PushMessage(TempMessage, Error)` を積み、`Url.Action("Back")` への redirect の JSON を返す。`from` を見ない）→ script が `window.location.href` で移る → `Back`（保持した一覧状態〔Session の JSON〕で再検索。`TempMessage` を取り出して出す）** を通ると確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Back`・`ShipNotFound`）。
- **ケース 1（net48 MVC 5）との違い（このケースの表を、ケース 1 のコードと突き合わせた結果）**：作りの流れ（`ShipNotFound`→`Back`）は同じだが、(1) **メッセージは `TempData`〔Cookie〕に JSON の行の一覧**で運び、`PushMessage` は**同じ行を重ねて足せる**が、**一覧の部分ビュー `_OrdTfMessages` が同じ種類・同じ文言を 1 行にまとめる**（段 2 の実測：同じ行を 2 回積んでも 2 行は出ない。ケース 3 の Web Forms と同じ）。(2) 一覧状態は Session に JSON で持つ。(3) 非同期（`DoBusinessLogicAsync`）。(4) **ビューは `dotnet build` で組まれる**（`.cshtml` の誤りは組み立てで分かる。net48 は `aspnet_compiler`）。(5) Core の E2E の補助 `ListPageReturn.cs` には、**ケース 1 に無い `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`**（45 件・3 ページ・2 ページ目。O-6 用）がある。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注 **45 件**（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 25）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 25（`ids[24]`。2 ページ目の先頭）**＝テストが作った行。確定・取消は `Products.UnitsInStock` を書き換えうるので、テストが作った P で行う。取消の対象は出荷済（`TestData.SetShippedDate(ids[24], Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。段 1 の始め 2026-12-20 に取った値は同じ）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧 `#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細 `#orderId`・`#btnShip`・`#btnBack`。出荷ダイアログ `#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipMain1`（確定）・`#shipMain2`（取消）。
- `ERR-NOTFOUND` のメッセージ：`対象のデータは存在しません。`（`MsgNotFound`）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。**`window.confirm`**。テストの `dialogs` に記録され、承認する）。
- **「ページが残る」の盤面（ケース 2 は 45 件）**：K の受注 45 件（ページの大きさ 20。1 ページ目 = i = 45〜26、**2 ページ目 = i = 25〜6 の 20 行**、3 ページ目 = i = 5〜1）。「次へ」で「2 / 3 ページ」・「全 45 件」にして、2 ページ目の先頭（i = 25）の出荷ダイアログを開き、確定・取消の**前に** i = 25 を消す。消した後は総件数 44・3 ページ（1 ページ目 = i = 45〜26、2 ページ目 = i = 24〜5、3 ページ目 = i = 4〜1）で、**保持した 2 ページ目は残る**。**25 件・2 ページ目（表示の 2 ケースの盤面）にしなかった理由は 5 章**。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-20。`verify` の `5f35f6e`）

代行役の表（対象の仕様）と**同じ**だった（違う箇所は無い。ケース 1・3 の表を写さず、このケースのメソッドの名前を `grep` で拾って確かめた）：

| 道 | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（40 回目。41 件・3 ページ目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| 表示 × 一覧から | ある：`表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目。:481） | ある：`表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（前へ・復帰。:1488） | — |
| 表示 × 詳細から | ある：`表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から`（:504） | ある：`表示_詳細からERR_NOTFOUND…`（前へ・復帰。:1504） | — |
| **確定 × 一覧から** | **無い** | ある：`確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（:1520） | ある：`確定_消されていたら一覧へERR_NOTFOUND`（:774。K の受注は `NewEs` の 1 件と o2 の 2 件で **1 ページ**。ページの保持は見ない） |
| **確定 × 詳細から** | **無い** | ある：`確定_詳細からERR_NOTFOUND…`（:1538） | **無い**（`grep` で確かめた。詳細から開いた確定の ERR-NOTFOUND は、無くなる形と、成功の後の詳細の再読み込み〔`確定_詳細の再読み込みのERR_NOTFOUND…`〔:1614〕・`確定_取消_再読み込みの前に受注が消されても…`〔:1268＝成功の後〕〕だけ） |
| **取消 × 一覧から** | **無い** | ある：`取消_一覧からERR_NOTFOUND…`（:1558） | ある：`取消_消されていたら一覧へERR_NOTFOUND`（:941） |
| **取消 × 詳細から** | **無い** | ある：`取消_詳細からERR_NOTFOUND…`（:1576） | **無い**（同上） |

- 表は**対象の仕様と同じ**。4 つの道のすべてで、保持したページが残る形が無い。**足すのは 4 つの道すべて**。
- **41 回目に足した O-6 / O-1 との違い（表では分かりにくいので書く）**：
  - **O-6**：`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る`（前へ・復帰。:1739）。45 件・2 ページ目の先頭から詳細を開き、出荷ダイアログを開いて、**閉じる**の前に消す。**入口は「閉じる」→ script が `data-detail-url` へ移る → `Detail` の再読み込みが `ERR-NOTFOUND` → `BackWithMessage` → `Back`**。**この回の 4 つの道は入口が違う**：確定・取消の POST（`ShipSave`・`ShipCancel`）→ `ShipNotFound` → `Back`（詳細を経由しない）。**出口の `Back`・ページが残る盤面・補助（`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`）は同じ**で、補助を使えるが、**O-6 は「確定・取消の道」の代わりにならない**。
  - **O-1**：`確定_一覧からの成功の後に…`・`取消_一覧からの成功の後に…`・`閉じる_一覧からの閉じるの後に…`（成功・閉じるの後の再検索で、保持したページが**無くなる**形。:1660 以降）。この回（`ERR-NOTFOUND`・ページが**残る**）とは別の道。
  - 「1 ページ・全 1 件」の形（`確定_消されていたら…`・`取消_消されていたら…`）は、ページを保持していることを確かめていない。変えない（足すだけ）。詳細から開いた 1 ページの形が無いのは、**足さない**（ページの保持を確かめない形で、この回の目的の外）。

## 3. 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-402 手順 3・EV-ORD-403 手順 3 | 更新用に取得した行が 0 件なら、ロールバックし、`Orders` に当該 `OrderID` が存在すれば `ERR-CONFLICT`、存在しなければ `ERR-NOTFOUND` | 当たる | KP-1〜KP-4 |
| EV-ORD-402・403 エラーハンドリング（`ERR-NOTFOUND`） | 確定・取消のエラーに `ERR-NOTFOUND` がある | 当たる | KP-1〜KP-4 |
| EV-ORD-108・205 | 出荷ダイアログを開く（一覧の B04・詳細の B03）。108 手順 2：閉じた後に `EV-ORD-102` と同じ条件で再検索（F-5） | 当たる（入口） | 108＝KP-1・KP-3、205＝KP-2・KP-4 |
| 共通仕様 7 節 `ERR-NOTFOUND` | 当該モジュールの一覧画面へ戻る | 当たる | KP-1〜KP-4 |
| **DEC-ORD-52** | 確定・取消が `ERR-NOTFOUND` なら**ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す**（元画面が一覧なら DEC-ORD-51 の状態で再読み込み、詳細なら保持された一覧状態の一覧へ遷移）。エラーは一覧のメッセージ領域に「対象のデータは存在しません。」 | 当たる（期待の主な根拠） | KP-1〜KP-4（ダイアログが閉じる・詳細でなく一覧・エラー 1 行） |
| **DEC-ORD-28** | `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態（条件・ページ・並べ替え）で戻る | 当たる | KP-1〜KP-4（`#CustomerID`・2 ページ目・`#pageNo`） |
| DEC-ORD-51 | ダイアログを閉じた後の再検索は、保持された一覧状態で行う（ページが無くなっていれば最終ページ。**この回は残る形**） | 当たる（一覧から開いた道の「保持した一覧状態で再検索」） | KP-1・KP-3 |
| DEC-ORD-04・19 | 保持する条件は最後に実行した検索の条件・ページ | 当たる（保持の根拠） | KP-1〜KP-4（「前へ」「復帰」） |
| DEC-ORD-06・23 | ページが無くなっていれば最終ページ・保持しているページ番号も最終ページ | **当たらない**（この回は「無くならない」形。ページ番号は保持したページ〔2〕のまま。無くなる形は 40 回目が確かめた） | — |
| DEC-ORD-104 | 詳細の読み込み・削除が `ERR-NOTFOUND` になり、保持していたページが無くなっていたら最終ページ | **当たらない**（保持したページが無くなっていたときの決定で、この回は残る形。詳細から開いた道の戻り先は DEC-ORD-52・28 が決める） | — |
| DEC-ORD-111 | 出荷ダイアログの `ERR-NOTFOUND` で保持したページが**無くなっていたら**最終ページ | 当たらない（この回は残る形。無くなる形と、同じ道を分けて確かめる位置づけの参考） | — |
| DEC-ORD-113 | 成功・閉じるの後の再検索で保持したページが無くなっていたら最終ページ | 当たらない（成功・閉じるの道。この回は `ERR-NOTFOUND`） | — |
| DEC-ORD-112 | 受注が消された後に検証の違反になる入力で押したときの先後は定めない | 当たらない（入力は有効：出荷日 2198-05-01 は受注日 2198/01/26 以降・送料は変えない。**違反になる入力を使わない**） | — |
| DEC-ORD-91 | 確定・取消が**成功した後**、呼び出し元の再読み込みで受注が消えたときの完了の知らせも出す | 当たらない（確定・取消そのものが `ERR-NOTFOUND`。**完了の知らせは出ない**） | — |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たらない（完了の知らせは出ない。エラー 1 行だけ） | — |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | KP-1〜KP-4 |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作（ページ移動・詳細からの復帰）の後に残さない | 当たる | 「前へ」「復帰」の後に `#messageArea` が空 |
| DEC-CMN-20・21 | 詳細の知らせを次の操作の後に残さない | 当たらない（戻り先は一覧） | — |
| 規約「同時に当たるメッセージ」 | 同時に当たるメッセージをすべて出す | 当たる（`ERR-NOTFOUND` だけ。完了の知らせ・0 件の知らせ・ほかのエラーは同時に当たらない。**領域は 1 行だけ**） | KP-1〜KP-4 の `#messageArea` |

## 4. ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 45, Start2198)`・`target = ids[24]`（2 ページ目の先頭。i = 25）・`data.NewDetail(target, p, 10.00m, 1, 0f)`。取消は `TestData.SetShippedDate(target, Shipped0405)`（出荷済）。
**盤面を開く**：`OpenSecondPageAsync(page, k, ids)`（既存の補助。検索 → 「次へ」→「2 / 3 ページ」「全 45 件」・一覧 20 行 = i = 25〜6）。
**ページを残したまま受注を消す仕掛け**：ダイアログを開いた**後**・確定（取消）を押す**前**に `TestData.DeleteOrder(target)`。その直後の「状況を作れたことの確かめ」：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(44))`。**一覧から開いた道（KP-1・KP-3）は、親の `#pageInfo` が「2 / 3 ページ」のまま**（ダイアログは再検索しない）。**詳細から開いた道（KP-2・KP-4）は、詳細の画面に `#pageInfo` が無いので、件数だけを確かめる**。**なぜ押す前に消すか**：確定・取消の `ShipSave`・`ShipCancel` が、更新用に取得した行が 0 件になって `ERR-NOTFOUND` になる（`EV-ORD-402・403` 手順 3）道を通すため。**ダイアログを開く前に消すと、表示（`EV-ORD-401`）の `ERR-NOTFOUND` の道に入る**（表示の 2 ケースが確かめ済み。ダイアログが出ないので、`OpenRowDialogAsync`・`#shipDialog` が見えるまでの確かめで落ちる）。

**呼び出しの順**：確定＝`ClickAsync("#shipMain1")` → `ExpectDialogClosedAsync()`（既存。`#shipDialog` が閉じる）→ `ExpectKeptPageReturnAsync(page, k, ids, check)`（既存の補助）→ DB の確かめ（H-19〜H-21）。取消＝`ClickAsync("#shipMain2")`（確認は承認）→ 同じ。

**補助（既存）が確かめること**（`ListPageReturn.ExpectKeptPageReturnAsync`。H-2〜H-18）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | `#shipDialog` が閉じている（呼び出し元の `ExpectDialogClosedAsync()`。**補助の外**） | DEC-ORD-52 |
| H-2 | `#orderList` が見える（詳細でなく一覧） | DEC-ORD-52（詳細から開いたときも一覧へ） |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| H-4 | `#messageArea` = `ErrorRow(MsgNotFound)` の **1 行だけ**（完了の情報・警告・0 件の知らせは出ない） | DEC-ORD-52・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28・51 |
| H-6 | `#pageInfo` =「2 / 3 ページ」（保持したページが残る） | DEC-ORD-28・51 |
| H-7 | `#totalCount` =「全 44 件」（1 減る） | EV-ORD-402・403 手順 3（消された）・DEC-ORD-51（再検索） |
| H-8 | 一覧 20 行 = i = 24〜5（消した受注 i = 25 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 45〜26・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | 先頭行（i = 24）の詳細 → `#orderId` = i = 24 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 24〜5・`#pageNo` = `2`・`#messageArea` が空（**受注は足さない**。3 ページあるので、保持が 3 でも見分けられる。5 章） | DEC-ORD-19（Session に保持したページが 2）・DEC-CMN-08・17 |

呼び出し元の確かめ（補助の後。「復帰」が受注を足さないので、補助の後に DB を読んでよい）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-19 | `TestData.GetUnitsInStock(p)` = 10（在庫は変わらない）。**受動の期待**（7 章の 5。司令役の範囲の取り決めで残す） | EV-ORD-402 手順 3（ロールバック）・403 手順 3 |
| H-20 | `TestData.CountOrdersOfCustomer(k)` = 44・`TestData.CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（ERR-NOTFOUND）の確かめ |
| H-21 | **取消だけ**：`dialogs`（確認ダイアログの記録）= `[MsgCancelConfirm]` の 1 件（確認が出て、承認して取消が送られた） | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| KP-1 | `確定_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenSecondPageAsync` → `OpenRowDialogAsync(target)`（一覧の行の `button.btn-ship`） | `FillShipAsync("2198-05-01", s, null)` → 消す → `#shipMain1` | `EV-ORD-402`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-2 | `確定_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenSecondPageAsync` → 先頭行の受注 ID のリンク → 詳細（`#orderId` = `target`・`#btnShip` が活性）→ `#btnShip` → `#shipDialog` が見える | `FillShipAsync("2198-05-01", s, null)` → 消す → `#shipMain1` | `EV-ORD-402`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-3 | `取消_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenSecondPageAsync` → `OpenRowDialogAsync(target)` → `#shipMain2` が活性 | 消す → `#shipMain2`（確認は承認） | `EV-ORD-403`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-4 | `取消_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenSecondPageAsync` → 詳細 → `#btnShip` → `#shipDialog` が見える → `#shipMain2` が活性 | 消す → `#shipMain2`（確認は承認） | `EV-ORD-403`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**。**`DEC-ORD-104`・`111`・`113`・`06`・`23` は入れない**（3 章）。
- **写し元との違い（1 件ずつ突き合わせた）**：
  - **ケース 1 の KP-1〜KP-4 との違い**：(1) 盤面が 25 件・2 ページ → **45 件・3 ページ**（2 ページ目の先頭 i = 25。既存の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` と同じ）。(2) 補助は **既存の** `ExpectKeptPageReturnAsync(page, k, ids, check)`（`data`・`afterDisplay`・`dialogClosed`・`rows` の引数が**無い**。エラー 1 行を決め打ち。「復帰」は受注を足さない）。ケース 1 は 41 回目の後に足した別の補助（`data`・`afterDisplay` 付き）。(3) 「復帰」で受注を足さない（3 ページあり、保持が 3 なら「3 / 3」で見分けられる）。(4) DB の確かめ（H-19〜H-21）は補助の後（補助に `afterDisplay` が無いが、「復帰」が受注を足さないので読める）。
  - **40 回目のケース 2 の `確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら…`（NP-3。:1520）との違い**：(1) 盤面が 41 件・3 ページ目 → 45 件・2 ページ目の先頭。(2) 補助が `OpenLastPageAsync`・`ExpectLastPageReturnAsync` → `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`（期待が違う：「2 / 3 ページ」「全 44 件」・一覧 20 行・最終ページへの寄せではない）。(3) 受注の明細と商品 P を足す（在庫の確かめ H-19）。取消だけ `dialogs` の確認の 1 件を確かめる。
  - **O-6（:1739）との違い**：O-6 は「閉じる」→ 詳細の再読み込みが `ERR-NOTFOUND`。この回は確定・取消の POST が `ERR-NOTFOUND`（`ShipNotFound`）。ダイアログを開く手順（詳細から開く）と補助の呼び方は同じ。
  - 表示の 2 ケース（:481・:504）との違い：確定・取消の POST を通すこと・保持したページの確かめ（`#pageNo`・「前へ」「復帰」）・`dialogs`。
- 件数：足すケース 8（KP-1〜KP-4 × 2）。`OrdTfShipScreenTests` は 87 → 95 ケース、E2E の全体は 380 → 388（**段 1 で `--list-tests` を数えた：クラス 87・全体 380**。8 を足した値は段 2 で数える）。**既存のケースに `保持したページが残っていたら` を名前に含むものが 2 つある**（O-6。:1739 の前へ・復帰）ので、足した 8 だけを選ぶ絞りは `Name~ERR_NOTFOUNDで保持したページが残っていたら保持した`（O-6 は「…残っていたらそのページ」）。

## 5. 保持しているページ番号を「前へ」・「復帰」でも確かめるか（決めた：確かめる）。盤面は 45 件・3 ページにする（決めた：範囲の取り決め。決定のレポートの決定 1。11 章）

**決めた（実装の決定。理由）**：4 つの道すべてで、「前へ」と「復帰」の 2 ケースを作る（40・41 回目と同じ。計 8 ケース）。

- 戻った一覧の**表示**は、保持したページが残る形では「2 / 3 ページ」で、表示を見るだけでは**保持しているページ番号が 2 か、ほかの値か**が分からない場合がある。**保持は 2 つある**：画面の hidden（`PPageNo`。「前へ」「次へ」はこの値から移る）と Session の一覧状態（`Back` が読む値）。別々の状態なので、片方の確かめでは、もう片方の食い違いを見逃す。
  - 「前へ」：hidden が 2 → 1 ページ目に移る（保持が 3 なら 2 ページ目に、最終ページなら 2 ページ目に）。**hidden が 2 であることの確かめ**。
  - 「復帰」：Session の 2 を、詳細を経て `#btnBack`（`Back`）で戻して「2 / 3 ページ」と見る。
- **盤面を 45 件・3 ページにする（決めた：範囲の取り決め。決定のレポートの決定 1。依頼 115）。ケース 1・3（25 件・2 ページ）と盤面が違う。理由**：(1) **25 件・2 ページ目（表示の 2 ケースと同じ盤面）では、2 ページ目が最終ページなので、「保持が最終ページ」「保持が 3 以上」と「保持が 2」を見分けるには、「復帰」で受注を足して総ページ数を増やす手順（41 回目の手順 R）が要る**。**45 件・3 ページなら、2 ページ目は最終ページでなく、保持が 3 なら「3 / 3」、保持が最終ページなら「3 / 3」、保持が 1 なら「1 / 3」と、受注を足さずに見分けられる**（40・41 回目のケース 2 の O-6 が、同じ盤面で `ExpectKeptPageReturnAsync` を使っている）。(2) 既存の補助（`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`）をそのまま使え、補助のファイルを変えない（対象の仕様 3）。(3) **範囲は「表示の 2 ケースと同じく、テストが作った 25 件・2 ページ目」と決めている**（対象の仕様「直す範囲」2。ケース 1・3 は 25 件・2 ページで作った）。**45 件・3 ページは範囲の取り決めの変更に当たるので、司令役（代行）に問いとして上げ、認められた**（11 章。代行の答え：範囲の「25 件・2 ページ目」は「表示の 2 ケースと同じく」の例で、盤面を期待にする意図は無い。範囲の要は、複数ページで保持したページが残る形にする・期待〔DEC-ORD-52・28〕は仕様から起こす・既存の共通の補助の振る舞いは変えない、の 3 つ。決定のレポートの決定 1。依頼 115）。費用は、受注 45 件を作る分だけ（ケース 1 の 25 件より 20 件多い）。
- **どちらも確かめない案は退けた**：表示だけでは、保持の食い違い（hidden か Session のどちらかが 2 でない形）が通ってしまう。

## 6. 道の選び方（39 回目の DEC-ORD-106 の線）

入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由（作りのファイル:行）を書く。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 一覧から | 一覧の行の `button.btn-ship` → `Ship`（from = list）→ `#shipMain1` → `ShipSave`（`OrdTfController.cs:940` 付近。受注が無いと B層が `MsgNotFound` → :961 の `ShipNotFound`）→ JSON の redirect（`Back`。:1081）→ script の `handle`（`ordtf-ship.js:40`）が移る | `Back`（:480。保持した一覧状態で再検索。`PopMessages(TempMessage)`） | **確かめる（KP-1）** |
| 2 | 確定 × 詳細から | 詳細の `#btnShip` → `Ship`（from = detail）→ 同じ `ShipSave`（:961。`from` は `ShipDone` だけが見る）→ 同じ `ShipNotFound`（`from` を見ない） | 同じ `Back` | **確かめる（KP-2）**：サーバの `ShipNotFound` は `from` を見ないが、**入口が別**（開く経路・Session の一覧状態が詳細の GET を経て保たれる・`ShipSave` の `from` の受け渡し）で、**`from` による分岐が将来入っても落とせる**ように代表で済ませない（12 章の W-19〜W-22） |
| 3 | 取消 × 一覧から | `#shipMain2` → script の確認（`ordtf-ship.js:94`。`window.confirm`）→ `ShipCancel`（:1000 付近。:1022 の `ShipNotFound`）→ 同じ | 同じ | **確かめる（KP-3）**（確定と**別のメソッド・別の確認の経路**） |
| 4 | 取消 × 詳細から | 同上（from = detail） | 同じ | **確かめる（KP-4）** |
| 5 | 表示（`Ship`）の `ERR-NOTFOUND` | `Ship`（:925）→ `ShipNotFound`（:930） | 同じ | **作らない**（既存：`表示_消された受注は…`〔:481・:504〕。この回は確定・取消） |
| 6 | ダイアログに留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `ShipSave`・`ShipCancel` が部分ビューを返す | 一覧へ戻らない | **作らない**（範囲外。戻りが無い） |
| 7 | 閉じる → 詳細の再読み込みの `ERR-NOTFOUND`（ページが残る） | `閉じる`（script が `data-detail-url`）→ `Detail` → `BackWithMessage` → `Back` | 同じ `Back` | **作らない**（既存：O-6〔:1739〕。この回の 4 つの道ではない） |
| 8 | 成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形 | `ShipDone(from = detail)` → `Detail` が `ERR-NOTFOUND` | 同じ `Back` | **作らない**（範囲外：4 つ以外の道。次の回へ引き継ぐ。11 章） |

**代表で済ませたものは無い**（4 道とも別の入口で、8 ケース）。

## 7. 仕掛け（意図した道を通り、表示の ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 25）だけ**。**ダイアログが見えてから**（`OpenRowDialogAsync`・詳細からは `#shipDialog` が見えるまで）消すので、表示（`Ship`）の `ERR-NOTFOUND` に入れば、ダイアログが出ずに**前提で落ちる**（`Expect(#shipDialog).ToBeVisibleAsync`）。
2. 取消は、`#shipMain2` が活性なのを確かめてから消す（出荷済で開いたことの確かめ）。
3. 消した直後に `CountOrdersOfCustomer(k)` = 44。一覧から開いた道は、`#pageInfo` が「2 / 3 ページ」のまま。詳細から開いた道は件数だけ（詳細に `#pageInfo` が無い）。
4. 戻りの `#messageArea` が**エラー 1 行だけ**（完了の情報が無い）で、成功の道（`ShipDone`）に入っていないこと。
5. 確定・取消が `ERR-NOTFOUND` で、**対象の受注に対する更新が起きていない**こと：受注が無い（`CountOrders(target)` = 0）・在庫は 10（H-19）。**H-19 は受動の期待**：`DeleteOrder` が明細も消すので、在庫を更新する SQL は対象の行を持たず、どの実装でも 10 のまま（落とす壊し方は B層の SQL を壊す必要があり範囲外）。**司令役の範囲の取り決め（ケース 1・3 で決まったものを、ケース 2 にも当てる）に従い、範囲の表の期待として残す**。`GetUnitsInStock(p)` がテストの作った商品 P を読んでいることは、V-K5（12.3）で示す。

## 8. 補助（既存を使う。`ListPageReturn.cs` は変えない）

| 使うもの | 内容 |
| --- | --- |
| `OpenSecondPageAsync(IPage page, string k, List<int> ids)`（既存。41 回目に足した） | 検索 →「次へ」→「2 / 3 ページ」「全 45 件」・一覧 20 行 = i = 25〜6。**削除の前に、戻りの確かめと同じ要素を読むので、読む先の確かめを兼ねる** |
| `ExpectKeptPageReturnAsync(IPage page, string k, List<int> ids, string check)`（既存。41 回目に足した） | 4 章の H-2〜H-18。エラー 1 行（`MsgNotFound`）を決め打ち。`afterDisplay`・`dialogClosed`・`data` の引数は無い（`#shipDialog` が閉じたことは呼び出し元の `ExpectDialogClosedAsync()`） |

- **`ListPageReturn.cs` には足さない**（新しいメソッドは要らない）。**既存の補助の振る舞いは変えない**。名前がぶつかる・変える必要が出たら、作らずに申告する（今のところ出ていない）。
- テストのクラスに足す private なメソッドは、**要るなら少数**（4 つのテストに共通の準備〔ids の作成・対象の明細・出荷済にする〕と、詳細から開く手順〔先頭行のリンク → `#orderId` = `ids[24]`・`#btnShip` が活性 → `#btnShip` → `#shipDialog`。O-6 のテストの本体と同じ手順〕をまとめるときだけ。名前は段 2 で決める）。

## 9. 作らないケースと理由

6 章の 5〜8 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形**（2 章の表で無い）：ページの保持を確かめない形。この回の目的と別なので作らない。
- **ページが残る形の `表示_`（`Ship`）**：既存（:481・:504）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」の `ERR-NOTFOUND`**：未出荷からの確定を代表にする（`ShipSave` は同じ :961 で、`displayedShipped` の別は B層に渡るだけ。`EV-ORD-402` 手順 3 は表示時点の別に依らず同じ分岐）。範囲の外。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-52`・`28`・`51`・`04`・`19`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`ERR-NOTFOUND`）から起こせた（残る形で戻る先・表示するページ・保持しているページ番号〔2〕・エラー 1 行）。`DEC-ORD-52` は「ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す」と決めており、**残る形の戻りを分けて書いた決定は無い**が、`DEC-ORD-28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態）が、ページが無くならないときは**保持したページのまま**になることをそのまま決めている（無くなったときだけ `DEC-ORD-23`・`111` で最終ページ。この形の根拠にはしない）。

## 11. 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **問い（司令役〔代行〕へ。範囲の取り決めの変更）：盤面を 45 件・3 ページにしてよいか、範囲どおり 25 件・2 ページ目に合わせるか。** 範囲（対象の仕様「直す範囲」2）は「複数ページの一覧の 2 ページ目（表示の 2 ケースと同じく、テストが作った 25 件・2 ページ目）から」と決めており、ケース 1・3 は 25 件・2 ページで作った。**45 件・3 ページにすれば**、(1) 受注を足さずに（2 ページ目が最終ページでないので）保持の食い違い〔最終ページ・1 ページ目・3〕を見分けられる、(2) 3 ページでしか作れない壊し方（W-7・W-8）で H-6・H-10・H-14 をより強く落とせる、(3) 既存の補助（`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`。41 回目のケース 2 の O-6 用）を変えずに使える。**25 件に合わせるなら**、ケース 1 と同じ形（「復帰」で受注を 20 件足す・`ListPageReturn.cs` に補助を足す。既存の `ExpectKeptPageReturnAsync` と名前がぶつかるので別の名前にする）に 4 章・8 章・12 章を直す。推奨は、決定のレポートの決定 1 のとおり 1（45 件・3 ページ）。
  - **司令役（代行）の答え：45 件・3 ページを認める。依頼 115。決定のレポートの決定 1**（推奨どおり）。理由：範囲の「25 件・2 ページ目」は、範囲を書いた代行役が「表示の 2 ケースと同じく」の例として挙げたもので、盤面を期待にする意図は無い。範囲の要は、複数ページで保持したページが残る形にする・期待（DEC-ORD-52・28）は仕様から起こす・既存の共通の補助の振る舞いは変えない、の 3 つ。45 件では 2 ページ目が最終ページでないので、受注を足さずに保持のずれ（3・最終ページ・1）を見分けられ、W-7・W-8 でも落とせる。既存の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` を変えずに使える。根拠の ID と期待の形は同じなので、ケース 1・3 のそろえ直しは要らない。**以後、範囲の取り決めを変える必要が出たら、自分で決めずに、変える前に報告で上げる**。
- **H-19（在庫が変わらない）は受動の期待**（7 章の 5）：`DeleteOrder` が明細を消すので、どの実装でも通る。司令役の範囲の取り決め（ケース 1・3 で決まった。ケース 2 にも当てる）で、範囲の表の期待として残し、**読む先を V-K5（12.3）で示す**。**司令役の答え：ケース 2 にも当てる**（段 1 の指示で確認された）。
- **範囲外で見つけたもの**（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）：
  - **詳細から開いた確定・取消の `ERR-NOTFOUND` の「1 ページ・全 1 件」の形が無い**（2 章）。
  - **成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形**（範囲外に例示された道）：既存は無くなる形（`確定_詳細の再読み込みのERR_NOTFOUND…`〔:1614〕・`取消_詳細の再読み込みのERR_NOTFOUND…`〔:1638〕）だけ。残る形は無い。
  - **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。`ShipNotFound` の戻りも `Back` を通り、並べ替えを保つことは既存の `一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` の類が確かめている見込み。ケース 1・3 のレビューで挙がった。決定のレポートに司令役が記録する）。
  - **範囲の表に無い補助の写し**（`ListSearchAsync`・`ClickFirstRowLinkAsync` などの private な写し）は、今回も変えない。
  - **Core の `PushMessage` は同じ行を重ねて足せるが、一覧の部分ビュー `_OrdTfMessages` が同じ種類・同じ文言を 1 行にまとめる**（実測：W-16〔同じ行を 2 回積む〕は 0/8 で落ちなかった）。**H-4 の「エラー 1 行だけ」は、別の文言の行（W-16′）・種類の違う行（W-15）で落ちる**ので期待として生きている。同文の重複は画面に出ない作りで、テストの不足ではない（14.3）。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **KP-1〜KP-4 の 8 ケースは、最初から通る見込み**（`OrdTfController.cs` を読んで、6 章のとおり、確定・取消の `ERR-NOTFOUND` が `Back` を通ると確かめた）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読み直した**。その決まりを次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenSecondPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らないので前提で先に落ちない）。(2) 知らせが「次の操作で消える」ことの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（S-14）。(3) 「復帰」の 2 回目以降の `Back` だけ壊す形は、`Back` の呼び出し回数（Session のカウンタ）で分ける（S-17′〜S-19′）。(4) **`#orderId` の 0 件の印は、`#orderList`（V:144）より前の `#messageArea` の部分ビュー（V:101）の直前に出す**（ケース 1・3 で落とせた形。`if (…) { <span id="orderId"></span> }`。**`@if` と書くとビューがコンパイルできない**）。**Core は `dotnet build` が `.cshtml` を組むので、組み立ての終了コード・エラーの数を読んでから流す**。(5) 時間切れで落ちる壊し方（`#orderList` が見えない・遷移しない）は 1 ケースが `Expect` の待ち 5 秒の約 8〜10 秒で、8 ケースでも約 80 秒＋起動で 2 分未満。(6) **この回の盤面は 3 ページなので、E 系（保持が最終ページ・1 ページ目）を落とせる**（ケース 1・3 の 25 件・2 ページでは作れない形）。

### 12.2 期待 → それを落とす壊し方

壊すのは `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）を一時的に、1 つ（または流すケースが重ならない 2〜3 つ）ずつ。**組み直して流し**（`dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj` の終了コードとエラーの数を読んでから流す。アプリは `dotnet run` の子なので、`.cs`・`.cshtml` の変更は組み直さないと効かない。J は `wwwroot` の静的ファイルだが、念のため組み直す）、戻す（戻したファイルは更新時刻を今にして組み直す。壊す前後で `md5`）。行番号は HEAD（`5f35f6e`）のもの（C・V・J の `md5` は `367fcc38c09d9bda95e576cb007303ce`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`。段 1 で確かめた。41 回目の記録と同じ）。**流すのは足した 8 ケース**（`Name~ERR_NOTFOUNDで保持したページが残っていたら保持した`）。**行番号・見込みの値は、段 2 で実測の値に直す**。

| 壊し方 | 壊す箇所と壊し方 | 落ちるケースと行（段 2 で実測。**実測は 14.3 の表のとおり**。W-16 だけ見込みと違った。時間切れの形〔W-17・W-18〕も 1 ケース約 8〜10 秒だった） |
| --- | --- | --- |
| W-1 | C:505 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 8/8：H-6：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'` |
| W-2 | C:492 `model.CustomerID = st.CustomerID;` をコメントに | 8/8：H-5：`expected value '<K>'／But was: ''` |
| W-3 | C:505 の次に `model.TotalCount += 1;` | 8/8：H-7：`expected '全 44 件'／But was: '全 45 件'` |
| W-4 | C:505 の次に `model.Rows.RemoveAt(0);` | 8/8：H-8（一覧の行）：`expected count '20'／But was: '19'` |
| W-5 | V:187 `value="@Model.PageNo"` → `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"`、`Back` の `ExecuteSearch` の次に `ViewBag.StalePageNo = true;`（`Back` のときだけ） | 8/8：H-9：`expected '2'／But was: '3'` |
| W-6（S-2＋S-3） | C:506 の `SaveState(model)` の前に `model.PPageNo = st.PageNo + 1;`（**1 か所の変更で hidden も Session も 3 になる**。「前へ」は hidden だけ、「復帰」は Session だけを読む） | 「前へ」4：H-10：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。「復帰」4：H-14：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` |
| W-7（E-1） | C:505 を `await this.ExecuteSearch(model, 9999);`（B層が最終ページに寄せる。「いつも最終ページ」） | 8/8：H-6：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`（**3 ページの盤面でだけ作れる壊し方**） |
| W-8（E-3＋E-4） | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = 1;`、後に `model.PPageNo = keepP;`（Session にだけ 1 ページ目）。続けて `SaveState` の後に `model.PPageNo = model.PTotalPages;`（hidden だけ最終ページ） | 「復帰」4：H-14：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'`。「前へ」4：H-10：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'` |
| W-9 | C:171（`Move`）の `RetainPage` の後に `if (dir == "prev") model.TotalCount += 1;`。C `Back`：Session のカウンタが 2 以上のとき `ExecuteSearch` の直後に `model.TotalCount += 1;`（S-15＋S-17′） | 「前へ」4：H-11：`expected '全 44 件'／But was: '全 45 件'`。「復帰」4：H-15：同じ形 |
| W-10 | 同じ場所で `model.Rows.RemoveAt(0);`（S-16＋S-18′） | 「前へ」4：H-12・「復帰」4：H-16（一覧の行）：`expected count '20'／But was: '19'` |
| W-11 | C `Back`：カウンタが 2 以上のとき `ViewBag.StalePageNo = true;`（V は W-5 の形）（S-19′） | 「復帰」4：H-17：`expected '2'／But was: '3'` |
| W-12 | C `Back`：読んだ `PopMessages(TempMessage)` の結果（空でないとき）を Session の別のキー（`OrdTfStale`）にも書き、空のときそこから補う。`Move`（C:171 の次）も同じキーがあれば `model.Messages` に足す（S-14） | 8/8：H-13（前へ）・H-18（復帰）：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| W-13 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V の **`#messageArea` の部分ビュー（V:101）の直前**（`#orderList`〔V:144〕より前）に `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（S-20） | 8/8：H-3：`expected 0／But was: '1'`。落ちなければ「落とせない」と申告 |
| W-14 | C:1080 `ShipNotFound` の `PushMessage(TempMessage, OrdTfMessageRow.Error(message));` をコメントに | 8/8：H-4：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| W-15 | C:1080 の `OrdTfMessageRow.Error(message)` → `OrdTfMessageRow.Info(message)`（エラーを情報として運ぶ。「種類」の確かめ） | 8/8：H-4：`種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]` |
| W-16（同文の重複） | C:1080 を同じ行を 2 回に | **落とせなかった**（0/8。部分ビュー `_OrdTfMessages` が同じ種類・同じ文言を 1 行にまとめる。代わりに W-16′、14.3） |
| W-16′ | C:1080 の次に、**別の文言**（`message + "（重複）"`）のエラーをもう 1 行積む | 8/8：H-4：`行の数が違う（期待 1／実際 2）`（「エラー 1 行だけ」の壊し方） |
| W-17 | C:1081 `ShipNotFound` の `Url.Action("Back")` → `Url.Action("Login", "Home")`（戻り先が一覧でない画面） | 8/8：H-2 `#orderList` が見える：`Locator expected to be visible`（`#shipDialog` は消えて H-1 は通る。時間切れの形だが 1 ケース約 8 秒） |
| W-18 | J:40 `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }` | 8/8：H-1（`ExpectDialogClosedAsync`）：`unexpected value "visible"`（時間切れの形） |
| W-19〜W-22 | C `ShipSave`（:961）・`ShipCancel`（:1022）の `ShipNotFound` の呼び出しの前に、`from == "list"` なら `エラーを積まずに Back へ`・`from == "detail"` なら `エラーを積んで Index へ`（保持した一覧状態を使わない）を差し込む（同じ分岐を 2 か所。4 つの入口を 1 回の組み立てで） | 8/8（4 入口とも別のケースが落ちる：KP-1＝W-19、KP-2＝W-20、KP-3＝W-21、KP-4＝W-22）：H-4（実際 0 行） |
| W-23 | J:94 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {`（確認を出さずに取消を送る） | KP-3・KP-4 の 4 ケース：H-21：`Expected is <System.String[1]>, actual is <List<String>> with 0 elements` |

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 `#shipDialog` が閉じる | W-18 |
| H-2 `#orderList` が見える | W-17 |
| H-3 `#orderId` が 0 件 | W-13（落とせなければ申告） |
| H-4 `#messageArea` = エラー 1 行（有無・種類・数） | W-14・W-15・W-16′（入口ごとは W-19〜W-22） |
| H-5 `#CustomerID` = K | W-2 |
| H-6 `#pageInfo` =「2 / 3 ページ」 | W-1・W-7（いつも最終ページ） |
| H-7 `#totalCount` =「全 44 件」 | W-3 |
| H-8 一覧 20 行 | W-4 |
| H-9 `#pageNo` = `2` | W-5 |
| 「前へ」H-10〜13（`#pageInfo`・`#totalCount`・一覧 20 行・`#messageArea` が空） | W-6・W-8（hidden）・W-9・W-10・W-12 |
| 「復帰」H-14〜18（`#pageInfo`・`#totalCount`・一覧 20 行・`#pageNo`・`#messageArea` が空） | W-6・W-8（Session）・W-9・W-10・W-11・W-12 |
| H-19 在庫 = 10 | **アプリを壊して落とす方法は無い**（受動の期待として残す。司令役の取り決め。7 章の 5・11 章）。読む先（テストの作った P）は V-K5（テスト側）で落とす |
| H-20 K の受注 44 件・`CountOrders(target)` = 0 | V-K3（テスト側。読む先の確かめ） |
| H-21 取消の確認が出て承認した（`dialogs`） | W-23 |
| 4 つの入口（確定・取消 × 一覧から・詳細から） | W-19〜W-22 |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。Web は組み直さない）

**補助（`ExpectKeptPageReturnAsync`・`OpenSecondPageAsync`）は、41 回目に足して読む先を確かめ済み（O-6 が使い、V-B 系で確かめた）で、この回では変えない**。Core のダイアログは同じ文書の中の重なりで、`#messageArea`・`#orderId` に同名の要素が別の窓に在る形は無い（`#shipMessage` は別の id）。**この回で新しく読む先は、呼び出し元の確かめ（H-19〜H-21）と、詳細から開く手順（先頭行のリンク → `#orderId` = `ids[24]`・`#btnShip`）と、仕掛け（消す対象・タイミング）**。次を、Red の段で既存の画面に対して確かめる（**1 回の組み立て・1 回の流しにまとめる**。共有の private なメソッドは変えず、一時の変更はテストの本体に入れる。V-K3・V-K5 だけは H-19〜H-20 をまとめた共有の確かめを変えるので別々に流す）：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-K3 | KP-1 の本体：H-20 の `CountOrdersOfCustomer(k)` の期待を 44 → 45 に | `Expected: 45／But was: 44`（補助の後の `Assert`。表示の確かめを通ってから落ちる） |
| V-K4 | 一時のテスト：対象を消してから `OpenRowDialogAsync(target)`（表示の `ERR-NOTFOUND` の道へ） | **落ちる**：`OpenRowDialogAsync` の `#shipDialog` が見えるまで：`Locator expected to be visible`（ダイアログが出ない）。**意図した道（確定・取消の `ERR-NOTFOUND`）に入ったことを、操作の前の確かめが見分ける**ことを示す |
| V-K5 | KP-3 の本体：H-19 の `GetUnitsInStock(p)` の期待を 10 → 9 に（`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す。H-19 は受動の期待なので、アプリを壊しては落とせない） | `Expected: 9／But was: 10`（補助の後の `Assert`） |
| V-K6 | KP-2 の本体：詳細から開いた後・`#btnShip` の前に、`#orderId` の期待を `ids[23]` に（詳細を開く手順が、`ids[24]` の詳細を開いていることの確かめ） | `Locator expected to have text '<ids[23]>'／But was: '<ids[24]>'`（詳細の `#orderId`） |

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足したテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない）。`ListPageReturn.cs` は変えないので、ほかのクラスは影響しない。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 41 回目の B.10.4 と同じ。
- **足した 8 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~ERR_NOTFOUNDで保持したページが残っていたら保持した`（件数は `--list-tests --filter` で数える。8 の見込み）。1 回（約 1 分 10 秒。45 件の準備で、25 件より少し長い）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 87 ケース＋足した 8 ＝ 95）：`--filter` で 1 回 2 分ほどに分ける。分け方（件数は `--list-tests --filter` で数え、合計が 95 と一致することを確かめる。**`Name~` は部分一致で、`確定_取消_…` が `確定_` にも `取消_` にも当たり、足した 8 ケースの名前も `確定_`・`取消_`・`ERR_` に当たるので、`Name!~確定_`・`Name!~ERR_NOTFOUNDで保持したページが残っていたら保持した` を付けて重ならないようにする**）：A＝`確定_`（足した 8 を除く）／B＝`取消_`・`出荷_`・`一覧_`・`詳細_`（`Name!~確定_`。足した 8 を除く）／C＝`閉じる_`（`Name!~確定_`）／D＝`表示_`（`Name!~確定_`・`Name!~取消_`・`Name!~閉じる_`）／E＝足した 8。**各回の件数は段 2 で `--list-tests --filter` で数えて決める**（87 の内訳は 41 回目の記録の 15＋13＋15＋9＋20＋15 を基にする。足す前の合計が 87 になること、足した後の各回の合計が 95 になることを確かめる）。1 件約 3〜4 秒なので、1 回 2 分未満に分ける。
- **壊す確かめの流しの分け方と長さの見積もり**：1 回の流しは**足した 8 ケース**。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順）＋起動の約 15 秒。**8 ケース全部が落ちる壊し方で約 80〜95 秒**、一部だけが落ちる壊し方はそれより短い。**時間切れで落ちる壊し方**（W-17・W-18）も 8 ケースで約 80 秒＋起動で、**2 分未満に収まる見込み**。段 2 の最初の流しで 2 分を超えたら、`--filter` で確定（KP-1・KP-2）と取消（KP-3・KP-4）に分ける。
  - **組み立て（`dotnet build`）と流し**：W-1 / W-2 / W-3 / W-4 / W-5 / W-6 / W-7 / W-8 / W-9 / W-10 / W-11 / W-12 / W-13 / W-14 / W-15 / W-16 / W-17 / W-18 / W-19〜W-22（1 回の組み立て）/ W-23 ＝ **21 回の組み立て・21 回の流し**、テスト側の一時の変更（12.3。V-K3・V-K5 を別に、V-K4・V-K6 を同じ流しにして）**3〜4 回**＝**約 25 回の流し**。壊す確かめ全体で約 50〜60 分の見込み（組み立て約 30〜60 秒＋流し約 1〜1.5 分 × 25）。**1 回の流しは 2 分未満**。
  - 戻した後：壊した 3 ファイル（C・V・J）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 8 ケース＋触った既存のケース（`確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND`・`表示_消された受注は…`〔:481・:504〕・`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る`〔O-6〕など、壊し方が通る既存のケース）を流し直す。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。始めの値のとおり）。`dotnet build MVC_Sample.E2ETests.csproj`（終了コード 0・エラー 0）と `--list-tests`（クラス 87・全体 380）を 1 回ずつ流した（テストは流していない）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：保持ページ番号を「前へ」「復帰」の両方で確かめる（5 章）・**盤面は 45 件・3 ページ（決めた：範囲の取り決め。決定のレポートの決定 1。依頼 115。ケース 1・3 の 25 件と違う。理由は 3 ページなら受注を足さずに保持のずれ〔3・最終ページ・1〕を見分けられ、W-7・W-8 でも落とせること、既存の補助を変えずに使えること。5 章・11 章）**・補助は既存を使い `ListPageReturn.cs` は変えない（8 章）・4 つの道すべてを別のケースにする（6 章）。
- **アプリを壊して落とす方法が無い期待が 1 つ**ある：H-19（在庫が変わらない）。受動の期待として残す（司令役の取り決めをケース 2 に当てた。11 章）。読む先は V-K5（12.3）で確かめる。
- **既存のケースに `保持したページが残っていたら` を名前に含むものが 2 つある**（O-6）。足した 8 ケースだけを選ぶ絞りは、`ERR_NOTFOUNDで保持したページが残っていたら保持した`（4 章）。
- 補助（`ListPageReturn.cs`）の**既存の振る舞いを変える必要は出ていない**。範囲の表と食い違う箇所は無かった（2 章）。範囲外の不足は 11 章に書いた。

## 14. 段 2 の記録（実装役。2026-12-20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `5f35f6e` の上）

### 14.1 変えたファイル

- `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：4 メソッド（KP-1〜KP-4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）と、private な補助 5 つ（入れ物のクラス `KeptData` と、メソッド 4 つ＝`NewKept`・`OpenDetailDialogFromSecondPageAsync`・`VanishTargetAsync`・`AssertKeptAfter`）を、ファイルの末尾に足した。`[Basis]` は 4 章の根拠の列のとおり（**`DEC-ORD-104`・`111`・`113`・`06`・`23` は入れていない**）。既存のケースの `Expect`・`Assert`・`[Basis]` は変えていない。
- **`ListPageReturn.cs` は変えていない**（既存の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` を使った）。P層（`OrdTfController.cs`・`Index.cshtml`・`ordtf-ship.js`）は壊す確かめで一時に変えたが、戻した（14.4）。
- テスト仕様と違う形にした箇所：**private な補助が 4 つ**（`KeptData` を除く 3 つの予定が、詳細から開く手順を `OpenDetailDialogFromSecondPageAsync` に出して 4 つ）。`VanishTargetAsync(d, fromList)` に引数を足した（一覧から開いた道だけ `#pageInfo` を確かめる。4 章のとおり）。

### 14.2 件数と最初の流し

- `--list-tests`（組み立て後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **95**（87＋8）・E2E 全体 **388**（380＋8）・足した 8。**足した 8 だけを選ぶ絞り `Name~ERR_NOTFOUNDで保持したページが残っていたら保持した` は 8 件で、既存の O-6 の 2 件と重ならない**（`Name~保持したページが残っていたら` だと 10 件）。
- **足した 8 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：**12:36:54〜12:37:55、合格 8（41 秒）**。起動の前の確かめ（12:36）：テストのプロセス（iisexpress・testhost・vstest）0・外の E2E 0・物理メモリの空き 約 7.8 GB・件数は始めの値。

### 14.3 壊す確かめの結果

壊したのは `OrdTfController.cs`（C）・`Index.cshtml`（V）・`ordtf-ship.js`（J）。**流したのは、毎回、足した 8 ケース**（`Name~ERR_NOTFOUNDで保持したページが残っていたら保持した`）。組み立ては `dotnet build MVC_Sample.csproj`（`BUILD_EXIT=0`・エラー 0 を読んでから流した。V は C# の組み立てで検査される）。落ちた行は `ListPageReturn.cs` の行（171＝H-2 `#orderList`／172＝H-3 `#orderId`／173＝H-4 `#messageArea`／174＝H-5 `#CustomerID`／175＝H-6 `#pageInfo`／176＝H-7 `#totalCount`／177・52＝H-8 一覧の行／178＝H-9 `#pageNo`／「前へ」183〜186＝H-10〜13／「復帰」193〜197＝H-14〜18）と、`OrdTfShipScreenTests.cs` の行（221＝`ExpectDialogClosedAsync`／1811＝`AssertKeptAfter` の `dialogs`）。時刻は壁、「所要」はテストの所要。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実測） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| W-1 | C:505 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 8/8 | 175（H-6） | `expected '2 / 3 ページ'／But was: '1 / 3 ページ'` | 12:38:11〜12:39:41（1 m 13 s） |
| W-2 | C:492 `model.CustomerID = st.CustomerID;` をコメントに | 8/8 | 174（H-5） | `expected value '<K>'／But was: ''` | 12:40:02〜12:41:38（1 m 20 s） |
| W-3 | C:505 の次に `model.TotalCount += 1;` | 8/8 | 176（H-7） | `expected '全 44 件'／But was: '全 45 件'` | 12:41:53〜12:43:27（1 m 19 s） |
| W-4 | C:505 の次に `model.Rows.RemoveAt(0);` | 8/8 | 52（H-8。177 から） | `expected count '20'／But was: '19'` | 12:43:40〜12:45:16（1 m 20 s） |
| W-5 | V:187 の `value` を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)`、`Back` の `ExecuteSearch` の次に `ViewBag.StalePageNo = true;` | 8/8 | 178（H-9） | `expected value '2'／But was: '3'` | 12:45:33〜12:47:08（1 m 19 s） |
| W-6（S-2＋S-3） | C:506 の `SaveState` の前に `model.PPageNo = st.PageNo + 1;`（hidden も Session も 3） | 8/8（前へ 4・復帰 4） | 前へ：183（H-10）／復帰：193（H-14） | 前へ：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 12:47:22〜12:48:57（1 m 20 s） |
| W-7（E-1） | C:505 → `ExecuteSearch(model, 9999)`（いつも最終ページ） | 8/8 | 175（H-6） | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 12:49:11〜12:50:43（1 m 17 s） |
| W-8（E-3＋E-4） | C:506 の前後：Session だけ 1 ページ目（`model.PPageNo = 1; SaveState`）、その後 hidden だけ最終ページ（`model.PPageNo = model.PTotalPages;`） | 8/8（前へ 4・復帰 4） | 前へ：183（H-10）／復帰：193（H-14） | 前へ：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'` | 12:50:57〜12:52:29（1 m 17 s） |
| W-9 | C:171（`Move`）の `RetainPage` の前に `if (dir == "prev") model.TotalCount += 1;`。C `Back`：Session のカウンタ（`BackCnt`）≥ 2 のとき `model.TotalCount += 1;` | 8/8 | 前へ：184（H-11）／復帰：194（H-15） | `expected '全 44 件'／But was: '全 45 件'` | 12:52:44〜12:54:20（1 m 21 s） |
| W-10 | 同じ場所で `model.Rows.RemoveAt(0);`（`prev`／`BackCnt` ≥ 2） | 8/8 | 前へ：185（H-12）／復帰：195（H-16）（ともに 52 から） | `expected count '20'／But was: '19'` | 12:54:35〜12:56:08（1 m 18 s） |
| W-11 | C `Back`：`BackCnt` ≥ 2 のとき `ViewBag.StalePageNo = true;`（V は W-5 の形） | **4/8**（復帰 4。前へ 4 は合格） | 196（H-17） | `expected value '2'／But was: '3'` | 12:56:22〜12:57:38（1 m 1 s） |
| W-12 | C `Back`：読んだ `PopMessages(TempMessage)` の結果（空でないとき）を Session の別のキー（`OrdTfStale`）にも書き、空のときそこから補う。`Move`（`RetainPage` の前）も同じキーから `model.Messages` に足す | 8/8 | 前へ：186（H-13）／復帰：197（H-18） | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | 12:57:53〜12:59:26（1 m 17 s） |
| W-13 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V の `#messageArea` の部分ビュー（V:101）の直前に `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（`@` なし） | **8/8** | 172（H-3）。**落とせた** | `expected count '0'／But was: '1'` | 12:59:41〜13:01:12（1 m 16 s） |
| W-14 | C:1080 `ShipNotFound` の `PushMessage(TempMessage, OrdTfMessageRow.Error(message));` をコメントに | 8/8 | 173（H-4） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 13:01:25〜13:02:53（1 m 13 s） |
| W-15 | C:1080 の `Error(message)` → `Info(message)` | 8/8 | 173（H-4。種類） | `種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]` | 13:03:07〜13:04:36（1 m 14 s） |
| W-16（同文の重複） | C:1080 を同じ行を 2 回に | **0/8（落とせなかった）** | — | **8 ケースとも合格**。`_OrdTfMessages`（部分ビュー）が「同じ文言は重ねない」（種類＋文言で 1 行にまとめる）ため、同文の重複は画面に出ない（計画の「Core では 2 行出る」は誤りだった。上の 0 章・11 章を直した） | 13:04:49〜13:05:45（40 s） |
| W-16′ | C:1080 の次に、**別の文言**（`message + "（重複）"`）のエラーをもう 1 行積む | 8/8 | 173（H-4） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 対象のデータは存在しません。（重複）]）` | 13:06:06〜13:07:36（1 m 14 s） |
| W-17 | C:1081 `ShipNotFound` の `Url.Action("Back")` → `Url.Action("Login", "Home")` | 8/8 | 171（H-2。`#orderList` が見える） | `Locator expected to be visible`（時間切れの形だが 8 ケースで 1 m 14 s） | 13:07:51〜13:09:22 |
| W-18 | J:40 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 8/8 | 221（`ExpectDialogClosedAsync`。H-1） | `Locator expected to be hidden／unexpected value "visible"`（時間切れの形。1 m 18 s） | 13:09:35〜13:11:08 |
| W-19〜W-22 | C `ShipSave`（:961）・`ShipCancel`（:1022）の `ShipNotFound` の前に、`from == "list"` なら エラーを積まずに `Back` へ・`from == "detail"` なら エラーを積んで `Index` へ（同じ分岐を 2 か所。4 入口を 1 回の組み立てで） | 8/8（4 入口とも別のケースが落ちた） | 173（H-4） | `行の数が違う（期待 1／実際 0）` | 13:11:24〜13:12:55（1 m 17 s） |
| W-23 | J:94 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {` | **4/8**（取消 KP-3・KP-4） | `OrdTfShipScreenTests.cs:1811`（`AssertKeptAfter` の `dialogs`。H-21）。補助の確かめ（表示）は通ってから | `Expected is <System.String[1]>, actual is <List<String>> with 0 elements` | 13:13:08〜13:14:07（43 s） |

**読む先・仕掛けの確かめ（V-K。12.3。Red の段）**：テストの側の一時の変更（`OrdTfShipScreenTests.cs` に一時のテスト `VKtmp_K4` と、共有の private の期待の一時の変更。戻した）。

| # | 一時の変更 | 結果（流した時刻・所要） |
| --- | --- | --- |
| V-K3＋V-K6＋V-K4 | `AssertKeptAfter` の `CountOrdersOfCustomer` の期待を 44 → 45（V-K3）。**同じ組み立て・同じ流し（9 ケース）**で、`OpenDetailDialogFromSecondPageAsync` の `#orderId` の期待を `ids[23]` に（V-K6）、一時のテスト `VKtmp_K4`（対象を消してから `OpenRowDialogAsync(target)`）を足した | 9/9 が落ちた（13:14:35〜13:15:57。所要 1 m 5 s）。V-K3：一覧から開いた KP-1・KP-3 の 4 ケースが `Expected: 45／But was: 44`（`AssertKeptAfter`。表示の確かめを通ってから）。V-K6：詳細から開いた KP-2・KP-4 の 4 ケースが `#orderId`：`expected '<ids[23]>'／But was: '<ids[24]>'`（`OpenDetailDialogFromSecondPageAsync`。詳細を開く手順が、`ids[24]` の詳細を開いていること）。V-K4：`OpenRowDialogAsync` の `#shipDialog` が見えるまで（`OrdTfShipScreenTests.cs:165`）：`Locator expected to be visible`（12 秒。**意図した道〔確定・取消の ERR-NOTFOUND〕に入ったことを、操作の前の確かめが見分ける**） |
| V-K5 | `AssertKeptAfter` の在庫の期待を 10 → 9（別の組み立て・別の流し。共通の private なので KP-1〜KP-4 の 8 ケース） | 8/8 が `Expected: 9／But was: 10`（`OrdTfShipScreenTests.cs:1808`。**`GetUnitsInStock(p)` がテストの作った商品 P の在庫を読んでいる**）。13:16:16〜13:17:15（所要 44 s） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**落とせなかったもの**：(1) **W-16（同文の重複）**：`_OrdTfMessages` が同じ種類・同じ文言を 1 行にまとめる作り。**W-16′（別の文言）で、H-4 の「1 行だけ」が落ちる**ことを示した。(2) **H-19（在庫 = 10）は受動の期待**（アプリを壊して落とす方法が無い。司令役の取り決め）。読む先は V-K5 で示した。
- **補助（`ListPageReturn.cs`）を変えないので、ケース 1・3 の V-K1・V-K2（補助を既存の画面に直接呼ぶ陽性・陰性の対照）は作らなかった**（12.3 のとおり。41 回目に読む先を確かめ済み）。
- 壊し方が手前の前提（開く画面・件数）で先に落ちたものは無い。時間切れの形（W-17・W-18）も 1 ケース約 8〜10 秒で、8 ケースとも 1 分 20 秒以内に収まった。**2 分を超えた流しは無い**（壁は 1 分 30 秒前後）。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`367fcc38c09d9bda95e576cb007303ce`〔C〕・`c9ad2dcd3cfddd0cf84c552fec10fefc`〔V〕・`73304d0ca66f7af08efbad5e76a0fb09`〔J〕）。更新時刻を今にして組み直した（`BUILD_EXIT=0`・エラー 0）。テストのファイルは、V-K の一時の変更の前の版（`md5` `33698806510ed06b96bdbe5e8762cbde`）に戻し、`VKtmp`・`TEMP-VK` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `OrdTfShipScreenTests.cs` だけ（P層・`ListPageReturn.cs` は無変更）。
- `OrdTfShipScreenTests` を 5 回に分けて流した（`--list-tests --filter` で数えて 28＋24＋20＋15＋8＝95＝クラスの全体。名前の和集合も 95 で、漏れ・重なり無し）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_`（足した 8 を除く） | 28 | 合格 28 | 13:17:57〜13:19:45（1 m 32 s） |
| B | `取消_`・`出荷_`・`一覧_`・`詳細_`（`確定_` と足した 8 を除く） | 24 | 合格 24 | 13:19:54〜13:21:29（1 m 20 s） |
| C | `閉じる_`（`確定_` を除く） | 20 | 合格 20 | 13:21:38〜13:23:01（1 m 9 s） |
| D | `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 15 | 合格 15 | 13:23:13〜13:24:15（48 s） |
| E | 足した 8 | 8 | 合格 8 | 13:24:25〜13:25:20（40 s） |

- 起動の前の確かめ（各回の前後。別のコマンド。テストのプロセス〔iisexpress・testhost・vstest〕0・外の E2E 0・物理メモリの空き 約 7.5〜7.8 GB）で、途中に始まった外のプロセスは無かった（残っていたのは、組み立てで使った自分の `MSBuild.exe` の待機のプロセスだけ。報告の前に止めた）。揺れ：0。
- 件数（`scripts/db-counts.ps1`）：始め（12:36）・終わり（13:25）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **W-16（同文の重複）は落とせなかった**（`_OrdTfMessages` が同文を 1 行にまとめる）。計画の「Core だけで作れる壊し方」は誤りで、W-16′（別の文言）に直した（0 章・11 章・12.2 の W-16 の行・対応表を直した）。
2. **V-K1・V-K2 は作らなかった**（補助を変えない。12.3 のとおり）。**V-K3＋V-K6＋V-K4 を 1 回の組み立て・9 ケースで流した**（落ちるケースが重ならない：V-K3＝一覧起点 4、V-K6＝詳細起点 4、V-K4＝1）。**V-K5 は共通の private なので 8 ケース**で落ちた。
3. **W-6（S-2＋S-3）・W-8（E-3＋E-4）は、1 回の変更で 2 つの保持を壊した**（「前へ」は hidden だけ、「復帰」は Session だけを読むので、落ちた行〔183／193〕で分かる）。
