---
name: document-as-data
description: DocumentAsDataをC#アプリから使うときに、Word（DOCX）の雛形作成、NuGet導入、型生成、通常項目や繰り返し明細の読み書きと保存後の確認を支援する。MERGEFIELDやコンテンツコントロールのTagを使った帳票にも対応する。
---

# DocumentAsData

既知の雛形では、利用中のパッケージ版と、通常ビルドで生成された `*.DocumentAsData.g.cs` の名前空間・型・プロパティを確認する。**実装もテストも、生成型で表せる操作を優先する。** 生成名は元のTagと異なることがある。プロパティが見つからないときは、まず生成対象と名前の対応を調べる。

## どの範囲を読み書きするか

**生成された文書のData型に明細一覧は入らない。** 明細の外にある欄を、ここでは通常項目と呼ぶ。以下は `template.docx` から生成した名前の例。

| 目的 | 選ぶ操作と理由 |
| --- | --- |
| 通常項目を一つだけ変える | `document.CustomerName = "株式会社サンプル";` で直接更新する。他の欄を上書きせずに済む。 |
| 通常項目をまとめて扱う | 既存値を引き継ぐなら `var data = document.Read();` で取得し、編集後に `document.Replace(data);`。新規出力なら `Read()` は不要。`TemplateData` を作り、通常項目の値をすべてそろえて渡す。 |
| 明細だけ扱う | `document.Items` で明細を文書順に読み、`document.Items.Replace(items);` で一覧全体を置き換える。一行だけ直すときは `var items = document.Items.ToArray();` で全件を取り出し、残す行を含めて渡す。 |
| 通常項目と明細をまとめて扱う | 読むときは `document.Read()` と `document.Items` を併用する。一括出力には通常項目と明細一覧を持つ自作型を `document.Replace(data)` に渡す。 |
| 項目名が実行時に決まる | 文字列のコンテンツコントロールなら `document.ContentControls[tag].Text`、差し込みフィールドなら `document.MergeFields[name].Text` を使う。文書全体を検索すると明細内の同名欄も含み、複数一致すると例外になる。明細内ならその行の `ContentControls` や `MergeFields` を使う。 |

`Read()` や明細の列挙で得たデータを編集しても、`Replace` するまで文書には反映されない。文書を変更したら `SaveAs` で保存する。雛形を作るときは「Wordで項目を作る」、既存の雛形を初めて使うときは「C#の型を生成する」へ進む。

[生成Data型で既存値を編集する例](../../docs/tutorial.md#2-生成したデータ型でまとめて受け渡す) · [繰り返し明細を編集する例](../../docs/tutorial.md#6-繰り返し明細を扱う)

Skillだけをコピーした場合は、[NuGet](https://www.nuget.org/packages/Marimo.DocumentAsData/) の「Project website」からソースリポジトリを開き、`docs/tutorial.md` の第2・6節と `docs/reference.md` の「繰り返しセクション」を参照する。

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

差し込みフィールドと文字列のコンテンツコントロールは `string` になる。チェックボックスは `bool`、日付選択は `DateTimeOffset` を生成する。日付を読み取る例では先に日付を入力しておく。通常項目の名前は一意にし、一括で読み書きする場合は明細内の欄とも重ならないようにする。WordのXMLマッピングでデータに連結していない欄を使う。 [開発タブを表示する](https://support.microsoft.com/ja-jp/word/show-the-developer-tab-in-word) · [コンテンツコントロールを挿入する](https://support.microsoft.com/ja-jp/word/create-a-form-in-word-that-users-can-complete-or-print)

### 明細のある帳票を作る

1. 明細の外に見出し用の文字列欄 `CustomerName` を置く。
2. 明細1件分に開始日時と終了日時のプレーンテキストのコンテンツコントロールを置き、Tagをそれぞれ `StartText`、`EndText` にする。この例では終了日時が未入力なら空文字を使う。
3. その1件分の段落全体または表の行を選択し、［開発］タブの繰り返しセクション コンテンツ コントロールで囲む。外側のセクションのTagを `Items` にする。表を使う場合も、同じTagの欄を複数行に置くだけでは明細として認識されない。

**生成元の先頭明細が型の見本になる。** この例では必要な欄をすべて含む1件を用意する。明細が複数ある場合も、各明細には同じ種類・Tagの欄をそろえる。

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

## 1件の雛形から2件の明細を出力する

「明細のある帳票を作る」で用意した `template.docx` を使う。見出しをそのまま残して明細だけを書き換える場合は、`Program.cs` を次の内容にする。明細は1件でも一覧として扱う。増えた分には元の最後の明細の構成が使われる。

```csharp
using TemplateDemo;

var templatePath = Path.Combine(AppContext.BaseDirectory, "template.docx");
var outputPath = Path.Combine(AppContext.BaseDirectory, "output.docx");
TemplateDocument.ItemsData[] items =
    [
        new() { StartText = "4月1日 09:00", EndText = "4月1日 10:30" },
        new() { StartText = "4月2日 13:00", EndText = "4月2日 15:00" }
    ];

using var document = TemplateDocument.Open(templatePath);
document.Items.Replace(items);
document.SaveAs(outputPath);

using var saved = TemplateDocument.Open(outputPath);
Console.WriteLine(saved.CustomerName);
foreach (var item in saved.Items)
{
    Console.WriteLine($"{item.StartText} ～ {item.EndText}");
}
```

保存先を生成型で開き直し、見出しが元の値のままか、開始・終了の組が入力順に2件あるかを確認する。テストでも各行の組を比較する。件数だけでは行の取り違えを見落とす。

### 見出しも一緒に差し替える場合

上の `document.Items.Replace(items);` を `document.Replace(new ReportData("株式会社サンプル", items));` に差し替える。次の宣言を `Program.cs` の末尾に置く。セクションのTag `Items` に対応する配列に、生成された明細型をそのまま使える。

```csharp
sealed record ReportData(string CustomerName, TemplateDocument.ItemsData[] Items);
```

この場合は保存後の見出しが「株式会社サンプル」に変わる。`ReportData` は一括出力用。読み戻しは上と同じく、通常項目と明細を別々に取得する。[通常項目と明細をまとめて置換する例](../../docs/reference.md#文書全体と明細をまとめて置換する)

### 空欄・欄の欠落・明細0件を区別する

* **終了日時が未入力**。欄を残して `EndText` に `""` を設定する。例えば明細が1件なら、保存後に `saved.Items.Single().EndText` が空文字であることを確認する。
* **終了日時の欄を省いた派生版**。型は両方の欄がある雛形から生成する。派生版への出力には、既存行を読まずに置換データを用意する。下の例では開始日時だけが書き込まれ、終了日時の欄は作られない。
* **明細データが0件**。空の一覧への置換は `ArgumentException` になる。空欄の1件を出力してよいかは利用者に確認する。

次の例は `Items` の中で `EndText` だけを省いた派生版を使う。入力と出力のパスをそれぞれ `variantPath`、`outputPath` に指定する。`allowMissingTargets: true` は欠けた書き込み先を飛ばすための指定で、読み取り時の値は補わない。`Read()` や明細の列挙には、それぞれの型が要求する欄が必要になる。

```csharp
using var document = TemplateDocument.Open(variantPath, allowMissingTargets: true);
document.Items.Replace([new() { StartText = "4月1日 09:00", EndText = "4月1日 10:30" }]);
document.SaveAs(outputPath);

using var saved = TemplateDocument.Open(outputPath, allowMissingTargets: true);
var section = saved.Items;
var fields = section.Items.Single().ContentControls;
Console.WriteLine(fields["StartText"].Text);               // 4月1日 09:00
Console.WriteLine(fields.Any(it => it.Tag == "EndText")); // False
```

ここでは生成された明細型に必要な欄が欠けているため、セクション内の1件に絞って欄を確認する。複数件なら `section.Items` の各行で確認する。通常の値は生成プロパティで検証し、文書全体のTag検索や内部XMLの検査に頼らない。[繰り返しセクションの制約](../../docs/reference.md#繰り返しセクションの制約)

## うまく開けないとき

| 状況 | 最初に確認すること |
| --- | --- |
| 生成型が見つからない | DOCXが `DocumentAsData` 項目に登録されているか、通常ビルドの最初のエラーは何か、実際のクラス名と名前空間は何かを調べる。 |
| プロパティが見つからない | 項目が本文にあるか、フィールドの内部名またはコントロールのTagを確認する。名前の変換結果と衝突診断も確認し、雛形か名前変換の設定を変更して再ビルドする。 |
| 生成元とは別のDOCXが開けない | 生成型の `Open` は既定で必要項目を照合する。項目が不足していても書ける箇所だけ更新したい場合は、0.5.0の `Open(path, allowMissingTargets: true)` と `Replace(data)` を使う。セクション自体がない場合は `document.Items` を取得せず、文書側の `Replace(data)` を使う。 |
| 値を設定したのにファイルに反映されない | 出力先を明示して `SaveAs` を呼び、そのファイルを開き直して確認する。 |
