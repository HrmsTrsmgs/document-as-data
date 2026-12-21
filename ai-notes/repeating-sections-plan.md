# 繰り返しセクションの調査

## 仕様と記録の参照先

利用方法と対応範囲は[機能リファレンス](../docs/reference.md#繰り返しセクション)、検証済みの挙動はテストを参照してください。ここでは設計上の選択、調査の観測結果、固定データの由来を残します。調査時点の観測は現行の仕様を保証しません。この作業ツリーと後続の `origin/main` の差、確定・未決・観測の区別は[索引](README.md#仕様判断の状態と参照時の注意)を参照してください。以下の「現在」「未対応」は調査当時の記述です。

現行の利用方法と制約は[機能リファレンス](../docs/reference.md#繰り返しセクション)を参照してください。ここでは調査で得た再現条件、固定DOCXの由来、未決の論点を残します。今後の対応が合意された作業はポートフォリオ Project #1 の対応項目で確認します。

## テスト範囲の考え方

繰り返し明細の検証では、明細ごとの検索範囲に既存の読み書きが正しく接続されることを確認しました。既存の値変換とパス・Stream入出力の一通りの検証は、Coreの対応するテストが担います。明細を0件へ置き換えられない理由は[設計判断](../docs/design-decisions.md)に記録しています。

XMLマッピングされたセクションでは、配下の文字列項目の読み書きを `Read` と `Replace` から行っても拒否されることを[繰り返しセクションのテスト](../tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs)で確認しています。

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

## 精査で確認した挙動と論点

以下は調査時点の観測と判断です。RS-04では個別の生成プロパティと汎用Read／Replaceの検索範囲の違いを確かめるため、Replaceの入力データをReadとは独立して準備しました。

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

* [RepeatingSection.Replace](../src/DocumentAsData/RepeatingSection.cs)は、入力を配列化し、明細の件数を調整してから各明細へ値を書き込みます。件数調整後に書き込みが失敗しても、そこまでに変更した件数や値を戻す処理はありません。
* 調査時の[テスト](../tests/DocumentAsData.Tests/RepeatingSectionのテスト.cs)では、XMLマッピングされたセクションが例外になることを確認しました。例外後の件数・値・構造と、件数が変わる入力で後続の明細が失敗した場合の状態は未確認です。
* 0.5.0では、既定の置換で必要な書き込み先の不足を検出した場合、件数や値を変更する前に例外を返します。この検査以外の失敗に対するロールバックの要否は未合意です。現行の制約は[機能リファレンス](../docs/reference.md#繰り返しセクションの制約)を参照してください。

### RS-02：生成診断の検索範囲と対象名

* 変更前は4種類の項目名を文書全体でまとめて診断していたため、異なる明細の同名も衝突と判定していました。現在は各セクションの最初の明細の4種類を対象にします。MERGEFIELD・CheckBox・DatePickerの明細内衝突はそれぞれ d179403、f3c23dd、e26caa1 で対応しました。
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

### RS-05：型付きOpenでのセクション・通常項目の不足の検証

* 確認した挙動：[セクション不足の既存テスト](../tests/DocumentAsData.CodeGeneration.Tests/コード生成型構造のテスト.cs)では、セクションだけでなく内側の`ItemName`も不足していました。新しい固定データでは通常の`ItemName`を残して`Items`セクションだけを除き、セクション自体の不足を独立に確認しました。Redでは`KeyNotFoundException`が出たため、生成されたOpenの必須項目検査でセクション名を照合し、`DocumentMappingException`を投げるようにしました。
* 調査当時は明細内の名前でも通常項目の必須条件を満たしていました。e24fa9f で検査を文書直下に限定し、通常項目がなく同名項目が明細のみにある文書は不足として扱います。

### RS-06：明細ごとの必須項目検査の範囲

* 生成元の最初の明細を基準に、実入力の各明細で4種類の必須項目を検査します。文字列Content Controlは f8b649d、MERGEFIELD・CheckBox・DatePickerの不足は 2c78e11、a3196d9、4060427 で確認しました。同じ明細にあれば、文字列Content ControlとMERGEFIELDは互いを代用できます。

### RS-07：OpenのOOXML検証バージョンとの整合

* [Document.Openの任意検証](../src/DocumentAsData/Document.cs)をOffice 2013に更新した。繰り返しセクションの要素を検証に含めるため、ファイル版・Stream版で共有する検証器のバージョンを変更した。
* Office 2010では正常な繰り返しセクションを開けたが、セクション名の必須属性が欠落した文書も受理した。SDKで追跡済みDOCX 171件の合否を比較し、Office 2013で結果が変わるのはこの不正文書のみ。0バイトのテストデータ1件はパッケージを開けず比較外。

### その他の未確認事項

* 複製時のContent Control識別IDの境界値と複数追加の確認は[レビュー記録のB09](refactoring-review.md#現在の対応状況)を参照してください。
* 固定データと更新後の文書のWord上の表示・編集は未確認です。SDKの構造検証や再読み込みの成功と、Wordでの確認を区別します。
* 入れ子、任意構造の複製、個別の明細追加・削除、文書全体のReadまたは生成Data型を使った明細リストの読み取りには、対応を決めた記録がありません。0.5.0で公開された自作データ型を使う[通常項目と明細の一括置換](../docs/reference.md#文書全体と明細をまとめて置換する)とは範囲が異なります。
