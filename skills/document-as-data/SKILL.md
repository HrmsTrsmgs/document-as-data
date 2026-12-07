---
name: document-as-data
description: DocumentAsDataでWord（DOCX）の雛形を作り、名前付き項目からC#の型を生成して値を読み書きする。差し込みフィールド（MERGEFIELD）、コンテンツコントロールのTag、NuGetでの導入、生成型の利用を支援するときに使う。
---

# DocumentAsData

Word文書に入れた名前付き項目を.NETから読み書きする。雛形を作る依頼では「Wordで項目を作る」から、既存の雛形をアプリで使う依頼では「C#の型を生成する」から進める。既存の雛形を使う場合は、必要な項目の種類・名前と、生成する型の名前空間を確認する。

## Wordで項目を作る

生成したクラスにプロパティが欲しい箇所ごとに、DOCXの本文へ実際のフィールドかコンテンツコントロールを入れる。本文に `CustomerName` や `«CustomerName»` を手入力していたら、見出しの「顧客名」などは残し、値の位置にある仮の文字を削除して次のいずれかを挿入する。雛形は `template.docx` のように `.docx` で保存する。

### アプリから文字列を差し込む

1. Windowsデスクトップ版Wordで、本文の差し込み位置にカーソルを置く。
2. ［挿入］→［クイック パーツ］→［フィールド］を開き、`MergeField` を選ぶ。
3. フィールド名に `CustomerName` を設定して挿入する。表示結果があることを確認して保存する。既存の欄は `Alt+F9` でフィールドコードを表示すると、`MERGEFIELD CustomerName` の内部名を確認できる。確認後は再度 `Alt+F9` で表示を戻す。

DocumentAsDataはWordが文書に保存した表示結果を読み書きする。この用途ではWordの差し込み印刷や宛先データソースの設定は不要。複合フィールドをコードで用意するときも、結果の区切りと書き換え先の表示要素を含める。 [Wordでフィールドを挿入する](https://support.microsoft.com/en-us/word/insert-edit-and-view-fields-in-word) · [MERGEFIELDの構文](https://support.microsoft.com/en-us/word/field-codes-mergefield-field)

### 人がWordで入力する欄を作る

1. ［開発］タブが表示されていなければ、［ファイル］→［オプション］→［リボンのユーザー設定］のメインタブ一覧で［開発］を有効にする。
2. 本文の入力位置に［開発］タブからプレーンテキストのコンテンツコントロールを挿入する。
3. 欄を選択して［プロパティ］を開き、**タグ（Tag）** に `CustomerName` を入れる。利用者に見せるタイトルやプレースホルダーは、必要に応じて別に設定する。

差し込みフィールドと文字列のコンテンツコントロールは `string` になる。チェックボックスは `bool`、日付選択は `DateTimeOffset` を生成する。日付を読み取る例では先に日付を入力しておく。各項目には一意な名前を付ける。WordのXMLマッピングでデータに連結していない欄を使う。 [開発タブを表示する](https://support.microsoft.com/ja-jp/word/show-the-developer-tab-in-word) · [コンテンツコントロールを挿入する](https://support.microsoft.com/ja-jp/word/create-a-form-in-word-that-users-can-complete-or-print)

## C#の型を生成する

次の例は.NET 11のコンソールアプリでDocumentAsData 0.5.0を使う。`dotnet --list-sdks` で .NET 11 SDK があるか確認する。既存プロジェクトに追加するときは、その対象フレームワークと利用中のパッケージ版を先に確認する。 [.NET 11 SDKのダウンロード](https://dotnet.microsoft.com/en-us/download/dotnet/11.0) · [DocumentAsData 0.5.0](https://www.nuget.org/packages/Marimo.DocumentAsData/0.5.0)

空の作業フォルダーでPowerShellを開き、プロジェクトを作って移動する。

```powershell
dotnet new console -n TemplateDemo -f net11.0
Set-Location TemplateDemo
```

`CustomerName` の項目がある `template.docx` を `TemplateDemo.csproj` と同じフォルダーに置く。`TemplateDemo.csproj` で、コード生成と実行フォルダーへのコピーを設定する。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <RootNamespace>TemplateDemo</RootNamespace>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Marimo.DocumentAsData" Version="0.5.0" />
    <DocumentAsData Include="template.docx" />
    <None Update="template.docx" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

通常ビルドで `template.docx` の隣に `template.DocumentAsData.g.cs` が作られる。`TemplateDocument` は文書を読み書きする型で、`TemplateData` は `Read()` や `Replace(data)` で使うデータ型。コードではプロジェクトの名前空間と、実際に生成されたプロパティ名を使う。

`Program.cs` で既存値を読み、値を設定して別ファイルに保存する。

```csharp
using TemplateDemo;

var templatePath = Path.Combine(AppContext.BaseDirectory, "template.docx");
using var document = TemplateDocument.Open(templatePath);

Console.WriteLine(document.CustomerName);
document.CustomerName = "株式会社サンプル";
document.SaveAs(Path.Combine(AppContext.BaseDirectory, "output.docx"));
```

プロジェクトのフォルダーで `dotnet run` を実行するとビルドと型生成が走る。この例の出力は `bin/Debug/net11.0/output.docx` にある。Wordで開き、`CustomerName` の値を確認する。名前付き項目を追加・変更したら、元のDOCXを保存して再ビルドする。

## うまく開けないとき

| 状況 | 最初に確認すること |
| --- | --- |
| 生成型が見つからない | DOCXが `DocumentAsData` 項目に登録されているか、通常ビルドの最初のエラーは何か、実際のクラス名と名前空間は何かを調べる。 |
| プロパティが見つからない | 項目が本文にあるか、フィールドの内部名またはコントロールのTagを確認する。名前の変換結果と衝突診断も確認し、雛形か名前変換の設定を変更して再ビルドする。 |
| 生成元とは別のDOCXが開けない | 生成型の `Open` は既定で必要項目を照合する。項目が不足していても書ける箇所だけ更新したい場合は、0.5.0の `Open(path, allowMissingTargets: true)` と `Replace(data)` を使う。個別の取得や `Read()` で使う項目は文書に用意する。 |
| 値を設定したのにファイルに反映されない | 出力先を明示して `SaveAs` を呼び、そのファイルを開き直して確認する。 |
