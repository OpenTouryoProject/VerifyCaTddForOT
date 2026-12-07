# テスト仕様：出荷のテストの仕掛けの例外の扱い・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipHook](./test3-testfirst-OrdTfShipHook.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfShipHook-decisions.md)。
あわせて読んだ：[OrdTfMsgCarry の決定のレポート](./test3-testfirst-OrdTfMsgCarry-decisions.md)（終わり 2・要レビュー 1・2）、[OrdTfMsgCarry ケース 1 のテスト仕様](./test3-testfirst-OrdTfMsgCarry-mvc-tests.md)（仕掛けの例外の扱いの行）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ビュー・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 か所の仕掛け（と、そのための欄・部品）だけ。段 2 の Red・段 3（計画）・段 4 は無い（対象の仕様「回し方」）。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減があれば差し戻し。
- **根拠の ID（`EV-*`・`DEC-*`）は新しく付けない**。既存のケースの根拠は、そのまま（変えない）。この回の直しは、テストが落ちたときの落ち方（原因を指すか）を良くする仕掛けの作りの変更で、仕様に照らして確かめる期待ではない。

## 1. 今の作りの確かめ（コードを読んだ。`OrdTfShipScreenTests.cs`）

| 見たもの | 結果 |
| --- | --- |
| `RouteAsync` を使う箇所 | **1 か所だけ**（1526 行）：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（`[TestCase("確定")]`・`[TestCase("取消")]` の 2 実行）。ほかに `page.RouteAsync` はこのファイルに無い（`SubmitGuard`〔`HoldAndCountPostsAsync`〕は別ファイル。範囲外） |
| その仕掛けの形 | 確定・取消の POST の最初の 1 回（`Interlocked.Exchange(ref routed, 1) == 0`）を `route.FetchAsync(MaxRedirects = 0)` でサーバに処理させ、`TestData.DeleteOrder(e.O)` で受注を消し、`route.FulfillAsync(r)` で応答を返す。`catch` は **`PlaywrightException` だけ**（1541 行）。`IAPIResponse r` は `try` の中のローカル |
| 何が起きうるか | `DeleteOrder` の DB の例外などが `PlaywrightException` 以外で出ると、`FulfillAsync` に届かず route が終わらない。確定・取消は応答が返らず時間切れ（5 秒）になり、落ち方が原因（DB の例外）を指さない。**今は落ちていない**（今の全件は合格） |
| `[SetUp]`・`[TearDown]`（68〜101 行） | `hookError` の欄も、`TearDown` でそれを見る行も **無い**。`TearDown` は `context.CloseAsync()` → `data.CleanUp()` の順 |
| 手本（同じケースの `OrdTfEditScreenTests.cs`） | 欄 `private volatile Exception hookError;`（55 行）、`SetUp` で `hookError = null;`（65 行）、`TearDown` の最後に `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync）の中で例外が起きた：" + hookError);`（90 行。**ブラウザを閉じ、`CleanUp` した後**）、部品 `FinishRouteAsync(IRoute route, IAPIResponse r)`（2423 行。`r` があれば `FulfillAsync`、無ければ `ContinueAsync`。`PlaywrightException` は無視）、仕掛けの `catch (PlaywrightException) { … } catch (Exception ex) { hookError = ex; await FinishRouteAsync(route, r); }`（`FinishRouteAsync` を呼ぶ形は `HookNavigationAsync` の 2461〜2465 行と `HookSaveThenEditAsync` の 2510〜2513 行。`HookSaveAsync` の 2272〜2283 行は部品を呼ばず、中で `Fulfill`・`Continue` を書く形で、`catch` に説明のコメント〔2275 行〕を持つ）。`r` は `try` の外で `IAPIResponse r = null;` と宣言する |

## 2. 直す箇所・形（実装の決定。人に上げない）

出荷のクラス（`OrdTfShipScreenTests`）に、編集のクラスの形をそのまま移す。**編集のクラスは変えない**。

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | 欄（`routed` の次） | `/// <summary>仕掛けの中で起きた、ページが閉じた以外の例外（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>` と `private volatile Exception hookError;` |
| 2 | `[SetUp]` | `hookError = null;` を `routed = 0;` の次に足す |
| 3 | `[TearDown]` | `data.CleanUp()` の**後**（最後の行）に `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`。**後片付け（`context.CloseAsync()`・`CleanUp()`）の前に `Assert.Fail` を置かない**（失敗にしても、受注・商品・顧客は必ず消える） |
| 4 | 部品 | `private static async Task FinishRouteAsync(IRoute route, IAPIResponse r)` を、`OrdTfEditScreenTests` と同じ中身で private に足す（操作の部品の節。写し：編集のクラスの 2423〜2431 行） |
| 5 | 仕掛け（1526 行） | `IAPIResponse r = null;` を `try` の外へ出す（中の宣言は代入にする）。`catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }` は残し、その次に `catch (Exception ex) { hookError = ex; await FinishRouteAsync(route, r); }` を足す。**`catch (Exception ex)` には、`HookSaveAsync`（2275 行）と同じ趣旨の説明のコメントを付ける**（決めた形。手本の `FinishRouteAsync` を呼ぶ形は部品の名前で趣旨が分かるが、出荷のクラスのインラインの仕掛けは読み手に手がかりが無いため）：`// ほかの例外（DB の削除など）：控えて、route を終わらせる（終わらせないと確定・取消が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする`。**`try` の中の処理（`route.Request.Method == "POST"`・`Interlocked.Exchange`・`FetchAsync`・`DeleteOrder`・`FulfillAsync`・`ContinueAsync`）は 1 行も変えない** |

実装の決定：

- **共通の部品にまとめない**（対象の仕様は「段 1 で決めてよい」）。理由：編集のクラスは変えない範囲で、出荷のクラスとは別のクラス（private 部品）。3 ケースで同じ形の複製になるが、`FinishRouteAsync` は 8 行で、まとめるにはクラスをまたぐ共通の置き場所（`SubmitGuard` のような静的クラス）が要り、**範囲外のファイルに触る**。複製の乖離は、編集のクラスと同じ形であることを本書 1 章の行番号で突き合わせて防ぐ。
- **`FinishRouteAsync` は、`r` が `FetchAsync` の後なら応答を返す**（サーバはコミット済み。ブラウザには成功の応答を返し、画面は進む）。**例外が `FetchAsync` より前・中で起きたときは `r == null` で `ContinueAsync`**。どちらでも route は終わる（時間切れにならない）。失敗の原因は `TearDown` で出る。
- **`catch (Exception ex)` が捕まえるもの**：`DeleteOrder` の DB の例外・`FetchAsync` の `PlaywrightException` 以外の例外など。`PlaywrightException`（ページが閉じた・要求の取り消し）は今までどおり黙って終える。
- **`hookError` を見る場所を TearDown にする理由**：仕掛けは Playwright のコールバックのスレッドで動くので、そこで投げてもテストの流れに届かない。編集のクラスと同じ。
- 文字コード：既存の `.cs` は UTF-8 BOM のまま（先頭の BOM を壊さない）。ファイルヘッダの更新履歴に 1 行足す（例：`2026/12/07  実装役  確定・取消の仕掛けの例外の扱い（OrdTfShipHook）`）。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ（仕掛けの中で一時的に例外を投げ、確定・取消が時間切れにならず、TearDown の失敗が原因を指すことを確かめてから、消す）

対象は 2 実行（`確定`・`取消`）。仕掛けの `try` の中の `TestData.DeleteOrder(e.O);` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を 1 行足して流す。

| 見込み | 見るもの |
| --- | --- |
| **直す前（HEAD に一時の行だけ）** | 確定・取消は `ordtf-ship.js:56` の fetch で POST する。route が終わらず fetch が返らないので、**`ExpectDialogClosedAsync`（`#shipDialog` の `ToBeHiddenAsync`。`OrdTfShipScreenTests.cs` 228〜231 行）の 5 秒の `Expect` が失敗する。`TearDown` の失敗は無い**（原因が出ない） |
| **直した後（2 章の直し＋一時の行）** | `FetchAsync` の後に投げるので、`catch (Exception ex)` → `FinishRouteAsync(route, r)`（`r` は成功の応答）で、ブラウザには成功の応答が返る。**`ExpectDialogClosedAsync` は通り**、受注が残ったまま詳細へ移るので、**1546 行の `Expect(Loc("#orderList")).ToBeVisibleAsync()` の 5 秒の `Expect` で落ちる**。**`TearDown` の失敗が出る** |
| 結果に書くもの | **両方の実際の落ち方（行・例外の型・メッセージ）を省略せずに**、**2 実行（`確定`・`取消`）それぞれの落ちるまでの時間（テストの所要時間）**とあわせて書く。「`TimeoutException` でないこと」を合否の基準にしない |
| **TearDown の失敗が原因を指す** | 失敗メッセージに `仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外` が出る（実際の値を、結果に書く） |
| 後片付けが流れる | 流しの後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21） |
| **壊さなければ通る** | 一時の行を消した後、2 実行が通る |

- **比較のために、直す前（HEAD）の落ち方も 1 回だけ流して記録する**。順番：
  1. HEAD のまま、一時の行を足して 2 実行を流し、落ち方（上の表の「直す前」）と所要時間を記録し、一時の行を消す。
  2. 2 章の直しを入れ、一時の行を足して 2 実行を流し、落ち方（上の表の「直した後」）と所要時間を記録し、一時の行を消す。
  3. `git diff` で、残るのが 2 章の直しだけ（一時の行・`壊す確かめ` の文字列が無い）ことを確かめる。
- 戻したファイルは、更新時刻を今にしてから組み直して流す（増分ビルドが壊した版を使うのを避ける）。

### 3.2 全件

直し・壊す確かめを消した後に、`OrdTfShipScreenTests` の全件（63 件）を流し、続けて E2E の全件を、テストのクラスで分けて流す（`OrdTfEditScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`。ほかの E2E のクラスも含めて、`MVC_Sample.E2ETests` の全クラス）。流しの前後に `scripts\db-counts.ps1`（在庫の合計・未出荷の件数が始めと同じ）。1 つのスクリプトを 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセスが動いていれば、重なりとして記録する。

## 4. 突き合わせ（ほかのケースの仕掛けを写すので、1 件ずつ）

写し元：`OrdTfEditScreenTests` の `HookNavigationAsync`（2439〜2467 行）・`FinishRouteAsync`・欄・`SetUp`・`TearDown`。

| 写し元にあるもの | 出荷のクラス | 一致 |
| --- | --- | --- |
| `private volatile Exception hookError;`（`volatile`。コールバックのスレッドから書くため） | 足す（#1） | 同じ |
| `SetUp` で `hookError = null;` | 足す（#2） | 同じ |
| `TearDown` の最後で `Assert.Fail`（ブラウザを閉じ・`CleanUp` した後） | 足す（#3）。メッセージの仕掛けの名前は、出荷のクラスの仕掛け（確定・取消の route）に合わせる | 名前だけ変える |
| `IAPIResponse r = null;` を `try` の外 | そうする（#5） | 同じ |
| `catch (PlaywrightException) {…}` の次の `catch (Exception ex) { hookError = ex; await FinishRouteAsync(route, r); }` | 足す（#5） | コメントを足す（`HookSaveAsync` の 2275 行の趣旨。#5） |
| `FinishRouteAsync`（`r != null` で `FulfillAsync`・無ければ `ContinueAsync`。`PlaywrightException` は無視） | 足す（#4） | 同じ |
| 編集のクラスの `routed` が `Interlocked.Exchange` | 出荷のクラスは既に同じ | 変えない |
| **写し元に無いもの（出荷のクラス固有）**：`TestData.DeleteOrder(e.O)` を route の中で行う（受注を消すのは `Fetch` の後・`Fulfill` の前）。`confirm` と `取消` の 2 実行で同じ仕掛け | **変えない**（`try` の中身は 1 行も変えない） | — |

## 5. 範囲外・申し送り

- `SubmitGuard.cs` の仕掛け（待つだけ。DB も解釈もしない）・編集のクラスの仕掛け・アプリ・`SC-ORD-05`・Windows Forms：範囲外（対象の仕様）。
- 出荷のクラスの `確定_出荷日の5桁の年は…` の `catch (PlaywrightException)`（1080 行）は、仕掛けではなく `FillAsync` の代わりの手段への切り替え（仕掛けの例外の扱いとは別）。**直さない**。
- 仕掛けのほかに直したい所を見つけたら、直さずに決定のレポートへ書く（なし。段 1 の時点）。

## 6. 仕様の決定

**なし**（仕様から決めることが無い。作り方の選択は 2 章の実装の決定）。

## 7. 段 1 の結果

- 足すケース：**なし**（新しいケースは足さない）。直すのは出荷のクラスの確定・取消の仕掛けの 1 か所（欄・`SetUp`・`TearDown`・部品・`catch` の 5 点。2 章）。期待値の変更は無い。
- 実装の決定：編集のクラスの形に揃える（共通の部品にはまとめない。理由は 2 章）。
- 壊す確かめ：仕掛けの中の例外で、確定・取消が時間切れにならず、TearDown が原因を指すこと（3.1。直す前の落ち方も 1 回比べる）。
- 段 2 の Red・段 3・段 4 は無い（この回はテストだけを直す）。

## 8. 直しの結果（直し・壊す確かめ・全件。2026-12-07 18:38〜18:55。計画：[docs/plan/test3-testfirst-OrdTfShipHook-mvc.md](../plan/test3-testfirst-OrdTfShipHook-mvc.md)）

- 直し：2 章の 5 点を `OrdTfShipScreenTests.cs` に入れた（ファイルヘッダの更新履歴に 1 行足した）。差分は 25 行の追加・1 行の変更（`IAPIResponse r = await …` → `r = await …`）。**期待を確かめる行・`[Basis]`・`[TestCase]`・テスト名の差分は無い**。UTF-8 BOM は保たれ、制御文字は 0 件。`try` の中の処理は、`r` の宣言を外へ出した 1 行以外は変えていない。アプリ・ほかのファイルは変えていない（`git status` は `OrdTfShipScreenTests.cs` だけ）。

### 8.1 壊す確かめ（`DeleteOrder` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を一時に足す。2 実行 `確定`・`取消`）

| | 直す前（HEAD に一時の行だけ。18:38〜18:40） | 直した後（直し＋一時の行。18:40〜18:42） |
| --- | --- | --- |
| 落ちた行・例外 | **2 実行とも** `ExpectDialogClosedAsync`（230 行）の `Microsoft.Playwright.PlaywrightException : Locator expected to be hidden`（`Expect "ToBeHiddenAsync" Locator("#shipDialog") with timeout 5000ms`、`unexpected value "visible"` を 13 回。ダイアログが開いたまま〔確定・取消のボタンが無効化されたまま。route が終わらず fetch が返らない〕）。呼び出し元は 1546 行（当時） | **2 実行とも** `ExpectDialogClosedAsync` は通り、`Expect(Loc("#orderList")).ToBeVisibleAsync()`（直しの後の形で 1570 行）の `Microsoft.Playwright.PlaywrightException : Locator expected to be visible`（`Error: element(s) not found`、`Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 5000ms`）で落ちた。画面は詳細のまま（`受注 ID … の出荷情報を更新しました。`・`出荷済`。受注が残ったまま詳細へ移った） |
| TearDown の失敗 | **無い**（1 件目の失敗だけ。原因は出ない） | **ある**：`2) 仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（`OrdTfShipScreenTests.cs:行 1551`〔一時の行の位置〕の仕掛けのスタック付き。`TearDownAsync` の 104 行の `Assert.Fail`）。2 実行とも |
| 落ちるまでの時間 | `確定` 16 s（1 回目）・13 s（2 回目）、`取消` 14 s（2 回目。1 回目は表示を絞って読めなかった） | `確定` 10 s、`取消` 6 s（Web の組み直し〔2 回目の組み直し〕の後の初回を含む） |

- **効いた壊し方が意図どおりか**：直す前は route が終わらず、直した後は route が終わって成功の応答が返る（`ExpectDialogClosedAsync` を通る）ので、**直しが効いている**。直した後に落ちる行は見込み（`#orderList`）どおり。時間は、どちらも 5 秒の `Expect` 1 回を含み、時間切れ（`TimeoutException`）にはならない。直す前でも、落ち方が `Expect` の失敗で原因（DB の例外）が出ないことは見込みどおり。
- 件数：壊す確かめの 2 回の前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。後片付けは流れた。
- 一時の行は消した（`git diff` に `壊す確かめ` が 0 件。残るのは 2 章の直しだけ）。消した後に更新時刻を今にして組み直した。

### 8.2 全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動。起動の前に `iisexpress`・`testhost`・`vstest.console`・テストの `dotnet test` が残っていないことを確かめた）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfShipScreenTests` | 18:42:21〜18:45:02 | 63 件すべて合格（2 分 38 秒。`確定_取消_再読み込みの前に…`〔`確定`・`取消`〕を含む） |
| `OrdTfEditScreenTests` | 18:45:03〜18:49:14 | 97 件すべて合格（4 分 9 秒） |
| `OrdTfScreenTests` | 18:49:16〜18:53:25 | 85 件すべて合格（4 分 7 秒） |
| `OrdTfDetailScreenTests` | 18:53:26〜18:55:11 | 35 件すべて合格（1 分 42 秒） |

- **揺れ 0**（失敗なし）。件数は、どの流しの前後も始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は 11077 のまま）。
- **ほかのテストのプロセス**：各流しの前後で、`iisexpress`・`testhost`・`vstest.console` は 0 件（流しの前後の確かめ。流しの最中は見ていない）。このリポジトリの外の iisexpress（`OpenTouryoSmokeTest\deploy_core\web`。指示では 18:36 から）は止めていない。流しの前後の一覧には出なかった。重なりの影響は見えない。
