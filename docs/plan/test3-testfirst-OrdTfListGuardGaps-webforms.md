# 受注一覧の 13 回目（OrdTfListGuardGaps）ケース 3（WebForms_Sample）の計画（段 3・4）
対象の仕様：[test3-testfirst-OrdTfListGuardGaps.md](../spec/test3-testfirst-OrdTfListGuardGaps.md)「直す範囲」1（仕様のリポジトリ NorthwindDbSampleSpec、ブランチ `proxy/ord-management`、版 40d235c）。
**段 1・2 は無い**（既存のテストの `[Basis]` の表記の直しだけ）。作り（P層・B層・D層）・期待（操作・確かめること・`TestCase`）・テストの名前は変えない。

## 1. 直す箇所
`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfScreenTests.cs` の 3 か所（S-3・S-4・S-5 の `[Basis]` の行）。根拠の `スキル opentouryo-layer-p-mvc：多重クリックの抑止`（MVC のスキル）を、
テスト仕様（`test3-testfirst-OrdTfListCase13-webforms-tests.md` の S-3・S-4・S-5）の根拠の列に合わせ、`規約：WebForms 二重送信の防止` にする。`EV-*`・`DEC-*`・ほかの根拠は変えない。

| 行 | 変更前 | 変更後 |
| --- | --- | --- |
| 1236（S-3） | `Basis("スキル opentouryo-layer-p-mvc：多重クリックの抑止")` | `Basis("規約：WebForms 二重送信の防止")` |
| 1277（S-4） | 同上 | 同上 |
| 1322（S-5。1 行目の `規約：画面共通（…）` はそのまま） | 同上 | 同上。あわせて、テスト仕様 149 行の根拠の列にある `Basis("references/submit-guard.md の「確かめること」1・2")` を足す（表記は 1479 行と同じ） |

- **実装の決定**：無い。

## 2. 同じ形の誤りの探索
ケース 3 の E2E（`WebForms_Sample.E2ETests\*.cs`）で、`Basis` に MVC・スキル名を書いているものを探す。

```
grep -rn "layer-p-mvc" --include=*.cs WebForms_Sample   （直す前：3 件＝上の 3 か所）
grep -n -i "Basis(.*\(mvc\|スキル\|opentouryo-\)" WebForms_Sample.E2ETests/*.cs   （上の 3 か所を除いて 0 件）
```
直した後は `grep -rn "opentouryo-layer-p-mvc" WebForms_Sample.E2ETests --include=*.cs` が 0 件であること。

## 3. 使用スキル
`opentouryo-test-e2e-web`（E2E の流し方）。設計事項（`opentouryo-app-design`）は、何も変えないので該当なし。

## 4. 手順
1. 始めに Northwind2 の件数を確かめる（`sqlcmd`。受注 830・明細 2155・顧客 91・商品 77・既存商品〔`ProductID <= 77`〕の在庫の合計 3119・未出荷 21・受注 ID の最大 11077）。変わっていたら消さずに止まって報告する。テストのプロセスが残っていたら止まって報告する。
2. 3 か所を直す（S-5 は 1 件足す。S-3・S-4 は根拠の列と見比べて過不足なし）（BOM・制御文字を確認）。E2E を組む。
3. `dotnet build` で E2E を組んだ後、テストのクラスごとに全件（クラスは `OrdTfScreenTests` の 1 つ）流す：`dotnet test WebForms_Sample.E2ETests.csproj --no-build --logger "trx;LogFileName=<ファイル名>" --results-directory <リポジトリの外の一時フォルダ>`（時間の上限で止めない。揺れは待ちを延ばさず、単独で流し直した結果を書く）。
4. 終わりに、同じ件数を確かめる。
5. `git diff` で、`[Basis]` の行だけが変わった（S-3・S-4 は 1 行ずつ置き換え、S-5 は置き換え 1 行と足した 1 行。+4/-3）ことを確かめる。コミットはしない。

## 5. 期待値の変更
既存のテストの行を変えるので、コミットに `Expectation-Change:` を付けて突き合わせ役に通す（期待は変わらず、根拠の表記だけを直す）。
S-5 には、テスト仕様の根拠の列にある `references/submit-guard.md の「確かめること」1・2` を足した（期待は変えていない）。
