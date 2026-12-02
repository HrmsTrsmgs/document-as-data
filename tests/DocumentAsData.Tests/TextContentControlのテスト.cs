using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>文字列Content Controlの識別、入力とプレースホルダーの区別、保存後の文字列と周囲の要素を検証します。</summary>
public class TextContentControlのテスト
{
    /// <summary>入力済みのCustomerNameを一件持つ固定文書のパスです。</summary>
    static readonly string ContentControlPath =
        Path.Combine("TestData", "単一のContent Control.docx");
    /// <summary>CustomerNameの表示文字が複数の文字列要素に分割された文書のパスです。</summary>
    static readonly string SplitContentControlTextPath =
        Path.Combine("TestData", "複数の文字列要素を持つContent Control.docx");
    /// <summary>Tag要素の値だけが欠落している不正文書のパスです。</summary>
    static readonly string InvalidContentControlWithoutTagValuePath =
        Path.Combine("TestData", "Tagの値が欠落した不正なContent Control.docx");
    /// <summary>CustomerNameに入力案内が表示され、値が未入力である文書のパスです。</summary>
    static readonly string PlaceholderContentControlPath =
        Path.Combine("TestData", "プレースホルダー表示中のContent Control.docx");
    /// <summary>タブや改行を含む値を設定する複数行の文字列欄を持つ文書のパスです。</summary>
    static readonly string MultilineContentControlPath =
        Path.Combine("TestData", "複数行のContent Control.docx");
    /// <summary>文字列欄の値をCustom XMLに連結した文書のパスです。</summary>
    static readonly string BoundContentControlPath =
        Path.Combine("TestData", "Custom XMLに連結された文字列Content Control.docx");

    /// <summary>列挙した文字列欄が、開いた文書と同じインスタンスを参照することを確認します。</summary>
    [Fact]
    public void DocumentプロパティはContentControlが属する文書を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls.Single().Document.Should().BeSameAs(document);
    }

    /// <summary>文書内の文字列欄に付けたCustomerNameをTagとして読み取れることを確認します。</summary>
    [Fact]
    public void TagプロパティはContentControlのTagを取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls.Single().Tag.Should().Be("CustomerName");
    }

    /// <summary>文字列表現が種類名TextContentControlと引用符で囲んだCustomerNameを示すことを確認します。</summary>
    [Fact]
    public void ToStringは種類と引用符で囲んだTagを返します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls.Single().ToString().Should().Be(
            "TextContentControl { Tag = \"CustomerName\" }");
    }

    /// <summary>Tagのバックスラッシュと直後の引用符が、文字列表現でそれぞれエスケープされることを確認します。</summary>
    [Fact]
    public void ToStringはTagのバックスラッシュに続く引用符をそれぞれエスケープします()
    {
        using var document = Document.Open(@"TestData\引用符とバックスラッシュを含むTag.docx");

        document.ContentControls.Single().ToString().Should().Be(
            """TextContentControl { Tag = "C:\\temp\\\"document" }""");
    }

    /// <summary>Tag要素があっても値が欠けた不正文書では、Tagを取得するとInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void Tagプロパティは不正なOOXMLでTagに値がない場合に失敗します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(InvalidContentControlWithoutTagValuePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        var action = () =>
            _ = document.ContentControls.Single().Tag;

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>入力済みのCustomerNameから、表示されている「山田太郎」を読み取れることを確認します。</summary>
    [Fact]
    public void TextプロパティはContentControlの値を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
    }

    /// <summary>Custom XMLに連結された文字列欄の読み取りがNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結されたContentControlの文字列は読み取りません()
    {
        // w:sdtPrのw:dataBindingが、Custom XMLの/root/valueを指します。
        // w:sdtContentの表示文字だけでは、連結先の現在値を保証できません。
        using var document = Document.Open(BoundContentControlPath, true);
        var tested = document.ContentControls["CustomerName"];

        var action = () => _ = tested.Text;

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>Custom XMLに連結された文字列欄への書き込みがNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結されたContentControlの文字列は書き込みません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(BoundContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);
        var tested = document.ContentControls["CustomerName"];

        var action = () => tested.Text = "変更後";

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>「山田」と「太郎」が別の文字列要素に分かれていても、一続きの「山田太郎」として読めることを確認します。</summary>
    [Fact]
    public void Textプロパティは複数の文字列要素からContentControlの値を取得します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(SplitContentControlTextPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls["CustomerName"].Text
            .Should().Be("山田太郎");
    }

    /// <summary>二つの段落に分かれた「前半」と「後半」が、CRLFを一つ挟んだ値として返ることを確認します。</summary>
    [Fact]
    public void TextプロパティはContentControl内の段落を改行で区切って取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(
            Path.Combine("TestData", "二つの段落を持つContent Control.docx"));
        using var temporaryFile = new TemporaryFile(filePath);
        // 一つのw:sdtContent内に「前半」と「後半」のw:pが一つずつあります。
        // w:pは段落、w:rは文字のまとまり、w:tは文字列です。
        // w:brによる段落内改行ではなく、段落の境界をCRLFとして読み取ります。
        // 固定DOCXはこの構造を狙った最小OOXMLです。
        using var document = Document.Open(filePath, validate: true);

        document.ContentControls["CustomerName"].Text.Should().Be("前半\r\n後半");
    }

    /// <summary>二段落から読み取った値をそのまま書き戻しても、「前半」と「後半」の間のCRLFが一つであることを確認します。</summary>
    [Fact]
    public void Textプロパティは複数段落から読み取った値を再設定しても改行を増やしません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(
            Path.Combine("TestData", "二つの段落を持つContent Control.docx"));
        using var temporaryFile = new TemporaryFile(filePath);
        // w:sdtContent内に「前半」と「後半」のw:p（段落）が一つずつあります。
        // 読み取りでは段落境界がCRLFになります。書き込みで後続段落を空にするだけだと、
        // 再読み取り時にその空段落の分だけ末尾のCRLFが増えてしまいます。
        using var document = Document.Open(filePath, validate: true);
        var tested = document.ContentControls["CustomerName"];

        tested.Text = tested.Text;

        tested.Text.Should().Be("前半\r\n後半");
    }

    /// <summary>複数段落の値を書き換えても、後続段落にある画像が一つ残り、保存先の文書が構造検証に通ることを確認します。</summary>
    [Fact]
    public void Textプロパティは後続段落にある画像を保存後も保持します()
    {
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(
                @"TestData\後続段落に画像を持つ文字列Content Control.docx", validate: true))
            {
                document.ContentControls["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 二つ目のw:pには文字列ではなくw:drawing（画像）があります。
            // 段落ごと消すと画像への参照も失われるため、保存された要素を確認します。
            saved.RequiredDocument.Descendants<Wordprocessing.Drawing>()
                .Should().ContainSingle();
            new DocumentFormat.OpenXml.Validation.OpenXmlValidator(
                DocumentFormat.OpenXml.FileFormatVersions.Office2010)
                .Validate(saved, TestCancellation.Token).Should().BeEmpty();
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>外側を書き換えた後でも内側を編集でき、保存先に両方のTagと内側の新しい値が残ることを確認します。</summary>
    [Fact]
    public void Textプロパティは外側を書き換えても内側のContentControlを引き続き編集できます()
    {
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(
                @"TestData\後続段落が別のContent Controlに属する文書.docx", validate: true))
            {
                // Outerのw:sdtContentには直接のw:pと、Innerのw:sdtがあります。
                // Inner内部のw:pはOuterの後続段落として消してはいけません。
                document.ContentControls["Outer"].Text = "変更後";
                document.ContentControls["Inner"].Text = "内側の変更後";
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath, validate: true);
            saved.ContentControls.Select(it => it.Tag).Should().Equal("Outer", "Inner");
            saved.ContentControls["Inner"].Text.Should().Be("内側の変更後");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    /// <summary>CustomerNameに「変更後」を設定すると、同じTagから新しい値を読み戻せることを確認します。</summary>
    [Fact]
    public void TextプロパティはContentControlの値を設定します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls["CustomerName"].Text = "変更後";

        document.ContentControls["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>案内文が表示されている未入力の欄からは、空文字列を読み取ることを確認します。</summary>
    [Fact]
    public void Textプロパティはプレースホルダー表示中なら空文字列を取得します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(PlaceholderContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls["CustomerName"].Text.Should().BeEmpty();
    }

    /// <summary>プレースホルダー表示の値がfalseなら、「入力済みの値」をそのまま読み取れることを確認します。</summary>
    [Fact]
    public void Textプロパティはプレースホルダー表示がfalseなら入力値を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(
            Path.Combine("TestData", "プレースホルダー表示がfalseのContent Control.docx"));
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, validate: true);

        document.ContentControls["CustomerName"].Text.Should().Be("入力済みの値");
    }

    /// <summary>案内文を表示している欄に「変更後」を入力すると、その値を読み戻せることを確認します。</summary>
    [Fact]
    public void Textプロパティはプレースホルダー表示中のContentControlへ値を設定します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(PlaceholderContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.ContentControls["CustomerName"].Text = "変更後";

        document.ContentControls["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>文字列欄に空文字列を設定して保存し、文書を開き直しても値が空であることを確認します。</summary>
    [Fact]
    public void 保存したContentControlから空文字列を取得します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = "";
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.ContentControls["CustomerName"].Text.Should().BeEmpty();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>両端に空白がある値を文字列欄に設定すると、開き直した文書でも空白を含めて一致することを確認します。</summary>
    [Fact]
    public void 保存したContentControlは値の前後の空白を保持します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.ContentControls["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複数行の欄にタブとCRLFを含む値を入力すると、開き直した文書でも同じ値を読み取れることを確認します。</summary>
    [Fact]
    public void 保存した複数行ContentControlは値の改行とタブを保持します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(MultilineContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = "一行目\t二列目\r\n二行目";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.ContentControls["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>タブと改行を含む値を別の文字列に置き換えると、区切りや以前の値が残らないことを確認します。</summary>
    [Fact]
    public void Textプロパティは改行とタブを含むContentControlへ再設定したとき最後の値だけを取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.ContentControls["CustomerName"];
        tested.Text = "一行目\t二列目\r\n二行目";

        tested.Text = "再設定";

        tested.Text.Should().Be("再設定");
    }

    /// <summary>値を一度空にした後でも、同じ欄に「再設定」を書き込んで読み戻せることを確認します。</summary>
    [Fact]
    public void Textプロパティは空文字列を設定したContentControlへ値を再設定します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.ContentControls["CustomerName"];
        tested.Text = "";

        tested.Text = "再設定";

        tested.Text.Should().Be("再設定");
    }

    /// <summary>入力がタブ、CRLF、LFだけのいずれの場合でも、その後で設定した「再設定」だけが返ることを確認します。</summary>
    /// <param name="value">最初に欄へ書き込むタブまたは改行です。</param>
    [Theory]
    [InlineData("\t")]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void Textプロパティはタブまたは改行だけを設定したContentControlへ値を再設定します(string value)
    {
        var filePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.ContentControls["CustomerName"];
        // タブと改行はOOXMLではw:tではなくw:tabとw:brになります。
        // それらだけの値を書いた後も、次の文字列を書き込める必要があります。
        tested.Text = value;

        tested.Text = "再設定";

        tested.Text.Should().Be("再設定");
    }

    /// <summary>複数の文字列要素に分かれた値を置き換えて保存すると、開き直した欄から新しい値だけを読み取れることを確認します。</summary>
    [Fact]
    public void 保存したContentControlは分割されていた古い値を残しません()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(SplitContentControlTextPath);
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

    /// <summary>文字列の前後に空白があるとき、保存した文字列要素に空白保持の指定が付くことを確認します。</summary>
    [Fact]
    public void TextプロパティはContentControlの空白を保持する属性を設定します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // XMLでは、前後の空白をWordの表示内容として保持するために
            // xml:space="preserve"が必要です。DocumentAsDataで開き直して
            // 文字列を読めるだけでなく、Wordでも失われないことを確認します。
            var text = saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Single(it => it.Text == value);
            (text.Space?.Value).Should().Be(
                DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>タブと改行を一つずつ設定すると、保存した文字列欄にそれぞれの専用要素が一つずつできることを確認します。</summary>
    [Fact]
    public void TextプロパティはContentControlの改行とタブを専用要素で保存します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(MultilineContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text =
                    "一行目\t二列目\r\n二行目";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // Wordのタブと改行はw:t内の制御文字ではなく、それぞれ
            // w:tabとw:brで表します。Wordで同じ表示になる内部構造を
            // 保存できていることを直接確認します。
            var contentControl = saved.RequiredDocument
                .Descendants<Wordprocessing.SdtElement>()
                .Single();
            contentControl.Descendants<Wordprocessing.TabChar>()
                .Should().ContainSingle();
            contentControl.Descendants<Wordprocessing.Break>()
                .Should().ContainSingle();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>入力したLFが一つの改行要素になり、前後の二行が別々の文字列として保存されることを確認します。</summary>
    [Fact]
    public void TextプロパティはLF改行をContentControlの改行要素で保存します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(ContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text =
                    "一行目\n二行目";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // .NETの文字列ではLF単独も改行として使われますが、Word文書では
            // w:t内のLFではなくw:br要素として保存する必要があります。
            var contentControl = saved.RequiredDocument
                .Descendants<Wordprocessing.SdtElement>()
                .Single();
            contentControl.Descendants<Wordprocessing.Break>()
                .Should().ContainSingle();
            contentControl.Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("一行目", "二行目");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>表示値を分けていた二つの文字列要素のうち、先頭に新しい値を置き、後続の文字列を空にすることを確認します。</summary>
    [Fact]
    public void Textプロパティは複数の文字列要素の先頭へ値を設定して残りを空にします()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(SplitContentControlTextPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // Content Controlの表示文字列は、OOXML上で複数のw:t要素に
            // 分かれることがあります。保存後のOOXMLでは先頭のw:tだけに
            // 設定値を残し、2個目以降を空にすることを直接確認します。
            // Valueの再取得だけでは、w:tごとの保存位置を区別できないためです。
            saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("変更後", "");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>外側だけをDTOから更新すると、内側の元の値が保存後も残ります。</summary>
    [Fact]
    public void 外側だけを更新すると内側の文字列は保存後も元の値です()
    {
        using var document =
            Document.Open(Path.Combine("TestData", "後続段落が別のContent Controlに属する文書.docx"), validate: true);
        using var output = new MemoryStream();

        document.Replace(new { Outer = "更新後" });
        document.SaveAs(output);

        using var saved = TestDocument.OpenSavedDocument(output);
        saved.ContentControls["Outer"].Text.Should().StartWith("更新後");
        saved.ContentControls["Inner"].Text.Should().Be("山田太郎");
    }

    /// <summary>外側に独立した書き込み先がない場合は、内側の値を変更せずに失敗します。</summary>
    [Fact]
    public void 外側に書き込み先がなければ内側の欄を更新しません()
    {
        using var document = Document.Open(Path.Combine("TestData", "ネストしたContent Control.docx"), validate: true);

        var action = () => document.Replace(new { Outer = "更新後" });

        action.Should().Throw<InvalidOperationException>();
        document.ContentControls["Inner"].Text.Should().Be("山田太郎");
    }

    /// <summary>外側の欄を書き換えても、内側の文字に含まれるタブと改行は残ります。</summary>
    [Fact]
    public void 外側の更新は内側のタブと改行を消しません()
    {
        using var document =
            Document.Open(Path.Combine("TestData", "後続段落が別のContent Controlに属する文書.docx"), validate: true);
        using var output = new MemoryStream();
        document.ContentControls["Inner"].Text = "先頭\t次\r\n末尾";

        document.Replace(new { Outer = "更新後" });
        document.SaveAs(output);

        using var saved = TestDocument.OpenSavedDocument(output);
        saved.ContentControls["Inner"].Text.Should().Be("先頭\t次\r\n末尾");
    }

    /// <summary>同じrunに文字列要素が二つあっても、保存後に先頭要素が設定値を持つことを確認します。</summary>
    [Fact]
    public void 同じrunの先頭の文字列要素へ値を保存します()
    {
        using var input = CreateContentControlWithTwoTextElementsInOneRun();
        using var document = Document.Open(input, validate: true);
        using var output = new MemoryStream();

        document.ContentControls["CustomerName"].Text = "変更後";
        document.SaveAs(output);

        output.Position = 0;
        using var saved = WordprocessingDocument.Open(output, false);
        saved.RequiredDocument.Descendants<Wordprocessing.Text>().Select(it => it.Text)
            .Should().Equal("変更後", "");
    }

    /// <summary>別々のrunにある文字列要素を、同じrunに並べた固定入力のコピーを返します。</summary>
    /// <returns>先頭から読み込めるDOCXストリーム。</returns>
    static MemoryStream CreateContentControlWithTwoTextElementsInOneRun()
    {
        using var input = TestDocument.CreateMemoryStream(SplitContentControlTextPath);
        using (var package = WordprocessingDocument.Open(input, true))
        {
            var texts = package.RequiredDocument.Descendants<Wordprocessing.Text>().ToArray();
            texts[1].Remove();
            texts[0].InsertAfterSelf(texts[1]);
        }

        return new(input.ToArray());
    }

    /// <summary>案内文を表示していた欄に値を保存すると、案内表示の印が消え、入力文字列だけが残ることを確認します。</summary>
    [Fact]
    public void Textプロパティはプレースホルダー表示状態を解除します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(PlaceholderContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.ContentControls["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // プレースホルダー文字列は入力値ではありません。Wordで入力した
            // 場合と同様に、値の設定後はw:showingPlcHdrを除去して、次に
            // Wordで開いたときも設定値が通常の入力内容として扱われることを
            // 直接確認します。
            var contentControl = saved.RequiredDocument
                .Descendants<Wordprocessing.SdtElement>()
                .Single();
            contentControl.Descendants<Wordprocessing.ShowingPlaceholder>()
                .Should().BeEmpty();
            contentControl.Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

}
