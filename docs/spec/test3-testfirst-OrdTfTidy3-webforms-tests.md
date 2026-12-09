# テスト仕様：受注管理の後の回の候補を片付ける 3（OrdTfTidy3）・ケース 3（WebForms_Sample・net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@afa8439（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「WebForms」。
対象の仕様：[OrdTfTidy3](./test3-testfirst-OrdTfTidy3.md)（A：SetUp のログインの押下の後の待ち。B：温めのやり直しで、ブラウザの起こし直しが落ちたときの文言）。
あわせて読んだもの：[OrdTfTidy2 のテスト仕様（ケース 3）](./test3-testfirst-OrdTfTidy2-webforms-tests.md)の温めのやり直しの節、[OrdTfTidy2 の決定のレポート](./test3-testfirst-OrdTfTidy2-decisions.md)の終わり 6 と「E2E の揺れ」。
形：[OrdTfEditFollowup のケース 3 のテスト仕様](./test3-testfirst-OrdTfEditFollowup-webforms-tests.md) 2.2 の WU-1 と同じ（テストのケースでなく、準備の節〔表〕）。

## 0. 進め方の前提

- **作るのは E2E の補助（テストの準備）の変更だけ**：`WebForms_Sample\WebForms_Sample.E2ETests\` の `OrdTfScreenTests.cs`・`OrdTfDetailScreenTests.cs`・`OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`・`OrdTfReportScreenTests.cs` の各 `[SetUp]`（A）と `AppHost.cs`（B）。**B層・SQL・`Shared\`・実装（`Aspx\`・`app.config`・`Web.config`）は変えない**。B層のテストも変えないので、B層は流さなくてよい。
- **テストのケースは足さない**（準備なので `[Test]` ではない）。**期待（`Expect`・`Assert`・`[Basis]`）と、各テストの中の待ちは変えない**。**期待値の変更ではない**（検証の削除でない）。
- **件数**：テストを流す前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告（受注 ID の最大 11077 は比べない）。**段 1 は流さない**（A・B はデータを書き換えない）。
- 接続先は RowVersion 付きの `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- **設定の実物（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config`）を根拠にするケースは無い**（A・B ともテストの準備で、設定に依らない）。
- 今の作りの確かめ（この文書を書くとき、`E2ETests` の実物を読んだ）：
  - 5 つのクラスの `[SetUp]` は同じ形：`page.SetDefaultTimeout(5000)`・`page.SetDefaultNavigationTimeout(60000)` →（`GotoAsync("/Aspx/start/login.aspx")`）→ `Expect(Loc("[id$='txtUserID']")).ToBeVisibleAsync()` → `FillAsync("[id$='txtUserID']", "e2e")` → `ClickAsync("[id$='btnButton1']")` → `WaitForURLAsync(/Aspx/start/menu.aspx)`。行番号：`OrdTfScreenTests.cs` 47・`OrdTfDetailScreenTests.cs` 70・`OrdTfEditScreenTests.cs` 59・`OrdTfShipScreenTests.cs` 89・`OrdTfReportScreenTests.cs` 71 行の `ClickAsync`。
  - `OrdTfShipScreenTests.cs` 209・210 行の `dlg.SetDefaultTimeout(5000)`・`dlg.SetDefaultNavigationTimeout(60000)` はログインの SetUp でなく、**ダイアログの別ページ**。**範囲外**（変えない）。
  - `AppHost.cs` の温め（`WarmUpAsync`）も同じ形のログインを持つが、`SetDefaultTimeout`・`SetDefaultNavigationTimeout` とも 180 秒で、押下の待ちは 180 秒。**範囲外**（変えない。対象の仕様）。

## 1. A：SetUp のログインの押下の後の待ち（対象の仕様の 1・A）

### 1.1 背景

28 回目のケース 3 の段 4 で、`SetUp : System.TimeoutException : Timeout 5000ms exceeded.`（`waiting for scheduled navigations to finish`。`[id$='btnButton1']` の押下の後）で 1 件が落ちた（単独で流し直すと通った）。押下（`ClickAsync`）は、押した後に始まった画面の移り（ポストバック → ログイン → `menu.aspx` へのリダイレクト）を**操作の待ち（5 秒）**で待つので、サーバの応答が 5 秒を超えると、60 秒の `WaitForURLAsync` に届く前に押下で落ちる。

### 1.2 準備（SU-1。テストのケースでなく、5 つのクラスの `[SetUp]` の準備）

| # | 準備 | 内容 | 失敗のとき |
| --- | --- | --- | --- |
| SU-1 | SetUp のログインの押下の後の画面の移りを、**ナビゲーションの待ち（60 秒）で待つ** | 5 つのクラスの `[SetUp]` で、`[id$='btnButton1']` を押した後の画面の移り（`menu.aspx` へのリダイレクトまで）が終わるのを、操作の待ち（5 秒）でなくナビゲーションの待ち（60 秒）で待つ。**押下の後の画面の移りが 5 秒を超えて 60 秒以内なら、SetUp は落ちない**。移りが 60 秒を超えれば、今までどおり時間切れで落ちる（押下から `menu.aspx` までの 60 秒の時間切れ。メッセージは `Timeout 60000ms exceeded` の見込みで、実測していない。どの API で落ちるかは計画で決める手段による）。**押下から `menu.aspx` に移るまでの待ちは、合わせて 60 秒を上限にする**（押下の待ちと `WaitForURLAsync` の 60 秒を重ねない）。**`menu.aspx`（`/Aspx/start/menu.aspx` の URL）に移ったことの確かめは残す**（`WaitForURLAsync` などで） | SetUp の `TimeoutException`（今と同じ形。`[TearDown]` が後片付けを通る） |

- **変えるのはこの 1 か所の待ちだけ**：ほかの待ち（`Expect(...).ToBeVisibleAsync()` など、操作の 5 秒）と、`page.SetDefaultTimeout(5000)`・`page.SetDefaultNavigationTimeout(60000)` の値、各テストの中の待ち・期待は変えない。
- **5 つのクラスで同じ形にする**（5 つのうち 1 つでも残ると、そのクラスだけ揺れる）。ログインの手順を 1 か所の部品にまとめるかは**計画で決め、理由を書く**（実装の決定。見えるふるまいは同じ）。部品にまとめるなら同じフォルダに置く。
- **データを書き換えない**（ログインは読むだけ）。`scripts/db-counts.ps1` の値は変わらない。
- 限界：サーバの応答が 60 秒を超える揺れは、この変更では救わない（12 回目の `WaitForURLAsync(menu.aspx)` の 60 秒の時間切れは、読み込みが終わったのに移らなかった別の形で、範囲外）。

### 1.3 段 2 の確かめ方（予定）

- **今の作りが落ちること**：テストの補助の側の一時の変更で、ログインの応答を 5 秒より長く・60 秒より短く遅らせる（例：Playwright の `page.RouteAsync` で `login.aspx` の POST を捕まえ、8 秒待ってから通す。遅らせる仕掛けは `[SetUp]` のログインの押下の前に入れる）。1 つのクラス（例：`OrdTfScreenTests` の 1 ケース）を流し、`SetUp : System.TimeoutException : Timeout 5000ms exceeded.`（押下の後の `waiting for scheduled navigations to finish`）で落ちることを確かめる。**5 つのクラスのどれでも同じ形で落ちること**を、少なくとも 1 ケースずつ流して見る（部品にまとめない場合は特に）。
- **戻す**：一時の仕掛けを外し、元の内容に戻し、更新時刻を今にしてから流す。
- 段 3 の確かめ（予定）：同じ一時の仕掛けのまま直した作りで、5 つのクラスの 1 ケースずつの SetUp が**通る**（8 秒の遅れを含む所要時間を記録）。確かめてから、仕掛けを外す。

## 2. B：温めのやり直しで、ブラウザの起こし直しが落ちたときの文言（対象の仕様の 1・B）

### 2.1 背景

`AppHost.cs` の温めは、1 回目が落ちると、ブラウザを起こし直して 1 回だけやり直す。起こし直しの起動が落ちると `new WarmUpFailure("ブラウザの起動", "", 0, …, ex)` で URL が空文字になり、ログ（`TestContext.Progress`。「画面「ブラウザの起動」（…）」）と例外（`InvalidOperationException`。「準備（温め）が落ちた：画面「ブラウザの起動」（…）：…」）の括弧が空になる。28 回目のレビュー役の低い指摘で、直していない。

### 2.2 準備（WU-2。テストのケースでなく、`AppHost.cs` の `[OneTimeSetUp]` の準備）

| # | 準備 | 内容 | 失敗のとき |
| --- | --- | --- | --- |
| WU-2 | ブラウザの起こし直しが落ちたときの文言の括弧が空にならない | ブラウザの起こし直しが落ちたとき、**ログ（`TestContext.Progress`。2 回目も落ちた行）と例外（`InvalidOperationException` の文言）の両方**に、画面の名前（「ブラウザの起動」）が入り、**URL の欄の括弧が空にならない**。形は、**括弧ごと出さない**：「画面「ブラウザの起動」：<元のメッセージ>」（URL の欄は、URL のある画面のときだけ「（URL）」を付ける）。URL のある画面（ログイン・受注一覧など）の文言は**今と同じ**（「画面「受注詳細」（/Aspx/OrdTf/OrdTfDetail.aspx?id=0）：…」）。元の例外を内側に持つことも同じ。**直した後の形（例外とログは別）**：例外は「準備（温め）が落ちた：画面「ブラウザの起動」：…」、ログは「2 回目も落ちた（画面「ブラウザの起動」。その画面で … ms、温めの始めから … ms）：…」 | 今の失敗の形のまま（`[OneTimeSetUp]` が `InvalidOperationException` で落ち、IIS Express とブラウザ・Playwright が片付く。`[OneTimeTearDown]` の二重の片付けで文言が隠れない） |

- 形を「括弧ごと出さない」に決めた理由（**仕様の決定ではない**。対象の仕様の「例：URL の欄を「—」にする、括弧ごと出さない」のうち、見える文言を変えないで済むのは URL のある画面の文言を変えない形のどちらでも同じ。ログと例外の読みやすさだけの違い）：「（—）」は URL が無いことを記号で示すが、括弧ごと出さなければ読む人に空の欄が見えない。**テストが見る形は、括弧が空（`（）`）でないことと、画面名が入っていること**で、「—」でも括弧ごと出さなくても満たす。実装は括弧ごと出さない形で書くが、確かめは「`（）` を含まない」と「「ブラウザの起動」を含む」を見る（形の違いで落とさない）。
- **変えない**：温めの待ち（180 秒）・やり直しの回数（1 回）・温める画面と順・1 回目が落ちたときのログの形（URL のある画面）。**1 回目の落ちたログの括弧**は、1 回目は URL のある画面で落ちるので空にならない（ブラウザの起動は 2 回目の中だけ）。
- **データを書き換えない**。`scripts/db-counts.ps1` の値は変わらない。

### 2.3 段 2 の確かめ方（予定）

- **今の作りで括弧が空になること**：`AppHost.cs` を一時的に変え、(1) 温めの 1 回目を落とす（例：温めの URL の 1 つを存在しない画面名にし、温めの待ちを短くする）、(2) ブラウザの起こし直し（`LaunchBrowserAsync` の 2 回目の呼び出し）を落とす（例：`AppHost.cs` 103 行の内側の `try { … }` の中、`LaunchBrowserAsync` の 2 回目の呼び出しの中かその `try` の中で例外を投げる。**外に置くと `WarmUpFailure` にならず、狙った落ち方にならない**）。1 本のテストを流し、**(1) で出る「1 回目が落ちた（画面「…」（<URL>）。…」のログの行を、そのまま記録する**（段 3 の比べに使う）。**`[OneTimeSetUp]` が `準備（温め）が落ちた：画面「ブラウザの起動」（）：…` で落ち、`TestContext.Progress` の「2 回目も落ちた（画面「ブラウザの起動」（）」にも括弧が空で出る**ことを確かめる（落ち方の例を書く）。
- **IIS Express・ブラウザが残らないこと**：流しの後に `iisexpress`・`testhost`・`vstest` が 0 件（片付けられた）こと。**流しの前後で、これらに加えて `msedge`（headless のもの）と Playwright のドライバ（`node`）も数える**。**プロセスは実行ファイルのパス・コマンド ラインで、このリポジトリの E2E のものに絞って数える**（外の E2E〔`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*` など〕と区別するため）。絞りに使った条件（実行ファイルのパス・コマンド ラインの一致の条件。例：この E2E の出力のフォルダの下の Playwright のドライバ）と数えたコマンドを、段 2 の記録に書き、段 3 でも同じコマンドで数える。
- **戻す**：元の内容に戻し、更新時刻を今にしてから流す。
- 段 3 の確かめ（予定）：同じ一時の落とし方のまま直した作りで、**例外**が「準備（温め）が落ちた：画面「ブラウザの起動」：…」、**ログ**が「2 回目も落ちた（画面「ブラウザの起動」。その画面で … ms、温めの始めから … ms）：…」になること（括弧が空でない・画面名が入っている）。**(1) の「1 回目が落ちた（画面「…」（<URL>）。…」の行の、画面・URL の部分（「画面「<名前>」（<URL>）」）が、段 2 で記録した行と同じ形であること**（URL のある画面の文言が変わっていない）。流しの前後に、段 2 と同じ数え方（`iisexpress`・`testhost`・`vstest`・`msedge`・`node`。このリポジトリの E2E に絞る）で残らないことを見てから、一時の変更を戻す。

## 3. 期待値の変更

**無い。** A・B はテストの準備の変更で、期待を確かめる行と `[Basis]` は変えない。トレーラーに `Expectation-Change:` は要らない（`Tested-with:`・`Reviewed-with:` は司令役がコミットのときに書く）。

## 4. 決定記録の洗い出し

A・B はテストの準備で、決定記録（DEC-*）・仕様の ID（EV-*・VAL-*・ERR-*）に当たるものは無い。温める画面の存在しない受注 ID の挙動（受注一覧へ戻る。ERR-NOTFOUND）は 28 回目までと同じで、変えない。

## 5. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 5-1 | SetUp のログインの待ちそのもののケース（`[Test]`） | 準備であり、期待を持たない。失敗の出方は 1.3 の壊す確かめで確かめる |
| 5-2 | ブラウザの起こし直しの落ちたときの文言のケース（`[Test]`） | 同上（2.3）。`[OneTimeSetUp]` の準備で、テストのケースにできない |
| 5-3 | ケース 1・2 の E2E のログイン・起動の補助 | 範囲外（対象の仕様） |
| 5-4 | `AppHost.cs` の温めの待ち（180 秒）・やり直しの回数・各テストの中の待ち・期待 | 範囲外（対象の仕様） |
| 5-5 | `OrdTfShipScreenTests.cs` のダイアログのページ（`dlg`）の待ち | ログインの SetUp でない。範囲外 |

## 6. 仕様の決定

**この文書で新しく人に上げる仕様の決定は無い**（根拠の ID を付けられないケースも無い。A・B はテストの準備で、実装・期待は変えない）。B の文言の形（括弧ごと出さない）は実装の決定（7 章）。

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る）

- **A の作り方**：押下の後の画面の移りを 60 秒で待つ手段（例：`ClickAsync` に `Timeout = 60000` を渡す／`RunAndWaitForNavigationAsync` で押下とナビゲーションを包む／`WaitForURLAsync` を先に待ちに入れてから押す）と、ログインを部品にまとめるか（5 つのクラスで同じ形にすることが目的。まとめるなら `E2ETests` フォルダに置く）は、**計画（`docs/plan/test3-testfirst-OrdTfTidy3-webforms.md`）で決め、理由を書く**。**候補は、SU-1 の 2 点（押下から `menu.aspx` に移るまでを合わせて 60 秒上限にする・`menu.aspx` に移ったことの確かめを残す）を満たすものに限る**（例：押下に `Timeout = 60000` を渡して `WaitForURLAsync` を重ねると合わせて 120 秒になるので、重ねない作りにする）。使う Playwright の版で意味が変わる選択肢（`NoWaitAfter` など）は、版を確かめて書く。ほかの待ち（操作の 5 秒）を長くしない。
- **B の作り方**：`WarmUpFailure` の URL が空のときに括弧を付けない（ログ 2 か所・例外 1 か所の組み立ての共通化は計画で決める）。「ブラウザの起動」以外の画面の文言は変えない。
- 計画：`docs/plan/test3-testfirst-OrdTfTidy3-webforms.md`（段 3）。

## 8. 起こした仕様の更新への追随

この文書は新規。仕様（NorthwindDbSampleSpec）の版は @afa8439。A・B はテストの準備で、仕様の ID を新しく根拠にしない。

## 9. 流し方（段 4）

- ケース 3 の E2E の全件を、1 クラスずつ別のコマンドで流す（`docs/plan/cmn-testfirst.md` の決まり文句のとおり。大きいクラスは 1 回 2 分ほどに `--filter` で分け、分けた回の合計が `--list-tests` と一致すること）。起動の前に、残ったテストのプロセスが無いこと・このリポジトリの外の E2E が動いていないこと・物理メモリの空きが 2 GB 以上あることを確かめる。
- SetUp のログインにかかった時間が分かる記録があれば、揺れ（`TimeoutException` の有無）とあわせて書く。件数は前後で `scripts/db-counts.ps1`（在庫の合計と未出荷の件数が始めと同じか）。
