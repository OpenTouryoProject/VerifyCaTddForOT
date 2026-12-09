# テスト仕様：受注管理の残りを作り終える・ケース 2 OrdTfComplete（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@529ce4d（ブランチ proxy/ord-management。`DEC-CMN-16`・`DEC-CMN-17` を含む）。起こしたのは `LLD/EventSpec/Orders.md` の `EV-ORD-103`・`EV-ORD-206`・`EV-ORD-101`・`EV-ORD-102`・`EV-ORD-501`（手順 7）・`EV-ORD-502`・`EV-ORD-503`、`LLD/UI_ElementsAndEventList/Orders.md` の `SC-ORD-01-B02`、`LLD/Decisions/Orders.md` の `DEC-ORD-03`・`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-22`・`DEC-ORD-97`、`LLD/Decisions/Common.md` の `DEC-CMN-10`・`DEC-CMN-12`・`DEC-CMN-14`・`DEC-CMN-16`・`DEC-CMN-17`。本文と決定記録を合わせて読んだ。食い違いは見つけていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」「MVC」（VerifyCaTddForOT@e2e3050。このファイルの最後の変更）・[cmn-testfirst.md](./cmn-testfirst.md)、スキル `opentouryo-layer-p-mvc` の多重クリックの抑止。
対象の仕様：[OrdTfComplete](./test3-testfirst-OrdTfComplete.md)（**このケースは A と C**。B はケース 1 の回で 3 ケース共通の B 層に作った〔`Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`〕ので、このケースでは作らない・テストしない）。決定のレポート：[test3-testfirst-OrdTfComplete-decisions.md](./test3-testfirst-OrdTfComplete-decisions.md)（司令役が書く）。
前の回のテスト仕様：[OrdTfComplete（ケース1）](./test3-testfirst-OrdTfComplete-mvc-tests.md)・[OrdTfComplete（ケース3）](./test3-testfirst-OrdTfComplete-webforms-tests.md)（どちらも承認・実装済み。**期待の形の参考**。**この文書はその差分**で、書いていないケースは変えない）、ケース 2 の既存のテスト仕様：[受注一覧](./test3-testfirst-OrdTf-mvc-core-tests.md)・[一覧の 10 回目の決定への追随](./test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessages-mvc-core-tests.md)・[帳票](./test3-testfirst-OrdTfReport-mvc-core-tests.md)。C の写し元：[ケース 1 の帳票のテスト仕様（RC-17）](./test3-testfirst-OrdTfReportCase13-mvc-tests.md)。**期待は仕様から起こし、ケース 1・3 から写したところは、このケースの作り（1 章）・既存のテスト（`MVC_Sample_Core\MVC_Sample.E2ETests\`）と 1 件ずつ突き合わせた**（突き合わせて変えた点は 2 章の表の下にまとめた）。

対象：
- A：`SC-ORD-01-B02`（条件クリア）と `EV-ORD-103`（受注一覧。E2E。8 メソッド・11 ケース）。
- C：`EV-ORD-503`（印刷）の、帳票種別を切り替えた後の表示内容での印刷（ケース 1 の RC-17 に当たる。E2E。1 メソッド・1 ケース）。

範囲外：ケース 1・3、B（ケース 1 で済み）、一覧の条件検索の SQL（`OrdTfSearch.xml`・`OrdTfCount.xml`）、`_Layout.cshtml`・共通の JS・CSS、`Report.cshtml` の直し（C は期待を足すだけ）、Windows Forms。

> **この回の根拠の ID**：`EV-ORD-103`（手順 1〜3）、`SC-ORD-01-B02`（表示名「条件クリア」・配置「検索条件領域」・活性「常時」）、`SC-ORD-01-I01`〜`I08`、`EV-ORD-102`（手順 2 以降・手順 3 の並べ替えの維持・手順 5 の条件の保持）、`EV-ORD-101`（手順 7 の 0 件の知らせ）、`EV-ORD-104`（保持された条件でのページ移動）、`EV-ORD-106`・`EV-ORD-206`（詳細へ行って戻る）、`DEC-ORD-04`・`DEC-ORD-19`・`DEC-ORD-03`、`DEC-CMN-10`（検証エラーと 0 件の知らせは両方出る）、`DEC-CMN-12` の理由（0 件の知らせは操作ごとに当たり直す）、`DEC-CMN-16`（前の検索のエラーを、条件クリアの後に残さない）、`DEC-CMN-17`（一覧へ戻ったときに出ている操作の結果の知らせを、一覧での次の操作の後に残さない）、`DEC-ORD-22`、`EV-ORD-203`（手順 6）、`DEC-CMN-04`・`DEC-CMN-05`（違反の表示先）、`DEC-ORD-09`（`MsgFormat`）、`VAL-DATE`、規約「画面共通」（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う。日付の入力項目：入力途中の値の送信を止めるのは、値を反映・保存する送信だけで、入力を捨てる送信は止めない）、スキル `opentouryo-layer-p-mvc` の多重クリックの抑止。C は `EV-ORD-503`（入力：現在の表示内容。手順 1：種別・印刷・戻る・ヘッダ・メニューを印刷対象から除く）、`EV-ORD-501` 手順 7、`EV-ORD-502` 手順 2、`SC-ORD-05-I07`・`I08`・`I14`、`DEC-ORD-97`。
> **決まっていること（テストの前提。ケース 1・3 と同じ）**：
> - `EV-ORD-103`：`I01`〜`I04` を未指定に、`I05` を「すべて」に戻す。並べ替えを既定（受注日の降順、同日は受注 ID の降順）に、ページを 1 に戻す。`EV-ORD-102` の手順 2 以降を条件なしで実行する（検証は無い）。
> - `SC-ORD-01-B02`：表示名「条件クリア」、配置「検索条件領域」、活性「常時」。規約により、メインボタン（フッタの 5 つ）に含めない。
> - 一覧状態（条件・並べ替え・ページ）は、一覧の操作のたびに Session（`OrdTfListState`）に保持され、詳細から戻ったとき（`/OrdTf/Back`）に復元される（`EV-ORD-206`・`DEC-ORD-19`）。クリアは、その一覧状態も「条件なし・既定の並び・1 ページ目」にする（対象の仕様）。
> - `DEC-CMN-16`：クリアの応答では、共通メッセージ領域にも項目の直下にも前の検索のエラーを出さない。0 件なら `EV-ORD-101` 手順 7 のとおり 0 件の知らせ。
> - `DEC-CMN-17`：一覧へ戻ったときの知らせ（削除の完了など）は、一覧での次の操作の応答に出さない。**この回は条件クリアだけを期待にする**（検索・ページ移動・ページ番号の入力・並べ替えでの消え方は、新しい期待として足さない）。
> - ボタンの id は `btnClear`（対象の仕様「名前（固定）」）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**。A の CL-1〜CL-4・CL-6・CL-7 は `OrdTfScreenTests`、**CL-5・CL-8 は詳細へ行って戻る操作の部品（`ClickOrderIdAsync`・`ExpectPageAsync`・`OpenFirstOfTwoAsync`・確認ダイアログの承認）がある `OrdTfDetailScreenTests`** に足す。C は `OrdTfReportScreenTests` に足す（すべて `MVC_Sample_Core\MVC_Sample.E2ETests\`）。P層の直し（`Controllers\OrdTfController.cs`・`Views\OrdTf\Index.cshtml`）は段 4。B層・SQL・`Shared\`・`Report.cshtml`・`_Layout.cshtml` は変えない。**この段（段 1）ではテストのコードも実装も書かない。**
- 既存の補助（`Loc`・`Rows`・`Cell`・`SelectAsync`・`FillAsync`・`ClickAsync`・`OpenAsync`・`SearchAsync`・`SortAsync`・`ExpectListAsync`・`Range`・`FillFiveDigitYearAsync`〔`OrdTfScreenTests` の中〕・`DateInput.TypePartialAsync`・`MessageRows`〔`ExpectRowsAsync`・`ExpectNoRowsAsync`・`InfoRow`・`ErrorRow`〕・`SubmitGuard`・`TestData`・`Start2198`）を使う。新しい補助のファイルは足さず、足す補助は各クラスの非公開メソッドにする。テストのプロジェクト・アプリの起動（`dotnet run`。ビューは起動のたびにビルドされる）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・逐次実行・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は前の回のとおり。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる（始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。**在庫の合計と未出荷が始めと同じか**を必ず見る。
- **この段の確かめ**（2026-12-09 16:03 に、読むだけで行った）：`scripts/db-counts.ps1` の値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）で始めの値どおり。テストは流していない。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgNone` =「該当するデータがありません。」（`EV-ORD-101` 手順 7）、`MsgFormat` =「受注日は yyyy/MM/dd の形式で指定してください。」（`DEC-ORD-09`）、`MsgRelation` =「受注日の開始は終了以前を指定してください。」（`OrdTfScreenTests` の定数のとおり）。削除の完了は「受注 ID nnn を削除しました。」（情報。`DEC-ORD-22`）。
- **設定（実物を読んだ）**：`MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml` のフォーム `OrdTfForm` は `novalidate`。二重送信の防止（`Fx_OnSubmit`）は、フォームの `onsubmit` 属性ではなく、画面の script の `submit` ハンドラが呼ぶ（検索〔`#btnMain1`・`#btnSearchImplicit`〕だけ送信の前に日付を検証し、**それ以外の送信元は検証せずに `Fx_OnSubmit()` を呼び、false なら `preventDefault`**）。ページ移動・並べ替えのボタンは `formnovalidate`（jQuery Validation に止めさせない。10 回目〜の直し）。日付の入力欄は `type="date"`（値は `yyyy-MM-dd`）。`#footer-buttons` は `_Layout.cshtml` が持つ。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 画面の id・class（P層。受注一覧）

前の回の表への**追加**（既存の指定は変えない）。ケース 1 の 1.1 との違いを太字にした。

| 対象 | 指定 |
| --- | --- |
| 条件クリアのボタン | `<button type="submit" id="btnClear" form="OrdTfForm" formaction="…/OrdTf/Clear" formnovalidate>条件クリア</button>`（アクセシブル名が「条件クリア」。常時活性。`/OrdTf/Clear` は POST・`[ValidateAntiForgeryToken]`。状態を変える要求の CSRF 対策。`QUALITY.md` 4 節）。**`formnovalidate` を付ける**（ページ移動・並べ替えと同じ。付けないと、日付の入力途中の値・5 桁の年が残っている状態でクリアが止められうる。CL-4）。**フッタ部のメインボタンにしない**（`#footer-buttons` の中に置かない。`#btnMain1`〜`#btnMain5` の 5 つは変えない） |
| 検索条件の領域 | `<div id="searchArea">` が、条件の 5 つの入力（`#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo`・`#ShippedStatus`）と `#btnClear` を含む。**検索結果（`#orderList`・`#totalCount`・`#pageInfo`・`#pageNo`）は含まない**。領域の見た目・並びは実装に任せる（仕様の「検索条件領域」を、テストが確かめられる形にした） |
| 暗黙の送信（実装の決定。テストは確かめない） | 入力欄で Enter を押したときの暗黙の送信は、今は文書の順で最初の submit である見えない「検索」ボタン（`#btnSearchImplicit`）が受ける。**`#btnClear` はそのボタンより後ろに置く**（前に置くと、Enter が条件クリアになる） |
| 二重送信の防止（**ケース 1 と違う**） | `#btnClear` の送信も、画面の script の `submit` ハンドラの「検索以外の送信」の枝（`Fx_OnSubmit()` を呼び、false なら `preventDefault`）を通す。**`#btnClear` を検索の検証の対象（`btnMain1`・`btnSearchImplicit` の判定）に入れない。フォームに `onsubmit` を足さない・`form.submit()` を直接呼ばない** |
| クリアの動き（実装の決定） | `Clear`（POST）は、**POST の入力値（モデル）を使わず**、`Index`（初期表示）と同じ手順で、要求ごとに新しいモデルを作る：条件を未指定・出荷状況を「すべて」・並べ替えを既定（列キーを空）・ページを 1 にして条件なしで検索し、保持する hidden（`P*`）と Session の一覧状態（`OrdTfListState`。`SaveState`）も、その状態にする。再描画は `Display`（`ModelState` を消す）を通す（POST の入力値が入力欄・hidden を上書きしない）。**TempData の知らせ（`TempMessage` など）を足さない・読まない**。`Index`・`Search`・`Move`・`Sort`・`Back` は変えない |

### 1.2 Core の状態の持ち方と、クリアの後に前の条件・知らせが残りうる経路（今の `OrdTfController.cs`・`Index.cshtml` を読んで確かめた）

Core は、WebForms と違い、要求ごとにモデルを作り直す（ViewState は無い）。MVC（ケース 1）と同じく、**持ち越す仕組みを意図して足さない限り、前のエラーも知らせも出ない**。クリアの後に残りうる経路を挙げ、各経路を確かめるケースを 2 章に置いた。

| 経路 | 状態の持ち方（今の作り） | クリアの後に何が残りうるか | 確かめるケース |
| --- | --- | --- | --- |
| V：保持する条件（hidden `P*`） | `PCustomerID`・`PEmployeeID`・`POrderDateFrom`・`POrderDateTo`・`PShippedStatus`・`PSortColumn`・`PSortDescending`・`PPageNo`・`PTotalPages`（`HiddenFor`）。**ページ移動・並べ替え・検索（並べ替え）はこの値で動く**（`Move`・`Sort`・`Search` の `PSortColumn`）。入力欄の今の値ではない（DEC-ORD-04） | クリアが入力欄・一覧だけ作り直して hidden を直さない（POST のモデルを引き継ぐ）と、**次のページ移動・並べ替え・検索で前の条件・並びが戻る**。項目ごとに直し忘れうる | CL-2（5 つの条件を全部入れて、クリア後に次へ）・CL-3（並べ替え） |
| I：入力欄（POST の値） | `DropDownListFor`・`TextBoxFor` は `ModelState` の POST の値を優先して出す（今の `Display` が `ModelState.Clear()` している） | クリアが `ModelState` を消さない（またはモデルを引き継ぐ）と、クリアの応答でも入れた値のまま | CL-2・CL-4 |
| M：メッセージ（モデルの `Messages`・`ErrorFrom`・`ErrorTo`） | 要求ごとに作るモデルの値。持ち回る仕組みは無い。**項目の違反（入力途中・5 桁の年）は、画面の script が出す**（`#OrderDateFromError` の `textContent`。送信を止めるのでサーバへ届かない）ので、**クリアの応答の画面に替わったときにだけ消える** | 「関連チェック」の行（`Messages`）は、クリアが持ち回る仕組みを足さない限り出ない。**クリアが script に止められる（検索と同じ検証を通す・`formnovalidate` が無い）と、画面が替わらず違反の表示が残る**（Core 固有） | CL-4（4 ケース） |
| S：Session の一覧状態 | `OrdTfListState`（`SaveState`）。`Index`・`Search`・`Move`・`Sort`・`Back` が保存し、`Back` が復元する | クリアが `SaveState` を通さないと、Session は前の条件のまま。詳細から戻る（`/OrdTf/Back`）と前の条件・並べ替え・ページが復元される | CL-5 |
| B：戻ったときの知らせ（TempData） | `Back` が `PopMessages(TempMessage)` で取り出して出す（読むと消える）。リダイレクトをまたぐ知らせはここだけ | クリアが TempData を読む・足す作りにすると、削除の完了の知らせがクリアの応答に出うる | CL-8（`DEC-CMN-17`） |

## 2. A：検索条件のクリア（E2E。CL-1〜CL-4・CL-6・CL-7 は `OrdTfScreenTests`、CL-5・CL-8 は `OrdTfDetailScreenTests` に足す。8 メソッド・11 ケース）

**足す補助（テストのコード。仕様ではない。`OrdTfScreenTests`・`OrdTfDetailScreenTests` の両方の非公開メソッド）**：`ClearAsync()`（**押す前に古い画面に印を付け**〔`await page.EvaluateAsync("() => document.documentElement.dataset.beforeClear = '1'")`〕、`ClickAsync("#btnClear")` を押し、**押した後に `await Expect(Loc("html[data-before-clear]")).ToHaveCountAsync(0)` で、印の無い画面＝クリアの応答の画面に替わったことを待つ**。CL-2〜CL-5・CL-8 のクリアの後の期待の前に置く。CL-6・CL-7 は押し方が `SubmitGuard` で違うので、押す前に同じ印を付け、応答を待つところで同じ `Expect` を置く。**この 2 つの印の待ちは `new LocatorAssertionsToHaveCountOptions { Timeout = 10000 }` を渡す**：POST を `SubmitGuard.HoldMs`〔3500 ms〕遅らせ、押し方が応答を待たずに戻るので、既定の 5 秒では揺れうる。待ち時間を使う API に渡す）。理由：画面の script が項目の直下のエラーなどの表示を消す作りでも、新しい画面でなければ通らないようにする（前後で値が変わらない期待は古い画面で通る。`docs/plan/cmn-testfirst-review.md`「新しい画面に替わったことを待つ」）、`BaselineAsync()`（20 行の受注 ID の並び・`#totalCount` の文字・`#pageInfo` の文字を、`Expect(Rows).ToHaveCountAsync(20)` の後に読む）、`ExpectInitialInputsAsync()`（5 つの入力が初期：`#CustomerID`・`#EmployeeID` の値が空、`#OrderDateFrom`・`#OrderDateTo` の値が空、`#ShippedStatus option:checked` のテキストが「すべて」）、`ExpectBaselineAsync(b)`（`#totalCount`・`#pageInfo` が b と同じ、一覧が b の並び、`#pageNo` の値が 1）。

**「条件なしの検索と同じ結果」の確かめ方**（対象の仕様「データを書き換えるテスト」）：件数そのものを決め打ちにしない。**テストの始め（条件を入れる前。そのケースのテストデータを作った後）に、`/OrdTf` を開いた初期表示の 20 行・総件数・ページ情報を基準 b として読み**、クリアの後が b と同じになることで確かめる（E2E は逐次で、b を読んだ後に受注を足す所は無い）。ページ数 `M` も b から読む。

**日付の入れ方（Core 固有）**：入力欄は `type="date"` なので、日付は `yyyy-MM-dd` で入れる（`FillAsync("#OrderDateFrom", "2198-01-02")`）。`abc` のような文字は入れられない。**項目単位の違反（`DEC-CMN-05`）は、入力途中の値（`DateInput.TypePartialAsync`。`validity.badInput`）と 5 桁の年（`FillFiveDigitYearAsync`。値 `12345-01-02`）の 2 つ**で起こす。どちらも画面の script が送信を止めて `#OrderDateFromError` に `MsgFormat` を出す（サーバへは届かない）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| CL-1 | クリア_ボタンの配置と表示名と活性 | SC-ORD-01-B02, EV-ORD-103, 規約：画面共通（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う）, DEC-CMN-10, EV-ORD-101（手順 7） | 顧客 K（受注 0 件） | (1) `/OrdTf` を開く。(2) K で検索（0 件）→ `#messageArea` が 0 件の知らせの情報 1 行（`InfoRow(MsgNone)`）になるのを待つ。(3) 受注日の開始 `2198-03-11`・終了 `2198-03-10` で検索（関連チェックの違反）→ `#messageArea` が関連チェックのエラー → 0 件の知らせの 2 行（`ErrorRow(MsgRelation)`・`InfoRow(MsgNone)`。`DEC-CMN-10`：直前の一覧が 0 件なので両方出る）になるのを待つ。各状態で確かめる | 各状態（初期・0 件・検証エラーの後）で：`#btnClear` が 1 つあり、アクセシブル名が「条件クリア」、見えて、活性（`SC-ORD-01-B02` 活性「常時」）。**配置**（初期の状態で）：`#searchArea #btnClear` が 1、`#searchArea` が `#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo`・`#ShippedStatus` を含む（各 1）、`#searchArea #orderList` が 0、`#searchArea #pageInfo` が 0。`#footer-buttons #btnClear` が 0、`#footer-buttons [id^='btnMain']` が 5（メインボタンに含まれない・フッタの 5 つは変わらない） |
| CL-2 | クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる | EV-ORD-103（手順 1・3）, SC-ORD-01-I01〜I05, EV-ORD-102（手順 2 以降）, SC-ORD-01-I06〜I08, EV-ORD-102（手順 5：条件を一覧状態として保持）, EV-ORD-104（入力：保持された検索条件）, DEC-ORD-04 | 顧客 K・担当者 E（テストが作る）。K・E の受注 45 件（`NewOrdersSequence(k, 45, Start2198, employeeId: e)`。i 番目の受注日は 2198-01-01 の i 日後＝2198-01-02〜2198-02-15。未出荷） | (1) `/OrdTf` を開き、基準 b を読む。(2) 5 つの条件を入れる：`#CustomerID` = K、`#EmployeeID` = E、`#OrderDateFrom` = `2198-01-02`、`#OrderDateTo` = `2198-02-05`（35 番目の受注日）、出荷状況「未出荷」。(3) 検索 → 「全 35 件」・「1 / 2 ページ」を確かめる。(4) `#btnClear` を押す → 下の期待を確かめる。(5) `#btnPageNext`（次へ）を押す | (4) の後：5 つの入力がすべて初期（`ExpectInitialInputsAsync`）。**一覧が b と同じ**（`ExpectBaselineAsync(b)`：総件数・ページ情報・20 行の並び・`#pageNo` = 1）。`#messageArea` に行が無い。`#OrderDateFromError`・`#OrderDateToError` が空。待ち方：総件数が「全 35 件」でなくなるのを待つ（`Expect` の再試行。古い画面を見て通らない）。**(5) の後**：`#pageInfo` が「2 / M ページ」、`#totalCount` が b の総件数と同じ（「全 35 件」でも、条件の一部が残った件数でもない）。理由：`EV-ORD-103` 手順 3 → `EV-ORD-102` 手順 5 で保持される条件は「条件なし」で、次のページ移動はその条件で動く（`DEC-ORD-04`。経路 V）。**条件の値は、どの 1 つが hidden に残っても総件数が b とずれるよう選んだ**：顧客 K・担当者 E は 45 件に絞る、開始 `2198-01-02` は既存の古い受注を外す、**終了 `2198-02-05` は K・E の 36〜45 番目（10 件）を外す**（終了を `2198-12-31` にすると、残っても b と同じ総件数になり見逃す）、「未出荷」は出荷済を外す。K の 45 件は条件なしの一覧でも先頭に並ぶので、2 ページ目の受注 ID の並びでは見分けられない。総件数とページ情報で確かめる |
| CL-3 | クリア_並べ替えとページが既定に戻りその後の検索も既定の並び | EV-ORD-103（手順 2・3）, EV-ORD-102（手順 3：並べ替えは現在の指定を維持する）, SC-ORD-01-I06 | 顧客 K の受注 21 件（2198 年。ページが 2 つ以上あることの保証。条件なしの一覧は既存の受注と合わせて元から 2 ページ以上） | (1) `/OrdTf` を開き、基準 b を読む。(2) 見出し「受注 ID」（`#sortOrderID`）を押す（昇順）→ 1 行目の受注 ID が b の 1 行目と異なることを待つ。(3) `#btnPageNext`（次へ）→ 「2 / M ページ」。(4) `#btnClear` を押す。(5) 検索（`#btnMain1`。条件は無いまま。**検索の前に古い画面に印を付け、押した後に印の無い画面を待つ**。クリアの後の画面がすでに b と同じなので、待たないと古い画面で通る） | (4) の後：`ExpectBaselineAsync(b)`（受注日の降順・同日は受注 ID の降順＝基準 b の並びに戻り、「1 / M ページ」・`#pageNo` = 1）。**(5) の後も b と同じ並び**（`EV-ORD-102` 手順 3 は並べ替えを現在の指定のまま維持するので、クリアが並べ替えの hidden〔`PSortColumn`・`PSortDescending`〕を既定に戻していなければ、受注 ID の昇順に戻ってしまう。経路 V） |
| CL-4 | クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る（4 ケース：`"0件"`・`"関連チェック"`・`"項目の違反"`・`"5桁の年"`） | EV-ORD-103（手順 1・3）, SC-ORD-01-B02（活性「常時」）, EV-ORD-101（手順 7：0 件の知らせは 0 件のときだけ）, DEC-CMN-12（理由：0 件の知らせは一覧の状態の知らせで、操作ごとに当たり直す）, DEC-CMN-16（前の検索のエラーを、条件クリアの後に残さない）, DEC-CMN-04・DEC-CMN-05（違反の表示先）, DEC-ORD-03（検証エラーでは直前の一覧を残す）, DEC-ORD-09（`"項目の違反"`・`"5桁の年"` の前段の文言 `MsgFormat`）, VAL-DATE, 規約：画面共通（日付の入力項目：入力を捨てる送信は止めない。`"項目の違反"`・`"5桁の年"`） | 顧客 K（受注 0 件）、別のテスト用の顧客 L の受注 1 件（2198 年。`NewOrdersSequence(l, 1, Start2198)`）。基準 b は、その受注を含む `/OrdTf` の初期表示で読む（b が 0 件でないことを、テストが自分で入れた行で保証する） | `"0件"`：K で検索 → `ExpectRowsAsync(#messageArea, InfoRow(MsgNone))`・「全 0 件」を確かめ、`#btnClear`。`"関連チェック"`：受注日の開始 `2198-03-11`・終了 `2198-03-10` で検索 → `ExpectRowsAsync(#messageArea, ErrorRow(MsgRelation))`（共通メッセージ領域のエラー 1 行。直前の一覧は b で 0 件でないので 0 件の知らせは無い）を確かめ、`#btnClear`。`"項目の違反"`：`DateInput.TypePartialAsync(page, "#OrderDateFrom")`（入力途中の値）で検索 → `#OrderDateFromError` が `MsgFormat`（項目の直下。送信は止まる）を確かめ、`#btnClear`。`"5桁の年"`：`FillFiveDigitYearAsync()`（`#OrderDateFrom` = `12345-01-02`）で検索 → `#OrderDateFromError` が `MsgFormat` を確かめ、`#btnClear` | 4 ケースとも：5 つの入力が初期、一覧が b と同じ（`ExpectBaselineAsync(b)`）、**`#messageArea` に行が無い**（`ExpectNoRowsAsync`。0 件の知らせも前のエラーも残らない。クリアの結果は 0 件でない）、**`#OrderDateFromError`・`#OrderDateToError` が空**。**前のエラーは、関連チェック（共通メッセージ領域）と項目単位の違反（項目の直下）の両方で確かめる**（片方だけだと、もう片方を持ち回る作りを見逃すため）。項目単位の違反は Core では入力途中の値と 5 桁の年の 2 つ（上）。**確かめる順と待ち方（ケースで違う）**：`"0件"` は、総件数が「全 0 件」でなくなる（一覧が b と同じになる）のを待ってから、入力・メッセージを確かめる。`"関連チェック"` は、先に `ExpectInitialInputsAsync()` で、入れた値（`2198-03-11`・`2198-03-10`）が消えて入力が初期になるのを待つ → 一覧が b と同じ → `#messageArea` に行が無い・`#OrderDateFromError`・`#OrderDateToError` が空。**`"項目の違反"`・`"5桁の年"` は、検証エラーの後も一覧が b のまま残る（`DEC-ORD-03`）ので、一覧ではクリアの応答の画面に替わったことが分からない。入力途中の値は `value` が元から空なので、入力欄の値でも分からない。そこで、`ClearAsync()` の「印の無い画面を待つ」で新しい画面に替わるのを待つ**（クリアが script に止められた〔検索と同じ検証を通した・`formnovalidate` が無い〕場合は、新しい画面が来ずここで落ちる）**→ `#OrderDateFromError` が空 → `ExpectInitialInputsAsync()` → 一覧が b と同じ → `#messageArea` に行が無い・`#OrderDateToError` が空**。`#OrderDateFromError` が空であることは、**待ちの印ではなく、新しい画面で確かめる期待の 1 つ**（理由：script がクリアを押したときにエラーの表示を消す作りでも、新しい画面でなければ印の待ちを通らない。表示が空になっただけでは通らない）。この 2 つでは `#messageArea` がクリアの前から空（`DEC-CMN-05`）なので、新しい画面を待たずに確かめると、エラーを共通メッセージ領域へ持ち回る作りを見逃す。**`"項目の違反"` は、さらにクリアの応答の画面で `#OrderDateFrom` が入力途中でない**こと（`Assert.That(await DateInput.IsBadInputAsync(page, "#OrderDateFrom"), Is.False)`）を確かめる。根拠：`EV-ORD-103` 手順 1（`I03` を未指定に戻す）。入力途中の値と空の欄はどちらも `value` が `""` なので、値だけでは手順 1 を確かめられない。`DEC-CMN-14` は次の操作（ページ移動・ページ番号の入力・並べ替え）の決定で、条件クリアは入っていない（クリアは手順 1 が未指定に戻すと決めている） |
| CL-5 | クリア_詳細から戻っても一覧はクリアした状態のまま（`OrdTfDetailScreenTests`） | EV-ORD-103（手順 2・3：一覧状態もクリア）, EV-ORD-206, DEC-ORD-19, 画面遷移 F-2（一覧状態の保持）, EV-ORD-106 | 顧客 K の受注 45 件（2198 年） | (1) `/OrdTf` を開き、基準 b を読む。(2) 顧客 K で検索 → 「全 45 件」。(3) 見出し「受注 ID」で並べ替え（**並べ替えの後は、1 行目が `ids[0]`（受注 ID の昇順）になるのを待つ**）→ `#btnPageNext`（次へ）→ 「2 / 3 ページ」。(4) `#btnClear` → `ExpectBaselineAsync(b)` を待つ。(5) 1 行目の受注 ID のリンクを押す（`ClickOrderIdAsync(0)`）→ `/OrdTf/Detail`（`#orderId` が押した ID）。(6) `#btnBack`（一覧へ戻る）を押す | 戻った一覧：5 つの入力が初期（顧客・担当者・日付が空、出荷状況「すべて」）、`ExpectBaselineAsync(b)`（条件なし・既定の並び・「1 / M ページ」・`#pageNo` = 1。クリアが Session の一覧状態〔`SaveState`。経路 S〕を更新していなければ、顧客 K・受注 ID の昇順・2 ページ目が復元される）。`#messageArea` に行が無い。**ケース 3 の CL-5 の「`#pageNo` に 2 を入れて Enter」は、Core の既存の詳細のテスト（`一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`）が使う「次へ」に替えた**（どちらも `Move` が `SaveState` で保存する経路で、期待は同じ） |
| CL-6 | 送信_条件クリアの送信中の2回目の送信は止める | スキル opentouryo-layer-p-mvc：多重クリックの抑止, EV-ORD-103 | 顧客 K の受注 2 件（2198 年）。基準 b は `/OrdTf` で読む | (1) `/OrdTf` を開き、b を読む。(2) K で検索 → 2 行を待つ。(3) `SubmitGuard.HoldAndCountPostsAsync(page, SubmitGuard.HoldMs)` → **押す前に印を付け**、`SubmitGuard.ClickTwiceWhileSendingAsync(page, "#btnClear", posts)` → **応答の後に印の無い画面を 10 秒で待つ**（2 章の `ClearAsync` の印） | 応答の後（待ちは 10 秒）に一覧が 20 行になり（`ExpectBaselineAsync(b)`。行数の待ちの `Timeout` = 10000）、**`posts.Count` が 1**（2 回目の送信が止められた）。既存の `送信_送信中の2回目の送信は止める` と同じ形 |
| CL-7 | 送信_条件クリアの送信で処理中ダイアログが出る | スキル opentouryo-layer-p-mvc：多重クリックの抑止, EV-ORD-103 | CL-6 と同じ | (1)(2) は CL-6 と同じ。(3) `SubmitGuard.HoldPostsAsync(page, SubmitGuard.HoldMs)`・`WatchProgressDialogAsync` → `#btnClear` が活性であることを `Expect` で待ってから、**押す前に印を付けて** `NoWaitAfter` で押す | `SubmitGuard.ExpectProgressDialogAsync` が通る（処理中ダイアログが出る。`Fx_OnSubmit` を通っている）。応答の後に印の無い画面を 10 秒で待ち（2 章の `ClearAsync` の印）、`ExpectBaselineAsync(b)`（行数の待ちは 10 秒） |
| CL-8 | クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない（`OrdTfDetailScreenTests`） | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-103 | 顧客 K の受注 2 件（`OpenFirstOfTwoAsync()` と同じ手順を、メソッドの中に書く〔K の値を使うため〕：`ids = NewOrdersSequence(k, 2, Start2198)`。`ids[1]` が新しい＝一覧の 1 行目。K で検索して 1 行目の詳細を開いた状態。`#orderId` = `ids[1]`） | (1) `OpenFirstOfTwoAsync()` で、K で検索して 1 行目（`ids[1]`）の詳細を開く。(2) 削除（`#btnMain1`）→ 確認ダイアログは SetUp の承認で閉じる → 一覧へ戻る（`#orderList` が見える）。(3) 戻った一覧で、`#messageArea` が「受注 ID `ids[1]` を削除しました。」の情報 1 行（`ExpectRowsAsync(#messageArea, InfoRow(…))`）・`#CustomerID` が K・総件数「全 1 件」であることを確かめる。(4) `#btnClear` を押す | **待ち方：先に `#CustomerID` が空に戻る（入力が初期になる）のを待つ**（K の検索条件が戻った画面から、クリアの応答の画面に替わったことの印。戻った一覧の削除の完了の知らせは、クリアの前から出ているので、新しい画面を待たずに不在を確かめると見逃す）。その後：5 つの入力が初期（`#OrderDateFrom`・`#OrderDateTo` が空、出荷状況「すべて」）、一覧が条件なしの 1 ページ目（20 行・`#pageNo` = 1・総件数が「全 1 件」でない・1 行目が `ids[0]`＝残った K の受注。2198 年の受注は新しい順で先頭に並ぶ）、**`#messageArea` に行が無い**（`DEC-CMN-17`：削除の完了の知らせは、クリアの応答に出ない。クリアの結果は 0 件でないので、0 件の知らせも無い）、`#OrderDateFromError`・`#OrderDateToError` が空。DB：`ids[1]` の受注は 0 件（`TestData.CountOrders`。削除は済み。読むだけで書き換えない）。**ほかの操作（検索・ページ移動・並べ替え）で知らせが消えることは、この回の範囲が条件クリアなので、新しい期待にしない**（`DEC-CMN-17` は 3 つとも消すと決めた。既存のテストが見ていない分は、この回では足さない） |

**ケース 1・3 の表との突き合わせで変えた点**：

- **日付の値の形**（全ケース）：`2198/03/11` などを `2198-03-11`（`type="date"`）にした。
- **CL-2**：条件の値と件数は**ケース 3 の表に合わせた**（開始 `2198-01-02`・終了 `2198-02-05`・「全 35 件」「1 / 2 ページ」）。ケース 1 は終了 `2198/12/31`・「全 45 件」だったが、終了が hidden（`POrderDateTo`）に残っても総件数が b と同じになり、直し忘れを見逃すので変えた。ケース 3 にあった「`#pageNo` に入れただけで Enter を押さずにクリア」の確かめは**足さない**（`#pageNo` は `ShowList` が今のページ番号を設定し直す WebForms の経路 P で、Core は `value="@Model.PageNo"` の素の入力欄。クリアの応答は新しい画面で、入れた値を持ち越す仕組みが無い）。`#pageNo` = 1 の確かめは `ExpectBaselineAsync` に入っている（ケース 1 と同じ）。
- **CL-4**：**ケースを 3 つから 4 つにした**。ケース 1 の `"項目の違反"`（`abc` を入れる）は、Core では入れられない（`type="date"`）。Core の既存のテスト（`メッセージ_前の検索のエラーは次の操作の後に消える`）は項目単位の違反を「入力途中の値」（`"項目の違反"`）と「5 桁の年」（`"5桁の年"`）の 2 つに分けているので、同じ分け方にした（クリアが止められうる条件が両方にあるため。1.2 の経路 M）。**項目単位の違反は画面の script が出し、サーバへ届かない**ので、`"項目の違反"`・`"5桁の年"` の待ち方（`ClearAsync()` の印の無い画面を待ち、その後で `#OrderDateFromError` が空を確かめる。`"項目の違反"` は入力途中でないことも確かめる）はケース 1・3 と違う。期待（4 つとも「入力が初期・一覧が b・メッセージと項目の直下が空」）は同じ。**確かめる対象の持ち越しの経路も違う**（MVC は要求ごとにモデルを作り直すので、持ち越す仕組みを足さない限り出ない。**Core ではそれに加えて、クリアが script に止められて画面が替わらない**という落ち方がある）。
- **CL-5**：「ページ番号の Enter」を「次へ」に替えた（上の CL-5 の行に書いた）。詳細へ行く・戻る操作は、`OrdTfScreenTests` に無く `OrdTfDetailScreenTests` にあるので、このクラスに足す（ケース 1 は `OrdTfScreenTests` に足したが、ケース 1 のクラスには詳細へ行く補助がある）。
- **CL-1**：「検証エラーの後」の状態の印を、**ケース 3 と同じ 2 行**（エラー → 0 件の知らせ。`DEC-CMN-10`）にした（K の 0 件の後に関連チェックの違反を起こすため）。ケース 1 の表は印を書いていないが、同じ流れで同じ 2 行になる（Core の `検索_検証エラーと0件の知らせが両方出る` が見ている）。
- **CL-6・CL-7**：URL（`/OrdTf`）と、二重送信の根拠（スキル `opentouryo-layer-p-mvc`）はケース 1 と同じ。期待は同じ。Core は `Fx_OnSubmit` を画面の script の `submit` ハンドラが呼ぶ（1.1）。
- **CL-8**：ケース 3 の表を写した。ケース 3 は削除の部品が `OrdTfDetailScreenTests` にあるのでそこに足し、Core も同じ。確認ダイアログは Core の SetUp が承認する（確認メッセージは `EV-ORD-203` の既存のテストが見るので、ここでは確かめない）。**Core は要求ごとにモデルを作り直し、戻ったときの知らせは `Back` が TempData から取り出して消す**ので、今の作りのまま、クリアの応答には出ない見込み（経路 B）。
- MVC の「`#btnClear` を見えない検索ボタンより後ろ」は、ケース 1 と同じく契約の表に書き、テストでは確かめない（1.1）。

- 範囲：CL-1〜CL-5・CL-8 は仕様の振る舞い、CL-6・7 は送信の決まり（足した送信元を二重送信の防止から外さない）。**前の検索のエラーが残っているときのクリアの扱いは `DEC-CMN-16`（消す）で決まった**（CL-4 の `"関連チェック"`・`"項目の違反"`・`"5桁の年"` が確かめる）。
- 状態を変える要求の CSRF 対策（`[ValidateAntiForgeryToken]`）は、E2E では確かめない（既存の POST にも無い）。**段 4 のレビューで実装を読んで確かめる**（`QUALITY.md` 4 節）。
- 受注 ID のリンク（CL-5 の 5）が指す受注は、基準 b の 1 行目。詳細は読むだけで、DB を書き換えない。

## 3. C：帳票の、種別を切り替えた後の印刷（E2E。`OrdTfReportScreenTests` に足す。1 メソッド・1 ケース）

ケース 1 の `OrdTfReportScreenTests` の `印刷_切り替えた後の表示内容で印刷される`（RC-17。[ケース 1 の帳票のテスト仕様](./test3-testfirst-OrdTfReportCase13-mvc-tests.md) の 3.4）と**同じ期待**（根拠も同じ）を、ケース 2 の帳票のテストに足す。ケース 2 の帳票は 23 回目より前に作ったので無かった。**作りは変えない**（見込み：今の作りで通る。`Report.cshtml` は種別の切り替えを script で行い、印刷メディアの CSS〔`@media print`〕は操作用の要素だけを `display: none !important` にしている）。

**足す補助（テストのコード。非公開メソッド）**：`ExpectPrintAsync(bool invoice)`（印刷メディアに切り替え〔`Media.Print`〕、種別による表示と操作用の要素が除かれることを確かめ、画面のメディアに戻す）。ケース 1 の同名の補助と 1 件ずつ突き合わせた：`invoice` のとき `#reportTitle` = 「請求書」・`#rowDueDate` が可視・`#dueDate` = `DueText()`（翌月末。ケース 2 に既存）・`#rowShippedDate`・`#rowShipper` が不可視、そうでないとき `#reportTitle` = 「納品書」・`#rowShippedDate`・`#rowShipper` が可視・`#rowDueDate` が不可視。どちらも `#reportType`・`#reportTypeLabel` が不可視。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-17 | 印刷_切り替えた後の表示内容で印刷される | EV-ORD-503 入力（現在の表示内容）, EV-ORD-503（手順 1）, EV-ORD-501 手順 7, EV-ORD-502 手順 2, SC-ORD-05-I07・I08・I14, DEC-ORD-97 | データ R（既存の `NewDataR()`） | `type=delivery` で開く（`OpenReportAsync`）→ `#reportTitle` = 「納品書」を待つ → 印刷メディアに切り替えて確かめる（A）→ 画面のメディアに戻す → `#reportType` で「請求書」を選ぶ → 印刷メディアに切り替えて確かめる（B）→ 画面のメディアに戻す → 「納品書」を選ぶ → 印刷メディアに切り替えて確かめる（C）→ 画面のメディアに戻す | （A）`#reportTitle` = 「納品書」、`#rowShippedDate`・`#rowShipper` が可視、`#rowDueDate` が不可視、`#reportType`・`#reportTypeLabel` が不可視。（B）`#reportTitle` = 「請求書」、`#rowDueDate` が可視で `#dueDate` = 翌月末、`#rowShippedDate`・`#rowShipper` が不可視（印刷メディアの CSS が種別による表示の規則を上書きしない）、`#reportType`・`#reportTypeLabel` が不可視。（C）（A）と同じ |

- 理由（ケース 1 の RC-17 と同じ）：`EV-ORD-503` の入力は「現在の表示内容」（切り替えた後の種別で印刷される）。印刷メディアの CSS が、種別による表示の規則（`EV-ORD-501` 手順 7）を壊さないことを確かめる（`display` の上書きで請求書の出荷日が印刷に出る、などを捕まえる）。既存の `印刷_印刷メディアでは操作用の要素を除く` は、種別を切り替えずに（開いたときの種別だけで）確かめるので、見ない。
- **範囲**：画面のメディアで見えることは既存の `帳票_種別を切り替えるとDBを読み直さずに表示が変わる` が見る。ここは印刷メディアだけ。

## 4. 守りの表（既存のテストに守らせるもの）

足すのは、ボタン・領域（`#searchArea`）・POST のアクション（`Clear`）で、`Index`・`Search`・`Move`・`Sort`・`Back` は変えない。壊れうるのは、フォームの中の DOM の並び・送信元の増加・script の送信ハンドラの分岐。

| 守る振る舞い | 守っている既存のテスト | 実際に値を変えて確かめているか | 足りないところ |
| --- | --- | --- | --- |
| フッタのメインボタンは 5 つ（検索だけ活性）で、条件クリアが入らない | `初期表示_ボタン`（`#contents #btnMain1`〜`5`・アクセシブル名・活性・`#footer-buttons #btnMain1`〜`5` が見える） | 確かめている（ただし `#btnClear` が無いことは見ない） | → CL-1（`#footer-buttons #btnClear` が 0・`btnMain*` が 5） |
| 見出しは並べ替えのボタンと表示名のまま | `初期表示_一覧とページ情報`（`#orderList thead th` のテキスト 10 個）、`並べ替え_不可の列の見出しは処理しない`（`th` の中の `button`）、`並べ替え_*` | 確かめている | 領域を足しても `th` を変えない（`#searchArea` は結果の外） |
| 検索・並べ替え・ページ移動が、保持された条件・入力欄の今の値で動き分ける | `検索_*`・`ページ切替_入力欄だけ変えても最後に検索した条件で移る`・`並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える` | 確かめている | クリアが hidden の条件を直すか → CL-2 (5)・CL-3 (5) |
| 前の検索のエラーは次の操作（ページ移動・ページ番号の入力・並べ替え）の後に消える | `メッセージ_前の検索のエラーは次の操作の後に消える`（関連チェック・項目の違反・5 桁の年 × 操作）、`ページ移動_5桁の年が残っていても先頭と前へと末尾は直前の検索条件で移る` | 確かめている | クリアが同じ扱いか → CL-4。**`DEC-CMN-12` の「次の操作」にクリアは入らない**ので、既存のテストは見ない |
| 検索以外の送信（ページ移動・並べ替え・ページ番号の Enter）が script の検証に止められない（`formnovalidate`・送信ハンドラの分岐） | `ページ移動_5桁の年が残っていても先頭と前へと末尾は直前の検索条件で移る`・`並べ替え_検証エラーの後も並べ替えを維持する`・`ページ番号_検証エラーの後も直前の検索条件で移る` | 確かめている（5 桁の年・入力途中の値が残った状態で、検索以外の送信が通ることを見る） | **`#btnClear` の送信が止められないこと** → CL-4（`"項目の違反"`・`"5桁の年"`） |
| 二重送信の防止（送信ハンドラが `Fx_OnSubmit()` を呼ぶ） | `送信_送信中の2回目の送信は止める`（検索ボタン・検索の Enter・次へ・並べ替え・ページ番号の Enter）・`ページ移動_正しい操作は送信され処理中ダイアログが出る`・`並べ替え_正しい操作は送信され処理中ダイアログが出る` | 確かめている | → CL-6・CL-7（`#btnClear` の送信） |
| 一覧状態の保持・復元（Session `OrdTfListState`） | `一覧_詳細から戻ると検索条件_ページ_並べ替えが復元される`・`一覧_詳細から戻ると再検索される`（`OrdTfDetailScreenTests`） | 確かめている（検索・ページ移動・並べ替えのあとの Session の復元） | → CL-5（クリアのあとの Session の復元） |
| 削除の後に一覧へ戻ると削除の完了の知らせが出る | `削除_承認すると削除して保持された一覧状態で一覧へ戻る`・`削除_送信中の2回目の送信は止める` ほか（`OrdTfDetailScreenTests`） | 確かめている | クリアの応答には出ないこと → CL-8 |
| 新規登録の送信元（`#btnNew`）が動く | `新規登録_一覧状態を保持して登録のURLへ遷移する`（`OrdTfDetailScreenTests`。`#contents #btnNew`・`#footer-buttons #btnNew` が 0） | 確かめている | 領域を足しても `#btnNew` がフッタの外のまま |
| 入力欄の Enter は検索（見えない `#btnSearchImplicit`） | `検索_正しい入力は送信され処理中ダイアログが出る`（`enter`）・`検索_形式違反で止めた後に直して検索すると送信され結果が出る`（`enter`）・`送信_送信中の2回目の送信は止める`（検索のEnter） | 確かめている（`#OrderDateFrom` で Enter を押して、検索の結果〔K の 2 行〕が出ることを見ている） | `#btnClear` を `#btnSearchImplicit` より前に置く誤りは、**既存のテストが Enter で検索になることを見るので捕まえる**（Enter が条件クリアになれば、検索の Enter のケースが落ちる） |
| 印刷メディアで操作用の要素を除く（C） | `印刷_印刷メディアでは操作用の要素を除く`（種別 2 つ）・`印刷_フッタのボタンも除く` | 確かめている（ただし種別を切り替えない） | → RC-17（切り替えた後） |

## 5. 仕様の決定の候補

**この回で人に上げる仕様の決定は無い**（0 件）。次の点は、仕様から決まると読んだので候補にしない（読み違いならこの章に足す）：

- 条件クリアの後に 0 件の知らせが残るか：`EV-ORD-101` 手順 7（0 件のときだけ出す）と `DEC-CMN-12` の理由から、残らない（CL-4 の `"0件"`）。
- 前の検索のエラーが残るか：`DEC-CMN-16` が決めた（消す。CL-4 の `"関連チェック"`・`"項目の違反"`・`"5桁の年"`）。**項目単位の違反が画面の script で出る Core でも、`DEC-CMN-16`（クリアの応答では項目の直下に前のエラーを出さない）がそのまま当たる**と読んだ（`EV-ORD-103` 手順 1 が違反の元の入力欄を未指定に戻す。違反の元が入力途中の値でも同じ）。
- 一覧へ戻ったときの知らせがクリアの応答に残るか：`DEC-CMN-17` が決めた（消す。CL-8）。
- 日付欄が入力途中の値のとき、クリアの後の欄の見え方（`validity.badInput`）：`DEC-CMN-14` は次の操作（ページ移動・ページ番号の入力・並べ替え）の決定で条件クリアは入っておらず、クリアは `EV-ORD-103` 手順 1 が未指定に戻すと決めているので、**確かめる**（CL-4 の `"項目の違反"`：入力途中でない）。**この読みに同意できない場合は、「条件クリアの後の、入力途中だった日付欄の見え方を `EV-ORD-103` 手順 1 の『未指定』に含めるか」を仕様の決定の候補として上げる**（今は上げていない）。

## 6. 段 2（Red）の見込みと確かめ方

### 6.1 A（E2E 8 メソッド・11 ケース）：すべて Red

今の作りには `#btnClear` が無い。どのケースも `#btnClear` を押す前の `ClickAsync` 補助の `Expect(Loc("#btnClear")).ToBeEnabledAsync()`（CL-1 は `ToHaveCountAsync(1)`、CL-7 は押す前の `Expect`）で、**アサーションで落ちる**（`TimeoutException` でなく `Expect` の失敗。操作は必ず `Expect` で待ってから行う）。CL-2〜CL-5・CL-8 は、基準 b を読み、条件を入れて検索する（CL-5 は詳細へ行く、CL-8 は削除して一覧へ戻る）ところまでは今の作りで通り、`#btnClear` の `Expect` で落ちる。CL-4 は、前段（基準 b・検索・エラーの確認）を通ってから `#btnClear` で落ちる。B 層のテストは流さない（変えない）。

### 6.2 C（E2E 1 メソッド・1 ケース）：最初から通る見込み

RC-17 は今の作りで**通る見込み**（`Report.cshtml` は種別の切り替えを script で行い、印刷の CSS は操作用の要素だけを除いている）。**Red にならない**ので、段 2 で**壊す確かめ**で代える（`TESTING.md` 1・4。対象の仕様）。**`Report.cshtml` の `@media print` に、誤った規則を一時的に 1 つずつ足し**（`dotnet run` がビルドし直す）、狙った箇所で落ちることを見て、戻す（戻したら更新時刻を今にし、`git diff` が 0 行であることを確かめる）。落ちたら、落ち方（`Expect` の失敗の文面）を段 2 の報告に書く。

| 一時的に足す誤った規則（案。`@media print { … }` の中） | 落ちるはずの箇所 |
| --- | --- |
| 1：`#rowShippedDate, #rowShipper { display: table-row !important; }`（種別で隠した出荷日・配送業者を印刷で出す。**id で指定する**：行は Bootstrap の `.d-none`〔`display: none !important`〕で隠れており、`tr` の指定では詳細度で負けて効かない） | （B）`#rowShippedDate` が不可視でない（A・C は元から見えるので通る） |
| 2：`#rowDueDate { display: none !important; }`（請求書の支払期限を印刷で消す） | （B）`#rowDueDate` が可視でない（A・C は通る） |
| 3：`#rowShipper { display: none !important; }`（納品書の配送業者を印刷で消す） | （A）`#rowShipper` が可視でない。（C）も同じ（B は通る） |
| 4：`wwwroot/js/app/ordtf-report.js`の行の切り替え（`toggle('rowShippedDate', …)`〜`toggle('rowDueDate', …)` の 3 行）を一時的に止める（対象の仕様「切り替えた後の表示を一時的に戻す」） | （B）`#rowDueDate` が可視でない（請求書にしても行が切り替わらない）。**既存の `帳票_種別を切り替えるとDBを読み直さずに表示が変わる` も落ちる**（画面のメディアでの切り替えを見るため） |

- 4 通りとも、狙った箇所が分かれる。1 と 2 は（B）だけ、3 は（A）と（C）、4 は（B）。**1〜3 は、既存のテストが見ない（RC-17 だけが捕まえる）欠けとして選んだ**（4 は対象の仕様の方法で、既存のテストも落ちる）。
- 既存の `印刷_印刷メディアでは操作用の要素を除く`（種別 2 つ）は、`#reportType`・`#btnPrint` などの操作用の要素が除かれることと `#reportTitle` などの本体が見えることだけを見て、**種別による行（`#rowShippedDate`・`#rowShipper`・`#rowDueDate`）の表示は印刷メディアで見ない**ので、1〜3 の誤りは見逃す（実装の読み。段 2 で、既存のテストが 1〜3 のどれで落ちるかも見て報告する）。RC-17 が足す確かめは新しい。

**実測（段 2。2026-12-09 16:20〜16:28。net10.0。外の E2E〔`C:\MultiPurposeAuthSite`〕は 16:19 に動いており、16:20:43 に無くなって〔30 秒の間、プロセスが無いのを確かめて〕から流した。流している間に動き出したのは見ていない）**

Red（今の作り）：A の 11 件が**すべて落ちた**（16:20:44〜16:22:37、1.8 分）。時間切れ（`TimeoutException`）・起動・ビルドの失敗で落ちたものは無い。CL-1 は `Expect("ToHaveCountAsync") Locator("#btnClear")`：`Locator expected to have count '1'` ／ `But was: '0'`。ほかの 10 件（CL-2〜CL-8。CL-4 の 4 ケースを含む）は、`#btnClear` を押す前の `Expect("ToBeEnabledAsync") Locator("#btnClear") with timeout 5000ms`：`Locator expected to be enabled`（`ClearAsync` の中、CL-6・CL-7 は押す前の `Expect`）。CL-4 は、前段（基準 b・検索・エラーの確認）を通ってから落ちた。

C：RC-17 は**最初から通った**（16:22:48〜16:23:22。見込みどおり）。壊す確かめ（`Report.cshtml`・`ordtf-report.js` に誤りを 1 つずつ足し、`Name~印刷_|Name~帳票_種別を切り替える` の 6 件を流して、戻した。戻したら更新時刻を今にし、`git diff` が 0 行であることを確かめた）：

| 壊し方 | 時刻 | 落ちたケース | 落ち方 |
| --- | --- | --- | --- |
| 1：`#rowShippedDate, #rowShipper { display: table-row !important; }` | 16:23:54〜16:24:45 | RC-17 だけ（1/6） | （B）`Expect("ToBeHiddenAsync") Locator("#rowShippedDate")`：`Locator expected to be hidden` |
| 2：`#rowDueDate { display: none !important; }` | 16:24:54〜16:26:01 | RC-17 だけ（1/6） | （B）`Expect("ToBeVisibleAsync") Locator("#rowDueDate")`：`Locator expected to be visible` |
| 3：`#rowShipper { display: none !important; }` | 16:26:09〜16:26:53 | RC-17 だけ（1/6） | （A）`Expect("ToBeVisibleAsync") Locator("#rowShipper")`：`Locator expected to be visible` |
| 4：`ordtf-report.js` の 3 つの `toggle(…)` を止める | 16:27:02〜16:27:45 | RC-17 と `帳票_種別を切り替えるとDBを読み直さずに表示が変わる`（2/6） | どちらも `Expect("ToBeVisibleAsync") Locator("#rowDueDate")`（請求書にしても行が切り替わらない） |

- 1〜3 では、既存の `印刷_印刷メディアでは操作用の要素を除く`（2 ケース）・`印刷_フッタのボタンも除く`・`印刷_ボタンはブラウザの印刷機能を呼ぶ`・`帳票_種別を切り替えるとDBを読み直さずに表示が変わる` は通った（RC-17 だけが捕まえる欠け）。4 は既存の 1 件も落ちた（想定どおり）。
- 件数（`scripts/db-counts.ps1`）：Red の流しの前後・C の流しの後・壊す確かめの全部の後とも、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）で始めの値どおり。

### 6.3 段 4（Green）の実測：A の壊す確かめ（net10.0。`MVC_Sample_Core/MVC_Sample/` の `Clear`・`Index.cshtml` から 1 つずつ欠き、`Name~クリア_|Name~送信_条件クリア` の 11 ケース〔2 クラス〕を流して、戻した。戻したら更新時刻を今にし、戻す前の写しと差が 0 であることを確かめた）

実装後は、5 クラス（`OrdTfScreenTests` 115・`OrdTfDetailScreenTests` 31・`OrdTfEditScreenTests` 96・`OrdTfShipScreenTests` 53・`OrdTfReportScreenTests` 22 件）が合格した。

| # | 欠いたもの | 落ちたケース | `But was:` の例 |
|---|---|---|---|
| ① | 条件を戻さない（`Clear` が POST の条件を使う） | `クリア_入力欄が初期の状態に戻り…`・`クリア_0件の知らせや前の検索のエラーの後でも…`（0 件・関連チェック・5 桁の年）・`クリア_詳細から戻っても…`・`クリア_削除して戻った一覧で…`・`送信_条件クリアの送信で処理中ダイアログが出る`・`送信_条件クリアの送信中の2回目の送信は止める`（8 ケース） | `#CustomerID` が `''` のはずが `'GAVWV'`、`#OrderDateFrom` が `''` のはずが `'12345-01-02'`、`#totalCount` が `全 831 件` のはずが `全 0 件`（`ToHaveValueAsync`・`ToHaveTextAsync`） |
| ② | 並べ替えを戻さない | `クリア_並べ替えとページが既定に戻り…`・`クリア_詳細から戻っても…` | 先頭行の受注 ID が `'84874'` のはずが `'10248'`（`ToHaveTextAsync`） |
| ②' | ページを戻さない | 同上の 2 ケース | `#pageInfo` が `1 / 43 ページ` のはずが `2 / 43 ページ` |
| ③ | `SaveState` を呼ばない（Session が前の状態のまま） | `クリア_詳細から戻っても一覧はクリアした状態のまま` だけ | `#CustomerID` が `''` のはずが `'XEBED'`（詳細から戻った後） |
| ④ | `#btnClear` の `formnovalidate` を外す | `クリア_0件の知らせや前の検索のエラーの後でも…("5桁の年")` だけ | `html[data-before-clear]` の数が `0` のはずが `1`（ブラウザの検証に止められて古い画面のまま） |
| ⑤ | `#btnClear` を script の検索の検証の枝に入れる | `クリア_0件の知らせや前の検索のエラーの後でも…`（`項目の違反`・`5桁の年`） | 同上（`html[data-before-clear]` が `1`） |

- ①の `送信_` の 2 ケースは、クリア後の `#totalCount`（条件なしの件数）が `全 2 件` のままになって落ちた（条件の残りを検出）。
- 件数（`scripts/db-counts.ps1`）：全部の流しの前後とも、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）。

## 7. データ・流し方

- 件数：流す前後に `scripts/db-counts.ps1`。**在庫の合計と未出荷が始めと同じか**。受注 ID の最大は進むので比べない。B 層のテストは変えないので流さない。
- 全件の流しは 1 回だけ起動する。起動の前に、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`・テストが起動した `dotnet run` のアプリ）が残っていないことを確かめる。**このリポジトリの外の E2E（`C:\MultiPurposeAuthSite`）が動いていたら起動せず、司令役へ返す**（終わるまで待つのは司令役。30 分まで）。前の流しのアプリのプロセス（`dotnet run`）が終わってから次を起動する（ポート使用中の無効な流しを避ける）。
- 段 2 の確かめの流し：A は `OrdTfScreenTests` の `クリア_`・`送信_条件クリア` と、`OrdTfDetailScreenTests` の `クリア_` だけ（net10.0）。C は `OrdTfReportScreenTests` の `印刷_切り替えた後` だけ（通る見込み。壊す確かめは 6.2）。全件（5 クラス）は段 4。

## 8. 期待値の変更

**無い。** 足すだけ（既存のテストの `[Test]`・`[Basis]`・アサーションは変えない）。コミットは `Expectation-Change:` を要らない見込み（検出器の判定は司令役が確かめる）。

## 9. 作らなかったケース（確かめて、足さないと決めたもの）

- **条件の入力欄の Enter が検索になる**：仕様に決まりが無い。ケースにしない（4 章の守りの表のとおり、既存のテストが Enter で検索になることを見る）。
- **条件クリアが B 層に何を渡すか**：クリアは条件なしで今の検索を呼ぶだけ（対象の仕様）。検索の SQL・B 層のテストは変えない。
- **`#pageNo` に入れただけで Enter を押さずにクリア**（ケース 3 の CL-2 (4)）：Core は新しい画面を返すので持ち越しの経路が無い（2 章の突き合わせ）。
- **ブラウザの戻る・再読み込みで条件クリアの POST が再送される**：ブラウザの挙動で、この回の範囲外。
- **検索・ページ移動・並べ替えで、戻ったときの知らせが消えること**（`DEC-CMN-17`）：この回の範囲が条件クリアなので、新しい期待として足さない（決定のレポートの「範囲外で見つけたもの」にある）。
- **出荷の子画面を閉じた後の一覧（`/OrdTf/Back`）がクリアした状態になること**：一覧状態を Session から読む点は CL-5（詳細から戻る）と同じ `Back`。子画面を開く操作の複雑さに見合う新しい経路が無いので足さない。
