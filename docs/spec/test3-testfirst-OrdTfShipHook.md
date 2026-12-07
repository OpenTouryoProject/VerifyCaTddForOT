# 出荷のテストの仕掛けの例外の扱い（OrdTfShipHook）
[共通の決まり](./cmn-testfirst.md)に従い、21 回目（OrdTfMsgCarry）の要レビュー 2 を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 22 回目）。
**アプリ（P層・B層・D層）は変えない。テストの仕掛けだけを直す。仕様（本文・決定記録）は変えない。期待を確かめる行・`[Basis]` も変えない。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに回す（同時にでなく）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた：
- 出荷のクラス（`OrdTfShipScreenTests`）の確定・取消のインラインの仕掛け（ケース 1 は `page.RouteAsync` の 1526 行、ケース 2 は 1278 行、ケース 3 は `dlg.RouteAsync` の 1745 行）は、`catch` が `PlaywrightException` だけ。仕掛けの中で受注を消す（`TestData.DeleteOrder`）ので、DB の例外などが起きると route が終わらず、確定・取消が時間切れになり、落ち方が原因を指さない。今は落ちていない。
- 編集のクラス（`OrdTfEditScreenTests`）の仕掛けは、20 回目（c31dec2）・21 回目（7da4691・0afc625）で、ほかの例外を控えて route を終わらせ、TearDown で失敗にする形にそろっている（`hookError`・`FinishRouteAsync`）。
- 出荷のクラスには `hookError` も、TearDown でそれを見る行も無い。

## 回し方（この回はテストだけを直すので、段 2 の Red・段 3 は無い）
1. **段 1（テスト仕様）**：直す箇所・形・壊す確かめを書き、レビュー役の承認を受ける。新しいケースは足さない。
2. **直し**：実装役が仕掛けを直す。形は、同じケースの編集のクラスの仕掛けにそろえる（ほかの例外を控えて route を終わらせる。TearDown で、ブラウザを閉じた後に失敗にする。後片付けは今までどおり流れる）。共通の部品にまとめるかは段 1 で決めてよいが、編集のクラスは変えない。
3. **壊す確かめ**：仕掛けの中で一時的に例外を投げ、確定・取消が時間切れにならず、TearDown の失敗が原因を指すことを確かめてから、一時の変更を消す（21 回目の終わり 2 と同じ。Web Forms は本体の待ちで落ちるまでが長くなりうる。その時間も書く）。
4. **全件**：出荷のクラスの全件を流し、続けて E2E の全件をテストのクラスで分けて流す。レビュー役の承認の後、**司令役がコミットする**（`Tested-with: e2e`・`Reviewed-with:`。期待値の変更ではないので `Expectation-Change:` は付けない）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点。

あわせて読む：21 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfMsgCarry-decisions.md`。終わり 2、要レビュー 1・2）、20 回目のケース 1 のテスト仕様（`docs/spec/test3-testfirst-OrdTfShipFollowup-mvc-tests.md` 8 章）。

範囲外（作らない）：アプリの変更、`SubmitGuard.cs` の仕掛け（待つだけで、DB も解釈もしない）、編集のクラスの仕掛け、`SC-ORD-05`（帳票）、Windows Forms。仕掛けのほかに直したい所を見つけたら、直さずに決定のレポートに書く。

## 期待値の変更
無い。期待を確かめる行・`[Basis]` に差分があれば差し戻す。

## データを書き換えるテスト
- 出荷のクラスは `Orders`・`Order Details` などを書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す（壊す確かめの後も）。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfShipScreenTests`（各ケースの `*.E2ETests\`）を直す |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfShipHook-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfShipHook-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfShipHook-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
