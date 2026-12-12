# 機能の概要とリファレンス

[README](../README.md) / [チュートリアル](tutorial.md)

DocumentAsDataは、DOCXの本文に名前を付けた項目とプログラムの間でデータを交換します。
このページではNuGetで公開した0.5.0の機能と制約を説明します。最初の読み書きはチュートリアルから始めてください。

## 使うAPIを選ぶ

| やりたいこと | 使うもの | 特徴 |
| --- | --- | --- |
| テンプレートに合わせたプロパティで読み書きする | 生成された `TemplateDocument` などの型 | 名前の文字列を利用側コードに繰り返さず、補完を使える |
| フォームなどへデータをまとめて渡す | 生成型の `Read()`・`Replace(data)` | 生成されたData型で入出力する |
| 自分で定義したデータ型を使う | `Document.Read<T>()`・`Replace(data)` | プロパティ名や属性で文書項目と対応付ける |
| 実行時に決まる名前で読み書きする | `MergeFields` などのコレクション | 名前やTagで項目を指定する |
| 文書にある項目を調べる | 各コレクションの列挙 | 名前・Tagと現在の値を取り出す |
| 複数件の明細を読み書きする | 生成された `RepeatingSection<T>`・`Document.RepeatingSections` | Wordの繰り返しセクションを明細ごとに扱う。基本対応の範囲は後述 |
| ファイルパスを使わず入出力する | `Document.Open(Stream)`・`SaveAs(Stream)` | 非シーク入力も扱う。出力にはシーク・長さ変更が必要 |
| OOXMLの構造を検証して開く | `Document.Open(..., validate: true)` | 名前の有無や業務データの検査とは別の検証 |

### パッケージ

0.5.0は .NET 11（`net11.0`）が対象で、名前空間は `Marimo.DocumentAsData` です。
ライブラリの実行にWordのインストールは必要ありません。
NuGetからの導入手順と0.4.0からの更新は[README](../README.md)を参照してください。

| パッケージ | 用途 |
| --- | --- |
| `Marimo.DocumentAsData` | 通常の利用に推奨する統合パッケージ。BuildとCoreを導入する |
| `Marimo.DocumentAsData.Build` | ビルド時のコード自動生成。Coreを依存関係に含む。生成器とその依存DLLはtools内に同梱する |
| `Marimo.DocumentAsData.CodeGeneration` | プログラムから生成器を呼ぶ。Coreを依存関係に含む |
| `Marimo.DocumentAsData.Core` | DOCXの読み書き。コード生成を使わない場合はこれだけを参照 |

梱包・ローカルフィードへの登録・確認済みのビルド環境は、[ビルドとリリースの手引き](build-and-release.md) を参照してください。

#### 共用ライブラリで生成する場合

DOCXと生成コードを持つクラスライブラリでは、Coreを通常参照し、Buildを `PrivateAssets="all"` で参照すると、生成用のMSBuild設定を利用アプリへ渡さずに済みます。
例えば次のように設定します。

```xml
<ItemGroup>
  <PackageReference Include="Marimo.DocumentAsData.Core" Version="0.5.0" />
  <PackageReference Include="Marimo.DocumentAsData.Build" Version="0.5.0" PrivateAssets="all" />
  <DocumentAsData Include="template.docx" />
  <EmbeddedResource Include="template.docx" />
</ItemGroup>
```

サーバー／Blazorアプリはこの共用ライブラリをProjectReferenceします。生成は共用ライブラリのビルド時に行い、アプリにはCoreと必要な実行時依存が渡ります。
BuildだけをPrivateAssetsにするとCoreの依存まで隠れるため、上記のCoreの明示参照は省かないでください。
埋め込んだテンプレートをStreamとして開けば、実行時のファイル配置に依存しません。埋め込みやダウンロードは利用側で行います。

統合パッケージは引き続き簡単な導入用に利用できます。`buildTransitive` も維持していますが、対象DOCXがないプロジェクトでは生成タスクを起動しません。
生成APIを直接呼び出す用途では、`Marimo.DocumentAsData.CodeGeneration` を明示的に参照してください。Buildや統合パッケージ経由では生成APIの参照は追加しません。

## 型付きコード生成

### 生成される型

例えば `template.docx` からは、`TemplateDocument` と `TemplateData` が生成されます。
生成名を変更することもできます。

| 生成物 | 役割 |
| --- | --- |
| `TemplateDocument` | `Document` を継承し、文書を直接読み書きするプロパティを公開する |
| `TemplateData` | 文書のデータを保持する通常のオブジェクト。文書とは自動連動しない |

生成Documentの通常項目のプロパティは、文字列・`bool`・`DateTimeOffset` の値を直接公開します。
MERGEFIELDやContent Controlのオブジェクトを取得するためのプロパティではありません。
繰り返しセクションには、明細データを列挙・置換する `RepeatingSection<T>` のプロパティを生成します。

```csharp
using MyDocuments;

using var document = TemplateDocument.Open("template.docx");

// 文書を直接変更します。
document.CustomerName = "株式会社○○";

// Read()の戻り値はTemplateDataです。
var data = document.Read();
data.Address = "東京都…";
document.Replace(data);

document.SaveAs("output.docx");
```

この例では、生成元テンプレートに `CustomerName` と `Address` の文字列項目が必要です。
両方の生成型は `partial` です。追記するコードは別ファイルに置き、生成ファイルは直接編集しないでください。

### 生成型で開く文書の条件

生成Documentの `Open` は、ファイルパスとStreamのどちらでも既定で必須項目を検査します。
生成元に対応する項目が不足していれば `DocumentMappingException` を投げ、例外メッセージに不足した名前と種類を含めます。

既定の `Replace(data)` も、書き込みを始める前にデータ型の各プロパティに対応する書き込み先を確認します。繰り返しセクションそのものや、指定した明細内の書き込み先が欠けている場合も `DocumentMappingException` となり、その呼び出しでは他の項目も変更しません。

ファイルパス版・Stream版とも `allowMissingTargets: true` を指定すると、生成元にあった項目の欠落を許して開けます。この指定で開いた文書の `Replace(data)` は、通常の文字列項目、CheckBox、DatePicker、繰り返しセクションについて、存在する対応先へ書き込み、欠けた対応先を飛ばします。

```csharp
using var document = TemplateDocument.Open("variant.docx", allowMissingTargets: true);
```

欠落を許して開いた場合も、`Read()` に必要な項目が不足していれば読み込みは失敗します。

文字列項目については、同名のMERGEFIELDと文字列Content Controlを互換として扱います。
生成プロパティは生成元と同じ種類を優先し、存在しない場合だけもう一方を使用します。
CheckBoxとDatePickerは、それぞれ同じTagの同じ種類が必要です。
`allowMissingTargets: true` でも、文書直下で互換な対応先がなく、別の種類の通常項目だけが同じ名前で存在する場合は `DocumentMappingException` になります。

生成型の `Read()`・`Replace(data)` は、通常のオブジェクト対応付けを使います。
生成プロパティの「元の種類を優先する」挙動とは異なり、同名のMERGEFIELDと文字列Content Controlが両方あると対応先を決められず例外になります。
テンプレートでは、生成する項目の名前を一意にしておくとこの違いを意識せずに使えます。

必須項目検査は、[OOXMLの検証](#ooxmlの検証)とは別です。生成型のOpenにOOXML検証オプションは生成しません。
繰り返しセクションを含む場合の検査範囲には、[別途制約](#繰り返しセクションの制約)があります。

### MSBuildで自動生成する

SDK形式の利用側プロジェクトで `Marimo.DocumentAsData` を参照し、
生成対象のDOCXを `DocumentAsData` 項目として指定します。
例えば次のように記述します。公開前のパッケージを試す場合は、[ローカルの復元元](build-and-release.md#公開前にローカルパッケージを使う)を設定してください。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <RootNamespace>MyDocuments</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Marimo.DocumentAsData" Version="0.5.0" />
    <DocumentAsData Include="template.docx" />
  </ItemGroup>
</Project>
```

通常ビルドすると、文書の隣に `template.DocumentAsData.g.cs` が生成され、コンパイル対象へ追加されます。
生成コードの名前空間にはプロジェクトの `RootNamespace` を使用します。
パッケージ内のprops/targetsは自動で読み込まれ、DLLパスの指定や手動importは不要です。
`DocumentAsData` をビルドアクションの候補へ登録する設定も含みます。
この例のコード生成には .NET 11 SDKを使用します。Visual Studio版MSBuildの確認範囲は[手引き](build-and-release.md)に記載しています。

#### 名前変換辞書

例えば `template.docx` に対して `template.documentasdata.json` を置きます。

```json
{
  "CustomerName": "ClientName"
}
```

文書と同じディレクトリを優先し、見つからなければプロジェクト直下を探します。
両方の辞書をマージする動作ではありません。
辞書の変更・削除を反映するには通常ビルドを実行してください。
生成名の衝突や不正なJSONは、対象ファイルを示すビルドエラーとして報告します。

異なるフォルダーの同名DOCXは別々の生成ファイルになりますが、同じプロジェクトでは既定の型名が衝突します。例えば次のように、各DOCXの隣の辞書でファイル名の本体を別のC#名へ割り当てると、同じプロジェクトで使えます。

| 入力DOCX | 隣に置く辞書 | 辞書の内容 |
| --- | --- | --- |
| Orders/Master.docx | Orders/Master.documentasdata.json | {"Master":"Orders"} |
| Archive/Master.docx | Archive/Master.documentasdata.json | {"Master":"Archive"} |

#### ビルド・デザイン時・Cleanの動作

| 場面 | 動作 |
| --- | --- |
| 通常ビルド | コンパイル前に生成する。事前に生成ファイルを作る必要はない |
| 同じ生成内容でのビルド | ファイルを書き直さず、更新日時を維持する |
| プロジェクトの項目評価 | 生成済みソースを `Compile` へ登録する。評価だけでは生成しない |
| `DesignTimeBuild=true` | コンパイル経路でも再生成せず、生成済みソースを使う |
| Clean | 現在の `DocumentAsData` 項目に対応する生成ソースだけを削除する。元DOCXと手書きソースは残す |
| 生成対象からDOCXを外した後 | 古い生成ソースをコンパイル対象から除外するが、自動削除はしない |

通常評価とデザイン時の両方で、生成ソースを `DependentUpon` によって元DOCXへ紐付けます。
元DOCXには `LastGenOutput` として生成ファイル名を設定します。
SDK形式プロジェクトの既定の `Compile` 項目との二重登録を避け、生成ソースが `None`・`Content` 項目にも重複しないようにします。
これらのMSBuild連携テストは、Visual Studio全体の画面操作を保証するものではありません。

#### MSBuildタスクを直接利用する場合

通常のパッケージ利用では、この設定は不要です。

`Marimo.DocumentAsData.Build.GenerateDocumentAsData` タスクは、次の入出力を持ちます。

| 名前 | 内容 |
| --- | --- |
| `DocumentFiles` | 生成対象の `ITaskItem[]` |
| `ProjectDirectory` | 名前変換辞書を探すプロジェクトのディレクトリ |
| `RootNamespace` | 生成コードの名前空間。タスク単体の既定値は `Generated` |
| `GeneratedFiles` | 生成したファイルを示す出力項目 |

生成先は文書の隣の `<文書ファイル名の拡張子を除いた部分>.DocumentAsData.g.cs` です。
出力項目には `DependentUpon` と `DesignTimeSharedInput` メタデータを設定します。

ソースから利用する場合は、
`src/DocumentAsData.Build/buildTransitive/Marimo.DocumentAsData.Build.targets` を明示的にimportし、
`DocumentAsDataTaskAssembly` にビルド済みタスクDLLのパスを指定できます。
`DocumentAsData` 項目から `GenerateDocumentAsDataSources` ターゲットで生成します。
PowerShellから `dotnet msbuild` でこのターゲットを呼び出す動作もテストしています。

### プログラムから生成する

`Marimo.DocumentAsData.CodeGeneration` パッケージ、または
`src/DocumentAsData.CodeGeneration/DocumentAsData.CodeGeneration.csproj` を参照します。

```csharp
using System.IO;
using System.Linq;
using Marimo.DocumentAsData.CodeGeneration;

var sources = DocumentWrapperGenerator.GenerateSources(
    "template.docx",
    options => options.Namespace = "MyDocuments");

// 現在は一つの文書から一つのソースが返ります。
File.WriteAllText("Template.DocumentAsData.g.cs", sources.Single());
```

生成ソースをCoreを参照する利用側プロジェクトへ追加し、コンパイルして使います。
この方法では、出力ファイルの保存やビルドへの組み込みは呼び出し側で行います。

#### 生成名を指定する

```csharp
var sources = DocumentWrapperGenerator.GenerateSources(
    "template.docx",
    options =>
    {
        options.Namespace = "MyDocuments";
        options.NameMappings["CustomerName"] = "ClientName";
    });
```

既定の名前空間は `Generated` です。
文書ファイル名や項目名はC#識別子へ変換され、型名には `Document`・`Data` が付きます。
`NameMappings` は自動変換より優先します。キーには生成後の名前ではなく、文書内の元名を指定します。
同じ元名への設定は、項目の種類を区別せず適用されます。辞書そのものを代入することもできます。

生成Dataプロパティ名が元名と異なる場合は `DocumentItemName` 属性が生成され、読み書き先を保持します。
書式文字を含む名前も、コンパイル後の識別子から書式文字が除かれるため、属性で元名を保持します。
文書側の名前やTagを書き換える機能ではありません。

#### 名前の衝突を診断する

`DocumentWrapperGenerator.GenerateDiagnostics(filePath, configure)` は、生成名の重複や
空の生成文書名を診断します。結果の `CodeGenerationDiagnostic` には次の情報があります。

| プロパティ | 内容 |
| --- | --- |
| `IsError` | エラーであるか |
| `GeneratedName` | 診断対象の生成後のC#名 |
| `SourceNames` | その生成名に対応する文書上の元名 |
| `InvalidSourceName` | 有効な文書名へ変換できなかった元名。該当しない場合は `null` |

異なる項目が同じC#名になる場合や、生成型の予約されたメンバー名などと衝突する場合は、
テンプレートまたは `NameMappings` を調整してください。自動で連番を付けて衝突を解消することはしません。
診断と生成には同じ設定を渡します。

`GenerateSources` は診断を自動実行しません。MSBuildタスクは生成前に診断します。
診断はすべてのC#コンパイルエラーを検出する機能ではないため、生成後は利用側プロジェクトでビルドしてください。

#### 0.5.0公開後の診断変更

次の2点は0.5.0公開後に `main` へ取り込んだ変更です。

* 文書型の通常プロパティ名と明細データ型名が衝突する場合に、セクションと通常項目の両方の元名を報告します。
* 同じ繰り返しセクション内で、明細プロパティ同士の衝突と明細データ型名との衝突が同じ診断になる場合は、元名の順を保って1件を返します。別の繰り返しセクションで同じ内容の衝突が起きた場合は、セクションごとに1件ずつ返します。

## オブジェクトとの対応付け

`Document.Read<T>()` は文書から新しいオブジェクトへ読み込み、
`Document.Replace(data)` はオブジェクトのプロパティを文書へ反映します。
生成型の `Read()`・`Replace(data)` もこの対応付けを利用します。

| プロパティの型 | 対応する文書項目 |
| --- | --- |
| `string` | MERGEFIELDまたは文字列Content Control |
| `bool` | チェックボックスContent Control |
| `DateTimeOffset` | 日付選択Content Control |

対応付けの対象となるプロパティがこの表以外の型の場合、`Read<T>()`・`Replace(data)` ともに `DocumentMappingException` になります。
例えば、文字列を代入できる `object` 型も読み込み対象にはしません。

自分で用意する読み込み先のクラスは、引数なしで生成でき、対象プロパティへ値を設定できる形にしてください。
例えば、引数なしのコンストラクターと `public` な `get; set;` を持つクラスを使用します。
`Read<T>()` はpublicなインスタンスプロパティへ読み込み、staticプロパティは変更しません。
`Replace(data)` もpublicなインスタンスプロパティだけを使用し、staticプロパティの値は文書へ反映しません。
読み取ったオブジェクトは文書と連動しません。変更後は `Replace(data)`、その後 `Save()` または `SaveAs(path)` が必要です。

### 名前を解決する順序

1. プロパティに `DocumentItemName` 属性があれば、その名前を使います。
2. 属性がなければ、文書内の名前・Tagをコード生成と同じ規則でC#識別子へ変換し、プロパティ名と照合します。
3. 変換後の名前に該当がなければ、プロパティ名をそのまま文書内の名前・Tagとして使います。

例えば文書の `customerName` は、自動変換でDTOの `CustomerName` に対応します。
名前の候補には4種類のコレクションにある項目を使います。
同じプロパティ名に複数の候補が一致する場合は例外になります。
また、文字列の対応先として同名のMERGEFIELDと文字列Content Controlが両方あれば例外になります。

```csharp
using Marimo.DocumentAsData;

public sealed class CustomerData
{
    [DocumentItemName("CustomerName")]
    public string Name { get; set; } = "";

    public string Address { get; set; } = "";
}
```

この例では `Read<CustomerData>()` は文書の `CustomerName` を `Name` へ読み込み、
`Replace(data)` は `data.Name` を同じ文書項目へ書き込みます。
属性のない `Address` は自動名前対応を使います。

### Replace時の注意

* オブジェクトに対応プロパティのない文書項目は変更しません。
* 指定した文書項目が存在しない場合、対応していない型の場合、複数のプロパティが同じ項目へ対応する場合は `DocumentMappingException` になります。
* 既定の `Replace(data)` は、通常の文字列、`bool`、または `DateTimeOffset` プロパティに対応する書き込み先（文字列項目、CheckBox、またはDatePicker）が欠けていると、書き込みを始める前に、最初に見つかった欠落項目名をメッセージに含む `DocumentMappingException` になります。欠落許容時の動作は[生成型で開く文書の条件](#生成型で開く文書の条件)を参照してください。
* 通常項目への書き込みで、欠落を許して開いた場合でも、書き込み先がなく、別の種類の項目が同じ名前で存在すると `DocumentMappingException` になります。
* `DocumentItemName` 属性のない、publicなgetterを持たないプロパティは書き込み元にしません。
* `DocumentItemName` 属性で指定したプロパティにpublicなgetterがない場合は `DocumentMappingException` になります。

## コレクションと項目

対象の探索範囲は本文です。各コレクションは列挙と、名前を指定するインデクサーを提供します。
Content ControlはTagで識別します。Word画面のタイトルを検索するAPIではありません。

| 項目 | コレクション | 識別用プロパティ | 値のプロパティと型 |
| --- | --- | --- | --- |
| MERGEFIELD | `MergeFields` | `Name` | `Text`：`string` |
| 文字列Content Control | `ContentControls` | `Tag` | `Text`：`string` |
| チェックボックス | `CheckBoxes` | `Tag` | `IsChecked`：`bool` |
| 日付選択Content Control | `DatePickers` | `Tag` | `SelectedDateTime`：`DateTimeOffset` |

```csharp
foreach (var field in document.MergeFields)
{
    Console.WriteLine($"{field.Name}: {field.Text}");
}

document.MergeFields["CustomerName"].Text = "株式会社○○";
document.ContentControls["Address"].Text = "東京都…";
document.CheckBoxes["Agreement"].IsChecked = true;
```

インデクサーは各コレクション内で一致する項目が一つであることを要求します。
該当なしは `KeyNotFoundException`、複数ある場合は `InvalidOperationException` です。
同名の全項目へ一括設定する動作ではありません。
TagのないContent Controlはコレクションへ含めません。ネストした対象Content Controlはそれぞれ列挙します。
各項目の `Document` プロパティで所属文書を参照できます。

### MERGEFIELDと文字列

* MERGEFIELDは単純フィールドと、Wordが通常作る複合フィールドに対応します。
* `Text` は保存された表示結果を読み書きします。Word標準の差し込み印刷、CSV連携、フィールド計算は実行しません。
* 文書全体の `MergeFields` と繰り返しセクションの明細内の `MergeFields` から同じ複合MERGEFIELDを取得した場合、一方で `Text` を書き換えると、取得済みのもう一方にも反映されます。
* MERGEFIELDの`Text`を書き込むと、そのフィールドをWordの更新からロックします。Word側で再計算するにはロックの解除が必要です。読み取りだけではロックを変更しません。
* `ContentControls` は文字列用だけのコレクションです。プレーンテキストとリッチテキストを扱います。
* 文字列Content Control内に複数の段落がある場合、`Text`は段落をCRLF（`\r\n`）で区切って読み取ります。
* 文字列Content Controlへの書き込みは先頭の文字列要素へ値をまとめ、値の改行を段落内改行として保存します。自身の直下にある文字列と書式だけの後続段落は除去しますが、画像や入れ子のコントロールを含む段落は残します。残った段落の区切りは読み取り値にも含まれます。元の段落数を保持する機能ではありません。
* プレースホルダー表示中の文字列Content Controlは、案内文ではなく空文字列として読み取ります。値を書き込むとプレースホルダー表示を解除します。
* 一つの項目内で文字列が複数のrunに分かれていても値をまとめて扱います。runはWordが書式などの単位で文字を分割して保持する内部要素です。
* 部分ごとの書式を指定するAPIはありません。リッチテキストを、書式付きデータとして読み書きする機能ではありません。

### チェックボックスと日時

チェックボックスはWordのContent Controlが対象です。表示文字の解析ではなく、チェック状態を `bool` として扱います。
自由入力されたチェック記号を判定する機能ではありません。

日付選択Content Controlでは、OOXMLに記録された日時をその時差も含めて `DateTimeOffset` として扱います。

```csharp
document.DatePickers["DeliveryDate"].SelectedDateTime = new DateTimeOffset(
    2027, 1, 2, 0, 0, 0, TimeSpan.FromHours(9));
```

表示文字列はテンプレートの表示形式と表示言語に従って更新します。
表示形式の要素が省略されている場合、または表示形式が空文字の場合は、表示言語の短い日付形式を使います。省略時は日本語（`ja-JP`）の`yyyy/MM/dd`と英語（`en-US`）の`M/d/yyyy`、空文字の場合は英語を確認しています。
表示言語が省略されている場合は、表示内容のrunの直接指定、runが参照する文字スタイル、文書既定の順に言語を参照します。実行環境の現在のカルチャーでは補いません。
暦が省略されている場合と、日本の暦（`japan`）の場合も、`ja-JP`・`yyyy/MM/dd`は西暦で表示します。暦の指定だけで和暦へ変換するものではありません。
日時が未入力でも、言語を決定できる設定と表示用の文字列要素があれば日時を設定できます。
表示形式は、.NETと共通の `yyyy/MM/dd` と、OOXMLの仕様例の `MM-YYYY`、引用文字列を含む `'YYYY' YYYY/MM/dd` をテストしています。
大文字の年指定を.NET用の小文字へ変換し、単一引用符内の文字列は保持します。
Word独自の表示形式すべてとの互換性はありません。自動テストは保存したOOXMLの表示文字列を確認します。Word実機で確認した範囲と未対応の書式は[日付書式の対応整理](date-format-compatibility.md)を参照してください。
`DateOnly` へ自動変換したり、日本標準時へ一律に変換したりはしません。
誕生日・期日などの業務上の意味付けは利用側で行ってください。

## 繰り返しセクション

Wordで明示的に設定された繰り返しセクションを、明細のまとまりとして扱います。
セクション全体のTagで検索し、明細が1件でもコレクションを使います。同じTagの項目が並ぶだけの文書から繰り返しを推測しません。

### 生成された型で扱う

Tagが `Items` のセクションがある `template.docx` からは、`TemplateDocument.Items` が生成されます。
型は `RepeatingSection<TemplateDocument.ItemsData>` です。明細データのプロパティは、生成元の最初の明細を見本にします。
文字列Content ControlとMERGEFIELDは `string`、チェックボックスは `bool`、日付選択は `DateTimeOffset` です。

```csharp
var items = document.Items.ToArray();
items.First().ItemName = "変更後";
document.Items.Replace(items);
```

この例は各明細に `ItemName` の文字列Content Controlがある場合です。
取得した明細データは読み取った時点の値を保持し、変更は `Replace` するまで文書へ反映されません。
保存には別途 `Save` または `SaveAs` を呼びます。

`NameMappings` によるセクション・明細プロパティの名前変更と、元のTagへの書き戻しにも対応します。
生成される通常項目のプロパティは、明細内の同名項目を除いて読み書きします。文字列項目をMERGEFIELDとContent Controlの間で代用するときも同様です。
生成された文書全体のData型は明細リストを含みません。明細の読み取りはセクションのプロパティから行います。自作の型では、通常項目と[明細をまとめて置換](#文書全体と明細をまとめて置換する)できます。

### 名前を指定して扱う

```csharp
var section = document.RepeatingSections["Items"];
section.Items.First().ContentControls["ItemName"].Text = "変更後";
var items = section.Read<ItemData>().ToArray();
section.Replace(items);
```

`ItemData` は `ItemName` などの対応プロパティを持つ自作クラスです。
`Items` は明細を文書順に返します。明細そのものにTagを付ける必要はありません。
各明細の `ContentControls`、`MergeFields`、`CheckBoxes`、`DatePickers` は、その明細内を検索します。
同じ名前が別の明細にあっても区別できます。同じコレクション内で名前が複数一致する場合は例外になります。
`Read<T>()` と `Replace(data)` は明細ごとに[オブジェクトとの対応付け](#オブジェクトとの対応付け)を行います。
`Replace` では渡したデータの件数へ明細を増減し、不足分は変更前の最後の明細を複製します。表行の構造・書式の保持と、複製したContent Controlの識別ID調整は基本ケースをテストしています。
件数を変えた後は `section.Items` から明細を取り直してください。

文書全体の低レイヤーコレクションは、明細内の項目も含めます。
例えば `document.ContentControls["ItemName"]` は、文書全体に同名が複数あれば例外になります。
`ContentControl.IsInRepeatingSection` と `MergeField.IsInRepeatingSection` で明細への所属を判定できます。
汎用の `Document.Read<T>()`／`Replace(data)` と生成Documentの `Read()`／`Replace(data)` も文書全体を検索し、生成プロパティとは検索範囲が異なります。

### 文書全体と明細をまとめて置換する

文書全体の `Replace(data)` に渡す自作の型では、セクションのTagに対応する列挙プロパティを用意します。
次の例では、文書の通常項目 `CustomerName` と、Tagが `Items` のセクションにある `ItemName` を書き込みます。

```csharp
document.Replace(new ReportData
{
    CustomerName = "株式会社サンプル",
    Items = [new() { ItemName = "商品A" }]
});

public sealed class ReportData
{
    public string CustomerName { get; set; } = "";
    public ItemData[] Items { get; set; } = [];
}

public sealed class ItemData
{
    public string ItemName { get; set; } = "";
}
```

明細の件数と項目の条件は `RepeatingSection.Replace(items)` と同じです。自作の型から書き込んだ明細を読み取るには、セクションの `Read<T>()` を使います。

### 繰り返しセクションの制約

* テンプレートと置換データは1件以上が必要です。空の列挙を `Replace` へ渡すと、既存の明細を変更する前に `ArgumentException` が発生します。個別の `Add`・`Remove` APIもありません。
* `RepeatingSection.Replace(items)` は、既定では必要な項目が置換対象の明細に欠けていると、件数や値を変更する前に `DocumentMappingException` を投げます。生成型の `Open` で `allowMissingTargets: true` を指定した場合は、明細ごとに欠けた項目を飛ばし、存在する書き込み先を更新します。
* 明細は同じ項目構成を前提にします。繰り返しの入れ子や、画像・ブックマーク等を含む任意構造の複製は対応範囲に含めません。
* `Replace` 失敗時に、既に行った件数変更や値の変更を戻す保証はありません。失敗した文書を保存せず、元の文書を開き直してから再試行してください。
* 既定の生成型の `Open` は、生成元のセクションと、先頭明細を見本にした4種類の項目が各明細にあることを検査します。文字列Content ControlとMERGEFIELDは同名なら明細内でも互換です。
* 名前の診断は通常項目と明細を分けます。各セクションでは最初の明細から生成する4種類の項目を照合し、項目名の重複や生成型名との衝突を診断します。別の明細に同名項目があること自体は衝突になりません。詳しくは[名前の衝突を診断する](#名前の衝突を診断する)を参照してください。
* `Open(..., validate: true)` はOffice 2013向けの検証です。繰り返しセクションのOffice 2013要素も検証します。
* 自動テストでは固定DOCXの構造、値、保存後の再読み込みを確認しています。繰り返し部分のWord上での表示・編集は未確認です。

## 開く・保存する・閉じる

`Open` は既存のDOCXを開くAPIです。0バイトのファイルや、現在位置以降にデータがないStreamは `InvalidDataException` になります。
これは空白ページを持つ正常なDOCXとは異なります。

変更は作業領域に保持されます。`Close()`・`Dispose()`・`using` の終了だけでは元データへ保存しません。

| 開き方 | `Save()` | `SaveAs(path)` | `SaveAs(Stream)` | Close・Dispose時 |
| --- | --- | --- | --- | --- |
| `Open(string)` | 元ファイルへ保存 | 別ファイルへ保存。保存元は変えない | 別Stream全体を置き換える | 未保存の変更を反映せず、元ファイルの束縛を解除 |
| `Open(Stream)` | `NotSupportedException` | 別ファイルへ保存。入力内容は変えない | 別Stream全体を置き換える | 元Streamの内容を変更せず、Stream自体も閉じない |

パス版は元ファイルを開いている間束縛します。`Save()` は元ファイルへ書き戻し、`SaveAs(path)` は保存先を開いたまま保持しません。
どちらも呼び出しが戻った時点で保存されているため、DocumentのDisposeを待たずに保存した内容を読めます。
`SaveAs` 後の編集を別のファイルへ再び `SaveAs` することもできます。

### 入力Streamの契約

* 入力には同期読み取り（`Read`）の能力が必要です。固定容量の `MemoryStream`、読み取り専用Stream、シークできないStreamを使用できます。
* 呼び出した時点の現在位置をDOCXの先頭として扱い、そこから末尾までを読み込み対象とします。先頭に別のデータがある場合は、DOCXの開始位置まで進めてから渡します。
* 入力位置は読み取りに伴って進みます。再利用する際は呼び出し側で位置を戻してください。
* 入力Streamは呼び出し側が所有します。Documentを使用している間は閉じず、使用後に呼び出し側でDisposeしてください。
* 元Streamへ上書きしません。固定容量・拡張可能かによらず、`Save()` は書き込み前に `NotSupportedException` を投げます。
* 現在位置以降にデータがない入力は `InvalidDataException` で拒否します。Openが失敗しても元Streamを閉じたり、内容を書き換えたりしません。
* 読み取り専用・非シークの入力でも文書を編集して `SaveAs(path)` で保存できます。非シーク入力はライブラリ内でメモリへコピーするため、呼び出し側で編集用Streamを作る必要はありません。
* `SaveAs(path)` が保存先を開けずに失敗した場合も、元Streamと編集内容は保持され、別の保存先へ再試行できます。

### 出力Streamの契約

`SaveAs(Stream destination)` は入力とは別のStreamへDOCXを出力します。生成型からも使用できます。

* 出力先には同期書き込み・シーク・長さ変更の能力が必要です。`new MemoryStream()` を使用できます。
* 現在位置にかかわらず先頭から全体を置き換え、古い末尾を残しません。保存後の位置は末尾です。
* 出力先を閉じません。DocumentをDisposeした後も呼び出し側で使用・破棄できます。
* 読み取り専用・シークできない出力先は使用できません。
* メモリ上でDOCXを完成させてから出力します。一時ファイルは使用しません。
* 書き込みに失敗した出力先は部分的に変更される場合があります。元文書の編集内容は維持され、別の出力先へ再試行できます。

### ブラウザでの利用範囲

本体はBlazorの `IBrowserFile` には依存せず、通常の `Stream` を受け取ります。
ブラウザでのダウンロードやHTTPレスポンスの生成は利用側の責務です。
入力と出力にMemoryStreamを使うことで、ファイルパスを使わずに読み込み・置換・出力を行えます。
`IBrowserFile.OpenReadStream()` のような非同期読み取り専用の入力は、利用側で `CopyToAsync` によりMemoryStreamへ取り込んでから渡してください。
HTTPレスポンスなどのシークできない出力先へ直接SaveAsはできません。MemoryStreamへ保存した内容を利用側で転送します。
Blazor WebAssembly上での実動作は、このリポジトリのテストでは確認していません。
非同期の `OpenAsync` APIも現在提供していません。

## OOXMLの検証

```csharp
using Marimo.DocumentAsData;

using var document = Document.Open("template.docx", validate: true);
```

Stream版にも `validate` 引数があります。省略時は検証を実行しません。
`true` の場合はOpen XML SDKのValidatorで検証し、検証エラーがあれば `InvalidDataException` を投げます。
検証対象はチェックボックスと繰り返しセクションを含むOffice 2013の形式です。
検証エラーのない文書であることは、表示・レイアウトの正しさや、業務上の値の妥当性を保証しません。
生成型の必須項目検査とも別の機能です。

## 非対応と注意点

### テンプレートで避けるもの

WordのXMLマッピングでデータに連結されたContent Controlは未対応です。
DocumentAsDataは連結先のデータを読み書きしません。
対象は列挙とTag検索ができますが、`Text`、`IsChecked`、`SelectedDateTime`の読み書きは`NotSupportedException`になります。
読み書きする項目にはWordのデータ連結を設定しないでください。
親の繰り返しセクションがデータ連結されている場合も、その内側のContent Controlでは同じ制約が適用されます。

コンボボックス、ドロップダウン、画像、繰り返しセクションなどを文字列Content Controlとしては扱いません。
繰り返しセクションは `RepeatingSections` から取得し、`Replace(data)` で1件以上の明細へ置き換えられます。空のデータを渡すと `ArgumentException` が発生し、既存の明細は保持されます。明細単位の `Add`・`Remove` APIはありません。
文字列項目に別の種類の機能があることを期待せず、対応する項目をテンプレートで明示してください。

### ライブラリの対象外

* ヘッダー・フッター内の項目の読み書き
* ODTの読み書き
* PDFへのレンダリング、ページ・行・レイアウトの計算や編集
* Content Controlの除去・アンラップ、MERGEFIELDの通常テキスト化
* OCR、自然言語解析、自由入力文書から氏名や住所などを推測して抽出する処理

保存時はMERGEFIELDやContent Controlの構造を残します。
PDFが必要な場合は、生成したDOCXをWordやLibreOfficeなどで変換してください。変換は利用側の責務です。
PDF化のためだけにContent Controlを除去する機能は提供しません。

自動テストでは固定DOCX、保存後の再読込、OOXML構造、生成C#のコンパイルなどを確認していますが、
すべてのWord文書や表示・印刷結果を保証するものではありません。
このページのコード例は、各例で指定した名前付き項目がある文書を前提にしています。
