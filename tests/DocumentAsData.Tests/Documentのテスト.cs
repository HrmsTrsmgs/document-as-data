using System.Diagnostics.CodeAnalysis;
using System.Xml;

using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>文書の開閉・検証・データの対応付け・保存を、呼び出し側が観測できる値とファイルの状態で検証します。</summary>
[Collection<CurrentDirectoryCollection>]
public class Documentのテスト
{
    /// <summary>項目の値に依存せず開閉・保存を確認するための正常な空の文書。</summary>
    static readonly string EmptyDocumentPath =
        Path.Combine("TestData", "空の文書.docx");
    /// <summary>氏名の差し込み結果を持つ単純形式のフィールド文書。</summary>
    static readonly string SimpleMergeFieldsPath =
        Path.Combine("TestData", "単純形式のMERGEFIELD.docx");
    /// <summary>値の置換後も複合形式のフィールドを検証できるか調べる文書。</summary>
    static readonly string ComplexMergeFieldPath =
        Path.Combine("TestData", "複合形式のMERGEFIELD.docx");
    /// <summary>一つの文字列コントロールの保存結果を確認する文書。</summary>
    static readonly string ContentControlPath =
        Path.Combine("TestData", "単一のContent Control.docx");
    /// <summary>氏名と住所を別々の Tag で対応付けるための文書。</summary>
    static readonly string ContentControlsPath =
        Path.Combine("TestData", "複数のContent Control.docx");
    /// <summary>同じ名前の文字列項目が二種類あり、対応先を一意に決められない文書。</summary>
    static readonly string AmbiguousCustomerNamePath =
        Path.Combine("TestData", "同名のMERGEFIELDとContent Control.docx");
    /// <summary>パッケージを開く操作と、必須の Tag 値を検証する操作を区別するための不正文書。</summary>
    static readonly string InvalidContentControlWithoutTagValuePath =
        Path.Combine("TestData", "Tagの値が欠落した不正なContent Control.docx");
    /// <summary>選択日時とそのオフセットを読み書きするための文書。</summary>
    static readonly string DatePickerContentControlPath =
        Path.Combine("TestData", "日付選択のContent Control.docx");

    /// <summary>パスから文書を開いている間は、元ファイルの削除が IOException になることを確認します。</summary>
    [Fact]
    public void Openはファイルを束縛します()
    {
        var copyPath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        try
        {
            var tested = Document.Open(copyPath);
            try
            {
                FluentActions.Invoking(
                    () => File.Delete(copyPath)
                ).Should().Throw<IOException>();
            }
            finally
            {
                tested.Close();
            }
        }
        finally
        {
            File.Delete(copyPath);
        }
    }

    /// <summary>Close が戻った時点で元ファイルを削除できることを確認します。</summary>
    [Fact]
    public void Closeはファイルの束縛を解除します()
    {
        var copyPath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        var tested = Document.Open(copyPath);

        tested.Close();
        FluentActions.Invoking(
            () => File.Delete(copyPath)
        ).Should().NotThrow();
    }

    /// <summary>相手が読み書き共有を許していても、開いている文書への外部書き込みは拒否されることを確認します。</summary>
    [Fact]
    public void Open中は他のStreamから元ファイルへ書き込めません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var action = () =>
        {
            // 相手側は読み書き共有を許可し、Document側が書き込みを拒むことを確認します。
            // 削除禁止だけでは、Open後の外部更新をSaveで上書きする事故を防げません。
            using var writer = File.Open(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
        };

        action.Should().Throw<IOException>();
    }

    /// <summary>明示的な Close を省いても、Dispose 後は元ファイルを削除できることを確認します。</summary>
    [Fact]
    public void Disposeはファイルの束縛を解除します()
    {
        var copyPath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        var tested = Document.Open(copyPath);

        tested.Should().NotBeNull();
        tested.Dispose();
        FluentActions.Invoking(
            () => File.Delete(copyPath)
        ).Should().NotThrow();
    }

    /// <summary>呼び出し側が開いた FileStream を渡し、文書の開閉が成功することを確認します。</summary>
    [Fact]
    public void OpenはFileStream上の文書を開きます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite);

        var action = () =>
        {
            using var document = Document.Open(stream);
        };

        action.Should().NotThrow();
    }

    /// <summary>メモリに用意した DOCX をパス指定なしで開閉できることを確認します。</summary>
    [Fact]
    public void OpenはMemoryStream上の文書を開きます()
    {
        using var stream = TestDocument.CreateMemoryStream(EmptyDocumentPath);

        var action = () =>
        {
            using var document = Document.Open(stream);
        };

        action.Should().NotThrow();
    }

    /// <summary>入力に書き込み権限がなくても、保存済みの差し込み結果を読み取れることを確認します。</summary>
    [Fact]
    public void Openは読み取り専用のStream上の文書を開きます()
    {
        using var stream = new MemoryStream(File.ReadAllBytes(SimpleMergeFieldsPath), writable: false);
        using var tested = Document.Open(stream);

        tested.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>入力を巻き戻せなくても、差し込み結果を名前で読み取れることを確認します。</summary>
    [Fact]
    public void OpenはシークできないStream上の文書を開きます()
    {
        using var stream = new NonSeekableReadStream(File.OpenRead(SimpleMergeFieldsPath));
        using var tested = Document.Open(stream);

        tested.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>入力の現在位置より前のバイトを飛ばし、後続の DOCX から氏名を読み取れることを確認します。</summary>
    /// <param name="prefixLength">DOCX の前に置き、読み込み開始位置までに飛ばすバイト数。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(17)]
    public void OpenはStreamの現在位置を文書の先頭として読み込みます(int prefixLength)
    {
        using var stream = new MemoryStream(
            [.. new byte[prefixLength], .. File.ReadAllBytes(SimpleMergeFieldsPath)]);
        stream.Position = prefixLength;
        using var tested = Document.Open(stream);

        tested.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>空の入力は InvalidDataException となり、入力は空で読み取り可能なまま残ることを確認します。</summary>
    /// <param name="seekable">入力がシーク操作に対応する場合は true。</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Openは空のStreamで失敗しても呼び出し側のStreamを閉じません(bool seekable)
    {
        using var source = new MemoryStream();
        using Stream stream = seekable ? source : new NonSeekableReadStream(source);
        var tested = () =>
        {
            using var document = Document.Open(stream);
        };

        tested.Should().Throw<InvalidDataException>();
        stream.CanRead.Should().BeTrue();
        source.ToArray().Should().BeEmpty();
    }

    /// <summary>ZIP パッケージを持たない 0 バイトのファイルが InvalidDataException になることを確認します。</summary>
    [Fact]
    public void Openは内容が0バイトのファイルを文書として開きません()
    {
        // 空白のページを持つ正常なDOCXではなく、ZIPパッケージ自体がない0バイトの固定データです。
        var action = () =>
        {
            using var document = Document.Open(@"TestData\内容が0バイトの不正文書.docx");
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>空ファイルの読み込み失敗後、文書を取得できなくても元ファイルを削除できることを確認します。</summary>
    [Fact]
    public void Openは0バイトのファイルで失敗してもファイルを束縛しません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(@"TestData\内容が0バイトの不正文書.docx");
        try
        {
            // Documentを取得できない失敗でも、利用側が元ファイルを削除できることを確認します。
            FluentActions.Invoking(
                () => Document.Open(filePath)
            ).Should().Throw<InvalidDataException>();

            FluentActions.Invoking(
                () => File.Delete(filePath)
            ).Should().NotThrow();
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    /// <summary>本文の解析で XmlException が発生した直後に、元ファイルを排他的に開き直せることを確認します。</summary>
    [Fact]
    public void Openは本文XMLが途中で切れた文書で失敗してもファイルを直ちに排他的に開き直せます()
    {
        // ZIPは成立しますが、word/document.xmlがw:bodyの開始タグ直後で切れた固定データです。
        var filePath = @"TestData\本文XMLが途中で切れた不正文書.docx";
        var open = () =>
        {
            using var document = Document.Open(filePath);
        };

        open.Should().Throw<XmlException>();

        // Documentを取得できない失敗の直後でも、利用側が元ファイルを排他的に開けます。
        var reopen = () =>
        {
            using var file = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        };

        reopen.Should().NotThrow();
    }

    /// <summary>書き込み専用の入力は拒否され、呼び出し側の書き込み権限と元のバイト列が保たれることを確認します。</summary>
    [Fact]
    public void Openは読み取り不可のStreamを内容を変更せず閉じずに拒否します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        var original = File.ReadAllBytes(filePath);
        try
        {
            using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Write))
            {
                var tested = () =>
                {
                    using var document = Document.Open(stream);
                };

                tested.Should().Throw<Exception>();
                stream.CanWrite.Should().BeTrue();
            }

            File.ReadAllBytes(filePath).Should().Equal(original);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    /// <summary>再保存でパッケージが大きくなる DOCX でも、固定容量の入力を使って開閉できることを確認します。</summary>
    [Fact]
    public void Openは開閉でサイズが増える文書も固定容量のMemoryStreamで開いて閉じられます()
    {
        // byte[]を渡すMemoryStreamは拡張できません。共通補助の拡張可能Streamとは異なる条件です。
        // 空の文書.docxは正常なOOXMLですが、SDK 3.5.1で開閉するとZIPが918から924バイトへ増えます。
        // XMLの内容が同じでも再圧縮・再保存すると再現しなくなるため、原本のバイト列を保ちます。
        using var stream = new MemoryStream(File.ReadAllBytes(EmptyDocumentPath));

        var action = () =>
        {
            using var document = Document.Open(stream);
        };

        action.Should().NotThrow();
    }

    /// <summary>検証指定を省略すると、必須の Tag 値を欠くファイルも開けることを確認します。</summary>
    [Fact]
    public void Openは検証指定を省略した場合不正なOOXMLも開きます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(InvalidContentControlWithoutTagValuePath);
        using var temporaryFile = new TemporaryFile(filePath);
        var action = () =>
        {
            using var document = Document.Open(filePath);
        };

        action.Should().NotThrow();
    }

    /// <summary>検証を無効にして正常なファイルを開閉できることを確認します。</summary>
    [Fact]
    public void Openは検証しない場合正常なOOXMLを開きます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        var action = () =>
        {
            using var document = Document.Open(filePath, false);
        };

        action.Should().NotThrow();
    }

    /// <summary>検証を明示的に無効にすると、必須の Tag 値を欠くファイルも開けることを確認します。</summary>
    [Fact]
    public void Openは検証しない場合不正なOOXMLも開きます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(InvalidContentControlWithoutTagValuePath);
        using var temporaryFile = new TemporaryFile(filePath);
        var action = () =>
        {
            using var document = Document.Open(filePath, false);
        };

        action.Should().NotThrow();
    }

    /// <summary>検証を有効にして正常な繰り返しセクションを開き、明細が2件とも見えることを確認します。</summary>
    [Fact]
    public void Openは検証する場合正常な繰り返しセクションを開けます()
    {
        // w15:repeatingSectionは明細全体、w15:repeatingSectionItemは各明細を表す
        // Office 2013の要素です。通常項目だけでなく、明細2件を含む文書を検証して開きます。
        using var document = Document.Open(
            Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"), validate: true);

        document.RepeatingSections["Items"].Items.Should().HaveCount(2);
    }

    /// <summary>検証付きでストリームから開いた場合も、正常な明細が2件とも見えることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証する場合正常な繰り返しセクションを開けます()
    {
        using var stream = TestDocument.CreateMemoryStream(
            Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));
        using var document = Document.Open(stream, validate: true);

        document.RepeatingSections["Items"].Items.Should().HaveCount(2);
    }

    /// <summary>セクションの表示名に必須の値が欠けたファイルは、検証付きの読み込みで拒否されることを確認します。</summary>
    [Fact]
    public void Openは検証する場合セクション名の値が欠落した不正な繰り返しセクションを拒否します()
    {
        // 意図的な不正データです。w15:sectionTitleはWordに表示するセクション名を持ち、
        // その必須属性w:valを欠落させています。データ項目のIDであるTagの欠落ではありません。
        // mc:Ignorable="w15"があるため、Office 2010対象では要素ごと無視され得ます。
        var action = () =>
        {
            using var document = Document.Open(
                Path.Combine("TestData", "セクション名の値が欠落した不正な繰り返しセクション.docx"), validate: true);
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>同じ表示名の欠落を、ストリームからの検証付き読み込みでも検出することを確認します。</summary>
    [Fact]
    public void Stream版Openは検証する場合セクション名の値が欠落した不正な繰り返しセクションを拒否します()
    {
        // 同じ不正文書をStreamからも検証します。詳細なOOXMLは直前のファイル版テストを参照します。
        using var stream = TestDocument.CreateMemoryStream(
            Path.Combine("TestData", "セクション名の値が欠落した不正な繰り返しセクション.docx"));
        var action = () =>
        {
            using var document = Document.Open(stream, validate: true);
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>パスから正常な空の文書を検証付きで開閉できることを確認します。</summary>
    [Fact]
    public void Openは検証する場合正常なOOXMLを開きます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        var action = () =>
        {
            using var document = Document.Open(filePath, true);
        };

        action.Should().NotThrow();
    }

    /// <summary>必須の Tag 値を欠くファイルを検証すると InvalidDataException になることを確認します。</summary>
    [Fact]
    public void Openは検証する場合不正なOOXMLで失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(InvalidContentControlWithoutTagValuePath);
        using var temporaryFile = new TemporaryFile(filePath);
        var action = () =>
        {
            using var document = Document.Open(filePath, true);
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>真偽値として解釈できないチェック状態を、項目の取得前に文書の検証で検出することを確認します。</summary>
    [Fact]
    public void Openは検証する場合不正なチェック状態を持つCheckBoxで失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(
            Path.Combine("TestData", "不正なチェック状態を持つCheckBox.docx"));
        using var temporaryFile = new TemporaryFile(filePath);
        // w14:checkboxはOffice 2010の要素です。w14:checkedのvalを、
        // 真偽値として無効な「invalid」にした、意図的に不正な固定DOCXです。
        // mc:Ignorable="w14"があるため、Office 2007対象の検証では無視されます。
        // IsCheckedを読んだときではなく、検証を依頼したOpenで拒否する仕様です。
        var action = () =>
        {
            using var document = Document.Open(filePath, validate: true);
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>ファイルの検証が失敗しても、その直後に元ファイルを削除できることを確認します。</summary>
    [Fact]
    public void Openは検証に失敗してもファイルを束縛しません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(InvalidContentControlWithoutTagValuePath);
        try
        {
            FluentActions.Invoking(
                () => Document.Open(filePath, true)
            ).Should().Throw<InvalidDataException>();

            FluentActions.Invoking(
                () => File.Delete(filePath)
            ).Should().NotThrow();
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    /// <summary>ストリーム版でも検証指定を省略すると、必須の Tag 値を欠く文書が開けることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証指定を省略した場合不正なOOXMLも開きます()
    {
        using var stream = TestDocument.CreateMemoryStream(InvalidContentControlWithoutTagValuePath);

        var action = () =>
        {
            using var document = Document.Open(stream);
        };

        action.Should().NotThrow();
    }

    /// <summary>正常な文書を入れたストリームは、検証を明示的に無効にしても開けることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証しない場合正常なOOXMLを開きます()
    {
        using var stream = TestDocument.CreateMemoryStream(EmptyDocumentPath);

        var action = () =>
        {
            using var document = Document.Open(stream, false);
        };

        action.Should().NotThrow();
    }

    /// <summary>検証を無効にしたストリーム版が、必須の Tag 値を欠く文書を受け付けることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証しない場合不正なOOXMLも開きます()
    {
        using var stream = TestDocument.CreateMemoryStream(InvalidContentControlWithoutTagValuePath);

        var action = () =>
        {
            using var document = Document.Open(stream, false);
        };

        action.Should().NotThrow();
    }

    /// <summary>正常な文書を入れたストリームを検証付きで開けることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証する場合正常なOOXMLを開きます()
    {
        using var stream = TestDocument.CreateMemoryStream(EmptyDocumentPath);

        var action = () =>
        {
            using var document = Document.Open(stream, true);
        };

        action.Should().NotThrow();
    }

    /// <summary>ストリーム版でも必須の Tag 値の欠落は検証時に InvalidDataException になることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証する場合不正なOOXMLで失敗します()
    {
        using var stream = TestDocument.CreateMemoryStream(InvalidContentControlWithoutTagValuePath);

        var action = () =>
        {
            using var document = Document.Open(stream, true);
        };

        action.Should().Throw<InvalidDataException>();
    }

    /// <summary>文書の検証が失敗しても、入力ストリームで読み取りと書き込みを続けられることを確認します。</summary>
    [Fact]
    public void Stream版Openは検証に失敗しても呼び出し側のStreamを閉じません()
    {
        using var stream = TestDocument.CreateMemoryStream(InvalidContentControlWithoutTagValuePath);

        FluentActions.Invoking(
            () => Document.Open(stream, true)
        ).Should().Throw<InvalidDataException>();

        stream.CanRead.Should().BeTrue();
        stream.CanWrite.Should().BeTrue();
    }

    /// <summary>メモリから開いた文書でも CustomerName に保存された差し込み結果を取得できることを確認します。</summary>
    [Fact]
    public void Stream版でもMERGEFIELDを読み取れます()
    {
        using var stream = TestDocument.CreateMemoryStream(SimpleMergeFieldsPath);
        using var document = Document.Open(stream);

        document.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>入力容量の制約にかかわらず Save は拒否され、破棄後まで入力のバイト列が保たれることを確認します。</summary>
    /// <param name="expandable">入力のメモリストリームが容量を拡張できる場合は true。</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stream版のSaveは元のStreamを変更せずにNotSupportedExceptionを投げます(bool expandable)
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        using var stream = expandable
            ? TestDocument.CreateMemoryStream(SimpleMergeFieldsPath)
            : new MemoryStream([.. original]);

        using (var document = Document.Open(stream))
        {
            document.MergeFields["CustomerName"].Text = "変更後";
            var action = () => document.Save();

            // 容量不足ではなく、Stream版では元へのSaveを提供しないという制約です。
            // 拡張可能なStreamでも同じように拒否します。
            action.Should().Throw<NotSupportedException>();
            stream.ToArray().Should().Equal(original);
        }

        // 拒否した保存がDispose時に実行されることもありません。
        stream.ToArray().Should().Equal(original);
    }

    /// <summary>変更した文書を保存せず破棄しても、入力の DOCX はバイト単位で保たれることを確認します。</summary>
    [Fact]
    public void DisposeはSaveしていない変更を元のStreamへ書き込みません()
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        using var stream = TestDocument.CreateMemoryStream(SimpleMergeFieldsPath);

        using (var document = Document.Open(stream))
        {
            document.MergeFields["CustomerName"].Text = "保存しない変更";
        }

        // 値だけでなく、SDKによるZIPの書き直しも元Streamへ漏らさないことを確認します。
        stream.ToArray().Should().Equal(original);
    }

    /// <summary>文書を破棄しても呼び出し側の入力ストリームは読み書き可能なことを確認します。</summary>
    [Fact]
    public void Disposeは呼び出し側から渡されたStreamを閉じません()
    {
        using var stream = TestDocument.CreateMemoryStream(EmptyDocumentPath);
        var document = Document.Open(stream);

        document.Dispose();

        stream.CanRead.Should().BeTrue();
        stream.CanWrite.Should().BeTrue();
    }

    /// <summary>文字列プロパティの名前を Tag に対応付けて、氏名と住所を一度に取得できることを確認します。</summary>
    [Fact]
    public void Readはプロパティ名と同じTagのContentControlからオブジェクトを読み込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Read<DocumentData>()
            .Should().BeEquivalentTo(
                new DocumentData
                {
                    CustomerName = "山田太郎",
                    Address = "東京都"
                });
    }

    /// <summary>顧客名のプロパティに同名の MERGEFIELD の表示結果を読み込めることを確認します。</summary>
    [Fact]
    public void Readはプロパティ名と同じMERGEFIELDからオブジェクトを読み込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Read<CustomerNameOnlyDocumentData>()
            .Should().BeEquivalentTo(
                new CustomerNameOnlyDocumentData
                {
                    CustomerName = "株式会社○○"
                });
    }

    /// <summary>属性を付けていない CustomerName に、Tag が customerName の入力値を読み込めることを確認します。</summary>
    [Fact]
    public void Readは自動変換したプロパティ名と一致するTagからオブジェクトを読み込みます()
    {
        using var document = Document.Open(@"TestData\customerForm.docx");

        // 文書のTagはcustomerNameです。対応属性を付けずにCustomerNameへ読み込みます。
        document.Read<CustomerNameOnlyDocumentData>()
            .CustomerName.Should().Be("山田太郎");
    }

    /// <summary>値型を読み込み先にしても氏名と住所の両方が戻り値に残ることを確認します。</summary>
    [Fact]
    public void ReadはContentControlから構造体のプロパティへ読み込みます()
    {
        using var document = Document.Open(ContentControlsPath);

        document.Read<StructDocumentData>()
            .Should().BeEquivalentTo(
                new StructDocumentData
                {
                    CustomerName = "山田太郎",
                    Address = "東京都"
                });
    }

    /// <summary>型の共有値を保持したまま、インスタンスに属する住所だけを読み込むことを確認します。</summary>
    [Fact]
    public void Readはstaticプロパティを変更せずインスタンスのプロパティへ読み込みます()
    {
        using var document = Document.Open(ContentControlsPath);
        DocumentDataWithStaticProperty.CustomerName = "共有値";
        try
        {
            document.Read<DocumentDataWithStaticProperty>()
                .Address.Should().Be("東京都");
            DocumentDataWithStaticProperty.CustomerName.Should().Be("共有値");
        }
        finally
        {
            DocumentDataWithStaticProperty.CustomerName = "";
        }
    }

    /// <summary>先頭が小文字の差し込み名を、属性を使わず CustomerName に対応付けられることを確認します。</summary>
    [Fact]
    public void Readは自動変換したプロパティ名と一致するMERGEFIELDからオブジェクトを読み込みます()
    {
        using var document = Document.Open(@"TestData\customerData.docx");

        // MERGEFIELD名はcustomerNameです。対応属性なしのCustomerNameへ読み込みます。
        document.Read<CustomerNameOnlyDocumentData>()
            .CustomerName.Should().Be("株式会社○○");
    }

    /// <summary>チェック済みの termsAccepted を、属性なしの TermsAccepted に true として読み込めることを確認します。</summary>
    [Fact]
    public void Readは自動変換したプロパティ名と一致するCheckBoxのTagからオブジェクトを読み込みます()
    {
        using var document = Document.Open(@"TestData\acceptanceForm.docx");

        // チェック済みのTagはtermsAcceptedです。対応属性なしのTermsAcceptedへ読み込みます。
        document.Read<AcceptanceDocumentData>()
            .TermsAccepted.Should().BeTrue();
    }

    /// <summary>deliveryDate を、属性なしの DeliveryDate に日時として読み込めることを確認します。</summary>
    [Fact]
    public void Readは自動変換したプロパティ名と一致する日付選択ContentControlのTagからオブジェクトを読み込みます()
    {
        using var document = Document.Open(@"TestData\deliveryForm.docx");

        // 文書のTagはdeliveryDateです。対応属性なしのDeliveryDateへ読み込みます。
        document.Read<DateDocumentData>().DeliveryDate
            .Should().Be(new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>属性で名前を指定すると、文書の氏名と住所を別名のプロパティに取り込めることを確認します。</summary>
    [Fact]
    public void ReadはDocumentItemName属性で指定した名前からオブジェクトを読み込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Read<AttributedDocumentData>()
            .Should().BeEquivalentTo(
                new AttributedDocumentData
                {
                    Name = "山田太郎",
                    Location = "東京都"
                });
    }

    /// <summary>日付選択欄から選択済みの日時を DateTimeOffset として取得できることを確認します。</summary>
    [Fact]
    public void Readは日付選択ContentControlからDateTimeOffsetプロパティを読み込みます()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(DatePickerContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        document.Read<DateDocumentData>().DeliveryDate
            .Should().Be(
                new DateTimeOffset(
                    2026,
                    9,
                    4,
                    0,
                    0,
                    0,
                    TimeSpan.Zero));
    }

    /// <summary>属性で指定した日付項目が見つからない場合は DocumentMappingException になることを確認します。</summary>
    [Fact]
    public void Readは対応する日付選択ContentControlがない場合に失敗します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(DatePickerContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        var action = () => document.Read<MissingDateDocumentData>();

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>文字列を代入できる object 型でも、読み込み先としては拒否されることを確認します。</summary>
    [Fact]
    public void Readはobject型のプロパティへの読み込みに失敗します()
    {
        using var document = Document.Open(ContentControlsPath);

        var action = () => document.Read<ObjectPropertyDocumentData>();

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>二種類の文字列項目が同じ顧客名を持つ場合、読み込み先を暗黙に選ばず失敗することを確認します。</summary>
    [Fact]
    public void Readは同名のMERGEFIELDとContentControlがある場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(AmbiguousCustomerNamePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        var action = () =>
            document.Read<CustomerNameOnlyDocumentData>();

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>通常項目と明細リストを同時に渡すと、それぞれ対応する項目へ書き込まれることを確認します。</summary>
    [Fact]
    public void Replaceは通常項目と繰り返し明細を同じオブジェクトから書き込みます()
    {
        using var stream = 通常項目と明細を持つ文書を用意する();
        using var document = Document.Open(stream);

        document.Replace(new
        {
            CustomerName = "山田太郎",
            Items = new[] { new { ItemName = "商品C" } }
        });

        document.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
        document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品C");
    }

    /// <summary>一括置換時に明細の書き込み先が欠けていれば、通常項目の元の値が保持されることを確認します。</summary>
    [Fact]
    public void Replaceは既定で明細の書き込み先が欠けていれば通常項目も変更しません()
    {
        using var stream = 通常項目と明細を持つ文書を用意する();
        using var tested = Document.Open(stream);
        var data =
            new
            {
                CustomerName = "変更後の氏名",
                Items = new[] { new { ItemName = "商品C", Code = "C001" } }
            };

        var replace = () => tested.Replace(data);

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Code*");
        tested.ContentControls["CustomerName"].Text.Should().Be("文書全体の商品名");
    }

    /// <summary>通常項目をCustomerName、明細項目をItemNameにした文書を用意します。</summary>
    /// <returns>編集可能な文書ストリームです。</returns>
    static MemoryStream 通常項目と明細を持つ文書を用意する()
    {
        var stream = TestDocument.CreateMemoryStream(Path.Combine("TestData", "明細の内外に同じTag.docx"));
        using (var package = WordprocessingDocument.Open(stream, true))
        {
            var body = package.MainDocumentPart?.Document?.Body
                ?? throw new InvalidOperationException("文書本文がありません。");
            body.Descendants<Tag>().First().Val = "CustomerName";
        }
        stream.Position = 0;
        return stream;
    }
    /// <summary>氏名と住所を同時に渡すと、それぞれ同名の Tag に対応する文字列が更新されることを確認します。</summary>
    [Fact]
    public void Replaceはプロパティ名と同じTagのContentControlへオブジェクトを書き込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Replace(
            new DocumentData
            {
                CustomerName = "変更後の氏名",
                Address = "変更後の住所"
            });

        document.ContentControls["CustomerName"].Text
            .Should().Be("変更後の氏名");
        document.ContentControls["Address"].Text
            .Should().Be("変更後の住所");
    }

    /// <summary>属性のない CustomerName から先頭が小文字の customerName にも書き込めることを確認します。</summary>
    [Fact]
    public void Replaceは自動変換したプロパティ名と一致するTagへオブジェクトを書き込みます()
    {
        using var document = Document.Open(@"TestData\customerForm.docx");

        // 対応属性なしのCustomerNameから、文書のTag customerNameへ書き込みます。
        document.Replace(
            new CustomerNameOnlyDocumentData
            {
                CustomerName = "変更後の氏名"
            });

        document.ContentControls["customerName"].Text.Should().Be("変更後の氏名");
    }

    /// <summary>住所は更新され、static プロパティと同名の氏名欄は元の文字列を保つことを確認します。</summary>
    [Fact]
    public void Replaceはstaticプロパティを使わずインスタンスのプロパティだけを文書へ書き込みます()
    {
        using var document = Document.Open(ContentControlsPath);
        DocumentDataWithStaticProperty.CustomerName = "共有値";
        try
        {
            document.Replace(new DocumentDataWithStaticProperty { Address = "大阪府" });

            document.ContentControls["Address"].Text.Should().Be("大阪府");
            document.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
        }
        finally
        {
            DocumentDataWithStaticProperty.CustomerName = "";
        }
    }

    /// <summary>属性なしの TermsAccepted に false を渡して、対応するチェック済み項目を解除できることを確認します。</summary>
    [Fact]
    public void Replaceは自動変換したプロパティ名と一致するCheckBoxのTagへオブジェクトを書き込みます()
    {
        using var document = Document.Open(@"TestData\acceptanceForm.docx");

        // 対応属性なしのTermsAcceptedから、Tag termsAcceptedのチェック済み項目を解除します。
        document.Replace(
            new AcceptanceDocumentData
            {
                TermsAccepted = false
            });

        document.CheckBoxes["termsAccepted"].IsChecked.Should().BeFalse();
    }

    /// <summary>属性なしの DeliveryDate に渡した日時で、deliveryDate の選択値を変更できることを確認します。</summary>
    [Fact]
    public void Replaceは自動変換したプロパティ名と一致する日付選択ContentControlのTagへオブジェクトを書き込みます()
    {
        using var document = Document.Open(@"TestData\deliveryForm.docx");

        // 対応属性なしのDeliveryDateから、Tag deliveryDateの日付を変更します。
        document.Replace(
            new DateDocumentData
            {
                DeliveryDate = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero)
            });

        document.DatePickers["deliveryDate"].SelectedDateTime
            .Should().Be(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>名前が一致しないプロパティでも、対応属性で指定した氏名欄と住所欄を更新できることを確認します。</summary>
    [Fact]
    public void ReplaceはDocumentItemName属性で指定した名前へオブジェクトを書き込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Replace(
            new AttributedDocumentData
            {
                Name = "変更後の氏名",
                Location = "変更後の住所"
            });

        document.ContentControls["CustomerName"].Text
            .Should().Be("変更後の氏名");
        document.ContentControls["Address"].Text
            .Should().Be("変更後の住所");
    }

    /// <summary>属性で指定した文書項目が存在しない場合は、書き込みが DocumentMappingException になることを確認します。</summary>
    [Fact]
    public void ReplaceはDocumentItemName属性で指定した項目が存在しない場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        var action = () =>
            document.Replace(
                new MissingDocumentItemData
                {
                    Value = "変更後"
                });

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>二つのプロパティが同じ文書項目を指定すると、書き込み時に対応付けエラーになることを確認します。</summary>
    [Fact]
    public void Replaceは複数プロパティが同じ文書項目を指定した場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        var action = () =>
            document.Replace(
                new DuplicateDocumentItemData
                {
                    FirstValue = "1",
                    SecondValue = "2"
                });

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>属性で明示した項目の書き込み元に公開 getter がなければ、対応付けエラーになることを確認します。</summary>
    [Fact]
    public void ReplaceはDocumentItemName属性を付けたプロパティにpublicなgetterがない場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        var action = () =>
            document.Replace(
                new AttributedPropertyWithoutPublicGetterData());

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>属性のない書き込み専用プロパティがあっても、読み取り可能な氏名を文書へ反映できることを確認します。</summary>
    [Fact]
    public void ReplaceはDocumentItemName属性のない書き込み専用プロパティを無視します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Replace(
            new DocumentDataWithWriteOnlyProperty
            {
                CustomerName = "変更後の氏名"
            });

        document.ContentControls["CustomerName"].Text
            .Should().Be("変更後の氏名");
    }

    /// <summary>未対応の DateTime 型を渡した場合は、項目名を属性で指定しても書き込めないことを確認します。</summary>
    [Fact]
    public void Replaceは対応していないプロパティ型の場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        var action = () =>
            document.Replace(
                new UnsupportedPropertyTypeData
                {
                    Value = DateTime.Today
                });

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>オフセット付きの日時を持つオブジェクトで日付選択欄の選択値を更新できることを確認します。</summary>
    [Fact]
    public void ReplaceはDateTimeOffsetプロパティを日付選択ContentControlへ書き込みます()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(DatePickerContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        document.Replace(
            new DateDocumentData
            {
                DeliveryDate = new DateTimeOffset(
                    2027,
                    1,
                    2,
                    0,
                    0,
                    0,
                    TimeSpan.FromHours(9))
            });

        document.DatePickers["DeliveryDate"].SelectedDateTime
            .Should().Be(
                new DateTimeOffset(
                    2027,
                    1,
                    2,
                    0,
                    0,
                    0,
                    TimeSpan.FromHours(9)));
    }

    /// <summary>対応属性で指定した日付選択欄が文書にない場合は、書き込みが対応付けエラーとなることを確認します。</summary>
    [Fact]
    public void Replaceは対応する日付選択ContentControlがない場合に失敗します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(DatePickerContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        var action = () =>
            document.Replace(
                new MissingDateDocumentData
                {
                    DeliveryDate = new DateTimeOffset(
                        2027,
                        1,
                        2,
                        0,
                        0,
                        0,
                        TimeSpan.FromHours(9))
                });

        action.Should().Throw<DocumentMappingException>();
    }

    /// <summary>顧客名と同名の差し込み欄にプロパティの文字列が反映されることを確認します。</summary>
    [Fact]
    public void Replaceはプロパティ名と同じMERGEFIELDへオブジェクトを書き込みます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Replace(
            new CustomerNameOnlyDocumentData
            {
                CustomerName = "変更後の氏名"
            });

        document.MergeFields["CustomerName"].Text
            .Should().Be("変更後の氏名");
    }

    /// <summary>文書の差し込み名が customerName でも、属性なしの CustomerName から書き込めることを確認します。</summary>
    [Fact]
    public void Replaceは自動変換したプロパティ名と一致するMERGEFIELDへオブジェクトを書き込みます()
    {
        using var document = Document.Open(@"TestData\customerData.docx");

        // 対応属性なしのCustomerNameから、MERGEFIELD名customerNameへ書き込みます。
        document.Replace(
            new CustomerNameOnlyDocumentData
            {
                CustomerName = "変更後の氏名"
            });

        document.MergeFields["customerName"].Text.Should().Be("変更後の氏名");
    }

    /// <summary>単純形式の差し込み結果を更新して保存しても、結果内にある別の入力欄のTagと値が残ることを確認します。</summary>
    [Fact]
    public void Replaceは単純MERGEFIELDの結果を更新して保存しても結果内の別TagのContentControlを保持します()
    {
        using var source = TestDocument.CreateMemoryStream(SimpleMergeFieldsPath);
        AddContentControlToCustomerNameResult(source, tag: "Other", text: "元の値");
        using var document = Document.Open(source, validate: true);
        using var output = new MemoryStream();

        document.Replace(new { CustomerName = "更新後" });
        document.SaveAs(output);

        output.Position = 0;
        using var saved = Document.Open(output, validate: true);
        saved.MergeFields["CustomerName"].Text.Should().Be("更新後");
        saved.ContentControls.Should().ContainSingle(it => it.Tag == "Other")
            .Which.Text.Should().Be("元の値");
    }

    /// <summary>既存の差し込み結果に、独立したTagと値を持つ文字列入力欄を加えます。</summary>
    /// <param name="source">CustomerNameの単純形式の差し込みフィールドを持つ文書です。</param>
    /// <param name="tag">入力欄のTagです。</param>
    /// <param name="text">入力欄の元の値です。</param>
    static void AddContentControlToCustomerNameResult(MemoryStream source, string tag, string text)
    {
        using (var package = WordprocessingDocument.Open(source, true))
        {
            var customerNameField = package.RequiredDocument.Descendants<Wordprocessing.SimpleField>()
                .Single(it => it.Instruction?.Value == """ MERGEFIELD "CustomerName" """);
            customerNameField.AppendChild(
                new Wordprocessing.SdtRun(
                    new Wordprocessing.SdtProperties(
                        new Wordprocessing.Tag { Val = tag },
                        new Wordprocessing.SdtContentText()),
                    new Wordprocessing.SdtContentRun(new Wordprocessing.Run(new Wordprocessing.Text(text)))));
        }

        source.Position = 0;
    }

    /// <summary>同名の差し込み欄と文字列コントロールがある場合、書き込み先が曖昧なため失敗することを確認します。</summary>
    [Fact]
    public void Replaceは同名のMERGEFIELDとContentControlがある場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(AmbiguousCustomerNamePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        var action = () =>
            document.Replace(
                new CustomerNameOnlyDocumentData
                {
                    CustomerName = "変更後"
                });

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>氏名だけを渡すと氏名欄が更新され、書き込み元にない住所欄は元の値を保つことを確認します。</summary>
    [Fact]
    public void Replaceは書き込み元に対応プロパティがないContentControlを変更しません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.Replace(
            new CustomerNameOnlyDocumentData
            {
                CustomerName = "変更後の氏名"
            });

        document.ContentControls["CustomerName"].Text
            .Should().Be("変更後の氏名");
        document.ContentControls["Address"].Text
            .Should().Be("東京都");
    }

    /// <summary>元ファイルを保存後に開き直すと、変更した差し込み結果を取得できることを確認します。</summary>
    [Fact]
    public void Saveは開いているファイルへ変更を保存します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using (var document = Document.Open(filePath))
        {
            document.MergeFields["CustomerName"].Text = "変更後";
            document.Save();
        }

        using var saved = Document.Open(filePath);
        saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>相対パスで開いた後に作業ディレクトリを変更しても、元のパスだけを更新することを確認します。</summary>
    [Fact]
    public void Saveは作業ディレクトリが変わっても相対パスで開いた元ファイルへ保存します()
    {
        var originalDirectory = Environment.CurrentDirectory;
        var sourceDirectory = Directory.CreateTempSubdirectory("DocumentAsData-Source-");
        var otherDirectory = Directory.CreateTempSubdirectory("DocumentAsData-Other-");
        var sourcePath = Path.Combine(sourceDirectory.FullName, "文書.docx");
        var otherPath = Path.Combine(otherDirectory.FullName, "文書.docx");

        try
        {
            File.Copy(SimpleMergeFieldsPath, sourcePath);
            File.Copy(EmptyDocumentPath, otherPath);
            Environment.CurrentDirectory = sourceDirectory.FullName;

            using (var document = Document.Open("文書.docx"))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                Environment.CurrentDirectory = otherDirectory.FullName;

                document.Save();
            }

            Environment.CurrentDirectory = originalDirectory;
            using var saved = Document.Open(sourcePath);
            saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
            // 新しい作業ディレクトリにある同名ファイルへ上書きしてはいけません。
            File.ReadAllBytes(otherPath).Should().Equal(File.ReadAllBytes(EmptyDocumentPath));
        }
        finally
        {
            Environment.CurrentDirectory = originalDirectory;
            File.Delete(sourcePath);
            File.Delete(otherPath);
            sourceDirectory.Delete();
            otherDirectory.Delete();
        }
    }

    /// <summary>保存完了後も、文書を開いている間は別の書き込み用ストリームを開けないことを確認します。</summary>
    [Fact]
    public void Save後も他のStreamから元ファイルへ書き込めません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        document.Save();

        var action = () =>
        {
            // Saveは保存中だけ元ファイルの束縛を解除するため、戻った後に書き込み禁止が復元されることを確認します。
            using var writer = File.Open(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
        };

        action.Should().Throw<IOException>();
    }

    /// <summary>保存を妨げた読み取りハンドルを閉じた後も、文書自身が外部書き込みを防ぐことを確認します。</summary>
    [Fact]
    public void Saveに失敗した後も他のStreamから元ファイルへ書き込めません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        // 別の読み取り用Streamが書き込みを拒否することで、Saveを失敗させます。
        using (var reader = File.OpenRead(filePath))
        {
            FluentActions.Invoking(document.Save).Should().Throw<IOException>();
        }

        var action = () =>
        {
            // readerを閉じた後なので、ここでの書き込み禁止はDocument自身によるものです。
            using var writer = File.Open(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
        };

        action.Should().Throw<IOException>();
    }

    /// <summary>元ファイルを書き込み用に開けない場合、保存は IOException となり元のバイト列が保たれることを確認します。</summary>
    [Fact]
    public void Saveは元ファイルの書き込みが禁止されている場合に内容を変更せず失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        var original = File.ReadAllBytes(filePath);
        using var tested = Document.Open(filePath);
        tested.MergeFields["CustomerName"].Text = "変更後";
        // 別の読み取り用Streamで書き込み開始を妨げます。
        // 保存途中の任意の失敗ではなく、保存先を開けない場合の元ファイル保護を確認します。
        using var reader = File.OpenRead(filePath);

        FluentActions.Invoking(tested.Save)
            .Should().Throw<IOException>();

        File.ReadAllBytes(filePath).Should().Equal(original);
    }

    /// <summary>保存を妨げたハンドルを閉じると、同じ文書で再試行して編集内容を保存できることを確認します。</summary>
    [Fact]
    public void Saveが元ファイルへの書き込みに失敗しても編集内容を保持して再保存できます()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using (var document = Document.Open(filePath))
        {
            document.MergeFields["CustomerName"].Text = "変更後";
            // 別の読み取り用Streamで保存を妨げます。原因を取り除いた後、同じDocumentで再試行します。
            using (var reader = File.OpenRead(filePath))
            {
                FluentActions.Invoking(document.Save).Should().Throw<IOException>();
            }

            document.Save();
        }

        using var saved = Document.Open(filePath);
        saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>破棄済み文書の Save は ObjectDisposedException となり、元ファイルは削除可能なことを確認します。</summary>
    [Fact]
    public void Dispose後のSaveは例外を投げて元ファイルを再び束縛しません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        using var tested = Document.Open(filePath);
        tested.Dispose();

        FluentActions.Invoking(tested.Save)
            .Should().Throw<ObjectDisposedException>();

        FluentActions.Invoking(() => File.Delete(filePath))
            .Should().NotThrow();
    }

    /// <summary>保存から戻った時点で、元の文書を破棄する前でも別の読み手から変更が見えることを確認します。</summary>
    [Fact]
    public void Saveは文書を閉じる前に元ファイルへ変更を反映します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        document.MergeFields["CustomerName"].Text = "変更後";

        document.Save();

        // documentをDisposeする前に別の文書として読み直し、Saveの完了時点を確認します。
        using var saved = Document.Open(filePath);
        saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>別名保存すると、指定した新しいパスにファイルが作成されることを確認します。</summary>
    [Fact]
    public void SaveAsは指定したパスへDOCXを作成します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using var document = Document.Open(sourcePath);

            document.SaveAs(outputPath);

            File.Exists(outputPath).Should().BeTrue();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>氏名と住所を一括置換した結果をストリームへ保存し、検証付きで開き直して同じ値が得られることを確認します。</summary>
    [Fact]
    public void SaveAsはStreamへReplaceした文字列を保存しReadで読み直せます()
    {
        using var source = new MemoryStream(File.ReadAllBytes(ContentControlsPath));
        using var document = Document.Open(source);
        using var output = new MemoryStream();
        var data = new DocumentData { CustomerName = "変更後の名前", Address = "変更後の住所" };
        document.Replace(data);

        document.SaveAs(output);

        output.Position = 0;
        using var saved = Document.Open(output, true);
        saved.Read<DocumentData>().Should().BeEquivalentTo(data);
    }

    /// <summary>既存の出力を先頭から置換し、古い末尾を切り詰め、位置が新しい末尾に残ることを確認します。</summary>
    [Fact]
    public void SaveAsはStreamの現在位置によらず先頭から置き換え以前の末尾を残しません()
    {
        using var document = Document.Open(ContentControlsPath);
        using var output = new MemoryStream();
        output.Write(new byte[1024 * 1024]);
        output.Position = 100;
        document.Replace(new DocumentData { CustomerName = "変更後", Address = "東京都" });

        document.SaveAs(output);

        output.Length.Should().BeLessThan(1024 * 1024);
        output.Position.Should().Be(output.Length);
        output.Position = 0;
        using var saved = Document.Open(output, true);
        saved.Read<DocumentData>().CustomerName.Should().Be("変更後");
    }

    /// <summary>読み取り権限がなくてもシーク可能な出力には保存でき、別の読み手で編集結果を取得できることを確認します。</summary>
    [Fact]
    public void SaveAsは読み取り不可でもシーク可能な書き込み専用Streamへ保存できます()
    {
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using var document = Document.Open(ContentControlsPath);
            document.Replace(new DocumentData { CustomerName = "変更後", Address = "東京都" });
            using (var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            {
                document.SaveAs(output);
                output.CanWrite.Should().BeTrue();
            }

            using var saved = Document.Open(outputPath, true);
            saved.Read<DocumentData>().CustomerName.Should().Be("変更後");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>オブジェクトから更新した差し込み値をストリームへ保存し、検証付きで読み直せることを確認します。</summary>
    [Fact]
    public void SaveAsはStreamへReplaceしたMERGEFIELDを保存できます()
    {
        using var source = new MemoryStream(File.ReadAllBytes(SimpleMergeFieldsPath));
        using var document = Document.Open(source);
        using var output = new MemoryStream();
        document.Replace(new CustomerNameOnlyDocumentData { CustomerName = "変更後" });

        document.SaveAs(output);

        output.Position = 0;
        using var saved = Document.Open(output, true);
        saved.Read<CustomerNameOnlyDocumentData>().CustomerName.Should().Be("変更後");
    }

    /// <summary>チェックを解除して保存した出力を開き直すと、真偽値として false が得られることを確認します。</summary>
    [Fact]
    public void SaveAsはStreamへReplaceしたチェック状態を保存できます()
    {
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\acceptanceForm.docx"));
        using var document = Document.Open(source);
        using var output = new MemoryStream();
        document.Replace(new AcceptanceDocumentData { TermsAccepted = false });

        document.SaveAs(output);

        output.Position = 0;
        using var saved = Document.Open(output, true);
        saved.Read<AcceptanceDocumentData>().TermsAccepted.Should().BeFalse();
    }

    /// <summary>日付選択欄を書き換えた出力を開き直し、オブジェクトに選択日時を読み戻せることを確認します。</summary>
    [Fact]
    public void SaveAsはStreamへReplaceした日付を保存できます()
    {
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\deliveryForm.docx"));
        using var document = Document.Open(source);
        using var output = new MemoryStream();
        var data = new DateDocumentData
        {
            DeliveryDate = new DateTimeOffset(2026, 9, 25, 0, 0, 0, TimeSpan.FromHours(9))
        };
        document.Replace(data);

        document.SaveAs(output);

        output.Position = 0;
        using var saved = Document.Open(output, true);
        saved.Read<DateDocumentData>().Should().BeEquivalentTo(data);
    }

    /// <summary>別ストリームへの保存後に文書を破棄しても、入力は元の内容を保ち、出力の利用を続けられることを確認します。</summary>
    [Fact]
    public void SaveAsは元Streamを変更せず文書を閉じた後も入出力Streamを閉じません()
    {
        var original = File.ReadAllBytes(ContentControlsPath);
        using var source = new MemoryStream([.. original]);
        using var output = new MemoryStream();
        using (var document = Document.Open(source))
        {
            document.Replace(new DocumentData { CustomerName = "変更後", Address = "東京都" });
            document.SaveAs(output);
        }

        source.CanRead.Should().BeTrue();
        source.ToArray().Should().Equal(original);
        output.CanWrite.Should().BeTrue();
        output.Position = 0;
        using var saved = Document.Open(output);
        saved.Read<DocumentData>().CustomerName.Should().Be("変更後");
    }

    /// <summary>破棄済みの文書をストリームへ保存しようとすると、出力の内容と書き込み権限を保ったまま失敗することを確認します。</summary>
    [Fact]
    public void SaveAsはDispose後に呼び出すと出力Streamを変更せずに失敗します()
    {
        using var document = Document.Open(ContentControlsPath);
        using var output = new MemoryStream([1, 2, 3]);
        document.Dispose();

        FluentActions.Invoking(() => document.SaveAs(output))
            .Should().Throw<ObjectDisposedException>();

        output.CanWrite.Should().BeTrue();
        output.ToArray().Should().Equal(1, 2, 3);
    }

    /// <summary>容量不足の出力で保存に失敗した後も、元のバイト列を保ち、別の出力へ同じ編集結果を保存できることを確認します。</summary>
    [Fact]
    public void SaveAsは出力Streamへの書き込みに失敗しても別のStreamへ再保存できます()
    {
        var original = File.ReadAllBytes(ContentControlsPath);
        using var source = new MemoryStream([.. original]);
        using var document = Document.Open(source);
        using var tooSmall = new MemoryStream(new byte[1]);
        using var output = new MemoryStream();
        document.Replace(new DocumentData { CustomerName = "変更後", Address = "東京都" });

        FluentActions.Invoking(() => document.SaveAs(tooSmall))
            .Should().Throw<NotSupportedException>();
        document.SaveAs(output);

        tooSmall.CanWrite.Should().BeTrue();
        source.ToArray().Should().Equal(original);
        output.Position = 0;
        using var saved = Document.Open(output);
        saved.Read<DocumentData>().CustomerName.Should().Be("変更後");
    }

    /// <summary>シークできない圧縮ストリームは拒否され、出力先へバイトを書き込まないことを確認します。</summary>
    [Fact]
    public void SaveAsはシークできない出力Streamを変更せずに拒否します()
    {
        using var document = Document.Open(ContentControlsPath);
        using var output = new MemoryStream();
        using var destination = new System.IO.Compression.GZipStream(
            output, System.IO.Compression.CompressionMode.Compress, leaveOpen: true);

        // 圧縮用Streamは書き込み可能ですが、シークや長さ変更ができません。
        FluentActions.Invoking(() => document.SaveAs(destination))
            .Should().Throw<NotSupportedException>();

        destination.CanWrite.Should().BeTrue();
        output.Length.Should().Be(0);
    }

    /// <summary>読み取り専用の出力は拒否され、元の内容と読み取り権限を保つことを確認します。</summary>
    [Fact]
    public void SaveAsは読み取り専用の出力Streamを変更せずに拒否します()
    {
        using var document = Document.Open(ContentControlsPath);
        using var output = new MemoryStream([1, 2, 3], writable: false);

        FluentActions.Invoking(() => document.SaveAs(output))
            .Should().Throw<NotSupportedException>();

        output.CanRead.Should().BeTrue();
        output.ToArray().Should().Equal(1, 2, 3);
    }

    /// <summary>破棄済みの文書を既存パスへ保存しようとすると、保存先を変更せずに失敗することを確認します。</summary>
    [Fact]
    public void SaveAsはDispose後に呼び出すと保存先を変更せずに失敗します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        var outputPath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        try
        {
            var original = File.ReadAllBytes(outputPath);
            using var tested = Document.Open(sourcePath);
            tested.Dispose();

            FluentActions.Invoking(() => tested.SaveAs(outputPath))
                .Should().Throw<ObjectDisposedException>();

            File.ReadAllBytes(outputPath).Should().Equal(original);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>元文書を開いたままでも、別名保存の直後に出力ファイルを削除できることを確認します。</summary>
    [Fact]
    public void SaveAsは保存先ファイルを束縛しません()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using var document = Document.Open(sourcePath);

            document.SaveAs(outputPath);

            FluentActions.Invoking(
                () => File.Delete(outputPath)
            ).Should().NotThrow();
        }
        finally
        {
            File.Delete(sourcePath);
        }
    }

    /// <summary>別名保存したファイルが DOCX として再度開けることを確認します。</summary>
    [Fact]
    public void SaveAsしたDOCXをDocumentとして開けます()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(EmptyDocumentPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.SaveAs(outputPath);
            }

            var action = () =>
            {
                using var saved = Document.Open(outputPath);
            };

            action.Should().NotThrow();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>書き換えた差し込み結果が、別ファイルを開き直した後にも残ることを確認します。</summary>
    [Fact]
    public void SaveAsはMERGEFIELDへ設定した値を保存します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>固定容量の入力を変更せず、文書の破棄前から別ファイルで編集後の差し込み値を取得できることを確認します。</summary>
    [Fact]
    public void SaveAsは固定容量の元Streamを変更せずに編集結果を別ファイルへ保存します()
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        // byte[]を渡して固定容量にします。比較用のoriginalとは別の配列を使います。
        using var stream = new MemoryStream(File.ReadAllBytes(SimpleMergeFieldsPath));
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(stream))
            {
                document.MergeFields["CustomerName"].Text = "保存先にだけ書き込む変更後の値";

                document.SaveAs(outputPath);

                // 元文書をDisposeする前でも、保存先は完成したDOCXとして読み取れます。
                using var saved = Document.Open(outputPath, true);
                saved.MergeFields["CustomerName"].Text.Should().Be("保存先にだけ書き込む変更後の値");
                stream.ToArray().Should().Equal(original);
            }

            stream.ToArray().Should().Equal(original);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>読み取り専用の入力でも別ファイルへ編集結果を保存でき、入力のバイト列と読み取り権限が保たれることを確認します。</summary>
    /// <param name="seekable">入力がシーク操作に対応する場合は true。</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveAsは書き込み不可のStreamからも元データを変更せず編集結果を保存します(bool seekable)
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        using var source = new MemoryStream([.. original], writable: false);
        using Stream stream = seekable ? source : new NonSeekableReadStream(source);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(stream))
            {
                document.MergeFields["CustomerName"].Text = "保存した文字列";
                document.SaveAs(outputPath);

                using var saved = Document.Open(outputPath, true);
                saved.MergeFields["CustomerName"].Text.Should().Be("保存した文字列");
                source.ToArray().Should().Equal(original);
            }

            source.ToArray().Should().Equal(original);
            stream.CanRead.Should().BeTrue();
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>ストリームの途中にある文書の編集結果を別名保存しても、入力の前置データと元文書の両方が保たれることを確認します。</summary>
    [Fact]
    public void SaveAsは途中位置から開いたStreamの前置データと元文書を変更せず編集結果を保存します()
    {
        byte[] prefix = [1, 2, 3, 4];
        byte[] original = [.. prefix, .. File.ReadAllBytes(SimpleMergeFieldsPath)];
        using var stream = new MemoryStream([.. original]);
        stream.Position = prefix.Length;
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(stream))
            {
                document.MergeFields["CustomerName"].Text = "保存した文字列";
                document.SaveAs(outputPath);

                using var saved = Document.Open(outputPath, true);
                saved.MergeFields["CustomerName"].Text.Should().Be("保存した文字列");
                stream.ToArray().Should().Equal(original);
            }

            stream.ToArray().Should().Equal(original);
            stream.CanRead.Should().BeTrue();
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>二つの出力がそれぞれの保存時点の値を保ち、その後の編集がどちらにも漏れないことを確認します。</summary>
    [Fact]
    public void SaveAs後に編集して再びSaveAsすると各保存時点の内容を別々に保持します()
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        using var stream = new MemoryStream([.. original]);
        var firstPath = TestDocument.CreateOutputPath();
        var secondPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(stream))
            {
                document.MergeFields["CustomerName"].Text = "一回目";
                document.SaveAs(firstPath);
                document.MergeFields["CustomerName"].Text = "二回目";
                document.SaveAs(secondPath);
                document.MergeFields["CustomerName"].Text = "保存しない変更";
            }

            using var first = Document.Open(firstPath, true);
            using var second = Document.Open(secondPath, true);
            first.MergeFields["CustomerName"].Text.Should().Be("一回目");
            second.MergeFields["CustomerName"].Text.Should().Be("二回目");
            stream.ToArray().Should().Equal(original);
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
        }
    }

    /// <summary>出力ファイルを開けなかった後も、入力のバイト列を保って別パスへ編集内容を再保存できることを確認します。</summary>
    [Fact]
    public void SaveAsが保存先を開けず失敗しても元Streamと編集内容を保持して再保存できます()
    {
        var original = File.ReadAllBytes(SimpleMergeFieldsPath);
        using var stream = new MemoryStream([.. original]);
        var blockedPath = TestDocument.CreateOutputPath();
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(stream))
            {
                document.MergeFields["CustomerName"].Text = "保存した文字列";

                using (var blockedFile = File.Create(blockedPath))
                {
                    var tested = () => document.SaveAs(blockedPath);

                    tested.Should().Throw<IOException>();
                }

                stream.CanRead.Should().BeTrue();
                stream.ToArray().Should().Equal(original);
                document.SaveAs(outputPath);

                using var saved = Document.Open(outputPath, true);
                saved.MergeFields["CustomerName"].Text.Should().Be("保存した文字列");
            }

            stream.ToArray().Should().Equal(original);
            stream.CanRead.Should().BeTrue();
        }
        finally
        {
            File.Delete(blockedPath);
            File.Delete(outputPath);
        }
    }

    /// <summary>編集結果を別のパスへ保存しても、元ファイルを読み直すと元の差し込み値が得られることを確認します。</summary>
    [Fact]
    public void SaveAsは保存元ファイルを変更しません()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var source = Document.Open(sourcePath);
            source.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>編集後に保存せず文書を破棄すると、元ファイルには編集前の差し込み値が残ることを確認します。</summary>
    [Fact]
    public void Disposeは保存元ファイルへ変更を書き込みません()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        using var temporaryFile = new TemporaryFile(sourcePath);
        using (var document = Document.Open(sourcePath))
        {
            document.MergeFields["CustomerName"].Text = "変更後";
        }

        using var source = Document.Open(sourcePath);
        source.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>文字列コントロールに直接設定した値が、別名保存した文書を読み直した後も残ることを確認します。</summary>
    [Fact]
    public void SaveAsはContentControlへ設定した値を保存します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.ContentControls["CustomerName"].Text.Should().Be("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>単純形式の差し込み欄の文字列を変更した後も、保存先が文書の構造検証を通ることを確認します。</summary>
    [Fact]
    public void SaveAsで保存した単純MERGEFIELD文書は検証して開けます()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(SimpleMergeFieldsPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            var action = () =>
            {
                using var saved = Document.Open(outputPath, true);
            };

            action.Should().NotThrow();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>区切り記号を持つ複合形式の差し込み欄を更新しても、保存先が文書の構造検証を通ることを確認します。</summary>
    [Fact]
    public void SaveAsで保存した複合MERGEFIELD文書は検証して開けます()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            var action = () =>
            {
                using var saved = Document.Open(outputPath, true);
            };

            action.Should().NotThrow();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>文字列コントロールを編集して別名保存した結果が、検証付きで開けることを確認します。</summary>
    [Fact]
    public void SaveAsで保存したContentControl文書は検証して開けます()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            var action = () =>
            {
                using var saved = Document.Open(outputPath, true);
            };

            action.Should().NotThrow();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>日付選択欄を別名保存すると、検証付きで開き直しても選択した瞬間と UTC オフセットの両方が保たれることを確認します。</summary>
    [Fact]
    public void SaveAsで保存した日付選択ContentControl文書は検証して開けます()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(DatePickerContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        var value = new DateTimeOffset(
            2027,
            1,
            2,
            0,
            0,
            0,
            TimeSpan.FromHours(9));
        try
        {
            using (var document = Document.Open(sourcePath, true))
            {
                document.DatePickers["DeliveryDate"].SelectedDateTime = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath, true);
            var actual = saved.DatePickers["DeliveryDate"].SelectedDateTime;

            actual.Should().Be(value);
            actual.Offset.Should().Be(value.Offset);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>氏名と住所の両方を文字列項目と対応付けるための読み書き用データ。</summary>
    public sealed class DocumentData
    {
        /// <summary>CustomerName に対応する氏名。</summary>
        public string CustomerName { get; set; } = "";

        /// <summary>Address に対応する住所。</summary>
        public string Address { get; set; } = "";
    }

    /// <summary>
    /// Readの戻り値が値型でも、複数のプロパティへ読み込んだ値が保持されることを確認します。
    /// </summary>
    public struct StructDocumentData
    {
        /// <summary>名前付き項目CustomerNameから読み込む文字列です。</summary>
        public string CustomerName { get; set; }

        /// <summary>名前付き項目Addressから読み込む文字列です。</summary>
        public string Address { get; set; }
    }

    /// <summary>氏名だけを対応付け、文書内のその他の項目を含めないデータ。</summary>
    public sealed class CustomerNameOnlyDocumentData
    {
        /// <summary>文書から読み取る、または文書へ反映する氏名。</summary>
        public string CustomerName { get; set; } = "";
    }

    /// <summary>
    /// ReadとReplaceがインスタンスの値だけを扱い、型全体の共有状態を対応付けないことを確認します。
    /// </summary>
    public sealed class DocumentDataWithStaticProperty
    {
        /// <summary>文書項目と同名でも読み書きの対象にしない共有状態です。</summary>
        public static string CustomerName { get; set; } = "";

        /// <summary>文書と読み書きする、インスタンスごとの住所です。</summary>
        public string Address { get; set; } = "";
    }

    /// <summary>チェック状態を bool 型で受け渡すためのデータ。</summary>
    public sealed class AcceptanceDocumentData
    {
        /// <summary>利用条件への同意を表すチェック状態。</summary>
        public bool TermsAccepted { get; set; }
    }

    /// <summary>文書項目とプロパティ名が異なる場合の対応属性を検証するデータ。</summary>
    public sealed class AttributedDocumentData
    {
        /// <summary>CustomerName の文字列を別名で受け渡す氏名。</summary>
        [DocumentItemName("CustomerName")]
        public string Name { get; set; } = "";

        /// <summary>Address の文字列を別名で受け渡す住所。</summary>
        [DocumentItemName("Address")]
        public string Location { get; set; } = "";
    }

    /// <summary>存在しない項目を属性で明示した場合を検証する書き込み元。</summary>
    public sealed class MissingDocumentItemData
    {
        /// <summary>文書に存在しない Missing への書き込みを要求する値。</summary>
        [DocumentItemName("Missing")]
        public string Value { get; set; } = "";
    }

    /// <summary>二つのプロパティが一つの文書項目を指定する競合を再現するデータ。</summary>
    public sealed class DuplicateDocumentItemData
    {
        /// <summary>CustomerName に書き込もうとする一つ目の値。</summary>
        [DocumentItemName("CustomerName")]
        public string FirstValue { get; set; } = "";

        /// <summary>一つ目と同じ CustomerName に別の値を指定するプロパティ。</summary>
        [DocumentItemName("CustomerName")]
        public string SecondValue { get; set; } = "";
    }

    /// <summary>対応先を明示したプロパティの値を取得できない場合を再現する書き込み元。</summary>
    public sealed class AttributedPropertyWithoutPublicGetterData
    {
        // staticの除外ではなく、属性で指定したインスタンスプロパティのgetter不足を検証します。
        /// <summary>属性が書き込み対象として指定している、getter を持たないプロパティ。</summary>
        [DocumentItemName("CustomerName")]
        [SuppressMessage("Performance", "CA1822", Justification = "getterのないインスタンスプロパティを検証するため、staticにはしません。")]
        public string Value
        {
            set { }
        }
    }

    /// <summary>読み取り可能な項目と、対応属性を持たない書き込み専用項目を併せ持つデータ。</summary>
    public sealed class DocumentDataWithWriteOnlyProperty
    {
        /// <summary>書き込み専用項目があっても読み取り可能な氏名。</summary>
        public string CustomerName { get; set; } = "";

        // staticの除外ではなく、getterのないインスタンスプロパティを無視することを検証します。
        /// <summary>対応属性と getter の両方を持たず、文書への書き込み対象から外れる項目。</summary>
        [SuppressMessage("Performance", "CA1822", Justification = "getterのないインスタンスプロパティを検証するため、staticにはしません。")]
        public string Ignored
        {
            set { }
        }
    }

    /// <summary>対応名を明示しても未対応の型を文書に書き込めないことを確かめるためのデータ。</summary>
    public sealed class UnsupportedPropertyTypeData
    {
        /// <summary>文字列欄を対象に指定した、対応付け対象外の DateTime 値。</summary>
        [DocumentItemName("CustomerName")]
        public DateTime Value { get; set; }
    }

    /// <summary>
    /// 文字列を代入できるobject型でも、対応型として暗黙に受け入れないことを確認します。
    /// </summary>
    public sealed class ObjectPropertyDocumentData
    {
        /// <summary>文書項目と同名ですが、型が読み込み対象外のプロパティです。</summary>
        public object CustomerName { get; set; } = "";
    }

    /// <summary>文書の日付選択欄と日時を受け渡すためのデータ。</summary>
    public sealed class DateDocumentData
    {
        /// <summary>DeliveryDate の選択日時。</summary>
        public DateTimeOffset DeliveryDate { get; set; }
    }

    /// <summary>存在しない日付選択欄を指定した場合を検証するためのデータ。</summary>
    public sealed class MissingDateDocumentData
    {
        /// <summary>文書に存在しない Missing と対応付けた日時。</summary>
        [DocumentItemName("Missing")]
        public DateTimeOffset DeliveryDate { get; set; }
    }

}
