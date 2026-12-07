# テスト仕様：出荷のテストの仕掛けの例外の扱い・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipHook](./test3-testfirst-OrdTfShipHook.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfShipHook-decisions.md)。
あわせて読んだ：[ケース 1 のテスト仕様](./test3-testfirst-OrdTfShipHook-mvc-tests.md)（承認済み。コミット 200e31b。8 章に直しの結果）、[OrdTfMsgCarry の決定のレポート](./test3-testfirst-OrdTfMsgCarry-decisions.md)（終わり 2、要レビュー 1・2）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ASPX・マスタ ページ・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 か所の仕掛け（と、そのための欄）だけ。段 2 の Red・段 3（計画）・段 4 は無い（対象の仕様「回し方」）。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減があれば差し戻し。
- **根拠の ID は新しく付けない**。既存のケースの根拠はそのまま。この回の直しは、テストが落ちたときの落ち方（原因を指すか）を良くする仕掛けの作りの変更で、仕様に照らして確かめる期待ではない。
- 設定の確かめ：このケースのテストは `AppHost`（IIS Express。空きポートを探して起動）でアプリを起動し、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`（`OrdTfShipScreenTests.cs` の `SetUp`）。確定・取消のボタンの押下は、子画面（ポップアップ `dlg`）で行う。

## 1. 今の作りの確かめ（コードを読んだ。`OrdTfShipScreenTests.cs`）

| 見たもの | 結果 |
| --- | --- |
| `RouteAsync` を使う箇所 | **1 か所だけ**（1745 行の `dlg.RouteAsync`。**子画面 `dlg` に付ける**〔ケース 1 は `page`〕）：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（`[TestCase("確定")]`・`[TestCase("取消")]` の 2 実行）。`SubmitGuard`（別ファイル）は範囲外 |
| その仕掛けの形 | 確定・取消が DB に届く POST（`target`：確定は子画面の 1 回目、取消は確認の後の 2 回目。`Interlocked.Increment(ref routed) == target`）を `route.FetchAsync(MaxRedirects = 0)` でサーバに処理させ、`TestData.DeleteOrder(e.O)` で受注を消し、`route.FulfillAsync(r)` で応答を返す。`catch` は **`PlaywrightException` だけ**（1760 行）。`IAPIResponse r` は `try` の中のローカル（1751 行） |
| 何が起きうるか | `DeleteOrder` の DB の例外などが `PlaywrightException` 以外で出ると、`FulfillAsync` に届かず route が終わらない。今は落ちていない |
| `SetUp`（66〜83 行）・`TearDown`（86〜91 行） | `hookError` の欄も、`TearDown` でそれを見る行も **無い**。`TearDown` は `context.CloseAsync()` → `data.CleanUp()` の順 |
| 手本（同じケースの `OrdTfEditScreenTests.cs`） | 欄 `private volatile Exception hookError;`（2275 行。`<summary>` つき）、`SetUp` で `hookError = null;`（48 行）、`TearDown` の最後に `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：" + hookError);`（69 行。**ブラウザを閉じ、`CleanUp` した後**）、仕掛けは `IAPIResponse r = null;` を `try` の外に置き（2293 行）、`catch (PlaywrightException) { … }`（2318 行）の次の **`catch (Exception ex)`**（2319〜2329 行）が、説明のコメント（2321 行）・`hookError = ex;`・**インラインの `try { if (r != null) Fulfill… else Continue… } catch (PlaywrightException) { … }`** を持つ。**このケースの編集のクラスには `FinishRouteAsync` の部品は無い**（ケース 1 とは違う）。同じ形が `HookNavigationAsync`（2484 行から。`r = null` は 2488 行、`catch (Exception ex)` は 2514〜2524 行、コメントは 2516 行）にもある |

## 2. 直す箇所・形（実装の決定。人に上げない）

出荷のクラス（`OrdTfShipScreenTests`）に、**このケースの編集のクラスの形（インライン）**をそのまま移す。**編集のクラスは変えない**。

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | 欄（`routed` の次） | `/// <summary>仕掛けの中で起きた、ページが閉じた以外の例外（あれば TearDown で失敗にして、落ち方が原因を指すようにする）</summary>` と `private volatile Exception hookError;` |
| 2 | `[SetUp]` | `hookError = null;` を `routed = 0;` の次に足す |
| 3 | `[TearDown]` | `data.CleanUp()` の**後**（最後の行）に `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`。**後片付け（`context.CloseAsync()`・`CleanUp()`）の前に `Assert.Fail` を置かない**（失敗にしても、受注・商品・顧客は必ず消える） |
| 4 | 仕掛け（1745 行） | `IAPIResponse r = null;` を `try` の外へ出し、中の宣言（`IAPIResponse r = await …`）は代入にする。`catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }` は残し、その次に、編集のクラスの 2319〜2329 行と同じ **`catch (Exception ex)`**（説明のコメント → `hookError = ex;` → インラインの `try { if (r != null) await route.FulfillAsync(new RouteFulfillOptions { Response = r }); else await route.ContinueAsync(); } catch (PlaywrightException) { /* すでに終わった・ページが閉じた */ }`）を足す。コメントは `// ほかの例外（DB の削除など）：控えて、route を終わらせる（終わらせないと確定・取消が時間切れになり、落ち方が原因を指さない）。TearDown で失敗にする`（編集のクラスの 2321 行の趣旨）。**`try` の中の処理（`route.Request.Method == "POST"`・`Interlocked.Increment(ref routed) == target`・`FetchAsync`・`DeleteOrder`・`FulfillAsync`・`ContinueAsync`）は、`r` の宣言を外へ出す 1 行以外、変えない** |

実装の決定：

- **`FinishRouteAsync` の部品を足さず、編集のクラスと同じインラインの形にする**。理由：このケースの手本（編集のクラス）がインラインで、部品が無い。部品を足すと、手本と形が違う（ケース 1 は編集のクラスに部品があったので部品を足した）。**ケース 1・2 と形が違うのは、ケースごとに手本（編集のクラス）にそろえるため**。共通の部品にもまとめない（範囲外のファイルに触るため。ケース 1 と同じ）。
- `r` が `FetchAsync` の後なら応答を返す（サーバはコミット済み。ブラウザには成功の応答を返し、画面は進む）。`FetchAsync` より前・中で例外が起きたときは `r == null` で `ContinueAsync`。どちらでも route は終わる。失敗の原因は `TearDown` で出る。
- `PlaywrightException`（子画面が閉じた・要求の取り消し）は今までどおり黙って終える。**子画面は、確定・取消が成功すると閉じる**ので、`FulfillAsync` の後に閉じた例外は `PlaywrightException` として無視される（今までと同じ）。
- `hookError` を見る場所を TearDown にする理由：仕掛けは Playwright のコールバックのスレッドで動き、そこで投げてもテストの流れに届かない。編集のクラスと同じ。
- 文字コード：既存の `.cs` は UTF-8 BOM のまま。ファイルヘッダの更新履歴に 1 行足す（例：`2026/12/07  実装役  確定・取消の仕掛けの例外の扱い（OrdTfShipHook）`）。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ（仕掛けの中で一時的に例外を投げ、確定・取消が時間切れにならず、TearDown の失敗が原因を指すことを確かめてから、消す）

対象は 2 実行（`確定`・`取消`）。仕掛けの `try` の中の `TestData.DeleteOrder(e.O);` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を 1 行足して流す。

**見込み（落ちる行と TearDown の有無。実測で確かめ、違えば実際の値を書いたうえで、効いた壊し方が意図どおりかも書く）**

| | 直す前（HEAD に一時の行だけ） | 直した後（2 章の直し＋一時の行） |
| --- | --- | --- |
| `確定` | 確定の POST（`PostAsync(dlg, "#btnMain1")`）の応答が届かない（route が終わらない）。`PostAsync` の `RunAndWaitForResponseAsync` は `Timeout = 60000`、`IgnoreIfClosedAsync` は 3 秒待つので、**落ちるのは `PostAsync`（子画面が閉じない）で、`TimeoutException`（応答待ち）か、クリックの待ち（既定 5 秒）の例外になる見込み**。**TearDown の失敗は無い**。時間は、応答待ちなら 60 秒＋3 秒、クリックの待ちなら 5 秒＋3 秒 | route が終わって成功の応答が返り、`PostAsync`・`ExpectDialogClosedAsync` は通る。親の再読み込み（`ExpectParentReloadedAsync`。15 秒まで）も通るが、**受注が残ったまま詳細に残る**ので、**1774 行の `Expect(Loc("#orderList")).ToBeVisibleAsync(Long)`（`Long` ＝ 60 秒。本体の待ち）で落ちる**。落ちるまで **60 秒を超える**（Web Forms は本体の待ちで長くなる。対象の仕様「回し方」3）。**TearDown の失敗が出る** |
| `取消` | 1 回目の POST（確認を出す。`target` に当たらず `ContinueAsync`）は通り、確認の「はい」（`AnswerAsync(dlg, true)`）の 2 回目の POST が route で止まる。`ExpectDialogClosedAsync`（10 秒）が **`子画面が閉じていない`**（`Assert.That(dlg.IsClosed, Is.True, …)`）で落ちる見込み。**TearDown の失敗は無い**。時間は約 10 秒 | 同じく `ExpectDialogClosedAsync` は通り、親の再読み込みの後、`#orderList` の `ToBeVisibleAsync(Long)`（60 秒）で落ちる。**TearDown の失敗が出る** |

- **TearDown の失敗の文言**：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（実際の値を、結果に書く）。
- **結果に書くもの**：両方（直す前・直した後）の**実際の落ち方（行・例外の型・メッセージ）を省略せずに**、**2 実行それぞれの落ちるまでの時間（テストの所要時間）**とあわせて書く。**直した後の見込みの 60 秒超は「Web Forms の本体の待ち（`Long`）」で、時間切れ（応答待ち）ではない**ので、「TimeoutException でないこと」を合否の基準にしない。効いたかは、直す前に `ExpectDialogClosedAsync`／`PostAsync` で落ち TearDown が無いこと、直した後に `ExpectDialogClosedAsync` を通って `#orderList` で落ち TearDown が原因を指すことで見る。
- 後片付けが流れる：流しの後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
- **比較のために、直す前（HEAD）の落ち方も 1 回だけ流して記録する**。順番：
  1. HEAD のまま、一時の行を足して 2 実行を流し、落ち方（上の表の「直す前」）と所要時間を記録し、一時の行を消す。
  2. 2 章の直しを入れ、一時の行を足して 2 実行を流し、落ち方（上の表の「直した後」）と所要時間を記録し、一時の行を消す。
  3. `git diff` で、残るのが 2 章の直しだけ（一時の行・`壊す確かめ` の文字列が無い）ことを確かめる。
- 戻したファイルは、更新時刻を今にしてから組み直して流す（増分ビルドが壊した版を使うのを避ける）。**Web は変えない**ので、E2E のプロジェクトだけを組み直す（Web を組み直した直後は、初回のビューのコンパイルで時間切れが出うる。その時間が出たら書く）。

### 3.2 全件

直し・壊す確かめを消した後に、`OrdTfShipScreenTests` の全件を流し、続けて E2E の全件を、テストのクラスで分けて流す（`WebForms_Sample.E2ETests` の全クラス：`OrdTfEditScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`。クラスの数と件数は流して書く）。流しの前後に `scripts\db-counts.ps1`（在庫の合計・未出荷の件数が始めと同じ）。1 つのスクリプトを 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセス（外の iisexpress など）は止めず、動いていれば重なり（時刻）として記録する。Web Forms の温めの時間切れ（Web の組み直しの直後）も見る。

## 4. 突き合わせ（ほかのケースの仕掛けを写すので、1 件ずつ）

写し元：このケースの `OrdTfEditScreenTests` の `HookSaveAsync`（2289〜2333 行）・`HookNavigationAsync`・欄・`SetUp`・`TearDown`。**ケース 1 の出荷のクラス（コミット 200e31b）の形は、部品 `FinishRouteAsync` を呼ぶ形で、このケースの手本とは違う**（写さない）。

| 写し元にあるもの | 出荷のクラス | 一致 |
| --- | --- | --- |
| `private volatile Exception hookError;`（`volatile`。コールバックのスレッドから書くため）と `<summary>` | 足す（#1） | 同じ（`<summary>` の「（HookNavigationAsync）」は書かない） |
| `SetUp` で `hookError = null;` | 足す（#2） | 同じ |
| `TearDown` の最後で `Assert.Fail`（ブラウザを閉じ・`CleanUp` した後） | 足す（#3）。メッセージの仕掛けの名前は「確定・取消の route」 | 名前だけ変える |
| `IAPIResponse r = null;` を `try` の外 | そうする（#4） | 同じ |
| `catch (PlaywrightException) {…}` の次の `catch (Exception ex)`（説明のコメント → `hookError = ex;` → インラインの `Fulfill`／`Continue` を `PlaywrightException` で囲む） | 足す（#4） | コメントの文言は出荷のクラスの仕掛けに合わせる（趣旨は同じ） |
| 部品 `FinishRouteAsync` | **足さない**（編集のクラスにも無い） | ケース 1 とは違う（手本に合わせる） |
| 出荷のクラス固有：route を **`dlg`（子画面）**に付ける、`Interlocked.Increment(ref routed) == target`（確定は 1、取消は 2）、`DeleteOrder` を `Fetch` の後・`Fulfill` の前に行う、`confirm` と `取消` の 2 実行で同じ仕掛け | **変えない** | — |

## 5. 範囲外・申し送り

- `SubmitGuard.cs` の仕掛け（待つだけ。DB も解釈もしない）・編集のクラスの仕掛け・アプリ・`SC-ORD-05`・Windows Forms：範囲外（対象の仕様）。
- 出荷のクラスの `catch (PlaywrightException)` のうち、`IgnoreIfClosedAsync` を呼ぶもの（269・293・317 行）・1233 行の `FillAsync` の代わりの手段への切り替えは、仕掛け（route）ではなく、子画面が閉じる経路などの扱い。**直さない**。
- 仕掛けのほかに直したい所を見つけたら、直さずに決定のレポートへ書く（なし。段 1 の時点）。

## 6. 仕様の決定

**なし**（仕様から決めることが無い。作り方の選択は 2 章の実装の決定）。

## 7. 段 1 の結果

- 足すケース：**なし**。直すのは出荷のクラスの確定・取消の仕掛けの 1 か所（欄・`SetUp`・`TearDown`・`catch` の 4 点。2 章）。期待値の変更は無い。
- 実装の決定：**このケースの編集のクラスの形（インライン。部品を足さない）に揃える**（ケース 1 は部品を呼ぶ形。手本が違うため）。共通の部品にはまとめない。
- 壊す確かめ：仕掛けの中の例外で、確定・取消の route が終わり、TearDown が原因を指すこと（3.1。直す前の落ち方も 1 回比べる。直した後は `Long`（60 秒）の待ちで落ちるので長い）。
- 段 2 の Red・段 3・段 4 は無い（この回はテストだけを直す）。

## 8. 直しの結果（直し・壊す確かめ・全件。2026-12-07 19:08〜19:34。計画：[docs/plan/test3-testfirst-OrdTfShipHook-webforms.md](../plan/test3-testfirst-OrdTfShipHook-webforms.md)）

- 直し：2 章の 4 点を `OrdTfShipScreenTests.cs` に入れた（ファイルヘッダの更新履歴に 1 行足した）。差分は 19 行の追加・1 行の変更（`IAPIResponse r = await …` → `r = await …`）。**期待を確かめる行・`[Basis]`・`[TestCase]`・テスト名の差分は無い**。UTF-8 BOM は保たれ、制御文字は 0 件。アプリ・ほかのファイルは変えていない（`git status` は `OrdTfShipScreenTests.cs` と本書だけ）。
- 低の指摘 2 件を直した（13 行：`AppHost` は「空きポートを探して起動」〔`AppHost.cs` の 47〜52 行を確かめた〕、23 行：`HookNavigationAsync` の行番号）。

### 8.1 壊す確かめ（`DeleteOrder` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を一時に足す。2 実行 `確定`・`取消`。E2E のプロジェクトだけを組み直した）

| | 直す前（HEAD に一時の行だけ。19:08〜19:10） | 直した後（直し＋一時の行。19:10〜19:12） |
| --- | --- | --- |
| `確定` | **`System.TimeoutException : Timeout 5000ms exceeded.`**（`waiting for Locator("#btnMain1")` → `attempting click action`。`PostAsync`〔265 行〕のクリックの待ち。`IgnoreIfClosedAsync` の 3 秒の後に例外を投げ直す。呼び出し元は当時の 1765 行）。**クリックの待ち（5 秒）の例外**で、見込みの 2 通りのうち後者。TearDown の失敗は **無い** | `PostAsync`・`ExpectDialogClosedAsync`・親の再読み込みは通り、**`Expect(Loc("#orderList")).ToBeVisibleAsync(Long)`（直しの後の形で 1792 行）の `Microsoft.Playwright.PlaywrightException : Locator expected to be visible`（`Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 60000ms`）で落ちた**。**TearDown の失敗が出た**：`2) 仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（仕掛けのスタックの 1759 行〔一時の行の位置〕。`TearDownAsync` の 97 行の `Assert.Fail`） |
| `取消` | **`子画面が閉じていない`**（`Assert.That(dlg.IsClosed, Is.True)`。`Expected: True／But was: False`。`ExpectDialogClosedAsync` の 277 行、`AnswerAsync` の 318 行、テストの 1770 行。見込みどおり）。TearDown の失敗は **無い** | 同じ `#orderList` の `ToBeVisibleAsync(Long)`（60 秒）で落ちた。TearDown の失敗が **出た**（同じ文言） |
| 落ちるまでの時間 | `確定` **10 s**、`取消` **14 s**（温め 8903 ms を含まない。テストの所要時間） | `確定` **1 分 5 秒**、`取消` **1 分 4 秒**（`Long`＝60 秒の本体の待ち。温め 4751 ms） |

- **効いた壊し方が意図どおりか**：直す前は route が終わらず（`確定`はクリックの待ちの時間切れ、`取消`は子画面が閉じない）、TearDown に原因が出ない。直した後は route が終わって成功の応答が返り（ダイアログが閉じ、親が再読み込みされる）、受注が残ったまま詳細に留まるので `#orderList` で落ち、TearDown の失敗が原因を指す。**直しが効いている**。見込みとの違いは、直す前の `確定`の落ち方が応答待ち（60 秒）でなくクリックの待ち（5 秒）だったことだけ（見込みに 2 通りを書いていた）。直した後の 60 秒超は `Long` の本体の待ちで、応答待ちの時間切れではない。
- 件数：壊す確かめの 2 回の前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。後片付けは流れた。
- 一時の行は消した（`git diff` に `壊す確かめ` が 0 件。残るのは 2 章の直しだけ）。消した後に更新時刻を今にして組み直した。

### 8.2 全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動。起動の前に `iisexpress`・`testhost`・`vstest.console` が 0 件であることを確かめた）

| クラス | 時刻 | 結果 | 温め（WU-1） |
| --- | --- | --- | --- |
| `OrdTfShipScreenTests` | 19:13:12〜19:17:32 | **65 件すべて合格**（4 分 17 秒。`確定_取消_再読み込みの前に…`〔`確定`・`取消`〕を含む） | 4936 ms |
| `OrdTfEditScreenTests` | 19:17:33〜19:24:46 | 96 件すべて合格（7 分 10 秒。前の回の 96 件と同じ） | 4919 ms |
| `OrdTfScreenTests` | 19:24:47〜19:30:09 | **85 件中 84 件合格・1 件失敗**（5 分 18 秒）：`検索_送信すると処理中ダイアログが出る`（14 s）。`OrdTfScreenTests.cs:569` の `Expect(Rows).ToHaveCountAsync(2, Timeout=10000)` が `Locator expected to have count '2'／But was: '0'`（`/Aspx/OrdTf/OrdTf.aspx` へ遷移はしたが、行が 20 回とも 0 件）。**揺れ**（下） | 5064 ms |
| `OrdTfDetailScreenTests` | 19:30:10〜19:32:38 | 35 件すべて合格（2 分 25 秒） | 4775 ms |

- 件数が前の回とずれたか：出荷のクラスは **65 件**（`[TestCase]` を数えた実行数。前の回までの値を本書は持たない。クラスの `[Test]`・`[TestCase]` を数えて確かめた）。ほかは 96・85・35 で、前の回の編集 96 と同じ。ずれは無い。
- **温めの時間切れ**：4 回の流しの温め（WU-1）は 4.8〜5.1 秒で、時間切れは 0 件（Web は組み直していない。E2E のプロジェクトだけを組み直した）。
- **揺れ 1 件（`OrdTfScreenTests` の `検索_送信すると処理中ダイアログが出る`）**：仕掛け（確定・取消の route）を使わないテストで、この回の直しと無関係。`SubmitGuard.HoldPostsAsync` で POST を止め、処理中ダイアログを見た後、検索結果の行を待つ 10 秒が足りなかった形。**単独で 3 回流して 3 回とも合格**（19:32:54〜19:34:04。所要 6〜7 s）。流しの最中の外のテストのプロセスは、流しの前後のどの確かめにも出なかった（前後の確かめだけで、最中は見ていない）ので、重なりは確かめられない。ほかの 3 クラス（出荷・編集・詳細）は揺れ 0。
- 件数は、どの流しの前後も、単独の再実行の後も始めの値どおり。
