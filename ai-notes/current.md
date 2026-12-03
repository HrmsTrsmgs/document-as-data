# 既存不具合の再現条件

* **保存時の空白保持（[Issue #5](https://github.com/HrmsTrsmgs/document-as-data/issues/5)）**。単純MERGEFIELD・複合MERGEFIELD・文字列Content Controlを保存しても、前後に空白がある文字列に `xml:space="preserve"` が付かない。既存テストではnull条件演算子がアサーションまで短絡していた。属性が必ず評価されるアサーションでは、3件とも属性欠落で失敗した。
* **改行正規化（[Issue #6](https://github.com/HrmsTrsmgs/document-as-data/issues/6)）**。入力 `abc\n \n` に対し、1回目は `abc\r\n\r\n`、2回目は `abc\r\n` になる。
