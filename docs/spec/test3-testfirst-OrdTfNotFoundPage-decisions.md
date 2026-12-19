# ケース 1〜3 の ERR-NOTFOUND の戻りの E2E の不足を埋める（OrdTfNotFoundPage）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfNotFoundPage.md)。ケース 1（`MVC_Sample`）→ ケース 3（`WebForms_Sample`）→ ケース 2（`MVC_Sample_Core`）の順に、ケースごとに、39 回目（OrdTfEditCatchup）で範囲外として見つかった E2E の不足 2 つを埋める。
(a) 出荷ダイアログの `ERR-NOTFOUND`（DEC-ORD-52）で、保持したページが無くなっている道（DEC-ORD-51）を 3 ケースに。(b) 詳細の「編集」の `ERR-NOTFOUND`（`EV-ORD-202`）でページが残る形をケース 2 に。
段 1（テスト仕様）→ 段 2（テスト。最初から通るなら、壊す確かめで意図した期待の行で落ちることを示して承認）→ 作りが合っていなかったときだけ段 3・4。ケース 5 は直さない。B層は変えない見込み。
仕様：NorthwindDbSampleSpec@1520a56（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 40 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（3 ケースの受注一覧 `OrdTf`・受注詳細 `OrdTfDetail`・出荷ダイアログ `OrdTfShip`・受注登録・編集 `OrdTfEdit` の E2E を足す。画面は作りが合っていなかったときだけ直す） | 中 | エラーの表示（`ERR-NOTFOUND`）、一覧の状態の保持（DEC-ORD-51）、状態を変える要求の CSRF 対策（作りを直すなら） |
| テストの補助（各ケースの `*.E2ETests`。Playwright の E2E） | 低 | 原則として見ない |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`） | **高** | 変えない見込み（変えたら、B層のテストから足し、net10.0 → net48 の順に全件流す） |
| すべての画面に効く共通の部分（`_Layout.cshtml`・マスタ ページ・共通の JS・CSS・設定） | 中〜高 | 範囲外（変えない） |

期待値の変更：**無い見込み**（足すだけ）。既存のケースの Assert を外す・緩めるなら、理由をテスト仕様に書き、コミットに `Expectation-Change:`（理由に OpenTouryoProject/OpenTouryoCodingAgentAssets#22）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（受注 ID の最大は 11077。進むので比べない）。2026-12-19 13:34 に `scripts/db-counts.ps1` で確かめた（コンテナ `localservicesondocker-sqlserver-1` は Up 44 時間・再起動の方針 `no`。作者の指示で変えない）。

## 前の回から引き継ぐこと（[OrdTfEditCatchup の決定のレポート](./test3-testfirst-OrdTfEditCatchup-decisions.md)ほか）

- (a) の道の選び方は、39 回目の依頼 107 の答え（DEC-ORD-106 の「入口が道ごとに別なので代表で済ませない」）と同じ線。段 1 で道を洗い出し、どれを確かめ、どれを代表で済ませたかを理由とともにテスト仕様に書く。
- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E と外のリポジトリの組み立てが動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- 全件の流しは、1 ケースにつき最後のレビュー役の 1 回だけ（手順の「全件を流す回数」の表と箇条、「テストだけを直す回」を実装役・レビュー役に渡す）。
- コンテナの再起動の方針：`no` のまま（作者の指示）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- この回の E2E は Web（Playwright）。ほかの E2E（外のリポジトリを含む）と重ねて流さない。揺れは、流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。
- 段 1 で (a)・(b) 以外の不足を見つけたら、作らずに「次の回へ引き継ぐこと」に書く（範囲の「範囲外」）。
- 39 回目の後に直したもの（push 済み。4559cf3）：手順の段 1 とレビューの観点の段 1 に「最初から通る見込みの期待は、テスト仕様に『期待 → それを落とす壊し方』の対応を書く」。流しの決まり文句と実装役の定義に「確かめのスクリプトを流しのコマンドの前に付けない」「壊す確かめでは、組み立ての終了コードと BUILD OK／エラーの数を読んでから流す」。スキル `opentouryo-test-e2e-web` に `references/break-checks.md`（前提で先に落ちない壊し方。実装役に、壊す確かめを計画する前に読ませる）。
- 既知の揺れ（Web）：無し（39 回目の 3 ケースの全件で揺れ 0）。

## 仕様の決定

（段 1 の承認の後に書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-19 13:34:30 → 13:36 | 手順・取り決め・対象の仕様・観点・39 回目の決定のレポートを読む → コンテナ Up 44 時間・restart=no（変えない。作者の指示）→ `aspnet_state` Running → 件数は始めの値どおり → テストのプロセス（iisexpress・testhost・vstest・dotnet・node・msbuild・aspnet_compiler）・外の E2E：無し。物理メモリの空き約 8.4 GB。仕様のクローンは proxy/ord-management の 1520a56（origin と一致）。verify は 116d304（この回の範囲・観点。未 push）→ 決定のレポートを書き始め、コミット・push（116d304 と一緒に） |
