# 開発の調査資料

DocumentAsDataで再利用する調査結果と検討中の項目の索引です。進捗と再開地点はGitHub Projectの対象作業を参照してください。

ライブラリを使う方は、[リポジトリのREADME](../README.md)から始めてください。

| 資料 | ここで確認できること |
| --- | --- |
| [既存不具合の再現条件](current.md) | 保存時の空白保持と改行正規化の確認条件 |
| [リファクタリング調査](refactoring-review.md) | 全体レビューの根拠、未確認事項、対応状況 |
| [繰り返しセクションの計画](repeating-sections-plan.md) | 繰り返し明細の作業計画と検討事項 |

## 置き場所の区別

* 利用方法・制約・長く参照する設計判断は `docs/`。判断と理由は [design-decisions.md](../docs/design-decisions.md)、仕様は[機能リファレンス](../docs/reference.md)とテストへ反映します。
* AIへの指示は [AGENTS.md](../AGENTS.md) と `docs/ai-instructions/`。この場所の調査メモを共通規則へ昇格させません。
* この場所には、再利用する調査の根拠の要約と参照先を残します。AI作業ファイルの保管先は[作業記録ルール](../docs/ai-instructions/common-guidance.md#仕様判断と再開記録)に記載しています。

## 整理の手順

追加・更新・再開・中断時の整理は、[AGENTS.mdの「仕様・判断と記録先」](../AGENTS.md#仕様判断と記録先)に従います。このREADMEは記録先の案内とし、手順を重複管理しません。
