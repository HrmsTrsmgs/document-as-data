# 現在の作業状態

確認日：2026-11-29。

## 停止位置

* `codex/prune-unneeded-edge-cases`、基準 `1a600da`。日付書式の削除は撤回し、実装・テスト6件・固定DOCX・公開文書を基準版に戻した。[判断の理由](refactoring-review.md#実用性の再点検2026-11-28)
* 明細IDの採番整理はレビュー済み。空きIDを小さい順に選び、通常のDOCXと既存IDが整数の上下限を含むDOCXをそれぞれ2明細から4明細へ増やし、保存後の既存IDの保持と一意性を検証する。具体的な採番値と順序は固定しない。PRと取り込みの状況は[GitHub Project](https://github.com/users/HrmsTrsmgs/projects/1)の作業項目を参照。リリースはSpreadsheetAsDataとの足並みを確認するまで保留。

## 検証

* 回帰テスト復元後の本体Release非増分ビルドは警告・エラー0。書式検査に成功し、SARIFの未抑制診断は0。上下限ケースを含む本体323件成功、失敗・Skip 0。コード生成・MSBuild連携は直前の同じ製品コードで321件成功。今回の変更は本体テストと記録のみのため、コード生成・MSBuild連携は再実行していない。
* 同一の採番実装を前回のRelease本体テストで計測し、`InsertCopiesAfter` のシーケンスポイント10/10、分岐8/8に到達した。別の検証では整数の両端を持つ旧文書と、さらにID 1が使用済みの文書を2明細から4明細へ増やした。両方でOffice 2013の検証エラー0、既存IDと明細の値・順序を保持し、保存後のIDは9個すべて一意だった。計測と確認用プログラムはローカルの `artifacts/edge-coverage/` にある。

## 別作業

* **保存時の空白保持**：単純MERGEFIELD・複合MERGEFIELD・文字列Content Controlで、前後に空白がある文字列を保存しても `xml:space="preserve"` が付かない。既存テストはnull条件演算子がアサーションまで短絡していた。ユーザー判断で切り分け、同じ基準の `codex/xml-space-preservation` にアサーション3か所の未コミット差分を残した。3件とも属性がnullのため失敗することを再現済み。再開時はこのRedから。
* **改行正規化スクリプト**：サンプル入力 `abc\n \n` に対し1回目は `abc\r\n\r\n`、2回目は `abc\r\n`。末尾の空白行の扱いは別作業で検討する。
* B07のフォント修正はWord実機確認まで保留。これまでの指摘と性能候補は[レビュー記録](refactoring-review.md)、完了した繰り返し対応は[計画](repeating-sections-plan.md)を参照。
