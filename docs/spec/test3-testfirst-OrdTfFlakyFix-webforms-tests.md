# テスト仕様：既存の E2E の揺れを直す・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（テストの仕掛けの作り方だけを直す。アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfFlakyFix](./test3-testfirst-OrdTfFlakyFix.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfFlakyFix-decisions.md)。
あわせて読んだ：**ケース 2 のテスト仕様**（[mvc-core-tests](./test3-testfirst-OrdTfFlakyFix-mvc-core-tests.md)。承認・コミット済み a8aa2f1。形を同じにそろえる）、[OrdTfDetailCatchup の決定のレポート](./test3-testfirst-OrdTfDetailCatchup-decisions.md)（次の回へ引き継ぐこと・終わり 2）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・画面・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `WebForms_Sample\WebForms_Sample.E2ETests\` の下の `.cs`（2 章）だけ。段 2 の Red・段 3（計画）は無い（対象の仕様「回し方」）。実装の決定は本書に書く。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・テストの名前は 1 行も変えない**（期待値の変更は無い。`Expectation-Change:` は付けない）。差分に、これらの行の増減・書き換えがあれば差し戻し。
- **根拠の ID は新しく付けない**。既存のケースの根拠はそのまま。
- 設定の確かめ（実物を読んだ）：E2E のプロジェクト `WebForms_Sample.E2ETests.csproj` は SDK 形式・`net48`（`dotnet build`・`dotnet test` で組んで流す。この段で `dotnet build` が通ることと `--list-tests` の件数を確かめた）。`AppHost.cs` が IIS Express でアプリを起動する（ASP.NET State Service〔`aspnet_state`〕が要る。段の始めに Running を確かめた）。**各テストで `context` と `page` を作り直し、`TearDown` で閉じる**（購読はそのテストの `page` に付くので、前のテストの要求は混ざらない。解除は要らない）。C# は net48 の既定の言語版（7.3）なので、新しい補助は 7.3 で書ける形にする。
- **このケースの E2E の `.cs` の並びは、ケース 2 と同じ**（`DateInput.cs`・`HookGuard.cs`・`SubmitGuard.cs` ほか。`LoginWait.cs` はこのケースだけ）。

## 1. 洗い出し

### 1.1 A：イベントでコレクションに足して、テストの側で読む形

**探し方（検索の語。`WebForms_Sample\WebForms_Sample.E2ETests\*.cs` の全 15 ファイル〔`git ls-files` の `.cs` すべて。補助 10 つとテストの 5 クラス〕に対して）**

1. 購読の形：`\.(Request|Response|Console|Dialog|Download|PageError|Popup|RequestFinished|RequestFailed|WebSocket|Load|Close|FrameNavigated|Worker|WebError)\s*\+=`（`page`・`context`・`dlg` の別を問わない）と、`\+=\s*(\(|async|delegate)`・`\.On[A-Z][A-Za-z]*\(`・`WaitForRequest`・`WaitForResponse`。
2. 足す先の形：`new List<`・`new HashSet`・`new Dictionary`・`ConcurrentBag`、`RouteAsync`・`Interlocked`。
3. 使う側：`RecordPosts`・`StartRecordingAsync`・`AssertReportRequest` の呼び出し元を全部。

結果（2026-12-13）：購読は **4 か所**（`page.Request` が 3、`dlg.Dialog` が 1）。`Console`・`Response`・`PageError` 等の購読・`context` への購読は無い。`RunAndWaitForResponseAsync` は 1 回限りの待ちでコレクションに足さない。`AppHost.cs` の標準出力の受け取りはコレクションに足さない。route のコールバックが触るのは `Interlocked` の整数と `SubmitGuard` の `PostCounter`（守り済み）だけ。

| # | 箇所（ケース 3） | 足す側 | 読む側 | 判定 |
| --- | --- | --- | --- | --- |
| A-1 | `OrdTfReportScreenTests.cs` 144〜150 行 `StartRecordingAsync`（`page.Request += … requests.Add(new KeyValuePair<string,string>(method, url))`。範囲の箇所） | 同左 | 127〜141 行 `AssertReportRequest`：`foreach` と、`Assert` の文言の `requests.ConvertAll(…)`（どちらも列挙する。**揺れた「コレクションが変更されました」の本体**）。呼び出し元：426・861・905・933 行（`帳票_存在しない受注で保持された一覧状態で一覧へ戻る`〔`TestCase` 2 実行〕・`横断_帳票のERR_NOTFOUNDの後に…`・`…最終ページで戻る`・`…0件の知らせが両方出る`）。`StartRecordingAsync` の戻りと `AssertReportRequest` の引数は `List<KeyValuePair<string,string>>` のまま | **直す**（範囲の箇所） |
| A-2 | 同 618〜619 行（`印刷_ボタンはブラウザの印刷機能を呼ぶ`。`page.Request += … requests.Add(method + " " + url)`。範囲の箇所） | 同左 | 625 行 `Assert.That(requests, Is.Empty, "サーバへの要求が 0 件")` | **直す**（範囲の箇所） |
| A-4 | `DateInput.cs` 37〜42 行 `RecordPosts`（POST だけを足す） | 同左 | 同 45〜49 行 `ExpectNoPostAsync`：`Assert.That(posts, Is.Empty, "…" + string.Join(", ", posts) + "）")`。呼び出し元：`OrdTfEditScreenTests`（1266・1277・1289・1296・1309・1318・1879・2254・2270・2291・2296・2298・2315・2333）・`OrdTfShipScreenTests`（1048・1060）。**`RecordPosts` 10 か所・`ExpectNoPostAsync` 6 か所**。型は `List<string>` のまま返し、呼び出し元の行は変えない | **直す**（ケース 2 と同じ形） |
| A-4b | `RecordPosts` の戻りを直接読む 4 か所：`OrdTfEditScreenTests.cs` 1887 行（`保存が送られている`）・2305 行（`反映の送信が出ている`）・2320 行（`キャンセルの送信は止めない`）・2342 行（`送信が止まっていない`）。どれも `Assert.That(posts.Count, …, "…（POST：" + string.Join(", ", posts) + "）")` | 同 A-4 | `posts.Count` と `string.Join` | **直す**（読む直前に写す） |

**見つけたが、この回の A では直さないもの**

| # | 箇所 | 形 | 判断 |
| --- | --- | --- | --- |
| A-5 | `OrdTfShipScreenTests.cs` 211 行 `dlg.Dialog += … dialogs.Add(d.Message)`（子画面）と、読む 851・1588・1720 行の `Assert.That(dialogs, Is.Empty, …)` | 欄の `List<string> dialogs` に足し、テストが読む | **直さない**（ケース 2 の A-5 と同じ理由：足すのはダイアログが出た時点、読むのはその操作が終わった後。読む 3 行はどれも「出ない」ことの確かめで、読む間に別のダイアログが来る前提が成り立たない。揺れの記録も無い）。決定のレポートの「ほかに見つけた所」に書く |
| A-6 | `OrdTfScreenTests`（746・799〜801 行の `Ids`・`Desc`・`Asc`）、`MessageRows.cs` の `rows`・`kinds`・`texts`、`TestData.cs` の欄 | テストの流れの中でだけ足す・読む | 対象外（イベントでは足さない） |

### 1.2 B：編集の保存の待ちの不足（横の確かめ。実測は不要と判断）

**結論：ケース 3 の `OrdTfEditScreenTests` に、ケース 2 と同じ待ちの不足は無い。直さない。**

- **理由（実物を読んだ）**：Web Forms では顧客・商品の選択は**ポストバック**で、サーバが応答の文書で単価・在庫・顧客の情報を埋める。ヘルパーがその完了を待つ：
  - `LineSelectAsync`（156 行）は `PostbackAsync`（POST の応答を待ち、押す前に文書に付けた印 `window.__pbOld` が消える〔新しい文書に替わる〕まで待つ。98〜104 行）で商品を選ぶ。
  - `SelectAsync("#CustomerID", …)` も同じ `PostbackAsync`（119 行）。
  - `LineSetAsync`（171 行）→ `SetPostAsync` も `PostbackAsync`。
  - **選んだ後は、新しい文書の単価がすでに埋まっている**（ケース 2 のように、選んだ後に別の非同期の応答が後から値を書き換える作りではない）。
- **ケース 2 の落ちる形に当たる箇所を確かめた**（`LineSetAsync(…, "line-unitprice", …)` の 4 か所を、前後を読んで確かめた）：

| 箇所 | 前の行 | 判定 |
| --- | --- | --- |
| 761 行 | 直前で `Expect(Row(0).Locator(".line-price"))`・`.line-amount`・`#subtotal` の値を確かめている（商品の選択後の自動入力・再計算が済んだ後） | 直さない（待っている） |
| 912 行（`FillRegisterAsync` の 901〜 の中。1 行目） | `LineSelectAsync(0, c.P1)` の次の行で `Expect(Row(0).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m))`（自動入力が埋まったことを確かめている。2 行目も 916〜917 行〔`LineSelectAsync(1, c.P2)` の次に `Expect(Row(1)…ToHaveValueAsync(NumRe(20.00m)))`〕の同じ形） | 直さない（待っている） |
| 1011 行 | 直前の行で `Expect(Row(1).Locator(".line-unitprice")).ToHaveValueAsync(NumRe(10.00m))` | 直さない（待っている） |
| 1624 行 | 商品マスタに無い行の選び直し。画面に留まることを `Expect` してから入力 | 直さない（待っている） |

- **ほかの、選んだ直後にポストバックを待たない形**（ポストバックの待ちを通さない選択）：257 行（一覧の顧客。ポストバックしない）、2257・2258・2293 行（`日付入力途中_…`・入力途中の日付で送信を script が止める手順。選んだ後は、止まった結果〔`#…Error` の文言〕を `Expect` する）。**単価の入力は無く、期待は単価に依らない**ので、直さない。
- **33 回目の全件の流し（3 回）で、ケース 3 の編集のクラスの失敗の記録は無い**（記録があったのはケース 2 の編集とケース 3 の帳票だけ。決定のレポート「次の回へ引き継ぐこと」）。実測（保存のクラスを繰り返す）は、原因がコードの読みで決まり、揺れの記録も無いので、この段では行わない。**直す案も無い（B の直しはこのケースには無い）**。3.3 の流しで、編集のクラスを 3 回続けて流して、揺れが無いことを記録する（直したクラスなので流す）。

## 2. 直す箇所・形（実装の決定。人に上げない）

**ケース 2 と同じ形・同じ補助・同じコメントの言い方にする。** 範囲の「3 ケースで同じ形」のとおり。

**共通の補助にまとめる**（実装の決定）：`WebForms_Sample.E2ETests\` に新しいファイル `EventRecord.cs`（ケース 2 と同じ中身。`internal static class EventRecord`。名前空間は `WebForms_Sample.E2ETests`〔既存の `DateInput.cs`・`HookGuard.cs` と同じ。確かめた〕。UTF-8 BOM・CRLF・ファイルヘッダつき〔`HookGuard.cs` と同じ形。ケース 2 の `EventRecord.cs` と同じ文言で、作成日時・更新履歴の「内容」の欄はケース 2 と同じ〕）を足し、次の 2 つだけを持たせる。

| 名前 | 役割 |
| --- | --- |
| `Add<T>(List<T> list, T item)` | `lock (list) { list.Add(item); }`（イベントのスレッドから足す） |
| `Snapshot<T>(List<T> list)` | `lock (list) { return new List<T>(list); }`（読む前に写す。**返す型は `List<T>`**） |

| # | 箇所 | 直し |
| --- | --- | --- |
| A-1 | `OrdTfReportScreenTests.cs` の `StartRecordingAsync`・`AssertReportRequest` | `StartRecordingAsync`：記録する欄を `recorded` と呼び（`List<KeyValuePair<string, string>> recorded = new …;`）、`page.Request += (_, req) => EventRecord.Add(recorded, new KeyValuePair<string, string>(req.Method, req.Url));` にして `recorded` を返す（戻り値の型・名前は変えない）。`AssertReportRequest`：引数の名前を `recorded` に変え（型と位置は同じ）、メソッドの最初の行に `List<KeyValuePair<string, string>> requests = EventRecord.Snapshot(recorded);` を足す（以降の `foreach`・`Assert.That(found, …)` とその文言の `requests.ConvertAll(…)` は **1 文字も変えない**＝写しを数える）。**呼び出し元（426・861・905・933 行）は変えない**。足す側にコメント `// イベントのスレッドから足す（読む側は Snapshot で写してから数える）` |
| A-2 | 同 618〜619・625 行 | 足す側を `List<string> recorded = new List<string>();`・`page.Request += (_, req) => EventRecord.Add(recorded, req.Method + " " + req.Url);`＋同じコメントにし、625 行の `Assert.That(requests, Is.Empty, "サーバへの要求が 0 件");` の **1 行上**に `List<string> requests = EventRecord.Snapshot(recorded);` を足す。**`Assert` の行は変えない** |
| A-4 | `DateInput.cs` | `RecordPosts`：`page.Request += (_, r) => { if (r.Method == "POST") EventRecord.Add(posts, r.Url); };`（コメントは同じ言い方）。`ExpectNoPostAsync`：引数の名前を `recorded` に変え（`List<string> recorded`）、`NetworkIdle` の待ちの後に `List<string> posts = EventRecord.Snapshot(recorded);` を足す。`Assert.That(posts, Is.Empty, "…")` は 1 文字も変えない。**呼び出し元（`RecordPosts` 10 か所・`ExpectNoPostAsync` 6 か所）は変えない** |
| A-4b | `OrdTfEditScreenTests.cs` 1887・2305・2320・2342 行 | 読む `Assert.That(posts.Count, …)` の 1 行上に `posts = EventRecord.Snapshot(posts);   // 読む前に写す（足す側はイベントのスレッド）` を足す。**`Assert` の行は変えない**。足す直前が「読む前に静かになるのを待った後」であること（1887＝`#detailList` が出た後・2305＝`Expect` が済んだ後・2320＝`ExpectDialogAsync` の後・2342＝`#orderList` が出た後）を、実装役が 1 か所ずつ確かめて書く |

- **B は直さない**（1.2）。
- **ケース 2 との違い**：ケース 3 の `AssertReportRequest` は **`static` で非同期でない**（引数に `List` だけを受ける）。そのため、Snapshot を取る位置が「呼び出し元の 1 行上」でなく「メソッドの先頭」になる（A-1）。壊す確かめ（3.1）はこの違いに合わせる。
- 読む側が「要求が来たら失敗する」期待は、写しの時点の中身で判定する。期待は変わらない。読む前に静かになるのを待つかは、形ごとに違う：**A-2・A-4 は `WaitForLoadStateAsync(LoadState.NetworkIdle)` の後に読む**（直前を確かめた）。**A-1 は一覧が出た直後（`Expect(Loc("#orderList")).ToBeVisibleAsync(Long)` の直後。426・861・905・933 行）に読み、まだ一覧の画面の要求が来る**（これが揺れの原因そのもの）。A-1 の期待は「帳票への GET がある」ことで、その GET は一覧へ戻る前に出ているので、写した後に来る要求は判定に効かない。A-4b は実装役が 1 か所ずつ確かめて書く。

## 3. 確かめ方（段 1 の見込み。**流して確かめるのは直しの後**）

### 3.1 壊す確かめ A（ケース 2 で承認された形：直す前・直した後とも同じ書き方・Assert の 1 行上・Assert が読む変数そのものを回す・記録の種類に合う要求を出す。目印は、落ちる行と例外の型）

4 つの形それぞれに、**代表のケースを 1 つ**選ぶ：A-1（`横断_帳票のERR_NOTFOUNDの後に次の画面へエラーが残らない`。`OrdTfReportScreenTests` 844 行）、A-2（`印刷_ボタンはブラウザの印刷機能を呼ぶ`。605 行）、A-4（`保存_形式違反で止めても処理中ダイアログは出ない`。`OrdTfEditScreenTests` 1282 行。`ExpectNoPostAsync` の中の `Assert` の 1 行上）、A-4b（`保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する`。同 1870 行。1887 行の 1 行上）。

- **一時の追加（直す前・直した後とも同じ書き方）**：読む `Assert` の 1 行上に、`Task tmpT = Task.Run(() => { foreach (var s in <Assert が読む変数>) { System.Threading.Thread.Sleep(1500); } });`・`await Task.Delay(300);`・要求を 1 件出す行・`await tmpT;` の 4 行を足す。回すのは、その `Assert` が読む変数そのもの（直す前は生の記録、直した後は 2 章で足した写しの変数）。
- **出す要求は、記録の種類で分ける**：A-1・A-2（全部の要求を足す記録）は GET：`await page.EvaluateAsync("() => fetch('/Aspx/OrdTf/OrdTfList.aspx?tmp=1')");`。**A-4・A-4b（`RecordPosts` の記録。POST だけを足す）は POST**：`await page.EvaluateAsync("() => fetch('/Aspx/OrdTf/OrdTfList.aspx?tmp=1', { method: 'POST' })");`（GET では記録が増えず、前後を見分けられない）。応答が 405・500 でも、`page.Request` は要求の時点で発火するので記録に足される。
- **記録が空だと `foreach` が回らない**ので、記録に 1 件入れる：直す前は `requests.Add("TMP")`（`posts` なら `posts.Add("TMP")`）。直した後は、写しを取る行より**前**に `EventRecord.Add(recorded, "TMP")`（A-4b は `EventRecord.Add(posts, "TMP")`、A-4 は `ExpectNoPostAsync` の `recorded`）。**その場で新しく `Snapshot` を取って回さない**（写しの行が無くても通ってしまう）。
- **A-1 だけの違い**：`AssertReportRequest` は `static`・非同期でないので、**`await` を使えない**。一時の追加は同期の形にする：呼び出し元のテスト（844 行のケース）に、一時の static の欄 `static IPage tmpPage;` と、呼ぶ直前の `tmpPage = page;` を足し、メソッドの中の `Assert.That(found, …)` の 1 行上に `Task tmpT = Task.Run(…); System.Threading.Thread.Sleep(300); tmpPage.EvaluateAsync("() => fetch('/Aspx/OrdTf/OrdTfList.aspx?tmp=1')").GetAwaiter().GetResult(); tmpT.GetAwaiter().GetResult();`（回す変数は `requests`。直す前は引数そのもの、直した後は先頭で写した変数）。記録には、このケースの要求（GET）が元から入っているので、`TMP` を足さなくてよい。
- **見込み**：直す前は `tmpT` の待ち（`await tmpT`／`GetResult()`）の行で `InvalidOperationException`（`Collection was modified; enumeration operation may not execute.`）。直した後は、その行を通り、`Assert` に進む：A-2・A-4・A-4b は一時の `TMP`（A-4・A-4b は一時の POST も）が記録に入るので、その `Assert` で落ちるのは見込みどおり（A-2：`Expected: <empty> But was: < "TMP" >`、A-4：同、A-4b：`Expected: 1 But was: 2`）。**A-1 は `found` が真のままなので `Assert` も通り、合格が見込みどおり**。目印は、落ちる行と例外の型。**4 つの形ごとに、落ちた行・例外の型・メッセージを実測で書く**。
- 一時の追加は消す。`git diff` で、残るのが 2 章の直しだけ（`TMP`・`Thread.Sleep`・`fetch(`・`tmpPage`・`Task.Delay` の文字列が無い）ことを確かめる。直す前の形は **HEAD の版**で確かめる。**戻したファイルは更新時刻を今にしてから流す**。

### 3.2 壊す確かめ B

**無い**（B の直しはこのケースには無い。1.2）。

### 3.3 揺れが消えたことの確かめ（実装役。直したクラスを **3 回続けて**。件数は `dotnet test … --list-tests` で数えた）

- 直したクラス（件数）：
  - `OrdTfReportScreenTests`（A-1・A-2）：**27 件**。
  - `OrdTfEditScreenTests`（A-4・A-4b）：**99 件**。
- それぞれ 3 回続けて流す（別のコマンドで。**重ねて起動しない**）。1 回 2 分ほどに `--filter` で分けて流す：
  - `OrdTfReportScreenTests`：1 回で流す（27 件）。
  - `OrdTfEditScreenTests`：`Name~保存_`（32）・`Name~編集_`（17）・`(Name~キャンセル_|Name~警告_|Name~登録_|Name~送料_|Name~日付入力途中_)`（22）・`(Name~商品選択_|Name~在庫超過_|Name~明細の再計算_|Name~明細行削除_|Name~明細行追加_|Name~顧客選択_)`（28）。合計 32＋17＋22＋28＝99 が `--list-tests` と一致することを確かめる。
- 影響するクラス：`DateInput.cs`（A-4）を使うクラスは **`OrdTfEditScreenTests` と `OrdTfShipScreenTests` の 2 つ**だけ（`OrdTfDetailScreenTests`・`OrdTfScreenTests` は使わない。1.1 の呼び出し元の確かめ）。**全クラスが使う補助ではない**ので、全件には当たらない。**`OrdTfShipScreenTests`（68 件）を 1 回流す**（1 回 2 分ほどに分ける：`FullyQualifiedName~OrdTfShipScreenTests&(Name~確定_|Name~一覧_|Name~出荷_)`＝33・`FullyQualifiedName~OrdTfShipScreenTests&Name!~確定_&(Name~取消_|Name~子画面_|Name~表示_|Name~詳細_|Name~閉じる_)`＝35。**2 回目に `Name!~確定_` が要る**（`確定_取消_…` で始まる 4 件が `Name~取消_` にも当たり、重なるため）。流す前に `--list-tests --filter` で各回の件数を数え（33・35）、合計 68 が全体の `--list-tests` と一致することを確かめる（この段で数えて 33＋35＝68 を確かめた））。`OrdTfEditScreenTests` は上の 3 回に含まれる。`OrdTfDetailScreenTests`（50）・`OrdTfScreenTests`（94）は流さない（直す箇所を通らない。全件はレビュー役の 1 回）。
- 結果は、回ごとに書く。**回ごとに、流しの前後に `scripts\db-counts.ps1`**（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。外の E2E との重なりも回ごとに書く。流しの前に `aspnet_state` が Running であることも確かめる。

### 3.4 件数

`[Test]`・`[TestCase]` の属性の数と、`--list-tests` の件数を比べる（流す前に確かめる）。この段で数えた件数：`OrdTfReportScreenTests` 27・`OrdTfEditScreenTests` 99・`OrdTfDetailScreenTests` 50・`OrdTfShipScreenTests` 68・`OrdTfScreenTests` 94（合計 338）。

## 4. 突き合わせ（ケース 2 の形を写すので、1 件ずつ）

| ケース 2 にあるもの | ケース 3 | 一致 |
| --- | --- | --- |
| `EventRecord.cs`（`Add`・`Snapshot`。ヘッダつき） | 同じ（名前空間だけ、このプロジェクトに合わせる） | 同じ |
| A-1・A-2（Report）：欄の名前 `recorded`、読む直前に `requests` へ写す | A-2 は同じ。**A-1 は `AssertReportRequest` が `static` で、写す行をメソッドの先頭に置く**（呼び出し元は変えない） | 位置だけ違う（理由は 2 章） |
| A-3（編集の `requests.Add(r.Url)` の読み） | **無い**（このケースの編集のクラスに `page.Request` の購読は無い） | 無し |
| A-4（`DateInput`）・A-4b（直接読み 3 か所） | A-4 は同じ。A-4b は **4 か所**（Edit のみ。Screen は `DateInput` を使わない） | 数だけ違う |
| 壊す確かめ A の 4 つの形 | 同じ書き方。**A-1 だけ同期の形**（`static` のため。3.1） | 同じ（A-1 は同期） |
| B（待ちの印の追加） | **直さない**（ポストバックで待っている。1.2） | 無し |

## 5. 範囲外・申し送り・実装の決定（上げるもの）

- 範囲外：アプリ・ケース 1・2・5・仕様・期待を確かめる行・`[Basis]`・テストの名前。
- **実装の決定（人に上げない。ここに書く）**：
  1. A の直し方：ケース 2 と同じ補助 `EventRecord`、同じ形（読む前に写す。`Assert` の行は変えない）。A-1 は `static` のため先頭で写す。
  2. A-4（`DateInput`）・A-4b も直す（揺れの記録は無いが同じ形。呼び出し元の行は変えない）。影響するクラスは `OrdTfEditScreenTests`・`OrdTfShipScreenTests`（全クラスが使う補助ではない）。
  3. A-5（Ship の `dialogs`）は直さない（ケース 2 と同じ理由）。
  4. B：**ケース 3 には直す箇所が無い**（ポストバックで待っている。1.2）。
- **仕様の決定：なし**。
- **ほかに見つけた所（直さない。決定のレポートに書く）**：A-5（上）。

## 6. 段 1 の結果

- 足すケース：**なし**。直すのは、`OrdTfReportScreenTests`（A-1・A-2）・`DateInput.cs`（A-4）・`OrdTfEditScreenTests`（A-4b の 4 か所）と、新しい補助 `EventRecord.cs`（2 章）。期待値の変更は無い。
- B：直す箇所は無い（1.2）。
- 段 2 の Red・段 3 は無い。直し・壊す確かめ・3 回続けた流しは、承認の後（3 章）。

## 7. 直しの結果（直し・壊す確かめ・流し。2026-12-13 06:44〜07:24。実装役）

- 直し：2 章のとおり（ケース 2 と同じ形・同じ補助・同じコメントの言い方）。
  - 新規 `EventRecord.cs`（ケース 2 の写し。名前空間 `WebForms_Sample.E2ETests`。UTF-8 BOM・CRLF・ファイルヘッダつき。csproj は SDK 形式で、`dotnet build` が自動で含めた）
  - `DateInput.cs`（A-4）
  - `OrdTfReportScreenTests.cs`（A-1・A-2）
  - `OrdTfEditScreenTests.cs`（A-4b の 4 か所）
  - 差分は 3 ファイルで 15 行の追加・8 行の削除。既存の `Assert.`・`Expect(` の行、`[Basis]`・`[TestCase]`・テストの名前の差分は 0 件。足した `Expect(` も無い（B は直さない）。アプリは変えていない。
- 一時の文字列（`TMP`・`Thread.Sleep`・`fetch(`・`tmpPage`・`Task.Delay`・`tmpT`）：終わりに `git diff` で **0 件**。制御文字 0 件。

### 7.1 壊す確かめ A（3.1。直す前は HEAD の版〔`git show HEAD:` で戻した〕。一時の追加は読む `Assert` の 1 行上）
| 形 | 代表のケース | 直す前（HEAD） | 直した後 |
| --- | --- | --- | --- |
| A-1 | `横断_帳票のERR_NOTFOUNDの後に次の画面へエラーが残らない` | `OrdTfReportScreenTests.cs:143` の `GetResult()`（ラムダは 140 行の `foreach`。呼び出し元 872 行）で `System.InvalidOperationException : コレクションが変更されました。列挙操作は実行されない可能性があります。`（6 s）。**同期の形はデッドロックせず動いた** | その行を通り、`Assert.That(found, …)` も通って合格が見込みどおり（24 s） |
| A-2 | `印刷_ボタンはブラウザの印刷機能を呼ぶ` | `OrdTfReportScreenTests.cs:631` の `foreach` を回すラムダが投げ、`await tmpT`（634 行）で `InvalidOperationException`（同じメッセージ）（3 s） | `await tmpT` を通り、`Assert.That(requests, Is.Empty)`（637 行）で `Expected: <empty> But was: < "TMP" >`（3 s） |
| A-4 | `保存_形式違反で止めても処理中ダイアログは出ない`（`ExpectNoPostAsync` 経由） | `DateInput.cs:52` の `await tmpT`（ラムダ 49 行。呼び出し元 `OrdTfEditScreenTests.cs:1296`）で `InvalidOperationException`（6 s） | `await tmpT` を通り、`DateInput.cs:54` の `Assert.That(posts, Is.Empty)` で `Expected: <empty> But was: < "TMP" >`（6 s） |
| A-4b | `保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する` | `OrdTfEditScreenTests.cs:1891` の `await tmpT`（ラムダ 1888）で `InvalidOperationException`（9 s） | `await tmpT` を通り、1893 行の `Assert.That(posts.Count, Is.EqualTo(1))` で `Expected: 1 But was: 2`（POST は `…/OrdTfEdit.aspx?mode=new, TMP`）（10 s） |

目印は「`await tmpT`（A-1 は `GetResult()`）の行の `InvalidOperationException`（直す前）→ その行を通る（直した後）」。4 つの形すべて見込みどおり。直した形に戻したファイルは、保存しておいた直した版とバイト単位で一致することを確かめてから、一時の追加を消した。

### 7.2 壊す確かめ B
無い（B の直しはこのケースには無い。1.2）。

### 7.3 流し（3.3。実装役。全件は流していない）
流しの前に毎回、別のコマンドで次を確かめた：外のテストのプロセス（`iisexpress`・`testhost`・`vstest`・`node`・`dotnet`・外のパス・コマンド ライン）が 0 件・空きメモリが 8.7〜9.1 GB・コンテナが Up・**`aspnet_state` が Running**。各回の後に、外の E2E のプロセスで流しの間に始まったものが 0 件であることを確かめた（**重なり 0。デスクトップの操作も無し**）。件数は、各回の前後とも 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）。

| クラス（件数） | 回 | 時刻 | 結果 |
| --- | --- | --- | --- |
| `OrdTfReportScreenTests`（27） | 1 | 06:50:53〜06:52:10 | 27 合格 |
| 同 | 2 | 06:52:17〜06:53:32 | 27 合格 |
| 同 | 3 | 06:53:39〜06:54:55 | 27 合格 |
| `OrdTfEditScreenTests`（99＝保存_ 32＋編集_ 17＋キャンセル/警告/登録/送料/日付入力途中 22＋商品選択/在庫超過/明細/顧客選択 28） | 1 | 06:55:02〜07:08:46 の間：保存_ 06:55:02〜06:57:33・編集_ 06:57:40〜06:58:38・R1 06:58:46〜07:00:16・R2 07:00:24〜07:01:51 | 32＋17＋22＋28＝99 合格 |
| 同 | 2 | 保存_ 07:01:59〜07:04:27・編集_ 07:04:35〜07:05:33・R1 07:05:41〜07:07:11・R2 07:07:19〜07:08:46 | 99 合格 |
| 同 | 3 | 保存_ 07:08:54〜07:11:23・編集_ 07:11:31〜07:15:36・R1 07:15:51〜07:17:22・R2 07:17:29〜07:18:57 | 99 合格 |
| `OrdTfShipScreenTests`（68＝33＋35） | 1 | S1 07:19:05〜07:21:22・S2 07:21:30〜07:23:31 | 33＋35＝68 合格 |

- 件数：分けた回の件数は流す前に `--list-tests --filter` で数え（Report 27・保存_ 32・編集_ 17・R1 22・R2 28・S1 33・S2 35。Edit 全体 99・Ship 全体 68）、合計が全体と一致した。
- **失敗 0・揺れ 0**（直したクラスを 3 回続けて、すべて合格。`OrdTfDetailScreenTests`・`OrdTfScreenTests` は流していない）。
- 所要時間のばらつき：Edit の 3 回目の編集_ 17 件（07:11:31〜07:15:36）だけ 4 分 5 秒かかった（ほかの回は約 1 分）。結果は 17 合格で、テストごとの所要時間は最長 4.5 秒（ほかの回と同じ）。**テストの外（ホスト・ブラウザの起動か終了）の遅れとみられ、原因は確かめていない**。外の E2E との重なりは無し。
