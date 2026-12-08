# テスト仕様：受注管理の 3 ケースの片付け（OrdTfCleanup）・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@1749953（ブランチ proxy/ord-management）。**この回は仕様（本文・決定記録）に由来する新しい期待を起こさない**（ケース 1 は C「テストの仕掛けの部品を共通にまとめる」だけ。作り方の整理で、アプリの振る舞いも期待も変えない）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfCleanup](./test3-testfirst-OrdTfCleanup.md)（ケース 1 は C のみ。A はケース 3、B はケース 2）。決定の記録：[決定のレポート](./test3-testfirst-OrdTfCleanup-decisions.md)（3 ケースで 1 つ。司令役が書く）。
あわせて読んだ：[OrdTfShipHook の対象の仕様](./test3-testfirst-OrdTfShipHook.md)・[同ケース 1 のテスト仕様](./test3-testfirst-OrdTfShipHook-mvc-tests.md)（22 回目。出荷のクラスに編集のクラスの形を写した。8 章に壊す確かめの落ち方の実測）、[OrdTfEditFollowup のケース 1 のテスト仕様](./test3-testfirst-OrdTfEditFollowup-mvc-tests.md)（編集のクラスの仕掛け）。

## 0. 進め方の前提

- **新しいケースは足さない。アプリ（P層・B層・D層・ビュー・JS・CSS・設定・親クラス 1・2）は変えない。B層のテストは足さない・流さない。** 変えるのは `MVC_Sample\MVC_Sample.E2ETests\` の、**新しい 1 ファイル `HookGuard.cs`** と、**`OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs` の仕掛けの部品の部分**だけ。段 2 の Red（C は期待を変えないので無い）・段 3（計画は薄く、実装の決定は本書 2 章に書く）。直しの後に壊す確かめ（4 章）と全件（5 章）。
- **期待を確かめる行（`Expect(`・`Assert.`）・`[Basis]`・`[TestCase]`・`[Test]`・テストの名前は 1 行も変えない**。期待値の変更は無い（`Expectation-Change:` は付けない）。差分に、これらの行の増減があれば差し戻し。
  - **例外が 1 つある（機械が数える行）**：TearDown の `Assert.Fail(...)` の行は、**今の位置・今の形で残し、中の変数（と、編集のクラスは文言の仕掛けの名前）だけを替える**（`hookError` → `hook.Error`）。検出器の「検証の削除」は `\bAssert\s*\.` を含む行をファイルごとの差し引きで数えるので、**この行をクラスの外（`HookGuard.cs`）へ移すと、編集・出荷の 2 ファイルで `Assert.` の行が 1 つずつ減って期待値の変更になる**。だから `Assert.Fail` は各クラスの TearDown に残す（3 章 #4・#7）。
- **根拠の ID（`EV-*`・`DEC-*`）は新しく付けない**。既存のケースの根拠はそのまま。この回の直しは、テストが落ちたときの落ち方（原因を指すか）を支える仕掛けの部品の置き場の整理で、仕様に照らして確かめる期待ではない。

## 1. 今の作りの確かめ（コードを読んだ。HEAD ea1d8fd）

| 見たもの | 編集のクラス（`OrdTfEditScreenTests.cs`） | 出荷のクラス（`OrdTfShipScreenTests.cs`） |
| --- | --- | --- |
| 欄 | `/// <summary>仕掛けの中で起きた、…</summary>` と `private volatile Exception hookError;`（54〜55 行） | 同じ（69〜70 行） |
| `[SetUp]` | `hookError = null;`（65 行） | `hookError = null;`（79 行） |
| `[TearDown]`（`context.CloseAsync()` → `data.CleanUp()` の**後**） | `if (hookError != null) Assert.Fail("仕掛け（HookSaveAsync）の中で例外が起きた：" + hookError);`（90 行） | `if (hookError != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hookError);`（104 行） |
| `FinishRouteAsync(IRoute route, IAPIResponse r)` | `private static async Task`（2423〜2431 行。`r != null` なら `FulfillAsync`、無ければ `ContinueAsync`。`PlaywrightException` は無視） | **同じ中身**（111〜119 行） |
| 仕掛け（`catch (Exception ex)`） | 3 つ：`HookSaveAsync`（2272〜2283 行。**部品を呼ばず、中で `FulfillAsync`・`ContinueAsync` を書く**。`catch` に説明のコメント 2275 行）、`HookNavigationAsync`（2463〜2466 行。`hookError = ex; await FinishRouteAsync(route, r);`）、`HookSaveThenEditAsync`（2511〜2514 行。`hookError = ex; await FinishRouteAsync(route, send ?? r1);`） | 1 つ：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`（1560〜1565 行。`hookError = ex; await FinishRouteAsync(route, r);`。`catch` に説明のコメント 1562 行） |
| `hookError` を使う箇所（grep） | 欄・SetUp・TearDown・上の 3 つの `catch` だけ | 欄・SetUp・TearDown・上の 1 つの `catch` だけ |
| ほかのクラス（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`・`SubmitGuard`） | 仕掛けの `hookError`・`FinishRouteAsync` は **無い**（`RouteAsync` は `SubmitGuard.cs` の 1 か所〔待つだけ。DB も解釈もしない〕） | 同左 |
| csproj | `MVC_Sample.E2ETests.csproj` は SDK 形式（`Microsoft.NET.Sdk`・net48）。**新しい `.cs` は自動で入る**（`Compile` の追記は要らない） | 同左 |

差：コメントの文言とメッセージの仕掛けの名前だけ（`HookSaveAsync` ／ `確定・取消の route`）。`FinishRouteAsync` と欄・SetUp・TearDown の構造は同じ。

## 2. まとめる先と形（実装の決定。人に上げない）

**まとめる先：テストのプロジェクトの中の新しい 1 ファイル `MVC_Sample\MVC_Sample.E2ETests\HookGuard.cs`**（`internal sealed class HookGuard`。名前空間 `MVC_Sample.E2ETests`。`SubmitGuard.cs`・`MessageRows.cs` と同じく、ファイルヘッダ〔バナー・更新履歴〕・UTF-8 BOM を付ける。3 ケースで同じ名前・同じ形にする：ケース 3 `WebForms_Sample.E2ETests`・ケース 2 `MVC_Sample_Core\MVC_Sample.E2ETests` に、**名前空間だけ違い（ケース 3 は `WebForms_Sample.E2ETests`）、ほかは同じ内容**の `HookGuard.cs` を置く）。

理由（22 回目の「共通の部品にまとめない」を、24 回目の範囲〔C〕で替える）：22 回目は「編集のクラスは変えない範囲」だったのでまとめなかった。24 回目はまとめるのが目的なので、**編集のクラスも変える**。`SubmitGuard.cs` と同じ階層の静的でない補助クラスにすれば、範囲外のファイルには触らない（`SubmitGuard.cs` は変えない）。

**形（1 つのインスタンスが、クラスごとの「仕掛けの中で起きた例外」を持つ）**

```csharp
internal sealed class HookGuard
{
    private volatile Exception error;                       // 仕掛けの中で起きた、ページが閉じた以外の例外（最後のもの）
    public Exception Error { get { return error; } }
    public void Reset() { error = null; }                   // SetUp で呼ぶ
    // 仕掛けの catch (Exception ex) から。控えて、route を終わらせる（終わらせないと待つ操作が時間切れになり、落ち方が原因を指さない）
    public async Task RecordAsync(Exception ex, IRoute route, IAPIResponse r) { error = ex; await FinishRouteAsync(route, r); }
    // route を終わらせる（応答があれば返し、無ければ続ける）。ページが閉じた例外は無視する（今の FinishRouteAsync と同じ中身）
    public static async Task FinishRouteAsync(IRoute route, IAPIResponse r) { /* 今の中身のまま */ }
}
```

- **`Assert.Fail` は `HookGuard` に入れない**（上の 0 章の例外。TearDown の行は各クラスに残す）。`HookGuard` に `Assert` が入らないので、`HookGuard.cs` の追加は「検証の削除」の検出に当たらない。
- **`volatile`**：仕掛けは Playwright のコールバックのスレッドで動き、TearDown は別のスレッドで読むので、今の `volatile` と同じ（`error` を `volatile` にする）。
- **最後の例外が残る**（今は `hookError = ex;` の上書き。同じ）。**「最初の例外を残す」へは変えない**（振る舞いを変えない）。

## 3. 直す箇所（`HookGuard.cs` の新設と、2 クラスの変更）

「写し元」の列は 1 章の行番号（HEAD）。**期待を確かめる行・`[Basis]`・`[TestCase]`・テスト名は触らない。**

| # | 箇所 | 直し |
| --- | --- | --- |
| 1 | `HookGuard.cs`（新規） | 2 章の形。`FinishRouteAsync` は編集・出荷の同じ中身（`r != null` で `FulfillAsync`・無ければ `ContinueAsync`・`PlaywrightException` は無視）。ファイルヘッダ（バナー・クラス名 `HookGuard`・クラス日本語名「仕掛け（route）の中の例外の控え（E2E の補助）」・更新履歴 1 行）と `<summary>`、UTF-8 BOM |
| 2 | 両クラスの欄（編集 54〜55 行・出荷 69〜70 行） | `private volatile Exception hookError;` を `private readonly HookGuard hook = new HookGuard();` に替える。`<summary>` は「仕掛け（route）の中で起きた例外の控え（TearDown で失敗にする）」の趣旨に直す |
| 3 | 両クラスの `[SetUp]`（編集 65 行・出荷 79 行） | `hookError = null;` を `hook.Reset();` に替える |
| 4 | 両クラスの `[TearDown]`（編集 90 行・出荷 104 行） | **位置（`CleanUp` の後）・`if` の形はそのまま**で、`hookError` を `hook.Error` に替える。**出荷は文言もそのまま**、**編集は文言の仕掛けの名前を、このクラスにある 3 つの仕掛けを並べる形に直す**（実装の決定。3 ケースで形をそろえる C の目的。ケース 2 は同じ形）：`if (hook.Error != null) Assert.Fail("仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：" + hook.Error);`（編集）・`if (hook.Error != null) Assert.Fail("仕掛け（確定・取消の route）の中で例外が起きた：" + hook.Error);`（出荷）。**後片付け（`context.CloseAsync()`・`CleanUp()`）の前に `Assert.Fail` を置かない** |
| 5 | 両クラスの `private static async Task FinishRouteAsync(...)`（編集 2422〜2431 行・出荷 110〜119 行。`<summary>` つき） | **削除**（`HookGuard.FinishRouteAsync` を使う） |
| 6 | 仕掛けの `catch (Exception ex)`（編集 3 か所・出荷 1 か所） | 本体を `await hook.RecordAsync(ex, route, <r>);` の 1 行にする（`<r>` は今の引数：`HookSaveAsync`・`HookNavigationAsync`・出荷は `r`、`HookSaveThenEditAsync` は `send ?? r1`）。**`HookSaveAsync` の部品を呼ばずに書いていた `FulfillAsync`・`ContinueAsync` の 5 行（`try { if (r != null) … else … } catch (PlaywrightException) {…}`）は、`RecordAsync` に替える**（同じ中身。`hookError = ex;` の行も `RecordAsync` に入る）。**`catch (Exception ex)` の説明のコメント（編集 2275 行・出荷 1562 行）は残す**。`try` の中の処理・`catch (PlaywrightException)` は 1 行も変えない |
| 7 | 両クラスの `Assert.` の行の数 | 編集・出荷のファイルとも、`Assert.` を含む行の数は前後で同じ（#4 の 1 行を置き換えるだけ）。`git diff` で数えて確かめる |
| 8 | ファイルヘッダ | 出荷のクラス：更新履歴に 1 行足す（例：`2026/12/08  実装役  仕掛けの部品を HookGuard にまとめた（OrdTfCleanup）`）。編集のクラス：ファイルヘッダが無い（`using` から始まる）ので、**足さない**（形を変えない。ヘッダの有無を揃えるのは範囲外） |

- 文字コード：既存の `.cs` は UTF-8 BOM のまま（`OrdTfEditScreenTests.cs` は `using` から BOM つきで始まる）。`HookGuard.cs` も BOM を付ける。書いた後に、制御文字が 0 件かを数える。
- **`hookError` の語が 2 クラスの `.cs` に 1 件も残らない**（grep で 0 件）。`FinishRouteAsync` の語は `HookGuard.cs` にだけある（クラス名つきの呼び出し `HookGuard.FinishRouteAsync` は `HookGuard` の中だけ）。

## 4. 壊す確かめ（まとめた部品で、仕掛けの中で一時に例外を投げ、時間切れでなく TearDown の失敗が原因を指して落ちることを、両クラスで確かめてから、消す）

**直した後に**、一時の行を足して流す。直す前（HEAD）の比較は、22 回目（出荷。ShipHook 8.1）と 20〜21 回目（編集）で取ってあるので、今回は取らない（この回は部品の置き場の整理で、直す前の落ち方は変わらない）。**落ち方が 22 回目の「直した後」の実測と同じになること**を確かめる。

### 4.1 出荷のクラス（2 実行：`確定`・`取消`）

- 仕掛けの `try` の中の `TestData.DeleteOrder(e.O);` の直前に `throw new InvalidOperationException("壊す確かめ：仕掛けの例外");` を 1 行足す（ShipHook 3.1 と同じ）。
- 流す：`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない` の 2 実行。

| 見込み（ShipHook 8.1 の「直した後」の実測と同じ） | 見るもの |
| --- | --- |
| `FetchAsync` の後に投げるので、`catch (Exception ex)` → `hook.RecordAsync(ex, route, r)`（`r` は成功の応答）。ブラウザには成功の応答が返り、`ExpectDialogClosedAsync` は通る。受注が残ったまま詳細へ移るので、**`Expect(Loc("#orderList")).ToBeVisibleAsync()`（1570 行付近）の 5 秒の `Expect` で落ちる**（`PlaywrightException : Locator expected to be visible`・`Error: element(s) not found`）。**TearDown の失敗が出る** | 失敗メッセージに `仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（実際の値を結果に書く）。落ちるまでの時間（`確定` 約 10 秒・`取消` 約 6 秒だった。実測を書く）。`TimeoutException` でないこと、ダイアログが開いたままでないこと（22 回目の「直す前」の落ち方と違う） |

### 4.2 編集のクラス（3 つの仕掛けを 1 つずつ。各 1 実行。ほかに持ち越しの確かめ 1 実行）

仕掛けは 3 つあり、`catch (Exception ex)` はどれも `RecordAsync` に替わる（`HookSaveAsync` は、部品を呼ばない書き方から呼ぶ書き方に変わるので、特に見る）。一時の行は **応答を `FetchAsync` した後・受注を消す（`act`・`DeleteOrder`）前**に投げる（`r` が成功の応答のまま route が終わる）。

| 仕掛け | 一時の行を足す所 | 流すテスト（1 実行） | 見込み |
| --- | --- | --- | --- |
| `HookSaveAsync`（2 つのテストから使う） | `try` の中、`Match m = loc == null ? null : locationRe.Match(loc);` の次の行（`if (m != null && m.Success)` の前）に `throw new InvalidOperationException("壊す確かめ：HookSaveAsync");` | `保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない` の **`編集` だけ**（`登録` は使わない：`登録` は、`act` の中で新しい受注 ID を `data.Track` するので、`act` を飛ばすと保存された新しい受注が追跡されず、後片付けで消えず**テストのデータが残る**） | `act` を飛ばすので受注は消えず、詳細が表示されたままになり、`Expect(Loc("#orderList")).ToBeVisibleAsync()`（2345 行）の 5 秒の `Expect` で落ちる。**TearDown の失敗**：`仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookSaveAsync`。**route が応答で終わった目印**：落ちた時点の画面が詳細（`/OrdTf/Detail?id=<o>`）であること（下の「目印」）。受注は `NewEditOrder` で作った行で追跡済みなので、後片付けで消える |
| `HookNavigationAsync`（2 つのテストから使う） | `try` の中、`string loc = LocationOf(r);` の次の行に `throw new InvalidOperationException("壊す確かめ：HookNavigationAsync");` | `編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない`（1 実行） | `act` を飛ばすので受注は消えず、出荷済のまま詳細が表示され、`ExpectBackToListAsync` の最初の `Expect(Loc("#orderList")).ToBeVisibleAsync()` で落ちる。TearDown：`仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：…壊す確かめ：HookNavigationAsync`。**route が応答で終わった目印**：`OpenEditAsync`（`GotoAsync`。ナビゲーションの待ちは 60 秒）が時間切れにならず返り、`ExpectBackToListAsync` の最初の `Expect` で 5 秒の失敗になること（route が終わらなければ `GotoAsync` が 60 秒で `TimeoutException`） |
| `HookSaveThenEditAsync`（1 つのテストから使う） | `try` の中、`if (loc2 != null && detailRe.IsMatch(loc2))` の `{` の次の行（`TestData.DeleteOrder(o);` の前）に `throw new InvalidOperationException("壊す確かめ：HookSaveThenEditAsync");` | `保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDとERR_CONFLICTが出て出荷済は出ず次の画面に残らない`（1 実行） | `FetchAsync`（保存）の後・`DeleteOrder` の前に投げる（`send` は `r1` のまま）ので、受注は消えず、`ExpectBackToListAsync` の最初の `Expect(...)` で落ちる。TearDown：`…壊す確かめ：HookSaveThenEditAsync`。**目印**：落ちた時点の画面が詳細（`/OrdTf/Detail?id=<o>`）。**これで見分けられるのは route が終わらない壊れ方だけ**（送り直す壊れ方は同じ URL になる。`send ?? r1` は差分を読んで確かめる。下の「目印」）。受注は `NewMsgCarryOrders` で作った行で追跡済み |

- **目印（route が応答で終わったこと。2 つの POST の仕掛け）**：`#orderList` の Expect の失敗と TearDown の失敗は、`RecordAsync` が route を終わらせない壊れ方（画面は編集のまま）でも、`r` を渡さず `ContinueAsync` で POST を送り直す壊れ方でも同じに出るので、それだけでは直す前後を見分けられない。**一時の目印を足す**：`TearDownAsync` の `context.CloseAsync()` の**前**に `TestContext.Out.WriteLine("壊す確かめ：URL=" + page?.Url);` を一時に 1 行足して、`HookSaveAsync`・`HookSaveThenEditAsync` の 2 実行で出力の URL を結果に書く。この 1 行も、一時の行と同じく、後で消す（`壊す確かめ` の文字列が `git diff` に 0 件）。仕掛けごとに、URL で見分けられる壊れ方が違う：
  - **`HookSaveAsync`**：終わらない壊れ方も、送り直す壊れ方も URL で見分けられる。正しく終わった場合（302 の応答が返った）は `/OrdTf/Detail?id=<o>`。終わらない壊れ方は編集のまま（`/OrdTf/Edit…`）。送り直す壊れ方は、サーバがコミット済みなので送り直した保存が ERR-CONFLICT になり、`/OrdTf/Edit?mode=edit&id=<o>` へ移る。**`RecordAsync` の中で `r` を渡すかは仕掛けの間で共通**なので、この実行で送り直す壊れ方がないことを確かめれば、3 つの仕掛けに効く。
  - **`HookSaveThenEditAsync`**：URL で見分けられるのは**終わらない壊れ方だけ**（編集のまま）。送り直す壊れ方は、ERR-CONFLICT → 編集の読み込みで出荷済と分かる → `/OrdTf/Detail?id=<o>` と移り、正しく `r1` を返した場合と同じ URL になる。**`send ?? r1` を渡していることは、差分を読んで確かめる**（3 章 #6。目印では確かめない）。
  - `HookNavigationAsync` は GET の仕掛けで、上の目印（`GotoAsync` が時間切れにならない）で見分ける。
- **TearDown のメッセージの仕掛けの名前**：編集のクラスの TearDown の失敗の文言は、このクラスにある 3 つの仕掛けの名前を並べる（`仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：`。3 章 #4。ケース 2 と同じ形）。出荷は `仕掛け（確定・取消の route）の中で…` のまま。文言の行は #4 で hookError を替える同じ行で、検出器はファイルごとの差し引きで数えるので、文言を変えても数は変わらない。期待を確かめる式（`Assert.Fail` の呼び出し・`hook.Error != null` の条件）は変えない。ケース 3 の名前の並びは、ケース 3 の段 1 で決める。
- **同じ fixture の次のテストへ控えが持ち越されないこと**：`hook` は `readonly` の欄で、NUnit の既定ではクラスの全テストが 1 つのインスタンスを共有するので、`hook.Reset()`（SetUp）が効いていることを確かめる。**壊す確かめのスクリプトの中で、一時の例外で落ちたテストと同じプロセスのすぐ後に、一時の行を通らないテストを 1 件流す**（編集のクラスの `保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても古いERR_CONFLICTが次の画面に残らない` の `出荷済`。仕掛けを使わない）。**それが通ったこと**（TearDown の失敗が出ないこと）と、**実行の順番**（結果の開始時刻。壊したテストより後であること）を結果に書く。
- **結果に書くもの**：5 実行（と、持ち越しの確かめの 1 実行）それぞれの、落ちた行・例外の型・メッセージ（省略しない）・TearDown の失敗メッセージの全文・落ちるまでの時間。「`TimeoutException` でないこと」を合否の基準にしない（原因が TearDown の失敗に出ていること）。
- 後片付けが流れること：壊す確かめの前後に `scripts\db-counts.ps1` が始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。**残ったら自分で消さずに止まって報告する**（残った行と消す SQL の案を書く）。
- **一時の行を消す**：5 か所とも消し、`git diff` に `壊す確かめ` の文字列が 0 件であること、残るのが 3 章の直しだけであることを確かめる。**戻したファイルは、更新時刻を今にしてから組み直して流す**（増分ビルドが壊した版を使うのを避ける）。
- 順番：1. 直しを入れ、ビルドが通ることを確かめる → 2. 一時の行を足して（編集 3 か所・出荷 1 か所・目印の 1 行）、5 実行と、持ち越しの確かめの 1 実行（上）を 1 回のスクリプトで流す → 3. 一時の行を消す → 4. 全件（5 章）。

## 5. 全件（直し・壊す確かめを消した後）

- クラスごとに、`MVC_Sample.E2ETests` の全クラスを流す：`OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`（件数は、流す前に `--list-tests` などで数えて結果に書く。22 回目は出荷 63・編集 97・一覧 85・詳細 35。その後に足した分があれば変わる）。
- 1 つのスクリプトを **1 回だけ**起動する。**起動の前に**、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。**このリポジトリの外のテスト**のプロセス（例：`C:\MultiPurposeAuthSite` の `iisexpress`・`testhost`）が流しの前後に動いていたかを記録する。
- 流しの前後に `scripts\db-counts.ps1`：在庫の合計 3119・未出荷 21 が始めと同じ（受注 ID の最大は進むので比べない）。
- **揺れ**（`TimeoutException` など期待以外の失敗）があれば、そのクラスの名前・テスト・メッセージを省略せずに書く。

## 6. 突き合わせ（ケース 3・ケース 2 へ写すので、1 件ずつ）

この回の写し元は、同じケースの編集のクラスと出荷のクラスの 2 つ（1 章の表）。**2 つのクラスの形の差を 1 件ずつ**：

| 編集のクラスにあるもの | 出荷のクラスにあるもの | まとめた後 |
| --- | --- | --- |
| 欄 `hookError`（`volatile`） | 同じ | `hook`（`HookGuard`）。`error` は `HookGuard` の中で `volatile` |
| `SetUp` の `hookError = null;` | 同じ | `hook.Reset();` |
| TearDown の `Assert.Fail`（名前は `HookSaveAsync`） | 同じ（名前は `確定・取消の route`） | **各クラスに残す**。出荷は文言そのまま、編集は仕掛けの名前を 3 つ並べる形に直す（3 章 #4） |
| `FinishRouteAsync`（private static） | 同じ中身 | `HookGuard.FinishRouteAsync`（public static。クラスの外から使うのは `RecordAsync` だけ） |
| `catch (Exception ex)` が 3 つ：2 つは `hookError = ex; await FinishRouteAsync(...)` の 2 行、1 つ（`HookSaveAsync`）は **部品を呼ばない 5 行の書き方** | 1 つ：`hookError = ex; await FinishRouteAsync(route, r);`（コメントつき） | **すべて `await hook.RecordAsync(ex, route, <r>);` の 1 行**（`HookSaveAsync` も同じ。コメントは残す） |
| **編集のクラス固有**：`hookId`（`volatile int`。仕掛けが働いたことの確かめ）、`routed` の `Interlocked.Exchange`、3 つの仕掛けの `try` の中身（`LocationOf`・`context.APIRequest`・`DeleteOrder`） | **出荷のクラス固有**：`TestData.DeleteOrder(e.O)` を route の中で行う（`Fetch` の後・`Fulfill` の前）、`確定`・`取消` の 2 実行 | **変えない**（`hookId` はまとめない。意味が違い、編集のクラスにしか無い） |
| ファイルヘッダが無い | ファイルヘッダがある（更新履歴の表） | 出荷のクラスにだけ 1 行足す（3 章 #8） |

## 7. 範囲外・申し送り

- ケース 1 に A・B は無い（対象の仕様）。MVC の出荷ダイアログ・閉じるの置き場・`SubmitGuard.cs` の仕掛け・アプリ・Windows Forms：範囲外。
- 見つけたが直さないもの（決定のレポートの候補。仕掛けのほかに直したい所）：
  1. （解消）編集のクラスの TearDown の文言は、仕掛けの名前が実際の仕掛けと合わなかった（`HookSaveAsync` だけ）。この回で、このクラスにある 3 つの名前を並べる形に直す（3 章 #4）。ケース 3 の名前の並びは、ケース 3 の段 1 で決める。
  2. `HookGuard.Error` は最後の例外だけを残す（今と同じ）。複数の仕掛けが重なるテストは今は無い。
- **ほかのクラス（一覧・詳細・帳票）に仕掛けは無い**ので、`HookGuard` は編集・出荷の 2 クラスだけが使う。

## 8. 仕様の決定

**なし**（仕様から決めることが無い。作り方の選択は 2 章の実装の決定）。

## 9. 段 1 の結果

- 足すケース：**なし**。直すのは、`HookGuard.cs` の新設と、編集・出荷の 2 クラスの仕掛けの部品の部分（3 章。#1〜#8）。期待値の変更は無い（TearDown の `Assert.Fail` の行は、数えるファイルごとの差し引きで 0。0 章）。
- 実装の決定：`HookGuard`（インスタンス。`Reset`・`Error`・`RecordAsync`・`FinishRouteAsync`）にまとめる。`Assert.Fail` は各クラスの TearDown に残す。`hookId` はまとめない。
- 壊す確かめ：出荷 2 実行・編集 3 実行（4 章。POST の 2 つの仕掛けは、一時の URL の目印で route が終わったことを確かめる）と、持ち越しの確かめ 1 実行。
- 段 2 の Red は無い（C は期待を変えない）。

## 10. 申告・セルフレビュー（段 1）

- 申告：**なし**（表に無い条件・期待を足す必要は無い）。
- セルフレビュー（自信の無い点）：
  1. 検出器の数え方：`Assert.Fail` の行を各クラスに残す（0 章）。置き換えた行が「削除＋追加」に数えられても、ファイルごとの差し引きは 0。実際の検出器の出力は、直しの後に `CheckExpectationChange.ps1` で確かめる（`-Proposed` ではなく差分の確認だけ。コミットはしない）。
  2. `HookGuard` を `internal sealed` のインスタンスにした（`SubmitGuard` は `internal static`）。クラスごとに例外を持つので静的にできない。静的にして `[ThreadStatic]` などで持つ案は、コールバックのスレッドが違うので使えない。
  3. 編集のクラスの壊す確かめを 3 仕掛けとも流す（対象の仕様は「両クラスで 1 つずつ」）。`catch` を触るのが 3 か所なので、1 つずつ確かめる。時間が延びるだけで 5 実行。
  4. `HookSaveAsync` の壊す確かめは、`編集` の 1 実行だけ。`登録` は `act` を飛ばすと新しい受注が追跡されない。
  5. 編集のクラスにファイルヘッダを足さない判断（3 章 #8）。足すかは範囲外。

## 11. 直しの結果（直し・壊す確かめ・全件。2026-12-08 14:58〜15:16。計画：[docs/plan/test3-testfirst-OrdTfCleanup-mvc.md](../plan/test3-testfirst-OrdTfCleanup-mvc.md)）

- 直し：3 章のとおり。`HookGuard.cs` を新設し（UTF-8 BOM・ファイルヘッダ付き）、編集・出荷の両クラスの欄・SetUp・TearDown・`FinishRouteAsync`・仕掛けの `catch (Exception ex)`（4 か所）を `hook` に替えた。出荷のファイルヘッダの更新履歴に 1 行足した。`hookError` の語は 0 件、制御文字 0 件。
- **期待を確かめる行の差分**：`git diff` で `Assert.`・`Expect(`・`[Basis]`・`[TestCase]`・`[Test]` を含む変更行は、TearDown の `Assert.Fail` 2 行だけ（`hookError` → `hook.Error`。編集は文言を `仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：` に直した）。`Assert.` の行は前後で同数。`[Basis]`・`[TestCase]`・`[Test]`・テスト名の差分は無い。
- **検出器**：`CheckExpectationChange.ps1 -Proposed -MessageFile <リポジトリの外の一時ファイル>`（`Tested-with: e2e` だけのメッセージ）は、出力なし・終了コード 0（期待値の変更は検出されない）。

### 11.1 壊す確かめ（直した後に一時の throw 4 か所・URL の目印 1 行を足し、6 実行を 1 回のスクリプトで流した。14:59:23〜15:00:35）

| 開始時刻 | テスト | 落ちた Expect（5 秒） | 時間 | 落ちた時点の URL | TearDown の失敗（スタックの行） |
| --- | --- | --- | --- | --- | --- |
| 14:59:44 | `編集_開いた時点で出荷済で…`（`HookNavigationAsync`） | `ExpectBackToListAsync` の `Expect(Loc("#orderList")).ToBeVisibleAsync()`：`PlaywrightException : Locator expected to be visible`（`Error: element(s) not found`） | 18 s（初回のビューのコンパイルを含む） | `/OrdTf/Detail?id=11078` | `…仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：HookNavigationAsync`（仕掛け `OrdTfEditScreenTests.cs` 2433 行・TearDown 91 行） |
| 15:00:02 | `保存_ERR_CONFLICTの後に出荷済で…`（`HookSaveThenEditAsync`） | 同じ | 7 s | `/OrdTf/Detail?id=11080` | `…壊す確かめ：HookSaveThenEditAsync`（2487 行・91 行） |
| 15:00:10 | **持ち越し**：`保存_ERR_CONFLICTの後の編集の読み込みで…("出荷済")`（一時の行を通らない） | **落ちない（合格）** | 2 s | — | **無い** |
| 15:00:13 | `保存_成功の後に詳細の表示で…("編集")`（`HookSaveAsync`） | 同じ | 7 s | `/OrdTf/Detail?id=11085` | `…壊す確かめ：HookSaveAsync`（2261 行・91 行） |
| 15:00:20 | `確定_取消_再読み込みの前に…("確定")`（出荷） | `ExpectDialogClosedAsync` は通り、`#orderList` で同じ失敗 | 7 s | — | `仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: 壊す確かめ：仕掛けの例外`（`OrdTfShipScreenTests.cs` TearDown 105 行） |
| 15:00:27 | 同 `("取消")` | 同じ | 6 s | — | 同じ |

- **目印の読み**：`HookSaveAsync` の URL が Detail（編集のままでも、ERR-CONFLICT で `/OrdTf/Edit?mode=edit&id=` でもない）なので、route は終わって 302 の応答が返った（終わらない壊れ方でも送り直す壊れ方でもない）。`HookSaveThenEditAsync` の URL が Detail なので、終わらない壊れ方ではない（送り直す壊れ方は URL では見分けられない。`send ?? r1` を渡していることは差分を読んで確かめた）。`HookNavigationAsync` は `GotoAsync` が時間切れにならず（60 秒を待たず）、18 秒で `Expect` の失敗になった。出荷は `ExpectDialogClosedAsync` を通った。`TimeoutException` は出ていない。
- **持ち越し**：同じ fixture の壊れた 2 テスト（14:59:44・15:00:02）の後に、一時の行を通らないテストが合格した（`hook.Reset()` が効いている）。
- 件数：壊す確かめの前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。最大 ID 11077 のまま）。後片付けは流れ、残った行は無い。
- 一時の行は結果を取った後、退避した元のファイルに戻した。`git diff` と `*.cs` の grep に `壊す確かめ` が 0 件。戻した後に更新時刻を今にして組み直した。

### 11.2 全件（クラスごと。1 つのスクリプトを 1 回だけ起動。起動の前に iisexpress・testhost・vstest.console・テストの `dotnet test` が残っていないことを確かめた）

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfShipScreenTests` | 15:01:32〜15:04:40 | 63/63 合格 |
| `OrdTfEditScreenTests` | 15:04:40〜15:08:44 | 97/97 合格 |
| `OrdTfScreenTests` | 15:08:45〜15:13:06 | 85/85 合格 |
| `OrdTfDetailScreenTests` | 15:13:07〜15:14:54 | 39/39 合格（22 回目は 35 件。その後に足された分） |
| `OrdTfReportScreenTests` | 15:14:55〜15:16:15 | 27/27 合格 |

- **揺れ 0**（失敗・`TimeoutException` なし）。件数は流しごとの前後とも始めの値どおり（最大 ID は 11077 のまま）。
- **ほかのテストのプロセス**：各流しの前後の一覧（iisexpress・testhost・vstest.console）は空。リポジトリの外の E2E のプロセスは一覧に出なかった（作業の始めの 14:58 に iisexpress が 1 つあったが、14:59 には無かった。流しの最中は見ていない）。
