using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>MERGEFIELDの名前と表示結果の読み書き、および値を保存した後のフィールドと周辺の本文を検証します。</summary>
public class MergeFieldのテスト
{
    /// <summary>CustomerNameの表示結果を持つ単純形式の文書のパスです。</summary>
    static readonly string TestFilePath =
        Path.Combine("TestData", "単純形式のMERGEFIELD.docx");
    /// <summary>フィールド開始から終了までの要素でCustomerNameを表す文書のパスです。</summary>
    static readonly string ComplexMergeFieldPath =
        Path.Combine("TestData", "複合形式のMERGEFIELD.docx");
    /// <summary>フィールド命令が複数の部分に分かれている複合形式の文書のパスです。</summary>
    static readonly string SplitComplexMergeFieldPath =
        Path.Combine("TestData", "命令が分割された複合MERGEFIELD.docx");
    /// <summary>以前の結果が複数の部分に分かれている複合形式の文書のパスです。</summary>
    static readonly string SplitComplexMergeFieldResultPath =
        Path.Combine("TestData", "結果が分割された複合MERGEFIELD.docx");
    /// <summary>以前の結果が複数の部分に分かれている単純形式の文書のパスです。</summary>
    static readonly string SplitSimpleMergeFieldResultPath =
        Path.Combine("TestData", "結果が分割された単純MERGEFIELD.docx");
    /// <summary>単純フィールドに結果の再計算が必要であることを記録した文書のパスです。</summary>
    static readonly string DirtySimpleMergeFieldPath =
        Path.Combine("TestData", "結果が古い単純MERGEFIELD.docx");
    /// <summary>複合フィールドの開始位置に結果の再計算が必要であることを記録した文書のパスです。</summary>
    static readonly string DirtyComplexMergeFieldPath =
        Path.Combine("TestData", "結果が古い複合MERGEFIELD.docx");

    /// <summary>単純MERGEFIELDの結果がハイパーリンク内にあっても通常の表示文字は読み取れます。</summary>
    [Fact]
    public void 単純MERGEFIELDのTextはハイパーリンク内の通常文字を読み取ります()
    {
        using var source = TestDocument.CreateMemoryStream(TestFilePath);
        WrapCustomerNameResultInHyperlink(source);
        using var document = Document.Open(source, validate: true);

        document.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>リンク内の別の入力欄の文字列は、外側の単純MERGEFIELDの表示値に含めません。</summary>
    [Fact]
    public void 単純MERGEFIELDのTextはハイパーリンク内の別欄の値を除きます()
    {
        using var source = TestDocument.CreateMemoryStream(TestFilePath);
        AddLinkedContentControl(source, "Other", "元の値");
        using var document = Document.Open(source, validate: true);

        document.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>単純MERGEFIELDの表示文字を置換しても、リンク内の別の入力欄を保存します。</summary>
    [Fact]
    public void 単純MERGEFIELDを書き換えて保存してもハイパーリンク内の別欄を保持します()
    {
        using var source = TestDocument.CreateMemoryStream(TestFilePath);
        AddLinkedContentControl(source, "Other", "元の値");
        using var document = Document.Open(source, validate: true);

        using var output = new MemoryStream();

        document.MergeFields["CustomerName"].Text = "更新後";
        document.SaveAs(output);

        using var saved = TestDocument.OpenSavedDocument(output);

        saved.MergeFields["CustomerName"].Text.Should().Be("更新後");
        saved.ContentControls["Other"].Text.Should().Be("元の値");
    }

    /// <summary>顧客名フィールドのリンク内に別の文字列入力欄を持つ文書を準備します。</summary>
    /// <param name="source">顧客名フィールドを含む文書。</param>
    /// <param name="tag">別の入力欄を識別するTag。</param>
    /// <param name="text">別の入力欄の元の値。</param>
    static void AddLinkedContentControl(MemoryStream source, string tag, string text)
    {
        WrapCustomerNameResultInHyperlink(
            source,
            hyperlink => hyperlink.AppendChild(new Wordprocessing.SdtRun(
                new Wordprocessing.SdtProperties(
                    new Wordprocessing.Tag { Val = tag },
                    new Wordprocessing.SdtContentText()),
                new Wordprocessing.SdtContentRun(new Wordprocessing.Run(new Wordprocessing.Text(text))))));
    }

    /// <summary>顧客名の単純フィールドの通常結果を、文書内のリンクで囲みます。</summary>
    /// <param name="source">顧客名の単純フィールドを含む文書。</param>
    /// <param name="configure">リンク内に検証用の要素を追加する処理。</param>
    static void WrapCustomerNameResultInHyperlink(
        MemoryStream source,
        Action<Wordprocessing.Hyperlink>? configure = null)
    {
        using (var package = WordprocessingDocument.Open(source, true))
        {
            var field =
                package.RequiredDocument.Descendants<Wordprocessing.SimpleField>()
                    .Single(it => it.Instruction?.Value == """ MERGEFIELD "CustomerName" """);
            var hyperlink = new Wordprocessing.Hyperlink { Anchor = "CustomerName" };
            foreach (var run in field.Elements<Wordprocessing.Run>().ToArray())
            {
                run.Remove();
                hyperlink.AppendChild(run);
            }

            configure?.Invoke(hyperlink);
            field.AppendChild(hyperlink);
        }

        source.Position = 0;
    }

    /// <summary>取得したCustomerNameのDocumentが、開いた文書と同じインスタンスであることを確認します。</summary>
    [Fact]
    public void DocumentプロパティはMERGEFIELDが属する文書を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].Document.Should().BeSameAs(document);
    }

    /// <summary>CustomerNameの差し込み項目から文書内の名前をそのまま取得できることを確認します。</summary>
    [Fact]
    public void NameプロパティはMERGEFIELD名を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].Name.Should().Be("CustomerName");
    }

    /// <summary>文字列表現が種類名MergeFieldと引用符で囲んだCustomerNameを示すことを確認します。</summary>
    [Fact]
    public void ToStringは種類と引用符で囲んだMERGEFIELD名を返します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].ToString().Should().Be(
            "MergeField { Name = \"CustomerName\" }");
    }

    /// <summary>日本語のフィールド名「顧客」が、文字列表現にも同じ表記で現れることを確認します。</summary>
    [Fact]
    public void ToStringは日本語の名前をそのまま表示します()
    {
        using var document = Document.Open(@"TestData\顧客.docx");

        document.MergeFields.Single().ToString().Should().Be(
            "MergeField { Name = \"顧客\" }");
    }

    /// <summary>名前に含まれるバックスラッシュが、文字列表現では二本のバックスラッシュで表されることを確認します。</summary>
    [Fact]
    public void ToStringは名前のバックスラッシュを二重にして表示します()
    {
        using var document = Document.Open(@"TestData\バックスラッシュを含むMERGEFIELD名.docx");

        // 名前はC:\temp customerです。表示ではバックスラッシュを二つにします。
        document.MergeFields.Single().ToString().Should().Be(
            """MergeField { Name = "C:\\temp customer" }""");
    }

    /// <summary>名前の途中の引用符が、文字列表現ではバックスラッシュ付きで表されることを確認します。</summary>
    [Fact]
    public void ToStringは名前に含まれる引用符をエスケープします()
    {
        using var document = Document.Open(@"TestData\名前に引用符を含むMERGEFIELD.docx");

        // 名前はCustomer"Nameです。表示では名前中の引用符を\"にします。
        document.MergeFields.Single().ToString().Should().Be(
            """MergeField { Name = "Customer\"Name" }""");
    }

    /// <summary>名前の中の改行を保持し、文字列表現では一行内のバックスラッシュとnで表すことを確認します。</summary>
    [Fact]
    public void ToStringは名前に含まれる改行をエスケープします()
    {
        using var document = Document.Open(@"TestData\名前に改行を含むMERGEFIELD.docx", true);

        // w:instrTextの引用符で囲まれた名前中に、実際のLFを保存しています。
        // 表示結果のw:brではなく名前の一部です。名前は保持し、ToStringだけで\nにします。
        var tested = document.MergeFields.Single();
        tested.Name.Should().Be("Customer\nName");
        tested.ToString().Should().Be(
            """MergeField { Name = "Customer\nName" }""");
    }

    /// <summary>単純フィールドCustomerNameの表示結果から「株式会社○○」を読み取れることを確認します。</summary>
    [Fact]
    public void TextプロパティはMERGEFIELD文字列を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
    }

    /// <summary>複合フィールドから名前CustomerNameと、その表示結果「株式会社○○」を読み取れることを確認します。</summary>
    [Fact]
    public void 複合MERGEFIELDの名前と値を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.MergeFields.Single();

        tested.Name.Should().Be("CustomerName");
        tested.Text.Should().Be("株式会社○○");
    }

    /// <summary>複合フィールドの命令が分割されていても、同じ名前と表示結果を読み取れることを確認します。</summary>
    [Fact]
    public void 複合MERGEFIELDが分割して保存されていても名前と値を取得します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(SplitComplexMergeFieldPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.MergeFields.Single();

        tested.Name.Should().Be("CustomerName");
        tested.Text.Should().Be("株式会社○○");
    }

    /// <summary>単純フィールドに「変更後」を設定し、同じ名前から新しい値を読み戻せることを確認します。</summary>
    [Fact]
    public void TextプロパティはMERGEFIELD値を設定します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].Text = "変更後";

        document.MergeFields["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>結果の読み取りだけでは、設定済みのWord更新ロックを変えないことを確認します。</summary>
    /// <param name="complex">複合形式を使う場合はtrue。</param>
    /// <param name="locked">読み取る前に設定しておくロック状態。</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void 差し込み結果を読み取って保存しても更新ロックを維持します(bool complex, bool locked)
    {
        using var input = CreateMergeFieldWithLock(complex, locked);
        using var document = Document.Open(input);
        using var output = new MemoryStream();

        document.MergeFields["CustomerName"].Text.Should().Be("株式会社○○");
        document.SaveAs(output);

        output.Position = 0;
        using var saved = WordprocessingDocument.Open(output, false);
        ReadMergeFieldLock(saved, complex).Should().Be(locked);
    }

    /// <summary>読み取り用文書に、確認する更新ロックの状態を設定します。</summary>
    /// <param name="complex">複合形式を使う場合はtrue。</param>
    /// <param name="locked">設定するロック状態。</param>
    /// <returns>先頭から読み込めるDOCXストリーム。</returns>
    static MemoryStream CreateMergeFieldWithLock(bool complex, bool locked)
    {
        using var input = TestDocument.CreateMemoryStream(complex ? DirtyComplexMergeFieldPath : DirtySimpleMergeFieldPath);
        using (var package = WordprocessingDocument.Open(input, true))
        {
            if (complex)
            {
                ComplexFieldStart(package).FieldLock = locked;
            }
            else
            {
                CustomerNameSimpleField(package).FieldLock = locked;
            }
        }

        return new(input.ToArray());
    }

    /// <summary>保存後の指定形式のフィールドから更新ロックを読み取ります。</summary>
    /// <param name="package">読み直したDOCXパッケージ。</param>
    /// <param name="complex">複合形式を調べる場合はtrue。</param>
    /// <returns>Wordでの更新がロックされているかどうか。</returns>
    static bool? ReadMergeFieldLock(WordprocessingDocument package, bool complex) =>
        complex ? ComplexFieldStart(package).FieldLock?.Value : CustomerNameSimpleField(package).FieldLock?.Value;

    /// <summary>複合フィールドのロックが記録される開始要素を取得します。</summary>
    /// <param name="package">複合形式の固定文書。</param>
    /// <returns>複合フィールドの開始要素。</returns>
    static Wordprocessing.FieldChar ComplexFieldStart(WordprocessingDocument package) =>
        package.RequiredDocument.Descendants<Wordprocessing.FieldChar>()
            .Single(it => it.FieldCharType?.Value == Wordprocessing.FieldCharValues.Begin);

    /// <summary>単純形式のCustomerNameフィールドを取得します。</summary>
    /// <param name="package">単純形式の固定文書。</param>
    /// <returns>CustomerNameの差し込みフィールド。</returns>
    static Wordprocessing.SimpleField CustomerNameSimpleField(WordprocessingDocument package) =>
        package.RequiredDocument.Descendants<Wordprocessing.SimpleField>()
            .Single(it => it.Instruction?.Value?.Contains("CustomerName") == true);

    /// <summary>結果を変更した単純フィールドが、保存後に再計算を要求する状態から外れることを確認します。</summary>
    [Fact]
    public void Textプロパティは単純MERGEFIELDの結果を設定したとき古い結果の印を解除します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(DirtySimpleMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // w:dirty=trueは、フィールドの現在の表示結果が古く、次に文書を
            // 処理するアプリケーションが更新すべきことを表します。
            // DocumentAsDataが結果を書き換えた後は、既に新しい結果なので
            // この印が解除されることを確認します。
            var field =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.SimpleField>()
                    .Single(it =>
                        it.Instruction?.Value?.Contains("CustomerName") == true);
            (field.Dirty?.Value ?? false).Should().BeFalse();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>単純フィールドの結果を書き換えて保存すると、Wordによる更新をロックする属性が有効になることを確認します。</summary>
    [Fact]
    public void Textプロパティは単純MERGEFIELDへ書き込んだ結果をWordの更新から保護します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // w:fldLockはWordによるフィールド結果の再計算を禁止します。
            // w:dirtyの解除だけでは、明示的な更新で書き込んだ値が失われます。
            var field =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.SimpleField>()
                    .Single(it =>
                        it.Instruction?.Value?.Contains("CustomerName") == true);
            (field.FieldLock?.Value ?? false).Should().BeTrue();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドに「変更後」を設定し、同じ名前から新しい値を読み戻せることを確認します。</summary>
    [Fact]
    public void Textプロパティは複合MERGEFIELDの値を設定します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);

        document.MergeFields["CustomerName"].Text = "変更後";

        document.MergeFields["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>明細側から値を変更すると、文書全体から先に取得した同じ複合フィールドにも新しい値が見えることを確認します。</summary>
    [Fact]
    public void 明細内の複合MERGEFIELDを書き換えると文書全体から取得済みの同じ項目にも反映されます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細内に複合MERGEFIELDを持つ繰り返しセクション.docx"));

        // 明細内のフィールドはbegin/instrText/separate/result/endで構成します。
        // 文書全体と明細内の検索は、同じOOXMLフィールドへ到達します。
        var fieldFromDocument = document.MergeFields["CustomerName"];
        var fieldFromItem =
            document.RepeatingSections["Items"]
                .Items[0].MergeFields["CustomerName"];

        fieldFromItem.Text = "変更後";

        fieldFromDocument.Text.Should().Be("変更後");
    }

    /// <summary>結果を変更した複合フィールドが、保存後に開始位置で再計算を要求する状態から外れることを確認します。</summary>
    [Fact]
    public void Textプロパティは複合MERGEFIELDの結果を設定したとき古い結果の印を解除します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(DirtyComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 複合MERGEFIELDでは、w:dirtyは開始側のw:fldCharにあります。
            // DocumentAsDataが結果を書き換えた後は、現在の表示結果をWordが
            // 古い結果として再更新しないよう、この印が解除されることを
            // 確認します。
            var fieldStart =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.FieldChar>()
                    .Single(it =>
                        it.FieldCharType?.Value ==
                        Wordprocessing.FieldCharValues.Begin);
            (fieldStart.Dirty?.Value ?? false).Should().BeFalse();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドの結果を書き換えて保存すると、開始位置でWordによる更新のロックが有効になることを確認します。</summary>
    [Fact]
    public void Textプロパティは複合MERGEFIELDへ書き込んだ結果をWordの更新から保護します()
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

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 複合形式では開始側のw:fldCharにw:fldLockを設定します。
            // Wordのフィールド更新で、保存した結果が項目名へ戻ることを防ぎます。
            var fieldStart =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.FieldChar>()
                    .Single(it =>
                        it.FieldCharType?.Value ==
                        Wordprocessing.FieldCharValues.Begin);
            (fieldStart.FieldLock?.Value ?? false).Should().BeTrue();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドを一度空にしても、同じインスタンスに新しい文字列を設定して読み戻せることを確認します。</summary>
    [Fact]
    public void Textプロパティは空文字列を設定した複合MERGEFIELDへ値を再設定します()
    {
        var filePath = TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath);
        var tested = document.MergeFields["CustomerName"];
        tested.Text = "";

        tested.Text = "再設定";

        tested.Text.Should().Be("再設定");
    }

    /// <summary>複数に分かれた単純フィールドの結果を書き換えて保存すると、再度開いた文書には新しい文字列だけが残ることを確認します。</summary>
    [Fact]
    public void 保存した単純MERGEFIELDは分割されていた古い結果を残しません()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(SplitSimpleMergeFieldResultPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            // 固定データでは、単純MERGEFIELDの表示結果「株式会社○○」が
            // 二つのw:rとw:tへ分割されています。値の設定後に古い二つ目の
            // 文字列「○○」が残らないことを、保存して開き直して確認します。
            saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>単純フィールドに前後とも空白のある値を設定し、文書を開き直しても両端の空白が残ることを確認します。</summary>
    [Fact]
    public void 保存した単純MERGEFIELDは値の前後の空白を保持します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.MergeFields["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドに前後とも空白のある値を設定し、文書を開き直しても両端の空白が残ることを確認します。</summary>
    [Fact]
    public void 保存した複合MERGEFIELDは値の前後の空白を保持します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.MergeFields["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>単純フィールドにタブと改行を含む値を設定すると、保存後に元の文字列を読み戻せることを確認します。</summary>
    [Fact]
    public void 保存した単純MERGEFIELDは値の改行とタブを保持します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = "一行目\t二列目\r\n二行目";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.MergeFields["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドにタブと改行を含む値を設定すると、保存後に元の文字列を読み戻せることを確認します。</summary>
    [Fact]
    public void 保存した複合MERGEFIELDは値の改行とタブを保持します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = "一行目\t二列目\r\n二行目";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = Document.Open(outputPath);
            saved.MergeFields["CustomerName"].Text.Should().Be(value);
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>前後に空白のある単純フィールドの結果を保存すると、その文字列要素に空白保持の指定が付くことを確認します。</summary>
    [Fact]
    public void Textプロパティは単純MERGEFIELDの空白を保持する属性を設定します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // XMLでは、前後の空白をWordの表示内容として保持するために
            // xml:space="preserve"が必要です。DocumentAsDataで開き直して
            // 文字列を読めるだけでなく、Wordでも失われないことを確認します。
            var text =
                saved.RequiredDocument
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

    /// <summary>前後に空白のある複合フィールドの結果を保存すると、その文字列要素に空白保持の指定が付くことを確認します。</summary>
    [Fact]
    public void Textプロパティは複合MERGEFIELDの空白を保持する属性を設定します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        const string value = " 変更後 ";
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = value;
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 複合MERGEFIELDでは結果用のw:tを新しく作るため、その要素にも
            // xml:space="preserve"が設定されることを直接確認します。
            var text =
                saved.RequiredDocument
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

    /// <summary>単純フィールドへタブと改行を一つずつ入力すると、保存先にそれぞれ専用要素が一つずつできることを確認します。</summary>
    [Fact]
    public void Textプロパティは単純MERGEFIELDの改行とタブを専用要素で保存します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text =
                    "一行目\t二列目\r\n二行目";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // Wordのタブと改行はw:t内の制御文字ではなく、それぞれ
            // w:tabとw:brで表します。Wordで同じ表示になる内部構造を
            // 保存できていることを直接確認します。
            var field =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.SimpleField>()
                    .Single(it =>
                        it.Instruction?.Value?.Contains("CustomerName") == true);
            field.Descendants<Wordprocessing.TabChar>()
                .Should().ContainSingle();
            field.Descendants<Wordprocessing.Break>()
                .Should().ContainSingle();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>単純フィールドに入力したLFが一つの改行要素になり、前後の文字列が分かれて保存されることを確認します。</summary>
    [Fact]
    public void TextプロパティはLF改行を単純MERGEFIELDの改行要素で保存します()
    {
        var sourcePath = TestDocument.CreateTemporaryCopy(TestFilePath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text =
                    "一行目\n二行目";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // .NETの文字列ではLF単独も改行として使われますが、Word文書では
            // w:t内のLFではなくw:br要素として保存する必要があります。
            var field =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.SimpleField>()
                    .Single(it =>
                        it.Instruction?.Value?.Contains("CustomerName") == true);
            field.Descendants<Wordprocessing.Break>()
                .Should().ContainSingle();
            field.Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("一行目", "二行目");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複合フィールドへタブと改行を一つずつ入力すると、保存先にそれぞれ専用要素が一つずつできることを確認します。</summary>
    [Fact]
    public void Textプロパティは複合MERGEFIELDの改行とタブを専用要素で保存します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(ComplexMergeFieldPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text =
                    "一行目\t二列目\r\n二行目";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 複合MERGEFIELDの結果領域でも、Wordが解釈できるw:tabと
            // w:brを保存することを直接確認します。
            var savedDocument = saved.RequiredDocument;
            savedDocument.Descendants<Wordprocessing.TabChar>()
                .Should().ContainSingle();
            savedDocument.Descendants<Wordprocessing.Break>()
                .Should().ContainSingle();
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複数の文字列要素に分かれた単純フィールドで、保存後の結果が新しい文字列要素一つだけになることを確認します。</summary>
    [Fact]
    public void Textプロパティは分割して保存された単純MERGEFIELDの結果全体を置き換えます()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(SplitSimpleMergeFieldResultPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 単純MERGEFIELDの表示結果も、書式などによって複数のw:t要素へ
            // 分かれることがあります。Wordの差し込み後と同様に、古い結果の
            // 断片を残さず、新しい値だけになることを直接確認します。
            saved.RequiredDocument
                .Descendants<Wordprocessing.SimpleField>()
                .Single()
                .Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>境界が同じrunにある複合フィールドで、結果だけが置き換わり、前後の本文が保持されることを確認します。</summary>
    [Fact]
    public void Textプロパティは境界が同じrunにある複合MERGEFIELDの前後の本文を残して値を保存します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(
                Path.Combine("TestData", "境界が同じrunにある複合MERGEFIELDと前後の本文.docx"));
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            // w:rは文字や書式をまとめるrunです。複合フィールドの
            // begin（開始）、instrText（命令）、separate（結果の開始）、
            // w:t（結果）、end（終了）は、それぞれ別のrunとは限りません。
            // この文書はすべてを一つのrunに持ち、その前後に本文のrunがあります。
            // 更新対象はseparateからendまでであり、兄弟runを削除してはいけません。
            using (var document = Document.Open(sourcePath, validate: true))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("前の本文", "変更後", "後の本文");

            // 本文が残るだけでなく、新しい値がフィールドの結果領域に保存されたことも確認します。
            using var reopened = Document.Open(outputPath, validate: true);
            reopened.MergeFields["CustomerName"].Text.Should().Be("変更後");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>別々のrunで旧値が境界と同居していても、結果全体を置き換え、前後の本文を保持することを確認します。</summary>
    [Fact]
    public void Textプロパティは別のrunにある境界と同居する旧値も置き換えて保存します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(
                Path.Combine("TestData", "別のrunにある境界と表示文字が同居する複合MERGEFIELD.docx"));
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            // w:rは文字やフィールドの境界をまとめるrunです。この文書では、
            // 最初のrunに「前の本文」・begin・instrText・separate・「旧前半」、
            // 次のrunに「旧後半」・end・「後の本文」があります。
            // separate（結果の開始）からend（終了）までが置換対象です。
            // run間だけを削除すると両端に旧値が残り、runごと削除すると本文を失います。
            using (var document = Document.Open(sourcePath, validate: true))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            // setter直後のキャッシュではなく、実際に保存された結果を確認します。
            using var reopened = Document.Open(outputPath, validate: true);
            reopened.MergeFields["CustomerName"].Text.Should().Be("変更後");

            using var saved = WordprocessingDocument.Open(outputPath, false);
            saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Select(it => it.Text)
                .Should().Equal("前の本文", "変更後", "後の本文");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>複数に分かれた複合フィールドの結果が、保存後には区切りと終了の間のrun一つ、文字列一つになることを確認します。</summary>
    [Fact]
    public void Textプロパティは分割して保存された複合MERGEFIELDの結果全体を置き換えます()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(SplitComplexMergeFieldResultPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // MERGEFIELDの表示結果は、書式などによって複数のw:t要素へ
            // 分かれることがあります。Wordの差し込みと同様に、設定後は
            // 古い結果を残さず、新しい値だけになることを直接確認します。
            var fieldCharacters =
                saved.RequiredDocument
                    .Descendants<Wordprocessing.FieldChar>();
            var resultStart =
                fieldCharacters.Single(
                    it => it.FieldCharType?.Value ==
                        Wordprocessing.FieldCharValues.Separate).Parent;
            var resultEnd =
                fieldCharacters.Single(
                    it => it.FieldCharType?.Value ==
                        Wordprocessing.FieldCharValues.End).Parent;
            resultStart.Should().NotBeNull();
            resultEnd.Should().NotBeNull();

            var resultElements =
                resultStart.ElementsAfter()
                    .TakeWhile(it => it != resultEnd)
                    .ToArray();
            resultElements.Should().ContainSingle();
            var resultRun =
                resultElements.Single()
                    .Should().BeOfType<Wordprocessing.Run>().Which;
            resultRun.ChildElements.Should().ContainSingle();
            resultRun.Elements<Wordprocessing.Text>()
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
