# テスト仕様：既存の E2E の揺れを直す・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfFlakyFix](./test3-testfirst-OrdTfFlakyFix.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfFlakyFix-decisions.md)。
あわせて読んだ：**ケース 2・3 のテスト仕様**（[mvc-core-tests](./test3-testfirst-OrdTfFlakyFix-mvc-core-tests.md)・[webforms-tests](./test3-testfirst-OrdTfFlakyFix-webforms-tests.md)。承認・コミット済み〔a8aa2f1・304785e〕。形を同じにそろえる）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ビュー・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `MVC_Sample\MVC_Sample.E2ETests\` の下の `.cs`（2 章）だけ。段 2 の Red・段 3（計画）は無い。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減・書き換えがあれば差し戻し。
- **根拠の ID は新しく付けない**。
- 設定の確かめ（実物を読んだ）：E2E のプロジェクト `MVC_Sample.E2ETests.csproj` は SDK 形式・`net48`（`dotnet build`・`dotnet test` で組んで流す。この段で `dotnet build` が通ることと `--list-tests` の件数を確かめた。`.cs` は自動で含まれる）。`AppHost.cs` が IIS Express でアプリを起動する（ASP.NET State Service〔`aspnet_state`〕が要る。段の始めに Running を確かめた）。各テストで `context` と `page` を作り直し、`TearDown` で閉じる（購読はそのテストの `page` に付くので、前のテストの要求は混ざらない。解除は要らない）。C# は net48 の既定の言語版（7.3）。名前空間は `MVC_Sample.E2ETests`。
- **壊す確かめで一時の追加をした後は、必ず組み直してから流す**（`dotnet build`。`--no-build` で古い DLL を流すと、一時の追加が反映されず「落ちない」と誤る。ケース 3 の直しの段で実際に起きた）。直した版に戻した後も同じ。

## 1. 洗い出し

### 1.1 A：イベントでコレクションに足して、テストの側で読む形

**探し方（検索の語。`MVC_Sample\MVC_Sample.E2ETests\*.cs` の全 14 ファイル〔`git ls-files` の `.cs`。補助 9 つとテストの 5 クラス〕に対して）**

1. 購読の形：`\.(Request|Response|Console|Dialog|Download|PageError|Popup|RequestFinished|RequestFailed|WebSocket|Load|Close|FrameNavigated|Worker|WebError)\s*\+=`（`page`・`context`・`dlg` の別を問わない）と、`\+=\s*(\(|async|delegate)`・`\.On[A-Z][A-Za-z]*\(`・`WaitForRequest`・`WaitForResponse`（`RunAndWaitForResponseAsync` は 1 回限りの待ちなので除く）。
2. 足す先の形：`new List<`・`new HashSet`・`ConcurrentBag`、`RouteAsync`・`Interlocked`。
3. 使う側：`RecordPosts`・`ExpectNoPostAsync` の呼び出し元と、`requests`・`posts` を読む `Assert` を全部。

結果（2026-12-13）：購読は **7 か所**（`page.Request` が 4、`page.Dialog` が 3）。`Console`・`Response`・`PageError` 等の購読・`context` への購読は無い。`AppHost.cs` の標準出力の受け取りはコレクションに足さない。route のコールバックが触るのは `Interlocked` の整数と `SubmitGuard` の `PostCounter`（守り済み）だけ。**このケースには `StartRecordingAsync`・`AssertReportRequest` は無い**（ケース 3 のみ）。

| # | 箇所（ケース 1） | 足す側 | 読む側 | 判定 |
| --- | --- | --- | --- | --- |
| A-1 | `OrdTfReportScreenTests.cs` 513〜514 行（`帳票_種別を切り替えるとDBを読み直さずに表示が変わる`。範囲の箇所） | `page.Request += … requests.Add(req.Method + " " + req.Url)` | 537 行 `Assert.That(requests, Is.Empty, "切り替えの間に、サーバへの要求が 0 件")` | **直す** |
| A-2 | 同 556〜557 行（`印刷_ボタンはブラウザの印刷機能を呼ぶ`。範囲の箇所） | 同上 | 563 行 `Assert.That(requests, Is.Empty, "サーバへの要求が 0 件")` | **直す** |
| A-3 | `OrdTfEditScreenTests.cs` 1697〜1698 行（`編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る`） | `page.Request += … requests.Add(r.Url)` | 1712 行 `Assert.That(requests.Where(u => u.Contains("/OrdTf/ProductInfo")).ToList(), Is.Empty, …)`（LINQ が列挙する） | **直す**（ケース 2 の A-3 と同じ） |
| A-4 | `DateInput.cs` 37〜42 行 `RecordPosts`（POST だけを足す） | 同左 | 同 45〜49 行 `ExpectNoPostAsync`：`Assert.That(posts, Is.Empty, "…" + string.Join(", ", posts) + "）")`。呼び出し元：`OrdTfEditScreenTests`（1183・1187・1262・1266・1366・1376・1389・1395・1409・1417・1983）・`OrdTfShipScreenTests`（854・865）。**`RecordPosts` 7 か所・`ExpectNoPostAsync` 6 か所**。型は `List<string>` のまま返し、呼び出し元の行は変えない | **直す**（ケース 2・3 と同じ形） |
| A-4b | `RecordPosts` の戻りを直接読む 1 か所：`OrdTfEditScreenTests.cs` 1991 行（`保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する`。`Assert.That(posts.Count, Is.EqualTo(1), "保存が送られている（POST：" + string.Join(", ", posts) + "）")`） | 同 A-4 | `posts.Count` と `string.Join` | **直す**（読む直前に写す） |

**見つけたが、この回の A では直さないもの**

| # | 箇所 | 形 | 判断 |
| --- | --- | --- | --- |
| A-5 | `OrdTfDetailScreenTests.cs` 72 行・`OrdTfEditScreenTests.cs` 71 行・`OrdTfShipScreenTests.cs` 87 行の `page.Dialog += async … dialogs.Add(d.Message)`。読む `Assert.That(dialogs, …)` は 3 クラスで 26 か所（Detail 3・Edit 17・Ship 6） | 欄の `List<string> dialogs` に足し、テストが読む | **直さない**（ケース 2 の A-5 と同じ理由：足すのはダイアログが出た時点、読むのはその操作が終わった後。読む間に別のダイアログが来る前提が成り立たない。揺れの記録も無い）。決定のレポートの「ほかに見つけた所」に書く |
| A-6 | `OrdTfScreenTests` の `Ids`・`Desc`・`Asc`、`MessageRows.cs` の `rows`・`kinds`・`texts`、`TestData.cs` の欄 | テストの流れの中でだけ足す・読む | 対象外（イベントでは足さない） |

### 1.2 B：編集の保存の待ちの不足（横の確かめ。実物で確かめた。実測は不要と判断）

**結論：ケース 1 の `OrdTfEditScreenTests` に、ケース 2 と同じ待ちの不足は無い。B の直しはこのケースには無い。**

- **画面の作り（実物を読んだ）**：`MVC_Sample\Views\OrdTf\Edit.cshtml` は、ケース 2 と同じく **JS の `fetch`**（412 行：顧客の情報〔`CustomerInfo`〕・451 行：商品の情報〔`ProductInfo`〕）で、顧客・商品を選んだ後の自動入力を行う（ポストバックではない）。テストの `LineSelectAsync`（129 行）は `SelectOptionAsync` を直に呼ぶだけで、応答を待たない。**したがってケース 2 と同じ競合は起こりうる作り**。
- **ただし、テストの側が待っている**：ケース 1 の `FillRegisterAsync`（832〜850 行）は、**商品を選んだ直後に自動入力の値を `Expect` で待ってから**単価を入力する（ケース 2 には無かった待ち）：
  - 841〜843 行：`LineSelectAsync(0, c.P1)` → `Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m))` → `LineSetAsync(0, "line-unitprice", "10.00")`。
  - 848〜849 行：2 行目も同じ形（`Expect(…NumRe(20.00m))`）。
- **単価を入力する箇所（`LineSetAsync(…, "line-unitprice", …)`）の 6 か所（引数で欄を選ぶ `LineSetAsync(0, cls, text)` を含む。`LineSetAsync(` の呼び出しを全部読んだ）を、前後を読んで確かめた**：

| 箇所 | 前の行 | 判定 |
| --- | --- | --- |
| 682 行（`明細の再計算_単価_割引率_数量の変更`） | 680 行で `Expect(Row(0)…line-unitprice).ToHaveValueAsync(NumRe(0.50m))` | 直さない（待っている） |
| 692 行 | 同じケース内。685〜687 行で `.line-price`・`.line-amount`・`#subtotal` の値を `Expect` で確かめた後 | 直さない（待っている） |
| 708 行（`明細の再計算_不正値は項目にエラーを出して再計算しない`。`[TestCase("line-unitprice", "-1")]` のとき、引数 `cls` で単価の欄を入力する） | 704 行で商品を選んだ後、706 行で `Expect(Row(0).Locator(".line-amount")).ToHaveTextAsync("20.00")`（金額は単価の自動入力の後でないと出ない） | 直さない（待っている） |
| 843 行（`FillRegisterAsync` の 1 行目） | 842 行で `Expect(…NumRe(10.00m))` | 直さない（待っている） |
| 943 行（`保存_編集に成功すると詳細へ遷移し最新が出る`の `LineSelectAsync(1, px)` の次） | 942 行で `Expect(Row(1)…line-unitprice).ToHaveValueAsync(NumRe(10.00m))` | 直さない（待っている。**ケース 2 の B-2 に当たる箇所に、ケース 1 には待ちが既にある**） |
| 1726 行 | 1724 行の `QuietAsync()`・1725 行の `Expect(#orderId)`。商品マスタに無い行の選び直しで、商品の情報を取りに行かない（取れない）作り | 直さない（待っている・取りに行かない） |

- **ケース 2 の C-1〜C-3 に当たる箇所（商品を選んで自動入力を待たずに保存を押す）**：期待が単価に依らないので、ケース 2 と同じ理由で**直さない**：

| # | 箇所 | 形 | 判定 |
| --- | --- | --- | --- |
| C-1 | `OrdTfEditScreenTests.cs` 2222〜2226（`保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す`） | 新しい行で `LineSelectAsync(1, p)` → 数量だけ入力 → `SetDiscontinued(p)` → 自動入力を待たずに保存。単価が空のまま送られうる | **直さない**。今の期待（共通メッセージ領域の `ErrorRow("廃番商品は指定できません。")`・行の選択・件数）は単価に依らない：空の単価は欄の直下のエラーで、共通メッセージ領域の期待に入らない |
| C-2 | 同 2254〜2256（`保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す`） | `LineSelectAsync(0, p)` → 選択の値を `Expect` → `SetDiscontinued(p)` → 保存 | **直さない**。読み込み時の単価が入っていて、応答が遅れても空にならず、期待は単価に依らない |
| C-3 | 同 1364・1387・1407（`LineSelectAsync(0, c.P1)` の後、日付を入力途中にして保存） | 待たずに保存を押す | **直さない**。日付の検証で送信が止まる（`ExpectNoPostAsync`）のが期待で、単価・応答に依らない |
| — | 1875（`保存_検証エラーが複数なら1行ずつ出る`） | `LineSelectAsync(0, p)` の後に `Expect(…NumRe(10.00m))`・`QuietAsync()` を挟んでから保存 | 直さない（待っている） |

- **33 回目の全件の流し（3 回）で、ケース 1 の編集のクラスの失敗の記録は無い**（記録があったのはケース 2 の編集とケース 3 の帳票だけ。決定のレポート「次の回へ引き継ぐ」）。実測（保存のクラスを繰り返す）は、待ちが既にあり、揺れの記録も無いので、この段では行わない。3.3 の流しで、編集のクラスを 3 回続けて流して、揺れが無いことを記録する。
- **直す案は無い（B の直しはこのケースには無い）。** ケース 2 の直し（B-1・B-2）に当たる箇所を、ケース 1 のテストは既に持っている。

## 2. 直す箇所・形（実装の決定。人に上げない）

**ケース 2・3 と同じ形・同じ補助・同じコメントの言い方にする。** 範囲の「3 ケースで同じ形」のとおり。

**共通の補助にまとめる**（実装の決定）：`MVC_Sample.E2ETests\` に新しいファイル `EventRecord.cs`（ケース 2・3 と同じ中身。名前空間は `MVC_Sample.E2ETests`。UTF-8 BOM・CRLF・ファイルヘッダつき〔`HookGuard.cs` と同じ形。ケース 2 の `EventRecord.cs` と同じ文言〕）を足し、次の 2 つだけを持たせる。

| 名前 | 役割 |
| --- | --- |
| `Add<T>(List<T> list, T item)` | `lock (list) { list.Add(item); }`（イベントのスレッドから足す） |
| `Snapshot<T>(List<T> list)` | `lock (list) { return new List<T>(list); }`（読む前に写す。**返す型は `List<T>`**） |

| # | 箇所 | 直し |
| --- | --- | --- |
| A-1・A-2 | `OrdTfReportScreenTests.cs` 513〜514・537 行、556〜557・563 行 | 足す側を `List<string> recorded = new List<string>();`・`page.Request += (_, req) => EventRecord.Add(recorded, req.Method + " " + req.Url);   // イベントのスレッドから足す（読む側は Snapshot で写してから数える）` にし、読む `Assert.That(requests, Is.Empty, "…")` の **1 行上**に `List<string> requests = EventRecord.Snapshot(recorded);` を足す。**`Assert` の行は 1 文字も変えない** |
| A-3 | `OrdTfEditScreenTests.cs` 1697〜1698・1712 行 | 同じ形：`recorded` に `EventRecord.Add(recorded, r.Url)`（元のコメント `// 選び直しの後の要求を記録する` に `（イベントのスレッドから足す。読む側は Snapshot で写してから数える）` を足す）、1712 行の 1 行上に `List<string> requests = EventRecord.Snapshot(recorded);`。**`Assert` の行は変えない** |
| A-4 | `DateInput.cs` | `RecordPosts`：`page.Request += (_, r) => { if (r.Method == "POST") EventRecord.Add(posts, r.Url); };`（コメントは同じ言い方）。`ExpectNoPostAsync`：引数の名前を `recorded` に変え（`List<string> recorded`）、`NetworkIdle` の待ちの後に `List<string> posts = EventRecord.Snapshot(recorded);   // 読む前に写す（足す側はイベントのスレッド）` を足す。`Assert.That(posts, Is.Empty, "…")` は 1 文字も変えない。**呼び出し元（`RecordPosts` 7 か所・`ExpectNoPostAsync` 6 か所）は変えない** |
| A-4b | `OrdTfEditScreenTests.cs` 1991 行 | 読む `Assert.That(posts.Count, …)` の 1 行上に `posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）` を足す。**`Assert` の行は変えない** |

- **B は直さない**（1.2）。
- **ケース 2・3 との違い**：ケース 3 にあった `StartRecordingAsync`・`AssertReportRequest`（`static` で非同期でない）は、このケースには無い。**ケース 2 と同じ形**（呼び出し側のテストの中で足し、読む直前に写す）。
- **読む前に静かになるのを待つか（実物で確かめた。形ごと）**：
  - **A-1（537 行）**：529 行で `WaitForLoadStateAsync(LoadState.NetworkIdle)`（2 回目の切り替えの後）を待ち、続く `Expect` の後に読む。**読む前に静かになるのを待つ**。
  - **A-2（563 行）**：560 行で `WaitForFunctionAsync("() => window.__printCount >= 1")`、561 行で `WaitForLoadStateAsync(NetworkIdle)` を待ち、`window.__printCount` を確かめた後に読む。
  - **A-3（1712 行）**：1701 行で `QuietAsync()`（`NetworkIdle`）を待ってから読む。
  - **A-4（`ExpectNoPostAsync`）**：中で `NetworkIdle` を待ってから読む。
  - **A-4b（1991 行）**：直前に `Expect(Loc("#detailList")).ToBeVisibleAsync()` と `ExpectRowsAsync`（詳細の画面が出た後）。記録は POST だけを足すので、保存の POST は詳細が出る前に出ており、**写した後に来る要求は判定に効かない**（詳細の画面の GET は記録に入らない）。
  - 以上は、実装役が直す時に 1 か所ずつ行を確かめて書く（行番号のずれを含む）。ケース 3 の A-1 のように「まだ要求が来る形」は、このケースには無い。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ A（ケース 2・3 で承認された形：直す前・直した後とも同じ書き方・Assert の 1 行上・Assert が読む変数そのものを回す・記録の種類に合う要求を出す。目印は、落ちる行と例外の型）

4 つの形それぞれに、**代表のケースを 1 つ**選ぶ：A-1（`帳票_種別を切り替えるとDBを読み直さずに表示が変わる`。`OrdTfReportScreenTests` 504 行。A-2 は同じ形で同じ書き方）、A-3（`編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る`。`OrdTfEditScreenTests` 1690 行）、A-4（`保存_受注日の入力途中は形式の違反として扱い保存しない`。同 1358 行。`ExpectNoPostAsync` の中の `Assert` の 1 行上）、A-4b（`保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する`。同 1974 行。1991 行の 1 行上）。

- **一時の追加（直す前・直した後とも同じ書き方）**：読む `Assert` の 1 行上に、`Task tmpT = Task.Run(() => { foreach (string s in <Assert が読む変数>) { System.Threading.Thread.Sleep(1500); } });`・`await Task.Delay(300);`・要求を 1 件出す行・`await tmpT;` の 4 行を足す。回すのは、その `Assert` が読む変数そのもの（直す前は生の記録、直した後は 2 章で足した写しの変数）。
- **出す要求は、記録の種類で分ける**：A-1・A-2・A-3（全部の要求を足す記録）は GET：`await page.EvaluateAsync("() => fetch('/OrdTf/CustomerInfo?id=TMP')");`。**A-4・A-4b（`RecordPosts` の記録。POST だけを足す）は POST**：`await page.EvaluateAsync("() => fetch('/OrdTf/CustomerInfo?id=TMP', { method: 'POST' })");`（GET では記録が増えず、前後を見分けられない）。応答が 405・500 でも、`page.Request` は要求の時点で発火するので記録に足される。
- **記録が空だと `foreach` が回らない**ので、記録に 1 件入れる：直す前は `requests.Add("TMP")`（`posts` なら `posts.Add("TMP")`）。直した後は、写しを取る行より**前**に `EventRecord.Add(recorded, "TMP")`（A-4b は `EventRecord.Add(posts, "TMP")`、A-4 は `ExpectNoPostAsync` の `recorded`）。**その場で新しく `Snapshot` を取って回さない**（写しの行が無くても通ってしまう）。
- **見込み**：直す前は `await tmpT` の行で `InvalidOperationException`（net48 のメッセージは「コレクションが変更されました。列挙操作は実行されない可能性があります。」）。直した後は `await tmpT` を通り、`Assert` に進む：A-1・A-2・A-4 は一時の `TMP` が記録に入るので、その `Assert` で落ちるのは見込みどおり（`Expected: <empty> But was: < "TMP" >`）、A-4b は `Expected: 1 But was: 2`。**A-3 は `Where(… "/OrdTf/ProductInfo")` で `TMP` と一時の要求の URL が除かれるので `Assert` も通り、合格が見込みどおり**（ケース 2 の A-3 と同じ）。目印は、落ちる行と例外の型。**4 つの形ごとに、落ちた行・例外の型・メッセージを実測で書く**。
- 一時の追加は消す。`git diff` で、残るのが 2 章の直しだけ（`TMP`・`Thread.Sleep`・`fetch(`・`Task.Delay`・`tmpT` の文字列が無い）ことを確かめる。直す前の形は **HEAD の版**で確かめる（`git show HEAD:<パス>` で戻すと、LF になるので CRLF に直して書き戻し、`git status` がクリーンに戻ることを確かめる）。**一時の追加の後・戻した後は、必ず `dotnet build` で組み直してから流す**（`--no-build` で古い DLL を流さない）。

### 3.2 壊す確かめ B

**無い**（B の直しはこのケースには無い。1.2）。

### 3.3 揺れが消えたことの確かめ（実装役。直したクラスを **3 回続けて**。件数は `dotnet test … --list-tests --filter` で数えた）

- 直したクラス（件数）：
  - `OrdTfReportScreenTests`（A-1・A-2）：**27 件**。
  - `OrdTfEditScreenTests`（A-3・A-4・A-4b）：**100 件**。
- それぞれ 3 回続けて流す（別のコマンドで。**重ねて起動しない**）。1 回 2 分ほどに `--filter` で分けて流す：
  - `OrdTfReportScreenTests`：1 回で流す（27 件）。
  - `OrdTfEditScreenTests`：`Name~保存_`（32）・`Name~編集_`（18）・`(Name~キャンセル_|Name~警告_|Name~登録_|Name~送料_)`（22）・`(Name~商品選択_|Name~在庫超過_|Name~明細の再計算_|Name~明細行削除_|Name~明細行追加_|Name~顧客選択_)`（28）。**この分け方が重ならない**ことを、流す前に `--list-tests --filter` で各回の件数を数え（32・18・22・28）、合計 32＋18＋22＋28＝100 が `--list-tests` の全体と一致することで確かめる（この段で数えて一致した。`Name~編集_` などの部分一致が別の群に当たっていない）。
- 影響するクラス：`DateInput.cs`（A-4）を使うクラスは **`OrdTfEditScreenTests` と `OrdTfShipScreenTests` の 2 つ**だけ（`OrdTfDetailScreenTests`・`OrdTfScreenTests` は使わない。呼び出し元の確かめ）。**全クラスが使う補助ではない**ので、全件には当たらない。**`OrdTfShipScreenTests`（63 件）を 1 回流す**（1 回 2 分ほどに分ける：`FullyQualifiedName~OrdTfShipScreenTests&(Name~確定_|Name~一覧_|Name~出荷_)`＝32・`FullyQualifiedName~OrdTfShipScreenTests&Name!~確定_&(Name~取消_|Name~子画面_|Name~表示_|Name~詳細_|Name~閉じる_)`＝31。**2 回目に `Name!~確定_` が要る**〔`確定_取消_…` で始まる件が `Name~取消_` にも当たり、重なるため〕。この段で数えて 32＋31＝63 が全体の 63 と一致した）。`OrdTfEditScreenTests` は上の 3 回に含まれる。`OrdTfDetailScreenTests`（50）・`OrdTfScreenTests`（94）は流さない（直す箇所を通らない。全件はレビュー役の 1 回）。
- 結果は、回ごとに書く。**回ごとに、流しの前後に `scripts\db-counts.ps1`**（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。外の E2E との重なりも回ごとに書く。**流しの前に `aspnet_state` が Running であることも確かめる**（止まっていたら流さずに報告）。

### 3.4 件数

`[Test]`・`[TestCase]` の属性の数と、`--list-tests` の件数を比べる（流す前に確かめる）。この段で数えた件数：`OrdTfReportScreenTests` 27・`OrdTfEditScreenTests` 100・`OrdTfDetailScreenTests` 50・`OrdTfShipScreenTests` 63・`OrdTfScreenTests` 94（合計 334）。

## 4. 突き合わせ（ケース 2・3 の形を写すので、1 件ずつ）

| ケース 2・3 にあるもの | ケース 1 | 一致 |
| --- | --- | --- |
| `EventRecord.cs`（`Add`・`Snapshot`。ヘッダつき） | 同じ（名前空間 `MVC_Sample.E2ETests`） | 同じ |
| A-1・A-2（Report の `requests`。ケース 2 と同じ形） | 同じ。ケース 3 の `StartRecordingAsync`・`AssertReportRequest` は無い | ケース 2 と同じ |
| A-3（編集の `requests.Add(r.Url)` の読み） | 同じ（1697〜1698・1712 行） | ケース 2 と同じ |
| A-4（`DateInput`）・A-4b（直接読み） | A-4 は同じ。A-4b は **1 か所**（ケース 2 は 3 か所・ケース 3 は 4 か所） | 数だけ違う |
| 壊す確かめ A の 4 つの形 | 同じ書き方。A-1 も `async` の形（ケース 3 のような同期の形は要らない） | ケース 2 と同じ |
| B（ケース 2 で待ちの印を足した） | **直さない**：ケース 1 のテストは既に待っている（`FillRegisterAsync` 842・849 行、943 行）。画面は JS の `fetch` で、ケース 2 と同じ作りなのに、テストが先に待ちを持っていた | 無し（理由は 1.2） |

## 5. 範囲外・申し送り・実装の決定（上げるもの）

- 範囲外：アプリ・ケース 2・3・5・仕様・期待を確かめる行・`[Basis]`・テストの名前。
- **実装の決定（人に上げない。ここに書く）**：
  1. A の直し方：ケース 2・3 と同じ補助 `EventRecord`、同じ形（読む前に写す。`Assert` の行は変えない）。
  2. A-4（`DateInput`）・A-4b も直す（揺れの記録は無いが同じ形。呼び出し元の行は変えない）。影響するクラスは `OrdTfEditScreenTests`・`OrdTfShipScreenTests`（全クラスが使う補助ではない）。
  3. A-5（`dialogs`）は直さない（ケース 2・3 と同じ理由）。
  4. B：**ケース 1 には直す箇所が無い**（テストが既に待っている。1.2）。C-1〜C-3 は直さない（理由つき）。
- **仕様の決定：なし**。
- **ほかに見つけた所（直さない。決定のレポートに書く）**：A-5（上）と、1.2 の C-1（2222〜）・C-2（2254〜）・C-3（1364・1387・1407）。

## 6. 段 1 の結果

- 足すケース：**なし**。直すのは、`OrdTfReportScreenTests`（A-1・A-2）・`OrdTfEditScreenTests`（A-3・A-4b の 1 か所）・`DateInput.cs`（A-4）と、新しい補助 `EventRecord.cs`（2 章）。期待値の変更は無い。
- B：直す箇所は無い（1.2。ケース 1 のテストは、自動入力が埋まったことを `Expect` で待ってから入力している）。
- 段 2 の Red・段 3 は無い。直し・壊す確かめ・3 回続けた流しは、承認の後（3 章）。

## 7. 直しの結果（直し・壊す確かめ・流し。2026-12-13 08:04〜08:31。実装役）

- 直し：2 章のとおり（ケース 2・3 と同じ形・同じ補助・同じコメントの言い方）。
  - 新規 `EventRecord.cs`（ケース 3 の写し。名前空間 `MVC_Sample.E2ETests`。UTF-8 BOM・CRLF・ファイルヘッダつき。csproj は SDK 形式で、`dotnet build` が自動で含めた）
  - `DateInput.cs`（A-4）
  - `OrdTfReportScreenTests.cs`（A-1・A-2）
  - `OrdTfEditScreenTests.cs`（A-3・A-4b の 1 か所）
  - 差分は 3 ファイルで 13 行の追加・8 行の削除。既存の `Assert.`・`Expect(` の行、`[Basis]`・`[TestCase]`・テストの名前の差分は 0 件。足した `Expect(` も無い（B は直さない）。アプリは変えていない。
- 一時の文字列（`TMP`・`Thread.Sleep`・`fetch(`・`Task.Delay`・`tmpT`）：終わりに `git diff` で **0 件**。制御文字 0 件。

### 7.1 壊す確かめ A（3.1。直す前は HEAD の版〔`git show HEAD:` を CRLF にして書き戻した。`git status` はクリーンに戻った〕。一時の追加は読む `Assert` の 1 行上。**追加の後・戻した後は毎回 `dotnet build` で組み直してから流した**）
| 形 | 代表のケース | 直す前（HEAD） | 直した後 |
| --- | --- | --- | --- |
| A-1 | `帳票_種別を切り替えるとDBを読み直さずに表示が変わる` | `OrdTfReportScreenTests.cs:541` の `await tmpT`（ラムダは 538 行の `foreach`）で `System.InvalidOperationException : コレクションが変更されました。列挙操作は実行されない可能性があります。`（3.7 s） | `await tmpT` を通り、543 行の `Assert.That(requests, Is.Empty)` で `Expected: <empty> But was: < "TMP" >`（3.5 s） |
| A-2 | `印刷_ボタンはブラウザの印刷機能を呼ぶ` | 同 572 行の `await tmpT`（ラムダ 569）で `InvalidOperationException`（3.7 s） | `await tmpT` を通り、575 行の `Assert` で `But was: < "TMP" >`（3.8 s） |
| A-3 | `編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る` | `OrdTfEditScreenTests.cs:1716` の `await tmpT`（ラムダ 1713）で `InvalidOperationException`（3.7 s） | `await tmpT` を通り、`Assert` も通って合格（`Where(… "/OrdTf/ProductInfo")` で TMP が除かれるため。**見込みどおり**。3.7 s） |
| A-4 | `保存_受注日の入力途中は形式の違反として扱い保存しない`（`ExpectNoPostAsync` 経由） | `DateInput.cs:52` の `await tmpT`（ラムダ 49 行。呼び出し元 `OrdTfEditScreenTests.cs:1376`）で `InvalidOperationException`（8.4 s） | `await tmpT` を通り、`DateInput.cs:54` の `Assert.That(posts, Is.Empty)` で `But was: < "TMP" >`（6.7 s） |
| A-4b | `保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する` | `OrdTfEditScreenTests.cs:2000` の `await tmpT`（ラムダ 1997）で `InvalidOperationException`（7.3 s） | `await tmpT` を通り、2003 行の `Assert.That(posts.Count, Is.EqualTo(1))` で `Expected: 1 But was: 2`（POST は `http://localhost:8090/OrdTf/Save, TMP`）（8.8 s） |

目印は「`await tmpT` の行の `InvalidOperationException`（直す前）→ その行を通る（直した後）」。5 件（A-2 は A-1 と同じ形で 1 件ずつ）とも見込みどおり。直した形に戻したファイルは、保存しておいた直した版とバイト単位で一致することを確かめてから、一時の追加を消した。

### 7.2 壊す確かめ B
無い（B の直しはこのケースには無い。1.2）。

### 7.3 流し（3.3。実装役。全件は流していない）
流しの前に毎回、別のコマンドで次を確かめた：外のテストのプロセス（`iisexpress`・`testhost`・`vstest`・`node`・`dotnet`・外のパス・コマンド ライン）が 0 件・空きメモリが 8.5〜8.9 GB・コンテナが Up・**`aspnet_state` が Running**。各回の後に、外の E2E のプロセスで流しの間に始まったものが 0 件であることを確かめた（**重なり 0。デスクトップの操作も無し**）。件数は、各回の前後とも 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）。

| クラス（件数） | 回 | 時刻 | 結果 |
| --- | --- | --- | --- |
| `OrdTfReportScreenTests`（27） | 1 | 08:07:25〜08:08:33 | 27 合格 |
| 同 | 2 | 08:08:41〜08:09:49 | 27 合格 |
| 同 | 3 | 08:09:57〜08:11:05 | 27 合格 |
| `OrdTfEditScreenTests`（100＝保存_ 32＋編集_ 18＋キャンセル/警告/登録/送料 22＋商品選択/在庫超過/明細/顧客選択 28） | 1 | 保存_ 08:11:12〜08:13:12・編集_ 08:13:20〜08:14:12・R1 08:14:20〜08:15:28・R2 08:15:36〜08:16:39 | 32＋18＋22＋28＝100 合格 |
| 同 | 2 | 保存_ 08:16:47〜08:18:47・編集_ 08:18:54〜08:19:46・R1 08:19:54〜08:21:02・R2 08:21:10〜08:22:15 | 100 合格 |
| 同 | 3 | 保存_ 08:22:23〜08:24:22・編集_ 08:24:30〜08:25:22・R1 08:25:30〜08:26:37・R2 08:26:45〜08:27:50 | 100 合格 |
| `OrdTfShipScreenTests`（63＝32＋31） | 1 | S1 08:27:58〜08:29:39・S2 08:29:47〜08:31:05 | 32＋31＝63 合格 |

- 件数：分けた回の件数は流す前に `--list-tests --filter` で数えた（Report 27・保存_ 32・編集_ 18・R1 22・R2 28・S1 32・S2 31。Edit 全体 100・Ship 全体 63）。**重ならない**ことは、合計が全体と一致することで確かめた（2 回目の Ship の絞り込みに `Name!~確定_` が要る）。
- **失敗 0・揺れ 0**（直したクラスを 3 回続けて、すべて合格。`OrdTfDetailScreenTests`・`OrdTfScreenTests` は流していない）。
