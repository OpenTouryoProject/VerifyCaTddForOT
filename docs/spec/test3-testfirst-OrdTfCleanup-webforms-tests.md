# テスト仕様：受注管理の 3 ケースの片付け（OrdTfCleanup）・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@1749953（ブランチ proxy/ord-management）。**仕様（本文・決定記録）に由来する新しい期待は無い。** A の新しい期待は規約（[cmn-framework.md](./cmn-framework.md)「画面共通」「WebForms」。ダイアログ・子画面の枠の決まりは e2e3050）に由来する。C は作り方の整理。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfCleanup](./test3-testfirst-OrdTfCleanup.md)（ケース 3 は **A と C**。B はケース 2）。決定の記録：[決定のレポート](./test3-testfirst-OrdTfCleanup-decisions.md)（3 ケースで 1 つ。司令役が書く）。
ケース 1 で承認された形：[ケース 1 のテスト仕様](./test3-testfirst-OrdTfCleanup-mvc-tests.md)（`HookGuard.cs`・編集の TearDown の文言・壊す確かめの目印・持ち越しの確かめ。7e38488 でコミット済み）。
あわせて読んだ：[OrdTfShipHook ケース 3 のテスト仕様](./test3-testfirst-OrdTfShipHook-webforms-tests.md)（22 回目。出荷のクラスの仕掛けの形と壊す確かめの実測の 8.1）、[OrdTfShipCase13 ケース 3 のテスト仕様](./test3-testfirst-OrdTfShipCase13-webforms-tests.md)（子画面・SH-04・SH-07 のメインボタンの確かめ）、[目で見る確認の一覧](../plan/test3-testfirst-OrdTf-visual-check.md)。

## 0. 進め方の前提

- **アプリの変更は A だけ**：子画面用のマスタ（`Aspx/Common/Master/dialogScreen.master`。`.cs`・`.designer.cs`）を新しく作り、`OrdTfShip.aspx` をこれに替える。B層・D層・SQL・`Shared\`・親クラス 1・2・`footerScreen.master`・ほかの画面は変えない。B層のテストは足さない・流さない。
- **テストの変更**：
  - A：`WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs` に新しいケース（CL-A-1・CL-A-2。2 章）を足す。
  - C：`WebForms_Sample.E2ETests\HookGuard.cs`（新規。ケース 1 と同じ内容で名前空間だけ違う）を作り、編集・出荷の 2 クラスの仕掛けの部品を替える（3 章）。
- **既存の期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・`[Test]`・テストの名前は 1 行も変えない**。C の差分で増減があれば差し戻し。**例外は 1 つ**：TearDown の `Assert.Fail(...)` の行は、今の位置・形で残し、中の変数（`hookError` → `hook.Error`）だけを替える（検出器の「検証の削除」は `Assert.` を含む行をファイルごとの差し引きで数える。`HookGuard` に `Assert` を入れず各クラスに残す理由はケース 1 の 0 章と同じ）。
- 期待値の変更：**A は期待を足す**（既存のケースの期待は変えない。対象の仕様に従い、コミットに `Expectation-Change:` を付ける）。**C は期待値の変更が無い**。
- 設定の実物を読んだ（`WebForms_Sample\app.config`）：`FxDoubleTransmissionCheck` = `on`（41 行。子画面の二重送信の防止・処理中ダイアログは `Fx_OnSubmit`。子画面用のマスタでも効くこと：2.3 の「守るもの」）、`FxPrefixOfButton` = `btn`（9 行。マスタ上のボタンのハンドラの名前は、マスタのファイル名が接頭辞に入る：3.1 の注）。

## 1. 今の作りの確かめ（コードを読んだ。HEAD 7e38488）

### 1.1 A（子画面のマスタ）

| 見たもの | 結果 |
| --- | --- |
| `OrdTfShip.aspx` の `MasterPageFile` | `~/Aspx/Common/Master/footerScreen.master`（一覧 `OrdTf.aspx`・詳細 `OrdTfDetail.aspx` と同じ） |
| `footerScreen.master` が持つもの | ヘッダ（`<div class="page-header row">`。ロゴ・利用者名・Sign-out）、左メニュー（`<div class="nav-side-menu …">`。メニュー・受注一覧）、コンテンツ（`#contents` の `form#form1`。`cphHeaderScripts`・`ContentPlaceHolder_A`・`cphFooterScripts`）、フッタ部のメインボタン 5 つ（`#footer-buttons` の `btnMain1`〜`btnMain5`。`ClientIDMode="Static"`・`Text="－"`・`Enabled="false"`）、Open 棟梁の隠し項目（`<!--FxCode：add-start-->` の `ChildScreenType`・`ChildScreenUrl`・`CloseFlag`・`SubmitFlag`・`ScreenGuid`・`FxDialogStyle`・`BusinessDialogStyle`・`NormalScreenStyle`・`NormalScreenTarget`・`DialogFrameUrl`・`WindowGuid`・`RequestTicketGuid`）、`<body onload="Fx_Document_OnLoad();Fx_AdjustStyle();" onunload="Fx_Document_OnClose();">`、ページのフッタ（`<footer class="footer">`。「Powered by OpenTouryo」）、script（`Scripts.Render("~/bundles/touryo")`・`~/bundles/app`）、ScriptManager |
| 子画面（`OrdTfShip.aspx`）に出ているもの | 上のすべて。目で見る確認で、子画面にヘッダ・左メニュー・ページのフッタが出ることを作者が見つけた（対象の仕様 A） |
| 規約 | 「画面共通」：ダイアログ（WebForms の別のウィンドウの子画面を含む）は、ヘッダ・左メニュー・ページのフッタ（コピーライト等の帯）を持たず、コンテンツと、そのフッタ部のメインボタン 5 つだけにする。「WebForms」：子画面のページは子画面用の Master Page（コンテンツと、フッタ部のメインボタン 5 つだけ）を使う。サンプルの `testBlankScreen.master` は名前に反してヘッダ・左メニューを持つので使わない |
| 子画面用のマスタ | 無い（`Aspx/Common/Master/` にあるのは `footerScreen`・`sampleScreen`・`testBlankScreen`・`testBlankScreenNoJs` ほか。対象の仕様のとおり、ヘッダ・左メニューを持たないものは無い。`testBlankScreenNoJs.master` も持つ） |
| 現在のテスト | `OrdTfShipScreenTests`：SH-04（`一覧_出荷更新で別のウィンドウの子画面が開き親は覆われる`。子画面に `#footer-buttons #btnMain1〜5` が 1 つずつ・`#btnShipClose` は外）・SH-07（`表示_未出荷`）ほか。**ヘッダ・左メニュー・ページのフッタが無いことを確かめるものは無い** |
| 子画面のコード | `OrdTfShip.aspx.cs`：ハンドラ `UOC_footerScreen_btnMain1_Click`（131 行）・`UOC_footerScreen_btnMain2_Click`（199 行）。**ほかに `footerScreen` の語は無い**（確かめた） |
| ファイルの追加先（csproj） | `WebForms_Sample.csproj` に `Content`（`Aspx\Common\Master\footerScreen.master`。316 行）と `Compile`（`.master.cs`・`.master.designer.cs` に `DependentUpon`。414〜419 行）の組。新しいマスタも同じ形で足す（共通のレビューの観点の段 4） |

### 1.2 C（編集・出荷のクラスの仕掛け。**ケース 1 と違う所**）

| 見たもの | 編集のクラス（`OrdTfEditScreenTests.cs`） | 出荷のクラス（`OrdTfShipScreenTests.cs`） |
| --- | --- | --- |
| ファイルヘッダ | 無い（`using` から始まる。UTF-8 BOM） | ある（更新履歴の表。2026/12/07 まで） |
| 欄 `hookError`（`volatile`） | **仕掛けの直前にある**（2272〜2275 行。`private int routed; private int hookId;` の後。`<summary>` は「仕掛け（HookNavigationAsync）の中で起きた、…」と、名前が 1 つだけ） | 欄の並びの中（66〜68 行。`routed` の次） |
| `SetUp` | `hookError = null;`（48 行）。**`routed = 0; hookId = 0;` は `SetUp` に無く、仕掛けを使う各テストの先頭にある** | `hookError = null;`（76 行）。`routed = 0;` も `SetUp`（75 行） |
| `TearDown`（`CloseAsync` → `CleanUp` の**後**） | `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：" + hookError);`（69 行）。**文言は既にこのクラスの仕掛け 2 つの名前を並べている** | `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`（97 行） |
| `FinishRouteAsync` | **無い**（ケース 3 は部品を持たない） | **無い** |
| 仕掛けの `catch (Exception ex)` | 2 つ。どちらも `hookError = ex;` の後に、**部品を呼ばずに** `try { if (r != null) await route.FulfillAsync(…); else await route.ContinueAsync(); } catch (PlaywrightException) {…}` の 5 行：`HookSaveAsync`（2320 行付近。`catch` に説明のコメント）、`HookNavigationAsync`（2517 行付近。コメントつき） | 1 つ：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（1768 行付近。`dlg.RouteAsync`。子画面の POST のうち `Interlocked.Increment(ref routed) == target`〔確定 1・取消 2〕を捕まえる。コメントつき）。同じ 5 行 |
| `hookError` の使用箇所（grep） | 欄・`SetUp`・`TearDown`・上の 2 つの `catch` だけ | 欄・`SetUp`・`TearDown`・上の 1 つの `catch` だけ |
| 仕掛けを使うテスト（編集） | `HookSaveAsync`：`保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない`（`登録`・`編集`。2389 行）・`保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`（2567 行）の **2 つ**。`HookNavigationAsync`：`編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`（2584 行）の **1 つだけ**（ケース 1 にある `詳細の編集_出荷済と分かって…` はケース 3 に無い）。**`保存_ERR_CONFLICTの後の再読み込みで受注が消えるか…`（`削除`）は仕掛けを使わない**（顧客のロック `HoldCustomerLock` で窓を作る。2424〜2447 行） | 出荷：上の `確定_取消_…`（`確定`・`取消`） |
| csproj | SDK 形式。**新しい `.cs` は自動で入る** | 同左 |

差：ケース 1 は、編集のクラスに 3 つの仕掛け（うち 2 つが `FinishRouteAsync` を呼び、1 つが呼ばない）と private の `FinishRouteAsync` があった。**ケース 3 は、仕掛け 2 つとも呼ばない形で、削除する private の部品は無い**。

## 2. A：子画面にヘッダ・左メニュー・ページのフッタが無い（新しい期待）

### 2.1 ケース（`OrdTfShipScreenTests` に足す。表のとおりに書く）

根拠は規約（`cmn-framework.md`）。**`[Basis("規約：画面共通（ダイアログはヘッダ・左メニュー・ページのフッタを持たず、コンテンツとフッタ部のメインボタン 5 つだけ）")]`・`[Basis("規約：WebForms（子画面は子画面用の Master Page。サンプルの testBlankScreen.master は使わない）")]`** を、**CL-A-1 に付ける**（既存のテストの `Basis("規約：画面共通")` と同じ書き方）。**CL-A-2 には、下の表の根拠の列の 2 つの文**（`[Basis("規約：画面共通（ダイアログのフッタ部のメインボタン 5 つ）")]`・`[Basis("規約：WebForms（子画面用の Master Page はコンテンツとフッタ部のメインボタン 5 つを持つ）")]`）**を付ける**。テストの `[Basis]` は、この文のとおりに書く。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| CL-A-1 `子画面_ヘッダと左メニューとページのフッタが無い`（`[TestCase("一覧")]`・`[TestCase("詳細")]`。子画面を開く元が違っても同じ） | 規約：画面共通（ダイアログ）、規約：WebForms（子画面用の Master Page） | `Es`（未出荷の受注。SH-07 と同じ） | 一覧（顧客を検索）から、または詳細から出荷更新を押して子画面を開く（`OpenFromListAsync`・`OpenFromDetailAsync`）。**子画面の内容が出た後**（`OpenByAsync` が `#shipOrderId` の表示を待つ）に確かめる | **子画面（`dlg`）**：`.page-header` が 0 件・`.nav-side-menu` が 0 件・`footer` が 0 件。**同じ確かめが空の文書で通らないよう、同じテストの中で**：子画面に `#shipOrderId` が表示されている（`OpenByAsync` の待ち）。**セレクタが正しいことの確認（対照）**：親（`page`。子画面が開いている間も DOM に残る）に `.page-header`・`.nav-side-menu`・`footer` が 1 件ずつある（一覧・詳細とも `footerScreen.master`。1.1 の表） |
| CL-A-2 `子画面_コンテンツとフッタ部のメインボタン5つがある` | 規約：画面共通（ダイアログのフッタ部のメインボタン 5 つ）、規約：WebForms（子画面用の Master Page はコンテンツとフッタ部のメインボタン 5 つを持つ） | `Es` | 一覧から子画面を開く | **子画面**：`#footer-buttons #btnMain1`〜`#btnMain5` が 1 つずつあり表示されている（`form` の中。`dlg.Locator("form #footer-buttons #btnMain" + i)`）。コンテンツ（`h5` が「出荷ステータス更新」・`#messageArea` が 1 件・`#shipOrderId`・`#shipStockList` が表示。**出荷の入力項目 `#shipShippedDate`・`#shipShipVia`・`#shipFreight`〔SC-ORD-04-I05〜I07〕も `dlg` に表示されている**）。**閉じる（`#btnShipClose`）は 1 件あり `#footer-buttons` の外**（今のまま） |

- CL-A-1 は子画面の「ある」確かめを持たない（持たせると、実装が一部でも壊れたときの落ち方がぼやける）。「ある」は CL-A-2。
- 親の `.page-header`・`.nav-side-menu`・`footer` が 1 件ずつあることは、**実装の変更（子画面用のマスタ）が `footerScreen.master` を壊していないこと**の確かめも兼ねる。
- `ToHaveCountAsync(0)` は、`dlg` が閉じていないこと・読み込みの後であることを前提にする（`OpenByAsync` の待ちの後）。**時間切れで空の文書の状態では確かめない**。

### 2.2 段 2 の Red の見込み（今の `footerScreen.master` のせいで落ちる）

| ケース | 見込み |
| --- | --- |
| CL-A-1（`一覧`・`詳細` の 2 実行） | **子画面の `.page-header` が 1 件**あるので、`Expect(dlg.Locator(".page-header")).ToHaveCountAsync(0)` が `Expected: 0 ／ But was: 1`（`Expect "ToHaveCountAsync" Locator(".page-header")`。`PlaywrightException`。**ヘッダの `div.page-header`**）で落ちる。以降の `.nav-side-menu`・`footer` の行は、先の失敗で実行されない（Red の確かめは、実装の後の壊す確かめで、1 か所ずつ見る：2.3）。**対照の確かめが先に落ちない**ように、親の確かめ（`page`）は `dlg` の確かめより**前**に置く（落ちる理由が「親に無い」でなく「子画面にある」ことを確かめる） |
| CL-A-2 | **今の `footerScreen.master` は 5 つのボタンとコンテンツを持つので、最初から通る見込み**（ガード。**Red にならない**）。段 2 で「最初から通る」と報告し、実装の後の壊す確かめ（2.3）で、新しいマスタの該当箇所を壊して落ちることを確かめる |

### 2.3 実装の後の壊す確かめ（段 4。新しいマスタの該当箇所を 1 か所ずつ一時に足す・消す）

実装（`dialogScreen.master`）が決定どおり（子画面にヘッダなどが無い・5 つのボタンがある）で、CL-A-1・CL-A-2 が通る。**新しい期待がテストの側から効いていることを、実装の 1 か所ずつを一時に壊して確かめる**（TESTING 4-3。壊した箇所・落ちたケース・落ち方〔実際の値〕を結果に書く。戻した後の全件の結果も）：

| # | 壊し方（`dialogScreen.master` に一時に足す・消す） | 落ちるケース | 見込みの落ち方 |
| --- | --- | --- | --- |
| 1 | `<div class="page-header row"></div>` を `<body>` の直後に足す | CL-A-1（2 実行） | `.page-header` が `Expected: 0 ／ But was: 1` |
| 2 | `<div class="nav-side-menu"></div>` を足す | CL-A-1（2 実行） | `.nav-side-menu` が `Expected: 0 ／ But was: 1` |
| 3 | `<footer class="footer"></footer>` を足す | CL-A-1（2 実行） | `footer` が `Expected: 0 ／ But was: 1` |
| 4 | `btnMain5` を `form` の中に残したまま、`#footer-buttons` の `div` の外へ出す（`div` の閉じタグの後に移す） | CL-A-2（と SH-04・SH-07 など `#footer-buttons #btnMain` を見る既存のケース） | **前提：子画面は開く**（`#shipOrderId` が表示される。`btnMain5` は `form` の中にあり、`SetFooterButtons` の `GetMasterWebControl("btnMain5")` が取れる）。`form #footer-buttons #btnMain5` が `Expected: 1 ／ But was: 0` |
| 5 | `btnMain3` に `style="display:none"` を付ける（`CssClass` の外。ボタンは `#footer-buttons` の中・`form` の中に残す） | CL-A-2 | **前提：子画面は開く**。`Expect(dlg.Locator("form #footer-buttons #btnMain3")).ToBeVisibleAsync()` が `PlaywrightException : Locator expected to be visible`（`unexpected value "hidden"`）で落ちる。ボタンを消す壊し方は、子画面の初期処理が失敗する（下の注） |

- **壊し方の注（子画面がエラーにならず、CL-A-2 の期待だけが外れる壊し方にする）**：
  - **ボタンを消す壊し方は使わない**：`OrdTfShip.aspx.cs` の `SetFooterButtons`（314〜318 行）は `btnMain3`〜`btnMain5` を `GetMasterWebControl("btnMain" + i)` で取って `Enabled = false` にするので、ボタンが無いと子画面の初期処理が例外になり、`OpenByAsync` の `#shipOrderId` の待ち（60 秒）で落ちる（期待の値で落ちない）。
  - **`#footer-buttons` を `form` の外へ出す壊し方は使わない**：`runat="server"` のボタンが `form` の外にあると、ASP.NET が `VerifyRenderingInServerForm` で `HttpException` にする。**「`form` の中」は ASP.NET が保証するので、テストの側からは確かめない**（CL-A-2 のロケータの `form` は、構造を読みやすくするためのもので、これを壊す確かめは無い）。
- 戻したファイルは、更新時刻を今にしてから組み直して流す。`.master` は動的にコンパイルされるので、**IIS Express を起動し直してから**流す（古いコンパイルの結果を使わない）。
- **ビューの事前検証**（`.master` は `msbuild` が検証しない。共通の決まり）：実装の後に `aspnet_compiler -v / -p <Web のフォルダ>` を流して、新しいマスタ・`OrdTfShip.aspx` がコンパイルできることを確かめる。

### 2.4 守るもの（変えると既存のケースが落ちる）

子画面用のマスタに入れるものは対象の仕様のとおり：`form`（`runat="server"`・`defaultbutton="btnMain1"` を今のまま）、`ContentPlaceHolder_A`、フッタ部のメインボタン 5 つ（`#footer-buttons`・`btnMain1〜5` の id・`Text`・`Enabled` の既定・`CssClass` は今のまま）、`<!--FxCode：add-start-->` の隠し項目、ScriptManager（Web Forms のスクリプト）、`Scripts.Render("~/bundles/touryo")`・`~/bundles/app`、`cphHeaderScripts`・`cphFooterScripts`、`<body onload=… onunload=…>`。**持たないもの**：`.page-header`・`.nav-side-menu`・`<footer>`。既存の 65 件（子画面の確定・取消・二重送信 SH-52/53/60・処理中ダイアログ・閉じる・親の再読み込み SH-04〜）が、隠し項目・スクリプトの落としを見つける。

## 3. C：テストの仕掛けの部品を共通にまとめる（ケース 1 の形にそろえる）

### 3.1 まとめる先と形（ケース 1 の 2 章のとおり。実装の決定）

**`WebForms_Sample\WebForms_Sample.E2ETests\HookGuard.cs`（新規）**：`internal sealed class HookGuard`。**ケース 1 の `HookGuard.cs` と、名前空間（`WebForms_Sample.E2ETests`）と、`<summary>` の参照先だけが違い、ほかは同じ内容**（`Reset()`・`Error`〔volatile の `error`〕・`RecordAsync(Exception ex, IRoute route, IAPIResponse r)`・`public static FinishRouteAsync`。ファイルヘッダ・クラス名「HookGuard」・クラス日本語名・更新履歴 1 行〔作成日時 2026/12/08〕・UTF-8 BOM。`Assert` は入れない）。ケース 1 の `SubmitGuard.cs` と同じ階層。`WebForms_Sample.E2ETests` の `SubmitGuard.cs` は変えない。

- **違う所（参照先）**：ケース 1 の `<summary>` は「`docs/spec/test3-testfirst-OrdTfCleanup-mvc-tests.md` の 2 章」を指す。**ケース 3 は「`docs/spec/test3-testfirst-OrdTfCleanup-webforms-tests.md` の 3 章」を指す**（ケース 3 のテスト仕様の 3.1 に形を書いたので、自分のケースの仕様を指す）。
- **注**：ケース 1 の更新履歴の文は「新規作成（OrdTfCleanup。編集・出荷のクラスの仕掛けの部品をまとめた）」。ケース 3 も同じ文にする。

### 3.2 直す箇所

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | `HookGuard.cs`（新規） | 3.1 |
| 2 | **編集のクラスの欄**（2272〜2275 行付近）：`/// <summary>仕掛け（HookNavigationAsync）の中で起きた、…</summary>` と `private volatile Exception hookError;` | **今の位置のまま** `private readonly HookGuard hook = new HookGuard();` に替える。`<summary>` は「仕掛け（route）の中で起きた例外の控え（あれば TearDown で失敗にして、落ち方が原因を指すようにする）」の趣旨に直す（今の名前が `HookNavigationAsync` 1 つだけで、実際は 2 つの仕掛けが使う。名前を直す） |
| 3 | **出荷のクラスの欄**（67〜68 行） | `private readonly HookGuard hook = new HookGuard();` に替える。`<summary>` は同じ趣旨 |
| 4 | 両クラスの `[SetUp]`（編集 48 行・出荷 76 行） | `hookError = null;` を `hook.Reset();` に替える。**編集の `routed = 0; hookId = 0;` を `SetUp` へ移さない**（各テストの先頭にある。今のまま） |
| 5 | 両クラスの `[TearDown]`（編集 69 行・出荷 97 行） | **位置（`CleanUp` の後）・`if` の形・文言はそのまま**で、`hookError` を `hook.Error` に替える。編集は `仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：`（**既にこのクラスの仕掛けの名前を並べる形**。変えない）、出荷は `仕掛け（確定・取消の route）の中で例外が起きた：`（変えない）。**後片付けの前に `Assert.Fail` を置かない** |
| 6 | **private の `FinishRouteAsync`** | **無いので削除しない**（ケース 1 と違う所） |
| 7 | 仕掛けの `catch (Exception ex)`（編集 2 か所・出荷 1 か所） | 本体を `await hook.RecordAsync(ex, route, r);` の 1 行にする。`hookError = ex;` の行と、部品を呼ばずに書いていた 5 行（`try { if (r != null) … else … } catch (PlaywrightException) {…}`）は、`RecordAsync` に入る（同じ中身）。**`catch (Exception ex)` の説明のコメントは残す**。`try` の中の処理・`catch (PlaywrightException)` は 1 行も変えない。**編集の仕掛けは `r`（`HookSaveAsync`・`HookNavigationAsync` とも `IAPIResponse r = null;` を `try` の外に宣言している）を渡す。出荷の `r` も同じ** |
| 8 | 両クラスの `Assert.` を含む行の数 | 前後で同じ（#5 の 1 行を置き換えるだけ）。`git diff` で数えて確かめる |
| 9 | ファイルヘッダ | 出荷：更新履歴に 1 行足す（例：`2026/12/08  実装役  仕掛けの部品を HookGuard にまとめた（OrdTfCleanup）`。A のケースを足したことも同じ回なので、1 行にまとめてよい）。編集：ヘッダが無いので足さない |

- **ケース 1 との違い（1 件ずつ）**：
  - `FinishRouteAsync`：ケース 1 は 2 クラスに private の部品があり削除する。**ケース 3 は無い**。
  - `catch (Exception ex)`：ケース 1 は編集に 3 つ（2 つが部品を呼ぶ・1 つが呼ばない）。**ケース 3 は 2 つとも呼ばない形**（全部が 5 行 → 1 行）。
  - 編集の TearDown の文言：ケース 1 は `HookSaveAsync` だけの文言を 3 つの名前を並べる形に直す。**ケース 3 は既に 2 つの名前を並べている**ので変えない。
  - 欄の位置：ケース 1 は上の欄の並びの中。**ケース 3 の編集は仕掛けの直前**（今の位置のまま替える）。
  - `routed = 0; hookId = 0;`：ケース 3 の編集は各テストの先頭にある（`SetUp` へ移さない）。
  - 子画面：ケース 3 の出荷は `dlg.RouteAsync`（子画面の `IPage`）で、`page` でない。`RecordAsync` は `IRoute`・`IAPIResponse` だけを受け取るので、どちらの `IPage` でも使える。
- 文字コード：既存の `.cs` は UTF-8 BOM のまま。`HookGuard.cs` も BOM を付ける。書いた後に、制御文字が 0 件かを数える。`hookError` の語が 2 クラスに 1 件も残らない（grep で 0 件）。

## 4. 壊す確かめ

### 4.1 C（まとめた部品で、仕掛けの中で一時に例外を投げ、時間切れでなく TearDown の失敗が原因を指して落ちることを、両クラスで確かめてから消す）

**直した後に**、一時の行を足して流す（直す前の比較は取らない。22 回目の ShipHook ケース 3 の 8.1 に、直す前と直した後の実測がある）。一時の行（throw）は、いずれも `FetchAsync` の後・受注を消す（`act`・`DeleteOrder`）前に足し、`r` が成功の応答のまま route を終わらせる。

| 仕掛け | 一時の行を足す所 | 流すテスト | 見込み |
| --- | --- | --- | --- |
| 出荷（`dlg.RouteAsync`） | `try` の中、`TestData.DeleteOrder(e.O);` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` | `確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない` の `確定`・`取消`（2 実行） | 22 回目の「直した後」の実測と同じ：`PostAsync`・`ExpectDialogClosedAsync`・親の再読み込みは通り、**`Expect(Loc("#orderList")).ToBeVisibleAsync(Long)` の `PlaywrightException : Locator expected to be visible`（60 秒）で落ちる**（受注が残ったまま詳細に留まる）。**TearDown の失敗**：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`。落ちるまで各約 1 分 5 秒（`Long` の 60 秒を含む。時間切れ〔`TimeoutException`〕ではなく `Expect` の失敗）。**route が終わった目印**：`ExpectDialogClosedAsync` を通ること（子画面が閉じる）。直す前のような「`確定`はクリックの待ちの `TimeoutException`・`取消`は子画面が閉じない」の落ち方ではない |
| 編集 `HookSaveAsync` | `try` の中、`Match m = loc == null ? null : locationRe.Match(loc);` の次の行（`if (m != null && m.Success)` の前）に `throw new InvalidOperationException("壊す確かめ：HookSaveAsync");` | `保存_成功の後に詳細の表示で受注が消されていたら…` の **`編集` だけ**（`登録` は使わない：`act` の中で新しい受注 ID を `data.Track` するので、`act` を飛ばすと保存で作られた新しい受注が追跡されず、後片付けで消えず**テストのデータが残る**。ケース 1 と同じ） | `act` を飛ばすので受注は消えず、詳細に留まり、`Expect(Loc("#orderList")).ToBeVisibleAsync(Long)` の 60 秒で落ちる。**TearDown の失敗**：`仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookSaveAsync`。受注は `NewEditOrder` で作った行で追跡済み |
| 編集 `HookNavigationAsync` | `try` の中、`Match m = loc == null ? null : locationRe.Match(loc);` の次の行（`HookNavigationAsync` の方） | `編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`（1 実行） | `act` を飛ばすので受注は消えず、`ExpectBackToListAsync` の最初の `Expect(Loc("#orderList")).ToBeVisibleAsync(…)` で落ちる。**TearDown の失敗**：`…壊す確かめ：HookNavigationAsync`。**route が終わった目印**：`OpenEditAsync`（`GotoAsync`）が時間切れにならず返ること（終わらなければ `GotoAsync` が 60 秒で `TimeoutException`） |

- **目印（編集の `HookSaveAsync`。POST の仕掛け）**：`#orderList` の `Expect` の失敗と TearDown の失敗は、`RecordAsync` が route を終わらせない壊れ方でも、`r` を渡さず `ContinueAsync` で POST を送り直す壊れ方でも同じに出る。**一時の目印を足す**：編集の `TearDownAsync` の `context.CloseAsync()` の**前**に、`TestContext.Out.WriteLine("壊す確かめ：URL=" + page?.Url + " メッセージ=" + <#messageArea の innerText>);` を一時に 1 行足す（`#messageArea` は `try`・`catch` で取り、取れなければ「取れない」。Playwright の取得に短い時間切れを付ける）。**読み方**（Web Forms は保存が同じ URL のポストバックなので、URL だけでは見分けられない。**メッセージ領域と合わせて読む**）：
  - 正しく終わった場合（302 の応答が返り、詳細へ移った）：URL が `OrdTfDetail.aspx?id=<o>`。
  - 終わらない壊れ方：画面は `OrdTfEdit.aspx` のままで、`#messageArea` は空（応答が返らない）。
  - 送り直す壊れ方：サーバがコミット済みなので、送り直した保存が `ERR-CONFLICT` になり、`OrdTfEdit.aspx` のまま `#messageArea` に「他の利用者によって更新されています。…」が出る。
  - 目印は URL・メッセージの組。**結果に書く**。この 1 行も一時の行で、後で消す。
- **持ち越しの確かめ**：`hook` は `readonly` の欄で、NUnit の既定ではクラスの全テストが 1 つのインスタンスを共有するので、`hook.Reset()`（SetUp）が効いていることを確かめる。**編集の壊す確かめのスクリプトの中で、一時の行を通らないテストを、壊れたテストの後に流す**。**NUnit の実行順は名前順でなく、前もって決められない**（ケース 1 の結果。壊れた 2 件の後、持ち越しの 1 件の順に実際に流れた）ので、持ち越しの候補を 2 件同時に流し、**実行の順番（結果の開始時刻）で、壊れたテストの後に流れた方で確かめる**（どちらも壊れたテストの前になった場合は、候補を足して流し直す）。候補（仕掛けを使わない）：編集 `保存_ERR_CONFLICTの後の再読み込みで受注が消えるか出荷されても古いメッセージが次の画面に残らない` の `出荷済`・`顧客選択_顧客情報と出荷先の既定値`。出荷のクラスは、仕掛けを使わない `表示_未出荷` を流して同じ確かめをする（出荷のクラスの壊す確かめの後に流れた場合）。**通ったこと（TearDown の失敗が出ないこと）と実行の順番**を結果に書く。
- 結果に書くもの：実行ごとの、落ちた行・例外の型・メッセージ（省略しない）・TearDown の失敗の全文・落ちるまでの時間・目印。「`TimeoutException` でないこと」を合否の基準にしない（原因が TearDown の失敗に出ていること）。
- 後片付けが流れること：壊す確かめの前後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。**残ったら自分で消さずに止まって報告する**（残った行と消す SQL の案）。
- **一時の行を消す**：すべて消し、`git diff` に `壊す確かめ` が 0 件であること、残るのが 3 章の直しと A のケースだけであることを確かめる。**戻したファイルは、更新時刻を今にしてから組み直して流す**。
- 順番：1. 3 章の直しを入れ、ビルドが通ることを確かめる（A の実装は済んでいる前提で、または A の実装の前に C だけで）→ 2. 一時の行を足して、4.1 の実行（出荷 2・編集 2・持ち越し）を 1 回のスクリプトで流す → 3. 一時の行を消す → 4. 全件。

### 4.2 A（2.3）

実装の後に、2.3 の 5 つの壊し方を 1 か所ずつ流す（CL-A-1・CL-A-2 の落ち方）。

## 5. 全件（直し・壊す確かめを消した後）

- クラスごとに、`WebForms_Sample.E2ETests` の全クラスを流す：`OrdTfShipScreenTests`（65 件に CL-A-1 の 2 実行と CL-A-2 の 1 実行を足した 68 件）・`OrdTfEditScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`（件数は、流す前に `--list-tests` で数えて結果に書く）。**Web の組み直しの直後の初回は時間切れになりうる**（温め。20 回目の終わり 5）。そのときは揺れとして書く。
- 1 つのスクリプトを **1 回だけ**起動する。**起動の前に**、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセス（例：`C:\MultiPurposeAuthSite`・`C:\OpenTouryo\...\WS_sample` の `iisexpress`・`testhost`）が流しの前後に動いていたかを記録する。
- 流しの前後に `scripts\db-counts.ps1`：在庫の合計 3119・未出荷 21 が始めと同じ。
- **揺れ**（`TimeoutException` など期待以外の失敗）は、クラス名・テスト・メッセージを省略せずに書く。

## 6. 段 2（Red）の確かめ方（予定）

1. E2E のプロジェクトだけを `MSBuild.exe <csproj> -restore -nr:false` で組む（Web は変えていないので組み直さない）。
2. CL-A-1・CL-A-2 だけを流す（`--filter "Name~子画面_"`。CL-A-1 が 2 実行、CL-A-2 が 1 実行）。**CL-A-1 が 2 実行とも `.page-header` の `Expected: 0 ／ But was: 1` で落ち、CL-A-2 は最初から通る**ことを確かめる。落ち方は実際の値を書く。
3. 前後の件数。

## 7. 範囲外・申し送り

- ケース 3 に B（ケース 2）は無い。MVC の出荷ダイアログ・閉じる（`btnShipClose`）の置き場・`SubmitGuard.cs`・Windows Forms・`DEC-ORD-98`：範囲外（対象の仕様）。
- 実装の注意（段 3 の計画に書く。実装の決定でなく見込み）：**マスタ上のボタンのハンドラの名前は、マスタのファイル名が接頭辞に入る**（`UOC_<マスタ名>_<コントロール名>_<イベント名>`。`footerScreen.master.cs` の remarks）。`OrdTfShip.aspx.cs` の `UOC_footerScreen_btnMain1_Click`・`UOC_footerScreen_btnMain2_Click`（131・199 行）は、`UOC_dialogScreen_btnMain1_Click`・`UOC_dialogScreen_btnMain2_Click` に替える。**ほかに `footerScreen` の語は無い**。子画面用のマスタの `.cs` は `BaseMasterController` の派生（`footerScreen.master.cs` と同じ。`UserName` は子画面に利用者名の表示が無いので要らない）。
- 見つけたが直さないもの（決定のレポートの候補。仕掛けのほかに直したい所）：
  1. ケース 3 の編集のクラスの欄の `<summary>` は「仕掛け（HookNavigationAsync）…」で名前が 1 つだけだった（実際は 2 つの仕掛けが使う）。この回で趣旨を直す（3 章 #2）。
  2. `HookGuard.Error` は最後の例外だけを残す（ケース 1 と同じ）。
- **ほかのクラス（一覧・詳細・帳票）に仕掛けは無い**ので、`HookGuard` は編集・出荷の 2 クラスだけが使う。

## 8. 仕様の決定

**なし**（仕様・規約から決めることが無い。作り方の選択は 3 章と 7 章の実装の決定）。

## 9. 段 1 の結果

- 足すケース：A の CL-A-1（2 実行）・CL-A-2（1 実行）。**A は期待を足す（既存の期待は変えない。対象の仕様に従い、コミットに `Expectation-Change:` を付ける）。C は期待値の変更が無い**（TearDown の `Assert.Fail` の行は差し引き 0）。
- 実装の決定：`HookGuard`（ケース 1 の形。名前空間だけ違う）。ケース 3 の編集は TearDown の文言を変えない（既に並べている）。private の `FinishRouteAsync` は無い。
- 段 2：CL-A-1 が Red（`.page-header` が 1 件）、CL-A-2 は最初から通る（ガード。実装の後の壊す確かめで効くことを確かめる）。C は期待を変えないので Red は無い。
- 壊す確かめ：C は出荷 2 実行・編集 2 実行（`HookSaveAsync`・`HookNavigationAsync`）と持ち越し。A は 5 つの壊し方。

## 10. 申告・セルフレビュー（段 1）

- 申告：**あり（表に書いた）**：CL-A-2 は今の作りで最初から通る（Red にならない）。**期待の理由は「実装の後の壊す確かめ」で確かめる**（2.3）。
- セルフレビュー（自信の無い点）：
  1. CL-A-1 の「親にある」対照の確かめは、親が一覧・詳細のどちらでも `footerScreen.master` を使うこと（1.1 の表。`MasterPageFile` を grep で確かめた）を前提にする。`.page-header`・`.nav-side-menu` の 1 件ずつは `footerScreen.master` の実物から書いた。**実際の件数が 1 でない（CSS セレクタが他の要素にも当たる）場合は、段 2 で直す**（`footer` は `<footer>` 1 つ）。
  2. A の `footer` のセレクタが、子画面用のマスタの `#footer-buttons`（`div`）に当たらないこと（タグ名の `footer` と id の `footer-buttons` は別）。
  3. 編集の `HookSaveAsync` の壊す確かめの目印（URL＋`#messageArea`）は、Web Forms で送り直した保存が `ERR-CONFLICT` になる見込みで書いた（ケース 1 の MVC は、同じ見込みを実機では確かめていない）。実測が違えば結果に書く。
  4. 持ち越しの候補 2 件は、NUnit の順序が不定なため。両方が壊れたテストの前になる場合の流し直しを書いた。
  5. 出荷の子画面の壊す確かめの時間は、22 回目の実測（約 1 分 5 秒）から書いた。今回の実測が違えば結果に書く。

## 11. 段 2（Red）の結果（2026-12-08 15:46〜15:53。出荷のクラス `OrdTfShipScreenTests` の全件を 1 回だけ流した）

- 足したもの：`OrdTfShipScreenTests.cs` の「子画面の枠」の節に CL-A-1（`子画面_ヘッダと左メニューとページのフッタが無い`。`TestCase("一覧")`・`("詳細")`）・CL-A-2（`子画面_コンテンツとフッタ部のメインボタン5つがある`）。**表のとおり**（2.1）。差分は 47 行の追加だけで、削除行は無い。アプリ（`WebForms_Sample` の画面・マスタ）は変えていない。UTF-8 BOM は保たれ、E2E のプロジェクトだけを `MSBuild.exe -restore -nr:false` で組んだ（Web は組み直していない）。
- 結果：**68 件のうち 66 件合格・2 件失敗**（既存の 65 件はすべて合格。新しい 3 実行のうち CL-A-2 が合格、CL-A-1 が 2 実行とも失敗）。
- CL-A-1（`一覧`・`詳細` の 2 実行。15:50:07・15:50:15 開始。8 s・7 s）：**2 実行とも**、`OrdTfShipScreenTests.cs` 539 行の `Expect(dlg.Locator(".page-header")).ToHaveCountAsync(0)` で落ちた。
  ```text
  Microsoft.Playwright.PlaywrightException : Locator expected to have count '0'
  But was: '1'
  Call log:
    - Expect "ToHaveCountAsync" Locator(".page-header") with timeout 5000ms
    - waiting for Locator(".page-header")
      14 × locator resolved to 1 element
         - unexpected value "1"
  ```
  **見込みどおり**：子画面にヘッダの `div.page-header` が 1 件ある（今の `footerScreen.master`）。**対照の確かめ（親の `.page-header`・`.nav-side-menu`・`footer` が 1 件ずつ）は通っている**（落ちた行は `dlg` の行。親の行より後）。`.nav-side-menu`・`footer` の行は、先の失敗で実行されていない（実装の後の壊す確かめで見る：2.3 の #1〜#3）。**落ちる理由は「親に無い」でなく「子画面にある」**。
- CL-A-2（15:50:04 開始。2.9 s）：**最初から通った**（見込みどおり。ガード。申告済み）。実装の後の壊す確かめ（2.3 の #4・#5）で効くことを確かめる。
- 件数：流しの前後（15:46:50・15:52:56）とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。最大 ID 11077 のまま）。
- **揺れ 0**（`TimeoutException` なし。温めの時間切れも無し）。
- **プロセス**：起動の前に iisexpress・testhost・vstest.console・テストの `dotnet test` は 0 件。流しの前後の一覧（15:46:50・15:52:56）も空。リポジトリの外の E2E のプロセスは一覧に出なかった（流しの最中は見ていない）。

### 11.1 根拠の文をそろえた後の流し直し（CL-A-1・CL-A-2 の 3 実行）

CL-A-2 の `[Basis]` の文を、表の根拠の列と同じにした（コードの 1 行だけ。期待を確かめる行は変えていない）。
- 流し直し（15:56:00〜15:56:44。`--filter "Name~子画面_"`。E2E のプロジェクトだけ組み直した）：**3 実行のうち CL-A-2 が合格、CL-A-1 が 2 実行とも失敗**（11 の流しと同じ）。CL-A-1 は 2 実行とも 539 行の `Expect(dlg.Locator(".page-header")).ToHaveCountAsync(0)` で、`Locator expected to have count '0' ／ But was: '1'`（`Expect "ToHaveCountAsync" Locator(".page-header") with timeout 5000ms`・`14 × locator resolved to 1 element`）。落ち方は同じ。
- 件数：流しの前後（15:56:00・15:56:43）とも始めの値どおり。起動の前に iisexpress・testhost・vstest.console・テストの `dotnet test` は 0 件、流しの後の一覧も空。`TimeoutException` は 0。

## 12. 実装（段 3）・壊す確かめ・全件（段 4）の結果（2026-12-08 15:58〜16:52。計画：[docs/plan/test3-testfirst-OrdTfCleanup-webforms.md](../plan/test3-testfirst-OrdTfCleanup-webforms.md)）

### 12.1 実装

- **A**：`Aspx/Common/Master/dialogScreen.master`・`.cs`・`.designer.cs`（新規。UTF-8 BOM。`.cs` はファイルヘッダ付き）。`footerScreen.master` から、ヘッダ（`.page-header`）・左メニュー（`.nav-side-menu`）・ページのフッタ（`<footer>`）を除いた作り（`form#form1`〔`defaultbutton="btnMain1"`〕・ScriptManager・`ContentPlaceHolder_A`・`#footer-buttons` の `btnMain1`〜`5`・`<!--FxCode：add-start-->` の隠し項目 12 個・`bundles/touryo`・`bundles/app`・`cphHeaderScripts`・`cphFooterScripts`）。`OrdTfShip.aspx` の `MasterPageFile` を替え、`OrdTfShip.aspx.cs` のハンドラ名を `UOC_dialogScreen_btnMain1_Click`・`UOC_dialogScreen_btnMain2_Click` に替えた（更新履歴 1 行）。`WebForms_Sample.csproj` に `Content` 1・`Compile` 2（`DependentUpon`）を足した。`footerScreen.master`・それを使うほかの画面・親クラス 1・2・B層・D層は変えていない（`git status` に出ない）。
  - **実装の決定（計画に書いた）**：`<body onload>` から `Fx_AdjustStyle()` を外した（左メニューの位置を調整する関数。左メニューが無いと `.nav-side-menu` の offset が未定義になる）。コンテンツは `container-fluid` の `div#dialog-contents` で包んだ（`#contents` の CSS は左メニューの隣に浮かせるためのもの）。**子画面の見た目（余白・幅）は目で見る確認の対象**（テストは確かめない）。
  - Web を `msbuild WebForms_Sample.csproj /p:Configuration=Debug -nr:false` で組み（エラー 0）、**`aspnet_compiler -v / -p <Web のフォルダ>` を流して終了コード 0**（警告は既存の CS1685 だけ。新しい `.master`・`OrdTfShip.aspx` が通った）。
- **C**：`WebForms_Sample.E2ETests\HookGuard.cs`（新規。ケース 1 と名前空間・`<summary>` の参照先〔このテスト仕様の 3 章〕だけ違う）。編集・出荷のクラスの欄・SetUp・TearDown・仕掛けの `catch`（編集 2・出荷 1）を `hook` に替えた。TearDown の文言は変えていない（編集は `HookSaveAsync・HookNavigationAsync` を並べたまま）。出荷のファイルヘッダの更新履歴に 1 行足した。`hookError` は 0 件。
- **差分の確認**（HEAD＝67270fb と作業ツリーの比較）：`Assert.` の行（編集 76→76・出荷 162→162）・`Expect(`（470→470・336→336）・`Basis(`（85→85・65→65）・`[Test]`/`[TestCase`（22→22・11→11）の数は同じ。`Assert.`・`Expect(`・`Basis(`・`[Test` を含む変更行は、TearDown の `Assert.Fail` 2 行（`hookError` → `hook.Error`）だけ。制御文字 0 件。`CheckExpectationChange.ps1 -Proposed`（メッセージに `Expectation-Change:` を付けて検査）は、**期待値の変更を検出しない**（`Expectation-Change:` に付ける `Reviewed-with:` の警告と理由の書き方の警告だけ）。

### 12.2 A が通ること（15:58 の Web の組み直しの後。`Name~子画面_`。16:01:36〜16:01:43。3 実行）

CL-A-1（`一覧`・`詳細`）・CL-A-2 が **3 実行とも合格**（4.0 s・2.6 s・2.3 s）。

### 12.3 A の壊す確かめ（2.3。`dialogScreen.master` を 1 か所ずつ一時に変え、流してから戻した）

| # | 壊し方 | 落ちたケース | 落ち方（実際の値） |
| --- | --- | --- | --- |
| 1 | `<body>` の直後に `<div class="page-header row"></div>` | CL-A-1 の 2 実行（`一覧`・`詳細`。**1 回目は、Web の組み直しの直後の初回で、ログイン（`/Aspx/start/login.aspx`。この壊し方に関係の無い画面）が 180 秒で時間切れになった**〔揺れ。壊し方は効いていない〕。**流し直し**：16:08:40・16:08:52 開始、12 s・7 s） | 2 実行とも 540 行の `.page-header` が `Locator expected to have count '0' ／ But was: '1'`（`14 × locator resolved to 1 element`）。**子画面は開いていた**（`#shipOrderId` の待ちを通って 540 行に達した） |
| 2 | `<div class="nav-side-menu"></div>` | CL-A-1 の 2 実行（16:05:26・16:05:39 開始。13 s・8 s） | 541 行の `.nav-side-menu` が `Expected '0' ／ But was: '1'` |
| 3 | `<footer class="footer"></footer>` | CL-A-1 の 2 実行（16:06:07・16:06:21。14 s・7 s） | 542 行の `footer` が `Expected '0' ／ But was: '1'` |
| 4 | `btnMain5` を `form` の中に残して `#footer-buttons` の `div` の外へ出した | CL-A-2（16:06:53。13 s） | 556 行の `form #footer-buttons #btnMain5` が `Locator expected to have count '1' ／ But was: '0'`（`14 × locator resolved to 0 elements`）。**子画面は開いた**（`btnMain1`〜`btnMain4` の確かめを通って 556 行に達した） |
| 5 | `btnMain3` に `style="display:none"` | CL-A-2（16:07:25。13 s） | 557 行の `form #footer-buttons #btnMain3` が `Locator expected to be visible ／ unexpected value "hidden"`。**子画面は開いた**（`btnMain5` までのループを通って 557 行に達した） |

戻した後、`dialogScreen.master` に `page-header`・`nav-side-menu`・`<footer` の文字列は無い（grep 0 件）。

### 12.4 C の壊す確かめ（まとめた部品で、仕掛けの中で一時に例外を投げた。16:18:34〜16:24。一時の変更：出荷の `DeleteOrder` の直前・編集の `HookSaveAsync`・`HookNavigationAsync` の `Match m = …` の次に throw、編集の TearDown に URL とメッセージ領域の目印。Web は組み直さず、E2E のプロジェクトだけを組み直した）

6 件＋持ち越しの候補 2 件（8 実行）を 1 回のスクリプトで流した。**実行の順番と結果**（開始時刻順）：

| 開始 | テスト | 結果 | 時間 |
| --- | --- | --- | --- |
| 16:19:05 | 持ち越しの候補 `顧客選択_顧客情報と出荷先の既定値` | 合格（壊れたテストより**前**。確かめにならない） | 6.7 s |
| 16:19:12 | 編集 `編集_開いた時点で出荷済で…`（`HookNavigationAsync`） | **失敗** | 1 分 4.6 秒 |
| 16:20:17 | **持ち越し** `保存_ERR_CONFLICTの後の再読み込みで…("出荷済")`（編集のクラス。仕掛けを使わない） | **合格**（`HookNavigationAsync` が壊れたテストの**後**。TearDown の失敗なし） | 5.0 s |
| 16:20:22 | 編集 `保存_成功の後に詳細の表示で…("編集")`（`HookSaveAsync`） | **失敗** | 1 分 5.4 秒 |
| 16:21:27 | 出荷 `確定_取消_…("確定")` | **失敗** | 1 分 12.1 秒 |
| 16:22:39 | 出荷 `確定_取消_…("取消")` | **失敗** | 1 分 9.8 秒 |
| 16:23:49 | **持ち越し（出荷）** `表示_未出荷で配送業者が未設定なら未選択`・`表示_未出荷`（仕掛けを使わない。16:23:53） | **合格**（出荷の壊れたテストの**後**。TearDown の失敗なし） | 3.7 s・3.6 s |

- **落ち方（4 実行とも同じ形）**：1 つ目の失敗が `Expect(Loc("#orderList")).ToBeVisibleAsync(Long)` の `Microsoft.Playwright.PlaywrightException : Locator expected to be visible ／ Error: element(s) not found`（`Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 60000ms`。受注が残ったまま詳細に留まる）。2 つ目が TearDown の失敗：
  - `HookSaveAsync`：`仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookSaveAsync`（仕掛けのスタックの 2307 行〔一時の行〕、TearDown の 70 行）。
  - `HookNavigationAsync`：`…壊す確かめ：HookNavigationAsync`（2497 行・70 行）。
  - 出荷：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（1807 行・TearDown の 98 行）。
  - **`TimeoutException` は 0**。時間は `Long`（60 秒）の本体の待ちを含む（22 回目の実測〔約 1 分 5 秒〕と同じ）。
- **目印（route が応答で終わったこと）**：
  - `HookSaveAsync`：落ちた時点の URL が `…/Aspx/OrdTf/OrdTfDetail.aspx?id=<o>`、メッセージ領域が `受注 ID <o> を保存しました。`（302 の応答が返って詳細へ移った。終わらない壊れ方〔`OrdTfEdit.aspx` のまま・メッセージ空〕でも、送り直す壊れ方〔`OrdTfEdit.aspx` のまま・「他の利用者によって更新されています。…」〕でもない）。
  - `HookNavigationAsync`：`OpenEditAsync`（`GotoAsync`）が時間切れにならず返り、URL が `OrdTfDetail.aspx?id=<o>`・メッセージ領域が `出荷済の受注は編集できません。`（応答が返った）。
  - 出荷：`ExpectDialogClosedAsync` を通って（子画面が閉じて）、`#orderList` の待ちで落ちた。直す前のような「`確定`はクリックの待ちの `TimeoutException`・`取消`は子画面が閉じない」の落ち方ではない。
- 件数：壊す確かめの前後（16:18:23・16:24:08）とも始めの値どおり。後片付けは流れ、残った行は無い。一時の変更は結果を取った後に戻し、`git diff` に `壊す確かめ` が 0 件。戻した後に更新時刻を今にして組み直した。
- **外のプロセス**：この流しの最後（16:23:31 と 16:24:03）に、`C:\MultiPurposeAuthSite\root\programs\Tests\E2ETests\Result\applicationhost*.config` の `iisexpress`（`/site:MPAS48`）が 2 つ起動した（このリポジトリの外の E2E。別のポート。この流しの結果に影響は見えない）。

### 12.5 全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動。起動の前に、このリポジトリのテストのプロセス〔iisexpress〔WebForms_Sample のもの〕・testhost・vstest.console・`dotnet test`〕が無いことを確かめた。E2E のプロジェクトは組み直し済み）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfShipScreenTests` | 16:24:50〜16:30:04 | 68/68 合格（**子画面の A のケース 3 実行〔CL-A-1 の 2 実行・CL-A-2〕を含む**） |
| `OrdTfEditScreenTests` | 16:30:06〜16:38:04 | 96/96 合格 |
| `OrdTfScreenTests` | 16:38:05〜16:46:16 | 85/85 合格 |
| `OrdTfDetailScreenTests` | 16:46:17〜16:50:33 | 39/39 合格 |
| `OrdTfReportScreenTests` | 16:50:33〜16:52:27 | 27/27 合格 |

- **揺れ 0**（失敗・`TimeoutException` なし）。件数は流しの前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。最大 ID 11077 のまま）。
- **外のプロセス**：`C:\MultiPurposeAuthSite` の E2E の `iisexpress`（2 つずつ。PID は流しごとに替わり、`/site:MPAS48`）が、出荷〜一覧のクラスの流しの前後（16:24:50〜16:46:17 の各スナップショット）に動いていた。**詳細のクラスの流しの前後（16:50:33）以降は無かった**。重なりの影響（時間切れ・失敗）は見えない。流しの最中は見ていない。
- 壊す確かめの 1 回目（12.3 の #1）の 180 秒のログインの時間切れは、Web の組み直しの直後の初回（温め）。全件の流しは、その後の流しなので、温めの揺れは出なかった。
