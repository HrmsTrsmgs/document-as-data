# レビュー指摘と対応状況

## 全行レビュー（2026-12-02）

対象は `codex/refactor` の `4297f197654cc50795a0759984a82d7eca9a3344`。本文中の行番号はこの版に対応する。先に対処したいのは、空白保持の検証が実行されない3か所、生成名の衝突、正常に開けるチェックボックスへの書き込み失敗。テストの整理は、コピーと後始末が本文を占めている `CheckBox.Tag` の1ケースから独立して始められる。

製品C# 36ファイル（4,194行）、テスト・補助C# 30ファイル（12,479行）、PowerShell・MSBuild・CI・ソリューション等20ファイル（855行）、計86ファイル・17,528行を先頭から末尾まで確認した。生成テンプレート内のC#、テストが生成するプロジェクト・スクリプトも含む。`.gitattributes`・`.gitignore`・梱包用プレースホルダーは別途確認した。固定DOCX 165個はSHA-256の一致が0組。内容は指摘に関係する文書を開いて確認した。人間向け文書と旧レビュー記録は、該当する契約・判断を照合した。

### 実測で確認した動作と、テストが見逃す条件

**1. 保存時の空白保持を3件のテストが見逃す。** `text.Space?.Value.Should().Be(...)` は `Space` がないと `Should()` まで短絡する。現行版で `" 変更後 "` を設定して保存し、単純MERGEFIELD・複合MERGEFIELD・文字列Content Controlのすべてで、該当する `w:t` に `xml:space` がないことを直接確認した。テストを `(text.Space?.Value).Should().Be(SpaceProcessingModeValues.Preserve)` など、属性欠落で必ず失敗する形にする。そのRedに対して、3経路が使う `WordTextValue.CreateElement` の通常文字列生成で必要な `Space` を付ける。タブ・改行専用要素、属性そのものの検証、再読込による値の検証はそれぞれ残す。既存の [Issue #5](https://github.com/HrmsTrsmgs/document-as-data/issues/5) と同じ問題。[MergeFieldのテスト.cs 490行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L490)・[MergeFieldのテスト.cs 522行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L522)・[TextContentControlのテスト.cs 455行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L455)・[WordTextValue.cs 51行](../CSharp/src/DocumentAsData/WordTextValue.cs#L51)

**2. 状態要素を省略したチェックボックスをオンにできない。** 既存の固定文書「チェック状態要素を省略したチェックボックス」を `Open(..., true)` で開くと `Agreement.IsChecked` は `false`。同じ項目に `true` を代入すると `CheckedValue` が `InvalidOperationException` を投げた。公開プロパティは状態を取得・設定する契約で、省略形は読み取りテストでも有効な入力として扱っている。setterで必要になった時に `w14:checked` を正しい要素順で用意し、オン・保存・再読込の状態、表示記号、Office 2010での妥当性を検証する。旧B05で未確認だったsetterの再現。[CheckBox.cs 39行](../CSharp/src/DocumentAsData/CheckBox.cs#L39)・[CheckBox.cs 66行](../CSharp/src/DocumentAsData/CheckBox.cs#L66)・[CheckBoxのテスト.cs 86行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L86)

**3. セクションの明細型と通常プロパティの同名を生成前に検出できない。** セクション `Lines`、本文の文字列項目 `LinesData` の固定入力を現行の生成器に渡した。診断0件、生成ソースのコンパイルは `CS0102` 1件。文書型直下のメンバー名を比較する箇所が、相手をセクション由来のプロパティに限定している。通常プロパティも同じ比較に含め、診断に両方の元名を出す。異なる名前へのマッピングで診断が消えてコンパイルできること、既存のセクション間の診断を二重に出さないことが対照例。[GeneratedNameDiagnostics.cs 69行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L69)・[GeneratedNameDiagnostics.cs 101行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L101)・[DocumentWrapperComponents.cs 144行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L144)・[コード生成診断のテスト.cs 515行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L515)

**4. DatePickerのTagの `&` が生成XMLコメントを壊す。** Tagが `A&B` の文書を現行版で生成した。生成器の名前診断0件、XMLコメント診断を有効にしたRoslynで `CS1570` が文書型とデータ型の各1件。両方で `EscapeLineFeed()` だけを呼ぶ。入力名をXML本文へ出す箇所を、既存の `EscapeXmlCommentText()` を使う方式にそろえる。MERGEFIELDの317行、セクションの142・148行、CheckBoxの266・367行、文書名の60・193行も同じ出力先を持つ。まず再現した2か所をRedで固定し、ほかは実際に受け付ける入力ごとに差を検証する。`SummaryText()` で表示名、`DocumentationMode.Diagnose` で構文、生成プロパティで元Tagへの到達をそれぞれ確認する。実行時検索用の `StringLiteral` と表示用 `DocumentItem.QuoteName` は別の契約を持つ。[DocumentWrapperComponents.cs 287行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L287)・[DocumentWrapperComponents.cs 345行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L345)・[DocumentWrapperComponents.cs 440行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L440)・[コード生成コメントのテスト.cs 303行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成コメントのテスト.cs#L303)

**5. 末尾が空白だけの行だと正規化が1回で完了しない。** 現行スクリプトで入力 `abc\n \n` を2回正規化した結果は、1回目 `abc\r\n\r\n`、2回目 `abc\r\n`。末尾の空行を捨てた後で各行の空白を取り除くため、最初の処理で新たな末尾空行ができる。各行を整えてから末尾空行を落とし、指定パスの正規化直後に `-Check` が通ることと、2回目の出力バイトが同じことを検証する。内部空行・空ファイル・BOM規則も保つ。既存の [Issue #6](https://github.com/HrmsTrsmgs/document-as-data/issues/6)。[Normalize-ChangedTextFiles.ps1 109行](../scripts/Normalize-ChangedTextFiles.ps1#L109)・[Normalize-ChangedTextFiles.Tests.ps1 39行](../scripts/tests/Normalize-ChangedTextFiles.Tests.ps1#L39)

**6. DTOへの日時の対応付けでオフセット消失を検出できない。** `Documentのテスト` の993行は `+09:00` を書いて `Be`、1406行は保存後にDTOを `BeEquivalentTo` で検証する。使用中のAwesomeAssertionsに同一瞬間の `+00:00` と `+09:00` を渡すと、両方式とも成功した。日時と時差を扱うこの2件では結果を一度取得し、瞬間と `Offset` の両方を明示する。実装で時差が消えたという観測ではなく、比較の強さを確認した指摘。`DatePickerのテスト` と生成プロパティにはすでに適切な例がある。[Documentのテスト.cs 1013行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1013)・[Documentのテスト.cs 1421行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1421)・[DatePickerのテスト.cs 116行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L116)・[コード生成名前付き項目のテスト.cs 1238行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L1238)

**7. 各明細からチェック状態を読むテストは、先頭を2回読んでも成功する。** `repeatingKinds.docx` の2行は実際に `true, true`。期待値も同じで、行の取り違えを識別できない。既存の `repeatingOutsideCheckBox.docx` の `Items` は `false, true` であることを実行確認した。その生成型で `Items.Select(…Agreement)` を読み、独立に決めた順序 `false, true` を期待する。4種類入りの文書を使う必要があれば、テストごとの文書で片方だけをCoreの公開操作で設定する。共有の固定DOCXを書き換えると、両方がオンであることに依存する別テストも変わる。[コード生成名前付き項目のテスト.cs 533行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L533)・[RepeatingSectionItemのテスト.cs 76行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionItemのテスト.cs#L76)

**8. 梱包成功と3成果物の作成を同じとみなしている。** 「三パッケージを作成できます」の検証はプロセスの終了コードだけ。対象リストから1プロジェクトが抜けても残りのpackが成功すれば通る。要件どおりなら、この実行の出力にCore・CodeGeneration・Buildの3つがあることをテスト側の期待値で確認する。146行の4パッケージ検査は統合版も含む別の設定。テスト準備側の梱包リストをそのまま期待値に流用しない。[MSBuild連携タスクのテスト.cs 181行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L181)・[MSBuild連携タスクのテスト.cs 146行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L146)・[MSBuild連携テストプロジェクト.cs 78行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L78)

**9. 明細の不足検査・名前診断について利用者向けの説明が古い。** 現行の生成コードは最初の明細の4種類を基準に各明細を検査する。2件目だけのMERGEFIELD・CheckBox・DatePicker不足、2種類の文字列項目の相互代用、通常項目と明細の所属の区別には有効なテストがある。名前診断にも明細内の異種項目の衝突テストがある。機能リファレンス420–421行をこの保証に合わせ、計画のRS-02・05・06には当時の観測と解決コミットを区別して追記する。すべての生成名衝突を検出するとの記述は指摘3と矛盾する。生成する検査メソッドの説明88行も4種類に合わせる。[機能リファレンス](../docs/reference.md#L420)・[計画のRS-02](repeating-sections-plan.md#L105)・[計画のRS-05・06](repeating-sections-plan.md#L138)・[DocumentWrapperComponents.Validation.cs 88行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L88)・[コード生成型構造のテスト.cs 149行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L149)・[コード生成型構造のテスト.cs 215行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L215)・[コード生成診断のテスト.cs 325行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L325)

**10. 固定文書・テストコメントが現物と一致していない。** 生成テストの `統合.docx` は `空の文書.docx` へのリンクで、開いた文書には4種類の項目もセクションも0件。「複数種類の名前付き項目」の説明を基本の空テンプレートに合わせる。日本語ファイル名からの型名を検査する用途があるのでリンク名は意味を持つ。別に、名前付き項目テスト836–837行の「現状は…生の改行」は現在の `StringLiteral()` とCRの成功テストに反する。診断テスト649–654行などの「残りのレビュー用メモ」も、現在のテストが区別する条件だけを説明する文にする。[DocumentAsData.CodeGeneration.Tests.csproj 60行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/DocumentAsData.CodeGeneration.Tests.csproj#L60)・[コード生成型構造のテスト.cs 17行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L17)・[コード生成統合のテスト.cs 12行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成統合のテスト.cs#L12)・[コード生成名前付き項目のテスト.cs 834行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L834)・[コード生成診断のテスト.cs 649行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L649)

### テスト本文から移す準備と、本文に残す仕様

**11. 読むだけのテストがファイルの作成から削除まで引き受けている。** `CheckBox.Tag` はコピー、削除予約、`Open` の3行の後にようやく検証が1行ある。同じ未チェック文書が前提のケースだけで、テストごとに作る `Document` をreadonlyフィールドで開き、テストクラスの `IDisposable.Dispose()` で破棄する。異なる文書を使うケースには、その文書を引数にする小さな準備を使う。テスト本文は下のように読みたい仕様から始められる。同じ読み取り専用の固定ファイルを使っても、編集中の `Document` はケースごとに独立させる。[CheckBoxのテスト.cs 38行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L38)・[TestDocument.cs 38行](../CSharp/tests/DocumentAsData.Tests/TestDocuments/TestDocument.cs#L38)

```csharp
// 未チェック文書を使うテスト群で、各テストの開始時に専用の文書を開く。
readonly Document document = Document.Open(CheckBoxContentControlPath, validate: true);

// Tagのテスト本文
document.CheckBoxes.Single().Tag.Should().Be("Agreement");
```

| 同じ整理を適用できる場所（テストメソッドの開始行） | 本文に残す差 |
| --- | --- |
| [CheckBoxのテスト.cs 26行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L26) 26・38・50・63・133・189 | 所属先の同一性、Tag、表示書式、チェック有無、切替順、連結時の例外。63行はオン・オフの別文書 |
| [DatePickerのテスト.cs 28行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L28) 28・40・52・65・99・124・148・163 | 元の日時、`+09:00`、未入力、連結の有無。各テストの検証フラグも維持 |
| [MergeFieldのテスト.cs 36行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L36) 36・47・58・116・127・140・153・229・325 | 単純・複合・分割命令の入力と、空文字からの再設定順 |
| [TextContentControlのテスト.cs 33行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L33) 33・44・55・77・91・116・130・143・159・233・246・258・270・359・374・393 | Tag欠落、段落、連結、プレースホルダー、LFとタブ、再代入。異常文書の検証指定を変えない |
| [Documentのテスト.cs 294行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L294) 294・308・322・390・404・418、608・625・718・735・756・781・795・884・905・923・942・957・975・993・1027・1053・1087・1105 | `Open` 自体が対象なら呼び出しと `validate` は本文に置く。対応付けならDTOの型・属性・値・期待例外を置く。元ファイル保存を検査する1141・1277・1799行などには専用コピーが必要 |

**12. 一時ファイルの割当と削除の持ち主をそろえる。** Coreでは `TestDocument` が裸のパスを返し、呼び出し側が `TemporaryFile` か `try/finally` を選ぶ。`CheckBox` の65–80行は2個目の準備失敗が最初のコピーの後始末より前、`Document` の65・95・1262行は本文の成功経路で削除する。1539行は保存先の削除に失敗すると `finally` の対象は元ファイルだけ。パスを割り当てた時点からテストごとに所有し、後始末を登録する。束縛のテストでは `Close`／`Dispose` と削除の順序を本文に残す。特に `File.Delete` はファイルがなくても成功するため「保存後に開放」のケースでは保存先の存在を先に確認する。コード生成テストにはすでに所有者がある。[TestDocument.cs 30行](../CSharp/tests/DocumentAsData.Tests/TestDocuments/TestDocument.cs#L30)・[TemporaryFile.cs 7行](../CSharp/tests/DocumentAsData.Tests/テスト補助/TemporaryFile.cs#L7)・[TemporaryDocumentFiles.cs 17行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/TemporaryDocumentFiles.cs#L17)・[Documentのテスト.cs 1539行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1539)

**13. 保存結果を観測するまでのI/Oを共通化する。** MERGEFIELDの166・199・260・294行と340–789行、文字列Content Controlの177・206・284–358・410–602行、CheckBoxの150・203行に、保存先作成、`SaveAs`、破棄、読み直し、削除の繰り返しがある。保存形式を検査するケースには「保存したパッケージを開く」準備を、公開値の往復を検査するケースには `Document` で読み直す準備を使う。保存先とストリームは両方とも適切に破棄できる形にする。本文には設定する値と、対象の `Dirty`／`FieldLock`、`xml:space`、`w:br`／`w:tab`、境界runと隣接本文などを残す。単純と複合の両方を通す。[MergeFieldのテスト.cs 166行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L166)・[MergeFieldのテスト.cs 669行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L669)・[TextContentControlのテスト.cs 467行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L467)・[CheckBoxのテスト.cs 203行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L203)

**14. 入力が有効であることの証明を、状態の読み書きから外す。** `CheckBox` の86・103・150行でOffice 2010検証を反復し、`DatePicker` の182行ではOffice 2007検証・日時なし・案内文ありの確認が日時代入の前に12行ある。「状態要素省略の有効な文書」「案内を表示する未入力日付」の準備へ移す。`Document.Open(..., true)` はOffice 2013検証なので、追加の旧版検証も保持する。保存後の日時・時差、表示文字、案内状態解除は観測側に残す。228行はアサーションを対象の要素列に直接つなぎ、`NotContain` に同じ条件を渡すと残存要素が失敗時に見える。[CheckBoxのテスト.cs 90行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L90)・[DatePickerのテスト.cs 192行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L192)・[DatePickerのテスト.cs 223行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L223)・[Document.cs 142行](../CSharp/src/DocumentAsData/Document.cs#L142)

**15. 日付書式のテストでは書式・日時・期待文字列を並べる。** 239–900行では既存の `ReadSavedDisplayText` が保存を引き受けているが、多くの本文に `Path.Combine("TestData", …)` と同じ生成経緯が残る。固定文書のファイル名からの解決を補助側に移し、すでにパスである入力も一度だけ解決する。557・571行の `ddddd`／`DDDDD`、585・599行の6文字、647・660行の年記号のように同じ仕様を通る組は書式が読めるTheoryの行にする。言語の優先順、引用・エスケープ、Word実機で差が確認された各入力と期待値は個別にたどれる形で維持する。[DatePickerのテスト.cs 239行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L239)・[DatePickerのテスト.cs 557行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L557)・[DatePickerのテスト.cs 908行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L908)・[Wordとの互換性の確認記録](../docs/date-format-compatibility.md)

**16. コレクションの共通契約と種類の選別を読み分けられるようにする。** CheckBoxCollectionとDatePickerCollectionの26・35・44・54・65・76行は同じ6契約を、型・Tag・文書だけ変えて記述する。共通基底の名前検索、未検出、重複、同一インスタンスを検査する準備を一か所にし、各公開コレクションの種類・固定文書・期待Tagが読めるケースを残す。文字列コレクションの149・161・173・185・197・244・255・279・290・301・312行は除外されて空になる同一結果を入力別のTheoryにできる。209・266行は**子は列挙される**ことが期待値なので個別に残す。MERGEFIELDの命令解析と順序は別の契約。[ContentControlCollection.cs 66行](../CSharp/src/DocumentAsData/ContentControlCollection.cs#L66)・[CheckBoxCollectionのテスト.cs 26行](../CSharp/tests/DocumentAsData.Tests/タグ付きContentControlコレクションのテスト.cs#L26)・[DatePickerCollectionのテスト.cs 26行](../CSharp/tests/DocumentAsData.Tests/タグ付きContentControlコレクションのテスト.cs#L26)・[ContentControlCollectionのテスト.cs 149行](../CSharp/tests/DocumentAsData.Tests/ContentControlCollectionのテスト.cs#L149)・[MergeFieldCollectionのテスト.cs 129行](../CSharp/tests/DocumentAsData.Tests/MergeFieldCollectionのテスト.cs#L129)

**17. プロセスの作業ディレクトリを変更するテストだけを隔離する。** `Documentのテスト` のクラス全体が `DisableParallelization = true` のコレクションに属するが、実際に `Environment.CurrentDirectory` を書き換えるのは1141行の1ケース。これを専用クラスに置き、同じ非並列コレクションで他クラスとの同時実行を防ぐ。残りは公開責務（開閉と保存、DTOの対応付け）ごとに準備の置き場を決める。667・832行は同じstaticプロパティを書き換えるので別々に並行実行させない。時間短縮は未計測。[Documentのテスト.cs 10行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L10)・[Documentのテスト.cs 1141行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1141)・[CurrentDirectoryCollection.cs 1行](../CSharp/tests/DocumentAsData.Tests/TestDocuments/CurrentDirectoryCollection.cs#L1)・[Documentのテスト.cs 832行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L832)

**18. ストリーム入力・保存のテスト本文に残す操作をそろえる。** DTOごとの往復（1314・1374・1390・1406行）は入力文書からストリームを用意し、出力の先頭へ戻して検証付きで再度開く手順が同じ。呼び出し側の `Replace`・`SaveAs`・読めた値が並ぶよう準備を切り出す。既存の `CreateMemoryStream` は拡張可能なストリームを作る。固定長・非シーク・読み取り専用・先頭以外から読むケースはそれぞれの能力と位置が入力仕様なので、この補助で置換しない。1331行の事前長・開始位置・保存後の末尾、1426行の所有権の観測も本文に残す。[Documentのテスト.cs 1314行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1314)・[Documentのテスト.cs 1331行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1331)・[Documentのテスト.cs 1426行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1426)・[TestDocument.cs 48行](../CSharp/tests/DocumentAsData.Tests/TestDocuments/TestDocument.cs#L48)

**19. 繰り返し明細の準備を明細の仕様の近くに置く。** `RepeatingSectionItem` の62・76・116行は4種類入りの同一文書から毎回 `Items` を取得する。各テスト専用の文書とセクションをそのグループで用意し、「何番目のどのTagを書き換え、どの行にどの値が残るか」は本文に残す。`RepeatingSection` の227・260行は保存・巻き戻し・SDKで読み直す手順を共有できる。保存前IDの採取、IDの増分・包含・非null・一意性の検証、表行・太字・後書きは観測する仕様そのもの。製品側の採番ロジックから期待値を作らない。[RepeatingSectionItemのテスト.cs 62行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionItemのテスト.cs#L62)・[RepeatingSectionのテスト.cs 227行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L227)・[RepeatingSectionのテスト.cs 260行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L260)

**20. 生成型を開く準備を既存の補助に戻す。** `OpenGeneratedDocument` がすでに「生成元をコンパイルし、その型で同じ文書を開く」を表す。名前付き項目テストの628–850・981・1100・1183行、名前設定テスト254–486行は、さらに辞書を渡すためだけにその過程を書き直している。既存補助に設定を渡せるようにし、実際の利用があるテスト間で共有する。コメント・型構造・名前設定の各クラスに重複する同じ固定文書のパスも、各テストに文書の意味が伝わる名前で補助にまとめる。255・433・450・469・485・584・606・878・900・937・959・1026・1048行は**生成元と開く文書が異なる**。この2つを呼び出しで明示する形にする。`dynamic` による公開プロパティの操作、辞書のキー、元の種類が優先される期待値は本文に残す。[コード生成名前付き項目のテスト.cs 63行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L63)・[コード生成名前付き項目のテスト.cs 433行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L433)・[コード生成名前付き項目のテスト.cs 628行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L628)・[コード生成名前設定のテスト.cs 254行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L254)

**21. 重複を拒否するReplaceテストの入力作成をまとめる。** 名前付き項目テスト92・134・176・218行では、同じアセンブリからの文書型取得・`Open`・Data型取得・`Activator.CreateInstance`・null確認が繰り返される。1回のコンパイルから文書と新しい生成Dataを用意する準備にまとめる。生成型は同名でも別アセンブリなら互換ではない。`Read()` 自体が重複で例外になるので準備に使えない。本文には型ごとの代入、`Replace` と期待例外を残す。73・116・158・200行のRead側も、4入力と例外を読み取れる範囲で準備を共有できる。[コード生成名前付き項目のテスト.cs 92行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L92)・[コード生成名前付き項目のテスト.cs 176行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L176)・[コード生成名前付き項目のテスト.cs 218行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L218)

**22. 型付きOpenのテストでは生成を前提、Openと失敗理由を主題にする。** 型構造テスト44–291・528–753・806–851行で「生成→コンパイル→型取得」と反射の呼び出しが反復する。生成済み型の準備を切り出し、同じ不足契約のケースは生成元・実入力・不足位置を表にする。実際に例外を起こす `Open` は検証ラムダ内に置き、例外型を検証するケースとメッセージに全元名が載るケースの期待値を保つ。553・834行は失敗後のファイル・借用Streamの所有権が別の主題。404・429・453・478行の宣言検査ではメソッド探索のみを共用し、引数型・戻り型・非ジェネリックの期待値を本体に残す。[コード生成型構造のテスト.cs 44行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L44)・[コード生成型構造のテスト.cs 404行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L404)・[コード生成型構造のテスト.cs 553行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L553)・[コード生成型構造のテスト.cs 834行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L834)

**23. コメントの構文検査とアクセサーの実行を分ける。** 「正しいXMLコメント」の43行はソースの生成、コンパイル、動的getter、状態の検証、XML診断と2宣言のsummary検証を一度に行う。XML診断と元Tagを保持した文書型・データ型両方の説明はコメントテストに残し、`R&D` でのアクセサー実行は名前付き項目のテストへ移す。`GeneratedSourceAssertions` は自らAssertせず宣言を探索するので役割に合う名前にする。`GeneratedCodeInspection` の生成・診断・コンパイルの3つは単純転送。実際のテスト準備には指摘20の複合操作を提供し、生成APIそのものを調べるテストは直接呼べるようにする。[コード生成コメントのテスト.cs 43行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成コメントのテスト.cs#L43)・[GeneratedSourceAssertions.cs 9行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceAssertions.cs#L9)・[GeneratedCodeInspection.cs 22行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedCodeInspection.cs#L22)・[GeneratedSourceCompiler.cs 19行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceCompiler.cs#L19)

**24. 同じ規則のテストデータを表にし、独立した期待値を保つ。** 予約名の衝突は診断テスト79–276行でほぼ同じ呼び出しを14回繰り返す。生成元・元名・予約名を各ケースに示し、期待診断をテスト側で構成する。明細内で許可される `Read` と、診断の元名順まで指定する390行は別契約。識別子の249・260・271行はASCII閉じ括弧 `)`・`]`・`}` を同じTheoryにできる。名前設定41行で同じ辞書代入を診断と生成に2回書く箇所は同じ設定処理を渡す。文字種、ソース順、生成・実行が必要な各入力を削らない。[コード生成診断のテスト.cs 79行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L79)・[コード生成診断のテスト.cs 390行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L390)・[CSharp識別子生成のテスト.cs 249行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/CSharpIdentifierのテスト.cs#L249)・[コード生成名前設定のテスト.cs 41行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L41)

**25. MSBuildテストには検証対象のビルドだけを前面に出す。** 249・283・331行は、文書配置→`PackProjectReferences`→通常ビルド→成功確認までが同じ前提。通常ビルド済みのプロジェクトを用意する補助で、準備失敗時の出力を残す。249行の非DOCXへの置換、283行の生成対象解除、331行の `Clean` は本文に残す。69・471行の `.csproj` 読込・ノード選択・保存も一時プロジェクト側の操作にする。`PrivateAssets="all"` とCoreの明示参照、存在しないタスクDLLという条件は呼び出しから分かるようにする。テストごとのプロジェクト・復元先・生成済みファイルを共有しない。[MSBuild連携タスクのテスト.cs 69行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L69)・[MSBuild連携タスクのテスト.cs 249行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L249)・[MSBuild連携タスクのテスト.cs 283行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L283)・[MSBuild連携タスクのテスト.cs 331行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L331)・[MSBuild連携タスクのテスト.cs 471行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L471)

**26. 一時プロジェクトの作成とPowerShell実行は別の責務。** テストプロジェクト補助1ファイルに、文書・プロジェクト配置、直接タスクの記録エンジン、プロセスの出力回収・終了期限が同居する。すでに別の型になっている実行結果／実行処理、記録エンジンを役割のファイルへ移す。29行のタイムアウトテストはSDK選択設定をコピーするMSBuildプロジェクトを必要としない。一時ディレクトリと待機スクリプトだけを用意し、期限と標準出力・標準エラーの検証は本文に残す。パッケージ準備の108–140行では `build`・`run`・`buildTarget` 等の組合せを複数の関数が解釈する。現在の3用途（項目評価・ビルド・利用コード実行）の入口を呼び出し箇所に合わせ、通常・デザイン時・共用ライブラリの入力は明示する。リリース確認がメソッド名で選ぶテストは移動時にも選択を検証する。[MSBuild連携テストプロジェクト.cs 108行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L108)・[MSBuild連携テストプロジェクト.cs 688行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L688)・[MSBuild連携テストプロジェクト.cs 761行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L761)・[MSBuild連携タスクのテスト.cs 29行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L29)・[Prepare-Release.Tests.ps1 41行](../CSharp/tests/scripts/Prepare-Release.Tests.ps1#L41)

**27. 梱包の準備に製品版数を直書きしない。** テスト69行の明示Core参照、99・124行のパッケージ選択は、0.4.0という数値がケースの目的に関係しない。準備時は、すでに補助が読んでいるローカルnupkgのID・Versionを使って、対応するパッケージを厳密に1件選ぶ。146行の配布内容テストは期待するファイル名と識別情報の検査なので、準備と期待の情報源を分ける。`Directory.GetFiles` で同じ出力を2度列挙する154・160行は、一度取得した成果物を件数・名前・中身の検証に使える。[MSBuild連携タスクのテスト.cs 79行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L79)・[MSBuild連携タスクのテスト.cs 109行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L109)・[MSBuild連携タスクのテスト.cs 133行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L133)・[MSBuild連携タスクのテスト.cs 154行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L154)・[MSBuild連携テストプロジェクト.cs 149行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L149)

**28. PowerShellのテストは、失敗条件と観測対象が読める構成にする。** 正規化テスト3–27行の起動設定と標準出力の回収、29–58行の一時リポジトリ作成・スクリプトコピー・片づけをケース単位の準備へ切り出す。本文には不正な `GIT_DIR` と終了コード、または `selected [notes].md` のみを指定したときの両ファイルのバイト／内容を残す。リリーステスト31–35行も仮のMSBuild.exeとスクリプトの配置を準備に置き、実際に選ばれたテストと必要なテストの比較は見える場所に保つ。[Normalize-ChangedTextFiles.Tests.ps1 3行](../scripts/tests/Normalize-ChangedTextFiles.Tests.ps1#L3)・[Normalize-ChangedTextFiles.Tests.ps1 29行](../scripts/tests/Normalize-ChangedTextFiles.Tests.ps1#L29)・[Prepare-Release.Tests.ps1 31行](../CSharp/tests/scripts/Prepare-Release.Tests.ps1#L31)

### 製品の重複・可読性・配置

**29. DTOの書き込み規則を一度決めてから使う。** `Replace` はプロパティ宣言型から `FindItemMapping` を呼んで可否を判定し、書き込み時に同じ表を値の実行時型で引き直す。対応型は `string`・`bool`・`DateTimeOffset` に限られる。対応を準備したプロパティ情報に保持し、全体の事前検査後にその規則で書く。`ItemName` の確定、publicなgetter、対応型、同一項目への重複の順と、検査前にDTOのgetterを実行しない性質を保つ。属性付き非公開getter、未対応型、重複、`null` 文字列の到達先を確認する。`Read` はsetterが文書を変え得るので毎プロパティ、`Replace` は必要時に1回だけ名前を列挙する。この実行時点の違いには理由がある。[DocumentObjectMapper.cs 102行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L102)・[DocumentObjectMapper.cs 149行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L149)・[DocumentObjectMapper.cs 168行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L168)・[DocumentObjectMapper.cs 234行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L234)

**30. 文書全体と1明細に属する4コレクションの構成が分散している。** 本文と明細のコンストラクターで同じ4コレクションとmapperを用意し、mapperのコンストラクターでも同じ組を指定する。1つの検索範囲を表す内部の構成箇所に、文書・要素列と4コレクションの対応を寄せる。公開の `MergeFields`・`ContentControls`・`CheckBoxes`・`DatePickers` は個別に利用でき、`RepeatingSections` は文書だけに属する。列挙結果は固定しない。MERGEFIELDは文書単位、他のラッパーはコレクション単位のキャッシュである。本文と明細から同じ複合フィールドを書き換えるケース、繰り返し追加・削除後の列挙、削除済み要素の回収で検証する。[Document.cs 63行](../CSharp/src/DocumentAsData/Document.cs#L63)・[RepeatingSectionItem.cs 23行](../CSharp/src/DocumentAsData/RepeatingSectionItem.cs#L23)・[DocumentObjectMapper.cs 68行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L68)・[MergeFieldのテスト.cs 242行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L242)・[RepeatingSectionのテスト.cs 19行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L19)

**31. 複合フィールドの境界を解体して渡し直している。** 読み取り完了時点で `ComplexField` に開始・区切り・終了・結果列がそろっている。生成側がこれを分解して `MergeField` に渡し、そこから `ComplexFieldContent` に再度4つを渡す。内部で共有できる「解析済みの複合フィールド」として渡し、公開型にOOXMLを露出させない。命令文字列は名前解釈に、開始要素はキャッシュと所属判定に使う。結果列は書き換え担当が現在の要素を追跡できるよう所有する。空値の再代入、同一run／別run境界、隣接本文、複合フィールドを別経路から取得した後の更新を確認する。[MergeFieldCollection.cs 159行](../CSharp/src/DocumentAsData/MergeFieldCollection.cs#L159)・[MergeFieldCollection.cs 400行](../CSharp/src/DocumentAsData/MergeFieldCollection.cs#L400)・[MergeField.cs 42行](../CSharp/src/DocumentAsData/MergeField.cs#L42)・[MergeField.cs 170行](../CSharp/src/DocumentAsData/MergeField.cs#L170)

**32. 表示文字とOOXMLの対応が重なる箇所を限定して共有する。** `CheckBox.DisplayText` と `DatePicker.DisplayText` は「配下に1件だけある `w:t`」という同じ前提を持つ。内部の共通取得操作にし、0件・複数件での失敗とDatePickerのrun祖先探索を保つ。文字列Content Controlは複数runや複数段落を扱う。別に、複合フィールドが結果として取り込む `Text`／`TabChar`／`Break` と、`WordTextValue.Read` が値に寄与させる要素が一致する。要素の扱いを変えるときは、1か所の分類で両方を表せる範囲を切り出し、文字・タブ・改行・その他の要素で照合する。[CheckBox.cs 72行](../CSharp/src/DocumentAsData/CheckBox.cs#L72)・[DatePicker.cs 115行](../CSharp/src/DocumentAsData/DatePicker.cs#L115)・[MergeFieldCollection.cs 307行](../CSharp/src/DocumentAsData/MergeFieldCollection.cs#L307)・[WordTextValue.cs 21行](../CSharp/src/DocumentAsData/WordTextValue.cs#L21)

**33. 日付書式の既定値を選ぶ条件が2段に分かれる。** `ResolveDisplayFormat` は要素がない場合に `ShortDatePattern` を代入し、その結果を再び空か判定して同じ既定値を返す。「要素の有無と値の妥当性を読む」「省略または空文字を既定の短い日付形式にする」に分け、既定値の選択を1か所に置く。要素があって `val` がない異常系と、空文字・要素なしの正常系を区別する。Wordの字句解析は引用・連続記号の優先順位があり、この変更から切り離せる。[DatePicker.cs 94行](../CSharp/src/DocumentAsData/DatePicker.cs#L94)・[DatePicker.DisplayFormat.cs 54行](../CSharp/src/DocumentAsData/DatePicker.DisplayFormat.cs#L54)・[DatePickerのテスト.cs 790行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L790)・[DatePickerのテスト.cs 891行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L891)

**34. 明細複製でIDの選択とOOXMLの挿入が三重に入れ子になる。** `InsertCopiesAfter` の `for` → `foreach` → `do/while` は、複製の配置を読みながらIDの走査状態も追う必要がある。空いているIDを選ぶ処理に名前を付け、既存ID集合と候補値を**この複製操作だけ**で共有する。本文の既存ID収集は1回、候補は複製をまたいで前進、挿入基準は元の明細のまま。整数の両端を含む文書・通常文書で、件数・既存ID・新IDの一意性・表の書式を確認する。採番される数値はテストの新しい期待値にしない。[RepeatingSectionItem.cs 72行](../CSharp/src/DocumentAsData/RepeatingSectionItem.cs#L72)・[RepeatingSection.cs 82行](../CSharp/src/DocumentAsData/RepeatingSection.cs#L82)・[RepeatingSectionのテスト.cs 260行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L260)

**35. 文書の保存とストリーム制御の実装を目的から探せるようにする。** `Document.cs` に公開API、パスの束縛・再取得・SDK文書の所有を扱う `DocumentSession`、借用ストリームの現在位置・書き込み時コピーを扱う `CopyOnWriteStream` がある。それぞれの処理とテストの対応を追えるよう、`partial` で既存のネスト・可視性を保ったまま保存セッションの実装を別ファイルへ移せる。関連するStream実装の切り出しはその後の独立単位。初回書き込み・非シーク入力のコピー時点、解放後の保存、元Stream所有権、相対パスの固定を変更前後で照合する。[Document.cs 282行](../CSharp/src/DocumentAsData/Document.cs#L282)・[Document.cs 398行](../CSharp/src/DocumentAsData/Document.cs#L398)・[Document.cs 468行](../CSharp/src/DocumentAsData/Document.cs#L468)・[Documentのテスト.cs 1141行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L1141)

**36. 生成プロパティの選択式とData宣言の共通部分をまとめる。** 通常文字列の2つの生成式は「元の種類を `SingleOrDefault`、なければ代替種類を `Single`、両方とも明細外」の対称形。元の種類と代替種類を明示できる内部の式生成にする。`Data` の文字列・bool・日時の宣言は生成名、対応属性、summary、アクセサーの枠が同じなのでその組み立てを共有し、型・説明・文字列初期値を見える場所に置く。必須項目検査は「どちらかにあればよい」、DTO対応付けは「一意に決まる」のが仕様。個別プロパティの検索と同じ実行ロジックにはしない。逆向き代用、両方存在、明細内にも同名、属性付き改名を往復で確認する。[DocumentWrapperComponents.cs 236行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L236)・[DocumentWrapperComponents.cs 257行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L257)・[DocumentWrapperComponents.cs 278行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L278)・[DocumentWrapperComponents.cs 327行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L327)・[DocumentWrapperComponents.cs 399行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L399)・[DocumentWrapperComponents.Validation.cs 132行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L132)

**37. 名前診断を比較対象ごとに読める形にする。** `Diagnose` の43–95行に検索範囲の確定、予約名構成、プロパティ・明細型・セクションの衝突検査が集まる。3つのクエリで同じ明細型の比較キーを作り、`reserveRead` は判定の内側で予約集合の例外を表す。セクション名・生成名キー・明細型名キーを一度対応させ、比較対象に名前のある処理に分ける。文書型だけが `Read` を予約すること、`@` と書式文字の正規化、大文字小文字・元名・診断の順序を維持する。指摘3の不足条件の修正は、既存結果をそろえる整理と独立に検証する。[GeneratedNameDiagnostics.cs 43行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L43)・[GeneratedNameDiagnostics.cs 69行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L69)・[GeneratedNameDiagnostics.cs 126行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L126)・[コード生成診断のテスト.cs 390行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L390)・[コード生成名前設定のテスト.cs 41行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L41)

**38. MSBuildタスクの列挙にログ出力とファイル書き込みが隠れている。** `Execute` のクエリから、0件または1件の結果を返すイテレーター `Generate` を呼ぶ。実際の処理は文書の診断、エラー記録、条件付きで書き出し、メタデータの付与。入力文書順のループにし、1文書の処理結果をローカルの一覧に集め、従来と同じ時点で `GeneratedFiles` に代入する。先行文書のエラーが後続文書の生成を抑える `Log.HasLoggedErrors`、例外時の代入の有無、生成内容不変時の更新日時を保持する。検証は正常2件の順序、正常と診断エラーの前後両順序、不正辞書、ファイル不在。[GenerateDocumentAsData.cs 40行](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs#L40)・[GenerateDocumentAsData.cs 69行](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs#L69)・[MSBuild連携タスクのテスト.cs 692行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L692)・[MSBuild連携タスクのテスト.cs 850行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L850)・[MSBuild連携タスクのテスト.cs 930行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L930)

**39. 識別子変換のソース所在地とコンパイル先が逆になっている。** CodeGeneration配下の `CSharpIdentifier.cs` を同プロジェクトから除外し、Coreプロジェクトがリンクしてコンパイルする。Core自身のDTO対応と生成器の双方から使うため、コンパイル先のCoreへ実ファイルを移し、`Remove` と `Compile Include/Link` を解消する。入口の名前空間・内部可視性・ビルド依存の向きは独立に確認する。識別子変換の直接テスト、CoreのDTO対応と生成名診断を合わせて実行する。[CSharpIdentifier.cs 3行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/src/DocumentAsData.CodeGeneration/CSharpIdentifier.cs#L3)・[DocumentAsData.CodeGeneration.csproj 14行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentAsData.CodeGeneration.csproj#L14)・[DocumentAsData.csproj 22行](../CSharp/src/DocumentAsData/DocumentAsData.csproj#L22)・[CSharp識別子生成のテスト.cs 1行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/CSharpIdentifierのテスト.cs#L1)

**40. 梱包時のTFMとタスクの配置先が複数箇所に直書きされている。** Buildプロジェクト6・30・71行、統合パッケージ12行、配布targetsの8行を合わせて変更する必要がある。梱包するプロジェクト自身の `lib` の位置にはそのTFMを使い、タスク用 `tools` の配置とロード先はビルドパッケージ側が保持する1つの値を参照する。配布targetsで評価される `$(TargetFramework)` は**利用者プロジェクトのTFM**になる。packしたnupkgの中身と、実際の `PackageReference` の通常・デザイン時ビルド、利用アプリへのDLL伝播で確認する。[DocumentAsData.Build.csproj 30行](../CSharp/src/DocumentAsData.Build/DocumentAsData.Build.csproj#L30)・[DocumentAsData.Build.csproj 71行](../CSharp/src/DocumentAsData.Build/DocumentAsData.Build.csproj#L71)・[DocumentAsData.Package.csproj 12行](../CSharp/src/DocumentAsData.Package/DocumentAsData.Package.csproj#L12)・[Marimo.DocumentAsData.Build.targets 8行](../CSharp/src/DocumentAsData.Build/buildTransitive/Marimo.DocumentAsData.Build.targets#L8)

**41. 型付きの明細を直接利用する契約を、生成器を経由せず確認できる。** 公開されている `RepeatingSection<T>` は既存の `RepeatingSection` を受け取り、`IEnumerable<T>` と型付きの `Replace` を利用者に提供する。現状はCoreで非ジェネリック版の仕様を検証し、型付きの列挙・置換は生成コードをコンパイルして初めて通る。Coreの明細テストで `Items` を元に `RepeatingSection<ItemData>` を構成し、列挙順と型付き置換の接続をそれぞれ直接確認する。生成側には、実際に生成されたプロパティと明細型を利用者のコードから呼べる代表経路を残す。委譲先の全ケースを二重に展開する必要はない。[RepeatingSection.Generic.cs 10行](../CSharp/src/DocumentAsData/RepeatingSection.Generic.cs#L10)・[RepeatingSectionのテスト.cs 56行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L56)・[コード生成名前付き項目のテスト.cs 255行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L255)・[コード生成名前付き項目のテスト.cs 284行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L284)

### C#の記述規約

**42. 複数行の右辺・引数・クエリの字下げを直す。** SDK 11.0.100のRoslynで全66ファイルを解析し、複数行の代入右辺が `=`／`??=` と同じ行から始まる行を調べた。28ファイル312か所。右辺が複数行のままなら演算子の直後で改行し、右辺全体を一段下げる。指摘11–28の準備の抽出で一行になる箇所は、その形でよい。呼び出しの複数引数が途中で改行される箇所は `TextContentControl.cs` 117行、MSBuild連携タスクのテスト79行、MSBuild連携テストプロジェクト170・171行。クエリ句を同じ行に詰めている `DocumentItemScopes` 66・67・74・75行と必須項目検査生成98行も、句ごとに改行するか、単純な射影を読みやすい `Select` にする。テストの `Should()` と述語は、明細ID検査285–286行のような分断を解消する。型の動作を変える指摘とは分け、各変更単位の最終形に適用する。[DocumentObjectMapper.cs 157行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L157)・[TextContentControl.cs 117行](../CSharp/src/DocumentAsData/TextContentControl.cs#L117)・[DocumentItemScopes.cs 66行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentItemScopes.cs#L66)・[DocumentWrapperComponents.Validation.cs 98行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L98)・[RepeatingSectionのテスト.cs 285行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L285)

<details>
<summary>代入右辺の修正候補をファイル・行番号で開く（312か所）</summary>

| ファイル | 基準版の行番号 |
| --- | --- |
| [GenerateDocumentAsData.cs 73行](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs#L73) | 73、185 |
| [CheckBox.cs 50行](../CSharp/src/DocumentAsData/CheckBox.cs#L50) | 50 |
| [DatePicker.DisplayFormat.cs 40行](../CSharp/src/DocumentAsData/DatePicker.DisplayFormat.cs#L40) | 40 |
| [DatePicker.cs 65行](../CSharp/src/DocumentAsData/DatePicker.cs#L65) | 65、96 |
| [DocumentObjectMapper.cs 22行](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs#L22) | 22、151、157 |
| [MergeField.cs 51行](../CSharp/src/DocumentAsData/MergeField.cs#L51) | 51、204、206、213 |
| [MergeFieldCollection.cs 225行](../CSharp/src/DocumentAsData/MergeFieldCollection.cs#L225) | 225、353、379 |
| [MSBuild連携タスクのテスト.cs 103行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L103) | 103、107、128、132、165、203、261、296、825、827、915 |
| [コード生成コメントのテスト.cs 47行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成コメントのテスト.cs#L47) | 47、51、77、97 |
| [コード生成名前付き項目のテスト.cs 77行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L77) | 77、80、94、96、104、122、136、138、146、164、178、180、188、206、220、222、230、257、286、305、437、452、472、487、587、609、630、658、682、704、726、748、771、793、816、839、881、902、940、962、983、1029、1050、1102、1185、1218 |
| [コード生成名前設定のテスト.cs 48行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L48) | 48、66、88、106、133、174、189、256、280、305、330、352、377、401、426、458、466 |
| [コード生成型構造のテスト.cs 47行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L47) | 47、51、53、68、72、74、89、93、95、110、114、116、131、135、137、153、157、159、175、179、181、197、201、203、219、223、239、243、257、261、277、281、283、356、372、389、406、410、431、435、455、459、480、497、511、530、537、539、555、564、583、590、592、609、616、618、634、641、643、660、667、669、685、692、694、711、718、720、736、743、745、765、783、811、818、820、836、843 |
| [コード生成統合のテスト.cs 35行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成統合のテスト.cs#L35) | 35 |
| [コード生成診断のテスト.cs 298行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L298) | 298、395、550、621、640、686、706、725、743 |
| [GeneratedSourceAssertions.cs 56行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceAssertions.cs#L56) | 56、61 |
| [GeneratedSourceCompiler.cs 25行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceCompiler.cs#L25) | 25 |
| [MSBuild連携テストプロジェクト.cs 37行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L37) | 37、76、78、151、165、569、699、701、720 |
| [TemporaryDocumentFiles.cs 19行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/TemporaryDocumentFiles.cs#L19) | 19 |
| [CheckBoxのテスト.cs 155行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L155) | 155 |
| [ContentControlCollectionのテスト.cs 234行](../CSharp/tests/DocumentAsData.Tests/ContentControlCollectionのテスト.cs#L234) | 234 |
| [DatePickerのテスト.cs 105行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L105) | 105、131、155、165、186、196、223 |
| [Documentのテスト.cs 83行](../CSharp/tests/DocumentAsData.Tests/Documentのテスト.cs#L83) | 83、115、129、164、181、196、232、240、258、284、298、312、326、340、350、364、366、378、380、394、408、420、427、462、476、490、504、518、558、787、911、929、948、981、1003、1034、1038、1093、1188、1210、1411、1488、1572、1850、1878、1906、1927 |
| [MergeFieldCollectionのテスト.cs 67行](../CSharp/tests/DocumentAsData.Tests/MergeFieldCollectionのテスト.cs#L67) | 67 |
| [MergeFieldのテスト.cs 184行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L184) | 184、214、244、250、278、309、487、519、551、585、671、708、760、762、765、771、775 |
| [RepeatingSectionCollectionのテスト.cs 16行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionCollectionのテスト.cs#L16) | 16、28、47、57、69、81 |
| [RepeatingSectionItemのテスト.cs 14行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionItemのテスト.cs#L14) | 14、26、40、52、64、78、94、106、118 |
| [RepeatingSectionのテスト.cs 48行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L48) | 48、58、70、82、94、108、121、135、149、168、182、195、210、229、305、317、320、330 |
| [TextContentControlのテスト.cs 83行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L83) | 83、145、161、182、211、260、452、485、518、586 |

</details>

### 検証と着手単位

- **動作確認。** この版のDebugビルドを使い、旧調査の2つのDOCXを現行生成器・Roslynに再入力した。3種類の空白付き文字列は実際の保存先ZIPの `word/document.xml` を検査した。指摘1の修正後のアサーション式も同じライブラリで実行し、属性なしでは失敗、`Preserve` 指定では成功することを確認した。チェック状態省略DOCX、明細2件のチェック値、空テンプレート、AwesomeAssertionsの日時比較、正規化の2回実行も上記の結果を得た。指摘9に対応する既存テスト（2件目の明細の3種類の不足、文字列項目の相互代用2方向）を同じDebug出力で再実行し、5件成功、失敗・Skipともに0件。固定文書は元のまま使用した。
- **既存検証との関係。** 同じコミットの取り込み時に非増分ビルド、format、全644テスト成功を確認済み（Skip 0、NuGet監査の `NU1900` あり）。今回は製品・テスト実装の変更がなく、その結果を使用した。追加の構文解析はC# 66ファイルで構文エラー0。独立再現用の小さな実行プログラムのコンパイル時には参照ランタイム差について `CS1701` が出た。生成ソース自体の診断は指摘3・4に示した。Word実機の画面・表示、性能、全体カバレッジの新規計測は実施していない。
- **最初のテスト整理。** 指摘11の `CheckBox.Tag` で、コピー・削除・文書準備を外した前後のテストを確認する。その単位で対象テストを実行してから、同じ前提のケースへ広げる。ロック・保存元・破棄が主題のテストには指摘12の基準を使う。
- **既存判断と修正の境界。** 指摘1–5は観測する結果が変わるので、それぞれ独立したRedから扱う。外部挙動を保つ整理も各項目の入力と結果を照合する。`Read` と `Replace` の名前解決時期、MERGEFIELDとContent Controlの公開コレクション、Wordで確認済みの日付形式、弱参照キャッシュを保持する。B07のWord実機待ち・失敗時のロールバック等の未合意仕様は元の記録を参照する。今回の指摘は既存のDRY・責務・テスト準備・C#記法の規約で扱える。[設計判断](../docs/design-decisions.md)・[繰り返しの残課題](repeating-sections-plan.md)

## 全行再調査（2026-12-02）

`codex/refactor` と `main` が一致する `4297f197654cc50795a0759984a82d7eca9a3344` で、前回と同じ86ファイル・17,528行を各ファイルの先頭から末尾まで読み直した。内訳は製品C# 36、テスト・補助C# 30、スクリプト・ビルド・CI等20ファイル。生成器が出力するコードと、テストが組み立てる利用プロジェクトも照合した。指摘1–42に続けて、今回独立に修正・確認できる22件を記す。過去の保留事項を再現できたものには元の番号を添えた。行番号は基準コミットのもの。調査中に並行差分が生じた `Documentのテスト.cs` と `MergeField.cs` の行リンクは基準版を直接開く。指摘63・64では、その後に確認した未コミット版も明記した。

固定DOCX 165個のうち、164個はZIPとして開けた。各エントリの名前と展開後の内容のSHA-256がすべて一致する文書の組は0組。残る1個は空ファイルを拒否するテスト用の0バイト文書。意味が似た文書については、以下の各ケースで、入力の違いが期待結果に現れるかを確認した。

### 保存結果・ビルド・診断で再現した問題

**43. 外側の欄だけを置換すると、DTOにない内側の値まで変わる。** `Outer` だけを持つDTOに `更新後` を入れて `Document.Replace` し、保存後に検証付きで開き直した。`後続段落が別のContent Controlに属する文書.docx` の `Inner` は `山田太郎` から空文字に、`ネストしたContent Control.docx` では `山田太郎` から `更新後` に変わった。対応プロパティのない項目は保持する契約に影響する。setterは子孫全体の `w:t` を書き換え、タブ・改行も子孫全体から消す。最も近いコントロールが書き込み先と一致する要素に範囲を絞り、先に書き込み位置を確定する。外側自身に書ける文字がある場合は `Outer` の更新と `Inner` の元値を保存後に検証する。外側に固有の書き込み先がない場合は、既存の「書き込み先なし」の例外契約との整合を決め、内側に副作用が出ないことを確認する。既存テストは外側を変更した直後に内側へ別の値を代入するため、内側を書き換えられることだけを検出する。[置換の契約](../docs/reference.md#L297)・[TextContentControl.cs 60行](../CSharp/src/DocumentAsData/TextContentControl.cs#L60)・[TextContentControl.cs 125行](../CSharp/src/DocumentAsData/TextContentControl.cs#L125)・[TextContentControlのテスト.cs 216行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L216)・[Documentのテスト.cs 1105行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/tests/DocumentAsData.Tests/Document%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L1105)

**44. 同じrunに分割された文字列を置換すると、新しい値の保存位置が逆になる。** 固定文書の2個の `w:t` が別々のrunにある場合と、コピー上で両方を同じrunに置いた場合を、どちらも検証付きで開いた。`CustomerName` に `更新後` を設定して保存すると、要素順は前者が `["更新後", ""]`、後者が `["", "更新後"]`。`ReplaceFirstText` が元の要素を削除して親の末尾へ追加するため、同じrunの兄弟を追い越す。元の要素の位置で新しい文字・タブ・改行列へ置き換える。テストには2つの配置と保存後の要素順を明記し、タブ・改行だけを書いた後で再設定できることと `xml:space` の扱いも維持する。[書き込みの契約](../docs/reference.md#L339)・[TextContentControl.cs 145行](../CSharp/src/DocumentAsData/TextContentControl.cs#L145)・[TextContentControlのテスト.cs 536行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L536)

**45. 未チェック記号を省略した正常な欄で、チェックを外すと状態と表示が食い違う。** B06で未確認だった側を検証した。`w14:checked` がオンのまま、`uncheckedState` の `val` だけを省いた入力と、`uncheckedState` 要素を省いた入力を用意した。いずれもOffice 2010検証エラー0件。`IsChecked = false` は `InvalidOperationException` になり、状態を読み戻すと `false`、保存後の表示は `☒`。同じ文書で記号を明示した場合は `☐` に更新された。両方の省略で規格の既定値 `U+2610` を使い、指定がある場合はその文字を使う。参照先の表示要素と記号を解決してから状態・表示を書き換える。テストの本文に「どちらを省いたか」「オンからオフ」「保存後は `false` と `☐`」を残す。指摘2は `w14:checked` 自体がない別の入力。[CheckBox.cs 50行](../CSharp/src/DocumentAsData/CheckBox.cs#L50)・[CheckBox.cs 81行](../CSharp/src/DocumentAsData/CheckBox.cs#L81)・[CheckBoxのテスト.cs 150行](../CSharp/tests/DocumentAsData.Tests/CheckBoxのテスト.cs#L150)・[記号の値属性を省略した場合の仕様](https://learn.microsoft.com/en-us/openspecs/office_standards/ms-docx/70732972-df74-479b-87bc-b401df8fb03c)・[記号要素を省略した場合の仕様](https://learn.microsoft.com/en-us/openspecs/office_standards/ms-docx/d4682d85-ae4d-48a7-8376-ec2448ae7e35)

**46. 別フォルダーの同名文書は2ファイルとも生成できるが、既定の型名が同じになり同時ビルドに失敗する。** 過去の追加調査候補を `Orders/Master.docx` と `Archive/Master.docx` で再現した。各文書の生成診断は0件、個別コンパイルもエラー0件。同じ名前空間で合わせるとRoslynは `CS0111` 7件・`CS0121` 8件を返した。製品のtargetsを使う一時SDKプロジェクトでも、2ファイルの生成後、`dotnet build` は `CS0111` で終了コード1。各文書の隣に `Master.documentasdata.json` を置き、`Master` をそれぞれ `Orders`・`Archive` に割り当てると、同じプロジェクトが終了コード0でDLLを生成した。既存のパス検証は維持し、この組み合わせと辞書の例を利用手引き・統合テストに加える。複数文書をまたぐ事前診断まで提供するなら、診断対象のスコープと報告するファイルを定める別の仕様変更になる。[名前辞書](../docs/reference.md#L134)・[診断が保証する範囲](../docs/reference.md#L245)・[GenerateDocumentAsData.cs 44行](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs#L44)・[DocumentWrapperComponents.cs 25行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs#L25)・[MSBuild連携タスクのテスト.cs 930行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L930)

**47. 明細型名と2項目が衝突すると、利用者には同一の診断が2件返る。** `repeatingKinds.docx` の `ItemName` と `Code` をともに `ItemsData` に割り当てると、エラー・生成名・元名列が同じ `ItemsData [ItemName, Code]` が2件返った。プロパティ同士の衝突と、所属する型名との衝突を別々に作っているが、現行の診断結果とMSBuildの表示では理由を区別できない。1つの明細型で同じ生成名・同じ元名列に当たる条件をまとめ、同じ内容を一度報告する案がある。件数は公開結果なので変更として扱い、既存テストの「含まれる」に件数の確認を加える。別の明細型に生じた衝突や元名順を捨てないよう、診断全体に単純な重複除去は掛けない。[GeneratedNameDiagnostics.cs 65行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L65)・[GeneratedNameDiagnostics.cs 77行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L77)・[GeneratedNameDiagnostics.cs 123行](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs#L123)・[コード生成診断のテスト.cs 390行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L390)・[GenerateDocumentAsData.cs 82行](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs#L82)

### テスト本文から仕様を読み取れ、異なる結果を見分けられるようにする箇所

**48. Tagの例外を検証するラムダから、対象欄の取得を外す。** `document.ContentControls.Single().Tag` では、欄が0件でも `Single()` が期待と同じ `InvalidOperationException` を投げる。現行の不正文書では1件取得できて `Tag` で失敗し、対照の `空の文書.docx` では `Single()` で失敗した。対象を1件取得するところまでをテストの準備へ移し、本文の例外検証は `tested.Tag` だけを評価する。同様に、明細内の重複Tagのテストでは、対象の明細を準備した後に `ContentControls["ItemName"]` を検証する。準備の失敗はその場でテストを失敗させる。[TextContentControlのテスト.cs 83行](../CSharp/tests/DocumentAsData.Tests/TextContentControlのテスト.cs#L83)・[RepeatingSectionItemのテスト.cs 55行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionItemのテスト.cs#L55)

**49. 明細の不足を、該当行を列挙した時点で検出するテストにする。** 現状は `Read<ItemData>().ToArray()` の全体を例外検証で囲むため、`Read` 自体や1件目で失敗しても通る。固定文書で実行すると、`Read` と列挙子取得は成功、最初の `MoveNext()` で `商品A`、2回目で `InvalidOperationException`。この順序を本文に置き、文書を開く準備を外に出せる。別の正常例では2明細のときに `Read` を呼び、3明細へ更新してから列挙すると、元の列からは更新後の先頭2件、新しく読んだ列からは3件を取得できた。「対象は呼び出し時、各値は列挙時」という公開契約を、この対照で直接検証できる。[RepeatingSection.cs 48行](../CSharp/src/DocumentAsData/RepeatingSection.cs#L48)・[RepeatingSectionのテスト.cs 80行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L80)

**50. 複製元が最後の明細であることを、行ごとに異なる書式で検証する。** 表の現行テストは元の2明細がともに太字で、保存後の太字要素の総数が3個。仮に先頭行を複製してもこの期待を満たす。コピー上で最初の明細だけ太字を外して3明細に増やすと、保存後の明細は順に「通常・太字・太字」だった。入力の書式差と追加した3件目の書式をテストに明記する。行・欄を取り出すOOXMLの手順は準備・観測の補助へ移し、見出し、後書き、明細枠、構造検証の既存の観測を保つ。[明細の追加契約](../docs/reference.md#L405)・[RepeatingSection.cs 93行](../CSharp/src/DocumentAsData/RepeatingSection.cs#L93)・[RepeatingSectionのテスト.cs 227行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L227)・[RepeatingSectionのテスト.cs 248行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L248)

**51. 既存IDが元のコントロールに残ることを、値の集合だけでは検出できない。** 4明細へ増やした保存結果のコピーで、元の1・2件目の明細枠のIDを交換した。通常文書の `145` と `146`、境界値文書の `-2147483648` と `146` のどちらも、現在の件数・包含・非null・一意性の条件はすべて成立した。入力時に「元の何件目の明細枠か、その中のどの欄か」とIDの組を採り、保存後の同じ対象と比較する。新規割当分には全体との一意性・存在だけを要求し、具体的な採番値や追加順への依存を作らない。交換は検証式の対照実験として行った。[RepeatingSectionのテスト.cs 260行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L260)・[RepeatingSectionのテスト.cs 285行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L285)・[RepeatingSectionItem.cs 79行](../CSharp/src/DocumentAsData/RepeatingSectionItem.cs#L79)

**52. `SaveAs(Stream)` の末尾切り詰めを1バイト単位で確かめる。** 現行テストは「1 MiBより短い」「現在位置が末尾」「検証付きで再度開けて氏名が読める」を確認する。正常な保存結果に旧バッファと同じゼロを1バイト足した対照でも、3条件すべてが成立した。既知の固定文書で、保存したZIPの終端レコードとそのコメント長から求めた終端がストリーム長と一致することを確認する。ZIPの読解はテスト補助に置き、本文には古い長さ、開始位置100、`SaveAs`、正確な終端と現在位置が残る形にする。この実験で余分な1バイトを加えたのは検証側である。[Stream保存の契約](../docs/reference.md#L459)・[Documentのテスト.cs 1331行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/tests/DocumentAsData.Tests/Document%E3%81%AE%E3%83%86%E3%82%B9%E3%83%88.cs#L1331)

**53. MERGEFIELDを読むだけで更新ロックを変更しない契約を直接検証する。** getterのテストは名前と表示値を調べ、`w:fldLock` の検査はsetterを呼んだ後にある。結果が古い単純・複合の両文書で、氏名を読んだ後にそのまま保存した。どちらもロック属性は省略のまま、`w:dirty=true` のまま、値は `株式会社○○` だった。単純フィールドと複合フィールドの開始要素からロックを読む詳細を補助へ移し、本文に開始時のロック状態、`Text` の読み取り、保存後の同じ状態を置く。解除側の退行も検出するには、ロック済みを読む対照も加える。[読み取り時の契約](../docs/reference.md#L336)・[MergeFieldのテスト.cs 116行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L116)・[MergeFieldのテスト.cs 199行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L199)・[MergeFieldのテスト.cs 294行](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs#L294)

**54. 削除した明細の弱参照テストでは、削除操作を本文に戻す。** 現在は補助メソッドの中に2件への置換、2件目の `Code` への弱参照取得、1件への置換があり、本文にはGCの3呼び出しが並ぶ。固定文書は初めから2件ある。2件目の弱参照を返す非インラインの補助と、GC完了を待つ補助を使い、本文には「2件目を指す」「1件へ減らす」「文書を生かした状態で回収された」を順に置く。独立実行では、明細ラッパーの強参照をテスト側に残さない形で、2件のままなら生存、1件へ減らすと回収された。呼び出し元で `Items` を一時評価した別の書き方では削除後も生存したため、準備を移す際は `Items` のリストや個別ラッパーの寿命と `GC.KeepAlive(document)` の位置を保つ。[RepeatingSectionのテスト.cs 19行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L19)・[RepeatingSectionのテスト.cs 35行](../CSharp/tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs#L35)・[OpenXmlElementCache.cs 16行](../CSharp/src/DocumentAsData/OpenXmlElementCache.cs#L16)

**55. 生成された `Replace` の成功テストが、入力を作るために `Read` の成功を必要とする。** 名前設定の278・350・399・456行と、名前付き項目の1145行は、生成DTOを `Read()` で取得して1項目を書き換える。一方向の書き込みを調べたいケースで読み取り側の退行が起こると、検証したい `Replace` に達しない。同じ生成アセンブリのData型を直接生成する既存の方法を使い、必要な初期値を用意する。複数プロパティがあるときは住所などの入力値も明示して従来の前提を保つ。型の取得とDTO生成は補助へ移し、文書はテストごとに破棄する。辞書の元名・生成名、代入値、`Replace`、元の欄の結果を本文に置く。読み取りから保存・再読込までの往復を検証する781行は、その順序自体が仕様。[コード生成名前設定のテスト.cs 291行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L291)・[コード生成名前設定のテスト.cs 363行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L363)・[コード生成名前設定のテスト.cs 412行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L412)・[コード生成名前設定のテスト.cs 477行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L477)・[コード生成名前付き項目のテスト.cs 1149行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L1149)・[コード生成名前付き項目のテスト.cs 99行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs#L99)・[コード生成型構造のテスト.cs 781行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L781)

**56. 自動連番を付けないテストが、`CustomerId2` の文字列しか見ていない。** 実際に `CustomerId2` を含まない空の型宣言と、`CustomerId1` を持つ型宣言のどちらも現行の検証式を通った。現行生成結果では、対象のDocument型・Data型それぞれの2項目がともに `CustomerId`。既存の `TypeDeclaration` から対象型のプロパティ識別子を取り出し、2つの元項目が要求する名前を期待値として確認する。コメントや型外のテキストに依存せず、項目の欠落と別の自動接尾辞も検出できる。診断の存在と辞書で解決できることはそれぞれの既存テストで確認する。[自動連番の扱い](../docs/reference.md#L241)・[コード生成診断のテスト.cs 51行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L51)・[GeneratedSourceAssertions.cs 36行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceAssertions.cs#L36)

**57. 名前設定を使わない重複診断のテストが、診断のテスト群から離れている。** `repeatingDuplicateItem.docx` を渡すケースは `NameMappings` を設定せず、同じ明細内の元の名前が重なるとエラーになることを調べる。診断クラスには、異なる項目が同じ生成名になる場合と、別の明細に同じTagがあっても許容する場合がある。元名重複の1ケースをその近くへ移すと、「同じ明細」「異なる明細」「辞書による衝突」の入力の違いを直接たどれる。移動前後で元の文書・診断値・実行件数を照合する。[コード生成名前設定のテスト.cs 117行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前設定のテスト.cs#L117)・[コード生成診断のテスト.cs 325行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L325)・[コード生成診断のテスト.cs 409行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs#L409)

### 重複した処理とスクリプトの検証

**58. NuGetマニフェストを開いて読む手順が、テスト本文と準備クラスに重複する。** 配布情報のテストと `ReadPackageIdentity` はそれぞれnupkgを開き、`.nuspec` を1件選んでストリームからXMLを読み込む。ZIP・ストリームを内部で破棄し、マニフェストのメタデータを返すテスト用の読み取り処理を共用する。ID・バージョンを選ぶ準備と、配布情報を検証する本文がそれを利用する。本文にはMIT、作者、説明、リポジトリURL、README名と実際にREADMEが同梱されることを残す。期待値をマニフェストから自動生成しない。指摘27の版・ファイル列挙とは独立に直せる。[MSBuild連携タスクのテスト.cs 160行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/MSBuild連携タスクのテスト.cs#L160)・[MSBuild連携テストプロジェクト.cs 149行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs#L149)

**59. 型付き `Open` は、同じ明細の文字列項目名を種類ごとに集め直す。** `repeatingKinds.docx` の生成結果を確認すると、同じ明細ループ内に `item.MergeFields` と `item.ContentControls` の組を列挙する式が2回出る。両種類は互いを代用できるので、必須名と不足時のラベルが異なっても、実際に存在する文字列名の集合は同じ。文書直下でも同じ生成規則を使う。両種類の検査があるスコープでは最初に必要になった時点で実在する名前を1回集め、各検査で使う。対象がない種類のために先に別の欄を読まず、文書直下と各明細の境界、例外の順序、種類別の不足名を保持する。混在・片方だけ・逆種類で代用できる場合・2明細目だけ不足する場合を生成コードの `Open` から確認する。性能差は未計測。[DocumentWrapperComponents.Validation.cs 68行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L68)・[DocumentWrapperComponents.Validation.cs 124行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L124)・[DocumentWrapperComponents.Validation.cs 138行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L138)・[DocumentWrapperComponents.Validation.cs 167行](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs#L167)・[コード生成型構造のテスト.cs 157行](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs#L157)

**60. 日付の文字スタイルを探す間、比較のたびに同じ表示runと参照IDを探している。** `DisplayCharacterStyle` の `SingleOrDefault` の述語内で `DisplayRunProperties` を取得するため、候補スタイルごとに `DisplayText` と祖先runをたどる。`ResolveDisplayCulture` もrunの言語、次に文字スタイルを調べる。スタイル探索が必要な段階で、比較に使うrunの参照IDを一度取得する。日付欄自身・run・文字スタイル・文書既定の優先順と短絡評価、重複したスタイルを1件と扱わないことを保つ。既存の英語月名のテストに加え、上位の言語で決まるときに下位の定義を要しない経路を確認する。[DatePicker.cs 78行](../CSharp/src/DocumentAsData/DatePicker.cs#L78)・[DatePicker.cs 121行](../CSharp/src/DocumentAsData/DatePicker.cs#L121)・[DatePicker.cs 128行](../CSharp/src/DocumentAsData/DatePicker.cs#L128)・[DatePickerのテスト.cs 816行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L816)・[DatePickerのテスト.cs 829行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L829)・[DatePickerのテスト.cs 842行](../CSharp/tests/DocumentAsData.Tests/DatePickerのテスト.cs#L842)

**61. テキスト正規化テストの文字列比較はBOMの誤りを見逃す。** 現状は選択したMarkdownと無関係のMarkdownの両方を `ReadAllText` で確認する。UTF-8で `same` を保存するとBOMなしは4バイト、ありは7バイトだが、実際に両方から同じ文字列が返った。選択したMarkdownではBOMなしとCRLF、C#ではBOMありとCRLFをバイトで確認する。対象外ファイルは実行前後のバイト列が完全に一致することを確認する。作業用リポジトリと入力ファイルを作る手順は準備へ移し、対象パス・選択条件と期待するバイトの違いを判断できる記述を残す。[Normalize-ChangedTextFiles.Tests.ps1 40行](../scripts/tests/Normalize-ChangedTextFiles.Tests.ps1#L40)・[Normalize-ChangedTextFiles.Tests.ps1 45行](../scripts/tests/Normalize-ChangedTextFiles.Tests.ps1#L45)・[Normalize-ChangedTextFiles.ps1 79行](../scripts/Normalize-ChangedTextFiles.ps1#L79)・[Normalize-ChangedTextFiles.ps1 175行](../scripts/Normalize-ChangedTextFiles.ps1#L175)

**62. Releaseの成功記録を書く前に、公開する4パッケージがそろったことを検査していない。** `Prepare-Release.ps1` は4回のpackの終了コードを確認し、その時点で存在する `.nupkg` だけをハッシュ化する。一時ディレクトリで外部コマンドを代役に置き換え、4回とも終了コード0、最後の1回だけファイルを生成しない条件にすると、出力は3個、ハッシュは3行、`VERIFICATION.md` には梱包成功と記録された。実際の配布物を作るRelease実行とは別の、スクリプトの分岐の検証である。成功記録を書く前に、予定した4つのパッケージIDと出力が一対一で対応することを確認し、その同じ集合からハッシュを書く。4個すべて・1個不足・余分な別IDや同一IDの別版を含む場合で、記録の有無とハッシュの対象を確認する。指摘8のテスト用3パッケージとは成果物も実行入口も異なる。[配布手順の出力契約](../docs/build-and-release.md#L121)・[Prepare-Release.ps1 56行](../CSharp/scripts/Prepare-Release.ps1#L56)・[Prepare-Release.ps1 65行](../CSharp/scripts/Prepare-Release.ps1#L65)・[Prepare-Release.ps1 80行](../CSharp/scripts/Prepare-Release.ps1#L80)

### 再調査中に作業ツリーに加わった変更との照合

**63. 単純MERGEFIELDの結果にある別の入力欄が、置換すると値・Tagごと消える。** 再調査中に `Documentのテスト.cs` に加わった未コミットテストの入力を、基準版の製品DLLと一時ストリームで独立に再現した。検証付きで開ける `CustomerName` の結果内に `Other` という文字列欄を入れると、置換前は `Other` が1件あり、値は `元の値`。`CustomerName` だけを `更新後` にして保存し、検証付きで開き直すと `CustomerName` は `更新後`、`Other` は0件だった。単純フィールドのsetterが `RemoveAllChildren()` で欄の要素まで削除する。指摘43とは書き込み先の型・処理が異なる。フィールド自身の結果要素を更新する範囲と、独立したTag付きの子を保持する範囲を定め、読み取り側も合わせて確認する。現状のgetterは子の文字列まで連結するため、子要素だけを残してもテストの期待を満たせない。並行差分では直下の入力欄を退避して戻しており、追加テスト1件も、同じ条件の独立再現も成功した。ただし `Other` を `w:hyperlink` の内側に置くと、基準版・並行差分の両方で1件から0件になった。既存の直下のテストを生かし、リンクの内側にも独立した欄がある対照を加える。[置換の契約](../docs/reference.md#L297)・[MergeField.cs 123行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/src/DocumentAsData/MergeField.cs#L123)・[MergeField.cs 126行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/src/DocumentAsData/MergeField.cs#L126)

**64. 並行差分の読み取りでは、ハイパーリンク内にある通常の差し込み結果まで空になる。** 指摘63の対照として、別の入力欄を一切含まない単純MERGEFIELDで、元の表示runを `w:hyperlink` で囲んだ。検証付きで開くと、基準版の `MergeFields["CustomerName"].Text` は `株式会社○○`、並行差分のDebug出力では空文字になった。確認時点の `MergeField.cs` はGit blob `5799b560a4c7cce0e94f54303947ebac39b9e116`。getterを `simpleField.Elements<Run>()` の直下限定にしたため、そのフィールドに属するリンク内の通常のrunも除いている。所属の判定では表示文字と対象のフィールドとの間に独立した入力欄があるかを見て、リンク内にある通常の文字は従来どおり読む。この1件は書き込みを経由せず、入力の名前と期待文字列を `Text` の読み取りだけで検証できる。[文字列の読み取り](../CSharp/src/DocumentAsData/WordTextValue.cs#L18)・[基準版のMergeField.cs 123行](https://github.com/HrmsTrsmgs/document-as-data/blob/4297f197654cc50795a0759984a82d7eca9a3344/src/DocumentAsData/MergeField.cs#L123)

### 再調査の検証と修正単位

- 同じDebug出力で関連する既存テストを9件再実行した。Core 7件、コード生成・MSBuild 2件とも成功、失敗・Skipは0件。別途、公開API、保存結果のOOXML、生成C#の構文・コンパイル結果、実際のSDKビルドを指摘ごとに照合した。再現用の一時プログラムをコンパイルする際は参照ランタイムのバージョン差で `CS1701` が出た。全644テストの結果は上記「検証と着手単位」にある同一コミットの実行結果。この調査で編集したのは一覧だけで、並行して追加された未コミットテスト1件は別のDebug出力で実行して成功した。基準版9件とは版を分けて記録した。Word実機の表示と性能測定は今回の検証範囲外。
- B01については、本文が正常で `word/styles.xml` だけを途中で切った入力も確認した。検証なしの `Open` は成功し、検証付きは `InvalidDataException`。例外直後、GCを実行する前に元ファイルを排他で開けた。この入力からは束縛の残存を再現できなかった。任意のValidator内部例外に対する解放は引き続き未確認。
- 指摘43–45は保存した文書をもう一度開いて観測できるため、それぞれ独立のRedで現行との差を確認する。テスト整理は指摘48の `Tag` 1件から始められる。指摘46の複数文書診断と、指摘47で公開される診断件数の変更は、人間がその単位の契約を確認してから扱う。今回の指摘は既存のDRY・公開契約・テスト準備・期待値の独立性の規約で扱える。

### 同種の変更をまとめたコミット案

指摘1–64を、同じ変更理由と検証方法を人間が一緒に確認できる単位にまとめると、**33件**。内訳は製品・テスト・ビルドの整理と検証強化が20件、既存仕様の文書・利用例が1件、動作修正が11件、公開診断の件数を変更する案が1件。最後の1件を保留すると32件。表の番号はコミット案の番号で、元の指摘は右端でたどれる。

各作業の進捗は [GitHub Project の残り一覧](https://github.com/users/HrmsTrsmgs/projects/1/views/9) を参照する。

| 単位 | 対象 | このコミットで確認する変更 | 元の指摘 |
| --- | --- | --- | --- |
| 1 | Coreのテスト | 各テストが使う文書の作成・解放・入力の妥当性確認・対象欄の取得を準備側に集める | 11、12、14、48 |
| 2 | Coreのテスト | 保存・再読込の準備を共用し、`SaveAs` の開始位置と正確な終端を検証する | 13、18、52 |
| 3 | Coreのテスト | 作業ディレクトリを変えるテストだけを非並列にする | 17 |
| 4 | Coreのテスト | 明細を区別できる入力を使い、列挙順・失敗する行・削除操作・弱参照の寿命を本文で追えるようにする | 7、19、41、49、54 |
| 5 | Coreの実装とテスト | DTOの各プロパティへの書き戻し規則を一度だけ解決し、日時の時差を含めて往復を確認する | 6、29 |
| 6 | Coreの実装とテスト | 文書と明細ごとのコレクション構成を共用し、共通の検索契約と種類・範囲ごとの違いを検証する | 16、30 |
| 7 | Coreの実装とテスト | 複合MERGEFIELDの結果の境界と表示要素をまとめて扱い、読み取りでロックが変わらないことを確認する | 31、32（文字・タブ・改行の分類）、53 |
| 8 | Coreの実装とテスト | チェック欄と日付欄の表示文字の取得を共用し、日付の書式・表示言語の選択と対応するテストを整理する | 15、32（単一の表示文字の取得）、33、60 |
| 9 | Coreの実装とテスト | 明細複製時の採番を切り出し、複製元の行書式と元の欄ごとのIDを確認する | 34、50、51 |
| 10 | ファイル配置 | 保存セッションなどの内部型と識別子変換のソースを、責務・コンパイル先に合うファイルへ移す | 35、39 |
| 11 | 生成器とテスト | 型付き文書を生成・コンパイルして文書やDTOを用意する準備を共用する。検証する `Open`・`Replace` は本文に置く | 20、21、22、55 |
| 12 | 生成器とテスト | 生成コメントの検査とアクセサーの実行を分け、固定文書とテストの説明を現物に合わせる | 10、23 |
| 13 | 生成器とテスト | 生成名の比較対象ごとに診断処理とテストを整理し、予約名・自動連番・元名重複を直接検証する | 24、37、56、57 |
| 14 | 生成器とテスト | 生成プロパティと型付き `Open` の繰り返しをそれぞれ共通化する。個別取得の優先順と必須名の検査はそれぞれ維持する | 36、59 |
| 15 | ビルドとスクリプト | MSBuildテストのプロジェクト作成・ビルド済みの準備とPowerShell実行補助の責務を整理する | 25、26 |
| 16 | ビルドとスクリプト | NuGetの梱包テストでパッケージ選択・マニフェスト読込を共用し、期待する3個・4個の成果物を独立に検証する | 8、27、58 |
| 17 | ビルドとスクリプト | PowerShellテストの一時環境・起動を準備側に移し、正規化の結果をBOMも含めてバイトで確認する | 28、61 |
| 18 | ビルドとスクリプト | MSBuildの生成タスクで診断・ログ・ファイル書き込みの順序を明示する | 38 |
| 19 | ビルドとスクリプト | 梱包側のTFMとタスクの配置先・ロード先の定義をそろえる | 40 |
| 20 | C#の書式 | 各単位の変更後に残る、複数行の右辺・引数・クエリの字下げを横断してそろえる | 42 |
| 21 | 文書・利用例 | 明細検査と名前診断の保証を記述し、同名DOCXを文書別の辞書で同時ビルドできる例を加える | 9、46 |
| 22 | 動作修正 | 3つの書き込み経路で前後の空白が保持されるようにする | 1 |
| 23 | 動作修正 | 状態要素を省略したチェックボックスをオンにできるようにする | 2 |
| 24 | 動作修正 | 未チェック記号を省略した場合に状態と表示をそろえてオフにする | 45 |
| 25 | 動作修正 | 外側の文字列欄の更新時に内側の欄の値を保つ | 43 |
| 26 | 動作修正 | 同じrunにある複数の文字列のうち、元の先頭位置に新しい値を書く | 44 |
| 27 | 動作修正 | 単純MERGEFIELD直下の別欄を保持し、その修正で生じたハイパーリンク内の通常文字の読み取り回帰も扱う（対応中） | 63（直下の欄）、64 |
| 28 | 動作修正 | 単純MERGEFIELDのハイパーリンク内にある別欄を保持する。基準版から再現するこの入力には独立したRedを置く | 63（リンク内の欄） |
| 29 | 動作修正 | 明細型名と文書の通常プロパティの衝突を生成前に診断する | 3 |
| 30 | 動作修正 | 生成するXMLコメントにTagを出力するときにエスケープする | 4 |
| 31 | 動作修正 | 文末が空白だけの行でも1回の正規化で所定のバイト列にする | 5 |
| 32 | 動作修正 | Release成果物が4パッケージそろったときだけ梱包成功を記録する | 62 |
| 33 | 診断結果の変更案 | 同じ明細型・同じ元名列に対する公開診断を1件にまとめる（採否待ち） | 47 |

指摘32の2つの共通化は変更理由が異なるので単位7・8に配分した。指摘63の直下の欄と、現在の修正が引き起こした指摘64は単位27で一緒に扱う。指摘63のリンク内にある別欄は、修正前から失われていた経路なので単位28で確認する。指摘46では実証済みの辞書とビルドを扱い、文書をまたぐ新しい事前診断の導入は件数に含めていない。

各単位はコミット前に人間が差分を確認する。件数は各単位に1コミットを見込んだもので、Green後に独立した整理差分が生じた場合は別コミットになる。

## 現在の対応状況

仕様と設計判断は[設計判断の記録](../docs/design-decisions.md)を参照してください。
以下の観測・検証は各レビュー時点の記録であり、修正後の現状を表すものではありません。行番号も調査時点のものです。

| 指摘 | 状態・解決コミット |
| --- | --- |
| B01 | 破損XMLのOpen失敗後の解放を修正：`4323936`。Validator自体の例外経路は未確認 |
| B02 | Read：`52c0e8a`、Replace：`6187f8d` |
| B03 | placeholder=falseの読み取りを修正：`3840cdf` |
| B04 | 元Tagの対応付けを修正：`a6abc44`。コメント整理：`91a89df` |
| B05 | 読み取り時のchecked要素省略は `c336842`、val省略は `84632e3`、テスト表記整理は `bb17762`。checked要素省略時のsetter失敗を2026-12-02に再現（本レビューの指摘2） |
| B06 | checkedStateのval省略を修正：`0055208`。unchecked側・要素全体省略は別の未確認事項 |
| B07 | 保留。ユーザーが2026-11-05にWord操作復旧まで修正しないと決定。実機確認を省いて先行する案は不採用。Wordでの表示・保存の確認が判断の前提 |
| B08 | 日付設定時のplaceholder解除：`f8dd2a0`。解除処理の共通化：`9a601d5` |
| B09 | ID重複の修正は `29a77e2`。採番値や順序を固定せずに既存IDの保持・一意性を検証する整理は [PR #14](https://github.com/HrmsTrsmgs/document-as-data/pull/14) |
| B10 | 明細内の生成名衝突は `d179403`、Refactorは `da59e99`。明細型名との衝突は `4c76f7d`、Refactorは `14a086b`。外側の明細型名とセクション名の衝突は `f68548e` で修正済み（コミットメッセージは誤り）。明細CheckBoxと文字列項目の衝突は `f3c23dd`、Refactorは `5421fb9`。明細の日付選択と文字列項目の衝突は `e26caa1` で修正済み。明細の `Read` は `aaf3559` で許可、文書型では予約を維持。別の衝突条件は下記の再現記録を参照 |
| B11 | CR入りCheckBox Tagは `4195d95`、文字列Content ControlのU+2028は `4eb5ac9`、U+2029は `e815eef` で修正済み。Refactorは `58a6d57`。U+0085は `ca18a5b` で修正済み |
| B12 | CheckBoxのTag中のアンパサンドは `a5c3a8f` で修正済み。文字列Content ControlのTag中の小なり記号は `3096211` で修正済み、コメント変換のRefactorは `963759b`。他ケースは下記の再現記録を参照 |
| V01 | Git取得失敗時の正規化検査は `4219dc1` で修正済み |
| V02 | Visual Studio追加検証の選択漏れは `0ffff06` で修正済み。テストの整理は `d97b1d2` |
| V03 | SDK設定の引き継ぎは `108f120`、Refactorは `67076f8` |
| V04 | Releaseの非増分ビルドとformatの情報診断は[リリース準備スクリプト](../CSharp/scripts/Prepare-Release.ps1)を参照 |
| V05 | MSBuild連携テストのPowerShell待機に期限を設けた変更は `66e091b` |
| R01 | MSBuildの生成名診断とソース生成で同じ文書と設定を共有：`8777eed`。速度は未計測 |
| R02 | 必須項目の検査コード生成で先頭明細を一度だけ取得：`fd17c20` |
| R03 | MSBuild連携テストのサンプル準備を用途別に分割：`c9643ce` |
| P01〜P02 | 本体の性能計測候補。記載を実装許可とみなさない |
| D01 | 公開文書・既存コメントとの整合については下記の調査を参照 |
| D02 | 記録先と主担当／工程担当の入口はAGENTSで指定。下記のその他の指示差異は今回再検証していない |

## 実用性の再点検（2026-11-28）

* 日付書式6件の削除案は撤回した。追跡対象DOCX内では専用の検証データに限られたが、Wordの日付選択で実際に使え、書き込み後の表示結果が変わる。使用頻度や互換性への影響を調べずに対象外とする根拠にはならない。[Wordでの確認記録](../docs/date-format-compatibility.md#入力を固定した19件の完了記録)
* 繰り返し明細は [OOXMLが要求する識別IDの一意性と既存IDの維持](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.wordprocessing.sdtid?view=openxml-3.0.1) を保つ。通常のDOCXと既存IDが整数の上下限を含むDOCXの両方で、複数追加後に既存IDが保持され、すべてのIDが一意であることを検証する。
* 採番整理時の独立検証では、整数の両端を含む文書と、さらにID 1が使用済みの文書を2明細から4明細へ増やした。両方でOffice 2013の検証エラーは0件。既存IDと値・順序を保持し、保存後のIDは9個すべて一意だった。採番メソッドの計測はシーケンスポイント10/10、分岐8/8。資料は作業ツリー `codex/prune-unneeded-edge-cases` の `artifacts/edge-coverage/` にある。
* 日付・チェック状態の省略、破損ファイルの解放、複合フィールドと同じrunにある本文の保持、生成C#を壊す文字のエスケープは残した。形式上正当な既定値、実際の利用経路、または文書の破損防止を確認しているため。テスト除外で通らなくなった経路も、通常の利用で起こるかを確認して判断した。[チェックボックスの既定値](https://learn.microsoft.com/en-us/openspecs/office_standards/ms-docx/d4682d85-ae4d-48a7-8376-ec2448ae7e35)

## DRY再点検（2026-11-26、2026-11-29再確認）

初回は `b44b8fa` を対象に、製品・テストのC#、6プロジェクト、梱包・MSBuild・CI・PowerShellと固定DOCXを確認した。生成対象の列挙（`468591e`）、DTOの型と項目の対応（`3e25951`）、MSBuild生成ファイルの接尾辞（`9d1420e`）は [PR #12](https://github.com/HrmsTrsmgs/document-as-data/pull/12) で取り込み済み。同PRで生成テストの準備、一時ファイル、固定DOCXの一部、テストのパッケージ参照も共通化した。

### 現行版で再現した生成器の2件

`4bb40a5` の生成器を .NET SDK 11.0.100 でビルドし、初回と同じ2つのDOCXから生成したC#を、XMLドキュメント診断を有効にしたRoslynで検査した。

| 入力 | 生成器の診断 | コンパイラの結果 |
| --- | --- | --- |
| DatePickerのタグが `A&B` | 0件 | 文書型とデータ型のXMLコメントで `CS1570` が計2件。プロパティの検索式にある元のタグ文字列は正しい |
| 繰り返しセクションが `Lines`、本文の文字列項目が `LinesData` | 0件 | 生成された文書型に同名のプロパティと明細クラスがあり、`CS0102` が1件。B10の「別のセクション名と明細型名の衝突」とは入力が異なる |

再現用DOCX・生成C#・実行コードはローカルの `artifacts/dry-recheck-4bb40a5/` にある。

初回に挙がったその他の共通化候補は、DTOの名前解決、本文と明細のコレクション構成、名前検索、OOXMLの種類判定、表示値の分類、MERGEFIELDの取得と更新、型付きプロパティの検索式、日付表示の書式変換、梱包先TFM。今回は再評価しておらず、実施可否は未決定。

## 過去の調査と判断の根拠

整理の理由、不採用案、再現条件は調査時点の記録です。

# 次版準備のリファクタリング精査

以下は2026-09-27の作業記録です。当時の調査に続く[2026-10-23の精査結果](#全体レビュー2026-10-23)も残しています。

2026-09-27、RS-03完了（`b6e43cd`）を基準に実施しました。
機能・公開API・生成コードの契約は変更せず、内部の責務と重複を整理する作業です。
バージョン変更や、未合意の残課題の実装は含みません。

## 確認した範囲

* Core：文書とStreamの生存期間、保存、項目・コレクション、OOXMLのフィールド解析と値更新、オブジェクト対応付け、繰り返しセクション。
* CodeGeneration：生成の入口、型・プロパティのテンプレート、必須項目検査、名前変換と衝突診断。
* Build：生成タスク、辞書の読み込み、props/targets、パッケージ構成。
* テスト：変更対象の既存仕様テスト、生成コードのコンパイル・観測補助、MSBuild連携の補助。テストの共通化によって仕様の記述を隠さないかも確認しました。

## 実施した整理

| 対象 | 整理した責務・重複 | 維持する振る舞い |
| --- | --- | --- |
| [DatePicker.cs](../CSharp/src/DocumentAsData/DatePicker.cs)、[DatePicker.DisplayFormat.cs](../CSharp/src/DocumentAsData/DatePicker.DisplayFormat.cs) | Word書式の字句解析と.NET書式への変換を、専用の内部クラス`DisplayFormat`へ移動 | 正規表現、変換表、表示設定の解決順序、日時を書き換えるタイミング |
| [TextContentControl.cs](../CSharp/src/DocumentAsData/TextContentControl.cs) | 後続段落を削除できる条件を`ContainsOnlyTextAndFormatting`として抽出 | 自身の直下だけを対象とし、画像や入れ子を残す条件、削除前の配列化 |
| [DocumentWrapperGenerator.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperGenerator.cs)、[GeneratedNameDiagnostics.cs](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs) | 文書のOpenと設定適用を入口に残し、診断を`GeneratedNameDiagnostics`へ分離 | 診断の対象種類・範囲、元名の順序、予約名、結果の順序 |
| [DocumentItemScopes.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentItemScopes.cs) | 通常項目の選別を、プロパティ生成と名前診断から共有 | 明細内の項目を除く既存条件。文書全体の必須項目検査には適用しない |
| [DocumentWrapperComponents.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs) | 一つのアクセス式からgetterとsetterを生成 | 生成メンバーは増やさず、検索・代替先・例外・毎回の評価を維持 |

日付書式はDatePickerだけに属するため、汎用の公開書式変換APIにはしません。
名前診断の分離はSpreadsheetAsDataの`GeneratedNameDiagnostics`も参照しましたが、Excel固有の診断や未対応のWord項目を取り込む変更はしていません。
テストの削除・統合・Skipの変更はありません。[コード生成名前付き項目のテスト.cs](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/コード生成名前付き項目のテスト.cs)では、RS-03で有効化済みのgetterを「未対応」としていたコメントだけを訂正しました。

## 統合・削除しなかったもの

* `DocumentSession`と`CopyOnWriteStream`：ファイルの束縛・保存と、Streamのコピー切り替えは異なる責務です。既存の所有権を維持しました。
* MERGEFIELDの単純形式・複合形式：値の公開APIは同じでも、境界や削除範囲が異なります。既存の内部クラスによる分離を維持しました。
* 汎用Read/Replaceと生成プロパティ：前者の一意な対応付けと、後者の元種類優先・通常項目の検索を統合しません。
* オブジェクト対応付けの読み取りと書き込み：対象プロパティの選別、事前検査、例外の契約が異なります。共通の分岐表へ押し込む変更はしません。
* コレクション：Content Controlの共通部分は既存のジェネリック基底クラスで共有済みです。MERGEFIELDの状態を持つ解析まで同じ基底クラスへ寄せません。
* 一時変数・配列：複数回使う値、削除前のOOXML要素列、明細の件数変更前の一覧、設定検査の評価順序を固定するものは残しました。短縮のために再評価や副作用の順序を変えません。
* MSBuildのテンプレートとテスト補助：実行方法や生成対象の違いを読み取れる既存の区分を維持しました。大量の文字列を一つの汎用ビルダーへ隠す変更はしません。

## 振る舞いの判断が必要な残課題

[繰り返しセクションの残課題](repeating-sections-plan.md#精査で確認した残課題)を引き続き管理元とします。

今回のコード確認で気付いた次の点も、リファクタリングへ修正を混ぜていません。

* **生成XMLコメントのエスケープに差がある**：文字列Content Controlとセクション名にはアンパサンド・CR・LFの処理がありますが、MERGEFIELD・CheckBox・DatePickerのコメントはLFだけを処理しています。文字列リテラルの処理とは別です。コード上の差は確認済みですが、各種類の入力で問題となる診断や表示は未検証です。期待するコメントと固定データを確認し、必要なら別のRedへ移します。
* **XMLマッピング拒否の経路に差がある**：Content Controlは自身と親の繰り返しセクションを確認しますが、MERGEFIELDの読み書きには同じ検査がありません。既存のセクション拒否テストは文字列Content Controlを通るため、MERGEFIELDだけの明細は保証していません。拒否対象とするかも含め、実装ではなく次の仕様レビュー事項です。

## 再精査（同日）

Core、CodeGeneration、Build・テスト補助を分担して読み直し、親レビューで差分と指摘を再確認しました。
今回のリファクタリングによる挙動差は見つかりませんでしたが、次の既存不具合を再現しました。

### 複合MERGEFIELDを別の検索範囲から取得した場合の不整合

0.4.0の公開準備で対応しました。固定DOCX「明細内に複合MERGEFIELDを持つ繰り返しセクション.docx」と、
[MergeFieldの回帰テスト](../CSharp/tests/DocumentAsData.Tests/MergeFieldのテスト.cs)を追加し、同じOOXML要素のMERGEFIELDを文書単位で共有するようにしました。
以下は修正前の精査記録です。

* `MergeFieldCollection.MergeFieldReader`のキャッシュはコレクション単位です。文書全体と明細内のコレクションは、同じOOXML要素に対して別の`MergeField`を作ります。
* 複合形式の`ComplexFieldContent`は表示要素の一覧を保持します。一方のオブジェクトから書き換えると、他方の一覧には削除済みの要素が残ります。
* 公開APIで再現確認済み：文書全体と明細内から同じ複合フィールドを先に取得し、明細側から`Text`を更新すると、文書全体側は古い文字列を返しました。続けて文書全体側から書き込むと、`InvalidOperationException`（`The parent of this element is null.`）になりました。
* 再現入力は、固定の「明細に4種類の項目.docx」の最初の単純フィールドを、固定の「複合形式のMERGEFIELD.docx」の複合フィールドへメモリ上だけで置き換えました。元ファイル・保存済みテストデータは変更していません。
* 現行の固定DOCXには繰り返しセクションと複合フィールドを併せ持つものがなく、明細のMERGEFIELDテストは単純形式を使用しています。この再現確認は既存テストの成功とは別で、まだ回帰テストにはしていません。
* 今回の差分に起因する問題ではなく、RS-03の通常項目の検索範囲とも別です。修正前に固定データと公開APIのRedを追加し、別経路でも同じ項目の現在値を扱う契約を確認します。状態共有の範囲や、表示要素を再取得する設計はその後に検討します。

### 追加の小さな整理候補

* `MSBuild連携テストプロジェクト.AddPowerShellPackageReferenceSample`は、パッケージ情報の取得、復元設定、利用プロジェクト、共用ライブラリ利用アプリ、実行用コード、PowerShellの準備を一つのメソッドに含みます。汎用ビルダーにはせず、復元設定や利用アプリの作成を個別のメソッドへ分けると、呼び出し元から準備の流れを追いやすくなります。テスト本文の仕様やサンプル種別は隠しません。
* `コード生成名前付き項目のテスト.cs`のCRを含むTagのテストには、Red時点の「現状は…生の改行が入ります」というコメントが残っています。現在はエスケープ済みなので、確認している仕様の説明へ訂正する候補です。

## 当時の同等性確認

アクセサー部品の共通化前後で固定DOCX 146件を比較しました。生成できた144件のC#ソースはSHA-256が一致し、不正入力2件の例外型も一致しました。Wordでの表示・編集は確認していません。

## 全体レビュー（2026-10-23）

### 対象と結論

基準は `0d56672` と、開始時から存在するコード生成型構造テストのSkip解除1件です。
今回は改善点の一覧化だけを行い、製品コード・既存テスト・仕様・開発規則は変更していません。
下記の候補をすべて実装する決定や、次版の必須要件を追加する決定ではありません。

* 製品C#全36ファイル・4,085行、テスト／テスト補助C#全28ファイル・12,055行を分担して全行確認しました。関連するプロジェクト、props/targets、スクリプト、CI、README、チュートリアル、仕様・計画・AI指示、直近のGit履歴も照合しました。
* 観点は、公開契約、境界値・例外、副作用・所有権、OOXMLの意味、コード生成と診断、配布・ビルド、テストの観測範囲、責務・重複・読みやすさ、性能、文書と開発再開の整合です。
* 既存テストにない入力で読み取り値・生成型・リソース解放などの問題を再現しました。
* 大規模な継承再編や公開抽象化を増やす根拠は見つかりませんでした。まず振る舞いの不足をRedで扱い、その後に小さな共通化を行う順序が適切です。

優先度は、P1＝次の修正で優先したい誤った結果・解放漏れ、P2＝対応範囲内の境界や品質保証、P3＝整理・計測候補です。
「再現済み」は記載した入力・経路で確認したという意味で、同系統の全パターンやWord上の描画まで保証するものではありません。

### 振る舞いの改善候補

#### B01 / P1：Open失敗直後に元ファイルの束縛が残る — 新規・再現済み

* 対象：[Document.cs](../CSharp/src/DocumentAsData/Document.cs) の57–72行、312行付近。
* ZIPとして成立するDOCXの `word/document.xml` だけを途中で切断して開くと、`XmlException` の直後に排他Openが `IOException` になります。Documentが返らないため、呼び出し側からDisposeできません。
* `DocumentSession.Open` の完了後、Documentの初期化でXMLを遅延読み込みする際の例外に解放経路がありません。プロセス終了後には排他Openできました。永久リークやGC後も残るとは断定しません。
* 検証観点：破損XMLによるOpen失敗直後にも排他Openできること。既存の空ファイル・検証エラー時の解放テストを弱めず、例外の発生段階を追加します。
* 関連する未確認箇所：131行付近のValidator自体が例外を投げる経路。同じ解放不足がコード上にありますが、こちらの実行再現は完了していません。

#### B02 / P1：明細型が文書全体のData型を隠す — 既知RS-02の実害を新たに再現

* 対象：[DocumentWrapperComponents.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs) の103、139、153行付近。
* `repeatingTemplate.docx` で `NameMappings["Items"] = "RepeatingTemplate"` とすると、診断なしでコンパイルできます。しかし `Read()` の戻り型と `Replace()` の引数型が、外側の `Generated.RepeatingTemplateData` ではなく、文書型内の同名明細型になります。実際のRead結果も明細の `ItemName` を持ちます。
* 検証観点：この名前配置でも、生成文書のReadが文書全体のData型を返すこと。名前衝突を拒否する契約にする場合は、その判断を先に確認します。コンパイル成功だけでは検証できない項目です。

#### B03 / P1：placeholder=falseの内容を空として読む — 新規・再現済み

* 対象：[TextContentControl.cs](../CSharp/src/DocumentAsData/TextContentControl.cs) の169–170行。
* 値のある文字列Content Controlへ `<w:showingPlcHdr w:val="false"/>` を付けると、Validatorエラー0件でも `Text` は空文字です。現在は要素の存在だけを見ています。
* [ShowingPlaceholderの規則](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.wordprocessing.showingplaceholder?view=openxml-3.0.1)では、trueの場合だけplaceholderとして扱います。
* 検証観点：false指定では元の文字列を取得すること。要素省略・trueの既存契約は維持します。

#### B04 / P2：`@`付きの元Tagと生成名が同じ場合に対応付け属性が欠ける — 新規・再現済み

* 対象：[DocumentWrapperComponents.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs) の316–320行。
* Tagを `@CustomerName` とし、辞書でも同じ生成名を指定すると、直接プロパティは値を読めますが、生成Data経由のReadは `InvalidOperationException` になります。診断・コンパイルは成功します。
* ソース上の名前が等しいため属性を省略しますが、C#のメタデータ上では `@` が除かれます。既存のUnicode書式文字への対処では捕捉できません。
* 検証観点：この名前設定で生成Dataへ値を読み込めること。Replaceも同じ対応付けを使うことはコード確認済みですが、今回の実行はReadです。

#### B05 / P2：CheckBoxの合法な状態省略を読めない — 新規・再現済み

* 対象：[CheckBox.cs](../CSharp/src/DocumentAsData/CheckBox.cs) の44、65–66、101–103行。
* `w14:checked` 要素なしではgetterが例外、`<w14:checked/>` のval省略ではfalseになります。どちらの入力もOffice 2010のValidatorエラーは0件です。
* [CT_SdtCheckbox](https://learn.microsoft.com/en-us/openspecs/office_standards/ms-docx/d4682d85-ae4d-48a7-8376-ec2448ae7e35)では要素省略がfalse、[CT_OnOff](https://learn.microsoft.com/en-us/openspecs/office_standards/ms-docx/173a98b1-92a5-4dd8-a0be-0614b1cb6606)では要素あり・val省略がtrueです。
* 検証観点：この二つの入力を別々に確認します。要素省略時のsetterは追加の確認対象であり、今回実行済みではありません。

#### B06 / P2：CheckBoxの表示記号省略で状態だけ変更して失敗する — 新規・再現済み


* 対象：[CheckBox.cs](../CSharp/src/DocumentAsData/CheckBox.cs) の49–53、79–94行。
* 未チェックの入力で `checkedState` のvalを省略しtrue設定すると、例外を投げますが、チェック状態はtrue、保存表示は `☐` のままです。入力のValidatorエラーは0件でした。
* [CheckedStateの規則](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.office2010.word.checkedstate?view=openxml-3.0.1)には省略時の記号U+2612が定義されています。
* 検証観点：この合法な省略入力への設定が成功し、状態と表示がtrue／`☒`になること。unchecked側と要素全体の省略は別の未確認観点です。任意の例外に対する完全なロールバックをここから要求するものではありません。

#### B07 / P2：CheckBoxの表示記号用フォントを反映しない — XMLで再現、Word表示は未確認


* 対象：[CheckBox.cs](../CSharp/src/DocumentAsData/CheckBox.cs) の52、79–83行。
* checkedStateを `font="Wingdings", val="00FC"`、元の表示runをMS Gothicとしてtrue設定すると、保存文字はU+00FCの `ü`、runのフォントはMS Gothicのままです。入力のValidatorエラーは0件です。
* 表示記号はコードポイントとフォントの組で指定されます。[CheckedStateのfont属性](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.office2010.word.checkedstate?view=openxml-3.0.1)
* 未確認：異なる記号フォントを持つ入力について、Wordが保存値をどう補正・表示するか。文字だけの更新と、保存表示の整合を区別します。

#### B08 / P2：日付設定後にもplaceholder指定が残る — 未保証範囲を具体化


* 対象：[DatePicker.cs](../CSharp/src/DocumentAsData/DatePicker.cs) の62–65行。
* 未入力の日付選択へ `w:showingPlcHdr` を付けて日時設定すると、fullDateと表示文字は更新されますが、placeholder指定はtrueのままです。入力のValidatorエラーは0件でした。
* 既存の未入力テストはコメントでplaceholderを対象外としています。既存テストの期待値違反とせず、公開説明の「未入力でも設定できる」に関連する保証の不足として扱います。
* 検証観点：保存XMLの日時・表示・placeholder解除。Word上の表示・編集結果は調査時点で未確認です。[placeholder指定の意味](https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.wordprocessing.showingplaceholder?view=openxml-3.0.1)

#### B09 / P2：明細複製時にIDがオーバーフローし重複する — 既知の上限候補を再現済みに更新


* 対象：[RepeatingSectionItem.cs](../CSharp/src/DocumentAsData/RepeatingSectionItem.cs) の74–78行。
* 既存IDに `2147483647` と `-2147483648` がある2明細を3明細へ増やすと、加算で負数へ回り、既存の `-2147483648` と重複しました。入力・出力ともOffice 2013のValidatorエラーは0件です。
* 検証観点：この入力でも保存後のIDが一意であること。既存のID一意性契約の境界値であり、任意構造の複製対応を広げる話ではありません。

#### B10 / P2：生成先スコープと名前診断の範囲が一致しない — 一部既知RS-02・再現済み

対象：[GeneratedNameDiagnostics.cs](../CSharp/src/DocumentAsData.CodeGeneration/GeneratedNameDiagnostics.cs) の45–63、87–89、103–109行。

| 入力 | 診断API | 生成コードの実結果 |
| --- | --- | --- |
| `repeatingKinds.docx`、`Code → ItemName` | エラーなし | 明細のMERGEFIELDと文字列項目が重複しCS0102 |
| `repeatingTemplate.docx`、`ItemName → ItemsData` | エラーなし | 明細型自身とプロパティが同名になりCS0542 |
| `repeatingSections.docx`、`Options → ItemsData` | エラーなし | 外側Documentで明細型とセクションプロパティが衝突しCS0102 |
| `repeatingTemplate.docx`、`ItemName → Read` | 予約名エラー | 明細DataのReadプロパティは警告なしでコンパイル可能 |

明細の診断は文字列Content Controlだけを対象としますが、生成は4種類を扱います。また、文書型の予約名を明細型にも一律に適用しています。
生成先と衝突の種類は独立した検証条件です。明細のReadもポリシーとして一律予約したいのかは確認し、C#上の衝突があることと混同しません。

#### B11 / P2：項目名の改行で生成C#が壊れる — 一部既知・再現済み

* 対象：[DocumentWrapperComponents.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs) の282、303、334、362、384、447–463行付近。
* CheckBoxのTag `Agree\rment` はコメントの行を分断し、CS1519等になります。文字列Content ControlのTagにU+0085・U+2028・U+2029を含めた3ケースも、文字列リテラル等が分断されCS1010等になります。診断APIはいずれもエラーなしでした。
* 検証観点：CRのあるCheckBox名と、Unicode改行のある文字列項目名を区別して生成・読み取りを確認します。CR差は以前の未検証指摘、Unicode改行は今回の追加確認です。

#### B12 / P3：生成XMLコメントのエスケープと検証が不十分 — 一部既知・再現済み

* 対象：[DocumentWrapperComponents.cs](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs) の282、406、468行付近、[GeneratedSourceCompiler.cs](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/GeneratedSourceCompiler.cs) の20–40行。
* CheckBoxの `Agree&ment`、文字列Content Controlの `Customer<Name` は、XMLコメント診断を有効にするとCS1570になります。通常のコンパイルは成功するため、警告を見ない生成テストでは見逃します。
* 検証観点：既存のコメントテストの方法で診断を確認します。C#リテラルとXMLコメントは異なる出力形式です。必要なケースを固定した後、それぞれの用途内で処理を共通化します。

### ビルド・検証の改善候補

| ID・優先度 | 確認した内容・根拠 | 次の作業 |
| --- | --- | --- |
| V01 / P2 / 再現済み | [Normalize-ChangedTextFiles.ps1](../scripts/Normalize-ChangedTextFiles.ps1) の14行付近。存在しないGIT_DIRを子プロセスへ指定すると、Gitは失敗しても `-Check -IncludeUntracked` が終了0になる | Git失敗時は正規化検査も非0になるRed。対象0件の正常状態と取得失敗を区別 |
| V02 / P2 / 静的確認 | [Prepare-Release.ps1](../CSharp/scripts/Prepare-Release.ps1) の49行。VS追加検証の「パッケージ」というテスト名フィルターが、共用ライブラリ配布テスト2件を選ばない。通常の全テストでは実行される | 役割を表すTrait等で選択し、追加検証の対象に2件が含まれることを確認 |
| V03 / P2 / 構成確認・差異の影響は未検証 | [MSBuild連携テストプロジェクト.cs](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs) の30–33、634–636行。OS一時領域を子プロセスの作業場所にし、global.jsonを引き継がない | 子プロセスのSDKも記録し、どのSDKを試験対象にするか固定。今回の指定SDK不在と、テスト用子プロセスの選択問題は別件 |
| V04 / P3 / 構成確認 | Releaseスクリプト35–43行と[CI](../.github/workflows/verify.yml)は増分ビルド・formatのseverity warn。開発規則の非増分解析・SARIF確認・severity infoとは保証範囲が異なる | 既知の診断をどう受容するか明示して検査経路を整理。診断をゼロにするためだけの実装変更はしない |
| V05 / P3 / 静的確認 | MSBuild連携の補助648行付近は子プロセスを無期限に待つ。途中停止時のタイムアウト・途中出力回収がない | テスト実行環境の責務として期限を決め、停止する子プロセスでRed。今回の接続待ち失敗の原因と断定しない |

追加調査に留める点：別ディレクトリからのMSBuildで相対DOCXパスがどう解決されるか、および異なるディレクトリの同名DOCXを同じ名前空間で同時生成・コンパイルした場合です。
既存の同名ファイルテストは生成先パスの区別までを確認しています。今回、実MSBuildでの再現までは行っていないため、確定不具合には数えません。

### 文書・運用の改善候補

#### D01 / P2：現在状態と履歴を分けて同期する — 確認済み

* [機能リファレンス](../docs/reference.md) の420行には0.4.0時点の制約が残ります。公開済み0.4.0の説明と開発中の対応状況を明示的に分け、過去のCHANGELOGを現状へ書き換えないようにします。
* `DocumentItemScopes` のクラス説明、Validationの76・111行付近、コード生成名前付き項目テストの653行付近にも、現行コードと異なる説明があります。

#### D02 / P2：AI指示の参照先・担当範囲を整理する — 確認済みの記述差

* [run.md](../docs/ai-instructions/tdd-context/run.md) は候補を `docs/development-candidates.md` に記録するよう指定しますが、そのファイルはありません。AI-DLCでは既存の開発コンテキストと計画文書を使う方針です。新しい記録先を増やす前に正本を統一します。
* AGENTSの再開用記録の読み込み指示と、Greenへ将来候補・却下案を渡さない規則の担当範囲を明確にします。進行役が全体記録を読み、担当には必要な確定契約だけ渡す整理が候補です。
* C#指示113行が全テスト省略条件をTDD文書へ委ねますが、`tdd.md` は索引であり、参照先には以前の「論理的に影響がない場合だけ省略し理由を報告」という具体条件が揃っていません。全テスト原則そのものは残っています。
* Skillの「各工程に新しい担当」とrun.mdの「Red/Refactorは同領域なら継続可」の表現、工程文書内の重複文も揃えられます。TDDのRed/Green/Refactorの役割を変更する提案ではありません。
* [テスト記述方針](../docs/testing-style.md)はWorkbook・Table等の移植元の例が中心です。共有ルールとして残す箇所と、DocumentAsDataの実在APIで示す代表例を区別すると、存在しないAPIを実装の前提にする誤りを減らせます。

### 振る舞いを変えない整理候補

| ID・優先度 | 対象 | 整理の方向・維持すること |
| --- | --- | --- |
| R01 / P3 | [GenerateDocumentAsData.cs](../CSharp/src/DocumentAsData.Build/GenerateDocumentAsData.cs) の77–98行 | 診断と生成で同じDOCXを別々に開く。公開APIを増やさず、1回の解析を内部で共有できる。例外・診断順序・所有権を維持する。速度改善量は未計測 |
| R02 / P3 | [Validation](../CSharp/src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs) の130–144行 | `section.Items[0]` を4回取得し、その都度明細一覧を作る。生成宣言側と同様に最初の明細を一度受け取る。複数回使う意味のある一時変数であり、無条件な変数削除とは逆の改善 |
| R03 / P3 / 既知 | [MSBuild連携テスト補助](../CSharp/tests/DocumentAsData.CodeGeneration.Tests/テスト補助/MSBuild連携テストプロジェクト.cs) の97行からのサンプル準備 | 復元設定・利用プロジェクト・アプリ・実行準備を意味のあるメソッドへ分ける。テスト本文の意図を隠す汎用ビルダーにはしない |

### 計測してから判断する候補

* **P01 / P3：削除された要素のキャッシュ寿命。** [OpenXmlElementCache.cs](../CSharp/src/DocumentAsData/OpenXmlElementCache.cs) は強参照Dictionaryです。明細の増減と取得を長時間繰り返す場合、削除した要素とwrapperがDocumentの生存中に残る構造です。保持量は未計測。同じ要素のwrapper共有という修正済みの契約を崩さず検討します。
* **P02 / P3：一操作内の繰り返し走査。** [DocumentObjectMapper.cs](../CSharp/src/DocumentAsData/DocumentObjectMapper.cs) はプロパティごとに全種類の名前列挙・識別子化を行い、明細追加は1件ごとに文書全体の最大IDを走査します。多数項目・多数明細で計測し、必要なら操作内だけ再利用します。可変文書へ長寿命キャッシュを追加することや、性能を理由にテストを減らすことは先に決めません。
* **大規模DOCXの逐次処理（2026-11-25、検討候補）。** 文書パーツ全体のDOM展開を避け、`OpenXmlReader`／`OpenXmlWriter` で本文XMLを逐次処理する方式を比較する。[Microsoft LearnのWord向けSAX例](https://learn.microsoft.com/en-us/office/open-xml/word/how-to-replace-text-in-a-word-document-with-sax)は更新後のパーツを `MemoryStream` に保持する。読み込みと書き込みを分けて、パッケージや出力のバッファを含むピークメモリと処理時間を現行方式と比較し、書式・フィールド・繰り返し明細の契約を維持できる範囲と実装費用から採否を判断する。対象操作と効果は未確認。現行の一括 `Read`／`Replace` とは別の性能候補で、Ruby版・TypeScript版の完成条件には含めない。
* **繰り返し明細向けLINQプロバイダー（2026-11-25、検討候補）。** 上記の逐次読み取りに続けて検討する。必要な項目だけを取り出し、条件と件数上限を可能な範囲で読み取り中に適用して、結果に含まれない明細のオブジェクト化を避けられるか確認する。既存の `Read<T>()` の結果に通常のLINQを適用する場合と比較し、ピークメモリ、処理時間、オブジェクトへ変換した明細数、対応可能なクエリから効果と実装費用を評価する。効果が費用に見合わなければ見送る。公開APIと対応演算は未決定で、Ruby版・TypeScript版の完成条件には含めない。

### 新たな不具合・追加要件に数えないもの

* 汎用Read/Replaceと生成プロパティの検索・同名解決の違いは、利用場面の違いを理由に確認済みの契約です。
* RS-01の途中失敗時の状態、RS-07のOffice 2013検証、明細0件、入れ子・任意構造の複製は、既存の計画・Skipで管理します。今回の発見として重複計上しません。
* MERGEFIELDの単純／複合形式、DocumentSessionとCopyOnWriteStream、読み取り／書き込みの対応付けには異なる変更理由があります。見かけの重複だけで統合しません。
* DTOのindexer・非public setter、任意のReplace失敗の原子性は、期待する契約を今回確定していません。挙動を見ただけで新仕様にしません。
* 大規模な継承再編、ODT、レンダリング、全書式対応など、ロードマップを先へ広げる提案は含めません。

### 今回の検証結果と限界

* **成功：診断ビルド。** 指定SDK 10.0.302はこのPCになく、標準のSDK選択は失敗しました。global.jsonは変更せず、インストール済み10.0.401のMSBuild.dllを直接指定し、Rebuild・共有コンパイラー無効・コードスタイル解析・SARIF出力を有効にして全プロジェクトを検証しました。指定SDKでの再現確認ではありません。
* MSBuildのVSTestを直列実行した際、制限環境内ではtesthostとの接続がタイムアウトしました。必要な権限で再実行すると接続できました。
* **確認済み：SARIF。** 未抑制の情報診断はCA1816（Document.Dispose）とxUnit1004（5件のSkip）。生成された正規表現のCS0162/CS0164、意図的なテスト用メンバーのCA1822にはソース内抑制があります。隠れた警告を無視して「診断が全てゼロ」とはしていません。
* **実行できず：format検査。** `--verify-no-changes --severity info` は、制限環境内ではパイプ接続拒否、権限を変えた再試行では指定SDK不足で解析開始前に失敗しました。書式検査成功とは報告しません。SDK導入・設定変更は本レビューでは行いません。
* **成功：独立した再現確認。** Coreの8ケースとコード生成の13ケースで上記結果を確認しました。Coreのstyles破損の補助ケース1件は入力準備に失敗したため、証拠に使っていません。入力は既存固定DOCXの一時コピーだけを変更しました。これらは調査用プログラムであり、正式な回帰テストを追加したことにはなりません。
* **確認済み：サンプルの静的整合。** READMEとチュートリアルの全19コードブロックをAPIと照合し、参照する3固定DOCXの項目名・初期値も一致しました。サンプルそのものの実コンパイル・実行、公開NuGetとURLの現在状態は未確認です。
* **未実施：** 全158固定DOCXの全XML要素・Word表示を個別に確認する作業、Word／LibreOfficeの描画・編集確認、性能・メモリ測定、OS横断・Blazor実機検証、外部の脆弱性データベースによる依存監査、GitHub上のCI再実行。ソース全行確認は、全入力や全実行環境を網羅したという意味ではありません。

本レビューで追加した追跡対象の変更は、本記録と開発コンテキストだけです。開始時からのテスト差分は別に残っています。コミット・push・バージョン変更・公開は行っていません。
