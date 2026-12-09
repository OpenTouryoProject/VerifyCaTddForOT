# テスト仕様：受注管理の後の回の候補を片付ける 2・ケース 3 OrdTfTidy2（ケース 3：WebForms_Sample ＝ net48 ASP.NET Web Forms。A と B）

起こした仕様の版：NorthwindDbSampleSpec@afa8439（ブランチ proxy/ord-management。読み取りだけ）。本文 `HLD/Common.md` 7 節（`ERR-BIZ`・`ERR-NOTFOUND`）・`LLD/EventSpec/Orders.md`（`EV-ORD-308`・`EV-ORD-201` 手順 1）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-28`・`94`・`95`・`100`・`101`・`102`）を合わせて読んだ。食い違いは見つけていない。`LLD/ImplementationNotes` は読んでいない・根拠にしていない。B（温め）は仕様の決まりでなく、テストの準備（対象の仕様「回し方」1 の B）で、根拠にする仕様の ID は無い。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」（同時に当たるメッセージをすべて出す）・「WebForms」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy2](./test3-testfirst-OrdTfTidy2.md)（A と B の両方）。決定のレポート：`test3-testfirst-OrdTfTidy2-decisions.md`（司令役が書く）。
ケース 1 のテスト仕様：[OrdTfTidy2（ケース 1）](./test3-testfirst-OrdTfTidy2-mvc-tests.md)（**この文書の A はその Web Forms 版**。ケース 1 の段 1〜4 で決まったこと〔D-1＝`DEC-ORD-102`・壊す確かめの形・`ExpectBackToListAsync` を使う形〕を当てた。**写して作ったところは 1 章の表で、ケース 3 の作りと 1 件ずつ突き合わせた**）。
写し元（Web Forms の既存）：[OrdTfMsgCarry ケース 3](./test3-testfirst-OrdTfMsgCarry-webforms-tests.md) の `MC-1`（保存の POST を捕まえて受注を消す）・[OrdTfTidy ケース 3](./test3-testfirst-OrdTfTidy-webforms-tests.md) の `A-2`（出荷日だけを入れて保存し、`DEC-ORD-101` で詳細へ戻る）・[OrdTfEditFollowup ケース 3](./test3-testfirst-OrdTfEditFollowup-webforms-tests.md) 2.2 の `WU-1`（温め）。**そのケースの期待は変えない**（A は足すだけ。B は準備の変更）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`Shared\`・`Aspx\`・`app.config`・`Web.config`・共通の JS・CSS・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（A は作りを変えない見込み。B は `AppHost.cs` だけ）。
- **作るもの**：
  - A：E2E `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス。`MC-1`・`MC-2` と同じクラス）に `TD-1` の 1 メソッドを、`MC-2` の直後に足す（2 章）。
  - B：`WebForms_Sample\WebForms_Sample.E2ETests\AppHost.cs` の `[OneTimeSetUp]` の温め（`WU-1`）を変える（3 章）。テストの補助だけで、**期待を確かめる行・`[Basis]` は変えない**。
  - **既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない見込み）。
- **テストのデータは、テストが自分で作って消す**（A。`TestData` と `CleanUp`。出荷日の書き換え〔`TestData.SetShippedDate`。`RowVersion` を変えない〕も、仕掛けの削除〔`TestData.DeleteOrder`〕も、テストが作った受注 o に限る）。B の温めはデータを書き換えない（今と同じ。存在しない受注 ID `0` を開くだけ）。件数は流す前後に `scripts/db-counts.ps1` で確かめる（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。在庫の合計と未出荷が始めと同じか）。
- 設定の確かめ：このケースの期待は画面遷移の設定（`FxScreenTransitionMode` など）に依らない（メッセージの表示とリダイレクトの結果の画面だけ）。`Web.config`・`app.config` を根拠に書いた期待は無い。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`・`101`）、`MsgNotFound` は `ERR-NOTFOUND` の文言（既存の定数）。

## 1. A：写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| ケース 1 の `TD-1`（MVC） | 期待は**同じ**（一覧に戻る・`ERR-NOTFOUND` の 1 行だけ・次の画面に残らない）。作りの違いだけ合わせる：Web Forms の保存は ポストバック（`#btnMain1`。`ClickAsync`）の POST で、`OrdTfEdit.aspx` が `OrdTfDetailNotice.Put(true, …)` で出荷済のエラーを Session に積み、`OrdTfDetail.aspx?id=<o>` へ 302 する（`OrdTfEdit.aspx.cs` 272〜276 行付近）。`OrdTfDetail.aspx.cs` の `UOC_FormInit` が受注を読めず（`ERR-NOTFOUND`）、運ばれた行のうち情報と `ERR-CONFLICT` だけを一覧へ移す（101〜109 行付近）。MVC の `TempData` ではなく Session | 作りの違い（実装の決定）。ケース 1 から期待は変えない |
| `MC-1`（ケース 3）：`routed = 0; hookId = 0;` を最初に書く（`[SetUp]` で初期化しない作り） | **同じ**（`TD-1` も最初に書く） | 既存の作りに合わせる |
| `MC-1`：`HookSaveAsync(new Regex(@"OrdTfDetail\.aspx\?id=(\d+)", RegexOptions.IgnoreCase), id => id == o, id => TestData.DeleteOrder(o))`。保存の POST の最初の 1 回を捕まえ、302 の `Location` が詳細のとき受注を消す | **同じ仕掛けをそのまま使う**（`Save` が `Detail` へ直接 302 する）。`MC-1` の保存は `ERR-CONFLICT`（`Edit` を経由する経路）だが、ケース 3 の `MC-1` も**この `HookSaveAsync` だけ**で組んでいる（Web Forms は `Edit` の読み直しがポストバックの中で完結するため、302 の先が直接 `OrdTfDetail.aspx`）。`TD-1` は `ERR-BIZ` で 302 の先が `OrdTfDetail.aspx?id=<o>`。`hookId` = o の Assert が、302 の先が詳細だった印（`ERR-CONFLICT`・`ERR-NOTFOUND` で一覧へ 302 したなら `Location` が合わず `hookId` は 0 のまま） | 実装の決定 |
| `MC-1`：保存を `ERR-CONFLICT` にするため `TestData.ShipOrder(o)`（`RowVersion` が進む） | **使わない**。`TestData.SetShippedDate(o, DateTime.Today)`（出荷日だけを入れる。`RowVersion` は 1 のまま）。`ShipOrder` だと `ERR-CONFLICT` の経路（`MC-1`）になる | `DEC-ORD-100` の経路。ケース 1 の `TD-1`・`A-2`（ケース 3）と同じ |
| `MC-1`：詳細へ入る `ClickNoPostAsync("#btnEdit")` → `Expect(#CustomerID).ToBeVisibleAsync(Long)` → `SetAsync("#ShipCity", "Osaka")` | **同じ**（編集の画面が開くのを待ってから入力） | 既存の作り |
| `MC-1` の `ExpectBackToListAsync(c, o, o2, rows)`（`#orderList` が見える〔`Long`〕・`#orderId` 0 件・`hookId` = o・`ExpectRowsAsync`・`#CustomerID` = K・「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件・`ExpectNoStaleMessagesAsync(o2, true)`） | **同じ**（`TD-1` はそれを呼ぶ。行は `ErrorRow(MsgNotFound)` の 1 行。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`。`ToBeEnabledAsync` にしない**） | DEC-ORD-28・規約「画面共通」 |
| `A-2`（ケース 3）：保存の前の状況の確かめ（`ShippedDate` が今日・`RowVersion` が 1。`TestData.GetOrder(o)`） | **入れる**（状況を作れたことの確かめ。入れないと、`RowVersion` が進んで `ERR-CONFLICT` の経路で通っても気づけない） | `A-2` の前提 |
| `A-2`：入力を 3 か所変える（`#Freight`・`.line-quantity` はポストバックする） | **入れない**（この回の対象は、詳細が消えていたときの一覧の表示。`#ShipCity` を `Osaka` にするだけ。`MC-1` と同じ。`A-1`・`A-2` が DB の不変と画面を見ている） | 範囲。ポストバックを伴う入力は、保存の POST を「最初の 1 回」で捕まえる仕掛けと干渉する（`#Freight` のポストバックが先に POST になる）ので入れない |
| `A-2`：DB が書き換わっていない確かめ（`AssertNotWritten`）・詳細の画面の確かめ | **入れない**（受注 o は仕掛けが消すので、DB の写しの比較もできない） | 範囲 |
| `HookSaveAsync` の例外の扱い（`hookError` に控え、`TearDown` で `Assert.Fail`） | **同じ**（既存の部品） | 20 回目の指摘の直し |

## 2. A：ケース（`OrdTfEditScreenTests` に足す。1 メソッド）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| TD-1 | 保存_出荷済のエラーで受注詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない（メソッド名はケース 1 と同じ） | EV-ORD-308（保存。`ERR-BIZ` の戻り先は `DEC-ORD-101`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-BIZ`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-100, DEC-ORD-101, **DEC-ORD-102**（出荷済で保存が止まり受注詳細へ戻したが受注が消えていたときは `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない）, 規約：画面共通（同時に当たるメッセージをすべて出す） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewMsgCarryOrders` の o。K。送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1・明細 1 行。未出荷）・同じ K の別の受注 o2（明細なし。未出荷） | ① `routed = 0; hookId = 0;`。② `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）→ `RowOf(o)` のリンク → `#orderId` = o（`LongText`）→ `ClickNoPostAsync("#btnEdit")` → `#CustomerID` が見える（`Long`）→ `#ShipCity` を `Osaka` にする。③ **アプリの外で出荷日だけが入った状態を模す**：`TestData.SetShippedDate(o, DateTime.Today)`（`RowVersion` は 1 のまま。B層が出荷日で `ERR-BIZ` にする〔`DEC-ORD-100`〕）。④ **状況を作れたことの確かめ**（保存の前）：`TestData.GetOrder(o)` の `ShippedDate` が今日・`RowVersion` が 1。⑤ **仕掛けを仕込む**：`HookSaveAsync(new Regex(@"OrdTfDetail\.aspx\?id=(\d+)", RegexOptions.IgnoreCase), id => id == o, id => TestData.DeleteOrder(o))`。⑥ `ClickAsync("#btnMain1")`（保存） | `ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound))`：① **一覧に戻る**：`#orderList` が見える・`#orderId` が 0 件（受注詳細が出ない）。**仕掛けが働いたこと**：`hookId` = o（保存の POST の 302 が詳細へ向いた印）。② **一覧のメッセージの行**：`#messageArea` は `ERR-NOTFOUND` のエラー 1 行だけ（**出荷済〔`MsgShipped`〕の行・情報・警告の行は無い**。`ExpectRowsAsync` が行の数まで見る）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件（保持された一覧状態。DEC-ORD-28）。③ **次の画面に消えた受注のメッセージが残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |

- **どの実装でも通る期待にならないこと**：(a) 詳細を表示してしまう実装は、① の `#orderList` の待ちで落ちる。(b) 出荷済の行を一覧へ移す実装は、`ExpectRowsAsync` の行の数で落ちる。(c) 運んだ行を Session に残す実装は、`ExpectNoStaleMessagesAsync` で落ちる（o2 の詳細に出荷済の行が出る）。(d) `ERR-NOTFOUND` の行を出さない実装は、行が無くて落ちる。
- **仕掛けが働いたことを別に確かめる手段**：`hookId` = o の `Assert`（`ExpectBackToListAsync` の中）。働かなければ受注詳細が出て、① の `#orderList` の待ちで落ちる（`hookId` の `Assert` までは届かない）。`hookId` の `Assert` は、一覧には戻ったが仕掛けが働かなかったとき（保存が `ERR-NOTFOUND`・`ERR-CONFLICT` で詳細へ 302 しなかったなど）を見分ける。
- **メッセージの順は定めない**（規約）。この期待は 1 行だけなので順の問題は無い。

### 2.1 A の段 2 の確かめ方（HEAD の実装で流して確かめる。見込みで書かない）

- **`TD-1`：最初から通る見込み**（`OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐は、運ばれた行のうち情報と `ERR-CONFLICT` だけを移し、出荷済のエラーは出さない〔101〜109 行付近のコードを読んだ〕。`DEC-ORD-102` と今の作りは一致する）。流して確かめるのは段 2。
- **壊す確かめ**（実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す。**壊すたびに Web を MSBuild で組み直し、テストを壊したときは E2E も組み直す。戻したファイルは更新時刻を今にして組み直してから流す**。結果と落ち方の例〔`But was:` など実際の値〕を 9 章に書く）：
  1. **仕掛けを外す**（テストの `HookSaveAsync` の行をコメント アウト）：受注が消えず詳細が出て、`#orderList` の待ちで落ちる。
  2. **出荷済のエラーの行を一覧へ移す**（`OrdTfDetail.aspx.cs` の `ERR-NOTFOUND` の分岐の `else if (n.Value == OrdTfBusiness.MsgConflict) errors.Add(n.Value);` を `else errors.Add(n.Value);` に替える。エラーの行をすべて移す）：`#messageArea` が 2 行（`MsgNotFound`・`MsgShipped`）になり、`ExpectRowsAsync` で落ちる。
  3. **運んだ行を次の画面へ残す**（`OrdTfDetail.aspx.cs` の `ERR-NOTFOUND` の分岐で、`foreach (… n in notices)` の中の移す処理の後に、**取り出した行を Session へ戻す** `OrdTfDetailNotice.Put(n.Key, n.Value);` を足す。`Take()` は読むと Session から消すので、戻して「読んだ行を消さずに次の要求へ残す」形にする）：o2 の詳細に出荷済の行が出て、`ExpectNoStaleMessagesAsync` で落ちる（落ち方の例で、o2 の詳細に出荷済の行が出たことを確かめる）。**ケース 1 の壊し方 3（`TempData.Keep`）の Web Forms 版**（`Take()` の後に `Put` で戻すのが、Session の「1 回だけ出す値」で残す 1 つの手順）。
  4. **`ERR-NOTFOUND` の行を出さない**（`OrdTfDetail.aspx.cs` の `errors.Add(rv.ErrorMessage);` を消す）：行が無くて `ExpectRowsAsync` で落ちる。
  - 各壊し方で、**どのケースが落ちたか**（この回は `TD-1` だけ）と、落ち方が意図した理由（上の (a)〜(d)）であることを見る（別の理由〔`TimeoutException`・仕掛けの例外〕で落ちていないこと）。
- 全件は段 4。

## 3. B：温め（WU-1）の変え方（`AppHost.cs` の `[OneTimeSetUp]`。テストのケースでなく準備）

### 3.1 背景

温めの時間切れは、19・20・24（2 回）・27 回目に出た（`Reporting.md`）。27 回目は、ログイン画面が HTTP で 200 を返した後の、ブラウザで「ログイン」画面を開く手順で 180 秒を超え、そのクラスの 68 件が落ちた（「準備（温め）が落ちた：画面「ログイン」（/Aspx/start/login.aspx）：Timeout 180000ms exceeded.」）。流し直すと通った。直前に別のクラスの流しが終わったばかりだった。**原因は確かめていない**（ブラウザの起動の直後か、マシンの負荷か）。**この回で原因は調べない**（やり直しで吸収する）。

### 3.2 WU-1 の変え方（既存の WU-1〔[OrdTfEditFollowup ケース 3](./test3-testfirst-OrdTfEditFollowup-webforms-tests.md) 2.2〕の「失敗のとき」の列を、次のとおりに変える。温める画面の順・各画面の待ち〔`WaitForAsync` の対象〕・コンテキストの使い捨ては変えない）

| # | 項目 | 変え方 |
| --- | --- | --- |
| 1 | やり直し | 温めが**例外で落ちたら**（時間切れを含む。画面を開く・要素を待つ・ログインの移りの待ちのどれでも）、使い捨てのブラウザ コンテキストを閉じて、温めを**最初（ログイン）からもう 1 回だけ**やり直す（新しい使い捨てのコンテキストで。Cookie・セッションを引き継がない）。やり直しは 1 回きり（2 回目が落ちたら 3 を行う） |
| 2 | ブラウザを起こし直すか | **計画で決める**（理由も計画に書く。期待には関わらない）。段 1 の見立て：27 回目に落ちたのは「ログイン」画面で、HTTP の確かめ〔ログイン画面は 200〕の後。ブラウザの起動の直後かが原因の疑いなら、起こし直しが効く |
| 3 | 2 回目も落ちたとき | **今と同じ例外**で落とす：`InvalidOperationException`、メッセージは今と同じ形「準備（温め）が落ちた：画面「<画面名>」（<URL>）：<元の例外のメッセージ>」（元の例外を内側に持つ）。画面名・URL・元のメッセージは **2 回目の失敗のもの**。**投げる前に、起動したもの〔ブラウザ・Playwright・IIS Express〕を片付ける**（今の `DisposeAllAsync`。`[OneTimeTearDown]` で二重に片付けない）。1 回目の失敗の内容は、例外には入れず、4 の `TestContext.Progress` に残す |
| 4 | 記録（`TestContext.Progress`） | **1 回目が落ちたとき**：1 行出す。内容は「温め（WU-1）：1 回目が落ちた（画面「<画面名>」（<URL>）。その画面で <n> ms、温めの始めから <m> ms）：<元の例外のメッセージ>。やり直す」（どの画面で何秒かかって落ちたかが分かる）。**やり直しが通ったとき**：1 行出す。内容は「温め（WU-1）：やり直しで通った（2 回目 <n> ms。1 回目を含めて <m> ms）」。**1 回目で通ったとき**：今と同じ「温め（WU-1）：<n> ms」（変えない）。**2 回目も落ちたとき**：1 回目の行に続けて、2 回目が落ちた行（画面と時間）も出してから、3 を行う |
| 5 | 変えないもの | 1 回の温めの中の待ち（`SetDefaultTimeout`・`SetDefaultNavigationTimeout` の 180 秒）。各テストの待ち（`OrdTf*Tests` の `SetDefaultTimeout(5000)` など）。温める画面の順と URL・待つ要素。起動の待ち（IIS Express の 3 分）。**期待を確かめる行・`[Basis]`・各テストのケースは変えない** |
| 6 | データ | 書き換えない（存在しない受注 ID `0`。登録は開くだけ）。`scripts/db-counts.ps1` の値は変わらない |

- **期待値の変更ではない**（テストの準備。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない）。
- 最悪の待ち：1 回の温めは、1 画面ずつ 180 秒で落ちうる。やり直すと最悪は倍になる（`OneTimeSetUp` には NUnit の時間切れを付けていないので、待ちきる）。

### 3.3 B の段 2 の確かめ方（予定。段 2 で一時の壊し方を `AppHost.cs` に入れて流し、結果を 9 章に書き、戻す）

壊し方は、温めの 1 回目だけ（または 2 回ともだけ）、ある画面の URL を存在しない画面（例：`OrdTfDetailX.aspx?id=0`）にして必ず落とす。**待ちを 5 秒に縮めた一時の壊し方**にする（180 秒を待たない。前の回の WU-1 の確かめと同じ）。環境変数などの切り替えを一時に入れる。**これらは壊す確かめのための一時の変更で、戻して `git diff` で確かめる**。

1. **1 回目だけ落とす**：1 回目の温めが落ちる。期待：`TestContext.Progress` に、1 回目の落ちた行（画面名・URL・その画面と全体の ms・元のメッセージ）が出る。やり直しが通った行が出る。**そのクラスのテストが通る**（`OneTimeSetUp` が落ちない）。IIS Express・Edge が最後に残らない。
2. **2 回とも落とす**：1 回目・2 回目の落ちた行が出る。**今と同じ形の例外で `[OneTimeSetUp]` が落ちる**（メッセージが「準備（温め）が落ちた：画面「…」（…）：…」。2 回目の画面・URL）。**起動したもの〔IIS Express・Edge〕が残らない**（`tasklist` で `iisexpress`・`msedge`〔テストが起こしたもの〕・`testhost` が無いこと。確かめ方：テストの前後の `tasklist` を別のコマンドで比べる）。
3. **何も壊さない流し**：温めが 1 回目で通り、`温め（WU-1）：<n> ms` の 1 行だけが出る（今と同じ。やり直しの印が出ない）。
4. **何も壊さない流しの全件**（段 4）：クラスごとに温めの時間とやり直しの有無を記録する。

## 4. 仕様の決定の候補

**なし**。A の一覧の行は `DEC-ORD-102` で決まっている。B はテストの準備（仕様の振る舞いは変わらない）。ブラウザを起こし直すかは実装の決定（計画で決める）。

## 5. 期待値の変更に当たるか

- `TD-1` の**追加**は当たらない（ケースの追加。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない）。
- B は `AppHost.cs` の準備の変更で、検証の行・属性の削除は無い（**`Expect(`・`Assert.` を含む行の差分が出たら差し戻し**）。検出器の判定は司令役が確かめる。コミットは `Expectation-Change:` は要らない見込み（司令役が判断）。

## 6. 実装の決定・申告

- 実装の決定：A のクラスの選び方（`OrdTfEditScreenTests` の `MC-2` の直後。仕掛け・`ExpectBackToListAsync` がここにある）、仕掛けの選び方（既存の `HookSaveAsync`）。B の実装の方法（`WarmUpAsync` が落ちた画面と時間を持つ例外を投げ、呼ぶ側がやり直す・片付けを決める。ブラウザを起こし直すか）は計画で決める。
- 申告：**なし**。

## 7. 段 1 の結果

- 足すケース：**E2E `TD-1` の 1 メソッド**（1 実行）。B は準備の変更（ケースではない）。既存のケースの変更は無い。B層のテストは足さない。
- 仕様の決定：なし。
- 段 2 の見込み：`TD-1` は最初から通る（壊す確かめを 4 つ行う。2.1）。B は一時の壊し方で、やり直しの経路と、2 回とも落ちる経路を確かめる（3.3）。
- テスト・DB は流していない（段 1）。
