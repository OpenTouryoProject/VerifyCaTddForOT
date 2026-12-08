# テスト仕様：受注管理の 3 ケースの片付け（OrdTfCleanup）・ケース 2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@7b2e906（ブランチ proxy/ord-management。`git log -1` で確かめた。**段 1 の承認の後に決定記録 `DEC-ORD-99` が加わり、1749953 から 7b2e906 に更新した。差分は `LLD/Decisions/Orders.md` の `DEC-ORD-99` と `LLD/Decisions.md` の件数だけで、B・C の期待は変わらない**）。B の新しい期待は決定記録 `LLD/Decisions/Orders.md` の `DEC-ORD-97`（帳票種別の表示名と必須の印）と、画面定義書 `SC-ORD-05-I01`（必須 ○）・規約（共通仕様 4 節。必須項目は表示名の末尾に「＊」。[cmn-framework.md](./cmn-framework.md) 135 行）に由来する。C は作り方の整理で、期待を変えない。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfCleanup](./test3-testfirst-OrdTfCleanup.md)（ケース 2 は **B と C**。A はケース 3）。決定の記録：[決定のレポート](./test3-testfirst-OrdTfCleanup-decisions.md)（3 ケースで 1 つ。司令役が書く）。
承認された形：[ケース 1 のテスト仕様](./test3-testfirst-OrdTfCleanup-mvc-tests.md)（C。`HookGuard.cs`・壊す確かめの目印・持ち越しの確かめ。7e38488）、[ケース 3 のテスト仕様](./test3-testfirst-OrdTfCleanup-webforms-tests.md)（C のうち、private の `FinishRouteAsync` が無い出荷のクラス・部品を呼ばない 5 行の `catch` を持つ編集のクラス。d02b56a）、B の期待の写し元は[ケース 1 の帳票のテスト仕様](./test3-testfirst-OrdTfReportCase13-mvc-tests.md)の RC-1・RC-2・RC-15（23 回目。`DEC-ORD-97` を決めた回）。
あわせて読んだ：[OrdTfReport ケース 2 のテスト仕様](./test3-testfirst-OrdTfReport-mvc-core-tests.md)（4 回目。帳票の画面の作成）、[目で見る確認の一覧](../plan/test3-testfirst-OrdTf-visual-check.md)。

## 0. 進め方の前提

- **アプリの変更は B だけ**：`MVC_Sample_Core\MVC_Sample\Views\OrdTf\Report.cshtml` に表示名（`<label id="reportTypeLabel" for="reportType">帳票種別＊</label>`）を足し、`@media print` で隠す並びに `#reportTypeLabel` を足す。B層・D層・SQL・`Shared\`・`ordtf-report.js`・共通のレイアウト（`_Layout.cshtml`）・共通の CSS/JS・親クラス 1・2・ほかの画面は変えない。B層のテストは足さない・流さない。
- **テストの変更**：
  - B：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfReportScreenTests.cs` の既存の 3 テストの**期待を足す**（2 章）。新しいテストのメソッドは足さない。
  - C：`MVC_Sample_Core\MVC_Sample.E2ETests\HookGuard.cs`（新規。ケース 1 と同じ内容で、`<summary>` の参照先だけ違う）を作り、編集・出荷の 2 クラスの仕掛けの部品を替える（3 章）。
- **既存の期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・`[Test]`・テストの名前は、B で足す行と、下の 1 つの例外のほかは 1 行も変えない**。B の差分に、足す行・直す行（2.1 の表）以外の増減があれば差し戻し。
  - **C の例外が 1 つある**：TearDown の `Assert.Fail(...)` の行は、今の位置・形で残し、中の変数（`hookError` → `hook.Error`）だけを替える（検出器の「検証の削除」は `\bAssert\s*\.` を含む行をファイルごとの差し引きで数える。`HookGuard` に `Assert` を入れず各クラスに残す理由はケース 1 の 0 章と同じ）。
- 期待値の変更：**B は期待を足す**（既存の期待は変えない。対象の仕様に従い、コミットに `Expectation-Change:` を付ける。候補の文面は 9 章）。**C は期待値の変更が無い**。
- 設定の実物を読んだ（`MVC_Sample_Core\MVC_Sample\appsettings.json` は使わない・触らない）：このケースの E2E は、`AppHost.cs` が `dotnet run --no-launch-profile --urls <空きポート>`（`ASPNETCORE_ENVIRONMENT=Development`）でアプリを起動する（テストの間だけ）。**ビュー（`.cshtml`）は `dotnet run` のビルドで一緒にコンパイルされる**（Core。net48 の MVC と違い、ビューの構文エラーはビルドで分かる）。アプリの組み直しは別に要らず、変更後の最初の流しの起動が 3 分の上限までかかりうる。

## 1. 今の作りの確かめ（コードを読んだ。HEAD d02b56a）

### 1.1 B（帳票種別の表示名）

| 見たもの | ケース 1（`MVC_Sample`。直し済み） | ケース 2（`MVC_Sample_Core`。今の作り） |
| --- | --- | --- |
| `Views/OrdTf/Report.cshtml` の帳票種別（I01）の周り | `<div class="mb-3">` の先頭に `<label id="reportTypeLabel" for="reportType">帳票種別＊</label>`（56 行）、続いて `<select id="reportType">`・印刷・戻る | `<div class="mb-3">` の先頭が `<select id="reportType">`。**表示名は無い**（`grep reportTypeLabel` が 0 件）。ビューの更新履歴の最後は 2026/11/30 |
| `@media print` で隠す並び | `#reportType, #reportTypeLabel, #btnPrint, #btnBack, .page-header, .nav-side-menu, #footer-buttons`（37 行） | `#reportType, #btnPrint, #btnBack, .page-header, .nav-side-menu, #footer-buttons`（`#reportTypeLabel` が無い） |
| `帳票_納品書の表示`（RC-1 相当） | `OpenReportAsync` の次に `#reportTypeLabel` の `ToBeVisibleAsync`・`ToHaveTextAsync("帳票種別＊")` の 2 行（252〜253 行）。`[Basis]` に `DEC-ORD-97` | **2 行とも無い**。`[Basis]`（194 行）に `DEC-ORD-97` が無い。最初の行は `#reportTitle` の `ToHaveTextAsync("納品書")`（201 行） |
| `帳票_請求書の表示`（RC-2 相当） | 同じ 2 行（285〜286 行）。`[Basis]` に `DEC-ORD-97` | **2 行とも無い**。`[Basis]`（224〜225 行）に `DEC-ORD-97` が無い |
| `印刷_印刷メディアでは操作用の要素を除く`（RC-15 相当。TestCase `delivery`・`invoice`） | `operations = { "#reportType", "#reportTypeLabel", "#btnPrint", "#btnBack", ".page-header", ".nav-side-menu" }`（574 行）。`[Basis]` に `DEC-ORD-97` | `operations = { "#reportType", "#btnPrint", "#btnBack", ".page-header", ".nav-side-menu" }`（466 行。`#reportTypeLabel` が無い）。`[Basis]`（460 行）に `DEC-ORD-97` が無い |
| 印刷の切替後の表示のテスト（RC-17 相当：`印刷_切り替えた後の表示内容で印刷される`・`ExpectPrintAsync`） | あり（`#reportTypeLabel` の `ToBeHiddenAsync` を含む。622 行） | **無い**（ケース 2 は 4 回目に作り、23 回目より前。この回の範囲は RC-1・RC-2・RC-15 の 3 つ。**足さない**：7 章） |
| `ordtf-report.js` | `#reportType` の変更で表示を切り替える | 同じ（`#reportTypeLabel` に触れない。`grep` で `label` が 0 件）。**変えない** |
| 帳票のクラス | 27 件 | **21 件**（`--list-tests` で数えた。流す前の件数） |

### 1.2 C（編集・出荷のクラスの仕掛け。**ケース 1・3 と違う所**）

`MVC_Sample_Core\MVC_Sample.E2ETests\` の `OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`。**どちらもファイルヘッダが無い**（`using` から始まり、UTF-8 BOM つき）。名前空間は `MVC_Sample.E2ETests`（ケース 1 と同じ名前。プロジェクトのフォルダが別）。

| 見たもの | 編集のクラス | 出荷のクラス |
| --- | --- | --- |
| 欄 | **仕掛けの部品の節の中**：`/// <summary>仕掛けの中で起きた、…</summary>` と `private volatile Exception hookError;`（2325〜2326 行。`LocationOf` の直前）。上の欄の並びには `private int routed; private int hookId;`（49〜50 行。**`hookId` は volatile でない**） | 上の欄の並び：`private int routed; private int hooked;` の次に `<summary>` と `private volatile Exception hookError;`（50〜51 行） |
| `[SetUp]` | `routed = 0; hookId = 0; hookError = null;`（58〜60 行。続けて並ぶ） | `routed = 0; hooked = 0; hookError = null;`（59〜61 行。続けて並ぶ） |
| `[TearDown]`（`context.CloseAsync()` → `data.CleanUp()` の**後**） | `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：" + hookError);`（85 行。**文言は既に 3 つの仕掛けの名前を並べている**） | `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`（86 行） |
| private の `FinishRouteAsync(IRoute route, IAPIResponse r)` | **あり**（`private static async Task`。`<summary>` つき。2336〜2345 行。`r != null` なら `FulfillAsync`、無ければ `ContinueAsync`。`PlaywrightException` は無視） | **無い**（ケース 3 と同じ。ケース 1 と違う所） |
| 仕掛けの `catch (Exception ex)` | **3 つ**：①`HookSaveAsync`（2184〜2194 行。**部品を呼ばず**、中で `hookError = ex;` と `try { if (r != null) FulfillAsync … else ContinueAsync } catch (PlaywrightException)` の 5 行を書く。説明のコメントが 2186 行）、②`HookNavigationAsync`（2376 行。`hookError = ex; await FinishRouteAsync(route, r);` を 1 行に書く）、③`HookSaveThenEditAsync`（2417 行。`hookError = ex; await FinishRouteAsync(route, r1);`。**`send` は `try` の中で宣言していて `catch` から見えないので、`r1` を渡す**） | **1 つ**（1301〜1311 行）：①と同じ 5 行の書き方（コメントつき）。`r` を渡す |
| `hookError` を使う箇所（grep。HEAD） | 欄・SetUp・TearDown・上の 3 つの `catch` の 6 件 | 欄・SetUp・TearDown・上の 1 つの `catch` の 4 件 |
| ほかのクラス（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`・`SubmitGuard`） | 仕掛けの `hookError`・`FinishRouteAsync` は無い（ケース 1 と同じ） | 同左 |
| csproj | `MVC_Sample.E2ETests.csproj` は SDK 形式（`Microsoft.NET.Sdk`・net10.0）。**新しい `.cs` は自動で入る** | 同左 |

## 2. B：帳票種別の表示名と印刷での除外（新しい期待。決定記録 `DEC-ORD-97`）

### 2.1 足す期待（`OrdTfReportScreenTests` の既存の 3 テストに足す。表のとおりに書く）

**ケース 1 の RC-1・RC-2・RC-15（[ケース 1 の帳票のテスト仕様](./test3-testfirst-OrdTfReportCase13-mvc-tests.md) 202・203・231 行）の `DEC-ORD-97` の部分を、ケース 2 の同じ形のテストに 1 件ずつ写す**。写し元の期待は、`#reportTypeLabel` が可視で「帳票種別＊」であること（RC-1・RC-2）と、印刷メディアで `#reportTypeLabel` が不可視になること（RC-15）。写し元の `Expect(` の行を突き合わせて書いた（下の「突き合わせ」）。

| # | テスト（ケース 2 の今の名前・行） | 実行 | 足す・直す箇所 | 根拠 |
| --- | --- | --- | --- | --- |
| B-1 | `帳票_納品書の表示`（191 行〜） | 1 | **`OpenReportAsync(r.OrderId, "delivery");`（199 行）の次、`#reportTitle` の確かめ（201 行）の前に 2 行足す**：`await Expect(Loc("#reportTypeLabel")).ToBeVisibleAsync();`・`await Expect(Loc("#reportTypeLabel")).ToHaveTextAsync("帳票種別＊");`。**`[Basis]` に `Basis("DEC-ORD-97")` を足す**（194 行。`DEC-ORD-68` の次） | `DEC-ORD-97`（表示名「帳票種別＊」を出す）、`SC-ORD-05-I01`（必須 ○。既に付いている）、共通仕様 4 節（必須項目は表示名の末尾に「＊」） |
| B-2 | `帳票_請求書の表示`（224 行〜） | 1 | **`OpenReportAsync(r.OrderId, "invoice");` の次、`#reportTitle` の確かめの前に同じ 2 行を足す**。**`[Basis]` に `Basis("DEC-ORD-97")` を足す**（225 行。`DEC-ORD-68` の次） | 同上 |
| B-3 | `印刷_印刷メディアでは操作用の要素を除く`（460 行〜。TestCase `delivery`・`invoice`） | 2 | **`string[] operations` に `"#reportTypeLabel"` を足す**（`"#reportType"` の次。ケース 1 と同じ並び）：`{ "#reportType", "#reportTypeLabel", "#btnPrint", "#btnBack", ".page-header", ".nav-side-menu" }`（466 行）。**`[Basis]` に `Basis("DEC-ORD-97")` を足す**（460 行。`SC-ORD-05-B02` の次）。**`Expect(` の行は増やさない**（`foreach (string s in operations)` の 3 つのループが、画面のメディアで可視・印刷メディアで不可視・画面に戻して可視を、`#reportTypeLabel` にも当てる） | `DEC-ORD-97`（印刷では表示名も `I01` と一緒に除く）、`EV-ORD-503` 手順 1 |

- **新しい `Expect(` の行は 4 行**（B-1・B-2 に 2 行ずつ）。**`Basis(` の行**：B-1・B-2・B-3 の 3 行を、`DEC-ORD-97` を足して書き直す（削除 1＋追加 1 が 3 組。ファイルごとの差し引きは 0）。`operations` の行（`Expect(` も `Assert.` も含まない）を 1 行書き直す。
- **ケース 2 のほかのテスト・メソッド・ヘルパーは変えない**。B-1・B-2 は `帳票_納品書の表示`・`帳票_請求書の表示` の中の期待の追加で、**テストの名前・`[Test]`・`TestCase` は変えない**。
- **ケース 1 との突き合わせ（1 件ずつ）**：

| 写し元（ケース 1） | ケース 2 の今 | 足すか |
| --- | --- | --- |
| RC-1：`#reportTypeLabel` が可視で「帳票種別＊」 | 無い | **足す**（B-1。`ToBeVisibleAsync`。**`ToBeEnabledAsync` では足りない**：非表示でも通る） |
| RC-1：`[Basis]` の `DEC-ORD-97` | 無い | **足す**（B-1） |
| RC-1：`[Basis]` の `DEC-ORD-65` | 無い | 足さない（B ではない。`DEC-ORD-65` は帳票の別の決定で、ケース 2 の 4 回目〔4 章〕の範囲） |
| RC-2：`#reportTypeLabel` が可視で「帳票種別＊」 | 無い | **足す**（B-2） |
| RC-2：`[Basis]` の `DEC-ORD-97` | 無い | **足す**（B-2） |
| RC-15：`operations` に `#reportTypeLabel`・`[Basis]` の `DEC-ORD-97` | 無い | **足す**（B-3） |
| RC-15：`[Basis]` の `共通のヘッダ・メニュー` | 無い | 足さない（B ではない。今のケース 2 の根拠の書き方のまま） |
| RC-17（印刷の切替後の表示）：`#reportTypeLabel` が不可視 | テストが無い | **足さない**（テストが無い。この回の範囲は RC-1・RC-2・RC-15 の 3 つ。7 章） |
| 表示名と `#reportType` が「並んで」可視（ケース 1 のテスト仕様 56 行の UI の契約）、表示名が `#reportType` の表示名として関連づくこと（`for="reportType"`） | — | **期待にしない（`DEC-ORD-99`。8 章 D-1 で決まった）**。関連づけは仕様にしない（`DEC-ORD-97` が決めたのは、表示名を出すことと、印刷で除くことだけ）。ケース 1 のテスト（252〜253・285〜286 行）も可視と文言だけ。B-1・B-2 の形は変えない（関連づけは仕様にしないので、実装が `for="reportType"` を付けるかは実装の決定で、ケース 1・3 と同じ形にそろえる。テストは確かめない。代行の答えの補足：決定のレポートの決定 1 の「判断」の欄） |

### 2.2 段 2 の Red の見込み（今の `Report.cshtml` に表示名が無いために落ちる）

`OrdTfReportScreenTests` の全件（21 件）を 1 回だけ流す（6 章）。**4 実行が落ち、17 件は通る**（見込み。実際の値は段 2 の報告に書く）：

| テスト | 実行 | 落ちる Expect | 落ち方（見込み） |
| --- | --- | --- | --- |
| `帳票_納品書の表示`（B-1） | 1 | 追加した 1 行目 `Expect(Loc("#reportTypeLabel")).ToBeVisibleAsync()` | `Microsoft.Playwright.PlaywrightException : Locator expected to be visible ／ Error: element(s) not found`（`Expect "ToBeVisibleAsync" Locator("#reportTypeLabel") with timeout 5000ms`。`SetDefaultTimeout(5000)`）。**要素が無いことが理由**（`hidden` でも別の文言でもない）。2 行目（`ToHaveTextAsync("帳票種別＊")`）には到達しない |
| `帳票_請求書の表示`（B-2） | 1 | 同上 | 同上 |
| `印刷_印刷メディアでは操作用の要素を除く`（B-3） | 2（`delivery`・`invoice`） | 画面のメディアの（1）の `foreach (string s in operations) await Expect(Loc(s)).ToBeVisibleAsync();`：`#reportType` は通り、**`#reportTypeLabel` で落ちる** | 同じ `element(s) not found`。**（2）の「印刷メディアで不可視」までは到達しない**（印刷での除外が効くかは、実装の後の壊す確かめで確かめる：2.3 の #2） |

- **この Red は、期待どおりの理由（表示名が無い）で落ちる**ことを、失敗メッセージ（`element(s) not found`・`#reportTypeLabel`）で確かめる。落ちる行の番号も書く。
- **通る 17 件**（4 件以外）は、B と無関係のテストなので落ちない（`#reportType` の選択・タイトル・メインボタン・遷移・戻る・メッセージなど）。**1 件でも別の理由で落ちたら、揺れとして書く**。
- 期待は仕様（`DEC-ORD-97`・`SC-ORD-05-I01`・共通仕様 4 節）から起こしたので、**今の作りに合わせて期待を弱めない**。

### 2.3 実装の後の壊す確かめ（段 4。`Report.cshtml` を 1 か所ずつ一時に変え、流してから戻す）

実装（段 3）の後、**3 つの壊し方**を 1 つずつ、`OrdTfReportScreenTests` の該当テストだけを流して確かめる（`--filter "Name~帳票_納品書の表示|Name~帳票_請求書の表示|Name~印刷_印刷メディアでは操作用の要素を除く"` など）。**一時の変更は結果を取ったら戻し、`git diff` に壊した形が残らないことを確かめ、戻したファイルは更新時刻を今にしてから流す**。

| # | 壊し方（`Report.cshtml`） | 落ちるテスト・実行（見込み） | 落ち方（見込み） | 効くこと |
| --- | --- | --- | --- | --- |
| 1 | 表示名の文言から「＊」を外す（`帳票種別`） | B-1・B-2（2 実行） | 追加した 2 行目 `ToHaveTextAsync("帳票種別＊")`：`Expected string: "帳票種別＊" ／ Received string: "帳票種別"` | 「＊」の確かめ（`ToHaveTextAsync`。可視だけでは通ってしまう） |
| 2 | `@media print` の並びから `#reportTypeLabel` を外す | B-3（2 実行：`delivery`・`invoice`） | 印刷メディアの（2）の `Expect(Loc(s)).ToBeHiddenAsync()` が `#reportTypeLabel` で `Locator expected to be hidden`（`unexpected value "visible"`）。**画面のメディアの（1）は通り、`#reportType` の不可視までは通る** | **印刷で表示名も除く**（決定記録の「見出しだけが印刷に残る」を防ぐ）。Red では到達しない箇所 |
| 3 | 表示名に `style="display:none"` を付ける（画面で見えない） | B-1・B-2・B-3（4 実行） | B-1・B-2：追加した 1 行目 `ToBeVisibleAsync` が `Locator expected to be visible ／ unexpected value "hidden"`。B-3：（1）の `ToBeVisibleAsync` が `#reportTypeLabel` で同じ | 「可視」の確かめ（要素が在るだけでは通らない） |

- 実際の値（落ちた行・メッセージ・時間）は、段 4 の結果に書く。**見込みと違えば、落ち方を直す根拠にせず、確かめ方（壊し方・期待）を直す**。

### 2.4 守るもの（変えると既存のケースが落ちる）

- 帳票の既存のテストが見る要素（`#reportType`・`#reportTitle`・`#btnPrint`・`#btnBack`・`#footer-buttons`・`#btnMain1`〜`5`・`#messageArea`・`#reportBody` の中）の id・構造は変えない。表示名は `<div class="mb-3">` の中の先頭（`<select id="reportType">` の前）に足し、`#reportBody` の中・メインボタン・共通メッセージ領域には触れない（ケース 1 と同じ位置）。
- `印刷_フッタのボタンも除く`・`帳票_メインボタン`（`#contents` の下に `#btnMain*` があること）・`詳細_帳票ボタンで帳票へ遷移する`（`#reportType` の値）は変えない。

## 3. C：テストの仕掛けの部品を共通にまとめる（ケース 1・3 の形にそろえる）

### 3.1 まとめる先と形（ケース 1 の 2 章のとおり。実装の決定）

**`MVC_Sample_Core\MVC_Sample.E2ETests\HookGuard.cs`（新規）**：`internal sealed class HookGuard`（`Reset()`・`Error`〔volatile の `error`〕・`RecordAsync(Exception ex, IRoute route, IAPIResponse r)`・`public static FinishRouteAsync`。ファイルヘッダ・クラス名「HookGuard」・クラス日本語名「仕掛け（route）の中の例外の控え（E2E の補助）」・更新履歴 1 行〔作成日時 2026/12/08。「新規作成（OrdTfCleanup。編集・出荷のクラスの仕掛けの部品をまとめた）」〕・UTF-8 BOM。`Assert` は入れない）。`SubmitGuard.cs` と同じ階層。`SubmitGuard.cs` は変えない。

- **ケース 1 の `HookGuard.cs`（`MVC_Sample\MVC_Sample.E2ETests\HookGuard.cs`）と、`<summary>` の参照先だけが違い、ほかは同じ内容**（名前空間は両方 `MVC_Sample.E2ETests`）。ケース 1 は「`docs/spec/test3-testfirst-OrdTfCleanup-mvc-tests.md` の 2 章」を指す。**ケース 2 は「`docs/spec/test3-testfirst-OrdTfCleanup-mvc-core-tests.md` の 3 章」を指す**（このテスト仕様の 3.1 に形を書いたので、自分のケースの仕様を指す）。
- 形（コード）はケース 1 の 2 章のとおり。ケース 1 の `HookGuard.cs` を写してから、参照先の 1 か所だけを替える（写した後に差分を取って、その 1 行だけが違うことを確かめる）。

### 3.2 直す箇所

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | `HookGuard.cs`（新規） | 3.1 |
| 2 | **編集のクラスの欄**（2325〜2326 行）：`/// <summary>仕掛けの中で起きた、…</summary>` と `private volatile Exception hookError;` | **今の位置のまま**（仕掛けの部品の節の中。`LocationOf` の直前）`private readonly HookGuard hook = new HookGuard();` に替える。`<summary>` は「仕掛け（route）の中で起きた例外の控え（あれば TearDown で失敗にして、落ち方が原因を指すようにする）」の趣旨に直す |
| 3 | **出荷のクラスの欄**（50〜51 行） | 同じ形に替える（上の欄の並びの中） |
| 4 | 両クラスの `[SetUp]`（編集 60 行・出荷 61 行） | `hookError = null;` を `hook.Reset();` に替える。**`routed = 0;`・`hookId = 0;`・`hooked = 0;` は今のまま**（`hookId`・`hooked`・`routed` はまとめない。意味が違い、片方のクラスだけにある） |
| 5 | 両クラスの `[TearDown]`（編集 85 行・出荷 86 行） | **位置（`CleanUp` の後）・`if` の形・文言はそのまま**で、`hookError` を `hook.Error` に替える。編集は `仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：`（**既にこのクラスの 3 つの仕掛けの名前を並べている**。変えない）、出荷は `仕掛け（確定・取消の route）の中で例外が起きた：`（変えない）。**後片付けの前に `Assert.Fail` を置かない** |
| 6 | **編集のクラスの private の `FinishRouteAsync`**（2336〜2345 行。`<summary>` つき） | **削除**（`HookGuard.FinishRouteAsync` を使う）。出荷のクラスには無い |
| 7 | 仕掛けの `catch (Exception ex)`（編集 3 か所・出荷 1 か所） | 本体を `await hook.RecordAsync(ex, route, <r>);` の 1 行にする。`<r>` は：編集の `HookSaveAsync`・`HookNavigationAsync`・出荷は `r`、**編集の `HookSaveThenEditAsync` は今の引数のまま `r1`**。**`HookSaveAsync`（編集 2184〜2194 行）・出荷（1301〜1311 行）の 5 行の書き方（`hookError = ex;` と `try { if (r != null) … else … } catch (PlaywrightException) {…}`）は `RecordAsync` に入る**（同じ中身）。**`catch (Exception ex)` の説明のコメントは残す**。`try` の中の処理・`catch (PlaywrightException)` は 1 行も変えない |
| 8 | 両クラスの `Assert.` を含む行の数 | 前後で同じ（編集 92・出荷 102。#5 の 1 行を置き換えるだけ）。`git diff` で数えて確かめる |
| 9 | ファイルヘッダ | **足さない**（どちらのクラスにも元から無い。ヘッダの有無をそろえるのは範囲外） |

- **ケース 1・3 との違い（1 件ずつ）**：
  - **private の `FinishRouteAsync`**：編集のクラスは**あり**（ケース 1 の両クラスと同じ。削除する）。出荷のクラスは**無い**（ケース 3 と同じ）。
  - **`catch (Exception ex)` の形**：編集は 3 つで、①`HookSaveAsync` が**部品を呼ばない 5 行**、②③が 1 行（`hookError = ex; await FinishRouteAsync(...)`）。ケース 1 の編集と同じ組み合わせ。出荷は 5 行（ケース 3 の出荷と同じ）。
  - **`HookSaveThenEditAsync` の引数**：ケース 1 は `send ?? r1`（`send` を `try` の外で宣言している）。**ケース 2 は `r1`**（`IAPIResponse send = r1;` を `try` の中で宣言し、`catch` から見えない）。**今の引数を変えない**（実装の決定。振る舞いを変えない。`catch` に来るのは `FetchAsync`・`LocationOf`・`context.APIRequest`・`DeleteOrder` の例外で、`send = r2` の後は `FulfillAsync` だけで、`PlaywrightException` は先の `catch` に入る。**`send ?? r1` に揃えるために宣言の位置を動かすのは、範囲外のコードの変更**なので、しない）。
  - **編集の TearDown の文言**：ケース 1 は `HookSaveAsync` だけの文言を 3 つ並べる形に直した。ケース 3 は既に 2 つ並べていた。**ケース 2 は既に 3 つ並べている**ので変えない。
  - **欄の位置**：編集は仕掛けの部品の節の中（今の位置のまま替える）、出荷は上の欄の並びの中。
  - **`hookId`**：ケース 2 の編集は `private int hookId;`（volatile でない）。**まとめない・触らない**。
  - **ファイルヘッダ**：ケース 1 の出荷にはあり、更新履歴を足した。**ケース 2 は両クラスとも無い**ので、足さない。
- 文字コード：既存の `.cs` は UTF-8 BOM のまま。`HookGuard.cs` も BOM を付ける。書いた後に、制御文字が 0 件かを数える。`hookError` の語が 2 クラスに 1 件も残らない（grep で 0 件）。`FinishRouteAsync` の語は `HookGuard.cs` にだけある。

## 4. 壊す確かめ（C）

### 4.1 C（まとめた部品で、仕掛けの中で一時に例外を投げ、時間切れでなく TearDown の失敗が原因を指して落ちることを、両クラスで確かめてから消す）

**直した後に**、一時の行を足して流す（直す前の比較は取らない。ケース 1・3 の実測と同じ形になることを確かめる）。一時の行（throw）は、いずれも `FetchAsync` の後・受注を消す（`act`・`DeleteOrder`）前に足し、`r` が成功の応答のまま route を終わらせる。

| 仕掛け | 一時の行を足す所 | 流すテスト（1 実行ずつ） | 見込み |
| --- | --- | --- | --- |
| 出荷（`page.RouteAsync`。出荷ダイアログは同じページに重なる） | `try` の中、`TestData.DeleteOrder(e.O);`（1291 行）の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` | `確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない` の `確定`・`取消`（2 実行） | `catch (Exception ex)` → `hook.RecordAsync(ex, route, r)`（`r` は成功の応答）。ブラウザには成功の応答が返り、`ExpectDialogClosedAsync` は通る。受注は消えず詳細に留まる（**一時の throw は `DeleteOrder` の前なので、その後の `Interlocked.Exchange(ref hooked, 1);`〔1292 行〕も飛び、`hooked` の印も立たない**。ただし `Assert.That(hooked, …)` はその後ろにあり、先の `#orderList` の `Expect` で落ちるので、落ちる行は変わらない）。**`Expect(Loc("#orderList")).ToBeVisibleAsync()`（既定の 5 秒）で落ちる**（`PlaywrightException : Locator expected to be visible ／ Error: element(s) not found`）。**TearDown の失敗が出る**：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`。時間切れ（`TimeoutException`）ではない |
| 編集 `HookSaveAsync` | `try` の中、`Match m = loc == null ? null : locationRe.Match(loc);` の次の行（`HookSaveAsync` の方。**同じ行が `HookNavigationAsync` にもある。ファイルの先頭から 1 番目**）に `throw new InvalidOperationException("壊す確かめ：HookSaveAsync");` | `保存_成功の後に詳細の表示で受注が消されていたら…` の **`編集` だけ**（ケース 1・3 とそろえて `編集` で流す。ケース 2 の `登録` は `act` が `TestData.DeleteOrder(id)` だけで `data.Track` しない（`OrdTfEditScreenTests.cs` 2252 行）うえ、`TestData.CleanUp` がテストの顧客の受注を `CustomerID` でまとめて消す（`TestData.cs` 412〜416 行）ので、`act` を飛ばしてもデータは残らない見込み。`登録` で流す必要は無い） | `act` を飛ばすので受注は消えず、詳細に留まり、`#orderList` の `Expect`（5 秒）で落ちる。**TearDown の失敗**：`仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookSaveAsync`。**この仕掛けは今、部品を呼ばない 5 行の書き方なので、`RecordAsync` に替わることを特に見る** |
| 編集 `HookNavigationAsync` | 同じ行の次（**2 番目**）に `throw … ("壊す確かめ：HookNavigationAsync")` | `編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`（1 実行。この仕掛けは `詳細の編集_出荷済と分かって詳細へ戻した受注が…` からも使う） | 受注は消えず、出荷済のまま詳細が表示され、`ExpectBackToListAsync` の最初の `Expect(Loc("#orderList")).ToBeVisibleAsync()` で落ちる。**TearDown の失敗**：`…壊す確かめ：HookNavigationAsync`。**route が終わった目印**：`OpenEditAsync`（`GotoAsync`）が時間切れ（60 秒）にならず返ること |
| 編集 `HookSaveThenEditAsync` | `try` の中、`if (loc2 != null && detailRe.IsMatch(loc2))` の `{` の次の行（`TestData.DeleteOrder(o);` の前）に `throw … ("壊す確かめ：HookSaveThenEditAsync")` | `保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`（1 実行） | `FetchAsync`（保存）の後・`DeleteOrder` の前に投げる（`r1` のまま `RecordAsync`）。受注は消えず、`#orderList` の `Expect` で落ちる。**TearDown の失敗**：`…壊す確かめ：HookSaveThenEditAsync` |

- **目印（route が応答で終わったこと。2 つの POST の仕掛け）**：`#orderList` の `Expect` の失敗と TearDown の失敗は、`RecordAsync` が route を終わらせない壊れ方（画面は編集のまま）でも、`r` を渡さず `ContinueAsync` で POST を送り直す壊れ方でも同じに出る。**一時の目印を足す**：編集の `TearDownAsync` の `context.CloseAsync()` の**前**に `TestContext.Out.WriteLine("壊す確かめ：URL=" + page?.Url);` を一時に 1 行足し、`HookSaveAsync`・`HookSaveThenEditAsync` の実行で、落ちた時点の URL を見る。
  - **`HookSaveAsync`**（MVC は URL で見分けられる。ケース 1 と同じ）：正しく終わった場合（302 の応答が返った）は `/OrdTf/Detail?id=<o>`。終わらない壊れ方は編集のまま（`/OrdTf/Edit…`）。送り直す壊れ方は、サーバがコミット済みなので送り直した保存が ERR-CONFLICT になり、`/OrdTf/Edit?mode=edit&id=<o>` へ移る。`RecordAsync` に `r` を渡すかは仕掛けの間で共通なので、この実行で送り直す壊れ方がないことを確かめれば、3 つの仕掛けに効く。
  - **`HookSaveThenEditAsync`**：URL で見分けられるのは**終わらない壊れ方だけ**（編集のまま）。送り直す壊れ方は、ERR-CONFLICT → 編集の読み込みで出荷済と分かる → `/OrdTf/Detail?id=<o>` と移り、正しく `r1` を返した場合と同じ URL になる。**`r1` を渡していることは、差分を読んで確かめる**（3.2 #7。目印では確かめない）。
  - `HookNavigationAsync` は GET の仕掛けで、上の目印（`GotoAsync` が時間切れにならない）で見分ける。
  - 出荷：`ExpectDialogClosedAsync` を通って（ダイアログが閉じて）、`#orderList` の `Expect` で落ちる。
- **同じ fixture の次のテストへ控えが持ち越されないこと**：`hook` は `readonly` の欄で、NUnit の既定ではクラスの全テストが 1 つのインスタンスを共有するので、`hook.Reset()`（SetUp）が効いていることを確かめる。**壊す確かめのスクリプトの中で、一時の行を通らないテストを、壊れたテストの後に流す**。**NUnit の実行順は名前順でなく、前もって決められない**（ケース 1・3 の結果）ので、持ち越しの候補を複数同時に流し、**実行の順番（結果の開始時刻）で、壊れたテストの後に流れた方で確かめる**（どれも壊れたテストの前になった場合は、候補を足して流し直す）。候補（仕掛けを使わない）：編集 `保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても古いERR_CONFLICTが次の画面に残らない` の `出荷済`（`削除` は `HookSaveAsync` を使うので使わない）・`顧客選択_顧客情報と出荷先の既定値`、出荷 `表示_未出荷`・`表示_未出荷で配送業者が未設定なら未選択`。**通ったこと（TearDown の失敗が出ないこと）と実行の順番**を結果に書く。
- **TearDown のメッセージの仕掛けの名前**：編集のクラスは 3 つの名前を並べている文言のまま、出荷は `仕掛け（確定・取消の route）の中で…` のまま。
- **結果に書くもの**：実行ごとの、落ちた行・例外の型・メッセージ（省略しない）・TearDown の失敗の全文・落ちるまでの時間・目印。「`TimeoutException` でないこと」を合否の基準にしない（原因が TearDown の失敗に出ていること）。
- **後片付けが流れること**：壊す確かめの前後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。**残ったら自分で消さずに止まって報告する**（残った行と消す SQL の案）。
- **一時の行を消す**：すべて消し、`git diff` に `壊す確かめ` が 0 件であること、残るのが 3 章の直しと B の期待だけであることを確かめる。**戻したファイルは、更新時刻を今にしてから組み直して流す**。
- 順番：1. 3 章の直しと B の実装を入れ、ビルドが通ることを確かめる → 2. 一時の行を足して、4.1 の実行（出荷 2・編集 3・持ち越し）を 1 回のスクリプトで流す → 3. 一時の行を消す → 4. B の壊す確かめ（2.3）→ 5. 全件。

### 4.2 B（2.3）

実装の後に、2.3 の 3 つの壊し方を 1 つずつ流す。

## 5. 全件（直し・壊す確かめを消した後）

- クラスごとに、`MVC_Sample_Core\MVC_Sample.E2ETests` の全クラスを流す：`OrdTfShipScreenTests`（53 件）・`OrdTfEditScreenTests`（96 件）・`OrdTfScreenTests`（106 件）・`OrdTfDetailScreenTests`（29 件）・`OrdTfReportScreenTests`（21 件）。件数は `--list-tests` で数えた流す前の値（HEAD d02b56a。B は新しいテストを足さないので増えない）。`dotnet test <csproj> --no-build --filter "FullyQualifiedName~<クラス>"`（net10.0 の SDK 形式。`opentouryo-test-e2e-web`）。
- 1 つのスクリプトを **1 回だけ**起動する。**起動の前に**、同じテストのプロセス（`dotnet run` で起動したアプリ・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセス（例：`C:\MultiPurposeAuthSite`・`C:\OpenTouryo\...\WS_sample` の `iisexpress`・`testhost`）が流しの前後に動いていたかを記録する。
- 流しの前後に `scripts\db-counts.ps1`：在庫の合計 3119・未出荷 21 が始めと同じ（受注 ID の最大は進むので比べない）。
- **揺れ**（`TimeoutException` など期待以外の失敗）は、クラス名・テスト・メッセージを省略せずに書く。アプリの組み直しの直後の最初の流し（`dotnet run` のビルドとビューのコンパイル）は、温めで時間切れになりうる。そのときも揺れとして書く。

## 6. 段 2（Red）の確かめ方（予定）

1. E2E のプロジェクトだけを `dotnet build MVC_Sample_Core\MVC_Sample.E2ETests\MVC_Sample.E2ETests.csproj` で組む（アプリは変えていないので、組み直しは `dotnet run` に任せる）。
2. `OrdTfReportScreenTests` の全件（21 件）を 1 回だけ流す：`dotnet test … --no-build --filter "FullyQualifiedName~OrdTfReportScreenTests"`。**2.2 の 4 実行（B-1・B-2・B-3 の 2 実行）が `#reportTypeLabel` の `element(s) not found` で落ち、残りの 17 件は通る**ことを確かめる。落ちた行の番号・メッセージの実際の値・時間を書く。
3. **前後の件数**（`db-counts.ps1`）と、起動の前のテストのプロセス・外のプロセス。
4. **C の差分は、この段にはまだ無い**（段 3）。

## 7. 範囲外・申し送り

- ケース 2 に A（子画面のマスタ）は無い（対象の仕様）。MVC の出荷ダイアログ・`SubmitGuard.cs`・Windows Forms・`DEC-ORD-98`：範囲外。
- **ケース 2 に RC-17 相当（`印刷_切り替えた後の表示内容で印刷される`）が無い**：ケース 1 は 23 回目で足したテスト。ケース 2 は 4 回目に作ったので無い。**この回では足さない**（範囲は RC-1・RC-2・RC-15 の 3 つ。決定のレポートの候補）。印刷での表示名の除外は、`印刷_印刷メディアでは操作用の要素を除く`（B-3）が種別 2 通りで確かめる。
- 実装の注意（段 3 の計画に書く。実装の決定でなく見込み）：
  - 表示名の位置は、ケース 1 と同じ（`<div class="mb-3">` の先頭）。ビューのコメント（ケース 1 は「帳票種別（I01。表示名は必須の「＊」付き＝DEC-ORD-97）・印刷（B01）・戻る（B02）。画面上部。印刷時は非表示」）も同じ趣旨にそろえる。
  - ビューの更新履歴に 1 行足す（`2026/12/08  実装役  帳票種別の表示名「帳票種別＊」を足し、印刷で隠す並びに足した（OrdTfCleanup。DEC-ORD-97）`）。UTF-8 BOM のまま。
  - `@media print` の並びに `#reportTypeLabel` を足す（`#reportType` の次。ケース 1 と同じ並び）。
- 見つけたが直さないもの（決定のレポートの候補。B・C のほかに直したい所）：
  1. **`OrdTfReportScreenTests` のクラスの `<summary>` が指す仕様の版が `@b60c760`（4 回目）のまま**（今回の版は 7b2e906）。B の期待の根拠は `[Basis]` と、このテスト仕様の先頭の版にある。クラスの `<summary>` の版は、仕様の更新のたびに直す約束ではないので、触らない。
  2. `HookGuard.Error` は最後の例外だけを残す（ケース 1・3 と同じ）。
- **ほかのクラス（一覧・詳細・帳票）に仕掛けは無い**ので、`HookGuard` は編集・出荷の 2 クラスだけが使う。

## 8. 仕様の決定

**1 件（D-1）。決まった（`DEC-ORD-99`。代行が選択肢 2「期待にしない。関連づけは仕様にしない」を選んだ。NorthwindDbSampleSpec@7b2e906 の `LLD/Decisions/Orders.md`）**。B の期待のうち、表示と印刷で除くことは `DEC-ORD-97` で決まっている。**表示名がドロップダウンに関連づくか（`for`・アクセシブルな名前）は、段 1 の時点では仕様（本文・決定記録）が決めていなかった**ので、推測で外さず上げた。**B-1・B-2 の形は変わらない**（2.1 の表のまま。関連づけの期待は足さない）。関連づけは仕様にしないので、実装が `for` を付けるかは実装の決定（テストは確かめない）。代行の答えの補足：決定のレポート `docs/spec/test3-testfirst-OrdTfCleanup-decisions.md` の決定 1 の「判断」の欄。作り方の選択は 2 章・3 章・7 章の実装の決定。以下は上げたときの選択肢と推奨（記録として残す）。

| 項目 | 内容 |
| --- | --- |
| ID | D-1 |
| 問い | 表示名「帳票種別＊」がドロップダウン（`#reportType`）の表示名として関連づくこと（`label` の `for`、またはアクセシブルな名前）を、テストの期待にするか。`DEC-ORD-97`（`LLD/Decisions/Orders.md` 1159〜1168 行）は「表示名「帳票種別＊」を出す・印刷で `I01` と一緒に除く」だけで、関連づけは書いていない。`SC-ORD-05-I01` も同じ |
| 影響するケース | B-1・B-2（今の形のまま）。選択肢 1・4・5 なら、ケース 2 の B-1・B-2（と、3 ケースでそろえるなら、ケース 1 の RC-1・RC-2・ケース 3 の同じ 2 テスト）に期待が 1 行ずつ増える |

| 選択肢 | 利用者に見えること | テストの期待 | ほかのケースへの影響 | 手間 |
| --- | --- | --- | --- | --- |
| 1. 期待にする。3 ケースでそろえる（アクセシブルな名前）。例：B-1・B-2 に `Expect(Loc("#reportType")).ToHaveAccessibleNameAsync("帳票種別＊")` を足す | 表示名をクリックするとドロップダウンに移り、スクリーン リーダーが「帳票種別＊」と読む | 関連づけが外れる作り（表示名が別の場所にあって関連づかない・`for` の id の誤り）を検出できる | ケース 1・3 にも同じ期待を足す（`Expectation-Change:`。承認済みのケースの再開が要る。コミット済み） | 中（3 ケース分の仕様・テストの追加と再レビュー） |
| 2. 期待にしない（`DEC-ORD-97` は表示と印刷だけを決めた。決定記録に「関連づけは決めない」と 1 行足すか、決定のレポートに残す） | 作りが `for` つきのままなら同じ。外れても利用者に見える差は気付かれにくい | 今の B-1・B-2 のまま。関連づけは確かめない | 無し（ケース 1・3 と同じ状態が続く） | 無し |
| 3. 定めない（実装に任せ、テストの期待にしない。決定記録にも書かない） | 同上 | 同上 | 無し | 無し。ただし、後で同じ問いが出る |
| 4. 期待にする。ケース 2 だけ | ケース 2 だけ関連づけが保証される | B-1・B-2 に `ToHaveAccessibleNameAsync` を足す | 3 ケースで期待がそろわない（ケース 2 だけ強い） | 小 |
| 5. 期待にする。属性で確かめる（`Expect(Loc("#reportTypeLabel")).ToHaveAttributeAsync("for", "reportType")`）。3 ケース、またはケース 2 だけ | 同じ。ただし、`for` でなく入れ子の `label`・`aria-labelledby` の作りは落ちる | 実装の書き方（`for` の属性）に縛られる | ケース 3 の表示名とドロップダウンは素の HTML（`OrdTfReport.aspx` 23〜24 行）で `for="reportType"` がそのまま出るので、今の作りでは崩れない。サーバー コントロールに替えると生成される ID に変わりうる（そのときは `ClientIDMode="Static"` が要る）。3 ケースにそろえるなら、ケース 1・3 にも 1 行ずつ足す（承認済みのケースの再開が要る） | 小〜中 |

推奨：**2（期待にしない）**。理由：`DEC-ORD-97` の理由は「必須項目は表示名の末尾に「＊」。ドロップダウンだけ除くと見出しだけが印刷に残る」で、関連づけ（アクセシビリティ）は論点に入っていない。仕様に無い期待を 3 ケースに足すと、仕様より厳しいテストになる。**アクセシビリティを仕様に入れたいなら**、まず決定記録（共通仕様）に書き、1（3 ケースそろえる）を選ぶ。**どれを選んでも B-1・B-2 の今の形は変わらない**（1・4・5 は、決まった後に 1 行を足す）。

## 9. 段 1 の結果

- 足す期待（B）：既存の 3 テスト（`帳票_納品書の表示`・`帳票_請求書の表示`・`印刷_印刷メディアでは操作用の要素を除く`）に、`#reportTypeLabel` の可視と文言「帳票種別＊」（2 行 ×2）と、印刷で除く並びへの追加（1 要素）と、`[Basis("DEC-ORD-97")]` の追加（3 行）。**新しいテストのメソッドは足さない**。C は期待を変えない。
- **期待値の変更の候補**（検出器の見込み：`Basis(` の行は書き直し〔削除 1・追加 1 が 3 組〕でファイルごとの差し引き 0、`Expect(` は 4 行の追加、`Assert.` は変わらない。実際の出力は段 4 で `CheckExpectationChange.ps1 -Proposed -MessageFile <リポジトリの外の一時ファイル>` で確かめる）。コミットのトレーラーの文面の候補（コミットは司令役）：
  - `Expectation-Change: 帳票種別の表示名「帳票種別＊」の可視・文言と、印刷で表示名も除く期待を、帳票の既存の 3 テストに足す（#22 の 24 回目。DEC-ORD-97・SC-ORD-05-I01・EV-ORD-503 手順 1。NorthwindDbSampleSpec@7b2e906）。既存の期待は変えない。表示名の関連づけは期待にしない（DEC-ORD-99）`
- 実装の決定：`HookGuard`（ケース 1・3 の形。`<summary>` の参照先だけ違う）。編集の TearDown の文言は変えない（既に 3 つ並べている）。`HookSaveThenEditAsync` の `catch` は今の引数 `r1` のまま。表示名の markup・位置はケース 1 と同じ。
- **仕様の決定：D-1（8 章）の 1 件。決まった（`DEC-ORD-99`。2 を選んだ。関連づけは期待にしない）**。B-1・B-2 の形は変わらない。
- 段 2：B-1・B-2・B-3 が Red（`#reportTypeLabel` が無い。4 実行）。C は期待を変えないので Red は無い。
- 壊す確かめ：B は 3 つの壊し方（2.3）。C は出荷 2 実行・編集 3 実行（`HookSaveAsync`・`HookNavigationAsync`・`HookSaveThenEditAsync`）と持ち越し（4.1）。

## 10. 申告・セルフレビュー（段 1）

- 申告：**なし**（表に無い条件・期待を足す必要は無い）。
- セルフレビュー（自信の無い点）：
  1. **B-3 の Red は、（1）の画面のメディアの可視で落ちる**（`#reportTypeLabel` が無いので `element(s) not found`）。**印刷で除くこと（2）は Red の段では確かめない**。実装の後の壊す確かめ #2 でだけ効く。期待の足し方はケース 1 と同じ（`operations` に足すだけ）なので、写し元と同じ強さ。
  2. **B-3 は `Expect(` の行を増やさない**（配列の 1 要素の追加）。ケース 1 の RC-15 と同じ。**検出器から見ると、この期待の追加は `Expect(` の行の増加に出ない**（`Basis(` の書き直しと、配列の行の書き直しだけが差分）。`Expectation-Change:` は期待を足したことの記録として付ける（検出器が検出しなくても、対象の仕様に従う）。
  3. **ケース 2 の `HookSaveThenEditAsync` の引数を `r1` のまま**にした（3.2 の違いの表）。ケース 1 の `send ?? r1` とそろえる案（宣言を `try` の外へ動かす）は、範囲外のコードの変更になるので採らなかった。**同じ結果になる**と読んだ（`send = r2` の後は `FulfillAsync` だけ）が、これを実機の壊す確かめでは見分けられない。
  4. **持ち越しの候補**（編集の `保存_ERR_CONFLICT…("出荷済")`、出荷の `表示_未出荷`）は、仕掛けを使わないことをコードで確かめた（`出荷済` の枝は `HookSaveAsync` を呼ばない）。NUnit の順序が不定なため、複数同時に流す。
  5. **B の根拠の `DEC-ORD-97`・共通仕様 4 節の読み**：`DEC-ORD-97` の「決定」と「問い」の文言（表示名「帳票種別＊」・印刷でも除く）を `LLD/Decisions/Orders.md` で読んだ。**画面定義書 `SC-ORD-05-I01` の行（必須 ○・「固定値」・「納品書」「請求書」）**も確かめた。決定記録の ID は新しい期待の根拠で、ID の節番号は原典の見出しと合わせた。
  6. 帳票のクラスの件数 21 は `--list-tests` の数え方（`TestCase` ごとに 1）。印刷の 2 実行を含む。**落ちる 4 実行と通る 17 件**の内訳（B-1 の 1・B-2 の 1・B-3 の 2）は、コードを読んだ見込みで、実際の値は段 2 で確かめる。
  7. 手元のプロセス：作業の始め（17:31）に `dotnet` のプロセスが 1 つ動いていた（ビルドサーバと見ている。テストのプロセスではない）。その後の確認（tasklist）では `dotnet`・`iisexpress`・`testhost` は無かった。流しの前に、あらためて確かめる。
  8. D-1（表示名の関連づけ）：選択肢 5 の「ほかのケースへの影響」は、`OrdTfReport.aspx` 23〜24 行（素の HTML）を読んで書き直した。推奨を 2 にした（結果は `DEC-ORD-99` で 2 に決まった）。
  9. 行番号は HEAD d02b56a を grep で確かめた（出荷：`DeleteOrder` 1291・`hooked` 1292・`catch (Exception ex)` 1301〜1311、編集：`HookSaveAsync` の `catch` 2184〜2194）。

## 11. 段 2（Red）の結果（2026-12-08 17:44〜17:46。`OrdTfReportScreenTests` の全件 21 件を 1 回だけ流した。アプリ・C は触っていない）

- **変えたもの**（`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfReportScreenTests.cs` だけ。2.1 のとおり）：`帳票_納品書の表示`・`帳票_請求書の表示` に、`OpenReportAsync` の次、`#reportTitle` の確かめの前へ `Expect(Loc("#reportTypeLabel")).ToBeVisibleAsync()` と `ToHaveTextAsync("帳票種別＊")` の 2 行ずつ（計 4 行）。`印刷_印刷メディアでは操作用の要素を除く` の `operations` に `"#reportTypeLabel"`（`"#reportType"` の次）。3 テストの `[Basis]` に `Basis("DEC-ORD-97")`（納品書は `DEC-ORD-68` の次、請求書は `DEC-ORD-68` の次、印刷は `SC-ORD-05-B02` の次）。UTF-8 BOM のまま・制御文字 0 件。
- **差分の確認**（`git diff`）：`Expect(` の増加は 4 行だけ。`Basis(` を含む行は 3 行が書き直し（削除 1＋追加 1 が 3 組）。`Assert.` の行は変わらない。`operations` の行（`Expect(`・`Assert.` を含まない）が 1 行書き直し。ほかの行は変えていない。
- **検出器**：`CheckExpectationChange.ps1 -Proposed -MessageFile <リポジトリの外の一時ファイル>`（`Expectation-Change:` と `Tested-with: e2e`）は、検出した期待値の変更は無し（終了コード 0）。`Expectation-Change:` の理由に `#22` を書くと「Issue 番号・仕様の節が無い」の警告が消える（`DEC-ORD-97` だけだと出る）。コミットの文面は 9 章の候補に `#22 の 24 回目` を足した形にする。
- **結果：21 件のうち 4 実行が失敗・17 件が合格**（見込み 2.2 のとおり）。

| 開始 | テスト | 結果 | 落ちた行 | メッセージ | 時間 |
| --- | --- | --- | --- | --- | --- |
| 17:45:29 | `印刷_印刷メディアでは操作用の要素を除く("delivery")` | **失敗** | 474 行（画面のメディアの（1）の `foreach (string s in operations) await Expect(Loc(s)).ToBeVisibleAsync();`。`#reportTypeLabel`） | `PlaywrightException : Locator expected to be visible ／ Error: element(s) not found`（`Expect "ToBeVisibleAsync" Locator("#reportTypeLabel") with timeout 5000ms`／`waiting for Locator("#reportTypeLabel")`） | 14.1 s（アプリの初回のビューの読み込みを含む） |
| 17:45:43 | 同 `("invoice")` | **失敗** | 474 行（同上） | 同上 | 7.2 s |
| 17:46:08 | `帳票_請求書の表示` | **失敗** | 234 行（追加した 1 行目 `ToBeVisibleAsync`。`#reportTypeLabel`） | 同上（`element(s) not found`） | 6.7 s |
| 17:46:20 | `帳票_納品書の表示` | **失敗** | 201 行（追加した 1 行目 `ToBeVisibleAsync`。`#reportTypeLabel`） | 同上 | 6.7 s |

- **期待どおりの理由**：4 実行とも、`#reportTypeLabel` が**無い**（`element(s) not found`。`hidden` ではない）ことが理由。失敗メッセージの Aria snapshot は、今の `Report.cshtml` のとおり（表示名の `label` が無い）。追加した 2 行目（`ToHaveTextAsync`）と、印刷メディアの（2）（不可視の確かめ）には到達していない（2.2 の見込みどおり。印刷で除くことは実装の後の壊す確かめ #2 で確かめる）。
- **合格の 17 件**（B と無関係。落ちていない）：`帳票_NULLは空欄で金額は0`・`帳票_メインボタン`・`帳票_割引率と価格の表示`・`帳票_種別を切り替えるとDBを読み直さずに表示が変わる`・`帳票_商品マスタに無い明細は商品IDだけを出し注記も警告も出さない`・`帳票_存在しない受注で保持された一覧状態で一覧へ戻る`・`帳票_存在しない受注は一覧へ戻りエラーを表示する`・`帳票_廃番商品の商品名`・`詳細_帳票ボタンで帳票へ遷移する`（2 実行）・`詳細_帳票ボタンは常時活性`（2 実行）・`印刷_フッタのボタンも除く`・`印刷_ボタンはブラウザの印刷機能を呼ぶ`・`戻る_受注詳細へ復帰する`（2 実行）・`戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される`。内訳は 4 + 17 = 21 で、流す前の件数（21）と同じ。
- **揺れ**：無し（失敗は上の 4 実行だけ。`TimeoutException` なし。全体 1 分 21 秒）。
- **件数**（`scripts\db-counts.ps1`）：流しの前（17:44:31）・後（17:46:46）とも、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・最大 ID 11077（始めの値のまま。この帳票のテストは DB を書き換えず、テストが作った行は後片付けで消えた）。
- **プロセス**：流しの前（17:44:31）：このリポジトリのテストのプロセス（`dotnet run` のアプリ・`testhost`・`dotnet test`・`iisexpress`）は無し。一覧に出たのは利用者の `msedge.exe`（通常のブラウザ）だけで、外の `iisexpress`・`dotnet test` は無かった。流しの後（17:46:46）：このリポジトリのテストのプロセスは無し（`AppHost` が止めた）。**外のプロセスが動いていた**：`C:\MultiPurposeAuthSite\root\programs\Tests\E2ETests\Result\applicationhost*.config` の `iisexpress`（2 つ）と、`C:\MultiPurposeAuthSite` の `dotnet test`（1 つ）。流しの最中は見ていない。結果への影響（時間切れ・失敗）は見えない（失敗は上の 4 実行だけで、理由も期待どおり）。

## 12. 実装（段 3）・壊す確かめ・全件（段 4）の結果（2026-12-08 17:57〜18:20。計画：[docs/plan/test3-testfirst-OrdTfCleanup-mvc-core.md](../plan/test3-testfirst-OrdTfCleanup-mvc-core.md)）

### 12.1 実装

- **B**：`MVC_Sample_Core\MVC_Sample\Views\OrdTf\Report.cshtml`（UTF-8 BOM のまま）。`<div class="mb-3">` の先頭に `<label id="reportTypeLabel" for="reportType">帳票種別＊</label>` を足し、`@media print` の並びに `#reportTypeLabel` を足し（`#reportType` の次）、コメントを「帳票種別（I01。表示名は必須の「＊」付き＝DEC-ORD-97）…」に直し、更新履歴を 1 行足した。**`for` はケース 1・3 と同じ形で付けた（実装の決定。`DEC-ORD-99`。テストは確かめない）**。`ordtf-report.js`・共通のレイアウト・B層・D層・親クラスは変えていない。
- **C**：`MVC_Sample_Core\MVC_Sample.E2ETests\HookGuard.cs`（新規。UTF-8 BOM・ファイルヘッダ付き。ケース 1 の `HookGuard.cs` との差は `<summary>` の参照先 1 行だけ。`diff` で確かめた）。編集・出荷の両クラスの欄・SetUp・TearDown・仕掛けの `catch (Exception ex)`（編集 3・出荷 1）を `hook` に替え、編集の private `FinishRouteAsync` を削除した。`hookError` の語は 0 件。TearDown の文言は変えていない。`HookSaveThenEditAsync` の `catch` は `r1` のまま。
- **テストは変えていない**（B の期待は段 2 のコミット ac08650 のまま）。`Assert.`（編集 92・出荷 102）・`Expect(`（428・247）・`Basis(`（84・50）・`[Test`/`[TestCase` の行（98・53）は HEAD と同数。`Assert.`・`Expect(`・`Basis(`・`[Test` を含む変更行は、TearDown の `Assert.Fail` 2 行（`hookError` → `hook.Error`）だけ。制御文字・CR は 0 件。
- **検出器**：`CheckExpectationChange.ps1 -Proposed -MessageFile <リポジトリの外の一時ファイル>`（`Expectation-Change:`〔`#22 の 24 回目` を含む〕と `Tested-with: e2e`）は、期待値の変更を検出しない（終了コード 0。警告は `Reviewed-with: opentouryo-expectation-reviewer` の不在だけ）。

### 12.2 B が通ること（帳票のクラスの全件。17:57:37 開始）

`OrdTfReportScreenTests` 21/21 合格（段 2 で落ちた 4 実行が通る）。アプリの組み直し（`dotnet run` のビルド・ビューのコンパイル）の直後の最初の流しだが、揺れは無かった。

### 12.3 B の壊す確かめ（2.3。`Report.cshtml` を 1 か所ずつ一時に変え、流してから戻した。17:58:51〜18:00:47）

| # | 壊し方 | 落ちた実行 | 落ち方（実際の値） |
| --- | --- | --- | --- |
| 1 | 表示名の文言から「＊」を外す | `帳票_納品書の表示`（17:59:24 開始。7.4 s）・`帳票_請求書の表示`（12.5 s） | 202 行・235 行（追加した 2 行目 `ToHaveTextAsync`）：`Locator expected to have text '帳票種別＊' ／ But was: '帳票種別'`（`13 × locator resolved to <label for="reportType" id="reportTypeLabel">…`） |
| 2 | `@media print` の並びから `#reportTypeLabel` を外す | `印刷_印刷メディアでは操作用の要素を除く("delivery")`（10.3 s）・`("invoice")`（6.6 s） | 478 行（印刷メディアの（2）の `ToBeHiddenAsync`）：`Locator expected to be hidden`（`14 × locator resolved to <label for="reportType" id="reportTypeLabel">帳票種別＊</label>`）。**（1）の可視は通り、`#reportType` の不可視までは通った** |
| 3 | 表示名に `style="display:none"` | 4 実行（印刷 2・納品書・請求書。6.4〜9.7 s） | 474 行（印刷の（1））・201 行・234 行（追加した 1 行目 `ToBeVisibleAsync`）：`Locator expected to be visible`（`unexpected value "hidden"`） |

- 戻した後、`git diff` に `display:none` と壊した形は無い（`Report.cshtml` の差分は 12.1 の B だけ）。戻したファイルは更新時刻を今にして組み直した。

### 12.4 C の壊す確かめ（まとめた部品で、仕掛けの中で一時に例外を投げた。18:01:37〜18:03:04。一時の変更：出荷の `DeleteOrder` の前・編集の `HookSaveAsync`・`HookNavigationAsync`の `Match m = …` の次・`HookSaveThenEditAsync` の `if (loc2 …) {` の次に throw、編集の TearDown に URL の目印。アプリは変えていない）

9 実行を 1 回のスクリプトで流した。**実行の順番と結果**（開始時刻順）：

| 開始 | テスト | 結果 | 時間 | 目印（落ちた時点の URL） |
| --- | --- | --- | --- | --- |
| 18:01:55 | 持ち越しの候補 `顧客選択_顧客情報と出荷先の既定値` | 合格（壊れたテストの**前**。確かめにならない） | 6.5 s | — |
| 18:02:01 | 編集 `編集_開いた時点で出荷済で…`（`HookNavigationAsync`） | **失敗** | 17.2 s（初回のビューの読み込みを含む） | `/OrdTf/Detail?id=22660` |
| 18:02:18 | 編集 `保存_ERR_CONFLICTの後に出荷済で…`（`HookSaveThenEditAsync`） | **失敗** | 7.8 s | `/OrdTf/Detail?id=22662` |
| 18:02:26 | **持ち越し**：編集 `保存_ERR_CONFLICTの後の編集の読み込みで…("出荷済")`（一時の行を通らない） | **合格**（壊れたテスト 2 件の**後**。TearDown の失敗なし） | 5.0 s | `/OrdTf/Edit?mode=edit&id=22665`（保存の ERR-CONFLICT で編集へ。一時の行を通らない通常の動き） |
| 18:02:31 | 編集 `保存_成功の後に…("編集")`（`HookSaveAsync`） | **失敗** | 8.0 s | `/OrdTf/Detail?id=22667` |
| 18:02:39 | 出荷 `確定_取消_…("確定")` | **失敗** | 7.9 s | — |
| 18:02:47 | 出荷 同 `("取消")` | **失敗** | 7.3 s | — |
| 18:02:54 | **持ち越し（出荷）**：`表示_未出荷`・`表示_未出荷で配送業者が未設定なら未選択`（仕掛けを使わない。18:02:57） | **合格**（出荷の壊れたテストの**後**） | 2.1 s・2.5 s | — |

- **落ち方（5 実行とも同じ形）**：1 つ目の失敗が `Expect(Loc("#orderList")).ToBeVisibleAsync()` の `PlaywrightException : Locator expected to be visible ／ Error: element(s) not found`（`Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 5000ms`。受注が残ったまま詳細に留まる）。2 つ目が TearDown の失敗（`Multiple failures or warnings in test`）：
  - `HookNavigationAsync`：`仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookNavigationAsync`（仕掛け 2348 行・TearDown 86 行）。
  - `HookSaveThenEditAsync`：`…壊す確かめ：HookSaveThenEditAsync`（2390 行・86 行）。
  - `HookSaveAsync`：`…壊す確かめ：HookSaveAsync`（2172 行・86 行）。
  - 出荷：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（1291 行・TearDown 86 行）。
  - **`TimeoutException` は 0**。1 つ目の失敗の行は、編集 2411 行（`ExpectBackToListAsync`）・出荷 1311 行などの `#orderList` の `Expect`。
- **目印（route が応答で終わったこと）**：`HookSaveAsync` の落ちた時点の URL が `/OrdTf/Detail?id=<o>`（302 の応答が返って詳細へ移った。終わらない壊れ方〔`/OrdTf/Edit…` のまま〕でも、送り直す壊れ方〔ERR-CONFLICT で `/OrdTf/Edit?mode=edit&id=<o>`〕でもない）。`HookSaveThenEditAsync` の URL も Detail（終わらない壊れ方ではない。送り直す壊れ方は URL では見分けられない。**`r1` を渡していることは差分を読んで確かめた**）。`HookNavigationAsync` は `OpenEditAsync`（`GotoAsync`）が時間切れ（60 秒）にならず返り、URL が `/OrdTf/Detail?id=<o>`。出荷は `ExpectDialogClosedAsync` を通って `#orderList` で落ちた。
- **出荷の `hooked` の印**：一時の throw は `DeleteOrder` の前なので、その後の `hooked` も立たないが、先の `#orderList` の `Expect` で落ちた（落ちる行は見込みどおり。`Assert.That(hooked, …)` には届いていない）。
- **持ち越し**：同じ fixture の壊れた 2 テスト（18:02:01・18:02:18）の後に、一時の行を通らないテストが合格した（`hook.Reset()` が効いている）。出荷のクラスも同様（壊れた 2 実行の後に `表示_未出荷` 2 件が合格）。
- 件数：壊す確かめの前後（18:01:30・18:03:04）とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。最大 ID は 11077）。後片付けは流れ、残った行は無い。
- 一時の変更は結果を取った後に戻した。`git diff` と `*.cs` の grep に `壊す確かめ` が 0 件。戻した後に更新時刻を今にして組み直した。

### 12.5 全件（クラスごと。1 つのスクリプトを 1 回だけ起動。E2E のプロジェクトは組み直し済み）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfShipScreenTests` | 18:03:37〜18:07:11 | 53/53 合格 |
| `OrdTfEditScreenTests` | 18:07:11〜18:12:08 | 96/96 合格 |
| `OrdTfScreenTests` | 18:12:09〜18:17:36 | 106/106 合格 |
| `OrdTfDetailScreenTests` | 18:17:36〜18:19:01 | 29/29 合格 |
| `OrdTfReportScreenTests` | 18:19:02〜18:19:55 | 21/21 合格 |

- **合計 305/305 合格。揺れ 0**（失敗・`TimeoutException` なし。アプリの組み直しの直後の最初の流し〔12.2〕でも出なかった）。件数は流しごとの前後とも始めの値どおり（在庫の合計 3119・未出荷 21。最大 ID は 11077 のまま）。
- **起動の前の確認**：流しの前（18:03:37）に、このリポジトリのテストのプロセス（`AppHost` の `dotnet run --urls http://127.0.0.1:<ポート>`・`testhost`・`dotnet test`）は無かった。
- **外のプロセス（リポジトリの外の E2E・別のセッション）**：
  - 12.3 の開始前（17:57:28）：無し。
  - 12.3 の最中の 17:59:04〜17:59:23 に、`dotnet run --launch-profile iisExpress`・`dotnet run --no-launch-profile --urls http://localhost:5174`・`blazor-devserver`（`C:\MultiPurposeAuthSite` 側）が起動した。
  - 12.4 の流しの前（18:01:30）・全件の最初の流しの前（18:03:37）にも、`dotnet run … http://localhost:5174`・`blazor-devserver` が動いていた。
  - 全件の最初の流しの後（18:07:11）：`dotnet run … https://localhost:44335`・`dotnet publish -c Release`（別の作業。`C:/Users/nishi/AppData/Local/Temp/claude/…` へ出力）。
  - 18:07:11 以降の流しの前後（18:12:08 〜 18:19:55）の一覧は空。
  - 流しの最中は見ていない。**結果への影響（時間切れ・失敗）は見えない**（12.3 の失敗は期待どおりの落ち方だけ）。
- 流しの前の 18:03 前後に `iisexpress`（PID 11832）が 1 つあった（`Get-Process` の一覧。起動の前の確認）が、スクリプトの 18:03:37 の一覧には無かった（外のもので、すぐ消えた）。
