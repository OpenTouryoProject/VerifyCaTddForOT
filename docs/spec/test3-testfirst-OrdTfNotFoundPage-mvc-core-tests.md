# テスト仕様：出荷ダイアログの ERR-NOTFOUND の戻りで、保持したページが無くなっている道（DEC-ORD-51・52・91・111）と、詳細の「編集」の ERR-NOTFOUND でページが残る形（EV-ORD-202）・ケース 2 OrdTfNotFoundPage（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@ea5860d（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`201`・`202`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-04`・`06`・`19`・`23`・`28`・`51`・`52`・`91`・`96`・`104`・`106`・`111`・`112`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」（ASP.NET MVC と ASP.NET Core MVC の共通の節）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfNotFoundPage.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は「ケース 1 との違い」の列で、このケースの画面の作り・テストのクラスに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)（NP-1〜NP-9・壊す確かめの型）・ケース 3 の [テスト仕様](./test3-testfirst-OrdTfNotFoundPage-webforms-tests.md)（待ち方・時間切れで落ちる壊し方の扱い）と、39 回目のケース 2 の [OrdTfEditCatchup](./test3-testfirst-OrdTfEditCatchup-mvc-core-tests.md)（ページが無くなる道・「前へ」と「復帰」の分け方・Core の作りの違い）。ケース 1・3 の実装は期待の根拠にしていない。決定のレポート：[test3-testfirst-OrdTfNotFoundPage-decisions.md](./test3-testfirst-OrdTfNotFoundPage-decisions.md)（司令役が書く）。

対象：
- **(a)** 出荷ダイアログの `ERR-NOTFOUND`（`DEC-ORD-52`）で一覧へ戻るとき、**保持したページが無くなっていたら最終ページの一覧へ戻り、エラーを出す**（一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`。表示するページは一覧の起点で `DEC-ORD-51`）。ケース 2 の `OrdTfShipScreenTests` に足す（NP-1〜NP-9）。
- **(b)** 詳細の「編集」（`EV-ORD-202`）の `ERR-NOTFOUND` で、**ページが残る**形（保持したページが、受注が消えた後も残るとき）。ケース 2 の `OrdTfEditScreenTests` に足す（NP-10）。ケース 1・3 の `詳細の編集_消された受注は一覧へ` に当たるもの。

範囲外は対象の仕様のとおり（ケース 5、新しい画面、`_Layout.cshtml`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-102`（手順 5）・`202`・`205`（手順 2）・`201`・`401`（手順 1）・`402`（手順 3・8・9）・`403`（手順 3・8・9）・`404`（手順 2）、`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4・F-5、決定記録（`DEC-ORD-04`・`06`・`19`・`28`・`51`・`52`・`91`・`104`・`111`・`112`、`DEC-CMN-08`・`17`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-111`（出荷ダイアログの戻りのページ）・`DEC-ORD-112`（検証の違反と消えた受注の先後は定めない）は、ケース 1 の段 1 で決まった（決めた者：代行。決定記録の「出どころ」のとおり）。ケース 1 の決定 3（依頼 111）：`DEC-ORD-112` は画面の先後だけで、B層の確定が検証の違反を先に返すことは含まない（B層のテスト `OrdTfShipSave_検証が先` の `deleted` は残す）。この文書で人に上げる仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` に 9 メソッド、`OrdTfEditScreenTests.cs` に 1 メソッド）。**テストの補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` など）は変えない**。足すのはテストのクラスの中の private なメソッドだけ（4.1）。新しいクラスは作らない。
- **P層・B層・SQL・`Shared\` は変えない**（対象の仕様のとおり。代行役が作りは合っている見込みと読んだ）。段 1 で `MVC_Sample\Controllers\OrdTfController.cs`・`wwwroot\js\app\ordtf-ship.js`・`Views\OrdTf\Index.cshtml` を読み、4.2 の表のとおり、出荷の `ERR-NOTFOUND` が `Back`（一覧の復元）を通ることと、詳細の「編集」の `ERR-NOTFOUND` が同じ `Back` を通ることを確かめた（**読んだだけで、流していない**）。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。最初から通ったケースは、**壊す確かめ**（`TESTING.md` 4）で、意図した行で落ちることを示す（8 章に「期待 → それを落とす壊し方」の対応を書いた）。
- 作りが合っていなかった（足したテストが落ちた）ときは、段 3・4 で直す。直す見込みの場所は `Controllers\OrdTfController.cs`（`Ship`・`ShipSave`・`ShipCancel`・`ShipNotFound`・`Detail`・`EditStart`・`Back`）。
- **ケース 2 の作り（ケース 1 との違い）**：(a) 非同期（`DoBusinessLogicAsync`）。(b) **TempData は Core の既定（Cookie）で、メッセージの行を JSON の一覧で持つ**（`PushMessage`・`PopMessages`。`TempMessage`＝一覧へ戻ったときの行・`TempDetailMessage`＝詳細の行）。**`ShipNotFound` は、エラーの行を `TempMessage` に積んでから、JSON の `redirect`（`Back`）を返す**（`OrdTfController.cs:1078-1082`。ケース 1 は `TempData[TempError]` に文字列）。`Detail` の `ERR-NOTFOUND`（`:417-434`）は、運ばれた完了の情報（`:429`）を `TempMessage` に移してから `BackWithMessage` でエラーを積む。(c) **`.cshtml` はビルドで組まれる**（ビューを壊したら `dotnet build` を通して `BUILD OK` を確かめる）。(d) 出荷ダイアログの JS は `wwwroot\js\app\ordtf-ship.js`（ケース 1 の `ordtf-ship.js` と中身は同じ。JSON の `redirect` で `window.location.href` を替える）。(e) アプリは `dotnet run` の子（Kestrel）で起動する（`AppHost.cs`）。(f) 一覧の「前へ」は `Move`（`:149-175`）。
- テストのプロジェクト・アプリの起動・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。ダイアログは元画面の上に重なる要素（`#shipDialog`）で、別のウィンドウではない（ケース 3 と違い、`page` だけを使う）。
- 表示のメッセージ・文言は、既存の定数を使う（`MsgNotFound`「対象のデータは存在しません。」）。出荷の完了の知らせは「受注 ID nnn の出荷情報を更新しました。」・取消は「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。`DEC-ORD-91`）。
- **データを書き換えるテスト**（受注の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品・配送業者だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道（NP-1〜NP-9）は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件を消す）。ページが残る道（NP-10）は、K の受注 45 件の 2 ページ目の 1 件を消す。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（NP-8・NP-9 の P）で行う。後片付けは落ちても行う（`TearDown` の `CleanUp`）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけで、既存のケースの `Expect`・`Assert` は 1 行も変えず消さない。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

### 1.1 画面の id・class（新しいものは足さない）

一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（検索）・`#messageArea`、一覧の行の受注 ID の `<a>`・行の `button.btn-ship`。詳細：`#orderId`・`#btnEdit`・`#btnShip`・`#btnBack`・`#messageArea`。出荷ダイアログ：`#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipFreight`・`#shipMain1`（確定）・`#shipMain2`（取消）・`#btnShipClose`。**新しい id・class・URL は足さない**。ダイアログの要素の id はすべて `ship` で始まり、一覧・詳細の `#orderId`・`#messageArea` と重ならない。

### 1.2 「ページが無くなる」の作り方（NP-1〜NP-9。ケース 1 の 1.2 と同じ。補助のファイルは足さない）

- K（テストが作った顧客）の受注 41 件（`NewOrdersSequence(k, 41, Start2198)`。i = 1〜41、受注日 = `2198/01/01` + i 日）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**。
- 「最後のページへ」（`#btnPageLast`）で「3 / 3 ページ」・「全 41 件」・1 行 = i = 1 にした後（この時点で一覧状態〔Session〕のページと hidden の `PPageNo` は 3）、**テストが i = 1 の受注を `DeleteOrder` で消す**（総件数 40・2 ページ）。その後に各道（4 章）で一覧へ戻る。**保持しているページは 3、取り直した総ページ数は 2**。
- 戻った一覧の「最終ページ」の確かめ（共通。4.1 の `ExpectLastPageReturnAsync`）：ダイアログが閉じている・一覧が見える・`#orderId` が 0 件／`#messageArea`（道ごとに 4.3 の表）／`#CustomerID` = K／**`#pageInfo` =「2 / 2 ページ」**・`#totalCount` =「全 40 件」・一覧 20 行（i = 21 から i = 2）・**`#pageNo` = `2`**（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる。`DEC-CMN-08`：入力欄に今のページ番号を出す）。
- **保持するページ番号が 2 か所ある**（画面の hidden `PPageNo`＝「前へ」が使う／Session の一覧状態＝復帰が使う）。「最終ページ」＝保持しているページ番号も最終ページ（一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`）を両方で確かめるため、各道を **TestCase「前へ」・「復帰」**に分ける（ケース 1・3 と同じ）。
  - **「前へ」**：戻った一覧の確かめの後、`#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行（i = 41 から i = 22）・`#messageArea` が空（hidden が 3 のままだと「前へ」で 2 ページ目になる。`DEC-CMN-17`：知らせは次の操作で消える）。
  - **「復帰」（手順 R）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20〕。総件数 60・3 ページ）→ **一覧の先頭行の受注 ID を選ぶ**（画面は 2 ページ目のままで先頭行 = i = 21。リンクは GET で Session を書き換えない）→ `#orderId` = i = 21 の受注 ID → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 60 件」・一覧 20 行（i = 41 から i = 22）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが最終ページ〔2〕に直っていること。「3」のままは「3 / 3 ページ」になる）。

### 1.3 「ページが残る」の作り方（NP-10）

- K の受注 45 件（`NewOrdersSequence(c.K, 45, Start2198, employeeId: c.E)`。担当者を付ける〔詳細の「編集」を活性にするため。EC-5 と同じ作り〕）。一覧の並びは受注日の降順、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 45〜26、**2 ページ目 = i = 25〜6**、3 ページ目 = i = 5〜1。
- 「次へ」（`#btnPageNext`）で「2 / 3 ページ」・「全 45 件」・20 行（i = 25〜6）にした後（一覧状態のページは 2）、先頭行（i = 25）の詳細を開き、**テストが i = 25 の受注を `DeleteOrder` で消す**（総件数 44・3 ページ）。詳細の「編集」（`#btnEdit`）で `ERR-NOTFOUND` になり、一覧へ戻る。**保持しているページは 2、取り直した総ページ数は 3 で、保持したページは残る**（最終ページではない）。
- 戻った一覧の確かめ（4.1 の `ExpectKeptPageReturnAsync`）：`#orderList` が見える・`#orderId` が 0 件／`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ／`#CustomerID` = K／**`#pageInfo` =「2 / 3 ページ」**・`#totalCount` =「全 44 件」・一覧 20 行（i = 24〜5）・**`#pageNo` = `2`**。**根拠**：画面遷移 `F-2`・共通仕様 4 節「検索条件の保持」（一覧から詳細へ遷移し戻った際、直前の検索条件・ページ・並び順を復元する）と、`DEC-ORD-106`（`EV-ORD-202` の `ERR-NOTFOUND` は「保持された一覧状態で一覧へ戻る」対象。保持したページが無くなっていたときだけ最終ページ）。保持する一覧状態の中身は `EV-ORD-102` 手順 5・`DEC-ORD-04`・`19`（最後に実行した検索の条件・ページ・並べ替え）。保持したページが存在するので、そのページで戻る（最終ページに替えるのは、ページが無くなったとき〔`DEC-ORD-23`・`106`〕だけ）。
  - **「前へ」**：`#btnPagePrev` → `#pageInfo` =「1 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行（i = 45〜26）・`#messageArea` が空（hidden が 2 であること。3 や 1 のままなら、ここで値が違う）。
  - **「復帰」**：**受注は足さない**。戻った一覧の先頭行（i = 24）の受注 ID を選ぶ → `#orderId` = i = 24 の受注 ID → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・一覧 20 行（i = 24〜5）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが 2 のままであること。1 や 3 に直す実装は、ここで値が違う）。
- **NP-10 と EC-5（`詳細の編集_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`）の違い**：EC-5 は保持したページが**無くなる**（3 → 最終 2）。**「いつも最終ページへ戻す」実装は、EC-5 の最初の戻り（「前へ」）では期待どおり（最終ページ）なので通ってしまう**が、NP-10 では保持したページ（2）が最終ページ（3）と違うので落ちる（8 章 E-1。**段 2 の実測**：EC-5 の「復帰」は、受注を足した後の 2 回目の戻りも最終ページに寄せるので、E-1 でも落ちた。11 章）。逆に「いつも 1 ページ目に戻す」実装は、EC-5・NP-10 の両方が落ちる（S-1）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。**既存のケースの期待を弱める・外すものは無い**。既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`・`…_詳細から`・`確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND`・`確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない`（ページが残る形か 1 ページ）と、`詳細の編集_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（EC-5）は触らない。段 2（足した後）に、`OrdTfShipScreenTests`・`OrdTfEditScreenTests` の既存のケースがすべて通り続けることを、`--filter` で分けて流して確かめる（9 章）。**既存のケースの期待を弱める・外す変更が要ると思ったら、止まって理由を書く**。

## 3. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-52（出荷ダイアログの表示・確定・取消で `ERR-NOTFOUND` のとき、ダイアログを閉じ、保持された一覧状態の一覧へ戻りエラーを出す） | 当たる | NP-1〜NP-6 |
| DEC-ORD-51（保持された一覧状態で再検索する。ページが無くなっていれば最終ページ〔DEC-ORD-23〕） | 当たる | NP-1・NP-3・NP-5（一覧の起点。`EV-ORD-108` の再検索） |
| DEC-ORD-111（出荷ダイアログの `ERR-NOTFOUND` で一覧へ戻るとき、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ。一覧から・詳細から） | 当たる | NP-1〜NP-6 |
| DEC-ORD-104（詳細の読み込み・削除の `ERR-NOTFOUND` で一覧へ戻るとき、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ） | 当たる | NP-7〜NP-9（詳細の再読み込みの `ERR-NOTFOUND`） |
| DEC-ORD-91（確定・取消が成功した後、詳細の再読み込みで受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行） | 当たる | NP-8・NP-9 |
| EV-ORD-205 手順 2・EV-ORD-404 手順 2（閉じた後に呼び出し元〔詳細〕を再読み込みする） | 当たる | NP-7 |
| 画面遷移 F-2・共通仕様 4 節「検索条件の保持」（保持した条件・ページ・並び順を復元する）・DEC-ORD-106（EV-ORD-202 の ERR-NOTFOUND は保持された一覧状態で戻る。ページが無くなったときだけ最終ページ）・EV-ORD-102 手順 5・DEC-ORD-04・19（保持する一覧状態＝条件・ページ・並べ替え） | 当たる | NP-10（ページが残るので、保持したページのまま戻ることの根拠） |
| DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態で戻る。対象は `EV-ORD-201`・`203`。`DEC-ORD-52`・`106` が参照する） | 当たる（NP-1〜NP-9。NP-10 の根拠には挙げない：対象に `EV-ORD-202` が入っていない） | NP-1〜NP-9 |
| EV-ORD-202（詳細の「編集」。`PRE-EXIST` ＝ 受注が無ければ `ERR-NOTFOUND`。共通仕様 7 節） | 当たる | NP-10 |
| DEC-ORD-23・96・106（保持したページが無くなっていたら最終ページ。対象は `EV-ORD-203`・`206`・帳票・登録・編集の戻り） | 出荷ダイアログ・詳細の「編集」でページが残る道は対象に含まない（NP-1〜NP-9 は `DEC-ORD-111`・`104` が同じ決め） | — |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | NP-1〜NP-10（`#pageNo`） |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | NP-1〜NP-10（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-ORD-112（検証の違反と消えた受注が重なったときの先後は定めない。画面の先後だけで、B層の確定が検証の違反を先に返すことは含まない） | 当たる（期待にしない） | ケースを作らない（4.2 の 12） |
| DEC-CMN-20（詳細での次の操作の応答に、前の操作の完了の知らせを出さない） | 当たらない（この回は一覧への戻り） | 作成済み（`閉じる_詳細の完了の知らせは次の操作の後に残らない`） |

## 4. 画面の E2E（足す）

### 4.1 テストのクラスに足す private なメソッド（補助のファイルは変えない）

**共通にするか写すかの決め（実装の決定）**：ケース 1・3 と同じく、**各クラスの private なメソッドとして写す**。理由：共通のファイルに出すと、全クラスが使う補助（テストの基盤）を変えることになり、全クラスを流し直す必要が出る。写しは、39 回目に `OrdTfEditScreenTests` にある `OpenLastPageAsync`・`ExpectLastPageReturnAsync` と、ケース 1 の `OrdTfShipScreenTests` の同名の写しがある（ケース 2 の `OrdTfShipScreenTests` では 3 つ目）。共通にするかは、決定のレポートの「次の回へ引き継ぐこと」に書く。写しは、**このケースの表（4.3）と 1 件ずつ突き合わせて**書く。

**`OrdTfShipScreenTests`（NP-1〜NP-9）**

| 足すもの | 内容 |
| --- | --- |
| `Range(List<int> ids, int topI, int bottomI)` | i 番目（1 から）の受注 = `ids[i - 1]`。新しい順（i の降順）で topI から bottomI まで（`OrdTfEditScreenTests` の同名の写し） |
| `ExpectListAsync(IList<int> ids)` | 一覧の行の数 = ids の件数・各行の 1 列目 = 受注 ID（同上の写し） |
| `OpenLastPageAsync(string k, List<int> ids)` | 既存の `ListSearchAsync(k)` → `#btnPageLast` →「3 / 3 ページ」・「全 41 件」・1 行 = i = 1（`ExpectListAsync`）まで（`OrdTfEditScreenTests.OpenLastPageAsync` の写し）。**削除の前に、戻りの確かめと同じ要素を既存の画面で読むので、読む先の確かめを兼ねる**（8 章） |
| `OpenDetailFromLastPageAsync(List<int> ids)` | 最後のページの先頭行（i = 1）のリンクを押して詳細を開き、`#orderId` = i = 1 の受注 ID と `#btnShip` が活性になるまで待つ（NP-2・4・6・7・8・9 が使う） |
| `ExpectLastPageReturnAsync(string k, List<int> ids, string check, params MsgRow[] rows)` | 1.2 の共通の確かめ。先頭で `ExpectDialogClosedAsync()`（既存）・`#orderList` が見える・`#orderId` が 0 件。`#messageArea` は `rows` が無ければ空（`ExpectNoRowsAsync`）、あればその行（`ExpectRowsAsync`。`MsgNotFound` のエラー〔＋完了の情報〕）。`#CustomerID` = K・`#pageInfo`・`#totalCount`・`ExpectListAsync(Range(ids, 21, 2))`・`#pageNo` = `2`。「前へ」「復帰」は 1.2 のとおり |
| `RouteDeleteAfterFirstPostAsync(int orderId)` | NP-8・NP-9 の route の仕掛け：`page.RouteAsync("**/*", …)` で、確定・取消の POST の最初の 1 回だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す（既存の `確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない` と同じ仕掛け。`routed`・`hooked`・`hook` を使い、働いたことを `Assert.That(hooked, Is.EqualTo(1), …)` で確かめる。route の中の例外は `hook` に控える） |

**`OrdTfEditScreenTests`（NP-10）**

| 足すもの | 内容 |
| --- | --- |
| `OpenSecondPageAsync(string k, List<int> ids)` | 既存の `ListSearchAsync(k)` → `#btnPageNext` →「2 / 3 ページ」・「全 45 件」・20 行（i = 25〜6。`ExpectListAsync(Range(ids, 25, 6))`）まで。**削除の前に、戻りの確かめと同じ要素を既存の画面で読むので、読む先の確かめを兼ねる**（8 章） |
| `ExpectKeptPageReturnAsync(string k, List<int> ids, string check)` | 1.3 の共通の確かめ（`#orderList` が見える・`#orderId` が 0 件・`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K・`#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 44 件」・`ExpectListAsync(Range(ids, 24, 5))`・`#pageNo` = `2`）。「前へ」「復帰」は 1.3 のとおり（「復帰」は受注を足さず、先頭行〔i = 24〕のリンク → `#orderId` → `#btnBack`）。既存の `ExpectLastPageReturnAsync`（ページが無くなる形）の写しではなく、**別のメソッド**にする（期待の値が違う） |

`NewEs`・`NewCtx`・`OpenDetailAsync`・`FillShipAsync`・`OpenRowDialogAsync`・`ExpectDialogClosedAsync` などの既存の private は変えず、そのまま使う。

### 4.2 出荷ダイアログに関わる `ERR-NOTFOUND` の戻りの洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：ケース 1・3 と同じ `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。`Controllers\OrdTfController.cs` を読んで、出荷ダイアログに関わる `ERR-NOTFOUND` が一覧へ戻る場所を洗い出した。**ケース 2 の作りはケース 1 と同じ形**（出荷の `ERR-NOTFOUND` は JSON の `redirect` で `Back` へ戻る）で、違いは非同期・TempData が JSON の行・`ShipNotFound` がエラーの行を積む点だけ。

| # | 道 | 入口（作りのファイル:行） | 戻りの処理 | 判断 |
| --- | --- | --- | --- | --- |
| 1 | 表示（`EV-ORD-401`）・**一覧から**（`from=list`） | `Ship`（`OrdTfController.cs:925-934`。`:930` が `ShipNotFound`） | `ShipNotFound`（`:1078-1082`。エラーの行を `TempMessage` に積み、JSON の `redirect` が `Back`）→ `Back`（`:480-510`） | **確かめる（NP-1）** |
| 2 | 表示・**詳細から**（`from=detail`） | 同じ `Ship`（`:930`）。`from` は成功のときだけ使う（`:932`）。画面の起点が詳細 | 同上 | **確かめる（NP-2）**。入口のアクションは 1 と同じだが、`DEC-ORD-52` が「元画面が一覧なら再読み込み、詳細なら遷移」と起点で書き分け、既存のページが残るケースも一覧・詳細で別。起点が別なので代表にしない |
| 3 | 確定（`EV-ORD-402` 手順 3）・一覧から | `ShipSave`（`:944-963`。`:961` が `ShipNotFound`） | 同上 | **確かめる（NP-3）** |
| 4 | 確定・詳細から | 同じ `ShipSave`（`:961`）。`from` は `ShipNotFound` に渡らない | 同上 | **確かめる（NP-4）**。2 と同じ理由 |
| 5 | 取消（`EV-ORD-403` 手順 3）・一覧から | `ShipCancel`（`:1004-1023`。`:1022` が `ShipNotFound`） | 同上 | **確かめる（NP-5）** |
| 6 | 取消・詳細から | 同じ `ShipCancel`（`:1022`） | 同上 | **確かめる（NP-6）** |
| 7 | 閉じた後の詳細の再読み込み（`EV-ORD-205` 手順 2・`404` 手順 2。`from=detail`）で受注が消えていた | 画面の script（`ordtf-ship.js`：閉じるが `data-detail-url`＝`Detail` へ移す）→ `Detail`（`OrdTfController.cs:417-434`。`:433` が `BackWithMessage`） | `BackWithMessage`（`:1095-1099`。エラーを積み、`RedirectToAction("Back")`）→ `Back` | **確かめる（NP-7）**。入口が `Detail` の読み込みで、1〜6 の `ShipNotFound` と別の場所 |
| 8 | 確定が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | `ShipSave` の成功（`:957`）→ `ShipDone`（`:1066-1075`。詳細なら `TempDetailMessage` に完了を積み `Detail` へ）→ `Detail`（`:433`。積んだ完了を `TempMessage` に移す `:429`） | `BackWithMessage` → `Back`（エラー＋完了の 2 行） | **確かめる（NP-8）**。完了の情報を一覧へ運ぶ行（`:427-431`）が 7 にない |
| 9 | 取消が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | `ShipCancel` の成功（`:1018`）→ `ShipDone` → `Detail` | 同 8 | **確かめる（NP-9）**。8 と同じ形で、積む側（`ShipCancel`）が別 |
| 10 | 確定・取消が成功した後の**一覧**の再読み込みで、保持したページが無くなる（受注は `ERR-NOTFOUND` にならない。一覧が再検索するだけ） | `ShipDone`（`:1073-1074`）→ `Back` | `Back` | **作らない（範囲外。7 章 O-1）**。`ERR-NOTFOUND` の戻りでない。`DEC-ORD-51` の別の道 |
| 11 | 閉じた後の**一覧**の再読み込みでページが無くなる（`ERR-NOTFOUND` にならない） | `ordtf-ship.js` の閉じる（`data-back-url`＝`Back`） | `Back` | **作らない（範囲外。7 章 O-1）** |
| 12 | 確定・取消が `ERR-CONFLICT`・`ERR-BIZ`・検証違反でダイアログに留まる再表示（`CallShipInit`）で、受注が消えていた | `ShipSave`（`:966-969`）・`ShipCancel`（`:1027-1030`）の `latest.ErrorFlag` → `ShipNotFound` | `ShipNotFound`（1〜6 と同じ関数） | **作らない**。(i) `ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の 2 回の間に受注を消す必要があり、E2E から確定的に起こせない。(ii) 検証違反の後は、起こせるが先後は `DEC-ORD-112`（定めない）で期待にしない。7 章 O-2 |
| 13 | 配送管理の出荷追跡画面から開いたダイアログ（`EV-ORD-401` の 3 つ目の入口） | この画面（OrdTf）に無い | — | 範囲外（OrdTf の画面でない） |
| 14 | 詳細の「編集」（`EV-ORD-202`）の `ERR-NOTFOUND`（**出荷ダイアログではない。(b)**） | `EditStart`（`:693-706`。`:698` が `BackWithMessage`） | 同 7 | **確かめる（NP-10。ページが残る形）**。ページが無くなる形は作成済み（EC-5） |

**1〜9 の 9 つを 1 本ずつケースにし、どれも代表で済ませない**。`ShipNotFound`（1〜6）は共通の関数だが、**呼び出しの場所が別**（`:930`・`:961`・`:1022`）で、`Detail`（7〜9）の入口も別なので、1 か所だけ戻り先を変える変更（8 章 S-4〜S-8）に気付くには、場所ごとのケースが要る。**1 と 2、3 と 4、5 と 6 は、同じ場所を通るが起点（一覧・詳細）が別**で、`DEC-ORD-52` が起点で戻り方を書き分けているため、代表にしない。重くなる分（受注の作成 41〜61 件）は、受注の作成だけで DB の読み書きは軽いので、許す（ケース 1 と同じ重さ）。**「前へ」と「復帰」の分け方（hidden と Session の 2 か所）は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（9 メソッド × 2 = 18 ケース）。

### 4.3 ケース（足す）

共通の前提：`[SetUp]` でログイン（既存）、テストが作ったデータ（2198 年）を使う。K は `data.NewCustomer('K')`、`ids = data.NewOrdersSequence(k, 41, Start2198)`（`ids[0]` = i = 1）。確認ダイアログは `page.Dialog` で受けて承認する（既存。`acceptDialog = true`）。**消す受注は i = 1（最後のページのただ 1 件）**。ページが減るのは、受注を 1 件消したときだけ（既存の受注を消さない）。

| # | ケース（TestCase：前へ／復帰） | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| NP-1 | 表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → **i = 1 を `DeleteOrder`**（行はまだ画面に残る）→ i = 1 の行の `button.btn-ship` が活性なのを待って押す（`Ship` の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 戻った一覧：1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**。`#CustomerID` = K（保持された一覧状態で戻る）。ダイアログは出ない | ケース 1 の NP-1 と同じ操作・期待。**ケース 2 の作りは同じ形**（4.2）なので、写して 1 件ずつ突き合わせた。既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目が残る）の形で、違いは受注の数（41 件）と、消すのが最後のページの 1 件（ページが減る）であること |
| NP-2 | 表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync`（詳細。`#orderId` = i = 1・`#btnShip` が活性）→ **i = 1 を `DeleteOrder`** → `#btnShip`（`Ship` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K）。**詳細ではなく一覧が出る**（`#orderList` が見え `#orderId` が 0 件） | 既存の `表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から`（25 件）の形。NP-1 から写し、違いは起点が詳細であること（1 件ずつ突き合わせた） |
| NP-3 | 確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S（`data.NewShipper()`） | `OpenLastPageAsync` → `OpenRowDialogAsync(ids[0])`（`#shipDialog` が見える）→ `FillShipAsync("2198-05-01", S, null)`（出荷日は受注日 2198/01/02 以降。検証を通す）→ **i = 1 を `DeleteOrder`** → `#shipMain1`（`ShipSave` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**完了の情報は出ない**〔確定は成立していない〕）。ダイアログが閉じている | 既存の `確定_消されていたら一覧へERR_NOTFOUND`（`NewEs`・1 ページ）の形。違いは K の 41 件と最後のページの 1 件を消すこと |
| NP-4 | 確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `#btnShip`（`#shipDialog` が見える）→ `FillShipAsync("2198-05-01", S, null)` → **i = 1 を `DeleteOrder`** → `#shipMain1` → 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ。**詳細ではなく一覧が出る** | NP-3 から写した。違いは起点が詳細。1 件ずつ突き合わせた |
| NP-5 | 取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件。**i = 1 を出荷済にする**（`TestData.SetShippedDate(ids[0], Shipped0405)`。取消が活性になる） | `OpenLastPageAsync` → `OpenRowDialogAsync(ids[0])` → `#shipMain2` が活性なのを確かめる → **i = 1 を `DeleteOrder`** → `#shipMain2`（確認は承認。`ShipCancel` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**取消の完了の情報は出ない**） | 既存の `取消_消されていたら一覧へERR_NOTFOUND`（`NewEs`・出荷済・1 ページ）の形。違いは K の 41 件で最後のページの 1 件を消すこと |
| NP-6 | 取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | NP-5 と同じ（i = 1 が出荷済） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `#btnShip`（ダイアログが見える。`#shipMain2` が活性）→ **i = 1 を `DeleteOrder`** → `#shipMain2`（確認は承認）→ 戻った一覧で「前へ」／「復帰」 | NP-5 と同じ。**詳細ではなく一覧が出る** | NP-5 から写した。違いは起点が詳細。1 件ずつ突き合わせた |
| NP-7 | 閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-205, EV-ORD-404, EV-ORD-201, ERR-NOTFOUND, F-4, F-5, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `#btnShip`（ダイアログが見える）→ **i = 1 を `DeleteOrder`** → `#btnShipClose`（詳細の再読み込みが `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**閉じるは更新しないので、ほかの知らせは出ない**） | **ケース 2 には、閉じる後の詳細の再読み込みの `ERR-NOTFOUND`（ページが残る形）の既存のケースが無い**（ケース 1・3 の `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND` に当たるもの。7 章 O-6）。NP-7 はページが減る形でこの道を守る |
| NP-8 | 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-402, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | K の受注 41 件、配送業者 S、商品 P（`data.NewProduct(mark: 'A', unitsInStock: 10)`）。**i = 1 に明細 1 行**（`data.NewDetail(ids[0], P, 10.00m, 1, 0f)`。在庫の引落が通る） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `#btnShip`（ダイアログが見える）→ `FillShipAsync("2198-05-01", S, null)` → `RouteDeleteAfterFirstPostAsync(ids[0])`（確定の POST の 1 回目をコミットさせてから i = 1 を消し、成功の応答を返す）→ `#shipMain1`（確定は成功し、その後の詳細の再読み込みが `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (情報, 「受注 ID {ids[0]} の出荷情報を更新しました。」))` の 2 行**（エラーが先・完了が後。既存の `確定_取消_再読み込みの前に受注が消されても…` と同じ並び）。完了の情報が出ること自体が、確定がコミットされた前提の確かめ。`hooked` = 1（仕掛けが働いた） | 既存の `確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない`（`NewEs`・1 ページ・消した後に別の受注の詳細へ）の仕掛けを写した。違いは K の 41 件の最後のページの 1 件を消すこと・消した後は「前へ」「復帰」で見ること。在庫の Assert は足さない（完了の情報の行が前提を守る） |
| NP-9 | 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-403, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | NP-8 と同じ（商品 P・i = 1 の明細）。**i = 1 を出荷済にする**（`SetShippedDate`） | `OpenLastPageAsync` → `OpenDetailFromLastPageAsync` → `#btnShip` → `RouteDeleteAfterFirstPostAsync(ids[0])` → `#shipMain2`（確認は承認）→ 戻った一覧で「前へ」／「復帰」 | NP-8 と同じ（2 行）。完了の情報は「受注 ID {ids[0]} の出荷を取り消しました。」 | NP-8 から写した。違いは取消（`#shipMain2`・確認の承認・出荷済から始める・完了の文言）。1 件ずつ突き合わせた |
| NP-10 | 詳細の編集_ERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る（`OrdTfEditScreenTests`） | EV-ORD-202, ERR-NOTFOUND, 画面遷移 F-4, 画面遷移 F-2, 共通仕様 4 節（検索条件の保持）, DEC-ORD-106, DEC-ORD-19, DEC-ORD-04, EV-ORD-102, DEC-CMN-08, DEC-CMN-17 | `Ctx c = NewCtx()`、K（`c.K`）の受注 45 件（`employeeId: c.E`）。1.3 のとおり | `OpenSecondPageAsync`（「2 / 3 ページ」・「全 45 件」・i = 25〜6）→ 先頭行（i = 25）のリンクを押す（詳細。`#orderId` = i = 25・`#btnEdit` が活性）→ **i = 25 を `DeleteOrder`** → `#btnEdit`（`EditStart` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 1.3 の共通の確かめ：**`#pageInfo` =「2 / 3 ページ」**・「全 44 件」・20 行（i = 24〜5）・`#pageNo` = `2`・`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K。「前へ」＝「1 / 3 ページ」・20 行（i = 45〜26）。「復帰」＝「2 / 3 ページ」・20 行（i = 24〜5） | ケース 1・3 の `詳細の編集_消された受注は一覧へ`（25 件・2 ページ目で「2 / 2 ページ」＝**最終ページと保持したページが同じで、「いつも最終ページ」の実装を見分けられない**）と違い、**45 件・2 ページ目＝最終ページでない**ので、保持したページが残ることと「最終ページへ寄せない」ことを見分ける。EC-5（ページが減る形）とは、期待の値（2 / 3 ページ。EC-5 は 2 / 2 ページ）が違う。期待は仕様（`EV-ORD-202`・`ERR-NOTFOUND`・`DEC-ORD-28`）から起こした |

- **段 2 の `[Basis]`**：NP-10 の `[Basis]` は、根拠の列のとおり（`EV-ORD-202`・`ERR-NOTFOUND`・`画面遷移 F-4`・`画面遷移 F-2`・`共通仕様 4 節（検索条件の保持）`・`DEC-ORD-106`・`DEC-ORD-19`・`DEC-ORD-04`・`EV-ORD-102`・`DEC-CMN-08`・`DEC-CMN-17`）にする。`DEC-ORD-28` は付けない。`画面遷移 F-4`・`画面遷移 F-2` の書き方は、`OrdTfEditScreenTests` の既存のケース（`画面遷移 F-2`・`F-3`・`F-4`）に合わせた（Ship の 9 メソッドは、そのクラスの書き方の `F-4`）。
- **「前へ」「復帰」の確かめは、NP-1〜NP-9 は共通のメソッド 1 つ**（4.1）。NP-1〜NP-9 の期待の違いは、`#messageArea` の行（NP-1〜NP-7 は `MsgNotFound` の 1 行、NP-8・NP-9 は 2 行）だけ。
- NP-1〜NP-9 は、**戻る前の保持したページは 3**（`OpenLastPageAsync` の `#btnPageLast` が `Move` で hidden と Session に 3 を保持する）。NP-10 は 2。

### 4.4 数

- **追加：E2E 10 メソッド・20 テストケース**（NP-1〜NP-10 が各 2 ケース。`OrdTfShipScreenTests` に 18、`OrdTfEditScreenTests` に 2）。強める既存のメソッドは無い。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 根拠はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`・画面遷移 `F-*`・規約）。**仕様に無い期待は無い**。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 4.2 の 10・11（確定・取消・閉じるの**一覧**の再読み込みでページが無くなる道） | `ERR-NOTFOUND` の戻りでない（この回の範囲外）。7 章 O-1 に書いた |
| 4.2 の 12（再表示で受注が消えていた） | 確定的に起こせない／先後は `DEC-ORD-112`（定めない）。7 章 O-2 |
| 出荷ダイアログの `ERR-NOTFOUND` のうち、ページが残る形（一覧の起点の表示・確定・取消） | 作成済み（2 章の既存のケース）。詳細の起点の確定・取消・閉じるのページが残る形は、ケース 2 に無いが範囲外（7 章 O-6） |
| 配送管理の出荷追跡画面からの入口 | この画面（OrdTf）に無い（4.2 の 13） |
| 詳細の「編集」の `ERR-NOTFOUND` でページが減る形 | 作成済み（EC-5） |

## 6. 仕様の決定（人に上げる）

**0 件。** ケース 1 の段 1 で決まった `DEC-ORD-111`（出荷ダイアログの戻りのページ）・`DEC-ORD-112`（検証の違反と消えた受注の先後は定めない）が、ケース 2 にもそのまま当たる（決めた者：代行。決定記録の「出どころ」のとおり）。作るケースは、すべて根拠の ID（`EV-*`・`DEC-*`・規約）を付けられる。

**NP-10（ページが残る形）の期待で、仕様の決定が要るか確かめた**：保持したページが存在するとき、そのページで戻ること（2 / 3 ページ）は、画面遷移 `F-2`・共通仕様 4 節（保持したページを復元する）と、`DEC-ORD-106`（`EV-ORD-202` の `ERR-NOTFOUND` は保持された一覧状態で戻る。ページが無くなったときだけ最終ページ）で決まる。保持する一覧状態の中身は `EV-ORD-102` 手順 5・`DEC-ORD-04`・`19`。`DEC-ORD-28` は対象が `EV-ORD-201`・`203` で `EV-ORD-202` を含まないので、NP-10 の根拠にしない（`DEC-ORD-23`・`106` の最終ページは、ページが無くなったときだけ）。**ほかの決定は要らない**。

## 7. 申告（表に無い条件・期待・範囲外の気付き）

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **範囲外で見つけたこと（作らない。決定のレポートで司令役が判断する）**
  - **O-1（`DEC-ORD-51` の、出荷ダイアログの確定・取消・閉じるが成功したときの一覧の再検索で、保持したページが無くなる道）**：確定・取消の成功（元画面が一覧）と閉じる（元画面が一覧）は、保持された一覧状態で再検索し、**ページが無くなっていれば最終ページ**（`DEC-ORD-51`）。`OrdTfShipScreenTests` には、**ページが残る**形の `確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする`（25 件・2 ページ目のまま）はあるが、**ページが無くなる**形は、`3 / 3`・`btnPageLast` を探しても見つからない（`grep` で確かめた）。作りは `Back` を通る（`OrdTfController.cs:1073-1074`・`ordtf-ship.js` の閉じる）ので、NP-1・3・5 と同じ形で守られる見込みだが、E2E が無い。この回（`ERR-NOTFOUND` の戻り）の範囲外なので作らない。
  - **O-2（確定・取消のダイアログに留まる再表示で受注が消えていた道）**：`ERR-CONFLICT`・`ERR-BIZ`（取消の「出荷されていません」）・検証の違反の後の `CallShipInit` が `ERR-NOTFOUND` になると `ShipNotFound` へ行く（`OrdTfController.cs:966-969`・`1027-1030`）。`ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の間に受注を消す必要があり、E2E から確定的に起こせない（`DeleteRace` のような DB のロックの順番づけが要る）。検証の違反の後は起こせるが、`DEC-ORD-112`（定めない）で期待にしない。E2E では守られていない（既存にも無い）。
  - **O-3（`Detail` の `ERR-NOTFOUND` が運ぶ行）**：`Detail`（`:417-434`）は、積まれた情報（完了）と `ERR-CONFLICT` だけを一覧へ運び、出荷済のエラーなどは移さない（`DEC-ORD-94 (ii)`・`95`）。NP-8・NP-9 は完了の情報（`DEC-ORD-91`）だけを確かめる。ほかの運ぶ行は 39 回目以前のケースが守る。この回の不足ではない。
  - **O-4（`DEC-ORD-112`〔定めない〕と、既存のケースの確かめ）**：検証の違反の入力と消えた受注が重なる形を期待にしている既存のケースを探した。ケース 2 の E2E（`OrdTfShipScreenTests`）：`DeleteOrder` を使う 5 か所（`:490`・`:514`・`:779`・`:946`・`:1291`）は、どれも入力が有効（入力なし・出荷日 `2198-05-01`・既定の送料）で、検証の違反と重ならない。検証の違反の入力（`-1`・`abc`・空の出荷日）を使うケース（`:615`・`:636`・`:637`・`:678`）は、受注を消さない。**ケース 2 の E2E には無い**。B層のテスト `OrdTfShipSave_検証が先` の `deleted` は、ケース 1 の決定 3（依頼 111。代行）で残す（`DEC-ORD-112` の「定めない」は画面の先後だけ）。この回も B層を変えない。
  - **O-5（作りの違いの気付き。不足ではない）**：ケース 2 は、詳細から開いたダイアログの `ERR-NOTFOUND`（NP-2・4・6）が、ケース 3 と違い、詳細を通らず直接 `Back` へ戻る（ケース 1 と同じ。4.2）。したがって `ShipNotFound` の「エラーを積む」行は、一覧の起点・詳細の起点の両方の結果に現れ、8 章 S-4〜S-6 は両方の起点を落とす。
  - **O-6（ケース 2 の既存のケースの不足。範囲外）**：ケース 2 の `OrdTfShipScreenTests` には、ケース 1・3 の `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（ページが残る・1 ページ）に当たるものが見つからない（`grep` で `再読み込みで受注が消` を探した）。NP-7 はページが減る形でこの道を守る。ページが残る形を足すかは、この回の範囲外（司令役の判断）。
- **補助を写したことの影響**：`OrdTfShipScreenTests` に `Range`・`ExpectListAsync`・`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`・`RouteDeleteAfterFirstPostAsync` を、`OrdTfEditScreenTests` に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` を足す。同名の写しが `OrdTfEditScreenTests`（`OpenLastPageAsync`・`ExpectLastPageReturnAsync`・`Range`・`ExpectListAsync`）にある。共通にするかは次の回に引き継ぐ（4.1）。

## 8. 段 2 の確かめ方（予定）

- **最初から通る見込み**：NP-1〜NP-10 の 20 ケースの全部（`OrdTfController.cs` を読んで、4.2 の表のとおり、すべて `Back` を通ると確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らないものがあれば、作りの誤りとして段 3・4 で直す。通ったケースは、**壊す確かめで、意図した行で落ちることを示す**（`TESTING.md` 4。壊す箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の結果をこの文書の 11 章に書く。**壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方の値が意図した壊し方の値かを見る**）。
- **壊し方を組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりと、ケース 1・3 の学びを、ケース 2 の作りに合わせて使う：(1) **前提で先に落ちない**：一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenLastPageAsync`・`OpenSecondPageAsync` は `Move` を通り、`Back` を通らない）。(2) **「前へ」「復帰」の値は、その操作のときだけ壊す**：「前へ」は `Move` の `dir == "prev"` だけ、「復帰」は **2 回目の `Back` だけ**を、`PopMessages(TempMessage)` が空であることで見分ける（1 回目の戻りは、NP-1〜NP-10 のどれもエラーの行が入っている）。(3) **エラーだけを積まずに同じ戻り先へ移す**（`ShipNotFound` を、積まずに JSON の `redirect`〔`Back`〕だけにする。`RedirectToAction("Index")` にすると、`fetch` が移った先を追って一覧の HTML 全体を `#shipHost` に差し込み、`#orderList`・`#messageArea` が 2 つになって手前の確かめで先に落ちる）。(4) **戻った画面にだけ印を出して、要素の 0 件を落とす**（`Back` の画面に空の `<span id="orderId">`）。(5) **一覧の起点では「閉じた」「古い画面で通る」行が移動の前に通りうる**：ダイアログが閉じる・`#orderList` が見える・`#orderId` が 0 件は、移動の完了前の古い画面でも通りうる（NP-1・3・5）。**これらの行は詳細の起点でだけ移動の完了を確かめる**。一覧の起点で移動を待つのは、`#messageArea` の行（`Expect` が新しい画面を待つ）・`#pageInfo` などの、古い画面と値が違う行。(6) **時間切れで落ちる壊し方は避ける**：ケース 2 の待ちは既定の 5 秒で、値で落ちる壊し方（8.1）だけを使う（落ちる 1 ケースが約 8 秒）。(7) 壊したのに通ったら、まず壊し方が効いたか（`dotnet build` の `BUILD OK`・後の処理に上書きされていないか）を疑う。**`.cshtml` もビルドで組まれる**（`Index.cshtml` を壊したら `dotnet build` を通す）。

### 8.1 期待 → それを落とす壊し方

壊すのは `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）を 1 か所ずつ一時的に壊し、`dotnet build` を通して `BUILD OK`（終了コード 0・エラー 0）を読んでから流し、戻す（戻したファイルは更新時刻を今にして組み直す）。行番号は壊す前のもの。**範囲＝全：NP-1〜NP-9 の 18 ケース（8 件と 10 件に分けて流す）。代表：NP-1（表示_一覧から）と NP-8（確定_詳細の再読み込み）の「前へ」「復帰」の 4 ケース（`OrdTfShipScreenTests`）と、NP-10 の 2 ケース（`OrdTfEditScreenTests`）。その道だけ：壊した場所を通る道**。「代表」の壊し方（S-1〜S-3 以外の共通の `Back`・`Move`・`Index.cshtml` の壊し方）は、**クラスごとに別のコマンドで**流す（`OrdTfShipScreenTests` の代表 4 件と、`OrdTfEditScreenTests` の NP-10 の 2 件）。分け方（18 件が全部落ちる見込みの S-1・S-9 などは、8 件と 10 件）：

- 新 8（`Name~保持したページが無くなっていたら最終ページ`＆（`Name~表示_`・`Name~確定_一覧から`・`Name~確定_詳細からERR`））
- 新 10（同＆（`Name~取消_`・`Name~閉じる_`・`Name~確定_詳細の再読み込み`））

**足した期待のどれもが、いずれかの壊し方で落ちる**ように対応を書いた（下の対応表）。

| 壊す箇所 | 壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| S-1：`Back` の復元のページ（C:505） | `await this.ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo);` を `await this.ExecuteSearch(model, 1);` にする | NP-1〜NP-9 の 18 ケース全部と NP-10 の 2 ケース。戻った一覧の `#pageInfo`：`expected '2 / 2 ページ'（NP-10 は '2 / 3 ページ'）／But was: '1 / 2 ページ'（NP-10 は '1 / 3 ページ'）` |
| S-2：hidden の保持ページ（C:506 の次） | `this.SaveState(model);` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3） | NP-1〜NP-9 の「前へ」9 ケース。「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」9 は通る。**NP-10 は通る**（元のページ 2 は戻ったページと同じ。NP-10 は E-4 で見る） |
| S-3：Session の保持ページ（C:506） | `this.SaveState(model);` の前に `int keepP = model.PPageNo; model.PPageNo = st.PageNo;`、後に `model.PPageNo = keepP;`（Session にだけ元のページ 3） | NP-1〜NP-9 の「復帰」9 ケース。足した受注の後の復帰の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」9 は通る。**NP-10 は通る**（E-3 で見る） |
| S-4：`Ship` の入口（C:930） | `return this.ShipNotFound(rv.ErrorMessage);` を `return Json(new { redirect = Url.Action("Back") });`（`TempMessage` に積まず、同じ戻り先〔`Back`〕へ移す） | NP-1・NP-2 の 4 ケースが、戻った一覧の `#messageArea`（行の数が違う：期待 1／実際 0）。ダイアログが閉じる・一覧・`#orderId` の 0 件・最終ページの手前の確かめは通る。ほかの道は通る |
| S-5：`ShipSave` の入口（C:961） | 同じ行を同じ Json に | NP-3・NP-4 の 4 ケースが同じ形（`#messageArea` の行の数。期待 1／実際 0） |
| S-6：`ShipCancel` の入口（C:1022） | 同じ行を同じ Json に | NP-5・NP-6 の 4 ケースが同じ形 |
| S-7：`Detail` の戻り（C:433） | `return this.BackWithMessage(rv.ErrorMessage, true);` を `return this.RedirectToAction("Back");`（`ERR-NOTFOUND` の分岐だけ。エラーを積まない。`:429` が完了の情報を `TempMessage` に移すところは残る） | NP-7（2 ケース）が `#messageArea`（期待 1／実際 0）。NP-8・NP-9（4 ケース）が `#messageArea`（期待 2／実際 1〔完了の情報だけ〕）。戻った一覧・最終ページの手前の確かめは通る |
| S-8：`Detail` が運ぶ完了の情報（C:429） | `if (r.Css == OrdTfMessageRow.ClassInfo) PushMessage(TempMessage, r);` を外す（`else if` が残るよう `if (false) …`） | NP-8・NP-9（4 ケース）が `#messageArea`：`期待 2：Error:…, Info:…／実際 1：[(text-danger) 対象のデータは存在しません。]`。NP-7 は通る |
| S-9：戻りの script（J の `handle`） | `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }`（戻り先へ移らない） | NP-3〜NP-6・NP-8・NP-9（詳細の起点・一覧の起点の確定・取消）は、ダイアログが閉じない（`ExpectDialogClosedAsync`：`Locator expected to be hidden`）。NP-2 は `#orderList` が見えない（`ToBeVisibleAsync`）。NP-1 は `#messageArea` が空（行の数で落ちる）。NP-7（閉じるは `window.location.href` を直接使う）は通る。**ケース 1 の S-9 と同じ形を、段 2 で実測して確かめる** |
| S-10：`Back` の入力欄の復元（C:492） | `model.CustomerID = st.CustomerID;` を外す（`Retain` が検索条件を持つので、一覧の行は K のまま。入力欄だけ既定に戻る） | 代表の 4＋NP-10 の 2 ケースが `#CustomerID`：`expected value '<K>'／But was: ''` |
| S-11：戻った一覧の `#pageNo`（V:187。`Back` のときだけ） | `Back` で `ViewBag.StalePageNo = true;` とし、`Index.cshtml` の `value="@Model.PageNo"` を `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"` にする（`OpenLastPageAsync`・`OpenSecondPageAsync` は `Back` を通らないので前提で先に落ちない） | 代表の 4＋NP-10 の 2 ケースが `#pageNo`：`expected '2'／But was: '3'`（`#pageInfo`・`#totalCount`・行は通ってから） |
| S-12：`Back` の総件数（C:505 の次） | `await this.ExecuteSearch(...)` の後に `model.TotalCount += 1;`（`Back` だけ） | 代表の 4＋NP-10 の 2 ケースが `#totalCount`：`expected '全 40 件'（NP-10 は '全 44 件'）／But was: '全 41 件'（'全 45 件'）`（`#pageInfo` の行は通ってから） |
| S-13：`Back` の行（C:505 の次） | 同じ場所に `model.Rows.RemoveAt(0);` | 代表の 4＋NP-10 の 2 ケースが `ExpectListAsync`：`期待 20／実際 19`（`#pageInfo`・`#totalCount` は通ってから） |
| S-14：知らせが次の操作に残る（`Back`・`Move`） | `Back` で `PopMessages(TempMessage)` の結果を **Session の別のキー**（`OrdTfStale`）にも書き、`PopMessages` の結果が空のときはそのキーから補う。`Move`（C:171 の次）も、そのキーがあれば `model.Messages` に足す（キーは消さない）。TempData と Session の 2 重にはならない | NP-1〜NP-9 の「前へ」が最後の `#messageArea`（`Move` が出す）、「復帰」が最後の `#messageArea`（2 回目の `Back` が出す）：`期待 0／実際 1（NP-8・NP-9 は 2）`。NP-10 の「前へ」「復帰」も同じ。**戻った一覧の確かめ（1 回目）の `#messageArea` は通る** |
| S-15：「前へ」の総件数（C:171 の次。`Move` の `prev` だけ） | `this.RetainPage(model, rv);` の後に `if (dir == "prev") model.TotalCount += 1;`（`OpenLastPageAsync`・`OpenSecondPageAsync` は `last`・`next` しか使わない） | 代表の「前へ」2＋NP-10 の「前へ」が「前へ」の後の `#totalCount`：`expected '全 40 件'（NP-10 は '全 44 件'）／But was: '全 41 件'（'全 45 件'）`。「復帰」は通る |
| S-16：「前へ」の行（同上） | `if (dir == "prev") model.Rows.RemoveAt(0);` | 同じケースが「前へ」の後の `ExpectListAsync`：`期待 20／実際 19`。「復帰」は通る |
| S-17：「復帰」の総件数（`Back`。2 回目だけ） | `Back` の `await this.ExecuteSearch(...)` の後に、`PopMessages(TempMessage)` の結果が空のときだけ `model.TotalCount += 1;`（1 回目の戻りは NP-1〜NP-10 のどれもエラーの行が入っているので、2 回目だけに効く） | 代表の「復帰」2＋NP-10 の「復帰」が復帰の後の `#totalCount`：`expected '全 60 件'（NP-10 は '全 44 件'）／But was: '全 61 件'（'全 45 件'）`。「前へ」・1 回目の戻りは通る |
| S-18：「復帰」の行（同上） | 同じ条件で `model.Rows.RemoveAt(0);` | 同じケースが復帰の後の `ExpectListAsync`：`期待 20／実際 19` |
| S-19：「復帰」の `#pageNo`（同上） | 同じ条件で `ViewBag.StalePageNo = true;`（V の value は S-11 と同じ形） | 同じケースが復帰の後の `#pageNo`：`expected '2'／But was: '3'`（1 回目の戻りは通る） |
| S-20：戻った一覧に `#orderId`（`Back` の画面だけ） | `Back` で `ViewBag.StaleOrderId = true;` とし、`Index.cshtml` の `<input … id="pageNo"` の前に `@if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }` を出す（`OpenLastPageAsync` は `Back` を通らない） | **詳細の起点（NP-2・4・6・7・8・9・10）**が 1.2 の先頭の `#orderId` の 0 件：`Locator expected to have count '0'／But was: '1'`。一覧の起点（NP-1・3・5）は、移動の前の古い画面に `#orderId` が無いので通ることがある（上の (5)。後ろの行が新しい画面を待つ） |
| E-1：「いつも最終ページ」（C:505。**NP-10 の主な壊し方**） | `await this.ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo);` を `await this.ExecuteSearch(model, 9999);`（B層が最終ページに寄せる） | **NP-10 の 2 ケースが `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`**。**EC-5 の「前へ」と NP-1〜NP-9 の最初の戻りは通る**（期待が最終ページ。**実測**：「復帰」は足した受注の後の 2 回目の戻りも最終ページに寄せるので、EC-5 の「復帰」は落ちる。11 章）。EC-5 との違いを、最初の戻りで見分ける壊し方 |
| E-2：詳細の「編集」の入口（C:698） | `return this.BackWithMessage(rv.ErrorMessage, true);` を `return this.RedirectToAction("Index");`（エラーを積まず、保持した一覧状態の復元を通らない） | NP-10 の 2 ケースと EC-5 の 2 ケースが `#messageArea`（行の数。期待 1／実際 0） |
| E-3：NP-10 の Session の保持ページ（C:506） | `this.SaveState(model);` の前に `int keepP = model.PPageNo; model.PPageNo = 1;`、後に `model.PPageNo = keepP;`（Session にだけ 1 ページ目） | NP-10 の「復帰」が復帰の後の `#pageInfo`：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'`。「前へ」は通る |
| E-4：NP-10 の hidden の保持ページ（C:506 の次） | `this.SaveState(model);` の後に `model.PPageNo = model.PTotalPages;`（hidden だけ最終ページ 3） | NP-10 の「前へ」が「前へ」の後の `#pageInfo`：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。「復帰」は通る |

- **既存のケースへの影響**：壊す確かめのたびに、壊した箇所を通る既存のケースが落ちるのは当然（`Back` を壊せば、既存の `Back` を通るケースも落ちる）。見るのは、**足したケースが意図した行で落ちること**。S-10〜S-13・S-15〜S-20 を代表で流すのは、期待の行が共通のメソッド 1 つ（4.1）で、`Back` の表示は NP-1〜NP-9 とも同じ処理だから（S-1〜S-9・S-14 は 18 ケース全部）。

- **期待 → 壊し方の対応（足した期待のどれもが落ちる）**

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| ダイアログが閉じている（NP-3〜NP-9） | S-9 |
| `#orderList` が見える（詳細の起点の戻り） | S-9（NP-2） |
| `#orderId` が 0 件（詳細が残らない） | S-20（詳細の起点だけ。一覧の起点は古い画面で通りうる） |
| `#messageArea` が `MsgNotFound` の 1 行（NP-1〜NP-7・NP-10） | S-4・S-5・S-6・S-7・E-2 |
| `#messageArea` の 2 行目＝完了の情報（NP-8・NP-9） | S-8（運ぶ側の読み取り）・S-7 |
| `#CustomerID` = K | S-10 |
| `#pageInfo` =「2 / 2 ページ」（NP-1〜NP-9） | S-1 |
| `#pageInfo` =「2 / 3 ページ」（NP-10。EC-5 との違い） | S-1（1 ページ目）・**E-1（最終ページ）** |
| `#totalCount`・一覧 20 行・`#pageNo` | S-12・S-13・S-11 |
| 「前へ」：`#pageInfo` | S-2（NP-1〜NP-9）・E-4（NP-10） |
| 「前へ」：総件数・一覧 20 行 | S-15・S-16 |
| 「前へ」：`#messageArea` が空 | S-14 |
| 「復帰」：`#pageInfo` | S-3（NP-1〜NP-9）・E-3（NP-10） |
| 「復帰」：総件数・一覧 20 行・`#pageNo` | S-17・S-18・S-19 |
| 「復帰」：`#messageArea` が空 | S-14 |
| NP-8・NP-9 の完了の情報の行（確定・取消が成功した前提） | S-8・S-7。**成功しなかった実装は、完了の情報が出ず、同じ行で落ちる** |
| NP-8・NP-9 の `hooked` = 1（仕掛けが働いた） | 壊し方の対象にしない（仕掛けの前提の確かめ。落ちるのは route が働かなかったときで、ケース 2 の既存のケースと同じ） |

- **補助を写したことの確かめ（「読む先が正しいこと」を Red の段で既存の画面を使って確かめる計画）**：補助のファイルは変えず、各クラスに足す private なメソッド（4.1）が読む要素は、次のとおり正しい先を読んでいることを、既存の画面で確かめる。
  - **削除の前**：`OpenLastPageAsync`（NP-1〜NP-9）・`OpenSecondPageAsync`（NP-10）が `#pageInfo`・`#totalCount`・一覧の行を、**既存の一覧**（K を検索して最後のページ／2 ページ目へ。ケース 2 の既存の画面そのもの）で、「3 / 3 ページ」・「全 41 件」・i = 1 の 1 行／「2 / 3 ページ」・「全 45 件」・i = 25〜6 の 20 行と読む。ここで読めない・値が違うなら、補助が読む先を取り違えている（Red の最初の確かめ）。
  - **戻った後**：`ExpectLastPageReturnAsync`・`ExpectKeptPageReturnAsync` が読む `#pageInfo`・`#totalCount`・`#pageNo`・`#CustomerID`・`#messageArea` は、**一覧のもの**であること。ダイアログの要素の id は `ship` で始まり（1.1）、一覧・詳細の同名の要素と重ならない。先に `#orderList` が見える・`#orderId` が 0 件を確かめる（詳細の画面の同名の要素と取り違えない）。S-10（`#CustomerID`）・S-11（`#pageNo`）・S-12（`#totalCount`）・S-13（行）・S-1（`#pageInfo`）・S-4〜S-8（`#messageArea`）が、それぞれの行**だけ**を落とす（手前の行は通る）ことで、読んでいる先が戻った一覧の要素だと示す。
  - **既存の補助の写し元との突き合わせ**：写し元（`OrdTfEditScreenTests` の `ExpectLastPageReturnAsync`）が `#messageArea` を「あり・なし」の 2 値にしていた部分は、引数の行（4.1）にした（NP-8・NP-9 の 2 行を持てる）。`ExpectKeptPageReturnAsync` は、期待の値（最終ページでなく保持したページ）が違うので、別のメソッドにした。ケース 2 の `OrdTfShipScreenTests` の既存の `ExpectListMessageAsync`（完了の情報 1 行だけ）とは別で、使わない。
- **探り（段 1 では流していない。画面を開いて振る舞いを見る確かめは、段 2 の最初に行う）**：(1) 出荷済の i = 1 で `#shipMain2` が活性なこと（NP-5・6・9）。(2) 確定の入力（出荷日 2198-05-01・配送業者 S・送料は受注の 0.00 のまま）で、受注が無ければ `ERR-NOTFOUND` になること（NP-3・NP-4）。(3) i = 1 に `ShipVia` が無くても、`#shipShipVia` に S を選べば確定が通ること（NP-8）。(4) K の i = 1 に明細を足しても、一覧の行（20 行・1 行）が変わらないこと。(5) 取消の route（NP-9）：Core の取消は確認が `window.confirm` で、POST は「はい」の 1 回だけ（`routed` を 1 番目の POST にする。既存の `確定_取消_再読み込みの前に…` と同じ）。(6) NP-10 で、i = 25 を消した後の一覧が 3 ページ・総件数 44・2 ページ目が i = 24〜5 であること（`NewOrdersSequence` の並び）。
- **既存のケース**：足した後に、`OrdTfShipScreenTests`・`OrdTfEditScreenTests` の既存のケースを（クラスごとに別のコマンドで・`--filter` で分けて）流して、1 件も落ちないことを確かめる（2 章）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`（NP-1〜NP-9 と 4.1 の private なメソッド 6 つ）・`OrdTfEditScreenTests.cs`（NP-10 と 4.1 の private なメソッド 2 つ）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` は変えない。

## 9. 流し方（段 2 の実装役）

- **全件の流しは、ケースの最後のレビュー役の 1 回だけ**（E2E の全クラスと、B層 net10.0 の `MVC_Sample_Core\MVC_Sample.Tests`）。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`・`OrdTfEditScreenTests`）だけ（Red の確かめ・壊す確かめ）。
- 全件の流しは 1 回だけ起動し、**起動の前に、同じテストのプロセス（`testhost`・`vstest`・`dotnet`〔`dotnet run` の子のアプリ〕）が残っていないことを確かめる**。このリポジトリの外の E2E（`MultiPurposeAuthSite`・`BrowserE2E`・`ASPNETWebService`・`vite`・`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）が動いていたら、**起動しないで返す**（司令役の再開の指示を待つ。自分で待って流し始めない）。物理メモリの空きも確かめ、2 GB を切っていたら起動せず、待って確かめ直す。
- **起動の前の確かめは、起動と別のコマンドで行い、結果を読んでから起動する**（確かめのスクリプトを流しのコマンドの前に付けない。`--filter` で分けた回ごとにも行う）。**スクリプト・ループ・`&&` などで複数の流しをつないで 1 つのコマンドにしない。1 回の起動で 1 組だけ流す**。バックグラウンドの長い待ちも使わない。
- 大きいクラスは、1 回 2 分ほどに `--filter` で分け、分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。`--filter` の `Name~` は部分一致なので、分けた回が重ならない書き方（`Name!~` で除くなど）にし、**各回の件数を `--list-tests --filter` で数えてから流す**。足した 18 ケース（`OrdTfShipScreenTests`）は、`Name~保持したページが無くなっていたら最終ページ` で全体を数え、新 8（`表示_`・`確定_一覧から`・`確定_詳細からERR`）と新 10（`取消_`・`閉じる_`・`確定_詳細の再読み込み`）に分ける（段 2 で名前を確かめて決める）。既存は、`.確定_`・`.取消_`＋`.一覧_`＋`.詳細_`＋`.出荷_`・`.閉じる_`＋`.表示_`・そのほか（`.子画面_` など）に分け、**新 18 を `Name!~保持したページが無くなっていたら` で除く**。`OrdTfEditScreenTests`（2825 行）は、39 回目の分け方（`.登録_`・`.顧客選択_`・`.送料_`・`.明細` など）と、足した NP-10（`Name~保持したページが残っていたら`）に分ける（段 2 で名前を確かめて決める）。
- **多くのケースが落ちる壊し方（S-1・S-9・S-14 の全 18 ケース）は、落ちる 1 ケースが約 8 秒かかるので、8 件と 10 件に分けて、1 回 2 分ほどに収める**。時間切れで落ちる壊し方は使わない（8.1 の (6)）。
- **一時の変更（壊す確かめなど）の後と、それを戻した後は、組み直してから流す**（`--no-build` で古い DLL を流さない）。壊し方の組み立てのコマンドの終了コードと `BUILD OK`／エラーの数を読んでから流す（組み立ての失敗に気付かず古い DLL を流すと、壊したのに通ったように見える）。戻したファイルは更新時刻を今にしてから組み直す。壊す前後で `md5` を取る。
- **各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べ、途中に始まったものがあれば、その回を無効として記録し、外の E2E の終わりを待って流し直す**（外の E2E で止まったときは返して待つ）。メモリ不足などで止められたら流し直さず、どこで止まったかと件数を返す（**残ったテストのデータは消さずに、その行を報告に書く**）。
- **テストのデータ**：始めと終わりに `powershell -NoProfile -File scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
- ほかの E2E（外のリポジトリを含む）と重ねて流さない。

## 10. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。
- **最初から通る見込み**の期待に、8.1 の「期待 → 壊し方」の対応を書いた。NP-10 は EC-5 との違いを E-1（いつも最終ページ）で見分ける。S-2・S-3 は NP-10 に効かないので、E-3・E-4 で見る。
- 壊し方の S-14（知らせが次の操作に残る）は、Core の `TempData`（Cookie）に積まない形で、Session の別のキーに置く仕掛けが要る（`Back`・`Move`）。組めなければ、「前へ」だけ（`Move` で固定の知らせを足す）と、「復帰」だけ（2 回目の `Back` で固定の知らせを足す）に分けて当てる（落ち方の値が意図した形かを見る）。
- 段 2 の実測で見込みと違ったところは、テスト仕様の 11 章に実測を書き、8.1 の表を直す。

## 11. 壊す確かめの結果（段 2。実装役。2026-12-19。仕様 NorthwindDbSampleSpec@ea5860d）

### 11.1 結論

- **足した 20 ケース（NP-1〜NP-10）は、最初から全部通った**（Red の落ちるテストは無い。作りは合っている。段 3・4 は無い）。最初の流し：`OrdTfShipScreenTests` の新 8 件（18:13:51〜18:15:06）・新 10 件（18:15:15〜18:16:23）、`OrdTfEditScreenTests` の NP-10 の 2 件（18:16:35〜18:17:04）。すべて合格。
- **8.1 の S-1〜S-20・E-1〜E-4 を 1 つずつ当て、足した期待のどれもが意図した行で落ちた**（起動の失敗・時間切れ・前提の行で先に落ちていない。時間切れで落ちる壊し方は使っていない）。実測が見込みと違ったのは E-1（EC-5 の「復帰」も落ちた）だけ。8.1 の E-1 の行と 1.3 の文を実測に直した。
- 戻した後：`OrdTfController.cs`・`Index.cshtml`・`ordtf-ship.js` の md5 が壊す前と同じ（`367fcc38c09d9bda95e576cb007303ce`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`）。`dotnet build` を組み直した（19:09:29。終了コード 0・`0 エラー`）。git status は `OrdTfShipScreenTests.cs`・`OrdTfEditScreenTests.cs` だけが変更。
- 行の対応：`OrdTfShipScreenTests.cs`（`ExpectLastPageReturnAsync` は 1525 行から）：1527 `ExpectDialogClosedAsync`（:220）／1528 `#orderList` が見える／1529 `#orderId` が 0 件／1531 `#messageArea` の行（`MessageRows.cs`）／1532 `#CustomerID`／1533 `#pageInfo`／1534 `#totalCount`／1535 一覧の行（`ExpectListAsync`:1495 の件数）／1536 `#pageNo`／「前へ」1541 `#pageInfo`・1542 総件数・1543 行・1544 `#messageArea` が空／「復帰」1555 `#pageInfo`・1556 総件数・1557 行・1558 `#pageNo`・1559 `#messageArea` が空。`OrdTfEditScreenTests.cs`（`ExpectKeptPageReturnAsync` は 2842 行から）：2845 `#orderId` が 0 件／2846 `#messageArea` の行／2847 `#CustomerID`／2848 `#pageInfo`／2849 `#totalCount`／2850 一覧の行（`ExpectListAsync`:162）／2851 `#pageNo`／「前へ」2856 `#pageInfo`・2857 総件数・2858 行・2859 `#messageArea` が空／「復帰」2868 `#pageInfo`・2869 総件数・2870 行・2871 `#pageNo`・2872 `#messageArea` が空。

### 11.2 壊す確かめの表

壊したのは `MVC_Sample_Core\MVC_Sample\` の `Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）。行番号は壊す前のもの。**範囲＝その道を含む群**（8 件か 10 件。全 18 が落ちる S-1・S-9・S-14 は 2 群とも）。**代表＝Ship の「表示_一覧から（NP-1）」と「確定_詳細の再読み込み（NP-8）」の「前へ」「復帰」4 件（`s`）と、Edit の NP-10 の 2 件（`e`）**（クラスごとに別のコマンド）。壊す・組み直す・流すは別のコマンドで、組み立ては終了コード 0 と `0 エラー` を読んでから流した。各回の前に、テストのプロセス・外の E2E が 0 件、メモリの空きが 7 GB 以上であることを、別のコマンドで確かめた。

| 壊し方 | 壊した箇所と壊し方 | 流した範囲と件数 | 落ちた行と期待 | 落ち方の例（実際の値） | 流した時刻 |
| --- | --- | --- | --- | --- | --- |
| S-1 | C:505 `await this.ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo);` を `ExecuteSearch(model, 1)` | Ship 新 8＋新 10（18 全部）・Edit NP-10。計 20 失敗 | Ship 18 ケース全部 1533 `#pageInfo` = 「2 / 2 ページ」。NP-10 の 2 ケース 2848 `#pageInfo` = 「2 / 3 ページ」 | Ship：`Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'`。NP-10：`'2 / 3 ページ'／But was: '1 / 3 ページ'` | 18:18:06〜18:19:35・18:19:53〜18:21:41・18:21:50〜18:22:27（組み立て 18:18:00） |
| S-2 | C:506 の `SaveState(model);` の後に `model.PPageNo = st.PageNo;` | Ship 18（8＋10）・Edit 2。9 失敗・11 合格 | 「前へ」9 ケースが 1541。「復帰」9 と NP-10 の 2 は合格（NP-10 は元のページ 2 が戻ったページと同じ。E-4 で見る） | `Locator expected to have text '1 / 2 ページ'／But was: '2 / 2 ページ'` | 18:22:44〜18:24:00・18:24:09〜18:25:39・18:25:47〜18:26:17（組み立て 18:22:36） |
| S-3 | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = st.PageNo;`、後に `model.PPageNo = keepP;` | Ship 18・Edit 2。9 失敗・11 合格 | 「復帰」9 ケースが 1555。「前へ」9 と NP-10 の 2 は合格（E-3 で見る） | `Locator expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'` | 18:26:32〜18:27:55・18:28:03〜18:29:35・18:29:44〜18:30:15（組み立て 18:26:25） |
| S-4 | C:930（`Ship`）の `return this.ShipNotFound(rv.ErrorMessage);` を `return Json(new { redirect = Url.Action("Back") });`（`TempMessage` に積まない） | 新 8（NP-1〜NP-4）。4 失敗・4 合格 | NP-1・NP-2 の 4 ケースが 1531 `#messageArea`。NP-3・NP-4 は合格 | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 18:30:29〜18:31:40（組み立て 18:30:22） |
| S-5 | C:961（`ShipSave`）の同じ行を同じ Json に | 新 8。4 失敗・4 合格 | NP-3・NP-4 の 4 ケースが 1531 | S-4 と同じ値 | 18:32:00〜18:33:10（組み立て 18:31:53） |
| S-6 | C:1022（`ShipCancel`）の同じ行を同じ Json に | 新 10。4 失敗・6 合格 | NP-5・NP-6 の 4 ケースが 1531 | S-4 と同じ値 | 18:33:25〜18:34:54（組み立て 18:33:18） |
| S-7 | C:433 `return this.BackWithMessage(rv.ErrorMessage, true);`（`Detail` の `ERR-NOTFOUND`）を `return this.RedirectToAction("Back");` | 新 10。6 失敗・4 合格 | NP-7 の 2 ケースが 1531（期待 1／実際 0）。NP-8・NP-9 の 4 ケースが 1531（期待 2／実際 1） | NP-7：`期待 1：Error:対象のデータは存在しません。／実際 0：[]`。NP-8：`期待 2：Error:…, Info:受注 ID <id> の出荷情報を更新しました。／実際 1：[(text-info) 受注 ID <id> の出荷情報を更新しました。]`（NP-9 は「の出荷を取り消しました。」） | 18:35:07〜18:36:41（組み立て 18:35:01） |
| S-8 | C:429 `if (r.Css == OrdTfMessageRow.ClassInfo) PushMessage(TempMessage, r);` を `if (false) …` | 新 10。4 失敗・6 合格 | NP-8・NP-9 の 4 ケースが 1531（期待 2／実際 1）。NP-7 は合格 | `期待 2：Error:…, Info:…／実際 1：[(text-danger) 対象のデータは存在しません。]` | 18:36:54〜18:38:16（組み立て 18:36:47） |
| S-9 | J の `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }` | 新 8＋新 10（18 全部）。16 失敗・2 合格 | NP-3〜NP-6・NP-8・NP-9 の 12 ケースが `ExpectDialogClosedAsync`:220。NP-2 の 2 ケースが 1528 `#orderList` が見える。NP-1 の 2 ケースが 1531（期待 1／実際 0）。NP-7 の 2 ケースは合格 | `ExpectDialogClosedAsync`：`Locator expected to be hidden`。1528：`Locator expected to be visible`。1531：`期待 1：Error:対象のデータは存在しません。／実際 0：[]` | 18:38:30〜18:40:02・18:40:10〜18:41:56（組み立て 18:38:23） |
| S-10 | C:492 `model.CustomerID = st.CustomerID;` を外す | 代表 Ship 4＋Edit 2。6 失敗 | Ship 4 が 1532 `#CustomerID`。NP-10 の 2 が 2847 | `Locator expected to have value '<K>'／But was: ''`（K は流すたびに変わる） | 18:42:11〜18:43:08・18:43:16〜18:43:55（組み立て 18:42:04） |
| S-11 | C:505 の次に `ViewBag.StalePageNo = true;`、V:187 の `value="@Model.PageNo"` を `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"` | 代表 Ship 4＋Edit 2。6 失敗 | Ship 4 が 1536 `#pageNo`。NP-10 の 2 が 2851 | `Locator expected to have value '2'／But was: '3'` | 18:44:07〜18:45:03・18:45:11〜18:45:51（組み立て 18:44:01） |
| S-12 | C:505 の次に `model.TotalCount += 1;` | 代表 Ship 4＋Edit 2。6 失敗 | Ship 4 が 1534 `#totalCount`。NP-10 の 2 が 2849 | Ship：`'全 40 件'／But was: '全 41 件'`。NP-10：`'全 44 件'／But was: '全 45 件'` | 18:46:06〜18:47:01・18:47:09〜18:47:47（組み立て 18:46:00） |
| S-13 | C:505 の次に `model.Rows.RemoveAt(0);` | 代表 Ship 4＋Edit 2。6 失敗 | Ship 4 が `ExpectListAsync`:1495。NP-10 の 2 が `ExpectListAsync`:162 | `Locator expected to have count '20'／But was: '19'` | 18:47:59〜18:48:54・18:49:02〜18:49:39（組み立て 18:47:53） |
| S-14 | C `Back`：`PopMessages` の結果を Session の別のキー（`OrdTfStale`）にも書き、空のときはそのキーから補う。`Move`（C:171 の次）も同じキーから足す | Ship 新 8＋新 10（18 全部）・Edit 2。20 失敗 | Ship の「前へ」9 が 1544、「復帰」9 が 1559。NP-10 の「前へ」が 2859、「復帰」が 2872。**戻った一覧の確かめ（1531・2846）は通った** | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。NP-8・NP-9：`期待 0／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID <id> の出荷情報を更新しました。]`（取消は「の出荷を取り消しました。」） | 18:49:52〜18:51:27・18:51:35〜18:53:40（**2 分 5 秒**）・18:53:48〜18:54:28（組み立て 18:49:45） |
| S-15 | C:171 の `RetainPage` の後に `if (dir == "prev") model.TotalCount += 1;` | 代表 Ship 4＋Edit 2。Ship 2 失敗・2 合格、Edit 1 失敗・1 合格 | 「前へ」が 1542（Ship）・2857（Edit）。「復帰」は合格 | Ship：`'全 40 件'／But was: '全 41 件'`。NP-10：`'全 44 件'／But was: '全 45 件'` | 18:54:40〜18:55:29・18:55:37〜18:56:12（組み立て 18:54:34） |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 代表 Ship 4＋Edit 2。「前へ」の各 1 件が失敗 | 「前へ」が `ExpectListAsync`:1495（Ship）・:162（Edit）。「復帰」は合格 | `Locator expected to have count '20'／But was: '19'` | 18:56:26〜18:57:19・18:57:28〜18:58:03（組み立て 18:56:19） |
| S-17 | C `Back`：`PopMessages` の結果が空のとき（2 回目の `Back`）だけ `model.TotalCount += 1;` | 代表 Ship 4＋Edit 2。「復帰」の各 1 件が失敗 | 「復帰」が 1556（Ship）・2869（Edit）。「前へ」・1 回目の戻りは合格 | Ship：`'全 60 件'／But was: '全 61 件'`。NP-10：`'全 44 件'／But was: '全 45 件'` | 18:58:16〜18:59:07・18:59:16〜18:59:53（組み立て 18:58:10） |
| S-18 | 同じ条件で `model.Rows.RemoveAt(0);` | 代表 Ship 4＋Edit 2。「復帰」の各 1 件が失敗 | 「復帰」が `ExpectListAsync`:1495・:162 | `Locator expected to have count '20'／But was: '19'` | 19:00:05〜19:00:54・19:01:02〜19:01:38（組み立て 18:59:59） |
| S-19 | 同じ条件で `ViewBag.StalePageNo = true;`（V の value は S-11 と同じ形） | 代表 Ship 4＋Edit 2。「復帰」の各 1 件が失敗 | 「復帰」が 1558（Ship）・2871（Edit） | `Locator expected to have value '2'／But was: '3'` | 19:01:50〜19:02:42・19:02:50〜19:03:24（組み立て 19:01:44） |
| S-20 | C:505 の次に `ViewBag.StaleOrderId = true;`、V の `<input … id="pageNo"` の前に `@if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }` | 代表 Ship 4＋Edit 2。Ship 2 失敗・2 合格、Edit 2 失敗 | 詳細の起点（NP-8 の 2 ケース、NP-10 の 2 ケース）が 1529・2845 `#orderId` が 0 件。**一覧の起点（NP-1）は合格** | `Locator expected to have count '0'／But was: '1'` | 19:03:37〜19:04:24・19:04:32〜19:05:09（組み立て 19:03:31） |
| E-1 | C:505 を `await this.ExecuteSearch(model, 9999);`（いつも最終ページ） | Edit の `詳細の編集_ERR_NOTFOUNDで保持したページが…`（NP-10 の 2＋EC-5 の 2）。3 失敗・1 合格 | **NP-10 の 2 ケースが 2848 `#pageInfo` = 「2 / 3 ページ」**。**EC-5 の「前へ」は合格**。EC-5 の「復帰」は `ExpectLastPageReturnAsync`:2674（足した受注の後の 2 回目の `Back` も最終ページに寄せるため） | NP-10：`'2 / 3 ページ'／But was: '3 / 3 ページ'`。EC-5 の「復帰」：`'2 / 3 ページ'／But was: '3 / 3 ページ'` | 19:05:24〜19:06:18（組み立て 19:05:17） |
| E-2 | C:698 `return this.BackWithMessage(rv.ErrorMessage, true);   // ERR-NOTFOUND（PRE-EXIST）` を `return this.RedirectToAction("Index");` | Edit（NP-10 の 2＋EC-5 の 2）。4 失敗 | NP-10 の 2 が 2846 `#messageArea`。EC-5 の 2 が 2648（`ExpectLastPageReturnAsync` の `#messageArea`） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 19:06:37〜19:07:38（組み立て 19:06:31） |
| E-3 | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = 1;`、後に `model.PPageNo = keepP;` | Edit 2。1 失敗・1 合格 | NP-10 の「復帰」が 2868 `#pageInfo`。「前へ」は合格 | `Locator expected to have text '2 / 3 ページ'／But was: '1 / 3 ページ'` | 19:07:54〜19:08:35（組み立て 19:07:48） |
| E-4 | C:506 の `SaveState` の後に `model.PPageNo = model.PTotalPages;` | Edit 2。1 失敗・1 合格 | NP-10 の「前へ」が 2856 `#pageInfo`。「復帰」は合格 | `Locator expected to have text '1 / 3 ページ'／But was: '2 / 3 ページ'` | 19:08:47〜19:09:23（組み立て 19:08:42） |

- **E-1 の実測（見込みと違った点）**：EC-5 の「前へ」は通った（期待が最終ページ）が、**EC-5 の「復帰」は、E-1 でも落ちた**。「復帰」は、受注を 20 件足した後の 2 回目の `Back` で、保持したページ 2（3 ページ中）に戻ることを期待しており、「いつも最終ページ」の実装は 3 ページ目に寄せるため。NP-10 は「前へ」「復帰」とも、最初の戻りで保持したページ 2 を見るので、E-1 を最初の戻りの `#pageInfo`（2848）で落とす。**EC-5 との違い（保持したページが残るか無くなるか）は、1 回目の戻りでは E-1 が NP-10 だけを落とす**ことで示された。
- **S-20 の一覧の起点（NP-1）が通った理由**：一覧の起点は、移動前の古い一覧に `#orderId` が無く `#orderList` も見えるので、1528・1529 は移動の完了前でも通りうる。移動の完了は、後ろの `#messageArea`・`#pageInfo` などが新しい画面を待って確かめる（S-1・S-4・S-10〜S-13・S-19 が落とした）。詳細の起点では 1529・2845 が移動の完了を確かめた。
- **期待 → 壊し方の対応（8.1）は、すべての足した期待がいずれかの壊し方で落ちた**。

### 11.3 戻した後の流し

壊した 3 ファイルを元に戻し（md5 一致）、`dotnet build` を組み直してから、足した・変えた 2 クラスを、1 回 2 分ほどに分けて流した（分けた回の件数の合計：`OrdTfShipScreenTests` 20 + 16 + 25 + 8 + 10 = 79、`OrdTfEditScreenTests` 32 + 29 + 27 + 27 = 115。どちらも `--list-tests` の全体と一致。各回の件数は `--list-tests --filter` で数えてから流した）。

| 回 | フィルター | 結果 | 時刻 |
| --- | --- | --- | --- |
| Ship 既存 1 | `.確定_`（`Name!~保持したページが無くなっていたら`） | 20 件中 20 合格 | 19:10:21〜19:11:34 |
| Ship 既存 2 | `.取消_`・`.一覧_`・`.詳細_`・`.出荷_`（同） | 16 件中 16 合格 | 19:11:42〜19:12:50 |
| Ship 既存 3 | `.閉じる_`・`.表示_`（同） | 25 件中 25 合格 | 19:12:59〜19:14:29 |
| Ship 新 1 | `Name~保持したページが無くなっていたら`＆（`表示_`・`確定_一覧から`・`確定_詳細からERR`） | 8 件中 8 合格 | 19:14:37〜19:15:32 |
| Ship 新 2 | 同＆（`取消_`・`閉じる_`・`確定_詳細の再読み込み`） | 10 件中 10 合格 | 19:15:40〜19:16:51 |
| Edit 1 | `.保存_` | 32 件中 32 合格 | 19:16:59〜19:19:16（**2 分 17 秒**） |
| Edit 2 | `.編集_`・`.登録_`・`.明細`・`.警告_` | 29 件中 29 合格 | 19:19:24〜19:20:52 |
| Edit 3 | `.キャンセル_`・`.送料_`・`.在庫超過_` | 27 件中 27 合格 | 19:21:00〜19:22:32 |
| Edit 4 | `.顧客選択_`・`.商品選択_`・`.詳細の編集_`（NP-10 と EC-5 を含む） | 27 件中 27 合格 | 19:22:41〜19:24:19 |

- 件数（`scripts/db-counts.ps1`）：段の始め（18:11）・壊す確かめの途中・戻した後（19:24）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（`MaxOrderID` は 11077 のまま）。残ったテストのデータなし。
- 各回の後の外の E2E の確認（`CreationDate`）：途中に始まったものは 0。メモリの空き 7.3〜7.9 GB。

### 11.4 流し方の逸脱

1. **回の長さ**：S-14 の 10 件の回（約 2 分 5 秒）と、戻した後の Edit 1（`.保存_` 32 件。約 2 分 17 秒）が、「1 回 2 分ほど」をわずかに超えた。ほかの回は 2 分以内。時間切れで落ちる壊し方は使っていない。
2. 起動の前の確かめは、毎回、起動と別のコマンドで行い、結果を読んでから起動した。並列の呼び出しはしていない。
