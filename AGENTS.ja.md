# DocumentAsData 作業指示

共通指示と tdd-workflow はそれぞれ導入版が 2026-12-19.3 と 2026-12-19.1 (codex-workflows ff0ae294c9f66acf5e89189aee38b6981586fab6) なら以下の旧版指定に優先する。固有の制約・工程の停止条件と未導入時の手順は維持する。

Issueの発生元分類と未分類を含む検索には、共通指示 `2026-12-16.1`（`codex-workflows` の `c0468083fb1aa416a41f91fe6d98e0233b987372`）の該当規則を適用する。導入版にこの規則がなければ[同梱版](docs/ai-instructions/common.ja.md)を参照する。

## 今回の共通版

[共通版の選び方](#共通版の選び方) に従う。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common.ja.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.ja.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.ja.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common.ja.md#設計と依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.ja.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-context/refactor.ja.md#変更箇所のルール確認) を行う。
* 進行役は、委任の可否・TDD進行役による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-context/models.ja.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 共通方針は [共通版の選び方](#今回の共通版) に従う。
* 新しいCodexチャットで作業ツリーを使う場合は、[作業ツリー付きチャットの共通指示](docs/ai-instructions/common.ja.md#gitと作業ツリー) を確認する。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.ja.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.ja.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* TypeScript・Reactの開発では共通Skill `typescript-react-conventions` を使う。未導入時は[同梱の参照版](docs/ai-instructions/typescript-react-conventions/SKILL.ja.md)を読む。
* 固有の仕様・制約は [DocumentAsDataの指示](docs/ai-instructions/document-as-data.ja.md) を確認する。工程担当は担当範囲の節だけを読む。

## 共通版の選び方

共通AGENTSは `2026-12-04.4`、TDDは `2026-12-16.3` と個別に照合する。導入済み版が一致すればその版を使い、未導入・版違い・版不明なら、その用途は[同梱の共通指示](docs/ai-instructions/common.ja.md)または[同梱のTDD進行手順](docs/ai-instructions/tdd-context/run.ja.md)で完結させる。私用リポジトリへのアクセスは不要。TDDの出典は `codex-workflows` のコミット `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`。

根拠をたどるため、直前の配布元を記す。共通AGENTS `2026-12-04.3`・TDD `2026-12-04.1` は `codex-workflows` の `fa5afdf059d2ac74f0d17b7295334ab9f32dd745`。今回の日英版は、その後の共通側の未コミット改訂を反映して作成した。ファイル名固定の規則は `2026-12-03.4`（`ebfa4f1ce4a90e863210f459b7fd599325672eb4`）、テスト設計・準備は `2026-12-03.3`（`43b33d6d32ef1a2f02487a0cbd8176b891809608`）で同期した。同梱版の[指示の解釈](docs/ai-instructions/common.ja.md#指示の解釈)のファイル名規則と[テストの設計と準備](docs/ai-instructions/common.ja.md#テストの設計と準備)は、導入済み共通AGENTSを使う場合にも優先する。

進行役は選んだ側の進行手順・モデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデル指定、技術・製品の補足、IDE、作業管理先はプロジェクト指示を優先する。

## 仕様・判断と記録先

主担当は開始・再開時に、GitHubのポートフォリオ Project #1 で「対象リポジトリ」が `document-as-data` の項目と[開発資料の索引](ai-notes/README.md)を確認し、現在のGit状態と照合する。進捗、引き継ぎ、AI作業ファイルの整理には、本リポジトリの[作業記録ルール](docs/ai-instructions/common.ja.md#仕様判断と再開記録)を使う。

| 内容 | 記録先 |
| --- | --- |
| 現在の製品仕様・利用例 | [機能リファレンス](docs/reference.md)と対応するテスト。[開発資料の索引](ai-notes/README.md#仕様とコードの対応)からたどる |
| 合意した製品要件・実装予定 | GitHub Projectの既存Issueまたは下書き。先の項目には目的と範囲を記し、着手が近づいたら同じ項目に合意した振る舞いと完了条件を加える |
| 技術の判断理由・不採用案 | [設計判断と理由](docs/design-decisions.md) |
| 未確定仕様・候補 | [開発資料の索引](ai-notes/README.md)から該当する調査へ。採否を決める調査がProjectにある場合はそこから参照し、具体化済みの保留仕様にはSkipテストを使う |
| 進捗・検証結果・レビュー待ち・次の着手点 | GitHub Projectの対象作業 |
| 再利用する調査・再現条件 | [開発資料の索引](ai-notes/README.md) |

IssueやProjectに記録する際は、開発者と合意した結果、現時点の観測、判断が必要な点を区別する。予定を移したら、移行先の内容・状態・参照を確認して、リポジトリ内の予定表の重複を整理する。公開先に記すのは公開できる要約と根拠に限る。

## 本体の公開と利用側への導入

- 製品固有の利用手順・Skillの正本は本体リポジトリで版管理する。本体の改修・公開は本体の作業項目で追う。利用者向けに配布する手順・Skillは対応する製品版からたどれるようにし、[公開手順](docs/build-and-release.md)に従って、実際に公開した版と[その版の更新履歴](CHANGELOG.md)を照合する。
- 利用側は依存定義に採用版を記録し、その版向けに公開された利用手順やSkillがあれば参照する。利用側固有の設定・手順と導入・更新の作業項目は利用側で管理する。同梱する場合は元の公開版を記録し、更新時に固有の差分を保って利用側の代表例を検証する。
- 利用側で本体の修正が必要になったら、本体の該当IssueまたはProject項目と利用側の項目を関連付け、公開できる参照先だけを公開項目に載せる。本体の公開と利用側への導入は、それぞれの完了条件を確かめてから完了とする。

## 指示の更新

AI向け指示と規約は同じ場所の `*.ja.md` を日本語正本、従来の名前を通常の作業で読む英語版とする。方針変更は日本語で決め、対応する英訳と参照を同じ差分で照合する。翻訳だけの修正では正本の意味を維持する。

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
