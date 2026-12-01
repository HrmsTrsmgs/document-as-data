# 再開に必要な補足

* **保存時の空白保持（[Issue #5](https://github.com/HrmsTrsmgs/document-as-data/issues/5)）**。単純MERGEFIELD・複合MERGEFIELD・文字列Content Controlを保存しても、前後に空白がある文字列に `xml:space="preserve"` が付かない。既存テストではnull条件演算子がアサーションまで短絡していた。`codex/xml-space-preservation` のローカル作業ツリーに修正したアサーションがあり、3件とも属性欠落で失敗を確認済み。
* **改行正規化（[Issue #6](https://github.com/HrmsTrsmgs/document-as-data/issues/6)）**。入力 `abc\n \n` に対し、1回目は `abc\r\n\r\n`、2回目は `abc\r\n` になる。
* **リリース前の確認条件**。SpreadsheetAsDataとの足並みを確認するまで公開を保留する。
