# DocumentAsData

Word文書（DOCX）の名前付き項目を、C#のプロパティとして読み書きする.NETライブラリです。
Open XML SDKの型やXML構造を扱わずに、文書とプログラムの間でデータを交換できます。

このソースのバージョンは `0.4.0` です。バージョンごとの変更は[更新履歴](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md)、既存利用者向けの手順は[0.4.0への更新](#040への更新)を参照してください。

たとえば、テンプレートから生成した型を使うと、次のように書けます。

```csharp
using var document = TemplateDocument.Open("template.docx");

Console.WriteLine(document.CustomerName);
document.CustomerName = "株式会社サンプル";
document.Address = "大阪府";

document.SaveAs("output.docx");
```

`TemplateDocument` とそのプロパティは、DOCX内のフィールド名やTagから生成されます。
手書きのクラスや、名前を文字列で指定するAPIも使えます。

## どんな文書に使えるか

* **帳票を作る**：Wordの差し込みフィールド（MERGEFIELD）へ、プログラムから値を書き込む。
* **入力済みの文書を読む**：Content Control（コンテンツコントロール）に人が入力した内容を、プログラムへ取り込む。
* **フォームの値を文書へ戻す**：文字列、チェック状態、日付選択の値を読み書きする。
* **複数件の明細を扱う**：Wordの繰り返しセクションを、型付きの明細コレクションとして読み書きする（基本対応）。

基本契約は「データとして扱いたい場所に、Word側で明示的な構造と名前を付ける」ことです。
自由な文章から氏名や住所を推測して抽出するライブラリではありません。
ライブラリの実行にWordのインストールは不要です。PDF化やレイアウト計算は行いません。

## はじめて使う：コード生成でDOCXを読み書きする

公開済みの `0.4.0` は **.NET 10** 向けです。以下は `0.4.0` の導入手順です。
現在のソースからビルドするには **.NET 11 SDK** が必要です。ソースは C# 15 でビルドし、生成するパッケージも .NET 11 を対象とします。
通常は全部入りの [Marimo.DocumentAsData](https://www.nuget.org/packages/Marimo.DocumentAsData) を参照します。
公開バージョンの一覧も、このNuGetパッケージページで確認できます。

### 1. パッケージとサンプルを用意する

.NET 10 SDKを用意してください。
以下はWindowsのPowerShellで、空の作業フォルダーから実行する例です。
サンプルDOCXとNuGetパッケージの取得にネットワークを使用します。

```powershell
dotnet new console --framework net10.0 --name DocumentAsDataDemo
Set-Location DocumentAsDataDemo
Invoke-WebRequest "https://raw.githubusercontent.com/HrmsTrsmgs/document-as-data/main/tests/DocumentAsData.Tests/TestData/単純形式のMERGEFIELD.docx" -OutFile template.docx
```

このDOCXには、`CustomerName`（初期値：株式会社○○）と
`Address`（初期値：東京都）の2つのMERGEFIELDがあります。
最初はWordでテンプレートを作らずに試せます。

### 2. コード生成を設定する

`DocumentAsDataDemo.csproj` を次の内容にします。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <RootNamespace>DocumentAsDataDemo</RootNamespace>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Marimo.DocumentAsData" Version="0.4.0" />
    <DocumentAsData Include="template.docx" />
    <None Update="template.docx" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

`DocumentAsData` はコード生成の対象、`None` の設定は実行時に使うDOCXのコピーを指定します。
`Marimo.DocumentAsData` は読み書き用Coreとビルド連携用Buildを導入します。生成用DLLはBuildのツール内へ分離し、利用アプリの実行時依存には含めません。
生成APIをプログラムから直接呼ぶ場合は `Marimo.DocumentAsData.CodeGeneration` を明示的に参照してください。
サーバーとBlazorで共用するライブラリへの導入は、[共用ライブラリの設定](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#共用ライブラリで生成する場合)を参照してください。

通常のNuGet.orgの設定を使うため、専用の `NuGet.Config` は不要です。
ソースからパッケージを作って試す場合は、[ローカルパッケージの手順](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/build-and-release.md#公開前にローカルパッケージを使う)を参照してください。

### 3. 値を読み書きする

`Program.cs` を次の内容にします。

```csharp
using DocumentAsDataDemo;

using var document = TemplateDocument.Open(
    Path.Combine(AppContext.BaseDirectory, "template.docx"));

Console.WriteLine(document.CustomerName);

document.CustomerName = "株式会社サンプル";
document.Address = "大阪府";

var outputPath = Path.Combine(AppContext.BaseDirectory, "output.docx");
document.SaveAs(outputPath);

Console.WriteLine(outputPath);
```

作成した `DocumentAsDataDemo` フォルダーで実行します。

```powershell
dotnet run
```

通常のビルド時に `template.DocumentAsData.g.cs` がDOCXと同じフォルダーへ生成され、
`TemplateDocument` と、データ受け渡し用の `TemplateData` がコンパイル対象になります。
生成されたファイルを手で編集する必要はありません。
Visual Studioで生成型がまだ表示されない場合も、まず通常のビルドを行ってください。

### 4. 結果を確認する

コンソールに元の値 `株式会社○○` と、保存した `output.docx` のフルパスが表示されます。
出力先はこの例では `bin/Debug/net10.0/output.docx` です。
Wordなどで開くと、名前が `株式会社サンプル`、住所が `大阪府` に変わっています。

元の `template.docx` は変更しません。
プロパティへの代入は開いている文書に反映され、`SaveAs` でファイルとして保存します。
`Dispose` や `using` の終了では暗黙に保存しません。

## 次に読む

1. [チュートリアル](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md)：自分のテンプレート、生成したデータ型、手書きの型、名前指定のAPIの順に進みます。
2. [機能リファレンス](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md)：項目の種類、保存とStream、検証、コード生成、MSBuild設定、制限事項を調べます。
3. [ビルドとリリースの手引き](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/build-and-release.md)：ライブラリ開発や公開前検証の手順です。
4. [更新履歴](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md)：バージョンごとの追加機能、動作変更、不具合修正です。

ソースを取得している場合は、リポジトリ内の `docs/tutorial.md`、
`docs/reference.md`、`docs/build-and-release.md` でも読めます。

## 0.4.0への更新

0.3.0から更新する場合は、直接参照しているDocumentAsDataの各パッケージを `0.4.0` に揃え、
通常のビルドでDOCXからコードを再生成してください。.NET 10、パッケージID、名前空間 `Marimo.DocumentAsData` は変わりません。

主な追加機能は `SaveAs(Stream)` と、繰り返しセクションの読み書き・型付きコード生成です。
機能追加・動作変更・修正の一覧は[更新履歴](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md)にまとめています。

使い方は[Stream入出力](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md#streamから開く)と
[繰り返し明細のチュートリアル](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md#6-繰り返し明細を扱う)を参照してください。

### 更新時の注意点

* **生成APIの直接参照**：Buildと統合パッケージは、生成用DLLを利用アプリの実行時依存へ渡さなくなりました。`DocumentWrapperGenerator` をアプリから呼ぶ場合は、`Marimo.DocumentAsData.CodeGeneration` を明示的に参照してください。MSBuildで自動生成するだけなら追加の参照は不要です。
* **Wordでのフィールド更新**：MERGEFIELDの `Text` に書き込むと、そのフィールドをロックし、古い結果としての更新要求を解除します。Word側で再計算したい場合はロックを解除してください。読み取りだけでは変更しません。
* **データ連結されたContent Control**：WordのXMLマッピングがある項目では、`Text`・`IsChecked`・`SelectedDateTime` の読み書きが `NotSupportedException` になります。親の繰り返しセクションに連結がある場合も対象です。テンプレートの連結設定を確認してください。
* **繰り返しを含む生成コード**：明細内の項目は、文書直下のプロパティやData型には生成しません。生成されたセクションのプロパティから扱ってください。通常項目のプロパティは明細外だけを検索しますが、汎用の `Read<T>()`／`Replace(data)` と生成型の `Read()`／`Replace(data)` は文書全体を検索します。

繰り返しセクションは基本対応です。空の明細、検証範囲、失敗時の扱いなどは[繰り返しセクションの制約](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#繰り返しセクションの制約)を確認してください。

## 利用方法を選ぶ

| やりたいこと | 利用するAPI・パッケージ |
| --- | --- |
| DOCXから型を生成し、プロパティで読み書きしたい（推奨） | `Marimo.DocumentAsData` |
| 自分の処理からC#コードを生成したい | `DocumentWrapperGenerator`：`Marimo.DocumentAsData.CodeGeneration` |
| 手書きの型や項目名で読み書きしたい | `Document`：`Marimo.DocumentAsData.Core` |

既存の `Marimo.DocumentAsData.Build` の直接参照も引き続き利用できます。

コード生成を使わない場合は、たとえば次のように同じ文書を扱えます。
名前空間は `Marimo.DocumentAsData` です。

```csharp
using Marimo.DocumentAsData;

using var document = Document.Open("template.docx");
document.MergeFields["CustomerName"].Text = "株式会社サンプル";
document.MergeFields["Address"].Text = "大阪府";
document.SaveAs("output.docx");
```

## 利用前に知っておくこと

* 対象はDOCX本文です。ヘッダー・フッター内の項目は対象外です。
* 同じコレクション内で名前やTagが重複する項目を、まとめて更新する仕様ではありません。名前で一意に取得できない場合は例外になります。
* 生成型の `Open` は、既定でその型が必要とする項目を検査します。現在のソースから生成した型で検査を省略する方法は[機能リファレンス](docs/reference.md#生成型で開く文書の条件)を参照してください。
* `ContentControls` は文字列用です。チェックボックスは `CheckBoxes`、日付選択は `DatePickers` で扱います。
* 日付選択はテンプレートの言語・書式に従って表示を更新しますが、Word独自の全書式に対応するものではありません。省略時の扱いと確認済みの範囲は[機能リファレンス](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#チェックボックスと日時)と[日付書式の対応整理](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/date-format-compatibility.md)を参照してください。
* `Open(Stream)` は入力用Streamを借用し、内容を変更したり閉じたりしません。Streamで開いた文書の `Save()` は使用できません。`SaveAs(Stream)` で別の書き込み・シーク・長さ変更が可能なStreamへ出力できます。現在位置によらず先頭から全体を置き換え、出力先も閉じません。[Stream入出力の使い方](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md#streamから開く)を参照してください。
* MERGEFIELDやContent Controlを普通のテキストに変換・除去する処理、PDF化、レイアウト編集、OCR、自由文章からの推測抽出は行いません。
* データ連結されたContent Control、選択リスト、画像コントロールには[制約](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#テンプレートで避けるもの)があります。
* 繰り返しセクションは1件以上の明細を持つテンプレートが対象です。0件への置き換え、入れ子、任意の文書構造の複製は対応範囲に含めません。[使い方と制約](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#繰り返しセクション)を確認してください。

## 開発する

```powershell
dotnet restore DocumentAsData.slnx
dotnet build DocumentAsData.slnx --no-restore
dotnet test DocumentAsData.slnx --no-restore
```

テスト補助スクリプトにはPowerShell 7（`pwsh`）を使用します。
アプリからライブラリを使うためにPowerShell 7が必要なわけではありません。

## ライセンス

MIT。詳細は [LICENSE](https://github.com/HrmsTrsmgs/document-as-data/blob/main/LICENSE) を参照してください。
