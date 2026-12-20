# テスト仕様：出荷ダイアログの確定・取消の成功の後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-91・28）・ケース 2 OrdTfShipReloadKept（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-201`・`205`・`402`・`403`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）・`HLD/UI_FlowList.md`（F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`19`・`28`・`51`・`52`・`55`・`91`・`104`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」（同時に当たるメッセージ）・「MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` はケース 1 で読んだ。この回も同じ決まりを使う）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipReloadKept.md`。
形の参考（**期待は仕様と規約から起こした**）：42 回目の [OrdTfShipNotFoundKept のケース 2](./test3-testfirst-OrdTfShipNotFoundKept-mvc-core-tests.md)（45 件・3 ページの盤面・既存の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`・壊す確かめの実測）と、その回の[決定のレポートの決定 1](./test3-testfirst-OrdTfShipNotFoundKept-decisions.md)（盤面を 45 件・3 ページにする範囲の取り決め。代行が認めた）、40 回目の既存のケース `確定_詳細の再読み込みのERR_NOTFOUND…`（成功の後に消す仕掛け）。ケース 1・3 のテスト仕様は**書き方（壊す確かめの当て方・落ち方を省略しない・表の `|` の逃がし・一意でない文の置き換えの注意）だけ**を使い、ケース 2 の作り〔非同期・`TempData`〔Cookie〕に JSON の行の一覧・Session に JSON の一覧状態・`ModelState.Clear`〕は、このケースの E2E と P層を読んで 1 件ずつ突き合わせた。決定のレポート：[test3-testfirst-OrdTfShipReloadKept-decisions.md](./test3-testfirst-OrdTfShipReloadKept-decisions.md)（司令役が書く）。

対象：詳細から開いた出荷ダイアログの確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が**成功**し（手順 7 のコミット・8 の完了メッセージ）、呼び出し元の詳細の再読み込み（手順 9・`EV-ORD-201`）の前に受注が消えていて `ERR-NOTFOUND` になって一覧へ戻るとき、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2・エラーと完了の情報の 2 行）を、**確定・取消の 2 つの道**で確かめる。ケース 2 の `OrdTfShipScreenTests` に足す（4 ケース）。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、太字の 2 つ以外の道（11 章）。

> **この回の根拠の ID**：`EV-ORD-402`・`403`（手順 7〜9）・`EV-ORD-201`（手順 1 の `ERR-NOTFOUND`）・`ERR-NOTFOUND`（共通仕様 7 節）・F-4・`DEC-ORD-91`（成功の後の詳細の再読み込みの `ERR-NOTFOUND`：エラーと完了の情報の 2 行）・`DEC-ORD-28`（保持された一覧状態で戻る）・`DEC-ORD-04`・`19`（保持する条件）・`DEC-ORD-55`（完了は情報）・`DEC-CMN-08`・`17`、規約「同時に当たるメッセージ」。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（2 行のメッセージを確かめる補助を `ListPageReturn.cs` に足すこと・確定・取消がコミットされた確かめ方）は 4・8 章に書いた。**範囲の取り決めを変える必要は無い**（盤面は 42 回目の決定 1 のとおり 45 件・3 ページ。13 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` に 2 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）と、そのクラスの private な補助 1 つ、共通の補助 `ListPageReturn.cs` に**足すだけ**の 1 つのメソッド（8 章。**既存のメソッドは 1 行も変えない**）。
- **P層・B層・SQL・`Shared\`・JS・CSS・ビューは変えない**。段 1 で `Controllers\OrdTfController.cs`（`ShipSave`〔:943。成功は :957 の `ShipDone`〕・`ShipCancel`〔:1009。成功は :1018〕・`ShipDone`〔:1066〕・`Detail`〔:418〕・`PushMessage`〔:395〕・`PopMessages`〔:405〕・`Back`〔:480〕・`BackWithMessage`〔:1095〕）を読み、**詳細から開いた確定・取消の成功は、`ShipDone(from = "detail")` が `PushMessage(TempDetailMessage, 情報)`（`TempData` に JSON の行の一覧）＋JSON の redirect（`Detail`）を返す（:1068〜1071）→ script が移る → `Detail` が `ERR-NOTFOUND`（受注が無い）→ `TempDetailMessage` の情報行を `PushMessage(TempMessage, …)` で一覧へ移し（:427〜430）、`TempData.Remove(TempDetailMessage)`（:432）、`BackWithMessage(rv.ErrorMessage, true)`（:433。`TempMessage` にエラーを足して `RedirectToAction("Back")`）→ `Back`（保持した一覧状態〔Session の JSON〕で再検索し、`PopMessages(TempMessage)` を出す。:497〜506）** と確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Detail`・`Back`）。
- **ケース 2（Core）の作りがケース 1 と違うところ**：(1) ケース 1（net48 MVC）は同期・`TempData` に行の一覧、ケース 2 は非同期（`await … DoBusinessLogicAsync`）・`TempData` に **JSON の文字列**（`Cookie`）・Session に JSON の一覧状態。壊し方は文を一意に置き換えるので、行番号と文で書く（12.2）。(2) **ダイアログは同じ文書の中の重なり**（`#shipDialog`）で、1 つの `page` だけ。ケース 3 のような別のウィンドウはない。ただし **`#messageArea`・`#orderId` は詳細・編集・帳票・一覧に同名がある**ので、補助が読む先（一覧）を、Red の段で既存の画面を使って確かめる（12.3）。(3) **盤面は 45 件・3 ページ**（42 回目の決定 1）：2 ページ目の先頭（i = 25）を消すと総件数 44・3 ページで、**「復帰」は受注を足さずに**保持の食い違い（3 / 3 ページ）を見分けられる。(4) 取消の確認は `window.confirm`（`dialogs` に記録）。(5) **既存の `ExpectKeptPageReturnAsync` はメッセージの行を引数に取らず、エラー 1 行だけを期待する**（4 章・8 章）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S（確定だけ）・商品 P（在庫 10）・K の受注 45 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 25。`ids[24]`）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 25**＝テストが作った行（消す仕掛けは 7 章）。取消の対象は出荷済（`TestData.SetShippedDate(target, Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。2026-12-21 03:23 に取った値は同じ。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。DB のコンテナ（`localservicesondocker-sqlserver-1`）は Up 3 days。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧 `#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細 `#orderId`・`#btnShip`・`#btnBack`。出荷ダイアログ `#shipDialog`・`#shipMain1`（確定）・`#shipMain2`（取消）。
- `ERR-NOTFOUND` のメッセージ `対象のデータは存在しません。`（`MsgNotFound`）。完了の情報：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。`window.confirm`。承認される）。
- **盤面**（42 回目のケース 2・決定 1 と同じ）：K の受注 45 件（ページの大きさ 20。1 ページ目 = i = 45〜26、**2 ページ目 = i = 25〜6 の 20 行**、3 ページ目 = i = 5〜1）。「次へ」で「2 / 3 ページ」・「全 45 件」にして、2 ページ目の先頭（i = 25）の詳細を開き、出荷ダイアログを開く。**確定・取消が成功した後、詳細の再読み込みの前に** i = 25 が消える。消えた後は総件数 44・3 ページ（2 ページ目 = i = 24〜5 の 20 行）で、**保持した 2 ページ目は残る**。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-21。`verify` の `1d232d5`）

メソッド名を `grep` で拾い、:1268・:1596・:1614・:1638・:1739 と 42 回目に足した KP の 4 メソッド（:1814〜）を読んだ。**代行役の表と同じだった。ただし 2 点、記述が足りない点がある（下の ※）**。

| 道（詳細から開いた出荷ダイアログ） | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（41 件・3 ページ目。40 回目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| **確定の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い**（42 回目の KP-1〜KP-4＝確定・取消そのものの `ERR-NOTFOUND` だけが「残っていたら」を名前に持つ） | ある：`確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:1614`。前へ・復帰） | ある（※1）：`確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない`（`:1268`。`確定`） |
| **取消の成功の後の詳細の再読み込みの ERR-NOTFOUND** | **無い** | ある：`取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す`（`:1638`） | ある（※1）：同上の `取消` |
| 閉じるの後の詳細の再読み込みの ERR-NOTFOUND（参考。範囲外） | **ある**（41 回目の O-6。ケース 2 だけ）：`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る`（`:1739`。前へ・復帰。45 件・3 ページ。**閉じるは更新しないので、エラー 1 行だけ**を期待し、既存の `ExpectKeptPageReturnAsync` を使う）。**入口が別**（閉じる＝`#btnShipClose`。この回は確定・取消の成功の後で、完了の情報が加わる 2 行） | ある：`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（`:1596`） | **無い**（※2。`grep` で確かめた。ケース 1・3 にある `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND` に当たるメソッドは、ケース 2 に無い） |

- ※1 `:1268` は K の受注 2 件（`e.O` と `o2`）で、消した後に残る 1 件（`o2`）の詳細へ進めて次の画面に完了の知らせが残らないことを見るケースである。**`#totalCount`・`#pageInfo`・保持したページの確かめは無く**（`#messageArea` の 2 行・`#CustomerID`・`RowOf(e.O)` が 0 件・`RowOf(o2)` が 1 件・在庫・次の画面の知らせだけ）、「全 1 件」を確かめていない。呼び方は同じ道（`ShipDone` → `Detail` が `ERR-NOTFOUND`）。ケースの趣旨は変えない。
- ※2 代行役の表は「閉じるの後の 1 ページ・全 1 件の形」を「ケース 1・3 にある」と書いており、ケース 2 には無い（範囲外。11 章に書く）。
- このケースの足す範囲（太字の 2 つ）は、残る形が**どちらも無い**ので、**2 つとも足す**。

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
| DEC-ORD-52 | **確定・取消そのものが** `ERR-NOTFOUND` になったときの戻り先（DEC-ORD-91 の理由に「成功の後の再読み込みはこの決定で補う」とある） | 当たらない（この回は確定・取消が成功する。戻り先の一覧・保持された一覧状態は DEC-ORD-28 と同じ） | `[Basis]` には付けない（40 回目の既存ケース・ケース 1・3 と同じ）。42 回目の KP との**入り方の違い**（完了の行が出る）の確かめに使う |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たる | 完了の行が `Info` |
| DEC-ORD-06・23・104・111 | ページが無くなっていたら最終ページ | **当たらない**（この回は残る形。無くなる形は 40 回目が確かめた） | — |
| DEC-ORD-51 | ダイアログを閉じた後の再検索（一覧から開いた形）は保持された一覧状態 | 当たらない（詳細から開いた形） | — |
| DEC-ORD-112 | 受注が消された後に検証の違反になる入力で押したときの先後は定めない | 当たらない（入力は有効：出荷日 2198-05-01 は受注日 2198/01/26 以降。送料は変えない） | — |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | `#pageNo` |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作（ページ移動・詳細からの復帰）の後に残さない | 当たる | 「前へ」「復帰」の後に `#messageArea` が空 |
| DEC-CMN-20 | 詳細の知らせを詳細での次の操作の後に残さない | 当たらない（戻り先は一覧。詳細の完了の知らせは一覧へ移る＝DEC-ORD-91） | — |
| 規約「同時に当たるメッセージ」 | 同時に当たるメッセージをすべて出す。1 件 1 行・**エラー → 警告 → 情報の順**・同じ文言は重ねない | 当たる（`ERR-NOTFOUND` のエラーと完了の情報の 2 行。警告・0 件の知らせは当たらない） | `#messageArea` = `ErrorRow(MsgNotFound)`・`InfoRow(完了)` の **2 行だけ** |

## 4. ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：既存の private な `NewKept(shipped)`（42 回目）をそのまま使う：`k`・`s`・`p`（在庫 10）・`ids`（45 件）・`target = ids[24]`（2 ページ目の先頭。i = 25）・`data.NewDetail(target, p, 10.00m, 1, 0f)`、取消は `shipped = true`（出荷済）。
**盤面を開く**：`OpenSecondPageAsync(page, k, ids)`（既存。検索 → 「次へ」→「2 / 3 ページ」「全 45 件」・一覧 20 行 = i = 25〜6）→ 既存の private な `OpenDetailDialogFromSecondPageAsync(d)`（2 ページ目の先頭行の受注 ID のリンク → 詳細 `#orderId` = `target` → `#btnShip` → `#shipDialog` が見える）。確定は `FillShipAsync("2198-05-01", s, null)`、取消は `#shipMain2` が活性。
**成功の後に受注を消す仕掛け**：`RouteDeleteAfterFirstPostAsync(page, hook, target, () => Interlocked.Exchange(ref hooked, 1))`（`ListPageReturn.cs` の既存。確定・取消の POST の最初の 1 回をサーバにコミットさせてから受注を消し、成功の応答を返す。`onFired` で `hooked` の印を立てる。1 つの page に 1 回だけ呼ぶ。ダイアログを開いた**後**・確定（取消）を押す**前**に仕込む）。**押した後に `Assert.That(hooked, Is.EqualTo(1))`**（仕掛けが働いた確かめ。40 回目の既存のケースと同じ）。

**2 行のメッセージを確かめる位置（実装の決定。理由）**：**一覧へ戻った直後（保持の確かめ「前へ」「復帰」の前）に、親の一覧の `#messageArea` を、新しい補助 `ExpectKeptPageReturnWithMessagesAsync` の中で確かめる**（8 章）。理由：(1) 既存の `ExpectKeptPageReturnAsync` は戻った直後の `#messageArea` を `ErrorRow(MsgNotFound)` の **1 行だけ**と固定しており（`ListPageReturn.cs:173`）、2 行（エラー＋完了の情報）では**その補助の最初の確かめで落ちる**。(2) 呼び出し側で補助の**前**に 2 行を確かめても、補助が 1 行を期待して落ちる。補助の**後**では、「前へ」「復帰」の中で別の一覧に移っており（「前へ」の後は `#messageArea` が空、「復帰」では詳細を経て再び一覧）、**戻った直後の 2 行は確かめられない**（DEC-CMN-17 で消える）。(3) 位置が前か後かで読む画面が変わる：戻った直後は一覧、「復帰」の途中は詳細（`#messageArea` が同名で別の画面）。**同じ名前の領域を読み間違えない**ように、補助の中で一覧の `#orderList` が見えてから `#messageArea` を読む（既存の補助と同じ順）。(4) 既存の補助を**変えない**（ほかの呼び出し元〔O-6 と KP の 8 ケース〕に影響しない）ため、**別の名前の補助を足す**（共通の `ListPageReturn.cs` に。クラスに写さない）。

**補助の呼び出し**：`ExpectKeptPageReturnWithMessagesAsync(page, k, ids, check, afterDisplay, ErrorRow(MsgNotFound), InfoRow(完了))`（新規。8 章）。戻った一覧の期待（42 回目のケース 2 の H-2〜H-18 と同じ。**変えるのは H-4 の行と、afterDisplay を取ること**）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | `#shipDialog` が閉じている（呼び出し側の `ExpectDialogClosedAsync()`。補助の外） | EV-ORD-402・403 手順 8 |
| H-2 | `#orderList` が見える（詳細でなく一覧） | EV-ORD-201（`ERR-NOTFOUND`）・F-4・DEC-ORD-91 |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| **H-4** | `#messageArea` = `ErrorRow(MsgNotFound)` と `InfoRow(完了)` の **2 行だけ**（種類・並びはエラー → 情報。警告・0 件の知らせは出ない） | **DEC-ORD-91**・DEC-ORD-55・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28 |
| H-6 | `#pageInfo` =「2 / 3 ページ」（保持したページが残る） | DEC-ORD-28 |
| H-7 | `#totalCount` =「全 44 件」（1 減る） | EV-ORD-201 手順 1（消された）・DEC-ORD-28（再検索） |
| H-8 | 一覧 20 行 = i = 24〜5（消した受注 i = 25 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 45〜26・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | **受注は足さない**（総件数 44・3 ページのまま）。先頭行（i = 24）の詳細 → `#orderId` = i = 24 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 24〜5・`#pageNo` = `2`・`#messageArea` が空 | DEC-ORD-19（Session に保持したページが 2。3 ページあるので、保持が 3 なら「3 / 3」で食い違いが見える）・DEC-CMN-08・17 |

`afterDisplay`（H-9 の直後。「前へ」「復帰」の前。**新しい private な補助 `AssertKeptCommittedAfter(KeptData d, bool cancel)`** が行う）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| **H-19'** | `TestData.GetUnitsInStock(p)` = **確定 9／取消 11**（確定は引き落とし、取消は戻し。**確定・取消がコミットされた**ことの確かめ。消した受注は DB に無いので、テストが作った商品で見る） | EV-ORD-402 手順 4-3・7／EV-ORD-403 手順 5・7（OD-T5）・DEC-ORD-91（「コミットされ在庫も変わっている」） |
| H-20 | `CountOrdersOfCustomer(k)` = 44・`CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（成功の後の消去）の確かめ |
| H-21 | **取消だけ**：`dialogs`（確認ダイアログの記録）= `[MsgCancelConfirm]` の 1 件（確認が出て、承認して取消が送られた） | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| RK-1 | `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(false)` → `OpenSecondPageAsync` → `OpenDetailDialogFromSecondPageAsync` | `FillShipAsync` → `RouteDeleteAfterFirstPostAsync` → `#shipMain1` → `ExpectDialogClosedAsync()` → 補助 → `hooked` = 1 | `EV-ORD-402`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| RK-2 | `取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻り完了の知らせも出す` | `NewKept(true)` → 同じ → `#shipMain2` が活性 | `RouteDeleteAfterFirstPostAsync` → `#shipMain2`（確認は承認）→ `ExpectDialogClosedAsync()` → 補助 → `hooked` = 1 | `EV-ORD-403`・`EV-ORD-205`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-91`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**。`DEC-ORD-52` は付けない（3 章）。取消の `afterDisplay` の `dialogs` の確かめの根拠は `EV-ORD-403`（手順 1）。
- **確定・取消そのものの `ERR-NOTFOUND` の道（42 回目の KP）に入っていないことが、戻りの `#messageArea` の完了の行（H-4）と在庫の変化（H-19'）で分かる**：KP では完了の行が出ず（エラー 1 行）、在庫は 10 のまま。ここは 2 行で、在庫は 9／11。
- **写し元との違い（1 件ずつ突き合わせた）**：
  - 42 回目のケース 2 の KP-2（確定・詳細から）との違い：(1) 消すのが押す**前**（`TestData.DeleteOrder` を直接）→ **コミット後**（`RouteDeleteAfterFirstPostAsync`）、(2) 補助が既存の `ExpectKeptPageReturnAsync`（エラー 1 行固定）→ **新規の `ExpectKeptPageReturnWithMessagesAsync`**（2 行・afterDisplay）、(3) `afterDisplay` の在庫が 10 のまま（受動の期待）→ **9／11（コミットされた。受動でない）**、(4) 消した直後の `Assert`（`CountOrdersOfCustomer` = 44）は**無い**（仕掛けが POST の応答の途中で消すので置けない。H-20 が戻りの後に見る）、(5) 一覧から開く道は**無い**、(6) `hooked` の確かめが加わる。
  - 40 回目のケース 2 の `確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら…`（`:1614`）との違い：(1) 盤面が 41 件・3 ページ目の 1 行（`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`。「復帰」で受注を 20 件足す）→ **45 件・3 ページの 2 ページ目の先頭**（`OpenSecondPageAsync`・`OpenDetailDialogFromSecondPageAsync`・新規の補助。戻りは「2 / 3 ページ」「全 44 件」・一覧 20 行・`#pageNo` = 2 で、最終ページへの寄せではない。「復帰」は受注を足さない）、(2) `afterDisplay`（在庫・件数・`dialogs`）が**加わる**（40 回目は `afterDisplay` を取らず在庫も見ない）、(3) 商品 P の `mark` が 'A' → 'P'。
  - ケース 1・3 のテスト仕様との違い（形を写していない確かめ）：ケース 1・3 の `ExpectKeptPageReturnAsync` は `params MsgRow[] rows` を取るので 2 行を渡せるが、ケース 2 の既存の補助は取らない（上のとおり、別の名前の補助を足す）。ケース 1・3 は 25 件・2 ページ（「復帰」で受注を足す）、ケース 2 は 45 件・3 ページ（足さない）。ケース 2 の取消の確認は `window.confirm`（`dialogs`）で、ケース 1 と同じ。
- 件数：足すケース 4（RK-1・RK-2 × 2）。`OrdTfShipScreenTests` は 95 → 99 ケース、E2E の全体は 388 → 392（**段 1 で `--list-tests` を数えた：クラス 95・全体 388**。足した 4 の後の値は段 2 で数える）。

## 5. 保持しているページ番号を「前へ」・「復帰」でも確かめるか（決めた：確かめる）

**決めた（実装の決定。理由）**：2 つの道とも、「前へ」と「復帰」の 2 ケースを作る（40・42 回目と同じ。計 4 ケース）。

- 戻った一覧の**表示**は、保持したページが残る形では「2 / 3 ページ」で、表示を見るだけでは**保持しているページ番号が 2 か、ほかの値か**が分からない場合がある（保持が最終ページの 3 なら「3 / 3 ページ」で見分けられるが、保持が 1 や総ページ数以上の値のときの寄せ方で同じ表示になりうる）。**保持は 2 つある**：画面の hidden（`PPageNo`。「前へ」「次へ」はこの値から移る）と Session の一覧状態（`Back` と詳細から「戻る」が読む値）。別々の状態なので、片方の確かめでは、もう片方の食い違いを見逃す。
  - 「前へ」：hidden が 2 → 1 ページ目に移る（保持が 3 なら 2 ページ目へ移るので見分けられる）。
  - 「復帰」：Session の 2 を、詳細を経て `#btnBack`（`Back`）で戻して「2 / 3 ページ」と見る（**3 ページの盤面なので、受注を足さずに**、保持が 3 なら「3 / 3」、1 なら「1 / 3」になって見分けられる）。
- 費用は小さい。**どちらも確かめない案は退けた**：表示だけでは、保持の食い違いが通ってしまう。

## 6. 道の選び方（39 回目の線：入口が道ごとに別なら代表で済ませない）

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 詳細から × 成功の後の詳細の再読み込みの `ERR-NOTFOUND` | 詳細の `#btnShip` → `Ship`（from = detail）→ `#shipMain1` → `ShipSave`（`OrdTfController.cs:943`。成功は :957 の `ShipDone`）→ `from == "detail"` なら `PushMessage(TempDetailMessage, 情報)`（:1070）＋JSON の redirect（`Detail`）→ `Detail`（:418）が `ERR-NOTFOUND` → 情報行を `PushMessage(TempMessage, …)`（:429）・`BackWithMessage(エラー)`（:433） | `Back`（:480。保持した一覧状態で再検索し、`PopMessages(TempMessage)` を出す） | **確かめる（RK-1）** |
| 2 | 取消 × 詳細から × 同上 | `#shipMain2` → script の確認（`ordtf-ship.js:94`）→ `ShipCancel`（:1009。成功は :1018 の `ShipDone`）→ 同じ | `Back` | **確かめる（RK-2）**（確定と**別のメソッド・別の確認の経路・別の文言**。`ShipDone`・`Detail`・`Back` は共通だが、完了の文言と確認の経路が別なので代表で済ませない。12 章の Z-3・Z-4） |
| 3 | 確定・取消 × 一覧から × 成功の後 | `ShipDone(from = "list")` → `PushMessage(TempMessage, 情報)`＋redirect（`Back`） | `Back` | **作らない**（成功の後の再読み込みは再検索で、`ERR-NOTFOUND` にならない。保持したページが無くなる形は 41 回目の `確定_一覧からの成功の後に…`） |
| 4 | 閉じる × 詳細から × 詳細の再読み込みの `ERR-NOTFOUND` | `#btnShipClose`（script が `data-detail-url`）→ `Detail` | `Back` | **作らない**（範囲外。既存の O-6〔ケース 2〕。2 章・11 章） |
| 5 | 確定・取消そのものの `ERR-NOTFOUND` | `ShipNotFound` | `Back` | **作らない**（既存：42 回目の KP） |
| 6 | 詳細の再読み込みの `ERR-NOTFOUND`（出荷以外：編集の保存・削除） | `Save`・`Delete` | `Back` | **作らない**（範囲外：出荷ダイアログではない） |

**代表で済ませたものは無い**（確定・取消の 2 道とも別のケース。計 4 ケース）。

## 7. 仕掛け（意図した道を通り、確定・取消そのものの ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 25）だけ**。**確定・取消の POST の最初の 1 回がサーバでコミットされた後**・応答をページへ返す前に消す（`RouteDeleteAfterFirstPostAsync`。`FetchAsync` のあと `DeleteOrder`、`onFired`、`FulfillAsync`）。したがって確定・取消そのものは成功し（`ShipDone`）、その後の詳細の再読み込み（`Detail`）が `ERR-NOTFOUND` になる。仕掛けを仕込むのは、ダイアログが見えた後・`FillShipAsync` の後（確定）／`#shipMain2` が活性になった後（取消）で、それまでの POST（検索・「次へ」）は route の外（仕込む前）なので、**最初の POST は確定・取消**になる（`hooked` の確かめがある）。
2. 取消は、`#shipMain2` が活性なのを確かめてから仕掛ける（出荷済で開いたことの確かめ）。確認は `window.confirm`（承認）で、POST は 1 回。
3. **意図した道に入ったことの確かめ**：戻りの `#messageArea` が**エラー＋完了の情報の 2 行**（H-4。確定・取消そのものの `ERR-NOTFOUND` なら完了の行が無い）・在庫が 9／11（H-19'。確定・取消が `ERR-NOTFOUND` ならロールバックされ在庫は 10）・`CountOrders(target)` = 0（H-20）・`hooked` = 1。
4. **コミットの確かめ方（実装の決定）**：消した受注は DB に無いので、**テストが作った商品 P の在庫**（確定 10 → 9・取消（出荷済）10 → 11。数量 1・`EV-ORD-402` 手順 4-3・`403` 手順 5）で確かめる。**H-19' は 42 回目の H-19 と違い受動の期待でない**（確定・取消がコミットされなければ在庫が動かない）。
5. **route の中の例外は `hook` に控え、`TearDown` で失敗にする**（既存）。

## 8. 補助

- **`ListPageReturn.cs` に 1 つだけ足す**（既存のメソッドは 1 行も変えない・消さない・呼び出しも変えない）：

| 足すもの（`ListPageReturn`） | 内容 |
| --- | --- |
| `ExpectKeptPageReturnWithMessagesAsync(IPage page, string k, List<int> ids, string check, Action afterDisplay, params MsgRow[] rows)` | 4 章の H-2〜H-18（`afterDisplay` は H-9 の直後。無ければ `null`）。**既存の `ExpectKeptPageReturnAsync` と同じ盤面・同じ値**（45 件・3 ページ。「2 / 3 ページ」「全 44 件」・一覧 20 行 = i = 24〜5・`#pageNo` = 2・「前へ」は「1 / 3 ページ」・i = 45〜26・「復帰」は先頭行 i = 24 の詳細 → `#btnBack`）で、**違いは `#messageArea` の期待が `rows`（無ければ空・あればその行）と、`afterDisplay` を取ること**だけ。`check` は「前へ」「復帰」以外は `Assert.Fail`。「復帰」で受注は足さない。**既存の補助を呼ばず、同じ書き方で書く**（既存を変えない・既存の呼び出し元に影響しないため。共通化の写しの解消は範囲の表に無いので作らない＝11 章） |

- クラスの private な補助を 1 つ足す：`AssertKeptCommittedAfter(KeptData d, bool cancel)`（H-19'・H-20・H-21 をまとめる。**在庫が `cancel ? 11 : 9`**、件数 44・`CountOrders(target)` = 0、取消は `dialogs`）。42 回目の `AssertKeptAfter`〔在庫 10 のまま〕は KP が使うので変えない。`NewKept`・`KeptData`・`OpenDetailDialogFromSecondPageAsync` は既存を使う。新しい名前は、クラスのどの private なメソッドとも重ならない（段 2 で `grep` して確かめる）。
- **既存の補助（`ExpectKeptPageReturnAsync`・`OpenSecondPageAsync`・`RouteDeleteAfterFirstPostAsync` など）の振る舞いを変える必要は無い**。変える必要が出たら、作らずに申告する。今のところ出ていない。
- **足した補助の読む先**（`#messageArea`・`#orderId`・`#orderList` は詳細・編集・帳票・一覧に同名がある）を、Red の段で既存の画面を使って確かめる（12.3 の V-K1・V-K2）。

## 9. 作らないケースと理由

6 章の 3〜6 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形に `#totalCount`・保持したページを足す**：既存（`:1268`）の趣旨（古い完了メッセージが残らない）と別。範囲外。
- **「復帰」の途中の詳細（i = 24）に、古い完了メッセージが出ないこと**：作らない。同じ経路（`Detail` の `ERR-NOTFOUND` の枝が `TempData.Remove(TempDetailMessage)`〔`OrdTfController.cs:432`〕で消してから戻す）を既存の `:1268` が次の詳細で確かめている（`:1330`〜`1334`。ページの形に依らない）。足すなら新しい補助が要り（新しい補助は詳細の `#messageArea` を見ない）、範囲の期待の例に無い（11 章）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」**：未出荷からの確定を代表にする（`ShipSave` は同じ :957。表示時点の別は B層に渡るだけ。`EV-ORD-402` 手順 8・9 は表示時点の別に依らず同じ）。範囲の外。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-91`・`28`・`04`・`19`・`55`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`201`・`205`・`ERR-NOTFOUND`・F-4）と規約（同時に当たるメッセージ）から起こせた（戻り先・表示するページ・保持しているページ番号〔2〕・エラーと完了の情報の 2 行・エラー → 情報の並び）。`DEC-ORD-91` は「戻った一覧の共通メッセージ領域に、エラーと完了の情報の 2 行を出す」と決めるが、**ページが残るか無くなるかは決めていない**。残る形は `DEC-ORD-28`（保持された一覧状態で戻る。対象に `EV-ORD-201`）がそのまま決める（無くなる形だけ `DEC-ORD-104`・`23`）。

## 11. 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

- **閉じるの後の詳細の再読み込みの `ERR-NOTFOUND` で、1 ページ・全 1 件の形がケース 2 に無い**（2 章 ※2。ケース 1・3 にはある。代行役の表は「ケース 1・3 にある」と書いている）。ページを保持していることを確かめない形で、この回の目的の外。
- **閉じるの後の残る形（O-6）はケース 2 にある**（41 回目。エラー 1 行を既存の `ExpectKeptPageReturnAsync` で確かめる）。確定・取消の成功の後（この回）とは入口が別。**入口を共通にする（O-6 も新しい補助で確かめる）ことは、既存の補助・既存のケースを変えるので作らない**。
- **ページが残る形の詳細の再読み込みの `ERR-NOTFOUND` で、「復帰」の途中の詳細に古い完了メッセージが出ないことの確かめが無い**：同じ経路を既存の `:1268` が確かめていて、ページの形に依らない。足すなら新しい補助が要り、範囲の期待の例に無い（9 章）。
- **既存の `確定_取消_再読み込みの前に受注が消されても…`（`:1268`）は、「全 1 件」「ページ」を確かめない**（2 章の ※1）。趣旨の確かめは足りている。変えない。
- **範囲の表に無い補助の写し**：新しい補助は、既存の `ExpectKeptPageReturnAsync` と**値と書き方が同じ写し**を 1 つ増やす（既存を変えないため）。補助の写しの共通化（既存の補助を新しい補助へ寄せる）は、範囲の表に無いので作らない。作者が記録だけにした。
- **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。既存の `閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` などが確かめている）。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **RK-1・RK-2 の 4 ケースは、最初から通る見込み**（`OrdTfController.cs` を読んで、6 章のとおり、成功の後の詳細の再読み込みの `ERR-NOTFOUND` が `Back` を通ると確かめた。40 回目の同じ道の既存のケースが、最終ページの形で通っている）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめの決まり**（`references/break-checks.md`。ケース 1 で読んだ）：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenSecondPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らない）。(2) 知らせが次の操作で消えることの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（W-12）。(3) 「復帰」の 2 回目以降の `Back` だけ壊す形は、`Back` の回数（Session のカウンタ）で分ける。(4) **B層（`Shared\`）は一時にも変えない**（在庫の確かめも P層だけで落とす。Z-S1'・Z-S2'）。(5) V に Razor を書くときは、コードのブロックの中に `@` を付けない（ケース 1 の段 2 で破った。`@if` と書かず `if (…) { <span …></span> }`）。(6) **同じ文が 2 か所にあるときは、一意に置き換えられない**（ケース 1 の Z-2・ケース 3 の Z-2 と同じ）：`BackWithMessage(rv.ErrorMessage, true);` は `Detail`〔:433〕・`Delete`・保存・編集にあるので、**一意な前後の行**を使う（12.2 の Z-2）。(7) **この回の道は 42 回目の `Back` に加えて、`ShipDone`・`TempDetailMessage`・`Detail` の `ERR-NOTFOUND` の枝の経路を通る**ので、その経路だけを壊す壊し方（Z-1〜Z-8）を足す。(8) **アプリは `dotnet run` の子**なので、`.cs`・`.cshtml` の変更は組み直さないと効かない（`dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj`。終了コードとエラーの数を読む）。J（`wwwroot` の静的ファイル）は念のため組み直す。

### 12.2 期待 → それを落とす壊し方

壊すのは `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）を一時的に（**B層 `Shared\` は壊さない**）。壊す前後で `md5`（C・V・J は `367fcc38c09d9bda95e576cb007303ce`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`。段 1 で確かめた。42 回目と同じ）。戻したファイルは更新時刻を今にして組み直す。行番号は HEAD（`1d232d5`）のもの。**流すのは足した 4 ケース**（`Name~ERR_NOTFOUNDで保持したページが残っていたら保持した` ではなく、**詳細の再読み込みの 4 ケースだけ**を選ぶ `Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持した`。既存の O-6 は「残っていたらそのページの一覧へ戻る」で重ならない）。

**詳細の再読み込みの経路を壊す（この回で足す）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| Z-1 | C:429 の `if (r.Css == OrdTfMessageRow.ClassInfo) PushMessage(TempMessage, r);` の文を空文に（`if (r.Css == OrdTfMessageRow.ClassInfo) { }`。次の行が `else if` なので、コメントにすると構文エラー。完了の情報を一覧へ移さない） | 4 ケースが H-4：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の…／実際 1：[(text-danger) 対象のデータは存在しません。]）…`（確定・取消の値は段 2 で省略せずに書く） |
| Z-2 | C:432 `TempData.Remove(TempDetailMessage);` の次に `return this.RedirectToAction("Back");` を足す（`ERR-NOTFOUND` のエラーを `BackWithMessage` で足さずに戻る。`BackWithMessage(rv.ErrorMessage, true);` は :535・:585・:658・:698 にも同じ文があり、一意に置き換えられないため、:432 の `TempData.Remove` の行を使う。到達しないコードの警告は出る） | 4 ケースが H-4：`行の数が違う（期待 2：…／実際 1：[(text-info) 受注 ID n の…]）…` |
| Z-3＋Z-4 | C:957（`ShipSave` の `ShipDone` の文言）を「…の出荷を取り消しました。」に・C:1018（`ShipCancel`）を「…の出荷情報を更新しました。」に（1 回の組み立てで 2 か所。確定は Z-3、取消は Z-4 で落ちる。同じ文を片方ずつ置き換えると 2 か所一致になるので、片方を一度別の文字列にしてから置き換える） | 確定 2・取消 2 がそれぞれ H-4（行の数・種類は合い、文言だけ違う）：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：…）：…`（**確定・取消を代表で済ませないことの確かめ**。実測の値は省略せずに書く） |
| Z-5 | C:432 の次に `HttpContext.Session.Remove(StateKey);`（`Detail` の `ERR-NOTFOUND` で保持した一覧状態を捨てる。`Back` は既定の一覧になる） | 4 ケースが H-5：`expected value '<K>'／But was: ''`（H-4 を通ってから） |
| Z-6 | C:432 の次に `OrdTfListState zs = LoadState(); if (zs != null) { zs.PageNo = 1; HttpContext.Session.SetString(StateKey, JsonSerializer.Serialize(zs)); }`（保持したページだけを捨てる） | 4 ケースが H-6：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'` |
| Z-7 | C:432 の次に `return this.Redirect(Url.Action("Login", "Home"));`（戻り先が一覧でない画面） | 4 ケースが H-2 `#orderList` が見える：`Locator expected to be visible`（時間切れの形。Core は 1 ケース約 8〜10 秒） |
| Z-8 | C:429 の文を `PushMessage(TempMessage, OrdTfMessageRow.Error(r.Text));` に（完了の情報を、エラーの行として運ぶ。種類の確かめ） | 4 ケースが H-4：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 受注 ID n の…]` |

**在庫の確かめ（H-19'）を落とす壊し方（P層だけ。B層は壊さない）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| Z-S1' | C `ShipSave` の `OrdTfParameterValue pv = new …("OrdTfShipSave", …);`（:946）の直後（`DoBusinessLogicAsync` を呼ぶ前）に `return this.ShipDone(from, id, "受注 ID " + id + " の出荷情報を更新しました。");`（B層を呼ばないので、コミットも在庫の引き落としも起きない。route は最初の POST の後に受注を消し、`Detail` が `ERR-NOTFOUND` になって 2 行が出る。到達しないコードの警告は出る） | 確定 2 ケースが H-19'：`Expected: 9／But was: 10`（`afterDisplay`。H-1〜H-9 は通る。取消は通る） |
| Z-S2' | C `ShipCancel` の `pv` 生成（:1011）の直後に `return this.ShipDone(from, id, "受注 ID " + id + " の出荷を取り消しました。");` | 取消 2 ケースが H-19'：`Expected: 11／But was: 10`（確定は通る） |

Z-S1'・Z-S2' は**別の行を 1 回の組み立てで同時に壊す**（確定は Z-S1'、取消は Z-S2' で落ちる）。**P層（C）だけの一時の変更で、B層（`Shared\`）は壊さない**。**P層だけで H-19' が落ちないと分かったら、B層を変えずに報告で上げる**。

**42 回目から使う壊し方（C・V・J。足した 4 ケースで、戻りの一覧の共通の確かめが落ちること）**：番号は 42 回目のテスト仕様の 12.2 の W-n と同じ。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| W-1 | C:505 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 4 ケースが H-6：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'` |
| W-2 | C:492 `model.CustomerID = st.CustomerID;` をコメントに | 4 ケースが H-5：`expected value '<K>'／But was: ''` |
| W-3 | C:505 の次に `model.TotalCount += 1;` | 4 ケースが H-7：`expected '全 44 件'／But was: '全 45 件'` |
| W-4 | C:505 の次に `model.Rows.RemoveAt(0);` | 4 ケースが H-8（一覧の行）：`expected count '20'／But was: '19'` |
| W-5 | V:187 `value="@Model.PageNo"` → `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"`、`Back` の `ExecuteSearch` の次に `ViewBag.StalePageNo = true;` | 4 ケースが H-9：`expected '2'／But was: '3'` |
| W-6 | C:506 の `SaveState(model)` の前に `model.PPageNo = st.PageNo + 1;`（hidden も Session も 3） | 前へ 2：H-10：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。復帰 2：H-14：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` |
| W-7 | C:505 を `await this.ExecuteSearch(model, 9999);`（B層が最終ページに寄せる。「いつも最終ページ」。**3 ページの盤面でだけ作れる壊し方**） | 4 ケースが H-6：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` |
| W-8 | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = 1;`、後に `model.PPageNo = keepP;`（Session にだけ 1 ページ目）。続けて `SaveState` の後に `model.PPageNo = model.PTotalPages;`（hidden だけ最終ページ） | 復帰 2：H-14：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'`。前へ 2：H-10：hidden が最終ページの値の食い違い（段 2 で実測の値を書く） |
| W-9 | C:171（`Move`）の `RetainPage` の後に `if (dir == "prev") model.TotalCount += 1;`。`Back`：Session のカウンタが 2 以上のとき `ExecuteSearch` の直後に `model.TotalCount += 1;` | 前へ 2：H-11、復帰 2：H-15：`expected '全 44 件'／But was: '全 45 件'` |
| W-10 | 同じ場所で `model.Rows.RemoveAt(0);` | 前へ 2：H-12、復帰 2：H-16（一覧の行）：`expected count '20'／But was: '19'` |
| W-11 | `Back`：カウンタが 2 以上のとき `ViewBag.StalePageNo = true;`（V は W-5 の形） | 復帰 2：H-17：`expected '2'／But was: '3'`（前へは通る） |
| W-12 | `Back`：読んだ `PopMessages(TempMessage)` の結果（空でないとき）を Session の別のキー（`OrdTfStale`）にも書き、空のときそこから補う。`Move`（C:171 の次）も同じキーがあれば `model.Messages` に足す | 4 ケースが「前へ」の後の H-13・「復帰」の後の H-18：`行の数が違う（期待 0：／実際 N：[…]）…` |
| W-13 | `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V の `#messageArea` の部分ビュー（V:101）の直前（`#orderList`〔V:144〕より前）に `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（コードのブロックの中なので `@` を付けない） | 4 ケースが H-3：`expected 0／But was: '1'`（落ちなければ「落とせない」と申告） |
| W-18 | J:40 `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` → `if (j && j.redirect) { return false; }`（成功の道でも redirect を移さないので、`#shipDialog` が残る） | 4 ケースが H-1（呼び出し側の `ExpectDialogClosedAsync()`）：`unexpected value "visible"`（時間切れの形。Core は 1 ケース約 8〜10 秒） |
| W-23 | J:94 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {`（確認を出さずに取消を送る） | 取消 2 ケースが H-21：`Expected is <System.String[1]>, actual is <List<String>> with 0 elements`（確定は通る） |

（42 回目の W-14〜W-16′・W-17・W-19〜W-22 は、確定・取消そのものの `ShipNotFound`・一覧から開く道の壊し方で、この回の道〔成功の後・詳細から〕は通らないので使わない）。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 `#shipDialog` が閉じる | W-18 |
| H-2 `#orderList` が見える | Z-7・V-R2 |
| H-3 `#orderId` が 0 件 | W-13（落ちなければ「落とせない」と申告） |
| **H-4 `#messageArea` = エラー＋完了の情報の 2 行（有無・種類・文言）** | Z-1・Z-2・Z-8（入口ごとは Z-3＋Z-4） |
| H-5 `#CustomerID` = K | W-2・Z-5 |
| H-6 `#pageInfo` =「2 / 3 ページ」 | W-1・W-7・Z-6 |
| H-7 `#totalCount` =「全 44 件」 | W-3 |
| H-8 一覧 20 行 | W-4 |
| H-9 `#pageNo` = `2` | W-5 |
| 「前へ」H-10〜13 | W-6・W-8（hidden）・W-9・W-10・W-12 |
| 「復帰」H-14〜18 | W-6・W-8（Session）・W-9・W-10・W-11・W-12 |
| **H-19' 在庫 = 確定 9／取消 11（コミットされた）** | **Z-S1'（確定）・Z-S2'（取消）**（P層だけ。42 回目の H-19 と違い、アプリを壊して落とせる）。読む先は V-R1 |
| H-20 K の受注 44 件・`CountOrders(target)` = 0 | V-R4（テスト側。読む先の確かめ）。仕掛けが意図した道を作ること自体は V-R2 |
| H-21 取消の確認 1 件 | W-23 |
| `hooked` = 1（仕掛けが働いた） | V-R2（仕掛けを外すと、先に H-2 で落ちる。`hooked` の確かめ自体は V-R2 の前に到達しない）。**落とせないと分かったら申告**（段 2 で、V-R2 の変更を `hooked` の確かめだけに当てる別の一時の変更〔`onFired` を空にする〕で確かめる＝V-R5） |
| 2 つの入口（RK-1・RK-2） | Z-3＋Z-4・Z-S1'・Z-S2' |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。アプリは組み直さない。既存の画面を使う）

**足した補助 `ExpectKeptPageReturnWithMessagesAsync` が、意図した先（一覧の `#messageArea`・`#orderList` など。詳細・編集・帳票にも同名がある）を読んでいること**を、Red の段で確かめる。Red では新しいケースが最初から通るので、読み違いが「通る」に隠れる。そこで、**既存の画面（`Back` の GET）に対して補助を直接呼ぶ一時のテスト**を使い、読む先が正しいこと（通る）と、読む先を間違えると落ちること（落ちる）を示す。**次の 2 つの一時のテストと、V-R の 4 つの変更は、別のケースに当てる**（どの 2 つも同じケースに重ならない）：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-K1 | 一時のテスト `VKtmp_K1`（45 件・2 ページ目 → 対象 i = 25 を消す → `/OrdTf/Back` の GET → `ExpectKeptPageReturnWithMessagesAsync(page, k, ids, check, null)`（`rows` なし）を「前へ」「復帰」の 2 ケースで呼ぶ） | **2 ケースとも通る**。`Back` の GET は保持した一覧状態（2 ページ目）で再検索し、知らせは出ない（`TempData` が空）ので、補助が**一覧の `#pageInfo`・`#totalCount`・一覧の行・`#pageNo`・`#messageArea` を正しく読んでいること**・「前へ」「復帰」の分岐が正しい値を期待していること（1 / 3・2 / 3・全 44 件）を示す（陽性の対照） |
| V-K2 | 一時のテスト `VKtmp_K2`（V-K1 と同じで `rows` に `ErrorRow(MsgNotFound)`、「前へ」「復帰」の 2 ケース） | **2 ケースとも H-4 で落ちる**：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。`#messageArea` を一覧の領域として正しく読んでいる（ほかの画面の同名の領域を読んでいない）ことを示す |
| V-R1 | **RK-1「復帰」だけ**：`AssertKeptCommittedAfter` の在庫の期待を、確定 9 → 10 に（`check == "復帰"` かつ確定のときだけ。`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す） | 1 ケースが `Expected: 10／But was: 9`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる）。取消の在庫の読む先は Z-S2' が示す |
| V-R2 | **RK-2「前へ」だけ**：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す（受注は消えないので、`Detail` が成功して詳細に留まる） | 1 ケースが補助の H-2 `#orderList` が見える（`Expect` の既定 5 秒）で落ちる（`Locator expected to be visible`）。仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っている |
| V-R3 | **RK-1「前へ」だけ**：`#shipMain1` を押す前に `TestData.DeleteOrder(target);` を足す（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 1 ケースが完了の行が出ないので H-4 で落ちる：`行の数が違う（期待 2：Error:…, Info:…／実際 1：[(text-danger) 対象のデータは存在しません。]）…`。42 回目の道と入り方が違うことを、完了の行が見分ける |
| V-R4 | **RK-2「復帰」だけ**：`AssertKeptCommittedAfter` の `CountOrdersOfCustomer(d.K)` の期待を 44 → 45 に | 1 ケースが `Expected: 45／But was: 44`（`afterDisplay`。H-19' の在庫の確かめは通ってから落ちる） |
| V-R5 | （V-R1〜V-R4 が当たっていないケースがあれば。無ければ別の流し）`RouteDeleteAfterFirstPostAsync` の `onFired` を空（`() => { }`）に | `hooked` の確かめ（`Expected: 1／But was: 0`）で落ちる。**仕掛けの印が働いていない形を、補助の後の `Assert` が見分ける**ことを示す。V-R1〜V-R4 は 4 ケースを使い切るので、**別の流し（1 回）** |

V-K1・V-K2（4 ケース）と V-R1〜V-R4（RK の 4 ケース）は**同じ流しにまとめて 1 回**（8 ケース。約 80〜95 秒）。V-R5 は別の 1 回（RK の 1 ケース）。

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは `OrdTfShipScreenTests` だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない・壊さない）。**`ListPageReturn.cs` に 1 つ足したので、`ListPageReturn` を使う Core のほかのクラスは、既存のメソッドが変わらない限り影響しない**（足しただけ。名前は既存のどのメソッドとも重ならない）が、念のため**足した後に、そのクラスの組み立てが通ること**（終了コード 0・エラー 0。`ListPageReturn.cs` は同じプロジェクトの全テストが組み立てる）を確かめる。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 42 回目の 12.4 と同じ。
- **足した 4 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持した`（件数は `--list-tests --filter` で数える。4 の見込み）。1 回（約 40〜60 秒。45 件の準備で 25 件より少し長い）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 95 ケース＋足した 4 ＝ 99）：42 回目の分け方（A＝`確定_`〔足した 8 を除く〕／B＝`取消_`・`出荷_`・`一覧_`・`詳細_`〔`Name!~確定_`。足した 8 を除く〕／C＝`閉じる_`〔`Name!~確定_`〕／D＝`表示_`〔`Name!~確定_`・`Name!~取消_`・`Name!~閉じる_`〕／E＝足した 8）の A・B に、足した 4 ケースが入る（名前が `確定_`・`取消_` で始まる）。回 E の絞りは `Name~ERR_NOTFOUNDで保持したページが残っていたら保持した` の 1 つ（42 回目の KP 8＋足した RK 4＝12。この文字列は KP の名前にも RK の名前にも入る。O-6〔…残っていたら**そのページ**の一覧へ戻る〕は「保持した」で続かないので当たらない）。A・B から外すのも、同じ文字列の `Name!~` 1 つで足りる。**段 2 で `--list-tests --filter` で数え、各回の件数の和が 99 と一致し、名前の和集合が全体と一致することを確かめる**。**`Name~` は部分一致なので、重ならない書き方に**する。
- **壊す確かめの流しの分け方**：1 回の流しは**足した 4 ケース**。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順）＋起動の約 15 秒。**4 ケース全部が落ちる壊し方で約 50〜60 秒**、一部だけが落ちる壊し方はそれより短い。**時間切れの形**（Z-7・W-18・V-R2）も Core は 1 ケース約 8〜10 秒で、**2 分未満に収まる見込み**（42 回目の実測）。
  - **組み立て（`dotnet build`）と流し**：**Z-1 / Z-2 / Z-3＋Z-4 / Z-5 / Z-6 / Z-7 / Z-8 / Z-S1'＋Z-S2' / W-1 / W-2 / W-3 / W-4 / W-5 / W-6 / W-7 / W-8 / W-9 / W-10 / W-11 / W-12 / W-13 / W-18 / W-23 ＝ 23 回の組み立て・23 回の流し**、テスト側の一時の変更（V-K1・V-K2・V-R1〜V-R4 を 1 回、V-R5 を 1 回）**2 回**＝**25 回の流し**。壊す確かめ全体で約 45〜55 分の見込み（組み立て約 30〜60 秒＋流し約 1 分 × 25）。**1 回の流しは 2 分未満**。
  - 戻した後：壊した 3 ファイル（C・V・J）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 4 ケース＋触った既存のケース（`確定_詳細の再読み込みのERR_NOTFOUND…無くなっていたら…`・`取消_…`・`確定_取消_再読み込みの前に受注が消されても…`・42 回目の KP の 8 ケース・O-6 など、壊し方が通る既存のケース）を流し直す。`git diff` で `Shared\` に差分が無いことを確かめる。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（2026-12-21 03:23：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。始めの値のとおり）。`--list-tests` を 1 回ずつ流した（`--no-build`。クラス 95・全体 388。テストは流していない）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：(1) **2 行のメッセージは、`ListPageReturn.cs` に足す新しい補助 `ExpectKeptPageReturnWithMessagesAsync` の中で、戻った直後に確かめる**（4 章。既存の補助は 1 行固定で、補助の前後ではどちらも確かめられないため）、(2) コミットの確かめは在庫（確定 9／取消 11）、(3) `DEC-ORD-52` は `[Basis]` に付けない、(4) 確定と取消を別のケースにする（6 章）。
- **範囲の取り決めを変える必要は無い**（盤面は 42 回目の決定 1 の 45 件・3 ページ。補助は「要るものだけ `ListPageReturn.cs` に足す」の範囲で足す 1 つ。既存の補助の振る舞いは変えない）。ただし**新しい補助は、既存の `ExpectKeptPageReturnAsync` と同じ値・同じ書き方の写しを 1 つ増やす**（既存を変えないため。11 章）。**司令役の答え（範囲の取り決め。仕様の決定ではない）：`ExpectKeptPageReturnWithMessagesAsync` を `ListPageReturn.cs` に足す形でよい**。対象の仕様の範囲の表の下の注が、ケース 2 について「テストの側で確かめるか、別の名前の補助を足す（既存の補助は変えない）」をあらかじめ挙げていて、これに当たる（範囲の注に当たる）。既存の補助は変えず、写しの共通化は範囲外として 11 章に記録したままにする。
- **在庫の確かめ（H-19'）を落とす壊し方は P層だけ**（Z-S1'・Z-S2'）で、B層は壊さない。P層だけで落ちないと分かったら、B層を変えずに報告で上げる。
- 範囲の表（代行役の読み）と食い違う箇所は 2 つ（2 章の ※1：`:1268` は全 1 件・ページを確かめない。※2：閉じるの後の 1 ページ・全 1 件の形がケース 2 に無い）。範囲外の不足は 11 章に書いた。

## 14. 段 2 の記録（実装役。2026-12-21。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `1d232d5` の上）

### 14.1 変えたファイル

- `MVC_Sample_Core\MVC_Sample.E2ETests\ListPageReturn.cs`：`ExpectKeptPageReturnWithMessagesAsync`（8 章）を**足した（`git diff` は 44 行の追加だけ・削除行 0）**。ヘッダの更新履歴に 1 行足した。**既存のメソッド（`ExpectKeptPageReturnAsync` を含む）は 1 行も変えていない**。UTF-8 BOM は保っている。
- `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：**53 行の追加だけ（削除行 0）**。private な `AssertKeptCommittedAfter`・`RK-1`・`RK-2`（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝4 ケース）をファイルの末尾に足した（このファイルにはヘッダの更新履歴が無いので足していない）。`[Basis]` は 4 章の根拠の列のとおり（`DEC-ORD-52` は付けない）。UTF-8 BOM は保っている。
- **P層（`OrdTfController.cs`・`Index.cshtml`・`ordtf-ship.js`）・B層（`Shared\`）は変えていない**（壊す確かめで P層を一時に変えたが戻した。14.4）。テスト仕様の 4・8 章とコードの違い：**なし**（回 E の件数は 14.4）。
- **補助を足したので、読む先が正しいこと（一覧の `#messageArea`・`#orderList`。「復帰」の途中の詳細の同名の要素と取り違えないこと）を、V-K1・V-K2 で示した**（14.3）。
- `git diff` の `Shared\` の差分は無い。足しただけなので、`ListPageReturn` を使うほかのクラス（`OrdTfScreenTests` など）は影響しない（既存のメソッドは変わらない）。

### 14.2 件数と最初の流し

- `--list-tests`（組み立ての後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **99**（95＋4）・足した 4（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持した`）。12.4 の見込みどおり。
- **足した 4 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：03:34:41〜03:35:25、合格 4（テストの所要 28 s。壁 44 s）。起動の前の確かめ：テストのプロセス 0・外の E2E 0・空き 約 6.3 GB・件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。Web は流す前に組み直した（`BUILD_EXIT=0 errors=0`）。

### 14.3 壊す確かめの結果

壊したのは `OrdTfController.cs`（C）・`Index.cshtml`（V）・`ordtf-ship.js`（J）と、V の回だけ `OrdTfShipScreenTests.cs`（テスト）。**B層（`Shared\`）は一時にも変えていない**。**流したのは、毎回、足した 4 ケース**（`Name~詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたら保持した`。V の回は一時のテスト 4 ケースを加えて 8 ケース、V-R5 は 4 ケース）。Web は `dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj`（`BUILD_EXIT=0 errors=0` を読んでから流した。毎回の組み立ての後に `dotnet build-server shutdown`）。落ちた行は `ListPageReturn.cs` の行（213＝H-2 `#orderList`／214＝H-3 `#orderId`／216＝H-4 `#messageArea`／217＝H-5 `#CustomerID`／218＝H-6 `#pageInfo`／219＝H-7 `#totalCount`／220・53＝H-8 一覧の行／221＝H-9 `#pageNo`／222＝`afterDisplay`／「前へ」227〜230＝H-10〜13／「復帰」237〜241＝H-14〜18）と、`OrdTfShipScreenTests.cs` の行（1895＝`AssertKeptCommittedAfter` の在庫）。「所要」は壁（括弧はテストの所要）。外の E2E の `CreationDate` が流しの範囲に入るものは、どの回も 0。起動の前の確かめ（各回の前。別のコマンド）は、テストのプロセス 0・外の E2E 0・空き 約 6.4〜6.7 GB。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実測。確定と取消の 1 行ずつ） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| Z-1 | C:429 の `if (r.Css == OrdTfMessageRow.ClassInfo) PushMessage(TempMessage, r);` の文を `if (r.Css == OrdTfMessageRow.ClassInfo) { }` に | 4/4 | 216（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。` | 03:36:11〜03:37:08（57 s。41 s） |
| Z-2 | C:432 `TempData.Remove(TempDetailMessage);` の次に `return this.RedirectToAction("Back");` | 4/4 | 216（H-4） | 確定：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-info) 受注 ID n の出荷情報を更新しました。]）領域の文字：受注 ID n の出荷情報を更新しました。`。取消：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷を取り消しました。／実際 1：[(text-info) 受注 ID n の出荷を取り消しました。]）領域の文字：受注 ID n の出荷を取り消しました。` | 03:37:44〜03:38:40（56 s。41 s） |
| Z-3＋Z-4 | C:957（`ShipSave` の `ShipDone` の文言）を「…の出荷を取り消しました。」に・C:1018（`ShipCancel`）を「…の出荷情報を更新しました。」に | 4/4（確定 2・取消 2 が、それぞれの入口で） | 216（H-4） | 確定：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷情報を更新しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷を取り消しました。]`。取消：`種類 Info の文言が期待と 1 対 1 に対応しない（期待：Info:受注 ID n の出荷を取り消しました。）：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷情報を更新しました。]` | 03:39:08〜03:40:04（57 s。42 s） |
| Z-5 | C:432 の次に `HttpContext.Session.Remove(StateKey);` | 4/4 | 217（H-5） | `Locator expected to have value '<K>'／But was: ''` | 03:40:32〜03:41:29（57 s。42 s） |
| Z-6 | C:432 の次に `OrdTfListState zs = LoadState(); if (zs != null) { zs.PageNo = 1; HttpContext.Session.SetString(StateKey, JsonSerializer.Serialize(zs)); }` | 4/4 | 218（H-6） | `Locator expected to have text '2 / 3 ページ'／But was: '1 / 3 ページ'` | 03:41:56〜03:42:57（61 s。46 s） |
| Z-7 | C:432 の次に `return this.Redirect(Url.Action("Login", "Home"));` | 4/4 | 213（H-2） | `Locator expected to be visible／Error: element(s) not found`（時間切れの形。1 ケース 9〜13 s） | 03:43:25〜03:44:24（59 s。43 s） |
| Z-8 | C:429 の文を `PushMessage(TempMessage, OrdTfMessageRow.Error(r.Text));` に | 4/4 | 216（H-4。種類） | 確定：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 受注 ID n の出荷情報を更新しました。 \| (text-danger) 対象のデータは存在しません。]`。取消：`種類 Error の行の数が違う（期待 1／実際 2）：[(text-danger) 受注 ID n の出荷を取り消しました。 \| (text-danger) 対象のデータは存在しません。]`（並びは積んだ順） | 03:44:52〜03:45:50（58 s。43 s） |
| Z-S1'＋Z-S2' | C の `ShipSave`・`ShipCancel` の `pv` 生成の直後に `return this.ShipDone(from, id, 同じ完了の文言);`（B層を呼ばない。**P層だけ。B層は壊していない**） | 4/4（確定 2・取消 2 が別々に） | 1895（`AssertKeptCommittedAfter` の在庫の `Assert`＝H-19'）←222（`afterDisplay`）。H-1〜H-9 は通った | 確定：`Expected: 9／But was: 10`。取消：`Expected: 11／But was: 10` | 03:46:18〜03:46:58（40 s。25 s） |
| W-1 | C:505 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 4/4 | 218（H-6） | `expected '2 / 3 ページ'／But was: '1 / 3 ページ'` | 03:47:26〜03:48:22（56 s。41 s） |
| W-2 | C:492 `model.CustomerID = st.CustomerID;` をコメントに | 4/4 | 217（H-5） | `expected value '<K>'／But was: ''` | 03:48:49〜03:49:47（59 s。44 s） |
| W-3 | C:505 の次に `model.TotalCount += 1;` | 4/4 | 219（H-7） | `expected '全 44 件'／But was: '全 45 件'` | 03:50:15〜03:51:14（58 s。43 s） |
| W-4 | C:505 の次に `model.Rows.RemoveAt(0);` | 4/4 | 53←220（H-8） | `expected count '20'／But was: '19'` | 03:51:41〜03:52:40（60 s。44 s） |
| W-5 | V:187 `value="@Model.PageNo"` → `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"`、`Back` の `ExecuteSearch` の次に `ViewBag.StalePageNo = true;` | 4/4 | 221（H-9） | `expected value '2'／But was: '3'` | 03:53:07〜03:54:03（57 s。42 s） |
| W-6 | C:505 の次に `model.PPageNo = st.PageNo + 1;`（hidden も Session も 3） | 4/4（前へ 2・復帰 2） | 前へ：227（H-10）／復帰：237（H-14） | 前へ：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 03:54:31〜03:55:30（60 s。44 s） |
| W-7 | C:505 を `ExecuteSearch(model, 9999)`（いつも最終ページ。**3 ページの盤面でだけ作れる**） | 4/4 | 218（H-6） | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 03:55:56〜03:56:57（61 s。45 s） |
| W-8 | C `Back` の `ExecuteSearch` の次に `int keepP = model.PPageNo; model.PPageNo = 1; this.SaveState(model); model.PPageNo = model.PTotalPages;`（Session にだけ 1 ページ目・hidden だけ最終ページ。続く元の `SaveState` の行は、この変更の前の行の範囲で置き換えた） | 4/4（前へ 2・復帰 2） | 前へ：227（H-10）／復帰：237（H-14） | 前へ：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`（hidden が最終ページ 3）。復帰：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'`（Session が 1） | 03:57:59〜03:58:57（59 s。44 s） |
| W-9 | C `Move` の `RetainPage` の前に `if (dir == "prev") model.TotalCount += 1;`。`Back`：Session のカウンタ（`BackCnt`）が 2 以上のとき `ExecuteSearch` の直後に `model.TotalCount += 1;` | 4/4 | 前へ：228（H-11）／復帰：238（H-15） | `expected '全 44 件'／But was: '全 45 件'` | 03:59:26〜04:00:32（66 s。51 s） |
| W-10 | 同じ場所で `model.Rows.RemoveAt(0);` | 4/4 | 前へ：53←229（H-12）／復帰：53←239（H-16） | `expected count '20'／But was: '19'` | 04:01:00〜04:02:06（66 s。51 s） |
| W-11 | `Back`：`BackCnt` ≥ 2 のとき `ViewBag.StalePageNo = true;`（V は W-5 の形） | **2/4**（復帰 2。前へ 2 は合格） | 240（H-17） | `expected value '2'／But was: '3'` | 04:02:33〜04:03:27（54 s。39 s） |
| W-12 | `Back`：読んだ `PopMessages(TempMessage)` の結果を Session の別のキー（`OrdTfStale`）にも書き、空のときそこから補う。`Move`（`RetainPage` の後）も同じキーから足す | 4/4 | 前へ：230（H-13）／復帰：241（H-18） | 確定：`行の数が違う（期待 0：／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷情報を更新しました。]）領域の文字：対象のデータは存在しません。受注 ID n の出荷情報を更新しました。`。取消：`行の数が違う（期待 0：／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID n の出荷を取り消しました。]）領域の文字：対象のデータは存在しません。受注 ID n の出荷を取り消しました。` | 04:03:56〜04:04:55（59 s。44 s） |
| W-13 | `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V:101 の `@await Html.PartialAsync("_OrdTfMessages", …` の前の行に `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（コードのブロックの中なので `@` を付けない） | 4/4（**落とせた**） | 214（H-3） | `expected count '0'／But was: '1'` | 04:05:29〜04:06:26（57 s。42 s） |
| W-18 | J:40 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 4/4 | 呼び出し側の `ExpectDialogClosedAsync()`（H-1） | `Locator expected to be hidden／#shipDialog／unexpected value "visible"`（時間切れの形。1 ケース 8〜14 s） | 04:06:55〜04:07:52（57 s。42 s） |
| W-23 | J:94 `if (window.confirm(MSG_CANCEL)) {` → `if (true) {` | **2/4**（取消 2。確定 2 は合格） | 222（`afterDisplay` の `dialogs`＝H-21） | `Assert.That(dialogs, Is.EqualTo(new[] { MsgCancelConfirm }))／Expected is <System.String[1]>, actual is <System.Collections.Generic.List`1[System.String]> with 0 elements／Values differ at index [0]` | 04:08:20〜04:08:59（40 s。25 s） |

**読む先・仕掛けの確かめ（V-K1・V-K2・V-R1〜V-R5。12.3。Red の段）**：テストの側の一時の変更（`OrdTfShipScreenTests.cs` に一時のテスト `VKtmp_K1`・`VKtmp_K2` を足し、`AssertKeptCommittedAfter` に一時の引数 `stockDelta`・`countDelta` を足して呼び出しで当てる。RK-2「前へ」の `RouteDeleteAfterFirstPostAsync` の呼び出しを `check != "前へ"` に、RK-1「前へ」の `#shipMain1` の押下の前に `DeleteOrder` を足す。V-R5 は別の組み立てで RK-1 の `onFired` を `() => { }` に。戻した）。**V-K1・V-K2 と V-R1〜V-R4 を別のケースに当てて、1 回の組み立て・1 回の流し（8 件）**：04:09:58〜04:11:10（壁 72 s。テスト 56 s）。V-R5 は別の流し（04:11:38〜04:12:20。壁 42 s）。

| # | 一時の変更を当てたケース | 結果 |
| --- | --- | --- |
| V-K1 | `VKtmp_K1`（45 件・2 ページ目 → 対象 i = 25 を消す → `/OrdTf/Back` の GET → `ExpectKeptPageReturnWithMessagesAsync(page, k, ids, check, null)`。前へ・復帰の 2 ケース） | **2 ケースとも合格**（補助が一覧の `#pageInfo`・`#totalCount`・一覧の行・`#pageNo`・`#messageArea` を正しく読み、「前へ」「復帰」の分岐が正しい値〔1 / 3・2 / 3・全 44 件〕を期待している。陽性の対照。「復帰」の途中の詳細の `#messageArea`・`#orderId` を取り違えない） |
| V-K2 | `VKtmp_K2`（V-K1 と同じで `rows` に `ErrorRow(MsgNotFound)`。前へ・復帰の 2 ケース） | **2 ケースとも H-4 で落ちた**：`ListPageReturn.cs:216`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）領域の文字：`（一覧の `#messageArea` を正しく読んでいる） |
| V-R1 | RK-1「復帰」：確定の在庫の期待 9 → 10 | 落ちた：`ListPageReturn.cs:222`（`afterDisplay`）：`Assert.That(TestData.GetUnitsInStock(d.P), Is.EqualTo((cancel ? 11 : 9) + stockDelta))／Expected: 10／But was: 9`（`GetUnitsInStock(p)` が、テストの作った P を読んでいる） |
| V-R2 | RK-2「前へ」：`RouteDeleteAfterFirstPostAsync` の呼び出しを外す | 落ちた：`ListPageReturn.cs:213`（H-2）：`Locator expected to be visible／Error: element(s) not found`（受注が消えず、`Detail` が成功して詳細に留まる。仕掛けが、成功の後の `ERR-NOTFOUND` の道を作っている） |
| V-R3 | RK-1「前へ」：`#shipMain1` の押下の前に `TestData.DeleteOrder(target)`（確定そのものの `ERR-NOTFOUND`＝42 回目の道） | 落ちた：`ListPageReturn.cs:216`（H-4）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID n の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`（42 回目の道と入り方が違うことを、完了の行が見分ける） |
| V-R4 | RK-2「復帰」：`CountOrdersOfCustomer(d.K)` の期待 44 → 45 | 落ちた：`ListPageReturn.cs:222`（`afterDisplay`）：`Assert.That(TestData.CountOrdersOfCustomer(d.K), Is.EqualTo(44 + countDelta))／Expected: 45／But was: 44`（H-20。在庫の確かめは通ってから） |
| V-R5 | RK-1（前へ・復帰の 2 ケース）：`RouteDeleteAfterFirstPostAsync` の `onFired` を `() => { }` に | 落ちた（2 ケース）：`仕掛けが働いていない（最初の POST が確定でない）／Assert.That(hooked, Is.EqualTo(1))／Expected: 1`（仕掛けの印が立たない形を、補助の後の `Assert` が見分ける。**計画は「RK の 1 ケース」だったが、RK-1 の 2 ケースに当てた**） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**H-19'（在庫）は P層だけで落とせた**（Z-S1'・Z-S2'。B層の変更は要らなかった）。`hooked` の確かめも V-R5 で落ちた。落とせなかったものは無い。2 分を超えた流しは無い。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`367fcc38c09d9bda95e576cb007303ce`〔C〕・`c9ad2dcd3cfddd0cf84c552fec10fefc`〔V〕・`73304d0ca66f7af08efbad5e76a0fb09`〔J〕）。更新時刻を今にして組み直した（`BUILD_EXIT=0 errors=0`）。テストのファイルは、V の一時の変更の前の版（`md5` `0e4e2c24760fec7e1626ea3f1fd3ad19`）に戻し、`stockDelta`・`countDelta`・`VKtmp`・`=> { }` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `ListPageReturn.cs`（44 行の追加）・`OrdTfShipScreenTests.cs`（53 行の追加）だけ（P層・`Shared\` は無変更）。
- `OrdTfShipScreenTests` を 5 回に分けて流した（`--list-tests --filter` で数えて 28＋24＋20＋15＋12＝99＝クラスの全体。名前の和集合も 99 で、漏れ・重なり無し）。**すべて合格**。**回 E は `Name~ERR_NOTFOUNDで保持したページが残っていたら保持した` の 1 つの絞りで 12 件**（仕様の 12.4 のとおり。42 回目の KP 8＋足した RK 4。O-6 は当たらない）：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_`（`Name!~ERR_NOTFOUNDで保持したページが残っていたら保持した`） | 28 | 合格 28 | 04:13:23〜04:15:13（1 m 50 s。テスト 1 m 35 s） |
| B | `取消_`・`出荷_`・`一覧_`・`詳細_`（`Name!~確定_`・`Name!~ERR_NOTFOUNDで保持したページが残っていたら保持した`） | 24 | 合格 24 | 04:15:25〜04:17:04（1 m 39 s。テスト 1 m 25 s） |
| C | `閉じる_`（`Name!~確定_`） | 20 | 合格 20 | 04:17:16〜04:18:48（1 m 32 s。テスト 1 m 15 s） |
| D | `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 15 | 合格 15 | 04:18:58〜04:20:01（1 m 3 s。テスト 48 s） |
| E | `Name~ERR_NOTFOUNDで保持したページが残っていたら保持した` | 12 | 合格 12 | 04:20:10〜04:21:31（1 m 21 s。テスト 1 m 5 s） |

- 起動の前の確かめ（各回の前。別のコマンド）：テストのプロセス（iisexpress・testhost・vstest・node・dotnet・msbuild）0・外の E2E 0・空き 約 6.5 GB。各回の後に外の E2E の `CreationDate` を流しの範囲と比べ、途中に始まったものは 0。揺れ：0。最後に `dotnet build-server shutdown`（MSBuild の待機のノード 0 を確かめた）。
- 件数（`scripts/db-counts.ps1`）：始め（03:34）・終わり（04:21）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **Core の `OrdTfController.cs` の改行は CRLF**（`ListPageReturn.cs`・`OrdTfShipScreenTests.cs` は LF）。一時の変更の複数行の置き換えは、改行を CRLF にして一致させた（最初の W-8 の適用は、LF で書いたので「見つからない」で止まり、何も壊れなかった）。
2. **W-8 の置き換え**：`ExecuteSearch` から `return this.Display(model);` までの 4 行を 1 つの文字列で置き換えた（`SaveState` の前後で `PPageNo` を変えるため）。仕様の見込みと同じ値で落ちた。
3. **Z-2 は `return` を足す形のまま**（到達しないコードの警告のみで組み立ては通った）。
4. **V-R5 は計画の「RK の 1 ケース」でなく RK-1 の 2 ケース**に当てた（`onFired` を空にすると、RK-1 の 2 ケースが同じ行で落ちる。ほかの V と別の流しなので重ならない）。
5. 壊す回の整形スクリプトは、Core の英語のスタック トレース（`:line N`）に合わせて、最初の 1 回（Z-1）の後に直した（流しは無効にしていない。落ちた行は Z-1 のログから読み直した）。
6. 組み立てのあとに MSBuild の待機のノード 2 つが残った（最初の組み立て）ので、`dotnet build-server shutdown` をすべての組み立ての後に足し、終わりに 0 を確かめた。
