# テスト仕様：出荷ダイアログの確定・取消の ERR-NOTFOUND で、保持したページが残る形（DEC-ORD-52・28・51）・ケース 3 OrdTfShipNotFoundKept（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git log -1` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`06`・`19`・`23`・`28`・`51`・`52`・`55`・`91`・`104`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ（食い違うときは決定記録が正）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「Web Forms」（確認は `ShowYesNoMessageDialog`〔YES/NO 擬似ダイアログ〕・子画面は `ShowModalScreen`）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読み直した）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfShipNotFoundKept.md`。
形の参考（**期待は仕様と規約から起こした**。ケース 1 のテスト仕様〔[mvc-tests.md](./test3-testfirst-OrdTfShipNotFoundKept-mvc-tests.md)〕は**形だけ**を参考にし、Web Forms の作り〔子画面＝別ウィンドウ・親の `UOC_ModalDialog_End`・`?back=1`・ポストバック・取消の確認の別のポストバック〕は、このケースの E2E と P層を読んで 1 件ずつ突き合わせた）：40 回目 [OrdTfNotFoundPage のケース 3](./test3-testfirst-OrdTfNotFoundPage-webforms-tests.md)・41 回目 [OrdTfPageReturn のケース 3](./test3-testfirst-OrdTfPageReturn-webforms-tests.md)（共通の補助 `ListPageReturn.cs`・壊す確かめの実測）。決定のレポート：[test3-testfirst-OrdTfShipNotFoundKept-decisions.md](./test3-testfirst-OrdTfShipNotFoundKept-decisions.md)（司令役が書く）。

対象：出荷ダイアログ（子画面）の確定（`EV-ORD-402`）・取消（`EV-ORD-403`）が `ERR-NOTFOUND` になって一覧へ戻るとき（`DEC-ORD-52`）、**保持したページが残る形**（複数ページの一覧の 2 ページ目から開いた。戻った一覧は同じ 2 ページ目・保持しているページ番号も 2）を、**一覧から開いた・詳細から開いたの 4 つの道**で確かめる。ケース 3 の `OrdTfShipScreenTests` に足す。
範囲外：ケース 5、新しい画面、P層・B層・共通の JS・CSS の変更、既存の共通の補助の振る舞いの変更、範囲の表に無い補助の共通化、上の 4 つ以外の道（例：成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形）。

> **この回の根拠の ID**：`EV-ORD-402`（手順 3）・`403`（手順 3）・`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4・F-5、決定記録（`DEC-ORD-52`（戻り先）・`28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態）・`19`・`04`（保持する条件）・`DEC-CMN-08`（ページ番号の表示）・`DEC-CMN-17`（知らせを次の操作に残さない）、規約「同時に当たるメッセージ」）。
> **仕様の決定**：人に上げるものは **0 件**（10 章）。実装の決定（保持ページ番号を「前へ」「復帰」でも確かめる・補助を足す場所・4 道とも別ケース）は 5・6・8 章に書いた。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs` に 4 メソッド（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）と、共通の補助 `ListPageReturn.cs` に**足すだけ**の 3 つのメソッド（8 章。既存のメソッドは 1 行も変えない）。
- **P層・B層・SQL・`Shared\`・JS・CSS・`.aspx` は変えない**。段 1 で `Aspx\OrdTf\OrdTfShip.aspx.cs`（`UOC_dialogScreen_btnMain1_Click`〔確定。:153 が `NotFound`〕・`UOC_dialogScreen_btnMain2_Click`〔取消の確認を出す送信。DB は読まない〕・`UOC_YesNoDialog_Yes_Click`〔取消の「はい」。:239 が `NotFound`〕・`NotFound`〔:299〜302〕）・`OrdTf.aspx.cs`（`UOC_FormInit` の `?back=1` の復元〔:112〜150〕・`UOC_ModalDialog_End`〔:328。`FxRedirect("…OrdTf.aspx?back=1")`〕）・`OrdTfDetail.aspx.cs`（`UOC_FormInit` の `ERR-NOTFOUND`〔:97〜115〕・`UOC_ModalDialog_End`〔:167。詳細を再読み込み〕）を読み、確定・取消の `ERR-NOTFOUND` が **子画面が `Session` にエラーを持たせて閉じる（`NotFound`）→ 親の `UOC_ModalDialog_End` → 一覧は `?back=1` で保持した一覧状態〔Session〕を復元して再検索／詳細は詳細を再読み込みし、受注が無いので詳細が `ERR-NOTFOUND` で一覧へ戻す（`BackUrl`＝`?back=1`）** と確かめた（読んだだけで、この段では流していない）。**足したテストは最初から通る見込みで、段 3・4 は無い見込み**。通ったら壊す確かめで、意図した行で落ちることを示す（12 章）。落ちたら作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTf.aspx.cs` の `UOC_FormInit`・`OrdTfShip.aspx.cs` の `NotFound`・`OrdTfDetail.aspx.cs` の `UOC_FormInit`）。
- **Web Forms の作りがケース 1 と違うところ（このケースの表を、ケース 1 のコードと突き合わせた結果）**：(1) ダイアログは**別のウィンドウ**（`dlg`＝子画面。親は `page`）。子画面にも `#messageArea`・`#btnMain1`・`#btnMain2` があるので、**戻りの確かめは親の `page` だけが読む**。(2) 子画面が閉じたことは `ExpectDialogClosedAsync(dlg)`、親が再読み込みされたことは `ExpectParentReloadedAsync()`（印 `window.__shipBefore` が消える）で**呼び出し側が待つ**（補助の外）。(3) **取消は 2 回のポストバック**：1 回目（`#btnMain2`。確認を出すだけで DB は読まない）→ YES/NO 擬似ダイアログ → 2 回目（「はい」。ここで `ERR-NOTFOUND`）。確認の文言は `AskCancelAsync` が `MsgCancelConfirm` と確かめる（ネイティブの確認は出ない）。(4) **詳細から開いた道のエラーは、子画面が持たせたエラー（`ErrorKey`）に加えて、親の詳細の再読み込みが `ERR-NOTFOUND` を持たせ直す**（`OrdTfDetail.aspx.cs:113`。`PutMessages` は置き換えなので、**一覧に出る行は 1 行**）。一覧から開いた道は、子画面が持たせたエラーだけ。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注 25 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日。**テストが作った受注だけで複数ページを作る**）・対象の受注（i = 5）の明細 1 行（P・数量 1）。消すのは**対象の受注 i = 5（`ids[4]`）**＝テストが作った行。「復帰」で足す受注 20 件は `data.NewOrder` で作る（後片付けは `data`）。確定・取消は `Products.UnitsInStock` を書き換えうるので、テストが作った P で行う。取消の対象は出荷済（`TestData.SetShippedDate(ids[4], Shipped0405)`）。**既存の受注（830 件）・商品（77 件）は書き換えない**。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。段 1 の始め 2026-12-20 に取った値は同じ）。接続先は RowVersion 付きの `Northwind2`。ASP.NET State Service（`aspnet_state`）は Running（司令役が確かめた）。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

- 画面の id・class（新しいものは足さない）：一覧（親）`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細（親）`#orderId`・`#btnShip`・`#btnBack`。子画面（`dlg`）`#shipOrderId`・`#shipShippedDate`・`#shipShipVia`・`#btnMain1`（確定）・`#btnMain2`（取消）・`#btnShipClose`。取消の確認：子画面の YES/NO 擬似ダイアログ（`#AjaxYesNoPseudoDialog`。`ConfirmFrame` の `#lblmessage`・`#btnYes`）。
- `ERR-NOTFOUND` のメッセージ：`対象のデータは存在しません。`（`MsgNotFound`）。取消の確認（`MsgCancelConfirm`）：`出荷を取り消し、在庫を戻します。よろしいですか？`（`EV-ORD-403` 手順 1。擬似ダイアログのメッセージを `AskCancelAsync` が確かめる）。
- **「ページが残る」の盤面**：K の受注 25 件（ページの大きさ 20。1 ページ目 = i = 25〜6、**2 ページ目 = i = 5〜1 の 5 行**）。「次へ」で「2 / 2 ページ」・「全 25 件」にして、2 ページ目の先頭（i = 5）の出荷ダイアログを開き、確定・取消の**前に** i = 5 を消す。消した後は総件数 24・2 ページ（1 ページ目 = i = 25〜6、2 ページ目 = i = 4〜1 の 4 行）で、**保持した 2 ページ目は残る**。表示の 2 ケース（`表示_消された受注は一覧へERR_NOTFOUND_一覧から`〔:751〕・同 `_詳細から`〔:775〕）と同じく、25 件・2 ページ目・対象は 2 ページ目の先頭。

## 2. 今の E2E の確かめ直し（このケースの `OrdTfShipScreenTests.cs` を自分で読んだ。2026-12-20。`verify` の `5dd8573`）

代行役の表（対象の仕様）と**同じ**だった（違う箇所は無い。ケース 1 の表を写さず、このケースのメソッドの名前を `grep` で拾って確かめた。確かめたメソッドの名前を添える）：

| 道 | 保持したページが残る形（複数ページの 2 ページ目） | 保持したページが無くなる形（40 回目。41 件・3 ページ目） | 1 ページ・全 1 件の形 |
| --- | --- | --- | --- |
| 表示 × 一覧から | ある：`表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目。:751） | ある：`表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（前へ・復帰。:2058） | — |
| 表示 × 詳細から | ある：`表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から`（:775） | ある：`表示_詳細からERR_NOTFOUND…`（前へ・復帰。:2079） | — |
| **確定 × 一覧から** | **無い** | ある：`確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（:2096） | ある：`確定_消されていたら一覧へERR_NOTFOUND`（:1173。K の受注は `NewEs` の 1 件と o2 の 2 件で **1 ページ**。`#CustomerID` と `全 1 件` を見るだけで、ページの保持は見ない） |
| **確定 × 詳細から** | **無い** | ある：`確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（:2116） | **無い**（`grep` で確かめた。詳細から開いた確定の ERR-NOTFOUND は、無くなる形と、成功の後の詳細の再読み込み〔`確定_詳細の再読み込みのERR_NOTFOUND…`〔:2196〕・`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`〔:1786〕＝成功の後〕だけ） |
| **取消 × 一覧から** | **無い** | ある：`取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（:2137） | ある：`取消_消されていたら一覧へERR_NOTFOUND`（:1479） |
| **取消 × 詳細から** | **無い** | ある：`取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（:2157） | **無い**（同上） |

- 表は**対象の仕様と同じ**。4 つの道のすべてで、保持したページが残る形が無い。**足すのは 4 つの道すべて**。
- 「1 ページ・全 1 件」の形（`確定_消されていたら…`・`取消_消されていたら…`）は、ページを保持していることを確かめていない。これは変えない（足すだけ）。
- 詳細から開いた形の 1 ページの形が無いのは、**足さない**（ページを保持していることを確かめない形で、この回の目的と別）。

## 3. 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-402 手順 3・EV-ORD-403 手順 3 | 更新用に取得した行が 0 件なら、ロールバックし、`Orders` に当該 `OrderID` が存在すれば `ERR-CONFLICT`、存在しなければ `ERR-NOTFOUND` | 当たる | KP-1〜KP-4 |
| EV-ORD-402・403 エラーハンドリング（`ERR-NOTFOUND`） | 確定・取消のエラーに `ERR-NOTFOUND` がある | 当たる | KP-1〜KP-4 |
| EV-ORD-108・205 | 出荷ダイアログを開く（一覧の B04・詳細の B03）。`EV-ORD-401` に委ねる。108 手順 2：閉じた後に `EV-ORD-102` と同じ条件で再検索（F-5） | 当たる（入口） | 108＝KP-1・KP-3、205＝KP-2・KP-4 |
| 共通仕様 7 節 `ERR-NOTFOUND` | 当該モジュールの一覧画面へ戻る | 当たる | KP-1〜KP-4 |
| **DEC-ORD-52** | 確定・取消が `ERR-NOTFOUND` なら**ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す**（元画面が一覧なら DEC-ORD-51 の状態で再読み込み、詳細なら保持された一覧状態の一覧へ遷移）。エラーは一覧のメッセージ領域に「対象のデータは存在しません。」 | 当たる（期待の主な根拠） | KP-1〜KP-4（子画面が閉じる・詳細でなく一覧・エラー 1 行） |
| **DEC-ORD-28** | `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態（条件・ページ・並べ替え）で戻る | 当たる | KP-1〜KP-4（`#CustomerID`・2 ページ目・`#pageNo`） |
| DEC-ORD-51 | ダイアログを閉じた後（`ERR-NOTFOUND` を含む）の再検索は、保持された一覧状態で行う。ページが無くなっていれば最終ページ（DEC-ORD-23） | 当たる（残る形は「ページが無くなっていない」側） | KP-1〜KP-4 |
| DEC-ORD-04・19 | 保持する条件は最後に実行した検索の条件・ページ | 当たる（保持の根拠） | KP-1〜KP-4（「前へ」「復帰」） |
| DEC-ORD-06・23 | ページが無くなっていれば最終ページ・保持しているページ番号も最終ページ | **この回は「無くならない」形**（41 件の最終ページの形は 40 回目が確かめた）。ページ番号は保持したページ（2）のまま、という確かめの理由の参考（表示と保持が食い違わない） | KP-1〜KP-4 の `#pageNo`・「前へ」「復帰」 |
| DEC-ORD-104 | 詳細の読み込み・削除が `ERR-NOTFOUND` になり、保持していたページが無くなっていたら、取り直した総ページ数の最終ページを表示し、保持しているページ番号も最終ページにする | **当たらない**（DEC-ORD-104 は保持したページが無くなっていたときの決定で、この回は残る形。詳細から開いた道の戻り先は DEC-ORD-52〔詳細なら保持された一覧状態の一覧へ遷移〕・DEC-ORD-28 が決める。子画面の後の詳細の再読み込みを経るのは、この作り〔Web Forms〕の道で、根拠ではない） | — |
| DEC-ORD-111 | 出荷ダイアログの `ERR-NOTFOUND` で保持したページが**無くなっていたら**最終ページ | 当たらない（この回は残る形）。無くなる形と同じ道を分けて確かめる位置づけの参考 | — |
| DEC-ORD-112 | 受注が消された後に検証の違反になる入力で押したときの先後は定めない | 当たらない（入力は有効：出荷日 2198-05-01 は受注日 2198/01/06 以降・送料は変えない。**違反になる入力を使わない**） | — |
| DEC-ORD-91 | 確定・取消が**成功した後**、呼び出し元の再読み込みで受注が消えたときの完了の知らせも出す | 当たらない（確定・取消そのものが `ERR-NOTFOUND`。成功しない。**完了の知らせは出ない**） | — |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たらない（完了の知らせは出ない。エラー 1 行だけ） | — |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | KP-1〜KP-4 |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作（ページ移動・詳細からの復帰）の後に残さない | 当たる | 「前へ」「復帰」の後に `#messageArea` が空 |
| DEC-CMN-20・21 | 詳細の知らせを次の操作の後に残さない | 当たらない（戻り先は一覧） | — |
| 規約「同時に当たるメッセージ」 | 同時に当たるメッセージをすべて出す | 当たる（`ERR-NOTFOUND` だけ。完了の知らせ・0 件の知らせ・ほかのエラーは同時に当たらない。**領域は 1 行だけ**。詳細から開いた道で、子画面と詳細の再読み込みが同じエラーを持たせても **1 行**） | KP-1〜KP-4 の `#messageArea` |

## 4. ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 25, Start2198)`・`target = ids[4]`（2 ページ目の先頭。i = 5）・`data.NewDetail(target, p, 10.00m, 1, 0f)`。取消は `TestData.SetShippedDate(target, Shipped0405)`（出荷済）。
**盤面を開く**：`OpenKeptSecondPageAsync(page, k, ids)`（8 章。検索 → 「次へ」→「2 / 2 ページ」「全 25 件」・一覧 5 行 = i = 5〜1）。
**ページを残したまま受注を消す仕掛け**：子画面（`dlg`）が開いた**後**・確定（取消）を押す**前**に `TestData.DeleteOrder(target)`。その直後の「状況を作れたことの確かめ」：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(24))`。**親（一覧から開いた道）の `#pageInfo` が「2 / 2 ページ」のまま**（子画面は親の一覧を再検索しない）。**詳細から開いた道（KP-2・KP-4）は、親が詳細の画面で `#pageInfo` が無いので、件数だけを確かめる**。**なぜ押す前に消すか**：確定・取消の POST が、更新用に取得した行が 0 件になって `ERR-NOTFOUND` になる（`EV-ORD-402・403` 手順 3）道を通すため。**子画面を開く前に消すと、表示（`EV-ORD-401`）の `ERR-NOTFOUND` の道に入る**（表示の 2 ケースが確かめ済み。子画面が開いてすぐ閉じるので、`OpenByAsync` の `#shipOrderId` が見えるのを待つ前提で落ちる）。取消の確認を出す 1 回目の POST は DB を読まない（`OrdTfShip.aspx.cs:200` の注）ので、消した後に押しても確認が出る。**意図した道は「はい」の 2 回目の POST（`UOC_YesNoDialog_Yes_Click`）が `ERR-NOTFOUND`**。

**呼び出しの順**（40 回目の NP と同じ順に。呼び出し元に残す確かめ）：確定＝`PostAsync(dlg, "#btnMain1")` → `ExpectDialogClosedAsync(dlg)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。取消＝`AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。**補助へ渡すのは親の `page`**。

**補助の呼び出し**：`ExpectKeptPageReturnAsync(page, data, k, ids, check, afterDisplay, ErrorRow(MsgNotFound))`（8 章）。戻った一覧の期待（共通。すべて親）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-1 | 子画面が閉じている（呼び出し元の `ExpectDialogClosedAsync(dlg)`・`ExpectNoDialogAsync()`）。**補助の外** | DEC-ORD-52 |
| H-2 | `#orderList` が見える（`Long`＝60 秒。詳細でなく一覧） | DEC-ORD-52（詳細から開いたときも一覧へ） |
| H-3 | `#orderId` が 0 件（詳細の画面ではない） | 同上 |
| H-4 | `#messageArea` = `ErrorRow(MsgNotFound)` の **1 行だけ**（完了の情報・警告・0 件の知らせは出ない） | DEC-ORD-52・規約「同時に当たるメッセージ」・`ERR-NOTFOUND` |
| H-5 | `#CustomerID` = K（検索条件が保たれる） | DEC-ORD-28・51 |
| H-6 | `#pageInfo` =「2 / 2 ページ」（保持したページが残る） | DEC-ORD-28・51 |
| H-7 | `#totalCount` =「全 24 件」（1 減る） | EV-ORD-402・403 手順 3（消された）・DEC-ORD-51（再検索） |
| H-8 | 一覧 4 行 = i = 4〜1（消した受注 i = 5 の行が無い） | 同上 |
| H-9 | `#pageNo` = `2` | DEC-CMN-08 |
| 前へ H-10〜13 | `#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 20 行 = i = 25〜6・`#messageArea` が空 | DEC-ORD-04・19（保持しているページ番号が 2）・DEC-CMN-17 |
| 復帰 H-14〜18 | 受注を 20 件足す（総件数 44・3 ページ）→ 先頭行（画面はまだ 2 ページ目の 4 行なので i = 4）の詳細 → `#btnBack`（GET のリンク）→ `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行 = i = 25〜6・`#pageNo` = `2`・`#messageArea` が空 | DEC-ORD-19（Session に保持したページが 2）・DEC-CMN-08・17 |

`afterDisplay`（戻った一覧の確かめ H-2〜H-9 の直後。「前へ」「復帰」の前）：

| 順 | 期待 | 根拠 |
| --- | --- | --- |
| H-19 | `TestData.GetUnitsInStock(p)` = 10（在庫は変わらない）。**受動の期待**（7 章の 5。司令役の範囲の取り決めで残す） | EV-ORD-402 手順 3（ロールバック）・403 手順 3 |
| H-20 | `TestData.CountOrdersOfCustomer(k)` = 24・`TestData.CountOrders(target)` = 0（意図した盤面。消した受注が無い） | 意図した道（ERR-NOTFOUND）の確かめ |
| H-21 | **取消だけ**：確認が出て承認したこと（呼び出し元の `AskCancelAsync` が、擬似ダイアログのメッセージ = `MsgCancelConfirm` を確かめる。**補助の外**） | EV-ORD-403 手順 1 |

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 開き方 | 操作（仕掛けの後） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- |
| KP-1 | `確定_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenKeptSecondPageAsync` → `OpenRowDialogAsync(target)`（一覧の行の `button.btn-ship`。`dlg`） | `FillShipAsync(dlg, "2198-05-01", s, null)` → 消す → 確定（`PostAsync(dlg, "#btnMain1")`） | `EV-ORD-402`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-2 | `確定_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync`（2 ページ目の先頭行の受注 ID のリンク → 詳細。`#btnShip` が活性）→ `OpenByAsync(Loc("#btnShip"))`（`dlg`） | `FillShipAsync(dlg, "2198-05-01", s, null)` → 消す → 確定 | `EV-ORD-402`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-3 | `取消_一覧からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenKeptSecondPageAsync` → `OpenRowDialogAsync(target)` → `dlg` の `#btnMain2` が活性 | 消す → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)`（「はい」の別のポストバックが `ERR-NOTFOUND`） | `EV-ORD-403`・`EV-ORD-108`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-51`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |
| KP-4 | `取消_詳細からERR_NOTFOUNDで保持したページが残っていたら保持したページの一覧へ戻る` | 出荷済にする → `OpenKeptSecondPageAsync` → `OpenDetailFromKeptPageAsync` → `OpenByAsync(Loc("#btnShip"))`（`dlg`）→ `#btnMain2` が活性 | 消す → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` | `EV-ORD-403`・`EV-ORD-205`・`ERR-NOTFOUND`・`F-4`・`DEC-ORD-52`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-CMN-08`・`DEC-CMN-17`・`規約：同時に当たるメッセージ` |

- **根拠の列の ID とコードの `[Basis]` は同じ書き方にする**（ケース 1 の差し戻しを受けて）。
- **写し元との違い（1 件ずつ突き合わせた）**：
  - 40 回目のケース 3 の `確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら…`（NP-3。:2096）との違い：(1) 盤面が 41 件・3 ページ目の 1 行 → **25 件・2 ページ目の先頭（5 行）**、(2) 補助が `OpenLastPageAsync`・`ExpectLastPageReturnAsync` → **`OpenKeptSecondPageAsync`・`ExpectKeptPageReturnAsync`**（期待が違う：戻りは「2 / 2 ページ」「全 24 件」・一覧 4 行・`#pageNo` = 2 で、最終ページへの寄せではない。「前へ」は 1 ページ目〔20 行 i = 25〜6〕、「復帰」は総件数 44 の 3 ページの 2 ページ目）、(3) 受注の明細と商品 P を足す（在庫の確かめ H-19。40 回目は在庫を見ない）、(4) `ExpectNoDialogAsync()` を足す（41 回目の OP-1 と同じ。40 回目の NP-3・5 は持たない）。
  - **ケース 1 のテスト仕様との違い（形を写していない確かめ）**：ケース 1 は `#shipDialog` が同じ文書の中の重なりで、H-1 が補助の中にある。ケース 3 は**別のウィンドウ**で、H-1 は補助の外（`ExpectDialogClosedAsync`・`ExpectParentReloadedAsync`・`ExpectNoDialogAsync`）。ケース 1 の取消の確認は `window.confirm`（`dialogs`）で、ケース 3 は YES/NO 擬似ダイアログ（`AskCancelAsync` が文言を確かめる。ネイティブの `dialogs` は期待にしない）。ケース 1 の確定・取消は 1 回の POST で、ケース 3 の取消は 2 回の POST（「はい」で `ERR-NOTFOUND`）。ケース 1 は詳細起点のエラーが `Back` 1 本、ケース 3 は子画面の `ErrorKey` と詳細の再読み込みの `ErrorKey` の 2 経路（作りの記録。0 章・11 章）。
  - 表示の 2 ケース（:751・:775）との違い：確定・取消の POST を通すこと・保持したページの確かめ（`#pageNo`・「前へ」「復帰」）。
- 件数：足すケース 8（KP-1〜KP-4 × 2）。`OrdTfShipScreenTests` は 100 → 108 ケース、E2E の全体は 384 → 392（**段 1 で `--list-tests` を数えた：クラス 100・全体 384**。8 を足した値は段 2 で数える）。

## 5. 保持しているページ番号を「前へ」・「復帰」でも確かめるか（決めた：確かめる）

**決めた（実装の決定。理由）**：4 つの道すべてで、「前へ」と「復帰」の 2 ケースを作る（40・41 回目と同じ。計 8 ケース）。

- 戻った一覧の**表示**は、保持したページが残る形では「2 / 2 ページ」で、表示を見るだけでは**保持しているページ番号が 2 か、ほかの値か**が分からない（保持がどの値でも、B層の検索が総ページ数に寄せるので、保持が 3 なら 24 件・2 ページの一覧は 2 ページ目に寄って同じ表示になりうる）。**保持は 2 つある**：画面の ViewState（`PPageNo`。「前へ」「次へ」はこの値から移る）と Session の一覧状態（`OrdTfListState.Save`。`?back=1` の復元と詳細から「戻る」が読む値）。別々の状態なので、片方の確かめでは、もう片方の食い違いを見逃す。
  - 「前へ」：ViewState が 2 → 1 ページ目に移る（保持が 3 なら 2 ページ目のまま。「2 / 2」）。**ViewState が 2 であることの確かめ**。
  - 「復帰」：Session の 2 を、**受注を 20 件足して総ページ数を 3 にしてから**、詳細を経て `#btnBack`（`?back=1`）で戻して「2 / 3 ページ」と見る。**足さないと、総ページ数が 2 のままなので、保持が 3 でも 2 に寄って同じ表示になり、見分けられない**（41 回目の「復帰」と同じ理由）。
- 費用は小さい（1 ケースあたり、「前へ」の 1 回のポストバックか、詳細を経る数手順）。**どちらも確かめない案は退けた**：表示だけでは、保持の食い違い（ViewState か Session のどちらかが 2 でない形）が通ってしまう。

## 6. 道の選び方（39 回目の DEC-ORD-106 の線）

入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由（作りのファイル:行）を書く。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 確定 × 一覧から | 一覧の行の `button.btn-ship` → 子画面（`from` = list）→ `#btnMain1` → `UOC_dialogScreen_btnMain1_Click`（`OrdTfShip.aspx.cs:132`。:153 の `NotFound` → :301 `PutMessage(ErrorKey)`・:302 `CloseModalScreen`）→ 親 `UOC_ModalDialog_End`（`OrdTf.aspx.cs:328`）→ `?back=1` | `UOC_FormInit`（`:105`）が保持した一覧状態で再検索し、`TakeMessage(ErrorKey)`（:141）を出す | **確かめる（KP-1）** |
| 2 | 確定 × 詳細から | 詳細の `#btnShip` → 子画面（`from` = detail）→ 同じ `UOC_dialogScreen_btnMain1_Click`（:153。`PFrom` の別は `Done` だけが見る）→ 親の詳細 `UOC_ModalDialog_End`（`OrdTfDetail.aspx.cs:167`）が詳細を再読み込み → 詳細 `UOC_FormInit`（:97〜115）が `ERR-NOTFOUND` → `PutMessages(ErrorKey)`（:113）→ `BackUrl`（`?back=1`） | 同じ `?back=1` | **確かめる（KP-2）**：サーバの `NotFound` は `from` を見ないが、**入口が別**（開く経路・詳細の再読み込みが一覧へ戻す経路・エラーの持たせ方が 2 か所）で、**`from` による分岐が将来入っても落とせる**ように代表で済ませない（12 章の W-14・W-16・W-17） |
| 3 | 取消 × 一覧から | `#btnMain2`（確認を出す。`:200`。DB は読まない）→ 「はい」`UOC_YesNoDialog_Yes_Click`（`:222`。:239 の `NotFound`）→ 同じ | 同じ | **確かめる（KP-3）**（確定と**別のメソッド・別の POST の経路**） |
| 4 | 取消 × 詳細から | 同上（from = detail） | 同じ | **確かめる（KP-4）** |
| 5 | 表示（`UOC_FormInit`）の `ERR-NOTFOUND` | `OrdTfShip.aspx.cs:105` → `NotFound` | 同じ | **作らない**（既存：`表示_消された受注は…`〔:751・:775〕。この回は確定・取消） |
| 6 | 子画面に留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `UOC_dialogScreen_btnMain1_Click` の後半・`UOC_YesNoDialog_Yes_Click` の後半（`CloseModalScreen` を呼ばない） | 一覧へ戻らない | **作らない**（範囲外。戻りが無い） |
| 7 | 閉じる・成功の後の詳細の再読み込みの `ERR-NOTFOUND` | `UOC_btnShipClose_Click`（:211）・`Done`（:293） → 詳細の再読み込みで `ERR-NOTFOUND` | 一覧 | **作らない**（範囲外：4 つ以外の道。成功の後の再読み込みでページが残る形は、次の回へ引き継ぐ。11 章） |

**代表で済ませたものは無い**（4 道とも別の入口で、8 ケース）。

## 7. 仕掛け（意図した道を通り、表示の ERR-NOTFOUND に入らないこと）

1. 消すのは**テストが作った対象の受注（i = 5）だけ**。**子画面が開いてから**（`OpenRowDialogAsync`・`OpenByAsync`＝子画面の `#shipOrderId` が見えるまで）消すので、表示（`UOC_FormInit`）の `ERR-NOTFOUND` に入れば、子画面が開いてすぐ閉じて**前提で落ちる**（`Expect(dlg.#shipOrderId).ToBeVisibleAsync(Long)`）。
2. 取消は、`dlg` の `#btnMain2` が活性なのを確かめてから消す（出荷済で開いたことの確かめ）。確認を出す 1 回目の POST が DB を読まないので確認は出て、**「はい」の POST で `ERR-NOTFOUND`**。
3. 消した直後に `CountOrdersOfCustomer(k)` = 24。一覧から開いた道は、親の `#pageInfo` が「2 / 2 ページ」のまま。詳細から開いた道は件数だけ（詳細に `#pageInfo` が無い）。
4. 戻りの `#messageArea` が**エラー 1 行だけ**（完了の情報が無い）で、成功の道（`Done`）に入っていないこと。
5. 確定・取消が `ERR-NOTFOUND` で、**対象の受注に対する更新が起きていない**こと：受注が無い（`CountOrders(target)` = 0）・在庫は 10（H-19）。**H-19 は受動の期待**：`DeleteOrder` が明細も消すので、在庫を更新する SQL は対象の行を持たず、どの実装でも 10 のまま（落とす壊し方は B層の SQL を壊す必要があり範囲外）。**司令役の範囲の取り決め（ケース 1 のレビューで決まった）に従い、範囲の表の期待として残す**。`GetUnitsInStock(p)` がテストの作った商品 P を読んでいることは、V-K5（12.3）で示す。

## 8. 補助（`ListPageReturn.cs` に**足す**。既存のメソッドの振る舞いは変えない）

| 足すもの（`ListPageReturn`） | 内容 |
| --- | --- |
| `OpenKeptSecondPageAsync(IPage page, string k, List<int> ids)` | `/Aspx/OrdTf/OrdTf.aspx` → `#CustomerID` = K → `#btnMain1`（`ClickAsync`＝ポストバックを待つ）→ `#btnPageNext` →「2 / 2 ページ」「全 25 件」・一覧 5 行 = i = 5〜1（`ExpectListAsync(page, Range(ids, 5, 1))`）まで。`OpenLastPageAsync` の 2 ページ目版。**削除の前に、戻りの確かめと同じ要素（`#pageInfo`・`#totalCount`・一覧の行）を読むので、読む先の確かめを兼ねる**（12 章） |
| `OpenDetailFromKeptPageAsync(IPage page, List<int> ids)` | 2 ページ目の先頭行（i = 5）の受注 ID のリンクを `ClickOrderIdLinkAsync(page, ids[4])` で押して詳細を開き、`#btnShip` が活性になるまで待つ（`OpenDetailFromLastPageAsync` の 2 ページ目版） |
| `ExpectKeptPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, Action afterDisplay, params MsgRow[] rows)` | 4 章の H-2〜H-18（`afterDisplay` は H-9 の直後。無ければ `null`）。`check` は「前へ」「復帰」以外は `Assert.Fail`。`rows` が無ければ `#messageArea` が空・あればその行。**親の `page` の要素だけを読む**（子画面にも同名の `#messageArea` があるので、子画面を渡さない）。子画面が閉じた確かめ（H-1）は呼び出し側。「復帰」で足す受注 20 件は `data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j))`（後片付けは `data`）。「復帰」の先頭行は `ClickOrderIdLinkAsync(page, ids[3])`、`#btnBack` は GET のリンクなので `PostbackAsync` を通さない（既存の `ExpectLastPageReturnAsync` と同じ書き方） |

- **共通にするか写すか（実装の決定）**：**`ListPageReturn.cs` に足す**（クラスに写さない。対象の仕様 3）。既存の `ExpectLastPageReturnAsync` などは**呼び出し元の 5 クラスが使うので変えない**。足すだけなので、ほかの 4 クラスに影響しない（新しい名前は、どのクラスの private なメソッドとも重ならない見込み：段 2 で `grep` して確かめる）。
- **変える必要が出たら、作らずに申告する**（既存の補助の振る舞いを変えると、使う全クラスを流す）。今のところ出ていない。
- テストのクラスに足す private なメソッドは、**要るなら少数**（4 つのテストに共通の準備〔ids の作成・対象の明細・出荷済にする〕と、消す・件数の確かめ〔親の `#pageInfo` を読むか読まないか〕をまとめるときだけ。名前は段 2 で決める）。

## 9. 作らないケースと理由

6 章の 5〜7 のとおり。ほかに：
- **詳細から開いた確定・取消の「1 ページ・全 1 件」の形**（2 章の表で無い）：ページの保持を確かめない形。この回の目的（ページが残る形）と別なので作らない。
- **ページが残る形の `表示_`（`UOC_FormInit`）**：既存（:751・:775）。
- **検証の違反と消えた受注が重なる形**：`DEC-ORD-112`（定めない）。
- **確定が出荷済の受注の「出荷情報の更新」の `ERR-NOTFOUND`**：未出荷からの確定を代表にする（`UOC_dialogScreen_btnMain1_Click` は同じ :153 で、`PShipped` の別は B層に渡るだけ。`EV-ORD-402` 手順 3 は表示時点の別に依らず同じ分岐）。範囲の外。

## 10. 仕様の決定

**人に上げる仕様の決定は 0 件**。期待は、すべて決定記録（`DEC-ORD-52`・`28`・`51`・`04`・`19`・`06`・`DEC-CMN-08`・`17`）と本文（`EV-ORD-402`・`403`・`ERR-NOTFOUND`）から起こせた（残る形で戻る先・表示するページ・保持しているページ番号〔2〕・エラー 1 行）。`DEC-ORD-52` は「ダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラーを出す」と決めており、**残る形の戻りを分けて書いた決定は無い**が、`DEC-ORD-28`（保持された一覧状態で戻る）・`51`（再検索は保持された一覧状態）が、ページが無くならないときは**保持したページのまま**になることをそのまま決めている（無くなったときだけ `DEC-ORD-23`・`111` で最終ページ）。

## 11. 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **問い（受動の期待。ケース 1 のレビューで決まった取り決めを、このケースに当てた）**：H-19（在庫は 10 のまま）は、範囲の「直す範囲」2 が求める期待だが、`TestData.DeleteOrder` が `[Order Details]` を消してから `Orders` を消す（`TestData.cs`）ので、受注が無くなれば在庫を動かす元の行がどの実装にも残らず、**どの実装でも通る期待**になる（落とす壊し方は B層の SQL を壊す必要があり範囲外）。受動の期待として残すか、外すか。
  - **司令役の答え（範囲の取り決め。仕様の決定ではない。ケース 1 で決まったものを、ケース 3 に当てる）：受動の期待として残す**。理由：範囲の「直す範囲」2 が求める期待で、41 回目にも「落とせない期待」として記録した同じ形。残すので、`GetUnitsInStock(p)` が**テストの作った商品 P を読んでいる**ことを、テスト側の一時の確かめ V-K5（12.3）で示す。**司令役の答え：ケース 3 にも当てる**（ケース 3 の段 1 の差し戻しで確認された）。
- **範囲外で見つけたもの**（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）：
  - **詳細から開いた確定・取消の `ERR-NOTFOUND` の「1 ページ・全 1 件」の形が無い**（2 章）。ページを保持していることを確かめない形で、この回の目的の外。
  - **成功の後の詳細の再読み込みの `ERR-NOTFOUND` でページが残る形**（範囲外に例示された道）：既存は無くなる形（`確定_詳細の再読み込みのERR_NOTFOUND…`〔:2196〕・`取消_詳細の再読み込みのERR_NOTFOUND…`〔:2220〕）だけ。残る形は無い。
  - **並べ替えの保持**（DEC-ORD-28 の一覧状態に入るが、この回のケースは既定の並びだけ。戻りは `?back=1` の復元で、並べ替えを保つことは既存の `一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` の類が確かめている見込み。ケース 1 のレビューで挙がった。決定のレポートに司令役が記録する）。
  - **範囲の表に無い補助の写し**（`ClickAsync` の待ち方の差・`ClickOrderIdAsync`・`ExpectPageAsync` など）は、今回も変えない。
  - **詳細から開いた道の `ERR-NOTFOUND` は、エラーの持たせ方が 2 か所に重なっている**（`OrdTfShip.aspx.cs:301` と `OrdTfDetail.aspx.cs:113`。どちらか 1 つを消してもテストは通る）。壊す確かめでは、片方だけ消しても落ちない冗長として、両方を消す形で入口ごとに落とす（12 章の W-16・W-23・W-24）。これは申告であって問題ではない。

## 12. 段 2 の確かめ方（予定）

### 12.1 最初から通る見込み

- **KP-1〜KP-4 の 8 ケースは、最初から通る見込み**（`OrdTfShip.aspx.cs`・`OrdTf.aspx.cs`・`OrdTfDetail.aspx.cs` を読んで、6 章のとおり、確定・取消の `ERR-NOTFOUND` が `?back=1` の復元を通ると確かめた）。**HEAD の実装で流して確かめる。見込みで書かない**。落ちたら作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読み直した**。その決まりを次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`?back=1`）のときだけ**壊す（`OpenKeptSecondPageAsync` は `?back=1` を通らないので前提で先に落ちない）。(2) 知らせが次の操作で消えることの壊し方は、`PutMessage` の積み直しでなく**別の置き場（Session の別のキー）**に置き換える（W-13）。(3) 「復帰」の 2 回目以降の `?back=1` だけ壊す形は、`?back=1` の回数（Session のカウンタ）で分ける（W-10〜W-12）。(4) **時間切れで落ちる壊し方**（親が一覧へ戻らない〔`#orderList` が見えない。`Long`＝60 秒。1 ケース約 65 秒〕）は 8 ケースだと 1 回 2 分を超えるので、**1 ケースに絞る**（W-20・W-21）。(5) **Web Forms は 2 経路が冗長**（詳細の道は子画面と詳細の再読み込みが同じエラーを持たせる）ので、片方だけを壊しても通る。入口ごとに落とすときは両方を壊す（W-16・W-23・W-24）。(6) 41 回目の実測：`.aspx` を変えず code-behind の `LiteralControl` で印を足せば、ビューが開かない形の無効が起きない（W-18）。

### 12.2 期待 → それを落とす壊し方

壊すのは `WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs`（L）・`OrdTfShip.aspx.cs`（C）・`OrdTfDetail.aspx.cs`（D）を一時的に。Web を組み直して流し（`MSBuild WebForms_Sample.csproj`。終了コードとエラーの数を読んでから流す）、戻す（戻したファイルは更新時刻を今にして組み直す。壊す前後で `md5`）。行番号は HEAD（`5dd8573`）のもの（P層の 3 ファイルは 41 回目から変わっていない）。**流すのは足した 8 ケース**（`Name~保持したページが残っていたら`。W-20・W-21 だけ 1 ケース）。「`?back=1` のとき」は `this.Request.QueryString["back"] == "1"` で分ける。

| 壊し方 | 壊す箇所と壊し方 | 失敗するはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| W-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 8/8：H-6：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| W-2＋W-3 | L:150 `this.ExecuteSearch(pageNo);` の後に `if (st != null) { this.PPageNo = st.PageNo + 1; st.PageNo = st.PageNo + 1; OrdTfListState.Save(st); }`（**1 か所の変更で ViewState も Session も 3 になる**。「前へ」は ViewState だけ、「復帰」は Session だけを読むので、落ちる行で分かる） | 「前へ」4：H-10：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」4：H-14：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`（**「復帰」が受注を足す理由の確かめ**） |
| W-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` をコメントに | 8/8：H-5：`expected value '<K>'／But was: ''` |
| W-5 | L:596 `totalCount.Text` の件数を、`?back=1` のときだけ +1 | 8/8：H-7：`expected '全 24 件'／But was: '全 25 件'` |
| W-6 | L:545 `orderList.DataBind()` の後に、`?back=1` のときだけ `this.orderList.Rows[0].Visible = false;` | 8/8：H-8（一覧の行）：`expected count '4'／But was: '3'` |
| W-7 | L:599 `pageNo.Text` を、`?back=1` のときだけ `(rv.PageNo + 1).ToString(inv)` | 8/8：H-9：`expected value '2'／But was: '3'` |
| W-8＋W-10 | L:305 `UOC_btnPagePrev_Click` の `MovePage(...)` の後に `this.totalCount.Text = "全 25 件";`。L:150 の後（`?back=1`）に、Session のカウンタが 2 以上のとき `this.totalCount.Text = "全 45 件";` | 「前へ」4：H-11：`expected '全 24 件'／But was: '全 25 件'`。「復帰」4：H-15：`expected '全 44 件'／But was: '全 45 件'` |
| W-9＋W-11 | 同じ場所で `this.orderList.Rows[0].Visible = false;`（`prev`／カウンタ ≥ 2） | 「前へ」4：H-12（一覧の行）：`count '20'／But was: '19'`。「復帰」4：H-16：同じ |
| W-12 | L:150 の後（`?back=1`・カウンタ ≥ 2）に `this.pageNo.Text = (this.PPageNo + 1).ToString();` | 「復帰」4：H-17：`expected value '2'／But was: '3'` |
| W-13 | L:150 の前後で、`?back=1` の 1 回目に読んだエラーを Session の別のキー（`StaleErr`）にも書き、2 回目以降の `?back=1`（L:147 の後）と `MovePage`（L:347 の `ClearMessages()` の後）が、そのキーの知らせを `AddMessage(true, …)` で足す | 8/8：H-13（前へ）・H-18（復帰）：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。1 回目の戻りの確かめは通る |
| W-14 | C:301 `NotFound` の `OrdTfListState.PutMessage(OrdTfListState.ErrorKey, message);` を `if (this.PFrom == "detail") …` に（**一覧から開いたときだけ、エラーを持たせない**） | 一覧から開いた KP-1・KP-3 の 4 ケースが H-4：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。詳細から開いた 4 ケースは通る（詳細の再読み込みが持たせる） |
| W-15 | C:301 の `ErrorKey` → `InfoKey`（エラーを情報として運ぶ。「種類」の確かめ） | 8/8：H-4：一覧から開いた 4 は `種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]`。詳細から開いた 4 は、詳細の再読み込みが `ErrorKey` を持たせるので **エラー 1 行＋情報 1 行の 2 行**：`行の数が違う（期待 1：／実際 2：…）`（落ち方の値は段 2 で実測） |
| W-16 | C:301 を `if (this.PFrom != "detail") …` に、**かつ** D:113 `OrdTfListState.PutMessages(OrdTfListState.ErrorKey, errors.ToArray());` をコメントに（**詳細から開いたときだけ、エラーを持たせない。冗長な 2 経路を両方消す**） | 詳細から開いた KP-2・KP-4 の 4 ケースが H-4（実際 0 行）。一覧から開いた 4 ケースは通る |
| W-17 | D:107 `errors.Add(rv.ErrorMessage);` を 2 回に（詳細の再読み込みが同じエラーを 2 行持たせる） | **落とせなかった**（0/8。同じ文言は `AddMessage` が 1 行にまとめる。`OrdTf.aspx.cs:505`。代わりに W-17′〔別の文言の行を足す。詳細から開いた 4 ケースが H-4：`行の数が違う（期待 1／実際 2）`。一覧から開いた 4 ケースは通る〕、14.3） |
| W-18 | L:150 の後（`?back=1` のときだけ）に `this.messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"));`（`.aspx` は変えない） | 8/8：H-3：`expected count '0'／But was: '1'`（親が再読み込みされるのを待ってから補助を呼ぶので、新しい画面で確かめている。41 回目の S-14 で落ちた。落ちなければ「落とせない」と申告） |
| W-19 | L:330 `UOC_ModalDialog_End` の `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` → `?back=1` なし | 一覧から開いた KP-1・KP-3 の 4 ケースが H-4（`期待 1／実際 0`。一覧は再読み込みされるが、保持した状態を復元せず、エラーも出さない）。詳細から開いた 4 ケースは通る（詳細の `BackUrl` は `?back=1`） |
| W-20 | L:330 の `FxRedirect(...)` をコメントに（親が再読み込みされない）。**KP-1「前へ」の 1 ケースに絞って流す** | 時間切れの形：H-2 `#orderList` が見える（`Long`）：`Locator expected to be visible`（約 65 秒）。ほかの一覧起点の 3 ケースも同じ行で落ちる見込み（流さない） |
| W-21 | D:169〜171（`UOC_ModalDialog_End`〔:167〕の中の `this.FxRedirect(...)`）をコメントに（詳細が再読み込みされない）。**KP-2「前へ」の 1 ケースに絞って流す** | 時間切れの形：H-2（詳細から一覧へ戻らない）：約 65 秒。ほかの詳細起点の 3 ケースも同じ見込み（流さない） |
| W-22 | C:302 `NotFound` の `this.CloseModalScreen();` をコメントに（子画面が閉じない） | 8/8：呼び出し元の `ExpectDialogClosedAsync(dlg)`：`子画面が閉じていない`（10 秒。**確定 4 と取消 4 の 2 回に分けて流す**：1 ケース 13〜16 秒 × 4 ＋起動） |
| W-23 | **確定の入口**：D:113 をコメントに、**かつ** C:153（`UOC_dialogScreen_btnMain1_Click` の `NotFound`）の `this.NotFound(rv.ErrorMessage);` → `this.CloseModalScreen();`（エラーを持たせずに閉じる） | 確定の KP-1・KP-2 の 4 ケースが H-4（実際 0 行）。取消の 4 ケースは通る |
| W-24 | **取消の入口**：D:113 をコメントに、**かつ** C:239（`UOC_YesNoDialog_Yes_Click` の `NotFound`）の `this.NotFound(rv.ErrorMessage);` → `this.CloseModalScreen();` | 取消の KP-3・KP-4 の 4 ケースが H-4（実際 0 行）。確定の 4 ケースは通る |
| W-25 | C:204 `ShowYesNoMessageDialog(…, MsgCancelConfirm, "確認")` の `MsgCancelConfirm` → `"x"`（確認の文言） | 取消の KP-3・KP-4 の 4 ケースが `AskCancelAsync` の `#lblmessage`（H-21）：`expected '出荷を取り消し、在庫を戻します。よろしいですか？'／But was: 'x'`。確定の 4 ケースは通る |

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待 | それを落とす壊し方 |
| --- | --- |
| H-1 子画面が閉じる・残っていない（呼び出し元） | W-22 |
| H-2 `#orderList` が見える | W-20・W-21（1 ケースに絞る） |
| H-3 `#orderId` が 0 件 | W-18（通るなら「落とせない」と申告） |
| H-4 `#messageArea` = エラー 1 行（有無・種類・数） | W-14・W-15・W-16・W-17′・W-19（入口は W-23・W-24） |
| H-5 `#CustomerID` = K | W-4 |
| H-6 `#pageInfo` =「2 / 2 ページ」 | W-1 |
| H-7 `#totalCount` =「全 24 件」 | W-5 |
| H-8 一覧 4 行 | W-6 |
| H-9 `#pageNo` = `2` | W-7 |
| 「前へ」H-10〜13（`#pageInfo`・`#totalCount`・一覧 20 行・`#messageArea` が空） | W-2＋W-3・W-8＋W-10・W-9＋W-11・W-13 |
| 「復帰」H-14〜18（`#pageInfo`・`#totalCount`・一覧 20 行・`#pageNo`・`#messageArea` が空） | W-2＋W-3・W-8＋W-10・W-9＋W-11・W-12・W-13 |
| H-19 在庫 = 10 | **アプリを壊して落とす方法は無い**（受動の期待として残す。司令役の取り決め。7 章の 5・11 章）。読む先（テストの作った P）は V-K5（テスト側）で落とす |
| H-20 K の受注 24 件・`CountOrders(target)` = 0 | V-K3（テスト側。読む先の確かめ） |
| H-21 取消の確認の文言 | W-25 |
| 4 つの入口（確定・取消 × 一覧から・詳細から） | W-14・W-16（一覧／詳細）・W-23・W-24（確定／取消） |

### 12.3 読む先・仕掛けの確かめ（Red の段。テスト側の一時の変更。Web は組み直さない。既存の画面を使う）

**補助（`ListPageReturn.cs` に足したもの）が、意図した先を読んでいること**を、Red の段で確かめる。Web Forms では、**子画面にも同名の `#messageArea`・`#btnMain1`・`#btnMain2` がある**（別のウィンドウ）ので、**取り違えがあれば、通る・落ちるの両方が嘘になる**。Red では新しいケースが最初から通るので、読み違いが「通る」に隠れる。そこで、**既存の画面（`?back=1` の GET）に対して補助を直接呼ぶ一時のテスト**を使い、読む先が正しいこと（通る）と、読む先を間違えると落ちること（落ちる）を示す。**1 回の組み立て・1 回の流しにまとめる**：

| # | 一時の変更 | 期待される結果 |
| --- | --- | --- |
| V-K1 | 一時のテスト（25 件・2 ページ目を開く → 対象 i = 5 を消す → `/Aspx/OrdTf/OrdTf.aspx?back=1` の GET → `ExpectKeptPageReturnAsync(page, data, k, ids, check, null)`（`rows` なし）を「前へ」「復帰」の 2 ケースで呼ぶ | **2 ケースとも通る**。`?back=1` の GET は保持した一覧状態（2 ページ目）で再検索し、知らせは出ない（Session が空）ので、補助が**一覧の `#pageInfo`・`#totalCount`・一覧の行・`#pageNo`・`#messageArea` を正しく読んでいること**・「前へ」「復帰」の分岐が正しい値を期待していること（1 / 2・2 / 3・全 44 件）を示す（陽性の対照） |
| V-K2 | V-K1 と同じで `rows` に `ErrorRow(MsgNotFound)` | **2 ケースとも H-4 で落ちる**：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。`#messageArea` を一覧の領域として正しく読んでいる（ほかの画面の同名の領域を読んでいない）ことを示す |
| V-K3 | `AssertKeptAfter`（呼び出し元の private。H-19〜H-20 をまとめたもの）の `CountOrdersOfCustomer` の期待を 24 → 25 に | KP-1〜KP-4 の `Expected: 25／But was: 24`（`afterDisplay`。表示の確かめを通ってから落ちる。ケース 1 の実測と同じ形。計画は 1 ケースでも、共通の private なので全ケースで落ちる） |
| V-K4 | 一時のテスト：対象を消してから `OpenRowDialogAsync(target)`（表示の `ERR-NOTFOUND` の道へ） | **落ちる**：`OpenByAsync`（`#shipOrderId` が見えるまで）。子画面が開いてすぐ閉じる。**意図した道（確定・取消の `ERR-NOTFOUND`）に入ったことを、操作の前の確かめが見分ける**ことを示す。**実測は約 4 秒**（子画面が開いてすぐ閉じ、`#shipOrderId` が `hidden`。時間切れの形ではなかった。1 ケースだけ流した。14.3） |
| V-K5 | `AssertKeptAfter` の在庫の期待を 10 → 9 に（`GetUnitsInStock(p)` が、テストの作った商品 P の在庫を読んでいることを示す。H-19 は受動の期待なので、アプリを壊しては落とせない） | KP-1〜KP-4 の `Expected: 9／But was: 10`（`afterDisplay`。H-19 が先に評価される）。（`AssertKeptAfter` は H-19 → H-20 の順に評価するので、**V-K3 と V-K5 を分けて見せるため、V-K3 は件数の行だけ、V-K5 は在庫の行だけを変える 2 回の別の組み立て・別の流しにする**） |
| V-K6 | 一時のテスト：KP-1 の準備のまま、子画面を開いて消した後、**補助に `dlg`（子画面）を渡す**（`ExpectKeptPageReturnAsync(dlg, …)`）。**1 ケースだけ**流す | **落ちる**：H-2 `#orderList` が見える（子画面に `#orderList` は無い。`Long`。約 65 秒）。補助が渡された窓の要素を読み、取り違えを許さない（呼び出し側が親の `page` を渡す必要がある）ことを示す |

### 12.4 流し方（段 2 の実装役）と、壊す確かめの流しの分け方・長さの見積もり

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足したテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない）。`ListPageReturn.cs` に足しただけなので、ほかのクラスは影響しない（既存のメソッドは変えない）。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルは scratchpad だけ・テストのデータの件数）は 41 回目の B.10.4 と同じ。
- **足した 8 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~保持したページが残っていたら`（件数は `--list-tests --filter` で数える。8 の見込み）。1 回（約 1 分 10 秒。41 回目の Web Forms は 6 ケース 33 秒）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 100 ケース＋足した 8 ＝ 108）：`--filter` で 1 回 2 分ほどに分ける。分け方（件数は `--list-tests --filter` で数え、合計が 108 と一致することを確かめる。**`Name~` は部分一致で、`確定_取消_…` が `確定_` にも `取消_` にも当たり、足した 8 ケースの名前も `確定_`・`取消_`・`ERR_` に当たるので、`Name!~確定_`・`Name!~保持したページが残っていたら` を付けて重ならないようにする**）：1＝`確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含むもの（足した 8 を除く。16）／2＝`確定_` の残り（19）／3＝`取消_`・`子画面_`・`出荷_`（`Name!~確定_`。足した 8 を除く。22）／4＝`閉じる_`（`Name!~確定_`。20）／5＝`一覧_`・`詳細_`・`表示_`（`Name!~確定_`・`Name!~取消_`・`Name!~閉じる_`。23）／6＝足した 8。合計 16＋19＋22＋20＋23＋8＝108。1 件約 5 秒なので 1 回 2 分前後（41 回目の回 3〔22 件〕は壁で 2 分 9 秒だった。分け直すかは段 2 で実測して決め、記録する）。
- **壊す確かめの流しの分け方と長さの見積もり**：1 回の流しは**足した 8 ケース**（W-20・W-21・V-K4・V-K6 は 1 ケースに絞る）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順）＋起動の約 20〜30 秒（Web Forms。41 回目の実測：6 ケース全部が落ちる壊し方で約 49〜60 秒）。**8 ケース全部が落ちる壊し方で約 70〜90 秒**、一部だけが落ちる壊し方はそれより短い。**時間切れで落ちる壊し方**（W-20・W-21・V-K4・V-K6。約 65 秒/ケース）は 1 ケースに絞る（約 70〜80 秒）。「子画面が閉じていない」（W-22）は 1 ケース 13〜16 秒 × 4 ＋起動で、**確定 4・取消 4 の 2 回に分ける**（各約 80〜90 秒）。
  - **組み立て（Web。`WebForms_Sample.csproj` を MSBuild で）と流し**：影響するケースが重ならない（または同じ入口の違う行の）ものを同じ組み立てにまとめて、**W-1 / W-4 / W-5 / W-6 / W-7 / W-18 / W-2＋W-3 / W-8＋W-10 / W-9＋W-11 / W-12 / W-13 / W-14 / W-15 / W-16 / W-17 / W-19 / W-20 / W-21 / W-22（2 回流す）/ W-23 / W-24 / W-25 = 22 回の組み立て・23 回の流し**、テスト側の一時の変更（12.3。V-K1・V-K2・V-K3 と V-K5〔別々の組み立て〕・V-K4・V-K6）**5 回ほど**＝**約 28 回の流し**。壊す確かめ全体で約 50〜60 分の見込み（組み立て約 1 分＋流し約 1〜1.5 分 × 28。41 回目の Web Forms の壊す確かめ 約 21 件分より多いのは、冗長な 2 経路〔W-14〜W-17・W-23・W-24〕を別々に落とすため）。**1 回の流しは 2 分未満**。
  - 戻した後：壊した 3 ファイル（L・C・D）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 8 ケース＋触った既存のケース（`確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND`・`表示_消された受注は…`〔:751・:775〕・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` など、壊し方が通る既存のケース）を流し直す。

## 13. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。`scripts/db-counts.ps1` を 1 回だけ流した（10:19。受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。始めの値のとおり）。`dotnet build WebForms_Sample.E2ETests.csproj`（終了コード 0・エラー 0）と `--list-tests`（クラス 100・全体 384）を 1 回ずつ流した（テストは流していない）。
- **仕様の決定は 0 件**（10 章）。**実装の決定**：保持ページ番号を「前へ」「復帰」の両方で確かめる（5 章）・補助は `ListPageReturn.cs` に足す（8 章）・4 つの道すべてを別のケースにする（6 章）。
- **アプリを壊して落とす方法が無い期待が 1 つ**ある：H-19（在庫が変わらない）。受動の期待として残す（司令役の取り決めをケース 3 に当てた。11 章）。読む先は V-K5（12.3）で確かめる。
- 補助（`ListPageReturn.cs`）の**既存の振る舞いを変える必要は出ていない**。
- 範囲の表と食い違う箇所は無かった（2 章）。範囲外の不足は 11 章に書いた。
- **Web Forms 固有の申告**：詳細から開いた道の `ERR-NOTFOUND` は、エラーの持たせ方が 2 か所に重なっている（11 章）。片方だけ壊しても落ちないので、壊す確かめを多く（冗長な 2 経路を別々に）計画した。

## 14. 段 2 の記録（実装役。2026-12-20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `5dd8573` の上）

### 14.1 変えたファイル

- `WebForms_Sample.E2ETests\ListPageReturn.cs`：`OpenKeptSecondPageAsync`・`OpenDetailFromKeptPageAsync`・`ExpectKeptPageReturnAsync`（8 章）を足した。**既存のメソッドは 1 行も変えていない**。ヘッダの更新履歴に 1 行足した。
- `WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`：4 メソッド（KP-1〜KP-4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]`＝8 ケース）と、private な補助 4 つ（入れ物のクラス `KeptData` と、メソッド 3 つ＝`NewKept`・`VanishTargetAsync`・`AssertKeptAfter`）を、ファイルの末尾に足した。`[Basis]` は 4 章の根拠の列のとおり（**KP-2・KP-4 に `DEC-ORD-104` は入れていない**）。既存のケースの `Expect`・`Assert`・`[Basis]` は変えていない。ヘッダの更新履歴に 1 行足した。
- P層（`OrdTf.aspx.cs`・`OrdTfShip.aspx.cs`・`OrdTfDetail.aspx.cs`）は壊す確かめで一時に変えたが、戻した（14.4）。`.aspx` は変えていない。
- テスト仕様と違う形にした箇所：**`VanishTargetAsync(d, fromList)` に引数を足した**（一覧から開いた道だけ親の `#pageInfo` を確かめ、詳細から開いた道は件数だけ。4 章・7 章の 3 のとおり）。`dialogs` は期待にしていない（4 章の H-21 のとおり `AskCancelAsync` が文言を確かめる）。ほかは 4 章・8 章のとおり。

### 14.2 件数と最初の流し

- `--list-tests`（組み立ての後。終了コード 0・エラー 0）：`OrdTfShipScreenTests` **108**（100＋8）・E2E 全体 **392**（384＋8）・足した 8。12.4 の見込みどおり（段 2 の最初に、足す前の 100・384 も 12.4 のとおり数えてある）。
- **足した 8 ケースは最初から通った**（作りは合っている。段 3・4 は無い）：10:28:21〜10:32:31、合格 8（テストの所要 42 秒。**壁が 4 分 10 秒かかったのは、Web を組み直した直後の `.aspx` の動的コンパイル〔冷えた起動〕。2 回目以降は壁 約 1 分 20 秒〜2 分**）。起動の前の確かめ（10:28）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 8.1 GB・`aspnet_state` Running・件数は始めの値。

### 14.3 壊す確かめの結果

壊したのは `OrdTf.aspx.cs`（L）・`OrdTfShip.aspx.cs`（C）・`OrdTfDetail.aspx.cs`（D）。**流したのは、毎回、足した 8 ケース**（`Name~保持したページが残っていたら`。W-20・W-21・W-22・W-25・V-K4・V-K6 は 12.4 のとおり絞った）。Web は `MSBuild WebForms_Sample.csproj`（`BUILD_EXIT=0` を読んでから流した）。落ちた行は `ListPageReturn.cs` の行（203＝H-2 `#orderList`／204＝H-3 `#orderId`／206＝H-4 `#messageArea`／207＝H-5 `#CustomerID`／208＝H-6 `#pageInfo`／209＝H-7 `#totalCount`／210・58＝H-8 一覧の行／211＝H-9 `#pageNo`／212＝`afterDisplay`／「前へ」217〜220＝H-10〜13／「復帰」231〜235＝H-14〜18）と、`OrdTfShipScreenTests.cs` の行（287＝`ExpectDialogClosedAsync`・316＝`AskCancelAsync` の確認の文言）。時刻は壁、「所要」はテストの所要。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実測） | 流した時刻（壁。所要） |
| --- | --- | --- | --- | --- | --- |
| W-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 8/8 | 208（H-6） | `expected '2 / 2 ページ'／But was: '1 / 2 ページ'` | 10:32:46〜10:34:33（1 m 17 s） |
| W-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` をコメントに | 8/8 | 207（H-5） | `expected value '<K>'／But was: ''` | 10:34:45〜10:36:30（1 m 17 s） |
| W-5 | L:596 `totalCount.Text` の件数を、`?back=1` のときだけ +1 | 8/8 | 209（H-7） | `expected '全 24 件'／But was: '全 25 件'` | 10:36:42〜10:38:27（1 m 17 s） |
| W-6 | L:545 `orderList.DataBind()` の後に、`?back=1` のときだけ `Rows[0].Visible = false;` | 8/8 | 58（H-8 の件数） | `expected count '4'／But was: '3'` | 10:38:38〜10:40:24（1 m 17 s） |
| W-7 | L:599 `pageNo.Text` を、`?back=1` のときだけ `(rv.PageNo + 1)` | 8/8 | 211（H-9） | `expected value '2'／But was: '3'` | 10:40:36〜10:42:23（1 m 18 s） |
| W-18 | L:150 `ExecuteSearch(pageNo);` の後に、`?back=1` のときだけ `messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"))`（`.aspx` は変えない） | **8/8** | 204（H-3）。**落とせた**（「落とせない」の申告は不要） | `expected count '0'／But was: '1'` | 10:42:36〜10:44:23（1 m 17 s） |
| W-2＋W-3 | L:150 の後に `if (st != null) { PPageNo = st.PageNo + 1; st.PageNo = st.PageNo + 1; OrdTfListState.Save(st); }`（**1 か所の変更で ViewState も Session も 3 になる**） | 8/8（前へ 4・復帰 4） | 前へ：217（H-10）／復帰：231（H-14） | 前へ：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。復帰：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 10:44:34〜10:46:25（1 m 21 s） |
| W-8＋W-10 | L:305 `UOC_btnPagePrev_Click` の `MovePage` の後に `totalCount.Text = "全 25 件";`。L:150 の後（`?back=1`）に Session のカウンタ（`BackCnt`）≥ 2 のとき `totalCount.Text = "全 45 件";` | 8/8 | 前へ：218（H-11）／復帰：232（H-15） | `expected '全 24 件'／But was: '全 25 件'`／`expected '全 44 件'／But was: '全 45 件'` | 10:46:37〜10:48:27（1 m 22 s） |
| W-9＋W-11 | 同じ場所で `orderList.Rows[0].Visible = false;`（`prev`／`BackCnt` ≥ 2） | 8/8 | 前へ：219（H-12）／復帰：233（H-16）（ともに 58 から） | `expected count '20'／But was: '19'` | 10:48:39〜10:50:31（1 m 23 s） |
| W-12 | L:150 の後（`?back=1`・`BackCnt` ≥ 2）に `pageNo.Text = (PPageNo + 1).ToString();` | **4/8**（復帰 4。前へ 4 は合格） | 234（H-17） | `expected value '2'／But was: '3'` | 10:50:42〜10:52:14（1 m 3 s） |
| W-13 | L:`TakeMessage(InfoKey)` の後で、読んだエラーを Session の別のキー（`StaleErr`）にも書き、空のときそこから補う。`MovePage`（`ClearMessages()` の後）も同じキーから `AddMessage(true, …)` | 8/8 | 前へ：220（H-13）／復帰：235（H-18） | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | 10:52:29〜10:54:29（1 m 28 s） |
| W-14 | C:301 `NotFound` の `PutMessage(ErrorKey, message)` を `if (this.PFrom == "detail")` に | **4/8**（一覧から開いた KP-1・KP-3。詳細から開いた 4 は合格） | 206（H-4） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 10:54:41〜10:56:15（1 m 2 s） |
| W-15 | C:301 の `ErrorKey` → `InfoKey` | 8/8 | 206（H-4） | 一覧から開いた 4：`種類 Error の行の数が違う（期待 1／実際 0）：[(text-info) 対象のデータは存在しません。]`。詳細から開いた 4（見込みどおり）：`行の数が違う（期待 1／実際 2：[(text-danger) …｜(text-info) …]）` | 10:56:26〜10:58:22（1 m 25 s） |
| W-16 | C:301 を `if (this.PFrom != "detail")` に、**かつ** D:113 `PutMessages(ErrorKey, errors.ToArray());` をコメントに（冗長な 2 経路を両方消す） | **4/8**（詳細から開いた KP-2・KP-4。一覧から開いた 4 は合格） | 206（H-4） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 10:58:38〜11:00:20（1 m 6 s） |
| W-17（同文の重複） | D:107 `errors.Add(rv.ErrorMessage);` を同じ文言で 2 回に | **0/8（落とせなかった）** | — | **8 ケースとも合格**。一覧の `AddMessage`（`OrdTf.aspx.cs:505`）が同じ文言を 1 行にまとめる（`if (!list.Contains(text)) list.Add(text);`）ので、同文の重複は画面に出ない | 11:00:32〜11:01:55（48 s） |
| W-17′ | D:107 の次に、**別の文言**（`rv.ErrorMessage + "（重複）"`）を `errors.Add`（詳細の再読み込みが別のエラー行を持たせる） | 4/8（詳細から開いた 4。一覧から開いた 4 は合格） | 206（H-4） | `行の数が違う（期待 1／実際 2：[(text-danger) 対象のデータは存在しません。｜(text-danger) 対象のデータは存在しません。（重複）]）`。**エラー 1 行だけの期待が、詳細の再読み込みが持たせる行を見ている** | 11:02:17〜11:03:45（59 s） |
| W-19 | L:330 `UOC_ModalDialog_End` の `FxRedirect("…OrdTf.aspx?back=1")` → `?back=1` なし | 4/8（一覧から開いた KP-1・KP-3。詳細から開いた 4 は合格） | 206（H-4） | `行の数が違う（期待 1／実際 0）` | 11:03:57〜11:05:27（1 m 1 s） |
| W-22 | C:302 `NotFound` の `CloseModalScreen();` をコメントに。**確定 4・取消 4 の 2 回に分けた** | 4/4＋4/4 | 287（`ExpectDialogClosedAsync`。取消は `AnswerAsync`〔328〕から） | `Expected: True／But was: False`（子画面が閉じていない。1 ケース 13〜16 秒） | 確定：11:05:38〜11:07:03（55 s）／取消：11:07:11〜11:08:30（58 s） |
| W-23 | D:113 をコメントに、**かつ** C:153（確定の `NotFound`）→ `CloseModalScreen();` | 4/8（確定 KP-1・KP-2。取消は合格） | 206（H-4） | `行の数が違う（期待 1／実際 0）` | 11:08:43〜11:10:12（1 m） |
| W-24 | D:113 をコメントに、**かつ** C:239（取消の「はい」の `NotFound`）→ `CloseModalScreen();` | 4/8（取消 KP-3・KP-4。確定は合格） | 206（H-4） | `行の数が違う（期待 1／実際 0）` | 11:10:26〜11:11:56（1 m） |
| W-25 | C:204 `ShowYesNoMessageDialog(…, MsgCancelConfirm, …)` の `MsgCancelConfirm` → `"x"`。**取消 4 ケースだけ流した** | 4/4 | 316（`AskCancelAsync` の `#lblmessage`。H-21） | `expected '出荷を取り消し、在庫を戻します。よろしいですか？'／But was: 'x'` | 11:12:07〜11:13:11（35 s） |
| W-20 | L:330 の `FxRedirect(...)` をコメントに。**KP-1「前へ」の 1 ケースだけ** | 1/1 | 203（H-2 `#orderList` が見える。`Long`） | `Locator expected to be visible`（時間切れの形。**1 m 5 s**） | 11:13:28〜11:15:01 |
| W-21 | D:169〜171（`UOC_ModalDialog_End` の `this.FxRedirect(...)`）を `if (false) …` に。**KP-2「前へ」の 1 ケースだけ** | 1/1 | 203（H-2） | `Locator expected to be visible`（**1 m 5 s**） | 11:15:13〜11:16:47 |

**読む先・仕掛けの確かめ（V-K。12.3。Red の段）**：テストの側の一時の変更（`OrdTfShipScreenTests.cs` に一時のテスト `VKtmp_K1`・`VKtmp_K2`・`VKtmp_K4`・`VKtmp_K6` と、`AssertKeptAfter` の期待の一時の変更。戻した）。

| # | 一時の変更 | 結果（流した時刻・所要） |
| --- | --- | --- |
| V-K1 | 25 件・2 ページ目 → 対象 i = 5 を消す → `/Aspx/OrdTf/OrdTf.aspx?back=1` の GET → `ExpectKeptPageReturnAsync(page, …, null)`（前へ・復帰） | **2 ケースとも合格**（補助が親の一覧の要素を正しく読む。陽性の対照）。11:17:30〜11:19:01（12 ケースの流しの中。所要 1 m 2 s） |
| V-K2 | 同じで `rows` に `ErrorRow(MsgNotFound)` | **2 ケースとも H-4（`ListPageReturn.cs:206`）で落ちた**：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。同じ流し |
| V-K3 | `AssertKeptAfter` の `CountOrdersOfCustomer` の期待を 24 → 25 | KP-1〜KP-4（8 ケース）が `Expected: 25／But was: 24`（`afterDisplay`。表示の確かめを通ってから）。同じ流し（計画は件数だけを変える組み立て。**共通の private なので 8 ケースで落ちた**） |
| V-K4 | 一時のテスト：対象を消してから `OpenRowDialogAsync(target)`（表示の `ERR-NOTFOUND` の道へ） | **落ちた**：`OpenByAsync` の `#shipOrderId` が見えるまで（`OrdTfShipScreenTests.cs:214`）：`Locator expected to be visible／unexpected value "hidden"`（子画面は開いてすぐ閉じ、**約 4 秒で落ちた**。計画の時間切れ〔約 65 秒〕の形ではなかった）。11:19:15〜11:19:39（所要 4 s） |
| V-K5 | `AssertKeptAfter` の在庫の期待を 10 → 9（件数は 24 に戻した別の組み立て） | KP-1〜KP-4（8 ケース）が `Expected: 9／But was: 10`（`afterDisplay`。`OrdTfShipScreenTests.cs:2399`）。**`GetUnitsInStock(p)` がテストの作った商品 P の在庫を読んでいる**。11:21:27〜11:22:23（所要 37 s） |
| V-K6 | 一時のテスト：KP-1 の準備のまま、子画面が開いて消した後、**補助に `dlg`（子画面）を渡す**（`ExpectKeptPageReturnAsync(dlg, …)`）。**1 ケース** | **落ちた**：H-2 `#orderList` が見える（`ListPageReturn.cs:203`）：`Locator expected to be visible`（子画面に `#orderList` は無い。1 m 4 s）。補助が渡された窓だけを読み、親と子の取り違えを許さない。11:19:48〜11:21:11 |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（12.2 の対応のとおり）。**落とせなかったもの**：(1) **W-17（同文の重複）**：画面の `AddMessage` が同じ文言を 1 行にまとめる（作りの決まり。`OrdTf.aspx.cs:505`）ので、「同じ文言が 2 行出る」形は作りの上で起こらない。H-4 の「1 行だけ」は、**別の文言の行・種類の違う行**（W-15・W-17′）で落ちることを示した（対応表の H-4 の根拠は W-14・W-15・W-16・W-17′・W-19）。(2) **H-19（在庫 = 10）は受動の期待**（アプリを壊して落とす方法が無い。司令役の取り決め）。読む先は V-K5 で示した。
- 計画との違い（14.5 に再掲）：W-2 と W-3 を 1 行の変更にまとめた。W-17 を W-17′（別の文言）に直した。W-25 は取消 4 ケースだけを流した。V-K3・V-K5 は 4 ケースでなく 8 ケースで落ちた。V-K4 は約 4 秒で落ちた。

### 14.4 戻した後

- 壊した 3 ファイルの `md5` が壊す前と一致（`b663515e98055565221b46f74c04f6ba`〔L〕・`d36af2639c3c1569b3a38ef4a433e356`〔C〕・`485621eb633b0eca161c1214e6d2d290`〔D〕）。更新時刻を今にして Web を MSBuild で組み直した（`BUILD_EXIT=0`）。テストのファイルは、V-K の一時の変更の前の版（`md5` `21baa395699af8d441b410f0922c7e4f`）に戻し、`VKtmp`・`TEMP-VK` が 0 件であることを確かめて組み直した（終了コード 0・エラー 0）。`git status` の変更は `ListPageReturn.cs`・`OrdTfShipScreenTests.cs` だけ（P層は無変更）。
- `OrdTfShipScreenTests` を 6 回に分けて流した（`--list-tests --filter` で数えて 16＋19＋22＋20＋23＋8＝108＝クラスの全体。名前の和集合も 108 で、漏れ・重なり無し）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。所要） |
| --- | --- | --- | --- | --- |
| A | `確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含む（足した 8 を除く） | 16 | 合格 16 | 11:22:41〜11:24:16（1 m 8 s） |
| B | `確定_` の残り（足した 8 を除く） | 19 | 合格 19 | 11:24:24〜11:26:05（1 m 21 s） |
| C | `取消_`・`子画面_`・`出荷_`（`確定_` と足した 8 を除く） | 22 | 合格 22 | 11:26:13〜11:28:19（1 m 46 s。壁は 2 分 6 秒） |
| D | `閉じる_`（`確定_` を除く） | 20 | 合格 20 | 11:28:27〜11:30:12（1 m 26 s） |
| E | `一覧_`・`詳細_`・`表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 23 | 合格 23 | 11:30:20〜11:31:50（1 m 11 s） |
| F | 足した 8（`Name~保持したページが残っていたら`） | 8 | 合格 8 | 11:32:01〜11:33:02（42 s） |

- 起動の前の確かめ（各回の前後。別のコマンド。テストのプロセス〔iisexpress・testhost・vstest〕0・外の E2E 0・物理メモリの空き 約 7.8〜8.3 GB・`aspnet_state` Running）で、途中に始まった外のプロセスは無かった（残っていたのは、組み立てで使った自分の `MSBuild.exe` の待機のプロセスだけ。報告の前に止めた）。揺れ：0。2 分を超えたのは、壁が 2 分 6 秒の回 C と、最初の流し（冷えた起動）だけ。
- 件数（`scripts/db-counts.ps1`）：始め（10:28）・終わり（11:33）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### 14.5 逸脱・気付き

1. **W-2 と W-3 を 1 行の変更にまとめた**（14.3）。落ちた行（217／231）が「前へ」「復帰」で別なので attribution は変わらない。
2. **W-17（同文の重複）は落とせなかった**（`AddMessage` が同文を 1 行にする）。**W-17′（別の文言）に直して落とした**。対応表の H-4 に W-17′ を足す形で解釈（テスト仕様の 12.2 の W-17 の行は、実測で直さず、この記録で補う）。
3. **W-25 は取消 4 ケースだけを流した**（確定は確認を出さないので影響を受けない）。
4. **V-K4 は約 4 秒で落ちた**（計画は時間切れの形。子画面が開いてすぐ閉じ、`#shipOrderId` が `hidden` と分かった）。V-K3・V-K5 は共通の private なので 8 ケースで落ちた。
5. **最初の流しの壁が 4 分 10 秒だった**のは、Web を組み直した直後の冷えた起動（`.aspx` の動的コンパイル）。テストの所要は 42 秒。
6. 作業用のスクリプトの不具合で、起動の前の確かめの正規表現が壊れていたのを、最初の確かめで気付いて直してから流した（確かめの結果を読んでから起動した）。
