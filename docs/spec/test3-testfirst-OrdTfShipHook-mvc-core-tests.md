# テスト仕様：出荷のテストの仕掛けの例外の扱い・ケース 2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipHook](./test3-testfirst-OrdTfShipHook.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfShipHook-decisions.md)。
あわせて読んだ：ケース 1（200e31b）・ケース 3（5aa996d）のテスト仕様（承認済み。それぞれの 8 章に直しの結果）、[OrdTfMsgCarry の決定のレポート](./test3-testfirst-OrdTfMsgCarry-decisions.md)（終わり 2、要レビュー 1・2）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ビュー・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 か所の仕掛け（と、そのための欄）だけ。段 2 の Red・段 3（計画）・段 4 は無い（対象の仕様「回し方」）。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減があれば差し戻し。
- **根拠の ID は新しく付けない**。既存のケースの根拠はそのまま。この回の直しは、テストが落ちたときの落ち方（原因を指すか）を良くする仕掛けの作りの変更で、仕様に照らして確かめる期待ではない。
- 設定の確かめ：このケースのテストは `AppHost`（`AppHost.cs` の 36〜38 行：`FreePort()` で空きポートを探し、`dotnet run --no-launch-profile --urls http://127.0.0.1:<ポート>` でアプリを起動する。`ASPNETCORE_ENVIRONMENT=Development`）でアプリを起動し、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`（`OrdTfShipScreenTests.cs` の `SetUp`）。**温め（WU-1）は無い**（Web Forms のケース 3 だけ）。E2E のプロジェクトは `net10.0`（`dotnet test` が組む）。確定・取消のボタンの押下は、同じページ内のダイアログ（`#shipDialog`）で行う。

## 1. 今の作りの確かめ（コードを読んだ。`OrdTfShipScreenTests.cs`）

| 見たもの | 結果 |
| --- | --- |
| `RouteAsync` を使う箇所 | **1 か所だけ**（1278 行の `page.RouteAsync`）：`確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない`（`[TestCase("確定")]`・`[TestCase("取消")]` の 2 実行）。`SubmitGuard`（別ファイル）は範囲外 |
| その仕掛けの形 | 確定・取消の POST の最初の 1 回（`Interlocked.Exchange(ref routed, 1) == 0`）を `route.FetchAsync(MaxRedirects = 0)` でサーバに処理させ、`TestData.DeleteOrder(e.O)` で受注を消し、`Interlocked.Exchange(ref hooked, 1)`（**仕掛けが働いた印**。1286 行。ケース 1・3 には無い）の後、`route.FulfillAsync(r)` で応答を返す。`catch` は **`PlaywrightException` だけ**（1294 行）。`IAPIResponse r` は `try` の中のローカル（1284 行） |
| 何が起きうるか | `DeleteOrder` の DB の例外などが `PlaywrightException` 以外で出ると、`FulfillAsync` に届かず route が終わらない。今は落ちていない |
| `SetUp`（50〜73 行）・`TearDown`（76〜81 行） | `hookError` の欄も、`TearDown` でそれを見る行も **無い**。`TearDown` は `context.CloseAsync()` → `data.CleanUp()` の順。欄は `routed`・`hooked`（47・48 行） |
| 手本（同じケースの `OrdTfEditScreenTests.cs`） | 欄 `private volatile Exception hookError;`（2326 行。`<summary>` つき）、`SetUp` で `hookError = null;`（60 行）、`TearDown` の最後に `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：" + hookError);`（85 行。**ブラウザを閉じ、`CleanUp` した後**）。**`HookSaveAsync`（2154 行から。0afc625 で直した形。POST を捕まえる形で、出荷の仕掛けと同じ）**：`IAPIResponse r = null;` を `try` の外（2158 行）、`catch (PlaywrightException) {…}`（2183 行）の次に **`catch (Exception ex)`（2184〜2194 行）：説明のコメント（2186 行）→ `hookError = ex;`（2187 行）→ インラインの `try { if (r != null) Fulfill… else Continue… } catch (PlaywrightException) {…}`（2193 行）**。同じクラスの `HookNavigationAsync`（2351 行から）・`HookSaveThenEditAsync`（2384 行から）は、部品 `FinishRouteAsync(IRoute route, IAPIResponse r)`（2337 行）を呼ぶ一行の形（2376・2417 行。**コメントなし**） |

## 2. 直す箇所・形（実装の決定。人に上げない）

出荷のクラス（`OrdTfShipScreenTests`）に、**`HookSaveAsync`（0afc625。インライン・コメントつき）の形**を移す。**編集のクラスは変えない**。

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | 欄（`hooked` の次） | `/// <summary>仕掛けの中で起きた、ページが閉じた以外の例外（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>` と `private volatile Exception hookError;` |
| 2 | `[SetUp]` | `hookError = null;` を `hooked = 0;` の次に足す |
| 3 | `[TearDown]` | `data.CleanUp()` の**後**（最後の行）に `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`。**後片付け（`context.CloseAsync()`・`CleanUp()`）の前に `Assert.Fail` を置かない** |
| 4 | 仕掛け（1278 行） | `IAPIResponse r = null;` を `try` の外へ出し、中の宣言（`IAPIResponse r = await …`）は代入にする。`catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }` は残し、その次に `HookSaveAsync` の 2184〜2194 行と同じ **`catch (Exception ex)`**（説明のコメント → `hookError = ex;` → インラインの `try { if (r != null) await route.FulfillAsync(new RouteFulfillOptions { Response = r }); else await route.ContinueAsync(); } catch (PlaywrightException) { /* すでに終わった・ページが閉じた */ }`）を足す。コメントは `// ほかの例外（DB の削除など）：控えて、route を終わらせる（終わらせないと確定・取消が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする`（2186 行の趣旨）。**`try` の中の処理（`route.Request.Method == "POST"`・`Interlocked.Exchange(ref routed, 1)`・`FetchAsync`・`DeleteOrder`・`Interlocked.Exchange(ref hooked, 1)`・`FulfillAsync`・`ContinueAsync`）は、`r` の宣言を外へ出す 1 行以外、変えない** |

実装の決定：

- **`FinishRouteAsync` の部品を足さず、`HookSaveAsync`（0afc625）のインラインの形にする**。理由：出荷の仕掛けは `HookSaveAsync` と同じ POST を捕まえる形で、指示された手本もこれ。同じクラスの `HookNavigationAsync`・`HookSaveThenEditAsync` は部品を呼ぶ一行の形だが、**コメントを持たず、手本に部品の名前しか手がかりが無い**ので、インラインの形でコメントを付ける（ケース 3 と同じ。ケース 1 は編集のクラスに部品しか無い形だったので部品を足した）。共通の部品にもまとめない（範囲外のファイルに触るため）。
- **`hooked`（仕掛けが働いた印）は変えない**。例外が `DeleteOrder` で起きれば `hooked` は 0 のまま（印は `DeleteOrder` の後）。`r` が `FetchAsync` の後なら応答を返す（サーバはコミット済み。ブラウザには成功の応答を返し、画面は進む）。`FetchAsync` より前・中で例外が起きたときは `r == null` で `ContinueAsync`。どちらでも route は終わる。失敗の原因は `TearDown` で出る。
- `PlaywrightException`（ページが閉じた・要求の取り消し）は今までどおり黙って終える。
- `hookError` を見る場所を TearDown にする理由：仕掛けは Playwright のコールバックのスレッドで動き、そこで投げてもテストの流れに届かない。編集のクラスと同じ。
- 文字コード：既存の `.cs` は UTF-8 BOM のまま。**このケースの E2E の `.cs` にはファイルヘッダが無い（出荷・編集のクラスとも）。この回は仕掛けだけを直す範囲なので、ヘッダは足さない。更新の記録はテスト仕様の 8 章とコミットに残す**。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ（仕掛けの中で一時的に例外を投げ、確定・取消が時間切れにならず、TearDown の失敗が原因を指すことを確かめてから、消す）

対象は 2 実行（`確定`・`取消`）。仕掛けの `try` の中の `TestData.DeleteOrder(e.O);` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を 1 行足して流す。

**見込み（落ちる行と TearDown の有無。2 通りありうるものは両方書く。実測で確かめ、違えば実際の値を書いたうえで、効いた壊し方が意図どおりかも書く）**

| | 直す前（HEAD に一時の行だけ） | 直した後（2 章の直し＋一時の行） |
| --- | --- | --- |
| `確定` | 確定の POST は `ordtf-ship.js` の `fetch`（55 行）で送られる。route が終わらず `fetch` が返らないので、ダイアログが閉じず、**`ExpectDialogClosedAsync`（`#shipDialog` の `ToBeHiddenAsync`。215 行）の 5 秒の `Expect` が `PlaywrightException : Locator expected to be hidden`（`unexpected value "visible"`）で落ちる**（呼び出し元は 1298 行付近）。**TearDown の失敗は無い**。時間は約 10 秒。別の見込み：ボタンの押下（`ClickAsync`）が先に時間切れになる（5 秒）可能性は低い（`fetch` の送信はクリックの完了を待たない。MVC のケース 1 と同じ形）が、実測で確かめる | route が終わり、成功の応答が返る。**`ExpectDialogClosedAsync` は通り**、受注が残ったまま詳細に留まるので、**1299 行の `Expect(Loc("#orderList")).ToBeVisibleAsync()`（5 秒の `Expect`）で `PlaywrightException : Locator expected to be visible`（`element(s) not found`）で落ちる**。その後の `Assert.That(hooked, …)`（1301 行）には届かない（`hooked` は 0 のまま。例外が `DeleteOrder` で起きたため）。**TearDown の失敗が出る**。時間は約 10 秒 |
| `取消` | 同じ形（確定・取消は同じ `fetch` の POST の最初の 1 回。このケースは確認が `window.confirm` で、`acceptDialog = true` で承認される。確認の POST は無い）。**`ExpectDialogClosedAsync` で落ちる。TearDown の失敗は無い** | 同じ形：`#orderList` で落ちる。TearDown の失敗が出る |

- **TearDown の失敗の文言**：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（実際の値を、結果に書く）。
- **結果に書くもの**：両方（直す前・直した後）の**実際の落ち方（行・例外の型・メッセージ）を省略せずに**、**2 実行それぞれの落ちるまでの時間（テストの所要時間）**とあわせて書く。「`TimeoutException` でないこと」を合否の基準にしない。効いたかは、直す前に `ExpectDialogClosedAsync` で落ち TearDown が無いこと、直した後に `ExpectDialogClosedAsync` を通って `#orderList` で落ち TearDown が原因を指すことで見る。
- 後片付けが流れる：流しの後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
- **比較のために、直す前（HEAD）の落ち方も 1 回だけ流して記録する**。順番：
  1. HEAD のまま、一時の行を足して 2 実行を流し、落ち方（上の表の「直す前」）と所要時間を記録し、一時の行を消す。
  2. 2 章の直しを入れ、一時の行を足して 2 実行を流し、落ち方（上の表の「直した後」）と所要時間を記録し、一時の行を消す。
  3. `git diff` で、残るのが 2 章の直しだけ（一時の行・`壊す確かめ` の文字列が無い）ことを確かめる。
- 戻したファイルは、更新時刻を今にしてから流す（`dotnet test` が組み直す）。**初回は `dotnet run` でアプリが組み直される**ので、起動に時間がかかりうる。その時間が出たら書く。

### 3.2 全件

直し・壊す確かめを消した後に、`OrdTfShipScreenTests` の全件を流し、続けて E2E の全件を、テストのクラスで分けて流す（`MVC_Sample.E2ETests` の全クラス：`OrdTfEditScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`。クラスの数と件数は流して書く）。流しの前後に `scripts\db-counts.ps1`（在庫の合計・未出荷の件数が始めと同じ）。1 つのスクリプトを 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`。このケースは `dotnet run` のアプリも）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセスは止めず、動いていれば重なり（時刻）として記録する。出荷のクラスの実行数は、`[Test]`・`[TestCase]` の属性の数（53 行）と流した件数を比べて書く。

## 4. 突き合わせ（ほかのケースの仕掛けを写すので、1 件ずつ）

写し元：このケースの `OrdTfEditScreenTests` の `HookSaveAsync`（2154〜2196 行付近）・欄（2326 行）・`SetUp`（60 行）・`TearDown`（85 行）。**ケース 1 の形（部品 `FinishRouteAsync` を呼ぶ）・ケース 3 の形（`dlg` に付ける。`target`）は、このケースの手本ではない**（ケース 3 と同じインラインの形だが、写さず手本から写す）。

| 写し元にあるもの | 出荷のクラス | 一致 |
| --- | --- | --- |
| `private volatile Exception hookError;`（`volatile`。コールバックのスレッドから書くため）と `<summary>` | 足す（#1） | 同じ |
| `SetUp` で `hookError = null;` | 足す（#2） | 同じ |
| `TearDown` の最後で `Assert.Fail`（ブラウザを閉じ・`CleanUp` した後） | 足す（#3）。メッセージの仕掛けの名前は「確定・取消の route」 | 名前だけ変える |
| `IAPIResponse r = null;` を `try` の外（2158 行） | そうする（#4） | 同じ |
| `catch (PlaywrightException) {…}` の次の `catch (Exception ex)`（説明のコメント → `hookError = ex;` → インラインの `Fulfill`／`Continue` を `PlaywrightException` で囲む） | 足す（#4） | コメントの文言は出荷のクラスの仕掛けに合わせる（趣旨は同じ） |
| 部品 `FinishRouteAsync`（2337 行。`HookNavigationAsync` 等が呼ぶ） | **足さない**（`HookSaveAsync` が呼ばない形を手本にする） | 手本に合わせる（理由は 2 章） |
| 出荷のクラス固有：`hooked`（仕掛けが働いた印。`DeleteOrder` の後・`FulfillAsync` の前）と、その `Assert.That(hooked, …)`、`page` に付ける route、`DeleteOrder` を `Fetch` の後・`Fulfill` の前に行う、`confirm` と `取消` の 2 実行で同じ仕掛け | **変えない** | — |

## 5. 範囲外・申し送り

- `SubmitGuard.cs` の仕掛け（待つだけ。DB も解釈もしない）・編集のクラスの仕掛け・アプリ・`SC-ORD-05`（`OrdTfReportScreenTests` は全件の流しに入れるだけで、直さない）・Windows Forms：範囲外（対象の仕様）。
- 出荷のクラスの `catch (PlaywrightException)` で `route` でないもの（もしあれば。1 か所ずつ確かめた：route は 1278 行の 1 か所だけ）は、直さない。
- 仕掛けのほかに直したい所を見つけたら、直さずに決定のレポートへ書く（なし。段 1 の時点）。

## 6. 仕様の決定

**なし**（仕様から決めることが無い。作り方の選択は 2 章の実装の決定）。

## 7. 段 1 の結果

- 足すケース：**なし**。直すのは出荷のクラスの確定・取消の仕掛けの 1 か所（欄・`SetUp`・`TearDown`・`catch` の 4 点。2 章）。期待値の変更は無い。
- 実装の決定：このケースの編集のクラスの `HookSaveAsync`（0afc625。インライン、部品なし、コメントつき）の形にそろえる。`hooked` は変えない。共通の部品にはまとめない。
- 壊す確かめ：仕掛けの中の例外で、確定・取消の route が終わり、TearDown が原因を指すこと（3.1。直す前の落ち方も 1 回比べる。直す前・直した後とも 5 秒の `Expect` で落ちる見込みで、落ちる行と TearDown の有無で区別する）。
- 段 2 の Red・段 3・段 4 は無い（この回はテストだけを直す）。

## 8. 直しの結果（直し・壊す確かめ・全件。2026-12-07 19:44〜20:04。計画：[docs/plan/test3-testfirst-OrdTfShipHook-mvc-core.md](../plan/test3-testfirst-OrdTfShipHook-mvc-core.md)）

- 直し：2 章の 4 点を `OrdTfShipScreenTests.cs` に入れた。**ファイルヘッダは足していない**（このケースの E2E の `.cs` にはヘッダが無い。2 章の末尾の決め）。差分は 17 行の追加・1 行の変更（`git diff` の numstat では 18 行の追加・1 行の削除）（`IAPIResponse r = await …` → `r = await …`）。**期待を確かめる行・`[Basis]`・`[TestCase]`・テスト名の差分は無い**。UTF-8 BOM は保たれ、制御文字は 0 件。`hooked` は変えていない。アプリ・ほかのファイルは変えていない（`git status` は `OrdTfShipScreenTests.cs` と本書だけ）。
- 低の指摘 1 件（2 章の文字コードの行）を直した。

### 8.1 壊す確かめ（`DeleteOrder` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を一時に足す。2 実行 `確定`・`取消`。`dotnet test` がアプリごと組み直す）

| | 直す前（HEAD に一時の行だけ。19:44:48〜19:45:49。アプリの組み直しを含む） | 直した後（直し＋一時の行。19:46:08〜19:46:42） |
| --- | --- | --- |
| 落ちた行・例外 | **2 実行とも** `ExpectDialogClosedAsync`（215 行）の `Microsoft.Playwright.PlaywrightException : Locator expected to be hidden`（`Expect "ToBeHiddenAsync" Locator("#shipDialog") with timeout 5000ms`、`unexpected value "visible"` を 14 回）。呼び出し元は当時の 1299 行。**見込みどおり**（クリックの待ちの時間切れではなく、5 秒の `Expect`） | **2 実行とも** `ExpectDialogClosedAsync` は通り、`Expect(Loc("#orderList")).ToBeVisibleAsync()`（直しの後の形で 1316 行。当時 1317 行）の `Microsoft.Playwright.PlaywrightException : Locator expected to be visible`（`Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 5000ms`）で落ちた。`Assert.That(hooked, …)` には届いていない（見込みどおり） |
| TearDown の失敗 | **無い**（1 件目の失敗だけ。原因は出ない） | **ある**：`2) 仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（仕掛けのスタックの 1291 行〔一時の行の位置〕。`TearDownAsync` の 86 行の `Assert.Fail`）。2 実行とも |
| 落ちるまでの時間 | `確定` **14 s**、`取消` **7 s** | `確定` **10 s**、`取消` **7 s** |

- **効いた壊し方が意図どおりか**：直す前は route が終わらずダイアログが閉じず、TearDown に原因が出ない。直した後は route が終わって成功の応答が返り（ダイアログが閉じる）、受注が残ったまま詳細に留まるので `#orderList` で落ち、TearDown の失敗が原因を指す。**直しが効いている**。見込みとの違いは無い（見込みで書いた「約 10 秒」は、`確定` の直す前の 14 s〔初回の組み直しの直後〕以外は 7〜10 s）。
- 件数：壊す確かめの 2 回の前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。後片付けは流れた。
- 一時の行は消した（`git diff` に `壊す確かめ` が 0 件。残るのは 2 章の直しだけ）。消した後に更新時刻を今にした。

### 8.2 全件（クラスごと。流しの前後と、流しの最中の約 45 秒ごとに外のプロセスを見た。1 つのスクリプトを 1 回だけ起動。起動の前に `iisexpress`・`testhost`・`vstest.console`・`MVC_Sample` のアプリ・テストの `dotnet` が 0 件であることを確かめた）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfShipScreenTests` | 19:46:58〜19:50:03 | **53 件すべて合格**（`[Test]`・`[TestCase]` の属性の数 53 と一致。`確定_取消_再読み込みの前に…`〔`確定`・`取消`〕を含む） |
| `OrdTfEditScreenTests` | 19:50:04〜19:54:39 | 96 件すべて合格（前の回の 96 件と同じ） |
| `OrdTfScreenTests` | 19:54:40〜20:00:46 | 106 件すべて合格 |
| `OrdTfDetailScreenTests` | 20:00:48〜20:02:20 | 29 件すべて合格 |
| `OrdTfReportScreenTests` | 20:02:21〜20:03:54 | 21 件すべて合格 |

- **揺れ 0**（失敗なし）。件数は、どの流しの前後も始めの値どおり。
- **外のテストのプロセス**：流しの前後はもちろん、**流しの最中**（19:47:45〜20:03:53 の約 45 秒ごと、計 約 20 回）も、`iisexpress`・`vstest.console`・`OpenTouryoSmokeTest`・`MultiPurposeAuthSite` のプロセスは見えなかった（見えたのは、この回自身の `testhost` だけ）。**重なり 0**。ただし、約 45 秒ごとの点の観察で、間は見ていない。
- 件数のずれ：出荷のクラスは属性の数と一致。前の回までの値は、編集の 96 のほかは持たない。
