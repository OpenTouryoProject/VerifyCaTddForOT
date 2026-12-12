# テスト仕様：既存の E2E の揺れを直す・ケース 2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfFlakyFix](./test3-testfirst-OrdTfFlakyFix.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfFlakyFix-decisions.md)。
あわせて読んだ：[OrdTfDetailCatchup の決定のレポート](./test3-testfirst-OrdTfDetailCatchup-decisions.md)（次の回へ引き継ぐこと・終わり 2）、[OrdTfShipHook のケース 2 のテスト仕様](./test3-testfirst-OrdTfShipHook-mvc-core-tests.md)（テストだけを直す回の書き方）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ビュー・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `MVC_Sample_Core\MVC_Sample.E2ETests\` の下の `.cs`（2 章）だけ。段 2 の Red・段 3（計画）は無い（対象の仕様「回し方」）。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減・書き換えがあれば差し戻し。**足す `Expect(...)` は、待ちの印（B）だけ**で、期待を確かめる行ではない（既存の自動入力の待ちと同じ形。2.2）。
- **根拠の ID は新しく付けない**。既存のケースの根拠はそのまま。この回の直しは、テストの仕掛けの競合・待ちの不足を直す変更で、仕様に照らして確かめる期待ではない。
- 設定の確かめ（実物を読んだ）：`AppHost.cs` は空きポートを探し、`dotnet run --no-launch-profile --urls http://127.0.0.1:<ポート>` でアプリを起動する（`ASPNETCORE_ENVIRONMENT=Development`）。各クラスの `SetUp` は `page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。E2E のプロジェクトは `net10.0`。接続先は `Northwind2`。各テストで `context` と `page` を作り直し、`TearDown` で閉じる（購読はそのテストの `page` に付くので、前のテストの要求は混ざらない。解除は要らない）。

## 1. 洗い出し

### 1.1 A：イベントでコレクションに足して、テストの側で読む形

**探し方（検索の語。`MVC_Sample_Core\MVC_Sample.E2ETests\*.cs` の全 14 ファイル（`git ls-files` の `.cs`。補助 9 つとテストの 5 クラス）に対して）**

1. 購読の形：`\.(Request|Response|Console|Dialog|Download|PageError|Popup|RequestFinished|RequestFailed|WebSocket|Load|Close|FrameNavigated|Worker|WebError)\s*\+=`（`page`・`context` の別を問わない）と、`\+=\s*(\(|async|delegate)`・`\.On[A-Z][A-Za-z]*\(` ・`WaitForRequest`・`WaitForResponse`。
2. 足す先の形：`new List<`・`new HashSet`・`new Dictionary`・`ConcurrentBag`、`RouteAsync`・`Interlocked`（route のコールバックが別のスレッドで動くもの）。
3. 使う側：`RecordPosts` の呼び出し元（`DateInput.cs` の補助を呼ぶ側）を全部。

結果（2026-12-13）：購読は **7 か所**、足す先の `List` は下の表のとおり。`Console`・`Response`・`PageError` 等の購読は無い。`context` への購読も無い。`AppHost.cs` の `OutputDataReceived`・`ErrorDataReceived`（アプリの標準出力をテストの出力へ書く）はコレクションに足さない。route のコールバックが触るのは `Interlocked` の整数と、`SubmitGuard` の `PostCounter`（`Interlocked`・`Volatile` で守り済み）だけ。

| # | 箇所（ケース 2） | 足す側 | 読む側 | 判定 |
| --- | --- | --- | --- | --- |
| A-1 | `OrdTfReportScreenTests.cs` 364〜365 行（`帳票_種別を切り替えるとDBを読み直さずに表示が変わる`） | `page.Request += … requests.Add(method + " " + url)` | 388 行 `Assert.That(requests, Is.Empty, …)`（NUnit が列挙する） | **直す**（範囲の箇所） |
| A-2 | 同 451〜452 行（`帳票_印刷…`。`#btnPrint`） | 同上 | 458 行 `Assert.That(requests, Is.Empty, …)` | **直す**（範囲の箇所） |
| A-3 | `OrdTfEditScreenTests.cs` 1630〜1631 行（`編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る`） | `page.Request += … requests.Add(r.Url)` | 1645 行 `requests.Where(u => u.Contains(…)).ToList()`（LINQ が列挙する） | **直す**（同じ形） |
| A-4 | `DateInput.cs` 37〜42 行 `RecordPosts`（`page.Request += … posts.Add(r.Url)`。POST だけ） | 同上 | 同 45〜49 行 `ExpectNoPostAsync`：`Assert.That(posts, Is.Empty, "…（POST：" + string.Join(", ", posts) + "）")`（`Is.Empty` と `string.Join` が列挙する）。呼び出し元：`OrdTfDetailScreenTests`（838・846）・`OrdTfEditScreenTests`（1116・1120・1195・1199・1299〜1350・1931）・`OrdTfScreenTests`（973・982・1024・1288〜1303・1668〜1671）・`OrdTfShipScreenTests`（1088・1099）。**型は `List<string>` のまま返し、読む側が受け取る型・呼び出し元の行は変えない**（2.1） | **直す**（同じ形。呼び出し元は `RecordPosts` 13 か所・`ExpectNoPostAsync` 10 か所、補助の 1 か所で直る） |
| A-4b | `RecordPosts` の戻りの `List<string>` を、`ExpectNoPostAsync` を通さずに**直接読む**3 か所：`OrdTfEditScreenTests.cs` 1938 行（`Assert.That(posts.Count, Is.EqualTo(1), "保存が送られている（POST：" + string.Join(", ", posts) + "）")`）・`OrdTfScreenTests.cs` 1033 行（`posts`。同じ形）・同 1309 行（`posts2`。同じ形） | 同 A-4 | `posts.Count` と `string.Join(", ", posts)`（列挙する） | **直す**（A-4 と同じ記録に足す側を直した後も、読む側が生のリストを読むので、読む直前に写す。2.1） |

**見つけたが、この回の A では直さないもの（理由つき。決定のレポートに書く）**

| # | 箇所 | 形 | 判断 |
| --- | --- | --- | --- |
| A-5 | `OrdTfDetailScreenTests`（50〜54 行）・`OrdTfEditScreenTests`（66〜70 行）・`OrdTfShipScreenTests`（67〜71 行）の `page.Dialog += async … dialogs.Add(d.Message)` | 欄の `List<string> dialogs` に足し、テストが `Assert.That(dialogs, Is.EqualTo(new List<string> { … }))` で読む（`Assert.That(dialogs, …)` は 3 クラスで 22 か所：Detail 3・Edit 16・Ship 3） | **直さない（見送り。実装の決定として 5 章に書く）**。理由：足すのはダイアログの出た時点（`AcceptAsync` の前）で、読むのはそのダイアログを出した操作が終わった後（ダイアログが閉じて画面が進んだ後）。次のダイアログが読む最中に出る手順は無く、揺れの記録も無い。**要求の記録（A-1〜A-4）とちがい、読む間に別のイベントが来る前提が成り立たない**。直すなら読む 22 か所の `dialogs` の型か読み方が変わり、期待を確かめる行に触れる |
| A-6 | `OrdTfScreenTests`（1814 行）・`OrdTfDetailScreenTests`（867 行）の `Baseline.Ids`、`MessageRows.cs` の `rows`・`kinds`・`texts` | テストの流れの中でだけ足す・読む | 対象外（イベントでは足さない） |

### 1.2 B：編集の保存の時間切れ（実測）

**実測の方法（2026-12-13 05:00〜05:14。実装役。アプリ・DB に手を入れず、テストの補助だけ）**：`OrdTfEditScreenTests.cs` に**一時の記録**を足した（`page.Request`／`page.Response` のイベントの時刻つきの記録と、`RegisterAsync`・`FillRegisterAsync` の節目の記録。記録先は作業用のフォルダのファイル。**全部消した。`git status` はクリーン**）。保存のクラスを繰り返し流した：`dotnet test MVC_Sample.E2ETests.csproj --filter "FullyQualifiedName~OrdTfEditScreenTests&Name~保存_"`（30 件。1 回 約 2 分）。

| 回 | 時刻 | 結果 | 落ちたもの（`OrdTfEditScreenTests`） |
| --- | --- | --- | --- |
| 1 | 04:59:55〜05:02:28 | **再現**：2 件失敗・28 合格 | `保存_登録に成功すると詳細へ遷移する`（`RegisterAsync` の `#detailList` が 5 秒で出ない）ほか 1 件 |
| 2 | 05:02:53〜05:05:20 | **再現**：3 件失敗・27 合格 | `保存_成功の後に詳細の表示で受注が消されていたら…("登録")`・`保存_登録に成功すると詳細へ遷移する`・`保存_送信中の2回目の送信は止める("登録")`（3 件とも「Locator expected to be visible／element(s) not found」） |
| 3 | 05:05:53〜05:08:11 | 再現せず：30 合格 | — |
| 4 | 05:08:19〜05:10:47 | **再現**：2 件失敗・28 合格 | `保存_正しい入力は送信され処理中ダイアログが出る("登録")`・`保存_登録の後に詳細を再読み込みしても二重登録しない` |

外の E2E・デスクトップの操作との重なり：無し（流しの前に `iisexpress`・`testhost`・`vstest`・`node`・`MVC_Sample` のアプリ・外のパス（`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）のプロセスが 0 件であることを確かめた。見えたのは自分の `bash.exe` だけ）。

**原因：保存の応答の遅れでも、顧客・商品の自動入力の遅れでもない。`FillRegisterAsync` が、1 行目の商品を選んだ直後に、その行の単価を入力している**（`OrdTfEditScreenTests.cs` 827〜828 行：`LineSelectAsync(0, c.P1)` の次が `LineSetAsync(0, "line-unitprice", "10.00")`。2 行目は 834 行で自動入力を待つのに、1 行目は待たない）。商品を選ぶと、画面の JS（`Edit.cshtml` の `loadProduct`）が `/OrdTf/ProductInfo` を取りに行き、応答で `unitprice.value = j.unitPrice` と書く。**確かめた事実**は、次の「失敗した回の単価が `10.0010.00`、成功した回は `10.00`」と、時刻（応答の着く時刻が単価の入力と重なる）、再現の回数（1.2 の表）。**仕組み（応答が `FillAsync`〔全選択 → 入力〕の最中に着くと全選択が外れ、入力が応答の値の後ろに足される）は、記録の値と時刻からの推定で、Playwright の中は確かめていない**：失敗した回の記録で、1 行目の単価が **`10.0010.00`**（正しい値は `10.00`）だった。単価が不正になるので、保存は画面の検証で止まり（サーバの応答は 200 で、`#detailList` の無い編集の画面が出る。成功時は 302 → 詳細）、`#detailList` が 5 秒で出ずに落ちる。**失敗した 7 件（1〜4 回の合計）のうち、単価の記録があった 4 件（1 回目に 1・2 回目に 1・4 回目に 2）はすべて `10.0010.00`。単価の記録がある成功した回（3 回目の全部と、ほかの回の成功したケース）はすべて `10.00`**。残りの 3 件（1 回目に 1・2 回目に 2）は、単価を記録する一時の行を `FillRegisterAsync` に足す前の流しで、同じ `FillRegisterAsync` を通るケース（`RegisterAsync` を通らない `保存_成功の後に…("登録")`・`保存_送信中の2回目の送信は止める("登録")` など）。**単価の記録のあった失敗は例外なく同じ値、記録のあった成功は例外なく正しい値**。

測った時間（失敗した 1 件の記録。ほかも同じ桁）：

| 項目 | 時間 |
| --- | --- |
| 商品の情報（`/OrdTf/ProductInfo`）の要求 → 応答 | **約 21 ms**（43.732 → 43.753）。顧客の情報（`/OrdTf/CustomerInfo`）は約 24 ms |
| 1 行目の商品の選択 → 単価の入力（`FillAsync`）まで | **約 20〜30 ms**（応答の着く時刻と重なる。ここが競合の窓） |
| 保存（`POST /OrdTf/Save`）の要求 → 応答 | **約 59 ms**（44.032 → 44.091。失敗した回は 200＝検証で止まった。成功した回は 302 ＋ 詳細の GET が約 20 ms で、合わせて約 100 ms） |

→ **保存の応答は 5 秒に遠く及ばない（約 0.1 秒）。待ちの時間を延ばしても直らない**。足りないのは**待ちの印**（1 行目の単価の自動入力が埋まったこと）。**待ちを延ばす直しは使わない。アプリの側で吸収もしない。**

**同じ形の箇所（横の確かめ。`LineSelectAsync` の呼び出しを全部読んだ）**

| # | 箇所 | 形 | 判定 |
| --- | --- | --- | --- |
| B-1 | `OrdTfEditScreenTests.cs` 827〜828（`FillRegisterAsync`） | 商品を選んだ直後に、同じ行の単価を `LineSetAsync` で入力。待ちが無い | **直す**（上のとおり。`FillRegisterAsync` は 保存・二重送信・処理中ダイアログ・消された後の遷移など約 8 件が通る） |
| B-2 | 同 914〜915（`保存_編集に成功すると詳細へ遷移し最新が出る`） | `LineSelectAsync(1, px)` の次が `LineSetAsync(1, "line-unitprice", "10.00")`。待ちが無い（今は落ちていない） | **直す**（同じ形。待ちの印を同じに足す） |
| — | 639〜642・1657〜1659 | 単価の自動入力の値を `Expect` してから／`QuietAsync` で静かになってから入力 | 直さない（待っている） |
| C-1 | 同 2169〜2173（`保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す`） | 新しい行で `LineSelectAsync(1, p)` → 数量だけ入力 → `SetDiscontinued(p)` → 自動入力を待たずに保存を押す。応答が着く前に押すと、単価が空のまま送られうる | **直さない**。今の期待（共通メッセージ領域の `ErrorRow("廃番商品は指定できません。")`・行の選択・件数）は単価に依らない：空の単価は欄の直下のエラー（`line-unitprice` の行内）で、共通メッセージ領域の期待に入らない。揺れの記録も無い。5 章に挙げる |
| C-2 | 同 2201〜2205（`保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す`） | `LineSelectAsync(0, p)` → 選択の値を `Expect` → `SetDiscontinued(p)` → 保存。商品の応答を待たずに保存を押す | **直さない**。読み込み時の単価が入っていて、応答が遅れても単価は空にならず、期待は単価に依らない（同上）。5 章に挙げる |
| C-3 | 同 1297・1320・1340（`LineSelectAsync(0, c.P1)` の後、日付を入力途中にして保存） | 待たずに保存を押す | **直さない**。日付の検証で送信が止まる（`ExpectNoPostAsync`）のが期待で、単価・応答に依らない。5 章に挙げる |
| — | そのほかの `LineSelectAsync`（上を除く。442・485・506・569・664・1500 番台など） | 数量・割引の入力のみ（単価を書かない）。自動入力は数量を書き換えない | 直さない |

ほかのクラス（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）に `LineSelectAsync`・`line-unitprice` は無い（確かめた）。ケース 1・3 の編集のクラスの横の確かめは、各ケースの段 1 で行う（同じ `FillRegisterAsync` がありうる）。

## 2. 直す箇所・形（実装の決定。人に上げない）

### 2.1 A：記録に足すときと読むときを同じ `lock` で守り、読む前に写す

**共通の補助にまとめる**（実装の決定）：`MVC_Sample.E2ETests\` に新しいファイル `EventRecord.cs`（`internal static class EventRecord`。ファイルヘッダを付ける（`HookGuard.cs` と同じ形。AGENTS.md の規約）。UTF-8 BOM）を足し、次の 2 つだけを持たせる（`DateInput.cs`・`HookGuard.cs` と同じ並び方）。理由：直す箇所が 3 クラス・4 か所に分かれ（A-1〜A-4）、同じ 2 行を各所に書くより補助 1 か所のほうが、ケース 1・3 とそろえやすい。

| 名前 | 役割 |
| --- | --- |
| `Add<T>(List<T> list, T item)` | `lock (list) { list.Add(item); }`（イベントのスレッドから足す） |
| `Snapshot<T>(List<T> list)` | `lock (list) { return new List<T>(list); }`（読む前に写す。**返す型は `List<T>`**） |

| # | 箇所 | 直し |
| --- | --- | --- |
| A-1・A-2 | `OrdTfReportScreenTests.cs` | 足す側を `page.Request += (_, req) => EventRecord.Add(recorded, req.Method + " " + req.Url);` にし（記録する欄の名前を `recorded` にする：`List<string> recorded = new List<string>();`）、読む直前（`Assert.That(requests, …)` の 1 行上）に `List<string> requests = EventRecord.Snapshot(recorded);` を足す。**`Assert.That(requests, Is.Empty, "…")` の行は 1 文字も変えない**（変数名 `requests` を写しに付けるため） |
| A-3 | `OrdTfEditScreenTests.cs` 1630〜1631・1645 | 同じ形：`recorded` に `EventRecord.Add(recorded, r.Url)`、1645 行の直前に `List<string> requests = EventRecord.Snapshot(recorded);`。**`Assert.That(requests.Where(…).ToList(), Is.Empty, "…")` の行は変えない** |
| A-4 | `DateInput.cs` | `RecordPosts` の中を `page.Request += (_, r) => { if (r.Method == "POST") EventRecord.Add(posts, r.Url); };` にする（戻り値の型・名前は変えない）。`ExpectNoPostAsync` は、引数の名前を `recorded` に変え（`List<string> recorded`）、`NetworkIdle` の待ちの後に `List<string> posts = EventRecord.Snapshot(recorded);` を足す。**`Assert.That(posts, Is.Empty, "…")` の行は 1 文字も変えない**。呼び出し元（`RecordPosts` 13 か所・`ExpectNoPostAsync` 10 か所）は変えない（型・引数の位置が同じ。引数の名前を使う呼び出しは無い） |
| A-4b | `OrdTfEditScreenTests.cs` 1938 行・`OrdTfScreenTests.cs` 1033 行・1309 行 | 読む `Assert.That(…)` の 1 行上に `posts = EventRecord.Snapshot(posts);`（1309 行は `posts2 = EventRecord.Snapshot(posts2);`）を足す（変数を写しに差し替える。足す側のラムダは `RecordPosts` の中の別の変数を見るので影響しない）。**`Assert.That(…)` の行は変えない**。足す直前が、読む前に静かになるのを待った後であること（`#detailList`・`ExpectListAsync` などで画面が進んだ後）を、実装役が 1 か所ずつ確かめる |

- **コメント**：足す側に `// イベントのスレッドから足す（読む側は Snapshot で写してから数える）` の趣旨の 1 行（3 ケースで同じ言い方にそろえる）。`EventRecord` の各メソッドに XML doc（`<summary>`）。
- 読む側が `Assert.That(requests, Is.Empty)` で、要求が来たら（来てはいけない）失敗する期待は、写しの時点の中身で判定する。**期待は変わらない**（要求が 0 件であること）。写しの後に着いた要求を取りこぼしうるが、**どの箇所も、読む前に `WaitForLoadStateAsync(LoadState.NetworkIdle)` で静かになるのを待ってから読む**（A-3 は `QuietAsync()`）ので、読む時点より後に来る要求は無い（A-1・A-2・A-4 は上の表の行の直前を確かめた。実装役は直す時に 1 か所ずつ確かめて書く）。
- ケース 1・3 の `OrdTfReportScreenTests` は、**同じ形**を各ケースの段 1 で起こす（ケース 3 の `AssertReportRequest` の `foreach`＋`ConvertAll` は、写しに対して回す）。

### 2.2 B：自動入力が埋まったことを待ってから入力する

| # | 箇所 | 直し |
| --- | --- | --- |
| B-1 | `OrdTfEditScreenTests.cs` 827 行（`FillRegisterAsync`）の `await LineSelectAsync(0, c.P1);` の次 | `await Expect(Row(0).Locator(".line-unitprice")).Not.ToHaveValueAsync("");   // 単価の自動入力（商品情報の取得）を待ってから入力する。待たずに入れると、応答が入力の途中で値を書き換えて「10.0010.00」のようになり、保存が単価の検証で止まる` を 1 行足す。既存の 834 行（2 行目）と同じ形（`Row(i).Locator(".line-unitprice")` の `Not.ToHaveValueAsync("")`）。**待ちの時間は延ばさない**（既定の 5 秒の `Expect`）。行を足す位置以外の `FillRegisterAsync` の行は変えない |
| B-2 | 同 914 行（`保存_編集に成功すると詳細へ遷移し最新が出る`）の `await LineSelectAsync(1, px);` の次 | 同じ 1 行（`Row(1)`）。コメントは短く `// 単価の自動入力を待ってから入力する（B-1 と同じ）` |

- **新しい行は待ちの印で、期待を確かめる行ではない**（既存の同じ形の待ちが 834 行にある）。ただし `Expect(` の行の追加なので、`CheckExpectationChange.ps1` の規則（`Expect(` の**削除**を数える。追加は数えない）には当たらない。
- 1 行目の単価の自動入力は「空でなくなる」ことで確かめる（初期の新規行の単価は空。2 行目の待ちと同じ前提）。応答の JS（`loadProduct`）は、単価を代入した後に在庫・小計を同じ関数の中で書く（同期。応答のハンドラの途中に `FillAsync` は割り込まない）ので、単価が空でなくなった後の入力は競合しない。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ A（読む間に要求が来るようにして、直す前の形が落ち、直した形が落ちないことを確かめてから、消す）

4 つの形（A-1・A-2 の帳票、A-3 の編集、A-4 の `DateInput`、A-4b の直接読み）それぞれについて、**代表のケースを 1 つ**選ぶ：A-1（`帳票_種別を切り替えるとDBを読み直さずに表示が変わる`。A-2 は同じ形で同じ書き方）、A-3（編集のケース）、A-4（`DateInput` を使う `OrdTfDetailScreenTests` の 838〜846 行のケース。一時の追加は `ExpectNoPostAsync` の中の Assert の 1 行上）、A-4b（`OrdTfEditScreenTests` の 1938 行のケース）。

- **一時の追加（直す前・直した後とも同じ書き方。置き場所は「読む `Assert` の 1 行上」。回すのは、その `Assert` が読む変数そのもの）**：
  - 直す前（HEAD の形。`requests`／`posts` が直接の記録）：記録に 1 件入れ（`requests.Add("TMP")`）、`Task t = Task.Run(() => { foreach (string s in <Assert が読む変数> ) { Thread.Sleep(1500); } });` を始め、続けて要求を 1 件出し、`await t;`。**出す要求は、記録の種類で分ける**：A-1〜A-3（全部の要求を足す記録）は GET のままでよい：`await page.EvaluateAsync("() => fetch('/OrdTf/CustomerInfo?id=TMP')");`。**A-4・A-4b（`RecordPosts` の記録。POST だけを足す）は POST で出す**：`await page.EvaluateAsync("() => fetch('/OrdTf/CustomerInfo?id=TMP', { method: 'POST' })");`（GET では記録が増えず、直す前でも例外が起きず、前後を見分けられない）。応答が 405・400 でも、`page.Request` は要求の時点で発火するので記録に足される。
  - 直した後：**同じ 3 行を同じ置き場所（`Assert` の 1 行上）に**足し、回す変数は 2.1 で足した写しの変数（`requests`／`posts`。A-4 は `ExpectNoPostAsync` の中の `posts`）。記録に 1 件入れる一時の行は、写しを取る行より**前**に `EventRecord.Add(recorded, "TMP")`（`posts` は `EventRecord.Add(<RecordPosts の戻りの変数>, "TMP")`）で足す（写しが空だと `foreach` が回らない）。**その場で新しく `Snapshot` を取って回さない**（写しの行が無くても通ってしまう）。写しを足し忘れた箇所は、直した後も落ちる。
  - A-4b は、`posts = EventRecord.Snapshot(posts);` の次・`Assert.That(posts.Count, …)` の 1 行上。
- **見込み**：直す前は `InvalidOperationException`（「コレクションが変更されました。列挙操作は実行されない可能性があります」の趣旨。対象は `System.Collections.Generic.List<string>` の列挙）で `await t` が落ちる。直した後は `await t` を通り、すぐ下の本来の `Assert` まで進む（一時の `TMP`〔A-4・A-4b は一時の POST も〕が記録に入るので、その `Assert`〔`Is.Empty`、A-4b は `posts.Count` が 1〕で落ちるのは見込みどおり。写しを数えるので `await t` では落ちない）。**目印は、落ちる行と例外の型**：直す前は `await t` の行の `InvalidOperationException`、直した後は `await t` でなく、その下の `Assert` の行の `AssertionException`。**4 つの形ごとに、落ちた行・例外の型・メッセージを実測で書く**。
- 一時の追加は消す。`git diff` で、残るのが 2 章の直しだけ（`TMP`・`Thread.Sleep`・`fetch(` の文字列が無い）ことを確かめる。**戻したファイルは更新時刻を今にしてから流す**（`dotnet test` が組み直す）。

### 3.2 壊す確かめ B（自動入力の応答を遅らせて、直す前の形が揺れと同じ落ち方で落ち、直した形が待って通ることを確かめてから、消す）

実装役が**段 1 で試した**（一時の変更を足して流し、消した。`git status` はクリーン）：

- **一時の変更**：`FillRegisterAsync` の先頭に `page.RouteAsync("**/*ProductInfo*", …)`（700 ms 待ってから本物の応答を取り、本文の `"unitPrice":"…"` を `"unitPrice":"77.00"` に書き換えて返す。**単価は文字列で返る**〔`OrdTfController.ProductInfo`。`ToString("0.00")`〕）と、`FillRegisterAsync` の最後に一時の `Assert.That(await Row(0).Locator(".line-unitprice").InputValueAsync(), Is.EqualTo("10.00"), "TMP …")` を足す。**遅らせるだけでは、商品 P1 の単価が 10.00（入力する値と同じ）なので差が出ない**ため、値を書き換えて差を見えるようにした。
- **直す前（HEAD ＋一時の変更）**：`保存_登録に成功すると詳細へ遷移する` が `FillRegisterAsync` の一時の `Assert` で **`Expected: "10.00"　But was: "77.00"`**（遅れて着いた応答が、入力した値を上書きする。競合の逆向きの形）で落ちた（2026-12-13 05:13。7 s）。
- **直した後（B-1 の 1 行 ＋一時の変更）**：同じケースが合格した（05:13〜05:14。8 s。応答を待ってから `10.00` を入力するので、上書きされない）。
- **実際の揺れ（入力の途中に応答が着く）とは向きが違う**（遅らせると、応答が入力の後に着いて上書きする形。揺れは、推定では応答が入力の最中に着いて連結される形）。どちらも「自動入力の応答と単価の入力が競合する」という同じ原因（連結の仕組みは推定。連結そのものの再現は、3.3 の 3 回続けた流しで見る）で、待ちの印で消える。**揺れそのものを決定的に起こす方法は無い**（`FillAsync` の途中に応答を着かせる必要がある）ので、遅らせる方法で「待っている」ことを確かめる（実測の再現は 1.2 のとおり約 2 回に 1 回）。直しの後に、実際の揺れが消えたことを **3.3 の 3 回続けて**で確かめる。
- B-2 も同じ形で確かめる（`保存_編集に成功すると詳細へ遷移し最新が出る`。一時の変更は `route` だけを足し、`LineSelectAsync(1, px)` の次に同じ一時の `Assert`〔`Row(1)` の単価が `10.00`〕を足す。見込み：直す前は `"77.00"` で落ち、直した後は通る）。**実装役は、直す時に実測して書く**。
- 一時の変更は全部消す。戻したファイルは更新時刻を今にする。

### 3.3 揺れが消えたことの確かめ（実装役。直したクラスを **3 回続けて**）

- 直したクラス：`OrdTfReportScreenTests`（A-1・A-2）と `OrdTfEditScreenTests`（A-3・B-1・B-2）を、それぞれ 3 回続けて流す（別のコマンドで。**重ねて起動しない**）。流す範囲は、`OrdTfEditScreenTests` は **全 99 件**（クラスごと。保存の 30 件だけでなく、1 回 2 分ほどに `--filter` で分け〔例：`Name~保存_`・`Name~編集_`・それ以外〕、件数の合計が `--list-tests` と一致することを確かめる）。`OrdTfReportScreenTests` は全 22 件（`--list-tests` で数えた。2026-12-13）。分けた回の件数の合計は、この 99・22 と比べる。
- 影響するクラス：`DateInput.cs`（A-4）を使う `OrdTfDetailScreenTests`・`OrdTfScreenTests`・`OrdTfShipScreenTests` を 1 回ずつ（`OrdTfEditScreenTests` は上の 3 回に含まれる）。**`DateInput.cs` は全クラスが使う補助ではない**（5 つのクラスのうち `OrdTfReportScreenTests` は使わない）ので、「テストの基盤（全クラスが使う補助）」には当たらず、全件は流さない。これを使う 4 クラスが影響するクラスで、**そのクラスを流す**（司令役の答え）。
- 結果は、回ごとに書く。**回ごとに、流しの前後に `scripts\db-counts.ps1`**（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。外の E2E との重なりも回ごとに書く。

### 3.4 件数

`[Test]`・`[TestCase]` の属性の数と、`--list-tests` の件数を比べる（流す前に確かめる）。

## 4. 突き合わせ（写す形を 1 件ずつ）

- **既存の A のケース 3 の形（`WebForms_Sample.E2ETests\OrdTfReportScreenTests.cs`。範囲に書かれた `StartRecordingAsync`・`AssertReportRequest`）は読んでいない。このケースの 3 か所の形（A-1・A-2・A-3）と補助 `RecordPosts`（A-4）から直接起こした。**ケース 1・3 は、そのケースの段 1 で、各ケースの形から起こす。
- B-1 の待ちの形は、**同じ関数の 834 行**（2 行目）から写した：`Row(i).Locator(".line-unitprice")` の `Not.ToHaveValueAsync("")`。

| 写し元にあるもの | 今回 | 一致 |
| --- | --- | --- |
| 834 行：`await Expect(Row(1).Locator(".line-unitprice")).Not.ToHaveValueAsync("");` ＋説明のコメント | B-1・B-2 で同じ形を足す（`Row(0)` と `Row(1)`） | 同じ（行の番号だけ変える） |
| 同じ行の「待たずに保存すると『単価は必須です。』で止まる」の説明 | B-1 のコメントは「待たずに入れると、応答が入力の途中で値を書き換えて…」（1 行目は入力する側の競合のため説明を変える） | 説明を変える |
| `HookGuard.cs`（`record` と `FinishRouteAsync` の補助。静的なメソッドの置き方） | `EventRecord.cs` も `internal static class` の静的メソッドで置く | 同じ並べ方 |

## 5. 範囲外・申し送り・実装の決定（上げるもの）

- 範囲外：アプリ・ケース 1・3・5・仕様・期待を確かめる行・`[Basis]`・テストの名前。
- **実装の決定（人に上げない。ここに書く）**：
  1. A の直し方：共通の補助 `EventRecord`（`Add`・`Snapshot`）を足し、読む側は `Assert` の行を変えずに「`recorded` に足し、読む前に `requests`／`posts` に写す」形にする（2.1）。理由：期待を確かめる行を 1 文字も変えず、3 か所＋補助 1 か所の直しを同じ形にできる。
  2. A-4（`DateInput` の補助）も同じ形で直す（揺れの記録は無いが、同じ形で、呼び出し元を変えずに 1 か所で `RecordPosts` 13 か所・`ExpectNoPostAsync` 10 か所が直る）。影響するクラスは、これを使う 4 クラス（`OrdTfDetailScreenTests`・`OrdTfScreenTests`・`OrdTfShipScreenTests`・`OrdTfEditScreenTests`）。`DateInput.cs` は全クラスが使う補助ではないので全件には当たらない（3.3。司令役の答え）。
  3. A-5（`page.Dialog` の `dialogs`）は**この回では直さない**（1.1。決定のレポートの「ほかに見つけた所」に書く）。理由：読む側が足す側と重なる前提が成り立たず、揺れの記録も無い。**確かめを求める点**：直さない判断でよいか（直すなら読む 22 か所の `dialogs` の読み方が変わり、期待を確かめる行に触れる）。
  4. B：待ちの印の追加（B-1・B-2）。待ちの時間は延ばさない。
- **仕様の決定：なし**。
- **ほかに見つけた所（直さない。決定のレポートに書く）**：A-5（上）と、1.2 の C-1（2169〜）・C-2（2201〜）・C-3（1297・1320・1340）＝商品を選んで自動入力を待たずに保存を押すが、期待が単価に依らないので直さない箇所。
- 仕掛けのほかに直したい所を見つけたら、直さずに決定のレポートへ書く：A-5（上）。ほかに、`FillRegisterAsync` の顧客の自動入力（`CustomerInfo`）は、保存の前に出荷先の欄が埋まっている記録が全回で確認できた（`ship=[TfK…]`）ので、今は待ちの不足を示す記録は無い（直さない）。

## 6. 段 1 の結果

- 足すケース：**なし**。直すのは、`OrdTfReportScreenTests`（A-1・A-2）・`OrdTfEditScreenTests`（A-3・B-1・B-2）・`DateInput.cs`（A-4）と、新しい補助 `EventRecord.cs`（2 章）。期待値の変更は無い。
- B の原因：**実測で確かめた**（1.2。再現 3/4 回。単価の入力が商品情報の応答と競合し `10.0010.00` になる。応答の時間は約 21 ms・保存は約 59 ms）。待ちの時間を延ばさず、待ちの印を足す。
- 段 2 の Red・段 3 は無い。直し・壊す確かめ・3 回続けた流しは、承認の後（3 章）。

## 7. 直しの結果（直し・壊す確かめ・流し。2026-12-13 05:30〜06:12。実装役）

- 直し：2 章のとおり。`EventRecord.cs`（新規。UTF-8 BOM・CRLF・ファイルヘッダつき）、`DateInput.cs`（A-4）、`OrdTfReportScreenTests.cs`（A-1・A-2）、`OrdTfEditScreenTests.cs`（A-3・A-4b の 1 か所・B-1・B-2）、`OrdTfScreenTests.cs`（A-4b の 2 か所）。差分は 4 ファイルで 17 行の追加・8 行の削除（`git diff --stat`）。期待を確かめる行（`Assert.`・`Expect(` の既存行）・`[Basis]`・`[TestCase]`・テストの名前の差分は無い。追加した `Expect(` は B-1・B-2 の待ちの印の 2 行だけ。アプリは変えていない。ファイルヘッダ：`EventRecord.cs` には付けた（既存の `HookGuard.cs` と同じ形。2.1 は、このテスト仕様の承認後に「付ける」に直した（食い違いを解消））。
- 一時の文字列（`TMP`・`Thread.Sleep`・`fetch(`・`RouteAsync`・`Task.Delay`・`壊す確かめ`）：終わりに `git diff` で **0 件**。制御文字 0 件。

### 7.1 壊す確かめ A（3.1。代表 4 つ。直す前は HEAD の版。一時の追加は読む `Assert` の 1 行上）
| 形 | 代表のケース | 直す前（HEAD） | 直した後 |
| --- | --- | --- | --- |
| A-1 | `帳票_種別を切り替えるとDBを読み直さずに表示が変わる` | `await tmpT` の行（`OrdTfReportScreenTests.cs:392`。ラムダは 389 行の `foreach`）で `System.InvalidOperationException : Collection was modified; enumeration operation may not execute.`（4 s） | `await tmpT` を通り、`Assert.That(requests, Is.Empty, …)`（394 行）で `Expected: <empty> But was: < "TMP" >`（一時の TMP が入るので見込みどおり）。例外の型は `AssertionException`（5 s） |
| A-3 | `編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る` | `await tmpT`（`OrdTfEditScreenTests.cs:1649`。ラムダ 1646）で `InvalidOperationException`（同じメッセージ）（3 s） | `await tmpT` を通り、`Assert` も通った（`Where(… "/OrdTf/ProductInfo")` で TMP が除かれるため。**この形は合格が見込みどおり**。3 s） |
| A-4 | `削除_確認を取り消したら処理中ダイアログは出ず_その後に承認すると削除される`（`OrdTfDetailScreenTests`。`ExpectNoPostAsync` 経由） | `DateInput.cs` の `await tmpT`（52 行。ラムダ 49 行）で `InvalidOperationException`（9 s） | `await tmpT` を通り、`Assert.That(posts, Is.Empty, …)`（`DateInput.cs:54`）で `Expected: <empty> But was: < "TMP" >`（12 s） |
| A-4b | `保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する` | `await tmpT`（`OrdTfEditScreenTests.cs:1947`。ラムダ 1944）で `InvalidOperationException`（8 s） | `await tmpT` を通り、`Assert.That(posts.Count, Is.EqualTo(1), …)`（1952 行）で `Expected: 1 But was: 2`（POST は `…/OrdTf/Save, TMP`）（10 s） |

目印は「`await tmpT` の行の `InvalidOperationException`（直す前）→ `await tmpT` を通る（直した後）」。4 つの形すべてで見込みどおり（A-3 は Assert も通る）。直す前の一時の追加は消して HEAD に戻し（`git diff` 空を確認）、直した形に一時の追加をして確かめ、消した。

### 7.2 壊す確かめ B（3.2。`ProductInfo` の応答を 700 ms 遅らせ、`unitPrice` を `"77.00"` に書き換える route と、一時の `Assert`）
| | 直す前（B-1・B-2 の待ちの行だけ外す） | 直した後（B-1・B-2 あり） |
| --- | --- | --- |
| B-1 `保存_登録に成功すると詳細へ遷移する`（`FillRegisterAsync` の最後で 1 行目の単価が `10.00`） | `Expected: "10.00" But was: "77.00"`（8 s） | 合格（9 s） |
| B-2 `保存_編集に成功すると詳細へ遷移し最新が出る`（`LineSetAsync` の後に 1200 ms 待って 1 行目〔`Row(1)`〕の単価が `10.00`） | `Expected: "10.00" But was: "77.00"`（3 s） | 合格（4 s） |

### 7.3 流し（3.3。実装役。全件は流していない）
流しの前に毎回、外のテストのプロセス（`iisexpress`・`testhost`・`vstest`・`node`・`MVC_Sample` のアプリ・外のパス・コマンド ライン）が 0 件、空きメモリが 8.8〜9.1 GB、コンテナが Up であることを別のコマンドで確かめた。各回の後に、外の E2E のプロセスで流しの間に始まったものが 0 件であることを確かめた（**重なり 0。デスクトップの操作も無し**）。件数は、各回の前後とも 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）。

| クラス | 回 | 時刻 | 結果 |
| --- | --- | --- | --- |
| `OrdTfReportScreenTests`（22 件） | 1 | 05:36:57〜05:37:56 | 22 合格 |
| 同 | 2 | 05:38:37〜05:39:37 | 22 合格 |
| 同 | 3 | 05:39:52〜05:40:51 | 22 合格 |
| `OrdTfEditScreenTests`（99 件＝保存_ 30＋編集_ 20＋キャンセル/警告/登録/送料 21＋商品選択/在庫超過/明細/顧客選択 28） | 1 | 05:41:00〜05:46:46 | 30＋20＋21＋28＝99 合格（05:41:00〜43:05・43:12〜44:12・44:20〜45:31・45:39〜46:46） |
| 同 | 2 | 05:46:54〜05:52:30 | 99 合格（保存_ 46:54〜48:51・編集_ 48:59〜49:59・R1 50:06〜51:17・R2 51:25〜52:30） |
| 同 | 3 | 05:52:38〜05:58:21 | 99 合格（保存_ 52:38〜54:30・編集_ 54:37〜55:41・R1 55:49〜57:03・R2 57:11〜58:21） |
| `OrdTfDetailScreenTests`（41 件） | 1 | 05:58:29〜06:00:44 | 41 合格 |
| `OrdTfShipScreenTests`（53 件） | 1 | 06:00:52〜06:03:07 | 53 合格 |
| `OrdTfScreenTests`（115 件＝49＋41＋25） | 1 | 06:03:22〜06:06:22・06:06:53〜06:09:36・06:09:44〜06:11:26 | 49＋41＋25＝115 合格 |

- 件数：分けた回の合計は `--list-tests` の全体（Edit 99・Report 22・Detail 41・Ship 53・Screen 115）と一致。**失敗 0・揺れ 0**（直したクラスを 3 回続けて、すべて合格）。保存のケース 30 件は、直す前は 4 回中 3 回で 2〜3 件落ちていた（1.2）が、直した後は 3 回とも 0 件。
