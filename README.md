# DocumentAsData

DocumentAsDataは、Word文書（DOCX）の名前付き項目をC#から読み書きする.NETライブラリです。入力済みの申込書から氏名や住所を読み取ったり、顧客データを帳票のひな型に書き込んで別の文書として保存したりできます。

## Windowsで開発を始める

**`開発環境セットアップ/開発環境をセットアップ.cmd` をダブルクリックしてください。** PowerShell 7、VS Code、Git、GitHub CLI（`gh`）、ripgrepを用意します。.NET 11 SDKを用意し、ライブラリのビルド・テストを確認します。 [手動セットアップ](docs/development-environment.md)

まず試すには、下の導入手順にあるサンプルDOCXを使います。文書の項目に対応するC#の型をビルド時に生成すると、次のようにプロパティで読み書きできます。

```csharp
using var document = TemplateDocument.Open("template.docx");

Console.WriteLine(document.CustomerName);
document.CustomerName = "株式会社サンプル";
document.Address = "大阪府";

document.SaveAs("output.docx");
```

この例の `TemplateDocument`、`CustomerName`、`Address` は、DOCX内の名前から生成されます。生成型のほかに、手書きのクラスや項目名を直接指定する方法も使えます。

以前のバージョンを使っている場合は、[0.5.0への更新](#050への更新)を参照してください。

## どんな文書に使えるか

* **帳票を作る。** Wordの差し込みフィールド（`MERGEFIELD`）にプログラムから値を入れます。
* **入力済みの文書を読む。** コンテンツコントロール（Wordのフォーム入力欄）に記入された値を取り込みます。
* **フォームの値を文書へ戻す。** 文字列、チェック状態、日付選択の値を書き込めます。
* **複数件の明細を扱う。** 繰り返しセクションをC#の型を持つ明細の一覧として読み書きできます。対応するテンプレートの条件は「利用前に知っておくこと」を参照してください。

ひな型を作るときに、データとして扱う場所にWordで項目名を付けておきます。ライブラリはその名前で項目を探すので、プログラム側でDOCXのXML構造を扱う必要はありません。読み書きを実行するPCにはWordのインストールも不要です。

## はじめて使う：コード生成でDOCXを読み書きする

[Marimo.DocumentAsData](https://www.nuget.org/packages/Marimo.DocumentAsData) `0.5.0` を **.NET 11** のアプリから使う手順です。サンプル文書を読み取り、値を書き換えた文書を別ファイルに保存します。

### 1. パッケージとサンプルを用意する

.NET 11 SDKを用意してください。
以下はWindowsのPowerShellで、空の作業フォルダーから実行する例です。
サンプルDOCXとNuGetパッケージの取得にネットワークを使用します。

```powershell
dotnet new console --framework net11.0 --name DocumentAsDataDemo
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
    <TargetFramework>net11.0</TargetFramework>
    <RootNamespace>DocumentAsDataDemo</RootNamespace>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Marimo.DocumentAsData" Version="0.5.0" />
    <DocumentAsData Include="template.docx" />
    <None Update="template.docx" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

`DocumentAsData` はビルド時に型を生成する対象です。`None` の設定で、アプリの実行フォルダーにも `template.docx` をコピーします。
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
出力先はこの例では `bin/Debug/net11.0/output.docx` です。
Wordなどで開くと、名前が `株式会社サンプル`、住所が `大阪府` に変わっています。

元の `template.docx` は変更しません。
プロパティへの代入は開いている文書に反映され、`SaveAs` でファイルとして保存します。
`Dispose` や `using` の終了では暗黙に保存しません。

## 次に読む

AIエージェントとWordの雛形を作る場合は、以下のチュートリアルにある「利用者向けSkill」を参照してください。

1. [チュートリアル](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md)：自分のテンプレート、生成したデータ型、手書きの型、名前指定のAPIの順に進みます。
2. [機能リファレンス](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md)：項目の種類、保存とStream、検証、コード生成、MSBuild設定、制限事項を調べます。
3. [ビルドとリリースの手引き](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/build-and-release.md)：ライブラリ開発や公開前検証の手順です。
4. [更新履歴](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md)：バージョンごとの追加機能、動作変更、不具合修正です。

ソースを取得している場合は、リポジトリ内の `docs/tutorial.md`、
`docs/reference.md`、`docs/build-and-release.md` でも読めます。

## 0.5.0への更新

0.5.0から対象フレームワークは **.NET 11** です。利用プロジェクトを `net11.0` に上げ、直接参照しているDocumentAsDataのパッケージをすべて `0.5.0` に揃えてください。通常ビルドでDOCXからコードを再生成します。.NET 10を使うプロジェクトでは `0.4.0` を使用してください。

生成型の `Open` では `allowMissingTargets: true` を指定して、テンプレート項目の一部がない文書を開けます。文書全体の `Replace(data)` では、自作のデータ型を使って通常項目と繰り返し明細をまとめて書き込めます。
機能追加・動作変更・修正の一覧は[更新履歴](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md)にまとめています。

欠落を許す条件は[生成型で開く文書の条件](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#生成型で開く文書の条件)、明細の例は[繰り返し明細のチュートリアル](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md#6-繰り返し明細を扱う)を参照してください。

* 生成型の `Open` は既定で必須項目を検査します。`allowMissingTargets: true` で開いた場合、`Replace(data)` は存在しない対応先を飛ばします。読み込みに必要な項目については引き続き存在が必要です。
* 繰り返しセクションの `Replace` に空の明細を渡すと `ArgumentException` が発生します。既存の明細は保持されます。
* SpreadsheetAsData `0.5.0` と `0.4.0` の両方で、同じ .NET 11 アプリから文書・ブックを読み書きできることを確認しています。どちらの構成でも Open XML SDK `3.5.1` を使用します。SpreadsheetAsData `0.3.0` との併用では実行時エラーが確認されています。 [SpreadsheetAsData Issue #9](https://github.com/HrmsTrsmgs/SpreadsheetAsData/issues/9)

`0.3.0` から更新する場合は、併せて[0.4.0の変更点](https://github.com/HrmsTrsmgs/document-as-data/blob/main/CHANGELOG.md#040--2026-09-27)を確認してください。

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
* 生成型の `Open` は既定で必須項目を検査します。項目を省いた文書を開く方法は[0.5.0への更新](#050への更新)の `allowMissingTargets` の説明を参照してください。
* `ContentControls` は文字列用です。チェックボックスは `CheckBoxes`、日付選択は `DatePickers` で扱います。
* 日付選択はテンプレートの言語・書式に従って表示を更新しますが、Word独自の全書式に対応するものではありません。省略時の扱いと確認済みの範囲は[機能リファレンス](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#チェックボックスと日時)と[日付書式の対応整理](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/date-format-compatibility.md)を参照してください。
* `Open(Stream)` は入力用Streamを借用し、内容を変更したり閉じたりしません。Streamで開いた文書の `Save()` は使用できません。`SaveAs(Stream)` で別の書き込み・シーク・長さ変更が可能なStreamへ出力できます。現在位置によらず先頭から全体を置き換え、出力先も閉じません。[Stream入出力の使い方](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/tutorial.md#streamから開く)を参照してください。
* MERGEFIELDやContent Controlを普通のテキストに変換・除去する処理、PDF化、レイアウト編集、OCR、自由文章からの推測抽出は行いません。
* データ連結されたContent Control、選択リスト、画像コントロールには[制約](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#テンプレートで避けるもの)があります。
* 繰り返しセクションは1件以上の明細を持つテンプレートが対象です。0件への置き換え、入れ子、任意の文書構造の複製は対応範囲に含めません。[使い方と制約](https://github.com/HrmsTrsmgs/document-as-data/blob/main/docs/reference.md#繰り返しセクション)を確認してください。

## 開発する

このリポジトリのソースからビルドする場合は **.NET 11 SDK** が必要です。ソースはC# 15を使い、ソースから生成するパッケージは.NET 11を対象とします。

```powershell
dotnet restore DocumentAsData.slnx
dotnet build DocumentAsData.slnx --no-restore
dotnet test DocumentAsData.slnx --no-restore
```

テスト補助スクリプトにはPowerShell 7（`pwsh`）を使用します。
アプリからライブラリを使うためにPowerShell 7が必要なわけではありません。

仕様に対応する実装とテストは、リポジトリ内の `ai-notes/README.md` の「仕様とコードの対応」からたどれます。今後の実装予定はGitHubのIssuesとポートフォリオ Project #1 のDocumentAsData項目で確認できます。

## ライセンス

MIT。詳細は [LICENSE](https://github.com/HrmsTrsmgs/document-as-data/blob/main/LICENSE) を参照してください。
