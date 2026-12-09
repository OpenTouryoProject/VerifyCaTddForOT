# 計画：受注管理の後の回の候補を片付ける 2・ケース 3 OrdTfTidy2（WebForms_Sample ＝ net48 ASP.NET Web Forms。A と B）

仕様：NorthwindDbSampleSpec@afa8439（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy2-webforms-tests.md](../spec/test3-testfirst-OrdTfTidy2-webforms-tests.md)（A：`TD-1`、B：温め WU-1 のやり直し）。
B層・SQL・`Shared\`・`Aspx\`・`app.config`・`Web.config`・親クラス 1・2 は変えない。テストの期待を確かめる行・`[Basis]`・待ちの値は変えない。

## 1. 直すもの

| # | 今（段 2 で確かめ済み） | 直す |
| --- | --- | --- |
| A | `OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐は、運ばれた行のうち情報と `ERR-CONFLICT` だけを一覧へ移し、出荷済のエラーは移さない。`DEC-ORD-102`（`ERR-NOTFOUND` の 1 行だけ）と同じ。`TD-1` は最初から通り、壊す確かめ 4 つで期待どおりの理由で落ちた | **変えない** |
| B | `AppHost.cs` の温め（WU-1）は、落ちたら起動したものを片付けて例外で落とす（やり直しが無い） | 落ちたら使い捨てのコンテキストを閉じ、ブラウザを起こし直して、温めを最初からもう 1 回だけやり直す（段 2 で入れた。下の 2） |

## 2. B の実装の決定（作り方。人に上げない）

| 決めたこと | 理由 |
| --- | --- |
| **ブラウザはやり直しの前に起こし直す**（`Browser.DisposeAsync` → `LaunchBrowserAsync`）。IIS Express・Playwright は起こし直さない | 27 回目の温めの時間切れは「ログイン」画面で、HTTP の確かめ（ログイン画面が 200）の後だった。原因は確かめていない（ブラウザの起動の直後か、マシンの負荷か）。ブラウザを起こし直せば、ブラウザの不調にもマシンの負荷にも効く。費用は Edge の起動の数秒。コンテキストだけ作り直す案は、ブラウザ自体の不調に効かない。**実測**：段 2 で、温めの 1 回目が自然に「ログイン」画面で 180 秒の時間切れになり（182746 ms）、起こし直した後の 2 回目は 7345 ms で通った（テスト仕様 9.3） |
| `WarmUpAsync` は片付けず、画面名・URL・その画面と温めの始めからの ms を持つ `WarmUpFailure` を投げる。やり直し・片付けは呼ぶ側（`StartAsync`）が決める | やり直しの前に起動したもの（ブラウザ・IIS Express）を片付けてはいけないため（今までは落ちたら片付けて投げていた） |
| 2 回目も落ちたら、`DisposeAllAsync` で片付けてから、今と同じ形の `InvalidOperationException`（「準備（温め）が落ちた：画面「…」（…）：…」。内側に元の例外）を投げる | 対象の仕様「回し方」1 の B。起動したものを `[OneTimeTearDown]` で二重に片付けない |
| `TestContext.Progress` に、1 回目の失敗（画面・URL・その画面と全体の ms・元のメッセージ）・やり直しの結果を出す。1 回目で通ったときは今と同じ「温め（WU-1）：<n> ms」 | 対象の仕様。揺れを隠さない（段 4 の記録に使う） |
| 1 回の温めの待ち（180 秒）・各テストの待ち・温める画面の順と URL・待つ要素は**変えない** | 対象の仕様 |

### 2.1 テスト仕様 9.4 の申し送りを**直す**（直す）

やり直しの前のブラウザの起こし直し（`LaunchBrowserAsync`）自体が例外を投げると、`WarmUpFailure` でなく内側の `catch` に入らず、`DisposeAllAsync` が呼ばれず、「準備（温め）が落ちた：…」の形にもならずに `[OneTimeSetUp]` を抜ける（`Browser` に破棄した古いブラウザが入ったまま）。

- **直す**。理由：直す費用が数行で、`AppHost.cs` の変更（テストの補助）の範囲に収まる。直さないと、IIS Express が残る経路が 1 つ残り、「2 回目も落ちたら起動したものを片付けてから落とす」の約束に穴が残る。直しても期待・待ちの値・`[Basis]` は変わらない。
- 直し方：起こし直しを「`Browser = null;` → `LaunchBrowserAsync()`」の順にし、起動の例外を `WarmUpFailure`（画面名「ブラウザの起動」・URL 無し）に包んで、2 回目の失敗と同じ `catch` に入れる。テスト仕様 3.2 に 1 行（4a）足した。
- この経路（`LaunchBrowserAsync` が失敗する）は、段 4 では**確かめられない**（起動を失敗させる壊し方は段 2 の範囲外。コードを読んだ確かめだけ。セルフレビューに書く）。
- 記録の意味：その画面の ms は、その手順のコンテキストの用意と、落ちた後にコンテキストを閉じるまでを含む（テスト仕様 3.2 の 4a に書いた）。

## 3. 対象

| 対象 | 扱い |
| --- | --- |
| `WebForms_Sample\WebForms_Sample.E2ETests\AppHost.cs` | 変える（B。テストの補助だけ。段 2 の実装に、2.1 の直しを足した） |
| `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`（`TD-1`） | 段 4 では編集しない |
| `WebForms_Sample\WebForms_Sample\`（`Aspx\` など）・`Shared\` | 変えない |

## 4. 使用スキル
`opentouryo-test-e2e-web`（E2E の流し方・温め）。作りは変えないので、実装のスキルは使わない。

## 5. 手順（段 4）
1. Web は変えていない（段 2 の壊す確かめの後に戻して組み直し済み）。E2E を MSBuild で組む。
2. E2E の全件を、クラスごと（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）に、**1 クラスずつ別の前面のコマンド**で流す（10 分を超えそうなクラスは `--filter` で分ける）。起動の前の確かめ（テストと外の E2E のプロセスが無いこと）は別のコマンドで行う。**各クラスの温めの時間とやり直しの有無を記録する**（`TestContext.Progress` の行。出力は一時ファイルにすべて残す）。
3. 件数（`scripts/db-counts.ps1`）を各クラスの前後に確かめる。B層のテストは、この回はケース 1 で net48・net10 を流したので流さない（B層は変えていない）。
4. `git status` で、変えたのがテスト仕様・計画・`TD-1`・`AppHost.cs` だけであることを確かめる。
