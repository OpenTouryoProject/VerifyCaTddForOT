# テスト仕様：出荷ダイアログからの戻りで、保持したページが無くなる道（DEC-ORD-51・52・91・104・111・113）・ケース 5 OrdTfShipPageCase5（WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。クローンで `git rev-parse --short HEAD`・`git branch --show-current` を確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`205`・`206`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-06`・`23`・`28`・`51`・`52`・`91`・`104`・`106`・`111`・`112`・`113`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ。食い違いは見つからなかった（`DEC-ORD-111` が `ERR-NOTFOUND` の戻り、`113` が成功・閉じるの後の一覧の再検索、`104` が詳細の再読み込みの `ERR-NOTFOUND`、`91` が成功の後の詳細の再読み込みの `ERR-NOTFOUND`〔エラーと完了の 2 行〕を決めている）。`LLD/ImplementationNotes` は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md`「画面共通」・「WindowsForms」、`docs/spec/cmn-testfirst.md`、対象の仕様 [test3-testfirst-OrdTfShipPageCase5.md](./test3-testfirst-OrdTfShipPageCase5.md)、スキル `opentouryo-test-e2e-desktop`（`references/dialogs-and-navigation.md`）と `opentouryo-test-e2e-web`（`references/break-checks.md`）。
形の参考（**期待は仕様と規約から起こした**。写した形は 5 章の「写し元との違い」の列で 1 件ずつ突き合わせた）：38 回目の [OrdTfShipCase5 のテスト仕様](./test3-testfirst-OrdTfShipCase5-winforms-tests.md)（SW17・18・33・44・50・54・55 の形と壊す確かめ）、40 回目の [OrdTfNotFoundPage（MVC）](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)（NP-1〜NP-9。ページが無くなる道の作り方・「前へ」と「復帰」の分け方）。ケース 1〜3 の実装は写していない。決定のレポート：[test3-testfirst-OrdTfShipPageCase5-decisions.md](./test3-testfirst-OrdTfShipPageCase5-decisions.md)（司令役が書く）。

対象：出荷ダイアログからの戻りで、**保持したページが無くなっていたら、最終ページを表示し、保持しているページ番号も最終ページにする**（`DEC-ORD-111`〔`ERR-NOTFOUND` の道。一覧から・詳細から〕・`DEC-ORD-113`〔確定・取消の成功の後の一覧の再検索〕・`DEC-ORD-104`〔成功の後も含む詳細の再読み込みの `ERR-NOTFOUND`〕・`DEC-ORD-91`〔成功の後の詳細の再読み込みの `ERR-NOTFOUND` ではエラーと完了の 2 行〕）。ケース 5 の `OrdTfShipScreenTests`・`OrdTfShipSaveTests`・`OrdTfShipCancelTests`・`OrdTfShipCloseTests` に足す。**新しい画面・P層・B層の変更は無い**（作りが合っていなかったときだけ段 3・4）。

> **この回の根拠の ID**：`EV-ORD-102`・`104`・`108`・`201`・`205`・`206`・`401`〜`404`、`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-2・F-4・F-5、規約「画面共通」（同時に当たるメッセージ）、決定記録（`DEC-ORD-06`・`23`・`28`・`51`・`52`・`55`・`91`・`104`・`111`・`113`、`DEC-CMN-08`・`17`）。**人に上げる仕様の決定は 0 件**（6 章）。`DEC-ORD-112`（検証の違反と受注が無いことの先後は定めない）は当たるが、期待にしない（ケースを作らない。3 章）。

## 0. 進め方の前提

- **作るのは E2E の足しだけ**（ケース 5 だけ。ケース 1〜3 は直さない）。既存の `SW17`・`SW18`・`SW33`・`SW35`・`SW44`・`SW50`・`SW54`・`SW55` を含む既存のケースは、**1 行も変えず消さない**。
- **期待値の変更は無い**（足すだけ。`Expectation-Change:` は要らない）。
- **データを書き換えるテスト**（受注の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品・配送業者だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件。既存の受注を消してページを減らさない）。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（P）で行う。後片付けは落ちても行う（`BaseTearDown` の `CleanUp`）。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。
- この段（段 1）では E2E を流していない。実測が要る所は、**「段 2 の実測」と書いた**（8 章）。

## 1. 今の E2E の確かめ直し（代行役の表を写さず、4 クラスを読んだ）

`OrdTfShipScreenTests`・`OrdTfShipSaveTests`・`OrdTfShipCancelTests`・`OrdTfShipCloseTests` と、補助（`OrdTfShipTestBase`・`OrdTfDetailTestBase`・`OrdTfTestBase`・`TestData`・`CountingProxy`）を読んだ。`DeleteOrder`・`MsgNotFound`・`HoldMs` を使う行を grep で全部拾い、4 クラスで受注を消すケースが **SW17・18・33・44・50・54・55 の 7 つだけ**であること（`HoldMs` はほかに SW56〜59・64・65 が使うが、受注は消さない）を確かめた。

| 道 | 保持したページが無くなる形 | ほかの形 | 代行役の表との違い |
| --- | --- | --- | --- |
| **表示 × 一覧から**（ERR-NOTFOUND） | **無い** | ページが残る形：`SW17`（25 件・2 ページ目の先頭を消す → 2 / 2 のまま） | 同じ |
| **表示 × 詳細から** | **無い** | ページが残る形：`SW18`（同じ盤面） | 同じ |
| **確定 × 一覧から** | **無い** | 1 ページ・全 1 件：`SW33` | 同じ |
| **確定 × 詳細から** | **無い** | **無い**（確定の `ERR-NOTFOUND` を詳細から起こすケースは無い） | 同じ |
| **取消 × 一覧から** | **無い** | 1 ページ・全 1 件：`SW44` | 同じ |
| **取消 × 詳細から** | **無い** | **無い** | 同じ |
| 閉じる × 詳細から（詳細の再読み込みの ERR-NOTFOUND） | ある：`SW54`（21 件・2 ページ目の 1 件を消す → 1 / 1・全 20 件・20 行）。**`txtPageNo` は見ていない。「前へ」「復帰」は無い** | — | **表より 1 つ多く足りない**：表は「前へ」「復帰」の無さだけを書いたが、`SW54` は `txtPageNo` も見ていない（`SW50` は `PageNo()` を見ている） |
| **確定・取消 × 詳細から（成功の後の詳細の再読み込みの ERR-NOTFOUND。完了の知らせも出す。DEC-ORD-91）** | **無い** | 1 ページ・全 1 件：`SW55`（確定・取消の 2 ケース） | 同じ |
| **確定 × 一覧から（成功の後の一覧の再検索）** | **無い** | ページが残る形：`SW35`（25 件・2 ページ目の 1 件を確定 → 2 / 2 のまま）。`SW36`（0 件になる） | 同じ（`SW36` は 0 件の道で、ページは関係しない） |
| **取消 × 一覧から（成功の後の一覧の再検索）** | **無い** | 1 ページ：`SW39`。**ページが残る形も無い** | 表は「無い」だけ。ページが残る形も無いことを確かめた |
| 閉じる × 一覧から（一覧の再検索） | ある：`SW50`（21 件・2 ページ目 → 1 / 1・全 20 件・20 行・`txtPageNo` = 1・メッセージ無し）。**「前へ」「復帰」は無い** | ページが残る形：`SW49` | 同じ |

**結論：表と合っている（太字の 9 道は、保持したページが無くなる形がすべて無い）。表より足りない所が 1 つ**（`SW54` の `txtPageNo`）。足すのは太字の 9 道に当たる **10 メソッド**（確定・取消 × 詳細からの成功の後の再読み込みを確定・取消で 2 つに数える）。

### 1.1 範囲外の 2 つの有無（記録だけ。作らない）

- **(a) 確定・取消（一覧から・詳細から）の ERR-NOTFOUND で、保持したページが残る形**：
  - 一覧から：**ページが 1 ページの形だけある**（`SW33`・`SW44`。全 1 件）。**複数ページで、保持したページ（2 ページ目など）が残る形は無い**（確定・取消とも）。
  - 詳細から：**ページが残る形も、1 ページの形も無い**（確定・取消とも。`SW55` は成功の後の再読み込みの `ERR-NOTFOUND` で別の道）。
  - 表示の `ERR-NOTFOUND` は、一覧から・詳細からとも、ページが残る形がある（`SW17`・`SW18`）。
- **(b) 確定・取消が成功した後の詳細の再読み込みの ERR-NOTFOUND で、保持したページが残る形**：**無い**（`SW55` は 1 ページ・全 1 件）。
- **ほかの範囲外の不足**（作らない。決定のレポートの「次の回へ引き継ぐこと」に書く）：
  1. **閉じる × 一覧から（`SW50`）・閉じる × 詳細から（`SW54`）に「前へ」「復帰」が無い**（`SW54` は `txtPageNo` も見ていない）。この回は `SW50`・`SW54` を変えず、足すのも太字の道だけ（対象の仕様の範囲）。**足すなら、閉じる × 一覧・閉じる × 詳細の 2 メソッド（4 ケース）で、5 章の PG-1 と同じ形**（「閉じる」は確認も入力も無く、盤面は PG-1・PG-2 と同じにできる）。**司令役の答え：足さない**（範囲の太字の道に無い。この範囲外の不足として記録するだけ）。
  2. **取消 × 一覧から（成功の後の一覧の再検索）で、ページが残る形が無い**（`SW39` は 1 ページ。確定は `SW35` がある）。ページが無くなる形は PG-10 で足すが、**残る形**は足さない。
  3. **確定・取消が `ERR-CONFLICT` で再表示（`CallShipInit`）し、その再表示で受注が消えていた道**（`OrdTfShip.cs` の `ShowFailure` の競合の枝）：B層の呼び出しと再表示の 2 回の間に受注を消す必要があり、E2E から確定的に起こせない。Web の 40 回目の #12（作らない）と同じ。
  4. **検証の違反のときに受注が消えていた道**：`DEC-ORD-112` が先後を定めない（期待にしない）。

## 2. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-52（出荷ダイアログの表示・確定・取消で `ERR-NOTFOUND` のとき、閉じて保持された一覧状態の一覧へ戻りエラーを出す。元画面が一覧なら再読み込み、詳細なら一覧へ遷移） | 当たる | PG-1〜PG-6 |
| DEC-ORD-51（保持された一覧状態で再検索する。ページが無くなっていれば最終ページ〔DEC-ORD-23〕） | 当たる | PG-1・3・5（一覧の起点）・PG-9・10 |
| DEC-ORD-111（出荷ダイアログの `ERR-NOTFOUND` の戻りで、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ。一覧から・詳細からとも） | 当たる | PG-1〜PG-6 |
| DEC-ORD-113（確定・取消・閉じるが成功した後の一覧の再検索でも同じ） | 当たる | PG-9・PG-10（閉じるは範囲外。1.1 の 1） |
| DEC-ORD-91（確定・取消が成功した後の詳細の再読み込みで受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行） | 当たる | PG-7・PG-8 |
| DEC-ORD-104（詳細の再読み込みの `ERR-NOTFOUND` で一覧へ戻るとき、ページが無くなっていたら最終ページ。保持しているページ番号も最終ページ） | 当たる | PG-7・PG-8 |
| EV-ORD-205 手順 2・EV-ORD-404 手順 2・DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態） | 当たる | PG-2・4・6・7・8（詳細の起点） |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | すべて（`txtPageNo`） |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | すべて（「前へ」「復帰」の後に共通メッセージ領域が空） |
| DEC-CMN-20（詳細での次の操作の応答に前の知らせを出さない） | 当たらない（この回は一覧への戻り） | 作成済み（`SW66`） |
| DEC-ORD-112（検証の違反と消えた受注が重なったときの先後は定めない） | 当たる（期待にしない） | ケースを作らない（1.1 の 4） |
| DEC-ORD-23・96・106（登録・編集・一覧の移動の戻り） | 出荷ダイアログの道は `DEC-ORD-111`・`113` が同じに決めた | — |

## 3. 出荷ダイアログからの戻りの道の洗い出し（確かめる／代表で済ませる／作らない）

**道の選び方**：`DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由を書く）。ケース 5 の P層（`OrdTfList.cs`・`OrdTfDetail.cs`・`OrdTfShip.cs`）を、入口を確かめるために読んだ（期待は読んでいない）。

| # | 道 | 入口（作りの場所） | 判断 |
| --- | --- | --- | --- |
| 1 | 表示 × 一覧から | `OrdTfShip.UOC_FormInit` の `ERR-NOTFOUND`（`NotFound` で閉じる）→ `OrdTfList.DoShip` が `dlg.Outcome` を読んで再検索 | **確かめる（PG-1）** |
| 2 | 表示 × 詳細から | 同じ `OrdTfShip.UOC_FormInit` → `OrdTfDetail.DoShip` の `NotFound` 枝（`OrdTfNavigator.Switch(this, new OrdTfList())`） | **確かめる（PG-2）**。ダイアログの入口は 1 と同じだが、戻り方が一覧の再検索（`OrdTfList.DoShip`）と一覧の作り直し（`OrdTfDetail.DoShip`）で別のコード |
| 3 | 確定 × 一覧から | `OrdTfShip.DoSave` → `ShowFailure`（`ERR-NOTFOUND` の `Finish(NotFound)`）→ `OrdTfList.DoShip` | **確かめる（PG-3）** |
| 4 | 確定 × 詳細から | 同じ `ShowFailure` → `OrdTfDetail.DoShip` の `NotFound` 枝 | **確かめる（PG-4）**（2 と同じ理由） |
| 5 | 取消 × 一覧から | `OrdTfShip.DoCancel` → `ShowFailure` → `OrdTfList.DoShip` | **確かめる（PG-5）**（確定と `DoSave`・`DoCancel` の入口が別） |
| 6 | 取消 × 詳細から | 同じ `DoCancel`／`ShowFailure` → `OrdTfDetail.DoShip` | **確かめる（PG-6）** |
| 7 | 確定が成功した後の詳細の再読み込みの `ERR-NOTFOUND`（`DEC-ORD-91`） | `OrdTfShip.DoSave` の成功（`Finish(Done)`）→ `OrdTfDetail.DoShip` の `latest.ErrorFlag` 枝（`Pending` にエラーと完了の知らせを積んで一覧へ） | **確かめる（PG-7）**。6 までの `NotFound` 枝と**別の枝**（完了の知らせを一覧へ運ぶ行が 7 にだけある） |
| 8 | 取消が成功した後の詳細の再読み込みの `ERR-NOTFOUND` | `OrdTfShip.DoCancel` の成功 → 同じ枝 | **確かめる（PG-8）**（`DoSave`・`DoCancel` の入口が別） |
| 9 | 確定が成功した後の一覧の再検索（`DEC-ORD-113`） | `OrdTfShip.DoSave` の成功 → `OrdTfList.DoShip` の `Done` 枝 | **確かめる（PG-9）**。1・3・5 の `NotFound` 枝と別（知らせを足す行が別。再検索は同じ `DoSearchRetained`） |
| 10 | 取消が成功した後の一覧の再検索 | `OrdTfShip.DoCancel` の成功 → 同じ枝 | **確かめる（PG-10）** |
| 11 | 閉じる × 一覧から／詳細から | `OrdTfShip.UOC_btnClose_Click`（`Closed` で閉じる）→ `OrdTfList.DoShip`／`OrdTfDetail.DoShip` | **作らない（範囲外。1.1 の 1）**。既存の `SW50`・`SW54` がある |
| 12 | 確定・取消が `ERR-CONFLICT` の再表示で受注が消えていた | `ShowFailure` の競合の枝 | **作らない**（1.1 の 3） |
| 13 | 検証の違反と消えた受注の重なり | — | **作らない**（`DEC-ORD-112`） |

**1〜10 の 10 本を 1 本ずつケースにし、どれも代表で済ませない**。1・3・5 と 2・4・6 は、再検索（`OrdTfList.DoShip`）と作り直し（`OrdTfDetail.DoShip`）という別のコードを通るので、起点で分ける。**「前へ」と「復帰」の分け方は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（10 メソッド × 2 = **20 ケース**）。

> **「前へ」と「復帰」が持つ 2 か所**（Web の hidden と Session に当たるもの）：画面が保持する今のページ（`OrdTfList` のフィールド。「前へ」が使う）と、詳細へ遷移する直前に静的な一覧状態へ書くページ（`OrdTfState.PageNo`。「復帰」が使う）。**直後の静的な値は UI から読めない**（遷移のたびに今のページで書き直す）ので、「復帰」は、詳細へ遷移して戻った一覧のページで確かめる（Web の「復帰」と同じ手順。5 章の手順 R）。

## 4. 補助・仕掛け・意図した道の確かめ

### 4.1 補助（足す。**`OrdTfShipTestBase` に足すだけ。既存のメソッドの振る舞いは変えない**）

**足す場所の決め（実装の決定）**：`OrdTfShipTestBase`（4 つの出荷のクラス〔`OrdTfShipScreenTests`・`SaveTests`・`CancelTests`・`CloseTests`〕だけが継承する。`grep` で確かめた）に、`protected` のメソッドとして足す。理由：足す 10 メソッドが 4 クラスにまたがり、同じ補助を使うため、1 クラスの `private` に写すと 4 つの写しができる。**ほかのクラス（一覧・詳細の既存のクラス）は `OrdTfShipTestBase` を継承しない**ので、足しても影響しない（流すのは 4 クラス。8 章）。**共通のファイル（`OrdTfTestBase`・`Ui`・`ClientApp`・`TestData`・`CountingProxy`・`E2EFixture`）は変えない**。

| 足すもの（`OrdTfShipTestBase`） | 内容 |
| --- | --- |
| `sealed class PgBoard`（`K`・`Ids`・`P`・`S0`） | 盤面。`Ids[i - 1]` が i 番目の受注（受注日 = `2198/01/01` + i 日。一覧の既定の並びは受注日の降順なので新しい順に i = 41〜1）。`P` は商品、`S0` は配送業者 |
| `NewPgBoard(bool shipped)` | K（`NewCustomerK`）・受注 41 件（`data.NewOrdersSequence(k, 41, new DateTime(2198, 1, 1))`）・商品 P（`data.NewProduct(unitsInStock: 10, mark: 'M', unitPrice: 10m)`）・配送業者 S0（`data.NewShipper(mark: 'S')`）。**i = 1 に明細 1 行**（`data.NewDetail(ids[0], P, 10.00m, 1, 0f)`。在庫の引落・戻しが通る）。`shipped` なら i = 1 を出荷済にする（`TestData.SetShippedDate(ids[0], 2198/04/05)`。取消が活性になる） |
| `OpenLastPage(PgBoard pg)` | `OpenList(pg.K)`（一覧を開いて K で検索）→ 「1 / 3 ページ」・全 41 件を確かめ → `LastPage()` → 「3 / 3 ページ」・`txtPageNo` = 3・全 41 件・**行 = i = 1 の 1 行**。**削除の前に、戻りの確かめと同じ要素（`lblPageInfo`・`txtPageNo`・`lblTotalCount`・行）を既存の画面で読むので、読む先の確かめを兼ねる** |
| `ExpectLanded(PgBoard pg, IEnumerable<int> rows, params string[] messages)` | 戻った一覧の共通の確かめ：`UseWindow(ScrList)`・`ExpectCustomer(K)`（入力欄が保たれる）・`ExpectView("2 / 2 ページ", 2, null, 全 40 件)`・`ExpectRows(rows)`（20 行）・`ExpectMessages(messages)`（種類：文言。順どおり）・**ダイアログが残っていない**（`UsableWindow(ScrShip) == null && Window(ScrShip) == null`。最後に見る） |
| `ExpectAfter(PgBoard pg, string kind)` | `kind` = 「前へ」：`PrevPage()` → `ExpectView("1 / 2 ページ", 1, null, 全 40 件)`・`ExpectRows(i = 41〜22)`・`ExpectMessages()`（空）。`kind` = 「復帰」：手順 R（下記） |
| 手順 R（`ExpectAfter` の中） | **テストが K の受注を 20 件足す**（`data.NewOrdersSequence(K, 20, new DateTime(2198, 3, 1))`。受注日が i = 41 の `2198/02/11` より新しく、一覧の先頭に来る。総件数 60・3 ページ。**画面は足した受注を再検索するまで見ない**）→ 画面に出ている先頭行の受注 ID（i = 21）の詳細を開く（`OpenDetail`）→ `Back()` → `ExpectCustomer(K)`・`ExpectView("2 / 3 ページ", 2, null, 全 60 件)`・`ExpectRows(i = 41〜22)`・`ExpectMessages()`（空）（保持したページが最終ページ〔2〕に直っていること。「3」のままなら「3 / 3 ページ」になる） |
| `Range(PgBoard pg, int topI, int bottomI)` | i 番目の受注を新しい順（i の降順）で topI から bottomI まで |

### 4.2 仕掛け（成功の後の道。どの時点で消すか）

- **成功の後の一覧の再検索（PG-9・PG-10）**：対象（i = 1）は消さない。**ダイアログを開いた後、確定・取消を押す前に、テストが i = 2 の受注（`ids[1]`。最後のページではなく 2 ページ目の端）を `TestData.DeleteOrder` で消す**。総件数 40・2 ページになり、対象（i = 1）は 2 ページ目の最後の行（i = 21〜3 と i = 1 の 20 行）に移る。**保持しているページは 3、取り直した総ページ数は 2**。確定・取消は対象の受注だけを見るので、i = 2 を消しても成功する。**消す時点を押す前にできる理由**：一覧の再検索は確定・取消の応答の後の別の要求なので、その前に消せば足りる（中継で止める必要が無い）。中継の止め（`HoldMs`）は使わない。
- **成功の後の詳細の再読み込みの `ERR-NOTFOUND`（PG-7・PG-8）**：**対象（i = 1）自身を、確定・取消が成功した後、詳細の再読み込みの前に消す**。既存の `SW55` の仕掛けを使う：`Proxy.HoldMs = 3500`（確定は押す前、取消は確認の「はい」の前に設定）→ 確定・取消を押す → **`Proxy.Responded` が +1 になるのを条件で待つ**（B層が処理し終えた＝コミットされた）→ **`Proxy.Completed` が変わっていないこと**（応答がまだ止まっている）を `Assert` → `TestData.DeleteOrder(ids[0])` → `Proxy.HoldMs = 0`。固定の時間は待たない。

### 4.3 意図した道を通っていることの確かめ

| 道 | 確かめ（テストの行） |
| --- | --- |
| PG-1〜PG-6（`ERR-NOTFOUND`） | 戻った一覧の共通メッセージ領域が **「エラー：対象のデータは存在しません。」の 1 行だけ**（完了の情報が出ない＝確定・取消は成立していない）。**在庫・DB が変わっていない**（P の在庫 10。i = 1 は消えている） |
| PG-7・PG-8（成功の後の詳細の再読み込みの `ERR-NOTFOUND`） | 戻った一覧が **「エラー：対象のデータは存在しません。」「情報：受注 ID {i = 1} の出荷情報を更新しました。」（取消は「…の出荷を取り消しました。」）の 2 行**（DEC-ORD-91。完了の知らせは確定・取消が成功したときだけ出る）。**P の在庫が 9（確定。引落）／11（取消。戻し）**（B層がコミットした）。`Responded` の +1 と `Completed` の不変（手順の待ち） |
| PG-9・PG-10（成功の後の一覧の再検索） | 共通メッセージ領域が **「情報：受注 ID {i = 1} の出荷情報を更新しました。」（取消は「…の出荷を取り消しました。」）の 1 行だけ**（`ERR-NOTFOUND` のエラーが出ない＝対象は消えていない）。**DB：i = 1 の `ShippedDate` が `2198/05/01`（確定）／`NULL`（取消）・`RowVersion` が 2・（PG-9 は）`ShipVia` = S0（入力した配送業者。EV-ORD-402 手順 6）・P の在庫が 9/11**。**中継の受信件数が押す前から +2**（確定・取消の要求と、再検索の要求。`ExpectReceived`。固定 2 秒を 1 回待つ）。**件数は段 2 の実測で確定する**（`SW35` の `completedBefore: c0 + 1` が確定の要求 +1 に再検索の完了 +1 を足す形から、+2 の見込み） |

## 5. ケース（足す）

共通の前提：テストが作ったデータ（2198 年）を使う。ケースの名前（NUnit のメソッド名）は `PG<n>_…`。**`kind`（「前へ」／「復帰」）を `[TestCase("前へ", Category = "Prev")]`・`[TestCase("復帰", Category = "Return")]` で分ける**（壊す確かめで片方だけ流せるように。段 2 で `--list-tests --filter "TestCategory=Prev"` が 10 件になることを確かめる）。消す受注は PG-1〜PG-8 が i = 1（最後のページのただ 1 件）、PG-9・PG-10 が i = 2（対象でない受注）。**1 ページ 20 件**（規約。`OrdTfList` の既定）。

| # | ケース（クラス） | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| PG-1 | `PG1_表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipScreenTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-401, ERR-NOTFOUND, F-4, DEC-ORD-51, DEC-ORD-52, DEC-ORD-111, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(false)` | `OpenLastPage` → 行の「出荷更新」ボタンの押下を用意（`ShipButtonPress(ids[0])`。位置は消す前に読む）→ **`DeleteOrder(ids[0])`** → 押す（ダイアログの初期表示が `ERR-NOTFOUND`）→ `UseWindow(ScrList)` → `ExpectAfter` | `ExpectLanded(pg, Range(21〜2), エラー：MsgNotFound)`＋P の在庫 10。`ExpectAfter`（「前へ」／手順 R） | 既存 `SW17`（25 件・2 ページ目の先頭を消す）の形。違いは 41 件・最後のページの 1 件を消す（ページが減る）こと。**期待（最終ページ・`txtPageNo`・「前へ」「復帰」）は仕様から起こした**。`SW17` の「全 24 件」「一覧 4 行」とは盤面が違う |
| PG-2 | `PG2_表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipScreenTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-401, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(false)` | `OpenLastPage` → `OpenDetail(ids[0])`（`parent = ScrDetail`）→ `btnShip` の押下を用意（`ButtonPress("btnShip")`）→ **`DeleteOrder(ids[0])`** → 押す → `ExpectListShown()` → `ExpectAfter` | PG-1 と同じ（`ExpectLanded`。**詳細ではなく一覧が出る**：`ExpectListShown` が詳細の窓が操作できる窓として残っていないことを見る） | 既存 `SW18`（25 件）の形。PG-1 から写し、違いは起点が詳細。1 件ずつ突き合わせた（`SW18` は `ExpectListShown`・`Messages()`・`ExpectCustomer`・`lblPageInfo`・`lblTotalCount`・行数・ダイアログが残らないこと。すべて `ExpectLanded` に含む） |
| PG-3 | `PG3_確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipSaveTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-402, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(false)` | `OpenLastPage` → `OpenShipFromList(ids[0])` → `Fill("2198/05/01", ShipperNames[S0], null)`（出荷日は受注日 `2198/01/02` 以降。検証を通す）→ **`DeleteOrder(ids[0])`** → `PressMain("btnMain1")`（確定が `ERR-NOTFOUND`）→ `ExpectShipClosed()` → `ExpectAfter` | PG-1 と同じ（**エラーの 1 行だけ。確定の完了は出ない**）＋P の在庫 10 | 既存 `SW33`（`NewEs`・1 ページ・全 1 件）の形。違いは 41 件・最後のページの 1 件を消すこと。検証を通す入力（`Fill`）は `SW35` と同じ呼び方（送料は null） |
| PG-4 | `PG4_確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipSaveTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-402, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(false)` | `OpenLastPage` → `OpenDetail(ids[0])` → `OpenShipFromDetail(ids[0])` → `Fill` → **`DeleteOrder(ids[0])`** → `PressMain("btnMain1")` → `ExpectShipClosed(expectParent: false)` → `ExpectListShown()` → `ExpectAfter` | PG-3 と同じ。**詳細ではなく一覧が出る** | PG-3 から写した。違いは起点が詳細（`ExpectShipClosed(expectParent: false)` は `SW54`・`SW55` と同じ呼び方）。既存の確定の `ERR-NOTFOUND` は一覧からだけ |
| PG-5 | `PG5_取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipCancelTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-403, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(true)`（i = 1 が出荷済） | `OpenLastPage` → `OpenShipFromList(ids[0])`（「出荷取消」が活性）→ **`DeleteOrder(ids[0])`** → `ConfirmCancel(true)`（取消の確認に「はい」。`ShipCancel` が `ERR-NOTFOUND`）→ `ExpectShipClosed()` → `ExpectAfter` | PG-3 と同じ（**取消の完了は出ない**）＋P の在庫 10（戻しが起きていない） | 既存 `SW44`（`NewEs`・出荷済・1 ページ）の形。違いは 41 件・最後のページの 1 件を消すこと |
| PG-6 | `PG6_取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipCancelTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-403, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(true)` | `OpenLastPage` → `OpenDetail(ids[0])` → `OpenShipFromDetail(ids[0])` → **`DeleteOrder(ids[0])`** → `ConfirmCancel(true)` → `ExpectShipClosed(expectParent: false)` → `ExpectListShown()` → `ExpectAfter` | PG-5 と同じ。**詳細ではなく一覧が出る** | PG-5 から写した。違いは起点が詳細。1 件ずつ突き合わせた |
| PG-7 | `PG7_確定_成功の後の詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipCloseTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-402, EV-ORD-205, EV-ORD-201, ERR-NOTFOUND, F-4, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：画面共通（同時に当たるメッセージ） | `NewPgBoard(false)` | `OpenLastPage` → `OpenDetail(ids[0])` → `OpenShipFromDetail(ids[0])` → `Fill("2198/05/01", ShipperNames[S0], null)` → 4.2 の仕掛け（`HoldMs = 3500` → `PressMain("btnMain1")` → `Responded` +1 を待つ → `Completed` 不変 → **`DeleteOrder(ids[0])`** → `HoldMs = 0`）→ `ExpectShipClosed(expectParent: false)` → `ExpectListShown()` → `ExpectAfter` | `ExpectLanded(pg, Range(21〜2), エラー：MsgNotFound, 情報：MsgUpdated(ids[0]))`（**2 行**。順は `SW55` と同じ）＋P の在庫 9 | 既存 `SW55`（確定。`NewEs`・1 ページ・消した後は別の受注の詳細へ）の仕掛けを使う。違いは 41 件の最後のページの 1 件であること・消した後は「前へ」「復帰」を確かめること。`SW55` の「別の受注の詳細を開いて知らせが空」は写さない（ここでは `ExpectAfter` が「前へ」「復帰」の後に空を見る） |
| PG-8 | `PG8_取消_成功の後の詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（`OrdTfShipCloseTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-403, EV-ORD-205, EV-ORD-201, ERR-NOTFOUND, F-4, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：画面共通（同時に当たるメッセージ） | `NewPgBoard(true)` | `OpenLastPage` → `OpenDetail(ids[0])` → `OpenShipFromDetail(ids[0])` → `ConfirmCancel(true, () => { HoldMs = 3500 })` → `Responded` +1 を待つ → `Completed` 不変 → **`DeleteOrder(ids[0])`** → `HoldMs = 0` → `ExpectShipClosed(expectParent: false)` → `ExpectListShown()` → `ExpectAfter` | PG-7 と同じ（2 行。完了は `MsgCancelled(ids[0])`）＋P の在庫 11 | PG-7 から写した。違いは取消（確認の「はい」の前に `HoldMs`・出荷済から始める・完了の文言・在庫が戻る）。1 件ずつ突き合わせた |
| PG-9 | `PG9_確定_成功の後の一覧の再検索で保持したページが無くなっていたら最終ページ`（`OrdTfShipSaveTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-402, EV-ORD-108, F-5, DEC-ORD-51, DEC-ORD-113, DEC-ORD-55, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(false)` | `OpenLastPage` → `OpenShipFromList(ids[0])` → `Fill("2198/05/01", ShipperNames[S0], null)` → **ダイアログを開いたまま `DeleteOrder(ids[1])`**（4.2）→ 押す前の `Proxy.Received` を控える → `PressMain("btnMain1")` → `ExpectShipClosed()` → `ExpectAfter` | `ExpectLanded(pg, Range(21〜3) と i = 1, 情報：MsgUpdated(ids[0]))`（**1 行だけ**。20 行：i = 21〜3 と i = 1）。DB：i = 1 の `ShippedDate` 2198/05/01・`RowVersion` 2・`ShipVia` = S0（入力した配送業者。EV-ORD-402 手順 6）・P の在庫 9。`Received` が +2 | 既存 `SW35`（25 件・2 ページ目が残る）の形（`OpenShipFromList`・`Fill`・`PressMain("btnMain1")`・`ExpectShipClosed`）。違いは、押す前に別の受注を消して保持したページを無くすこと・戻りの確かめが `ExpectLanded`（最終ページ・`txtPageNo`・「前へ」「復帰」）であること。`SW35` の「確定した行の出荷日を先に待つ」は `ExpectLanded` の行（i = 1 の行が 20 行目にある）と DB の確かめが代える |
| PG-10 | `PG10_取消_成功の後の一覧の再検索で保持したページが無くなっていたら最終ページ`（`OrdTfShipCancelTests`） | EV-ORD-206, F-2, EV-ORD-104, EV-ORD-403, EV-ORD-108, F-5, DEC-ORD-51, DEC-ORD-113, DEC-ORD-55, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewPgBoard(true)` | `OpenLastPage` → `OpenShipFromList(ids[0])` → **`DeleteOrder(ids[1])`** → `Received` を控える → `ConfirmCancel(true)` → `ExpectShipClosed()` → `ExpectAfter` | PG-9 と同じ（情報は `MsgCancelled(ids[0])`）。DB：i = 1 の `ShippedDate` `NULL`・`RowVersion` 2・P の在庫 11。`Received` が +2 | PG-9 から写した。違いは取消（確認・出荷済から始める・完了の文言・在庫が戻る）。1 件ずつ突き合わせた |

- **盤面の取り決め**：41 件（20 + 20 + 1）で 3 ページ、最後のページは 1 件。削除後は 40 件で 2 ページ。**対象の仕様の例（21 件）と違う**のは、「前へ」で 1 ページ目へ移れる（最終ページが 2 ページ目以上）ことを確かめるため（21 件では削除後に 1 ページで、「前へ」が非活性になる）。対象の仕様の「21 件」は**例**で、範囲の取り決めの変更ではない（司令役が認めた）。例の盤面を「前へ」で保持したページ番号を確かめるのに足りるよう広げたもの（Web の 40・41 回目と同じ盤面）。
- **在庫・DB の確かめはテストが作った P で**行う（Northwind の既存の商品は触らない）。PG-1〜PG-6 は「変わっていない」を確かめる（i = 1 が消えているので、P の在庫だけ）。
- 数：**追加 = 10 メソッド・20 ケース**（`OrdTfShipScreenTests` に 2 メソッド（4 ケース）、`SaveTests` に 3 メソッド（6 ケース）、`CancelTests` に 3 メソッド（6 ケース）、`CloseTests` に 2 メソッド（4 ケース））。既存の件数との合計は、段 2 の報告で実数を書く。B層のテストの追加は無い。

## 6. 仕様の決定（人に上げる）

**0 件**。1〜10 の期待は、すべて決定記録の ID（`DEC-ORD-111`・`113`・`104`・`91` など）と本文（`EV-ORD-*`）で決まる。**「ページが無くなる」の盤面の選び**（41 件・3 ページ）と、**成功の後の道で消す受注**（PG-9・10 は `ids[1]`）は実装の決定で、振る舞いを変えない（5 章）。**仕様から決められないことは無かった**。

## 7. 実装の決定（人に上げない）

- 補助は `OrdTfShipTestBase` に足す（4.1。理由を書いた）。`Category` の付け方（5 章）。
- `ExpectLanded` のページ移動ボタンの活性（`Pager()` の文字列）は見ない：最終ページの `lblPageInfo`・`txtPageNo` と同じ値（`rv.PageNo`）から決まる表示で、独立に落とす壊し方が無いため（6 章の 9 の受け身の期待を増やさない）。
- 成功の後の一覧の道（PG-9・10）は、`HoldMs` を使わず、押す前に別の受注を消す（4.2。理由を書いた）。

## 8. 壊す確かめ

**最初から通る見込み**（作りが合っている見込み。`OrdTfList.ShowList` が取り直したページを今のページにし、`OrdTfList` の起動が保持したページを渡す）なら、実装を 1 か所ずつ一時的に壊して、足した期待が意図した行で落ちることを示す。**作りが合っていなかったら**（20 ケースのどれかが落ちたら）、段 3・4 で直す。

### 8.1 期待 → それを落とす壊し方

| # | 壊し方（`WSClientWin_sample` の P層を一時的に変える。戻したら更新時刻を今にして組み直す） | 落ちる期待（意図した行） | 落ちるケース（流す範囲） |
| --- | --- | --- | --- |
| Z1 | **取り直したページを今のページにしない**：`OrdTfList.DoSearchRetained` の `ShowList` の後に `this.pPageNo = pageNo;`（要求したページのまま保持） | 「前へ」：`ExpectView("1 / 2 ページ", 1, …)`（3 のままだと「前へ」で 2 ページ目）。「復帰」：`ExpectView("2 / 3 ページ", 2, …)`（3 のままだと「3 / 3」）。**着地の確かめ（最終ページの表示）は通る**ので、意図した行は「前へ」「復帰」の行 | **20 ケースすべて** |
| Z2 | **一覧の起点の再検索を 1 ページ目にする**：`OrdTfList.DoShip` の `this.DoSearchRetained(this.pPageNo, prefix)` を `DoSearchRetained(1, prefix)` に | `ExpectLanded` の `ExpectView("2 / 2 ページ", 2, …)`（最終ページを表示する。`DEC-ORD-111`・`113`） | 一覧の起点の 10 ケース（PG-1・3・5・9・10） |
| Z3 | **詳細の起点（一覧の作り直し）の再検索を 1 ページ目にする**：`OrdTfList` の起動（`UOC_FormInit`）の `pageNo = OrdTfState.PageNo;` を `pageNo = 1;` に | `ExpectLanded` の `ExpectView("2 / 2 ページ", 2, …)` | 詳細の起点の 10 ケース（PG-2・4・6・7・8） |
| Z4 | **詳細の起点で、保持した一覧状態を捨てる**：`OrdTfDetail.DoShip` の `NotFound` 枝と、`latest.ErrorFlag` 枝の `OrdTfNavigator.Switch` の前に `OrdTfState.HasList = false;`（2 か所） | `ExpectLanded` の `ExpectCustomer(K)`（既定の一覧になり顧客が K でない） | 詳細の起点の 10 ケース（PG-2・4・6・7・8） |
| Z5 | **一覧の起点で、再検索の後に入力欄を触る**：`OrdTfList.DoShip` の再検索の後に `this.ddlCustomer.SelectedIndex = 0;` | `ExpectLanded` の `ExpectCustomer(K)` | PG-1・PG-9（一覧の起点の `NotFound` 枝と `Done` 枝。ほかの一覧の起点の道は同じ `DoShip`） |
| Z6a | **一覧の起点で、`NotFound` のエラーを足さない**：`OrdTfList.DoShip` の `else if (dlg.Outcome == OrdTfShipOutcome.NotFound) prefix.Add(…)` の行をコメントにする | `ExpectLanded` の `ExpectMessages`（エラー 1 行 → 0 行） | PG-1・3・5 |
| Z6b | **一覧の起点で、成功の完了を足さない**：`OrdTfList.DoShip` の `if (dlg.Outcome == OrdTfShipOutcome.Done) prefix.Add(…)` をコメントにする | `ExpectLanded` の `ExpectMessages`（情報 1 行 → 0 行） | PG-9・10 |
| Z6c | **詳細の起点で、`NotFound` のエラーを積まない**：`OrdTfDetail.DoShip` の `outcome == NotFound` 枝の `OrdTfState.Pending.Add(…)` をコメントにする | `ExpectLanded` の `ExpectMessages`（エラー 1 行 → 0 行） | PG-2・4・6 |
| Z6d | **詳細の起点で、成功の後の再読み込みの `ERR-NOTFOUND` に完了の知らせを積まない**：`OrdTfDetail.DoShip` の `latest.ErrorFlag` 枝の `foreach (… in notices) OrdTfState.Pending.Add(n);` をコメントにする | `ExpectLanded` の `ExpectMessages`（2 行 → 1 行。`DEC-ORD-91`） | PG-7・8 |
| Z7a | **「前へ」で、直前の知らせを持ち越す**：`OrdTfList.DoMove` が、直前に共通メッセージ領域に出していた行を `DoSearchRetained` の `prefix` に渡す（直前の行を控える field を足す） | `ExpectAfter`（「前へ」）の `ExpectMessages()`（空 → 残る。`DEC-CMN-17`） | 「前へ」の 10 ケース（`Category=Prev`） |
| Z7b | **詳細の起点で、一覧へ運んだ知らせを消さない**：`OrdTfState.TakePending` が `Pending` を空にしない（返すだけ） | `ExpectAfter`（「復帰」）の `ExpectMessages()`（空 → 前の知らせが再び出る） | 詳細の起点の「復帰」5 ケース（PG-2・4・6・7・8） |
| Z7c | **一覧の起点で、出ている知らせを復帰に運ぶ**：`OrdTfList.SaveState` が、今の共通メッセージ領域の行を `OrdTfState.Pending` に足す | `ExpectAfter`（「復帰」）の `ExpectMessages()` | 一覧の起点の「復帰」5 ケース（PG-1・3・5・9・10） |
| Z8a | **確定・取消が B層を呼ばずに成功を装う**：`OrdTfShip.DoSave`／`DoCancel` の B層の呼び出しを省き、`Finish(Done, …)` だけにする | PG-9・10 の DB・在庫の確かめ（`ShippedDate`・P の在庫）。**完了の知らせ・着地は通る**ので、意図した行は DB・在庫の行 | PG-9・10（「前へ」のみ） |
| Z8b | **成功の後に再検索を 2 回する**：`OrdTfList.DoShip` の `Done` 枝で `DoSearchRetained` を 2 回呼ぶ | PG-9・10 の `Received` が +2（`ExpectReceived`。+3 になる）。**着地・メッセージ・DB は通る** | PG-9・10（「前へ」のみ） |
| Z9 | **（B層。一時的）確定・取消が在庫を動かさない**：`Shared\Business\OrdTfBusiness.cs` の `OrdTfShipSave`・`OrdTfShipCancel` の在庫の更新を省く（ホストも組み直す。組めない・落とせないなら「落とせない壊し方」として記録） | PG-7・8・9・10 の P の在庫（9・11）の確かめ（PG-9・10 は `ExpectDb` が通り、在庫の行で落ちる。**PG-9・10 の在庫の意図した行は Z9 で落とす**。Z8a は `ShippedDate` の行で先に落ちる） | PG-7・8・9・10（「前へ」のみ。4 件） |
| Z9b | **（B層。一時的）確定・取消が `RowVersion` を進めない**：`OrdTfShipSave`・`OrdTfShipCancel` の更新で `RowVersion` を進める処理を省く（Z9 と別の組み立て。ホストも組む。落とせないなら記録） | PG-9・10 の `ExpectDb` の `RowVersion` 2（`ShippedDate` は正しいので、その行で落ちる） | PG-9・10（「前へ」のみ。2 件） |
| Z10a | **一覧の起点で、`txtPageNo` に要求したページを出す**：`OrdTfList.DoShip` の再検索の後に、再検索に渡したページ（3）を `txtPageNo.Text` に書く（`lblPageInfo` は取り直したページのまま） | `ExpectLanded` の `ExpectView` の `txtPageNo` = 2（`lblPageInfo` は「2 / 2 ページ」で通り、その行で落ちる。`DEC-CMN-08`） | 一覧の起点の「前へ」5 件（PG-1・3・5・9・10） |
| Z12a | **詳細の起点で、総件数をずらす**：`OrdTfList` の起動の `DoSearchRetained` の後に `this.lblTotalCount.Text = "全 " + (this.lastTotalCount + 1) + " 件";` | `ExpectLanded` の `ExpectView` の `lblTotalCount`「全 40 件」（`lblPageInfo`・`txtPageNo` は通る） | 詳細の起点の「前へ」5 件（PG-2・4・6・7・8）。**Z10a と 1 つの組み立て**（起点で落ちる行が分かれる） |
| Z10b | **「前へ」の後に `txtPageNo` を直前のページのままにする**：`OrdTfList.UOC_btnPagePrev_Click` の中で、`DoMove(this.pPageNo - 1)` の後に、移動前の `txtPageNo` の文字を書き戻す（**壊す場所を「前へ」の口だけにする**。`DoMove` は「末尾」の `OpenLastPage` も通り、前提で先に落ちる） | `ExpectAfter`（「前へ」）の `txtPageNo` = 1（着地は通る）。「前へ」の口はどの起点でも同じコードなので、代表 | PG-1・PG-2 の「前へ」2 件 |
| Z12b | **「前へ」の後に総件数をずらす**：`OrdTfList.UOC_btnPagePrev_Click` の中で、`DoMove(this.pPageNo - 1)` の後に `lblTotalCount` を +1（「前へ」の口だけ。「末尾」を通る `OpenLastPage` の前提は通る） | `ExpectAfter`（「前へ」）の `lblTotalCount`「全 40 件」。同じく代表 | PG-1・PG-2 の「前へ」2 件 |
| Z10c | **復帰で開く一覧の `txtPageNo` を 1 にする**：`OrdTfList` の起動の `DoSearchRetained` の後に `this.txtPageNo.Text = "1";`（着地は詳細の起点で落ちるので、一覧の起点だけ） | 手順 R の `ExpectView` の `txtPageNo` = 2（`lblPageInfo`「2 / 3 ページ」は通る） | PG-1 の「復帰」1 件（起動のコードはどの道でも同じなので代表） |
| Z12c | **復帰で開く一覧の総件数をずらす**：同じ場所で `lblTotalCount` を +1 | 手順 R の `lblTotalCount`「全 60 件」 | PG-1 の「復帰」1 件（代表） |
| Z11 | **復帰で顧客の入力欄を戻さない**：`OrdTfList.RestoreState` の `SelectByValue(this.ddlCustomer, this.pCustomerID);` を省く | 手順 R の `ExpectCustomer(K)`（一覧の起点の着地は `RestoreState` を通らないので通り、「復帰」の行で落ちる。詳細の起点は着地で先に落ちるので流さない） | 一覧の起点の「復帰」5 件（PG-1・3・5・9・10） |
| Z13 | **詳細の起点で、一覧へ切り替えずに詳細に留まる**：`OrdTfDetail.DoShip` の `NotFound` 枝と `latest.ErrorFlag` 枝の `OrdTfNavigator.Switch(this, new OrdTfList());` をコメントにする（2 か所） | `ExpectListShown`（詳細ではなく一覧が出る。「復帰しない：OrdTfList の窓が出ない」。**時間切れで落ちる形**〔30 秒〕なので、枝ごとの代表だけ） | PG-2（`NotFound` 枝）・PG-7（再読み込みの枝）の「前へ」2 件 |

- **落とせない見込みの期待**（受け身。落ちるのは前提の確かめ）：PG-7・8 の `Responded` +1 の待ちと `Completed` の不変（`SW55` と同じ手順の前提。壊すと手順で先に落ちる）、`ExpectLanded` の「ダイアログが残っていない」（`ExpectShipClosed` が先に見る）、`ExpectRows` の行の中身（`ExpectView` と同じ `rv` から決まる。Z2・Z3 で `ExpectView` が先に落ちるので、行の行まで届かない。壊し方が見つからなければ「落とせない」と記録）、手順 R・「前へ」の `ExpectRows`（`ExpectView` の後で同じ `rv` の行）、PG-9 の `Received` +2 の前の `ExpectDb` の `freight`（見ない）。PG-9 の `ShipVia`（`ExpectDb` の `ShippedDate` の後の行。Z8a は `ShippedDate` で先に落ちる。落とす P層の壊し方は無い）、PG-1〜PG-6 の P の在庫 10（**受け身の期待**。`TestData.DeleteOrder` が明細ごと消すので、引落・戻しの対象の明細がそもそも無く、どの作りでも在庫は変わらない。確かめとしては働かない）。**段 2 で 1 件ずつ記録する**。
- **壊し方が前提で先に落ちないこと**：Z1 は「前へ」「復帰」の行まで着地の確かめが通る。Z2・Z3 は着地の確かめの `lblPageInfo` で落ちる（「前へ」「復帰」の行へ届かない。意図した行は着地）。Z6 は `ExpectView` が通り、`ExpectMessages` で落ちる。Z8a・Z8b は着地・メッセージが通る。 Z10b・Z12b は `UOC_btnPagePrev_Click` だけを壊すので、`OpenLastPage` の「末尾」（`btnPageLast`。`DoMove(this.pTotalPages)`）は通り、前提の「3 / 3 ページ・`txtPageNo` = 3・全 41 件」は通る。

### 8.2 流しの分け方と長さの見積もり

**1 ケースの時間**：38 回目の全件の流し（E2E 326 件・約 1 時間 35 分）から、1 ケース平均 17〜18 秒。**このケースは盤面が大きい**（受注 41〜61 件・窓の遷移が 3〜4 回・`HoldMs` 3.5 秒）ので、**通るケースは 30〜45 秒**と見積もる。値で落ちるケースは `Eventually` の上限（10 秒）が 1 回かかる（約 40〜55 秒）。時間切れで落ちる壊し方（窓が出ない・遷移しない）は Z13 だけ（30 秒かかるので 2 件に絞る）。ほかは値で落ちる。

| 流し | 内容 | ケース | 見積もり |
| --- | --- | --- | --- |
| **Green・Red の確かめ（段 2 の通常の流し）** | 足したテストのクラスごと（`--filter "FullyQualifiedName~<クラス>&Name~PG"` の `Name!~` で重ならないように分ける） | Screen（PG-1・2）4 件 → 約 2.5 分／Save（PG-3・4）4 件 → 約 2.5 分・Save（PG-9）2 件 → 約 1.5 分／Cancel（PG-5・6）4 件 → 約 2.5 分・Cancel（PG-10）2 件 → 約 1.5 分／Close（PG-7・8）4 件 → 約 3 分 | 6 回・計約 14 分 |
| Z1 | 20 ケースすべて。上の 6 つの分けと同じ | 20 | 6 回・計約 15 分 |
| Z2 + Z3（1 つの組み立て） | 一覧の起点は Z2、詳細の起点は Z3 で落ちる。**「前へ」の 10 ケースだけ**（着地で落ちるので「復帰」は同じ行で落ちる） | 10（`Category=Prev`。3 つの分け） | 3 回・計約 6 分 |
| Z4 + Z5（1 つの組み立て） | 詳細の起点は Z4、一覧の起点（PG-1・9）は Z5。PG-1・9 以外の一覧の起点は通る | 7（`Category=Prev`。詳細の起点 5 と PG-1・9 の 2）| 2 回・計約 4 分 |
| Z6a〜d（1 つの組み立て） | 起点・枝ごとに別の行で落ちる | 10（`Category=Prev`） | 3 回・計約 6 分 |
| Z7a | 「前へ」の 10 ケース | 10 | 3 回・計約 6 分 |
| Z7b + Z7c（1 つの組み立て） | 詳細の起点は Z7b、一覧の起点は Z7c。**「復帰」の 10 ケース** | 10（`Category=Return`） | 3 回・計約 7 分 |
| Z8a + Z8b（1 つの組み立て） | PG-9・10 の「前へ」だけ | 2 | 1 回・約 1.5 分 |
| Z9（B層・ホストも組む） | PG-7・8・9・10 の「前へ」 | 4 | 2 回・計約 3 分 |
| Z9b（B層・ホストも組む） | PG-9・10 の「前へ」 | 2 | 1 回・約 1.5 分 |
| Z10a + Z12a（1 つの組み立て） | 一覧の起点は Z10a（`txtPageNo`）、詳細の起点は Z12a（`lblTotalCount`）で落ちる。「前へ」の 10 ケース | 10（`Category=Prev`） | 3 回・計約 6 分 |
| Z10b | PG-1・2 の「前へ」 | 2 | 1 回・約 1.5 分 |
| Z12b | PG-1・2 の「前へ」 | 2 | 1 回・約 1.5 分 |
| Z10c | PG-1 の「復帰」 | 1 | 1 回・約 1 分 |
| Z12c | PG-1 の「復帰」 | 1 | 1 回・約 1 分 |
| Z11 | 一覧の起点の「復帰」 | 5（PG-1・3・5・9・10） | 2 回・計約 3 分 |
| Z13 | PG-2・PG-7 の「前へ」（時間切れの形。約 40 秒ずつ） | 2 | 1 回・約 2 分 |
| **合計** | 通常 6 回。壊す確かめは 16 の組み立て（Z1・Z2+3・Z4+5・Z6・Z7a・Z7b+c・Z8・Z9・Z9b・Z10a+12a・Z10b・Z12b・Z10c・Z12c・Z11・Z13）で 34 回の流し | — | 通常の流し約 14 分＋壊す確かめの流し約 69 分＝約 83 分（組み立て・戻しの組み直し 16 回を含めると約 115 分）。**長いので、段 2 は Z1・Z2+3・Z10a+12a・Z11・Z13・Z9 を先に流し、残りを分けて流す** |

- **1 回 2 分ほど**を超える分け（Close の 4 ケース約 3 分）は、`--filter` で PG-7 と PG-8 に分ける（2 ケース約 1.5 分ずつ）。**分けた回の件数の合計が `--list-tests` の全体と一致すること**、`Name~` は部分一致なので `PG1_` と `PG10_` が重ならない（`PG1_` に `_` を付ける）ことを、各回の `--list-tests --filter` で数えて確かめる。
- **組み直した exe がソースより新しいこと**、戻した後の組み直し（更新時刻を今にしてから）の `BUILD OK` とエラーの数を、流す前に毎回読む。

## 9. 目で見る確認（E2E で読めない所。`docs/plan/test3-testfirst-OrdTf-visual-check.md` に足す案。段 1 では足していない）

この回は新しい画面を作らない。E2E で読めない所は無い。**静的な一覧状態（`OrdTfState.PageNo`）が着地の直後に直っているか**は UI から読めない（遷移のたびに今のページで書き直す）が、「復帰」（手順 R）が、遷移して戻った一覧のページで確かめている。**目で見る確認は足さない**（作者の方針：E2E で読めるかを作りを選ぶ理由にしない。読めない所は、ここに書いて記録する）。

## 10. 段 2 の実測する項目（見込み。結果で、本仕様の期待・件数を直す）

- **M1** 4 クラスで 20 ケースが最初から通るか（通るなら壊す確かめ。落ちるなら作りが合っていない）。
- **M2** PG-9・10 の `Received` の増え方（+2 の見込み）。違えば表の件数を直す（`SW35` が +2 の見込みの根拠）。
- **M3** `[TestCase(…, Category = …)]` が `--filter "TestCategory=Prev"` で絞れる件数（10 件・10 件）。
- **M4** Red の段で、足した補助（`OpenLastPage`・`ExpectLanded`・`ExpectAfter`）が既存の画面で読む先が正しいこと：**既存のケースを使わず、PG-1 の削除の前の `OpenLastPage` が最終ページを読めること**（`lblPageInfo`・`txtPageNo`・`lblTotalCount`・行。窓は一覧のまま）と、**PG-2 の `ExpectListShown` の後で、一覧の同名の要素（`lblPageInfo` など）を読むこと**（一覧の要素名を詳細・ダイアログが持たないことは、既存の `SW17`・`SW18` が同じ読みをしているので足りる。段 2 で、取り違えが無いことを実測で確かめる）。
- **M5** `OpenDetail(ids[20])`（手順 R）が、一覧に出ている 2 ページ目の先頭行（足した受注より前の画面）で押せること。
- **M6** 「復帰」で足す 20 件の `NewOrdersSequence`（受注日 `2198/03/02`〜）が、K の一覧の先頭に来て、画面（再検索前）は 2 ページ目のままであること。
- 流しの前後に `scripts/db-counts.ps1`。始めと違えば止まって報告。**残ったテストのデータは消さずに報告**。

## 11. 段 1 の調べの記録

- 読んだもの：対象の仕様・共通の決まり・規約・38 回目の SW 仕様の表・40 回目の NP 仕様・`OrdTfShip*Tests`・補助・`OrdTfList.cs`/`OrdTfDetail.cs`/`OrdTfShip.cs`/`OrdTfState.cs`（入口と壊し方の場所の確認だけ。期待は読んでいない）・決定記録 111〜113・91・52・51・28・DEC-CMN-17・20。
- 仕様のクローンは `384b3d2`・`proxy/ord-management`（読むだけ。変更していない）。

## 12. 段 2 の結果（実装役。2026-12-20 17:02〜。作りは合っていた：20 ケースが最初から通った）

### 12.1 足したテストの最初の流し（組み立て：E2ETests の msbuild が終了コード 0・エラー 0。件数の前：受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21）

| 流し | 時刻 | 結果 |
| --- | --- | --- |
| Screen（PG1・PG2） | 17:05:13〜17:06:41 | 4/4 合格（1 分 19 秒） |
| Save（PG3・PG4） | 17:06:53〜17:08:43 | 4/4 合格（1 分 40 秒） |
| Save（PG9） | 17:08:54〜17:09:56 | 2/2 合格（52 秒）。`RowVersion` 2・`Received` +2 は見込みどおり（M2 確定） |
| Cancel（PG5・PG6） | 17:10:07〜17:11:45 | 4/4 合格（1 分 30 秒） |
| Cancel（PG10） | 17:11:56〜17:12:53 | 2/2 合格（48 秒） |
| Close（PG7） | 17:13:05〜17:14:14 | 2/2 合格（1 分） |
| Close（PG8） | 17:14:26〜17:15:30 | 2/2 合格（56 秒） |

件数の後：受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21（変わらない）。外の E2E・人が開いた exe・メモリ（空き約 8.3 GB）は、各回の前に確かめた（無し）。`--list-tests` の `TestCategory=Prev` が 10 件・`Return` が 10 件。

### 12.2 壊す確かめ（落ち方。壊した箇所は `WSClientWin_sample` と `Shared\` で、すべて戻した。「前へ」＝`Category=Prev`・「復帰」＝`Return`）

| # | 壊し方（実際の変更） | 流した範囲・時刻 | 落ち方（意図した行） |
| --- | --- | --- | --- |
| Z1 | `DoSearchRetained` の `ShowList` の後に `pPageNo = pageNo;` | 20 ケース・17:16:12〜17:28:44（5 回） | 20/20 が落ちた。「前へ」は `lblPageInfo` Expected `"1 / 2 ページ"` But was `"2 / 2 ページ"`、「復帰」は Expected `"2 / 3 ページ"` But was `"3 / 3 ページ"`（着地の確かめは通った） |
| Z2+Z3 | `DoShip` の再検索を `DoSearchRetained(1, prefix)`、起動の `pageNo = 1;` | 「前へ」10 件・17:29:21〜17:34:51（3 回） | 10/10 が落ちた。`lblPageInfo` Expected `"2 / 2 ページ"` But was `"1 / 2 ページ"`（着地） |
| Z4+Z5 | 詳細の `NotFound` 枝・再読み込みの枝の `Switch` の前に `HasList = false;`、`DoShip` の再検索の後に `ddlCustomer.SelectedIndex = 0;` | 「前へ」7 件（PG1・2・4・6・7・8・9）・17:35:20〜17:39:08（2 回） | 7/7 が落ちた。`ExpectCustomer`（`ddlCustomer`）Expected `"TfK…"` But was `<string.Empty>` |
| Z6a〜d | `DoShip` の `Done`・`NotFound` の知らせの足しを `if (false)`、詳細の `NotFound` の `Pending.Add` と再読み込みの枝の `foreach … Pending.Add(n)` をコメント | 「前へ」10 件・17:39:32〜17:45:11（3 回） | 10/10 が落ちた。`Messages()`：PG1〜6・9・10 は期待 1 要素・実際 0 要素、PG7・8 は期待 2 要素・実際 1 要素 |
| Z7a | 「前へ」の口が直前の知らせを `prefix` で持ち越す（`z7Last` を足した） | 「前へ」10 件・17:46:05〜17:52:18（3 回） | 10/10 が落ちた。「前へ」の後の `ExpectMessages()` 期待 0 要素・実際 1 要素（PG7・8 は 2 要素） |
| Z7b+Z7c | `TakePending` が `Pending` を空にしない／`SaveState` が今の知らせを `Pending` に足す | 「復帰」10 件・17:52:46〜17:59:28（3 回） | 10/10 が落ちた。「復帰」の最後の `ExpectMessages()` 期待 0 要素・実際 1〜4 要素（両方が効いたので要素が重なった） |
| Z8a+Z8b（確定側の B層呼び出しを省く＋再検索を 2 回） | `DoSave` の `CallBusiness` を `new OrdTfReturnValue()`、`DoShip` の `Done` 枝で再検索を 2 回 | PG9・PG10 の「前へ」・18:00:39〜18:01:31 | PG9：`ExpectDb` の `ShippedDate` Expected `2198-05-01` But was `null`。PG10：`Received` Expected 7 But was 8 |
| Z8a+Z8b（取消側） | `DoCancel` の `CallBusiness` を省く＋再検索を 2 回 | 同上・18:01:50〜18:02:40 | PG10：`ShippedDate` Expected `null` But was `2198-04-05`。PG9：`Received` Expected 14 But was 15 |
| Z9（B層。`Shared\Business\OrdTfBusiness.cs`） | `DecreaseStock` の呼び出しと取消の在庫戻しのループを省く。ホスト（`ASPNETWebService`）を組み直した | PG7〜10 の「前へ」・18:03:57〜18:06:03（2 回） | P の在庫 PG7 Expected 9 But was 10、PG8 Expected 11 But was 10、PG9 Expected 9 But was 10、PG10 Expected 11 But was 10 |
| Z9b（B層） | 確定・取消の更新の後に `UPDATE Orders SET RowVersion = RowVersion - 1` | PG9・10 の「前へ」・18:06:31〜18:07:24 | `ExpectDb` の `RowVersion` Expected 2 But was 1（`ShippedDate` は通った） |
| Z10a+Z12a | 一覧の起点で再検索後に `txtPageNo` を要求したページ（3）にする／起動の後に `lblTotalCount` を +1 | 「前へ」10 件・18:07:51〜18:13:28（3 回） | 一覧の起点：`txtPageNo` Expected `"2"` But was `"3"`。詳細の起点：`lblTotalCount` Expected `"全 40 件"` But was `"全 41 件"`（`lblPageInfo` は通った） |
| Z10b | `UOC_btnPagePrev_Click` の中で `DoMove` の後に `txtPageNo` を移動前に書き戻す | PG1・PG2 の「前へ」・18:13:45〜18:14:46 | `txtPageNo` Expected `"1"` But was `"2"`（`OpenLastPage` の前提と着地は通った） |
| Z12b | 同じ口で `DoMove` の後に `lblTotalCount` を +1 | 同上・18:15:03〜18:16:06 | `lblTotalCount` Expected `"全 40 件"` But was `"全 41 件"` |
| Z10c | 起動の後に `txtPageNo = "1"` | PG1 の「復帰」・18:16:24〜18:17:04 | `txtPageNo` Expected `"2"` But was `"1"` |
| Z12c | 起動の後に `lblTotalCount` を +1 | PG1 の「復帰」・18:17:19〜18:17:57 | `lblTotalCount` Expected `"全 60 件"` But was `"全 61 件"` |
| Z11 | `RestoreState` の `SelectByValue(ddlCustomer, …)` をコメント | 一覧の起点の「復帰」5 件・18:18:14〜18:21:27（2 回） | 5/5 が落ちた。手順 R の `ExpectCustomer` Expected `"TfK…"` But was `<string.Empty>`（着地は通った） |
| Z13 | 詳細の `NotFound` 枝と再読み込みの枝の `Switch` をコメント | PG2・PG7 の「前へ」・18:21:45〜18:23:33 | 2/2 が落ちた。`ExpectListShown`「復帰しない：OrdTfList の窓が出ない」（時間切れの形。PG7 56 秒・PG2 43 秒） |

**落とせなかった壊し方：なし**（Z1〜Z13 のすべてで、足した期待が意図した行で落ちた）。**受け身の期待として記録**（テスト仕様 8.1 のとおり。段 2 で壊す確かめはしていない）：PG-7・8 の `Responded` の待ちと `Completed` の不変、`ExpectLanded` の「ダイアログが残っていない」、`ExpectRows` の行の中身、PG-1〜PG-6 の P の在庫 10（`DeleteOrder` が明細ごと消すので、どの作りでも通る）。
**8.2 章の見積もりと違った所**：PG9・PG10 は 1 回にまとめた（4 件・約 2 分）。Z8 は確定側・取消側の 2 つの組み立てに分けた（どちらも PG9・PG10 の「前へ」の 2 件）。Z4+Z5 は 7 件を 2 回にした（4 件と 3 件）。

### 12.3 戻した後の流し（アプリの側を戻し、ホスト `ASPNETWebService` とクライアントを組み直した後。組み直しは終了コード 0）

アプリの側（`WSClientWin_sample`・`Shared\`・`WSServer_sample`・`ASPNETWebService`）に差分が無いことを確かめた（`git diff` が空。壊す前に退避した `OrdTfList.cs`・`OrdTfDetail.cs`・`OrdTfState.cs`・`OrdTfShip.cs`・`OrdTfBusiness.cs` の MD5 と一致）。

| 流し | 時刻 | 結果 |
| --- | --- | --- |
| PG1・PG2 | 18:24:52〜18:26:14 | 4/4 合格 |
| PG3・PG4 | 18:26:22〜18:28:08 | 4/4 合格 |
| PG9・PG10 | 18:28:15〜18:30:00 | 4/4 合格 |
| PG5・PG6 | 18:30:07〜18:31:45 | 4/4 合格 |
| PG7・PG8 | 18:31:53〜18:33:53 | 4/4 合格（計 20/20） |
| 既存 Screen（SW0*） | 18:34:33〜18:36:03 | 5/5 合格 |
| 既存 Screen（SW1*） | 18:36:11〜18:38:40 | 10/10 合格 |
| 既存 Save（SW2*） | 18:38:49〜18:43:14 | 15/15 合格 |
| 既存 Save（SW3*） | 18:43:26〜18:46:26 | 10/10 合格 |
| 既存 Cancel | 18:46:40〜18:48:36 | 7/7 合格 |
| 既存 Close（SW4*） | 18:48:45〜18:49:57 | 4/4 合格 |
| 既存 Close（SW50〜54） | 18:50:05〜18:51:38 | 5/5 合格 |
| 既存 Close（SW55〜59） | 18:51:49〜18:55:23 | 11/11 合格 |
| 既存 Close（SW6*） | 18:55:33〜18:59:29 | 13/13 合格 |

既存 4 クラスは 15 + 25 + 7 + 33 = 80 件で、`--list-tests` の件数（`Name!~PG`）と一致。**既存のケース（SW50・SW54 を含む）は 1 行も変えていない**。件数の後：受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21（変わらない）。揺れは無かった（外の E2E・デスクトップ操作との重なりも無し。各回の前に外のプロセスと物理メモリを確かめ、すべて無し・約 8.2〜8.5 GB）。
