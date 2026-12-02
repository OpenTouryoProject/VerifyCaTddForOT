# テスト仕様（差分）：受注一覧の 11 回目の決定への追随・ケース 3 OrdTfListCmn15（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@40d235c（ブランチ proxy/ord-management。ケース 3 の前の回〔OrdTfListCase13〕が起こした e88277a からの差分は、`LLD/Decisions/Common.md` の `DEC-CMN-14`・`DEC-CMN-15` の追加と、`DEC-CMN-13`・`DEC-ORD-*` の「出どころ」の列の書き換え（要レビューを解いた記述。内容の決定は変わらない）、`LLD/Decisions.md` の件数、実装の記録 `LLD/ImplementationNotes*` の更新だけ〔`git diff --stat e88277a 40d235c`（5 ファイル）と、`LLD/Decisions/Orders.md`・`Common.md` の削除行を見て確かめた。本文 `HLD`・`LLD/EventSpec`・`LLD/UI_ElementsAndEventList`・`LLD/TableSchema` は変わっていない〕。**実装の記録はテストの根拠にしない**（読んでいない）。本文と決定記録を合わせて読んだ。食い違うときは決定記録が正）
規約：`docs/spec/cmn-framework.md` の「画面共通」「Web Forms」（VerifyCaTddForOT の作業ツリー。二重送信の防止：構成 `FxDoubleTransmissionCheck` を on にする〔`WebForms_Sample\WebForms_Sample\app.config` で `on` を確かめた〕。基底クラスがフォームの onSubmit に `return Fx_OnSubmit();` を付ける。script の検証で止めるときは検証の後に呼び、止めたときは呼ばない。前の回〔OrdTfListCase13〕と同じ。`FxScreenTransitionMode` は `off` で、画面遷移の検査〔`FxScreenTransitionCheck`〕は効かない）。`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfListCmn15.md`、`docs/plan/cmn-testfirst.md`
前の回のテスト仕様：[受注一覧の最新の仕様への追随・ケース 3](./test3-testfirst-OrdTfListCase13-webforms-tests.md)（承認・実装済み。**この文書はその差分**で、書いていないケースは変えない）。形の参考：ケース 1 の [N-8](./test3-testfirst-OrdTfListCmn15-mvc-tests.md)（0 件で空・整数でない値の Enter。**ケース 3 の画面（`OrdTf.aspx`・`.aspx.cs`）と E2E で確かめて起こした**）と、ケース 2 の [N-8](./test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md)、ケース 3 の S-5（送信を止める script）（**形の参考だけ。期待は決定記録と規約から起こした。写したところは、このケースの表と 1 件ずつ突き合わせた**）。決定のレポート：[test3-testfirst-OrdTfListCmn15-decisions.md](./test3-testfirst-OrdTfListCmn15-decisions.md)（司令役が書く）

対象：`SC-ORD-01`（受注一覧）の、**0 件の一覧で、ページ番号の入力欄に空・整数でない値を入れて Enter を押したとき**（`DEC-CMN-15`）。**新しい画面は作らない。前の回までのテストの期待は変えない（足すだけ）。**
範囲外：ケース 1・2、ケース 3 に無い画面（詳細・編集・出荷・帳票）、B層・SQL の変更、マスタページ（`footerScreen.master`）・共通の JS・CSS、メッセージの文言の変更。

> **この回の根拠の ID**：`DEC-CMN-15`（0 件で空・整数でない値を Enter しても、0 件の知らせ〔情報 1 行〕・総件数「全 0 件」・ページ情報「1 / 1 ページ」・入力欄 1。`DEC-CMN-08` の「メッセージは出さない」は入力の誤りへのメッセージのことで、一覧の状態の知らせは消さない）、`DEC-CMN-13`（ページが 1 つ以下でも入力欄は活性。0 件で Enter したら 0 件の知らせ）、`DEC-CMN-08`（空・整数でない値は移らず、入力欄を今のページ番号に戻す）、`DEC-ORD-02`・`DEC-ORD-17`（0 件の知らせの理由）。送信を止めたときに処理中ダイアログを残さない決まりは、規約「画面共通」（送信を止める script の検証は Fx_OnSubmit より先、止めたときは呼ばない）と、規約「Web Forms」の二重送信の防止（根拠の列に「規約：Web Forms の二重送信の防止」と書く）、E2E のスキルの `references/submit-guard.md` の「確かめること」1。
> **決まっていること（テストの前提）**：0 件の一覧（K を選んで検索し、0 件の知らせが 1 行出ている状態）で、`#pageNo` に空・`abc` を入れて Enter を押すと、移らず（一覧は 0 行のまま）、`#pageNo` は今のページ番号 1 に戻り、共通メッセージ領域は 0 件の知らせ（情報 1 行。**エラーの行は無い**）、`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」。処理中ダイアログ（`#AjaxProgressDialog`）・マスク（`.dialog-mask`）は残らない。
> **ケース 3 の今の作り（期待にしない）**：10 回目に、空・整数でない値を画面の script で止める作りにした（`OrdTf.aspx` の `cphFooterScripts` の `#pageNo` の keydown。止めるときは `Fx_OnSubmit` を呼ばず、`#pageNo` を `data-current` に戻す）。0 件のときも同じ script が止めるので、ポストバックが無く、前の応答の 0 件の知らせ（コードビハインドが `#messageArea` の `InnerHtml` に出した行）は DOM に残っている見込み。サーバ側は `UOC_btnPageGo_Click` → `MovePage(…, true)` → `ShowList`（0 件のとき `AddMessage(false, MsgNone)`）。**画面の script で止めるか、サーバが同じ画面を返すかは、テストが見ない**（どちらの作りでも通る期待。前の回の S-5 と同じ）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` に足す）。P層の直し（`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs`）は、段 2 のあとで足したケースが落ちたときだけ（見込みでは直さない。1 章）。B層・SQL・`Shared\` は変えない。
- テストのプロジェクト・アプリの起動・ログイン・ブラウザ・日付の範囲（E2E 2198 年）・並行実行は、前の回のとおり（新しいプロジェクトは作らない）。補助も前の回のもの（`GoPageAsync`・`OpenAndSearchAsync`・`ExpectListAsync`・`SubmitGuard.ExpectNoProgressDialogAsync`・`MessageRows`・`SelectAsync`・`SearchAsync`。ケース 3 の E2E にあることを確かめた）を使い、**足さない**。
- **テストのデータは、テストが自分で作って消す。** `TestData`（`NewCustomer`・`NewOrdersSequence`）と後始末 `CleanUp`。既存の行は書き換えない。始めと終わりに 受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけなので、トレーラー `Expectation-Change:` は要らない。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgNone` =「該当するデータがありません。」（`EV-ORD-101` 手順 7）。
- 段 1 の確かめで、Northwind2 が始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫合計 3119・未出荷 21・受注 ID の最大 11077）であることを確かめた（SQL Server のコンテナ `localservicesondocker-sqlserver-1`）。

## 1. テストが固定する契約

**前の回に足した画面の id・class・補助から変えない。足すものは無い**（0 件でも `#pageNo` は活性で、`value` は `1`、`#messageArea` の行は `MessageRows` で見る。いずれも前の回の 1.1 のとおり）。実装の決定は無い。

## 2. 前の回のケースの変更（期待値の変更）

**無い。** 前の回までの E2E のうち、ページ番号の空・整数でない値の Enter を確かめるのは P-4・S-5（どちらも 2 ページ以上の一覧）と N-6（0 件で範囲外の整数 `5` の Enter）で、0 件で空・整数でない値を Enter する場面は確かめていない（足すだけ）。1 件ずつ見て確かめた。

## 3. 洗い出しと、新しいケース

### 3.1 `DEC-CMN-15`（と `DEC-CMN-14`）の洗い出し

前の回の仕様の版（e88277a）より後に足された決定は、`DEC-CMN-14`・`DEC-CMN-15` の 2 件（`DEC-ORD-*` は出どころの列の書き換えだけで、決定は変わっていない）。

| 決定 | 当たるか | 扱い |
| --- | --- | --- |
| `DEC-CMN-15`（0 件で空・整数でない値の Enter） | **当たる** | 3.2 の N-8 |
| `DEC-CMN-14`（日付の入力途中の値で項目単位の違反が出た後、次の操作の後のその日付欄の値は定めない） | 当たる（**定めない**） | 期待にしない（ケースを作らない）。**ケース 3 は日付が `asp:TextBox`（`TextMode` を指定せず `type="text"`。ブラウザが入力途中の値を空にする扱いが無い）なので、入力途中の値の場面自体が無い**（前の回の W-8・P-6・N-3 は `abc` などの文字を送る）。次の操作の後に前のエラーの文言が無いこと・一覧が保持した直前の条件で動くことは、前の回の N-3・P-6・W-8 が確かめている |

### 3.2 0 件の知らせのケース（E2E。`OrdTfScreenTests`）

共通の前提：`[SetUp]` でログイン。操作の前に、`#pageNo` が在ることを `Expect` で確かめる（`GoPageAsync` が見えることを待つ）。入力は `page.FillAsync("#pageNo", 値)` の後に `page.PressAsync("#pageNo", "Enter")`（`GoPageAsync`）。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| N-8 `ページ番号_0件で空と整数でない値をEnterしても該当なしの知らせを出す`（TestCase：`abc`／空） | DEC-CMN-15（0 件の知らせは残る。入力欄は 1 に戻る）, DEC-CMN-13, DEC-CMN-08（空・整数でない値は移らず、入力欄を今のページ番号に戻す。メッセージは出さない＝入力の誤りへのメッセージ）, DEC-ORD-02, 規約：画面共通（送信を止める script の検証は Fx_OnSubmit より先、止めたときは呼ばない）, 規約：Web Forms の二重送信の防止（`FxDoubleTransmissionCheck` on。止めたときは呼ばない）, `references/submit-guard.md` の「確かめること」1・2（2：止めた後の次の操作が送られる）, EV-ORD-101 手順 7（0 件の知らせ。L の検索の後は知らせが無い）, DEC-ORD-17（0 件の知らせの理由） | 受注の無い顧客 K。受注が 1 件ある顧客 L（その後の操作のため。顧客は `#CustomerID` から選ぶ） | K で検索（0 件）→ `#messageArea` が 0 件の知らせの 1 行であることを確かめる → `#pageNo` に各値を入れて Enter → `#pageNo` = 1 に変わるのを待つ → `ExpectNoProgressDialogAsync`（2000 ms を過ぎた後まで見る。固定の待ち 1 回。前の回の S-5 と同じ形）→ 続けて、`#CustomerID` を L に変えて検索する | Enter の後：`#messageArea` は行が 1 件：情報 `MsgNone` だけ（`MessageRows.ExpectRowsAsync(…, MessageRows.InfoRow(MsgNone))`。エラーの行は無い。**表示されていること**を確かめる。「無い」だけでは足りない）。`#totalCount` = 「全 0 件」・`#pageInfo` = 「1 / 1 ページ」・一覧は 0 行・**`#pageNo` = 1**（`abc`／空から 1 に変わるのを待つ。何もしない作りだと `abc`／空が残って落ちる）。`ExpectNoProgressDialogAsync`：処理中ダイアログ（`#AjaxProgressDialog`）とマスク（`.dialog-mask`）が 0 件。**その後の操作**：L の検索が送られ、一覧が 1 行（L の受注）・`#totalCount` = 「全 1 件」・`#messageArea` は行が 0 件（送信済みの印が残っていない。止める検証より先に `Fx_OnSubmit` が動くと、止めた後にダイアログが残り、検索も送られない）。**画面の script で止めるか、サーバが同じ画面を返すかは、テストが見ない** |

- メソッドは 1、テストケースは 2（`abc`・空）。
- 前の回の S-5（2 ページ以上の一覧で空・`abc`）と形を揃えた（処理中ダイアログが出ないこと・その後の操作が送れること）。**表との突き合わせ**：S-5 は一覧の行数・`#pageInfo`・`#pageNo`・`#messageArea` が行 0 件を見るが、N-8 は 0 件なので、`#messageArea` は**行 1 件（0 件の知らせ）を見る**（S-5 の `ExpectNoRowsAsync` を写さない）。S-5 の「その後の操作」は次へ（0 件では非活性）なので、検索に替えた（L の 1 行は 0 件の知らせの状態と区別できる）。
- 「0 件の知らせは残る」は、`MessageRows.ExpectRowsAsync` で**表示されていること**まで見る（`ToBeEnabledAsync` のような「非表示でも通る」確かめにしない）。

## 4. 期待値の変更の一覧（コミットのトレーラー用）

- 変える：**無い**（2 章）。
- 足す（期待値の変更ではない）：N-8（メソッド 1・テストケース 2）。

## 5. 段 2 で失敗する見込み（Red の確かめ方）

落ちるか通るかは見込みで書かず、HEAD の実装で流して確かめる（落ち方の例を報告に書く）。

- **見込み：N-8 の 2 件は最初から通る**（`OrdTf.aspx` の `#pageNo` の keydown が、0 件のときも空・整数でない値を止め〔`go.click()` を呼ばず〕、`#pageNo` を `data-current`〔0 件のときは 1〕に戻すだけで、`#messageArea` を触らず、ポストバックも無いため。前の応答の 0 件の知らせが DOM に残る）。**何も確かめていないことにならないよう、段 2 で実装を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す**（`TESTING.md` 4 の 3。壊した箇所・落ちたケース・落ち方の例〔`But was:` など実際の値〕・戻した後の全件の結果を、段 2 の報告に書く。戻したファイルの更新時刻を今にしてから流す）。

| 壊し方（一時的。`OrdTf.aspx` の `cphFooterScripts` の `#pageNo` の keydown） | 落ちるはずのケース |
| --- | --- |
| 止めるとき、`#messageArea` の中身を空にする（`document.getElementById('messageArea').innerHTML = ''`） | N-8（2 件。`#messageArea` の行の数。期待 1／実際 0） |
| 止めるとき、`#pageNo` を `data-current` に戻さない（`box.value = …` を外す） | N-8（2 件。`Expected value: '1' / But was: 'abc'`／空は `But was: ''`） |
| 止めるとき、`Fx_OnSubmit()` を先に呼ぶ（送信済みの印と処理中ダイアログが残る） | N-8（2 件。`#AjaxProgressDialog` が 1 件、または L の検索が送られない） |
| 止めずに送る（`go.click()` まで進める）。サーバが同じ画面を返す作りのまま | **通る見込み**（サーバの `UOC_btnPageGo_Click`→`MovePage(…, true)` は `ParsePageInput` の結果で保持した条件の検索をやり直し、`ShowList` が 0 件の知らせを作り直す）。どちらの作りでも通る期待なので、落とすケースは無い。通ったときは「見ていない」ではなく、設計の自由度である旨を報告に書く |
| 止めずに送る作り（`go.click()`）に、`OrdTf.aspx.cs` の `MovePage` の `ShowList` の後で `if (fromInput) this.ClearMessages();` を足す（Web を MSBuild で組み直す） | N-8（2 件。`MessageRows` の `行の数が違う（期待 1／実際 0）`） |

- **N-8 は 0 件の知らせの有無を見るので、サーバが同じ画面を返す作りでも、`MovePage` が 0 件の知らせを消す壊し方なら落ちる**（`MovePage` の `ShowList` の後に、`fromInput` のとき `ClearMessages()` を呼ぶ。0 件の知らせ〔`AddMessage(false, MsgNone)`〕が消える）。止めずに送る作りを一時的に当てて確かめる必要があれば、段 2 の報告に書く（前項の「止めずに送る」と組で 1 度だけ）。
- **段 4 の後（Green）**：N-8 が最初から通るなら、段 4 の実装は無い（作りを変えない）。壊す確かめは、上の表のとおり段 2 で行う。


## 6. 段 2 の結果（実測。ケース 3 の画面で流した値）

- **N-8 の 2 件（abc／空）は、HEAD の実装で最初から通った**（`dotnet test --filter` で 2 件合格。見込みどおり）。何も確かめていないことにならないよう、`OrdTf.aspx` の `#pageNo` の keydown の止める分岐を 1 か所ずつ一時的に壊して流し、戻した（WebForms_Sample。MSBuild `-nr:false` で E2E と Web を組み、`dotnet test --no-build`。`.aspx` は実行時にコンパイルされるので、`.aspx` の壊しは組み直さない。壊した直後は先に別のテスト 1 件で温めてから流した）。

| 壊した箇所 | 落ちたケース・落ち方の例（実際の値） | 結果 |
| --- | --- | --- |
| B1：止めるとき `document.getElementById('messageArea').innerHTML = ''` を足す | N-8 の 2 件：`行の数が違う（期待 1：Info:該当するデータがありません。／実際 0：[]）`（`MessageRows.cs:89`） | 落ちた |
| B2：止めるとき `box.value = box.getAttribute('data-current');` を外す | N-8 の 2 件：`abc` は `Locator expected to have value '1' / But was: 'abc'`、空は `But was: ''` | 落ちた |
| B3：止めるとき `Fx_OnSubmit();` を先に呼ぶ | N-8 の 2 件：`Expect "ToHaveCountAsync" Locator("#AjaxProgressDialog")` が `Locator expected to have count '0' / But was: '1'`（`unexpected value "1"`） | 落ちた |
| B4：止めずに `go.click()` へ進める（サーバが同じ画面を返す） | N-8 の 2 件とも合格 | 通った（見込みどおり。どちらの作りでも通る期待） |
| B5：B4 に加えて、`OrdTf.aspx.cs` の `MovePage` の `ShowList` の後に `if (fromInput) this.ClearMessages();`（Web を組み直した） | N-8 の 2 件：`行の数が違う（期待 1：Info:該当するデータがありません。／実際 0：[]）` | 落ちた（サーバが 0 件の知らせを消す作りも検出する） |

- **戻した後**：`OrdTf.aspx`・`OrdTf.aspx.cs` を退避の写しから戻し、更新時刻を今にし、`WebForms_Sample.csproj` を組み直した。`git status` で変更が `WebForms_Sample.E2ETests\OrdTfScreenTests.cs` だけであること（実装のファイルに差分が無いこと）を確かめた。
- **全件**：`WebForms_Sample.E2ETests`（クラスは `OrdTfScreenTests` の 1 つ。`dotnet test WebForms_Sample.E2ETests.csproj --no-build`）は 81 件合格・失敗 0（5 分 7 秒。79 + 2）。Northwind2 の件数は、流す前も後も始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫合計 3119・未出荷 21・受注 ID の最大 11077）。
