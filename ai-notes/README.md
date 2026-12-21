# 開発の調査資料

ライブラリを使う方は[リポジトリのREADME](../README.md)から始めてください。この索引は、DocumentAsDataの仕様に対応する実装・テストと、再利用する調査結果を案内します。

## 仕様とコードの対応

| 機能 | 利用者向け仕様 | 実装 | 主なテスト |
| --- | --- | --- | --- |
| DOCXを開く・保存する・閉じる | [開く・保存する・閉じる](../docs/reference.md#開く保存する閉じる) | [Document.cs](../src/DocumentAsData/Document.cs) | [Documentのテスト](../tests/DocumentAsData.Tests/Documentのテスト.cs) |
| 名前付き項目とデータ型の読み書き | [コレクションと項目](../docs/reference.md#コレクションと項目)、[オブジェクトとの対応付け](../docs/reference.md#オブジェクトとの対応付け) | [DocumentItemScope.cs](../src/DocumentAsData/DocumentItemScope.cs)、[DocumentObjectMapper.cs](../src/DocumentAsData/DocumentObjectMapper.cs) | [Coreのテスト](../tests/DocumentAsData.Tests/) |
| 繰り返し明細 | [繰り返しセクション](../docs/reference.md#繰り返しセクション) | [RepeatingSection.cs](../src/DocumentAsData/RepeatingSection.cs) | [RepeatingSectionのテスト](../tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs)、[生成型の構造のテスト](../tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs) |
| C#の型生成とMSBuild連携 | [型付きコード生成](../docs/reference.md#型付きコード生成) | [DocumentWrapperGenerator.cs](../src/DocumentAsData.CodeGeneration/DocumentWrapperGenerator.cs)、[GenerateDocumentAsData.cs](../src/DocumentAsData.Build/GenerateDocumentAsData.cs) | [コード生成・MSBuild連携のテスト](../tests/DocumentAsData.CodeGeneration.Tests/) |

## 仕様・判断の状態と参照時の注意

以下は `1988065` の文書と、2026-12-19にGitHubの `main` で確認した `f3d49b7` の比較です。後続版の記述は `git show f3d49b7:<パス>` で確認できます。

| 内容 | 分類と根拠 |
| --- | --- |
| MSBuild生成ファイルの接尾辞 | **確定**：2026-11-28採用と理由が[設計判断](../docs/design-decisions.md)に記録されています。 |
| 明細型の同一内容の名前診断を1件にする | **確定**：`f3d49b7:docs/design-decisions.md` に2026-12-02採用、理由と判断への参照があります。ローカル版にはありません。 |
| 明細0件への置換 | **既存契約・設計理由**：`f3d49b7:docs/design-decisions.md` は変更前に例外とする理由、代替案、実装・テストのコミット `bf29792` を記録しています。決定日や承認者は記録から確認できません。 |
| 名称、項目概念の分離、名前付き構造、AI-DLCの位置付け、および却下案 | **根拠の確認が必要**：[設計判断](../docs/design-decisions.md)は理由と実装等への参照を残していますが、元の決定や却下の記録・承認を特定していません。現実装の存在だけで判断の成立を補いません。 |
| v0.1の対象、API、工程と未着手候補 | **初期案・履歴**：[初期設計案](../docs/design-v0.1.md)全体を現在の仕様や作業指示とせず、個別の確定根拠も未確認です。 |
| 繰り返し明細の対象外項目や将来案 | **検討中・未決**：[計画](repeating-sections-plan.md#設計上の選択と当初の対象範囲)の入れ子、任意構造、個別追加・削除、生成Dataの明細リスト等は当初の対象外であり、将来の採用・不採用を意味しません。`f3d49b7:ai-notes/repeating-sections-plan.md` もこれらに対応を決めた記録がないとしています。 |
| 置換失敗後の状態 | **未決と実装事実の区別**：後続版では、必要な書き込み先の不足は変更前に拒否しますが、その他の失敗のロールバック要否は未合意です。`f3d49b7:ai-notes/repeating-sections-plan.md` の RS-01 と `f3d49b7:docs/reference.md` の制約を参照してください。 |
| 調査時のテスト結果・不具合再現 | **観測・履歴**：[繰り返しの調査](repeating-sections-plan.md#精査で確認した残課題)と`1988065:ai-notes/current.md`は記録当時の結果です。未確認事項を含み、現在の保証や未修正の証拠ではありません。後者は `f3d49b7` では削除されています。 |

**後続版との差**：`f3d49b7:docs/reference.md` は公開済み0.5.0と.NET 11を説明し、自作データ型による通常項目と明細の一括置換、欠落許容の `Open`、書き込み先不足時の事前検査を記載しています。同版の繰り返し調査 RS-02・RS-05・RS-06 には、明細内の4種類の診断と不足検査、および通常項目の所属位置検査の後続対応がコミット付きで記録されています。ローカル版の未対応・未確認という記述を後続版にそのまま適用しないでください。Word上の表示・編集は同版でも未確認です。暫定採用と明示された判断は今回確認した資料には見当たりません。

## 置き場所の区別

## 再利用する調査

| 資料 | ここで確認できること |
| --- | --- |
| [リファクタリング調査](refactoring-review.md) | 指摘の根拠、再現条件、修正案を検討した経緯 |
| [繰り返しセクションの調査](repeating-sections-plan.md) | 明細のテストデータの由来、調査で確認した挙動、残る判断材料 |

実施が決まった作業と製品要件、各項目の状態はGitHub Projectの対応するIssueまたは下書きで確認してください。記録先と更新手順は[AGENTS.mdの「仕様・判断と記録先」](../AGENTS.md#仕様判断と記録先)にあります。技術的な判断と理由は[設計判断と理由](../docs/design-decisions.md)を参照してください。
