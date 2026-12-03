# 開発の調査資料

ライブラリを使う方は[リポジトリのREADME](../README.md)から始めてください。この索引は、DocumentAsDataの仕様に対応する実装・テストと、再利用する調査結果を案内します。

## 仕様とコードの対応

| 機能 | 利用者向け仕様 | 実装 | 主なテスト |
| --- | --- | --- | --- |
| DOCXを開く・保存する・閉じる | [開く・保存する・閉じる](../docs/reference.md#開く保存する閉じる) | [Document.cs](../src/DocumentAsData/Document.cs) | [Documentのテスト](../tests/DocumentAsData.Tests/Documentのテスト.cs) |
| 名前付き項目とデータ型の読み書き | [コレクションと項目](../docs/reference.md#コレクションと項目)、[オブジェクトとの対応付け](../docs/reference.md#オブジェクトとの対応付け) | [DocumentItemScope.cs](../src/DocumentAsData/DocumentItemScope.cs)、[DocumentObjectMapper.cs](../src/DocumentAsData/DocumentObjectMapper.cs) | [Coreのテスト](../tests/DocumentAsData.Tests/) |
| 繰り返し明細 | [繰り返しセクション](../docs/reference.md#繰り返しセクション) | [RepeatingSection.cs](../src/DocumentAsData/RepeatingSection.cs) | [RepeatingSectionのテスト](../tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs)、[生成型の構造のテスト](../tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs) |
| C#の型生成とMSBuild連携 | [型付きコード生成](../docs/reference.md#型付きコード生成) | [DocumentWrapperGenerator.cs](../src/DocumentAsData.CodeGeneration/DocumentWrapperGenerator.cs)、[GenerateDocumentAsData.cs](../src/DocumentAsData.Build/GenerateDocumentAsData.cs) | [コード生成・MSBuild連携のテスト](../tests/DocumentAsData.CodeGeneration.Tests/) |

## 再利用する調査

| 資料 | ここで確認できること |
| --- | --- |
| [リファクタリング調査](refactoring-review.md) | 指摘の根拠、再現条件、修正案を検討した経緯 |
| [繰り返しセクションの調査](repeating-sections-plan.md) | 明細のテストデータの由来、調査で確認した挙動、残る判断材料 |

実施が決まった作業と製品要件、各項目の状態はGitHub Projectの対応するIssueまたは下書きで確認してください。記録先と更新手順は[AGENTS.mdの「仕様・判断と記録先」](../AGENTS.md#仕様判断と記録先)にあります。技術的な判断と理由は[設計判断と理由](../docs/design-decisions.md)を参照してください。
