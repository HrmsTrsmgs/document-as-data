# 繰り返しセクションの作業計画

## 仕様と記録の参照先

利用方法と対応範囲は[機能リファレンス](../docs/reference.md#繰り返しセクション)、検証済みの挙動はテストを参照してください。ここでは設計上の選択、調査の観測結果、固定データの由来を残します。調査時点の観測は現行の仕様を保証しません。この作業ツリーと後続の `origin/main` の差、確定・未決・観測の区別は[索引](README.md#仕様判断の状態と参照時の注意)を参照してください。以下の「現在」「未対応」は調査当時の記述です。

## 今回の範囲

Word側で繰り返しセクションとして設定された領域を、明細のコレクションとして扱います。
明細が1件でも、複数件用のAPIであることは変わりません。
単に同じTagが複数ある文書から、繰り返しを推測する機能ではありません。

```csharp
var section = document.RepeatingSections["Items"];
var name = section.Items[0].ContentControls["ItemName"].Text;

var data = section.Read<ItemData>().ToArray();
data[0].ItemName = "変更後";
section.Replace(data);
```

* `RepeatingSections` は繰り返し全体のTagで検索します。
* `Items` は文書順の明細です。明細自身にTagがあることは要求しません。
* 明細内には既存の `ContentControls`、`MergeFields`、`CheckBoxes`、`DatePickers` に対応する検索範囲を持たせます。
* 異なる明細の同じTagは区別します。同じ明細内のTag重複はエラーにします。
* `Read<T>()` は各明細を自作クラスへ対応付けます。`Replace<T>(IEnumerable<T>)` は内容と件数を置き換えます。
* 型付きコード生成では `RepeatingSection<T>` を返すプロパティから、明細データの列挙と `Replace` ができます。取得した明細データの変更は、`Replace` するまで文書へ反映されません。

## 一件用APIとの比較

既存の `document.ContentControls["ItemName"]` は文書全体から検索します。
繰り返しの内側でも、そのTagが文書全体で1件なら取得でき、複数なら例外になります。
新APIは明細ごとに検索します。既存APIの検索範囲を暗黙に変える計画にはしていません。

生成されたテンプレート専用プロパティでは、文書直下と明細内の同名項目を区別して読み書きできます。文字列Content Control・MERGEFIELD・チェックボックス・日付選択の4種類を確認しています。
文字列Content ControlとMERGEFIELDを相互に代用する検索も、繰り返しセクション内を対象にしません。文書全体を検索する低レイヤーのコレクションや、生成Data経由のRead／Replaceとは異なる契約です。

## テスト範囲の考え方

既存の値変換やファイル・Stream保存の全組み合わせは重ねず、既存の読み書き機能が明細の検索範囲に正しく接続されることを確認する方針としました。

## 設計上の選択と当初の対象範囲

* `Replace` には明細を1件以上渡します。0件は既存明細を保持して `ArgumentException` を投げます。この契約を維持するため、0件の保存形式や再追加用のひな型を導入する案は採用しませんでした。
* 文書全体の `Read<T>()` と `Replace(data)` にリストプロパティを対応付ける機能は、明細APIが成立した後に検討します。生成Documentの `Read()` と `Replace(data)` に明細リストを組み込むことも、今回の計画には含めていません。
* 繰り返しセクションの入れ子、明細ごとに異なる項目構成、画像・ブックマーク等を含む任意の文書構造の複製は、今回の基本対応には含めていません。将来対応時には、対応する範囲と拒否の契約も明示的にレビューします。
* 個別の `Add`・`Remove` APIはまだ計画していません。まず件数を指定した `Replace` を対象にします。
* XMLマッピングされたセクションは、連結先を同期せず、文字列項目を読み書きする際の拒否をRead・Replace経由でも確認しています。

## 固定テストデータ

テスト実行時にDOCXを生成しません。以下の10ファイルを追加し、既存の「繰り返しセクションのContent Control.docx」（明細1件）と併用します。
いずれもOOXMLの構造を確認するための最小データです。Open XML SDKのOffice 2013向け検証でエラーがないことを確認しました。Wordでの表示・編集確認は未実施です。

| ファイル名 | 内容 |
| --- | --- |
| 繰り返しセクションに2件の明細.docx | Itemsに2件。各明細のItemNameは商品A・商品B |
| 異なるTagの繰り返しセクション.docx | ItemsとOptionsがこの順で存在 |
| 同じTagの繰り返しセクション.docx | ItemsというTagのセクションが2つ存在 |
| Tagなしを含む繰り返しセクション.docx | Itemsと、Tagのないセクション |
| 明細の内外に同じTag.docx | 外側のItemNameと、Items内の2件のItemName |
| 1件の明細内に同じTag.docx | 明細1件の中にItemNameが2つ存在 |
| 明細に4種類の項目.docx | 各明細にItemName、MERGEFIELDのCode、Agreement、DeliveryDate。チェックは両方true |
| 繰り返しセクションの明細に項目が不足.docx | 1件目にItemNameがあり、2件目にはない |
| 表行を繰り返す2件の明細.docx | 見出し行、太字の明細2行、表外の後書き。Content Controlの識別ID付き |
| XMLマッピングされた繰り返しセクション.docx | 外側のItemsにdataBindingがあり、内側のItemName自体にはない。Custom XML部品を含む |

コード生成テストからはプロジェクトのリンクで同じ固定ファイルを参照し、データを二重管理しません。
そこで使用する `repeatingTemplate.docx` 等の名前は、生成型名を固定するためのリンク名です。

## 精査で確認した残課題

以下は精査で確認した再現条件と判断です。RS-04では個別の生成プロパティと汎用Read／Replaceの検索範囲の違いを確かめるため、Replaceの入力データをReadとは独立して準備します。

#### 追加固定データ

コード生成テストの`TestData/コード生成/`へ以下の10ファイルを追加しました。各テストは保存済みファイルを使い、実行中に生成・改変しません。

| ファイル名 | 既存データとの差 |
| --- | --- |
| Itemsセクションだけ不足しItemNameは通常項目に存在.docx | 「明細の内外に同じTag」からItemsセクションだけを削除。通常のItemNameは残す |
| 通常の文字列ContentControlだけ不足し同名は明細内に存在.docx | 通常のItemNameだけを削除。Items内の2件は残す |
| 通常のMERGEFIELDだけ不足し同名は明細内に存在.docx | 通常のCodeだけを削除。Items内の2件は残す |
| 通常のCheckBoxだけ不足し同名は明細内に存在.docx | 通常のAgreementだけを削除。Items内の2件は残す |
| 通常のDatePickerだけ不足し同名は明細内に存在.docx | 通常のDeliveryDateだけを削除。Items内の2件は残す |
| 2件目の明細だけMERGEFIELDが不足.docx | 「明細に4種類の項目」から2件目のCodeだけを削除 |
| 2件目の明細だけCheckBoxが不足.docx | 同じ文書から2件目のAgreementだけを削除 |
| 2件目の明細だけDatePickerが不足.docx | 同じ文書から2件目のDeliveryDateだけを削除 |
| 2件目のItemNameをMERGEFIELDで代用.docx | 同じ文書の2件目のItemNameだけを単純MERGEFIELDへ置換。値は商品Bのまま |
| 2件目のCodeを文字列ContentControlで代用.docx | 同じ文書の2件目のCodeだけを文字列Content Controlへ置換。値はB001のまま |

Coreテストの`TestData/`には「セクション名の値が欠落した不正な繰り返しセクション.docx」を追加しました。
正常な2件の明細を持つ文書から、`w15:sectionTitle`の必須属性`w:val`だけを除いた意図的な不正データです。Tagの不足を試す文書ではありません。`mc:Ignorable="w14 w15"`があるため、古いOffice世代を対象にした検証では不正な要素ごと無視され得るケースを確認します。

11ファイルは各約1.1〜1.5KBの構造確認用DOCXです。Open XML SDKのOffice 2013向け検証で正常な10件はエラー0件、不正な1件は`sectionTitle`の`val`不足だけがエラーになることを確認しました。Word上での表示・編集は未確認です。

### RS-01：Replace失敗時に残る変更

* 確認済み：[RepeatingSection.Replace](../src/DocumentAsData/RepeatingSection.cs)は、入力を配列化した後、明細の件数を変更してから各明細へ順番に値を書き込みます。途中で失敗した際に、既に行った件数変更や値の変更を戻す処理はありません。今回のリファクタリング前からの処理順序です。
* 未確認：[既存テスト](../tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs)にはXMLマッピングされたセクションのReplace拒否がありますが、例外後の件数・値・構造がどう残るかは検証していません。件数変更を伴う失敗や、途中の明細での失敗も対象外です。
* 要判断：失敗時に変更を残さない契約にするか、部分変更を許容して呼び出し側へ明示するか。ロールバックを既定の要件と決めつけず、期待する失敗後の状態を決めてからテストにします。

### RS-02：生成診断の検索範囲と対象名

* 変更前に確認した問題：[GenerateDiagnostics](../src/DocumentAsData.CodeGeneration/DocumentWrapperGenerator.cs)は4種類の項目名を文書全体でまとめて診断していたため、異なる明細の同名も衝突と判定していました。現在は文字列Content Controlだけ各セクションの最初の明細を診断し、MERGEFIELD・CheckBox・DatePickerは明細内を診断対象から外して、それぞれ別明細間の誤診断を解消しています。明細内の後者3種類の重複を引き続き検出できるかは未確認です。
* 確認済み：セクションから生成するプロパティ名は文書直下の項目と同じ範囲で診断し、通常項目や`RepeatingSections`との衝突を検出します。異なるセクションが同じ明細データ型名を生成する場合も診断します。
* 確認済み：通常項目と明細の文字列Content Controlが同名でも、別の生成データ型に属するため衝突と診断しません。
* 未確認：生成されるすべての型名の衝突を検出することまでは保証していません。
* [コード生成診断のテスト](../tests/DocumentAsData.CodeGeneration.Tests/コード生成診断のテスト.cs)では、異なる二つのセクションから異なる明細データ型名を生成する場合に衝突と診断しないことを確認します。

### RS-03：文書直下の生成プロパティの検索範囲

* 確認した挙動：[生成プロパティ](../src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.cs)の4種類すべてで、getterとsetterが明細内を除外します。文字列項目の優先検索・代替検索の両方を対象とし、通常項目だけを変更して明細内の値を保持することを確認しました。
書き込み結果は既存の低レイヤーAPIで文書順の全項目の値を検証します。代替項目のテストでは通常項目だけのテンプレートから生成し、テンプレートの構造の差と明細ごとの必須項目検査（RS-06）を区別します。

#### RS-03の追加固定データ

`tests/DocumentAsData.Tests/TestData/` に以下の5件を保存し、コード生成テストへリンクしました。明細を通常項目より前に配置し、文書順の先頭を選ぶだけでは通常項目を選べないデータにしています。
いずれも構造確認用の最小OOXMLで、Open XML ValidatorのOffice 2013向け検証でエラーがないことと、既存APIから初期値・明細件数を読めることを確認しました。Word上の表示・編集は未確認です。テスト実行時には生成しません。

| ファイル名 | 通常項目と明細の内容 |
| --- | --- |
| 明細の内外に同名のMERGEFIELD.docx | Code。通常は「文書全体のコード」、明細2件はA001・B001 |
| 明細の内外に同名のCheckBox.docx | Agreement。通常はtrue、明細2件はfalse・true |
| 明細の内外に同名のDatePicker.docx | DeliveryDate。通常は2026-10-01、明細2件は2026-09-26・27。全てUTCの0時 |
| 通常は文字列Content Control 明細は同名の2種類.docx | 通常はCustomerNameの文字列Content Control。明細1件に同名の文字列Content ControlとMERGEFIELD |
| 通常はMERGEFIELD 明細は同名の2種類.docx | 通常はCustomerNameのMERGEFIELD。明細1件に同名の文字列Content ControlとMERGEFIELD |

### RS-04：生成Data経由の通常項目と明細内の同名

* 確認済み：生成Data型から明細内項目は除外していますが、生成Documentの`Read()`／`Replace(data)`は、文書全体を検索する[既存のオブジェクト対応付け](../src/DocumentAsData/DocumentObjectMapper.cs)へ委譲します。
* 確認した挙動：通常項目と明細内項目が同名の場合、生成Data経由のReadとReplaceは重複として`InvalidOperationException`を投げます。文字列Content Control・MERGEFIELD・CheckBox・DatePickerで同じ制約を確認しています。RS-03の個別プロパティとは別の経路です。
* 扱い：生成プロパティと汎用Read/Replaceの用途を区別する既存方針を、ここで変更しません。まず現行の制約と利用例を確認します。生成Dataの検索範囲を通常項目に限定する変更は未合意です。明細リストをDataへ追加する話とも区別します。

### RS-05：型付きOpenでセクション・通常項目の不足を独立に確認できていない

* 確認した挙動：[セクション不足の既存テスト](../tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs)では、セクションだけでなく内側の`ItemName`も不足していました。新しい固定データでは通常の`ItemName`を残して`Items`セクションだけを除き、セクション自体の不足を独立に確認しました。Redでは`KeyNotFoundException`が出たため、生成されたOpenの必須項目検査でセクション名を照合し、`DocumentMappingException`を投げるようにしました。
* 確認済み：[文書全体の必須項目検査](../src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs)は、明細内を含む名前で照合し、通常項目の所属位置までは照合していません。
* 未確認：通常項目だけがなくなり同名が明細内に残っている場合です。この観測は調査時点のものです。

### RS-06：明細ごとの必須項目検査の範囲

* 確認済み：[明細別の検査生成](../src/DocumentAsData.CodeGeneration/DocumentWrapperComponents.Validation.cs)は、生成元の最初の明細にある文字列Content Controlを、各明細の文字列Content Controlと照合します。
* 未対応：各明細のMERGEFIELD・CheckBox・DatePickerの不足検査と、文字列Content ControlとMERGEFIELDを置き換えた場合の互換性です。文書全体の名前検査や、生成した値を読み取れるテストでは代替できません。

### RS-07：OpenのOOXML検証バージョンとの整合

* [Document.Openの任意検証](../src/DocumentAsData/Document.cs)をOffice 2013に更新した。繰り返しセクションの要素を検証に含めるため、ファイル版・Stream版で共有する検証器のバージョンを変更した。
* Office 2010では正常な繰り返しセクションを開けたが、セクション名の必須属性が欠落した文書も受理した。SDKで追跡済みDOCX 171件の合否を比較し、Office 2013で結果が変わるのはこの不正文書のみ。0バイトのテストデータ1件はパッケージを開けず比較外。

### その他の未確認事項

* 複製時のContent Control識別IDの境界値と複数追加の確認は[レビュー記録のB09](refactoring-review.md#現在の対応状況)を参照してください。
* 固定データと更新後の文書のWord上の表示・編集は未確認です。SDKの構造検証や再読み込みの成功と、Wordでの確認を区別します。
* 0件の契約、入れ子、任意構造の複製などは、既存の「未決定・今回の対象にしていないこと」を引き継ぎます。この精査で対応範囲を広げたものではありません。
