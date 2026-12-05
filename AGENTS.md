# DocumentAsData 作業指示

## 今回の共通版

個人共通AGENTS 2026-12-06.1 と tdd-workflow 2026-12-06.2 を、それぞれ版が一致する場合に使う。未導入・版違い・版不明の場合は [共通指示](docs/ai-instructions/common-2026-12-06.1.md) または [TDD進行手順](docs/ai-instructions/tdd-2026-12-06.2/run.md) を使う。この節の版と参照先を、以下の旧い共通版・共通カバレッジ・工程指示より優先する。固有の制約は引き続き適用する。出典は codex-workflows のコミット cdb264819471f598b99677ee82bc6d3879ec6d61。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common.md#設計と依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-context/refactor.md#変更箇所のルール確認) を行う。
* 進行役は、委任の可否・統括による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-context/models.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 共通方針は [共通版の選び方](#今回の共通版) に従う。
* 新しいCodexチャットで作業ツリーを使う場合は、[作業ツリー付きチャットの共通指示](docs/ai-instructions/common.md#gitと作業ツリー) を確認する。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* 固有の仕様・制約は [DocumentAsDataの指示](docs/ai-instructions/document-as-data.md) を確認する。工程担当は担当範囲の節だけを読む。

## 共通版の選び方

サブエージェントの原則委任・継続利用は、導入済み共通AGENTSを使う場合も [開発環境とセキュリティ](docs/ai-instructions/common.md#開発環境とセキュリティ) の該当規則を適用する。

共通AGENTSの対応版は `2026-12-06.1`、TDDの対応版は `2026-12-06.2`。共通AGENTSとTDD参照版の出典は `codex-workflows` のコミット `cdb264819471f598b99677ee82bc6d3879ec6d61`。

共通AGENTSのファイル名固定の規則は `2026-12-03.4` の差分を適用する。出典は `codex-workflows` の `ebfa4f1ce4a90e863210f459b7fd599325672eb4`。導入済み共通AGENTSを使う場合も [指示の解釈](docs/ai-instructions/common.md#指示の解釈) の該当規則を適用する。

共通AGENTSの参照版の「テストの設計と準備」は、共通正本 `43b33d6d32ef1a2f02487a0cbd8176b891809608`（版 `2026-12-03.3`）に同期している。この節の規則は導入済みの共通AGENTSを使う場合にも優先して適用する。

個人共通AGENTSと `tdd-workflow` は、それぞれ入口に記載された版が一致する場合に使う。未導入・版違い・版不明の場合は、その用途を [同梱の共通指示](docs/ai-instructions/common.md) または [同梱のTDD手順](docs/ai-instructions/tdd-2026-12-06.2/run.md) で完結させる。私用の共通リポジトリへのアクセスは不要。

進行役は選んだ側の進行手順とモデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデルの指定、技術・製品の補足、IDE、作業管理先はこのプロジェクトの指示に従う。

## 仕様・判断と記録先

主担当は開始・再開時に、GitHubのポートフォリオ Project #1 で「対象リポジトリ」が `document-as-data` の項目と[開発資料の索引](ai-notes/README.md)を確認し、現在のGit状態と照合する。進捗、引き継ぎ、AI作業ファイルの整理には、本リポジトリの[作業記録ルール](docs/ai-instructions/common.md#仕様判断と再開記録)を使う。

| 内容 | 記録先 |
| --- | --- |
| 現在の製品仕様・利用例 | [機能リファレンス](docs/reference.md)と対応するテスト。[開発資料の索引](ai-notes/README.md#仕様とコードの対応)からたどる |
| 合意した製品要件・実装予定 | GitHub Projectの既存Issueまたは下書き。先の項目には目的と範囲を記し、着手が近づいたら同じ項目に合意した振る舞いと完了条件を加える |
| 技術の判断理由・不採用案 | [設計判断と理由](docs/design-decisions.md) |
| 未確定仕様・候補 | [開発資料の索引](ai-notes/README.md)から該当する調査へ。採否を決める調査がProjectにある場合はそこから参照し、具体化済みの保留仕様にはSkipテストを使う |
| 進捗・検証結果・レビュー待ち・次の着手点 | GitHub Projectの対象作業 |
| 再利用する調査・再現条件 | [開発資料の索引](ai-notes/README.md) |

IssueやProjectに記録する際は、開発者と合意した結果、現時点の観測、判断が必要な点を区別する。予定を移したら、移行先の内容・状態・参照を確認して、リポジトリ内の予定表の重複を整理する。公開先に記すのは公開できる要約と根拠に限る。

## 指示の更新

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
