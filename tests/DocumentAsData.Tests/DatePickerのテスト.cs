using System.Globalization;
using AwesomeAssertions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>日付選択欄が保持する日時と時差、および文書の書式や言語に従って保存する表示文字列を検証します。</summary>
public class DatePickerのテスト
{
    /// <summary>DeliveryDateに入力済みの日時がある文書のパスです。</summary>
    const string DefaultDatePickerFileName = "日付選択のContent Control.docx";

    /// <summary>日付書式を比較する既定の入力日付です。</summary>
    static readonly DateTimeOffset DefaultDisplayDate = new(2027, 2, 3, 0, 0, 0, TimeSpan.FromHours(9));

    /// <summary>日時が入力済みの日付選択欄を持つ既定文書のパスです。</summary>
    static readonly string DefaultDatePickerPath = Path.Combine("TestData", DefaultDatePickerFileName);

    /// <summary>日時にUTCとの時差が明記された日付選択欄を持つ文書のパスです。</summary>
    static readonly string OffsetDatePickerContentControlPath =
        Path.Combine("TestData", "時差付き日付選択Content Control.docx");
    /// <summary>日付も表示文字列も空の入力欄を持つ文書のパスです。</summary>
    static readonly string UnsetDatePickerPath =
        Path.Combine("TestData", "日時が未入力の日付選択Content Control.docx");
    /// <summary>日付選択欄の値をCustom XMLに連結した文書のパスです。</summary>
    static readonly string BoundDatePickerPath =
        Path.Combine("TestData", "Custom XMLに連結された日付選択Content Control.docx");

    /// <summary>列挙した日付選択欄が開いた文書と同じインスタンスを参照することを確認します。</summary>
    [Fact]
    public void Documentプロパティは日付選択ContentControlが属する文書を取得します()
    {
        using var input = ArrangeDatePicker(out var document);

        document.DatePickers.Single().Document.Should().BeSameAs(document);
    }

    /// <summary>文書に付けたDeliveryDateが日付選択欄のTagとして読み取れることを確認します。</summary>
    [Fact]
    public void Tagプロパティは日付選択ContentControlのTagを取得します()
    {
        using var input = ArrangeDatePicker(out var document);

        document.DatePickers.Single().Tag.Should().Be("DeliveryDate");
    }

    /// <summary>文字列表現が種類名DatePickerと引用符で囲んだDeliveryDateを示すことを確認します。</summary>
    [Fact]
    public void ToStringは種類と引用符で囲んだTagを返します()
    {
        using var input = ArrangeDatePicker(out var document);

        document.DatePickers.Single().ToString().Should().Be(
            "DatePicker { Tag = \"DeliveryDate\" }");
    }

    /// <summary>保存済みの日時を読み取ると、2026年9月4日午前0時（UTC）に対応する値が返ることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付選択ContentControlの日時を取得します()
    {
        using var input = ArrangeDatePicker(out var document);

        document.DatePickers.Single().SelectedDateTime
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

    /// <summary>Custom XMLに連結された日付選択欄を読み取るとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結された日付選択の日時は読み取りません()
    {
        // w:dataBindingのある日付選択は、表示値とCustom XMLの同期をWordが管理します。
        using var document = Document.Open(BoundDatePickerPath, true);
        var tested = document.DatePickers["DeliveryDate"];

        var action = () => _ = tested.SelectedDateTime;

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>UTCより9時間進んだ日時を読み取ったとき、元の瞬間と時差の両方が維持されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティはfullDateの時差を保持します()
    {
        using var input = ArrangeDatePicker(out var document, OffsetDatePickerContentControlPath);
        var expected =
            new DateTimeOffset(
                2026,
                9,
                4,
                0,
                0,
                0,
                TimeSpan.FromHours(9));

        // OOXMLではfullDateに完全なXML Schema DateTimeを保持します。
        // 2026-09-04T00:00:00+09:00の日時と時差をそのまま読み取ります。
        var actual = document.DatePickers.Single().SelectedDateTime;

        actual.Should().Be(expected);
        actual.Offset.Should().Be(expected.Offset);
    }

    /// <summary>日時の設定直後に読み戻すと、設定した瞬間と時差の両方が維持されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付選択ContentControlの日時を設定します()
    {
        using var input = ArrangeDatePicker(out var document);
        var tested = document.DatePickers.Single();
        var value =
            new DateTimeOffset(
                2026,
                12,
                31,
                0,
                0,
                0,
                TimeSpan.FromHours(9));

        tested.SelectedDateTime = value;

        tested.SelectedDateTime.Should().Be(value);
        tested.SelectedDateTime.Offset.Should().Be(value.Offset);
    }

    /// <summary>Custom XMLに連結された日付選択欄の日時を変更するとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結された日付選択の日時は書き込みません()
    {
        using var input = ArrangeDatePicker(out var document, BoundDatePickerPath);
        var tested = document.DatePickers["DeliveryDate"];

        var action =
            () => tested.SelectedDateTime =
                new DateTimeOffset(2026, 9, 5, 0, 0, 0, TimeSpan.Zero);

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>日時も表示文字列も空の欄に初めて日時を設定し、その値を取得できることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは未入力のコントロールに日時を設定できます()
    {
        // w:dateはありますが、日時を保持するw:fullDate属性はなく、
        // 表示文字列のw:tも空です。書式と表示言語は設定されています。
        // 未入力状態を狙った最小OOXMLで、Wordのプレースホルダー表示は対象外です。
        using var input = ArrangeDatePicker(out var document, UnsetDatePickerPath);
        var tested = document.DatePickers.Single();
        var value = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));

        tested.SelectedDateTime = value;

        tested.SelectedDateTime.Should().Be(value);
    }

    /// <summary>案内文だけの欄に日時を入力して保存すると、日時と時差、日付の表示文字列が残り、案内表示が解除されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティはプレースホルダー表示中の未入力欄に日時を保存してプレースホルダー状態を解除します()
    {
        // 既存の未入力DOCXにw:showingPlcHdrと案内文を加えた最小OOXMLです。
        // Wordで作成・表示確認したデータではなく、保存形式の契約を検証します。
        using var files = ArrangeForSelectedDateTimeプロパティはプレースホルダー表示中の未入力欄に日時を保存してプレースホルダー状態を解除します();

        var value = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.Input.DatePickers["DeliveryDate"].SelectedDateTime = value;
        files.SaveAndCloseInput();

        using (var saved = Document.Open(files.OutputPath, validate: true))
        {
            var savedValue = saved.DatePickers["DeliveryDate"].SelectedDateTime;
            savedValue.Should().Be(value);
            savedValue.Offset.Should().Be(value.Offset);
        }

        using var savedPackage = WordprocessingDocument.Open(files.OutputPath, false);
        // 日時の再取得だけでは、表示文字とプレースホルダー表示状態は分かりません。
        var savedContentControl = savedPackage.RequiredDocument.Descendants<Wordprocessing.SdtElement>().Single();
        savedContentControl.Descendants<Wordprocessing.Text>().Single().Text.Should().Be("2026/12/31");
        savedContentControl.Descendants<Wordprocessing.ShowingPlaceholder>()
            .Should().NotContain(it => it.Val == null || it.Val.Value);
    }

    /// <summary>案内文を表示している未入力文書のコピーを検査し、保存先を用意します。</summary>
    /// <returns>入力文書と入出力のファイルを所有する準備結果。</returns>
    static TestDocument.FileSave ArrangeForSelectedDateTimeプロパティはプレースホルダー表示中の未入力欄に日時を保存してプレースホルダー状態を解除します() =>
        TestDocument.ArrangeFileSave(
            Path.Combine("TestData", "プレースホルダー表示中の未入力の日付選択Content Control.docx"),
            validate: true,
            verifyInput: VerifyUnfilledDatePlaceholderFixture);

    /// <summary>固定文書がOffice 2007形式で有効な未入力欄であり、日付の案内を表示していることを確認します。</summary>
    /// <param name="sourcePath">日付選択の案内文を持つ固定文書またはそのコピー。</param>
    static void VerifyUnfilledDatePlaceholderFixture(string sourcePath)
    {
        using var source = WordprocessingDocument.Open(sourcePath, false);
        new OpenXmlValidator(FileFormatVersions.Office2007)
            .Validate(source, TestCancellation.Token).Should().BeEmpty();
        var contentControl = source.RequiredDocument.Descendants<Wordprocessing.SdtElement>().Single();
        contentControl.Descendants<Wordprocessing.SdtContentDate>().Single().FullDate.Should().BeNull();
        (contentControl.Descendants<Wordprocessing.ShowingPlaceholder>()
            .Single().Val?.Value ?? true).Should().BeTrue();
        contentControl.Descendants<Wordprocessing.Text>().Single().Text.Should().Be("日付を選択してください。");
    }

    /// <summary>MM-YYYY書式に2026年12月を設定すると、保存した表示文字列が「12-2026」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティはMMYYYY形式の年を四桁で表示します()
    {
        // w:date/@w:fullDateは日時そのもの、w:dateFormatはWord用の表示形式、
        // w:tは実際に文書に表示する文字列です。
        // OOXMLのMM-YYYYは月と四桁の年を表しますが、.NETの書式へそのまま
        // 渡すとYYYYが文字のまま残るため、保存した表示文字列を確認します。
        // https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.wordprocessing.dateformat
        using var files = ArrangeDisplayFileSave("表示形式がMM-YYYYの日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("12-2026");
    }

    /// <summary>単一引用符で囲んだYYYYはそのまま残り、引用符の外のYYYYは2026になることを保存先で確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは引用された文字列を残して大文字の年指定を表示します()
    {
        // w:dateFormatの「'YYYY' YYYY/MM/dd」では、引用符の内側は文字列、
        // 外側のYYYYは四桁の年です。w:tに保存した表示内容を検証します。
        // .NETにそのまま渡しても、Yを一括で小文字にしても正しく表示できません。
        // 固定DOCXはこの書式を指定したOOXMLであり、Word実機での確認資料ではありません。
        // https://support.microsoft.com/en-us/word/format-field-results
        using var files = ArrangeDisplayFileSave("表示形式に大文字の年と引用文字列を含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("YYYY 2026/12/31");
    }

    /// <summary>yyyy/MM/ddの欄に2026年12月31日を設定すると、保存先の表示が「2026/12/31」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示形式に従った日付文字列を設定します()
    {
        // 日付の値はw:date/@w:fullDate、Wordで表示される文字列はw:tに別々に保持されます。
        // テンプレートのw:dateFormat="yyyy/MM/dd"に従ってw:tも更新します。
        using var files = ArrangeDisplayFileSave();
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2026/12/31");
    }

    /// <summary>yyとYYのいずれでも、2006年の表示に先頭のゼロを含む「06」が保存されることを確認します。</summary>
    /// <param name="fileName">対象の表示書式を持つ固定文書のファイル名です。</param>
    [Theory]
    [InlineData("表示形式が小文字の二桁年の日付選択Content Control.docx")]
    [InlineData("表示形式が大文字の二桁年の日付選択Content Control.docx")]
    public void SelectedDateTimeプロパティは二桁の年を表示します(string fileName)
    {
        // w:dateFormatは小文字のyyまたは大文字のYY、w:lidはja-JP、
        // w:calendarはgregorianです。2006年を二桁の06で表示することを、
        // 保存されたw:sdtContent内のw:t（表示文字列）で確認します。
        // 固定DOCXは書式を指定した最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave(fileName);
        files.Input.DatePickers.Single().SelectedDateTime = new(2006, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("06");
    }

    /// <summary>YYYY/MM/DDの大文字のDDが日として解釈され、保存した表示が「2026/12/31」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは大文字の日指定を日として表示します()
    {
        // w:dateFormatはYYYY/MM/DD、w:lidはja-JP、w:calendarはgregorianです。
        // WordのDDは二桁の日ですが、.NETにそのまま渡すと文字列DDが残ります。
        // w:sdtContent内のw:t（保存された表示文字列）で日への変換を確認します。
        // 固定DOCXは書式を指定した最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("表示形式がYYYY MM DDの日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2026/12/31");
    }

    /// <summary>英語表示でDDDを指定した木曜日がThu、DDDDを指定した木曜日がThursdayとして保存されることを確認します。</summary>
    /// <param name="fileName">対象の表示書式を持つ固定文書のファイル名です。</param>
    /// <param name="expectedText">設定後に文書へ保存される表示文字列です。</param>
    [Theory]
    [InlineData("表示形式がDDDで英語の曜日を表示する日付選択Content Control.docx", "Thu")]
    [InlineData("表示形式がDDDDで英語の曜日を表示する日付選択Content Control.docx", "Thursday")]
    public void SelectedDateTimeプロパティは大文字の曜日指定を曜日として表示します(string fileName, string expectedText)
    {
        // w:dateFormatはDDD（曜日の略称）またはDDDD（曜日の正式名称）、
        // w:lidはen-US、w:calendarはgregorianです。日を数値で表示するDDと異なり、
        // 木曜日をThuまたはThursdayとしてw:sdtContent内のw:tへ保存することを確認します。
        // 固定DOCXは書式を指定した最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave(fileName);
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(expectedText);
    }

    /// <summary>M/dとMM/ddで同じ2月3日を表示し、「2/3 02/03」と保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは月と日の桁数指定に従ってゼロ埋めします()
    {
        // w:dateFormatは「M/d MM/dd」、w:lidはja-JP、w:calendarはgregorianです。
        // Mとdはゼロ埋めせず、MMとddは二桁にします。どちらも一桁になる2月3日を使い、
        // w:sdtContent内のw:t（保存された表示文字列）で桁数指定の違いを確認します。
        // 固定DOCXは書式を指定した最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("月日を一桁指定と二桁指定で表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2/3 02/03");
    }

    /// <summary>英語の2月をMMMとMMMMで表示すると、略称と正式名が「Feb February」と並ぶことを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示言語に従った月名を表示します()
    {
        // w:dateFormatはMMM MMMM、w:lidはen-US、w:calendarはgregorianです。
        // MMMは月名の略称、MMMMは正式名称で、2月はFeb Februaryとなります。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("英語の月名を略称と正式名称で表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("Feb February");
    }

    /// <summary>日本語の木曜日をdddとddddで表示すると、略称と正式名が「木 木曜日」と並ぶことを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示言語に従った曜日名を表示します()
    {
        // w:dateFormatはddd dddd、w:lidはja-JP、w:calendarはgregorianです。
        // dddは曜日の略称、ddddは正式名称で、日本語の木曜日は木 木曜日となります。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("日本語の曜日を略称と正式名称で表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("木 木曜日");
    }

    /// <summary>午前5時と午後5時をh、hh、H、HHで表示し、時間制と桁数をそれぞれ反映することを確認します。</summary>
    /// <param name="hour">設定する時刻の時を24時間制で指定します。</param>
    /// <param name="expectedText">設定後に文書へ保存される表示文字列です。</param>
    [Theory]
    [InlineData(5, "5 05 5 05")]
    [InlineData(17, "5 05 17 17")]
    public void SelectedDateTimeプロパティは時刻を十二時間制と二十四時間制で表示します(int hour, string expectedText)
    {
        // w:dateFormatはh hh H HH、w:lidはja-JP、w:calendarはgregorianです。
        // hは十二時間制、Hは二十四時間制で、二文字指定は二桁にゼロ埋めします。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("時刻を十二時間制と二十四時間制で表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, hour, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(expectedText);
    }

    /// <summary>月のMと分のmを区別し、分と秒の繰り返し数に応じて「2 4 04 5 05」と保存することを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは分と秒の桁数指定に従って表示します()
    {
        // w:dateFormatはM m mm s ss、w:lidはja-JP、w:calendarはgregorianです。
        // Mは月、mは分、sは秒です。mmとssだけ二桁へゼロ埋めします。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("月と分を区別して分秒の桁数を指定する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, 17, 4, 5, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2 4 04 5 05");
    }

    /// <summary>am/pmとAM/PMのどちらでも、5時には「午前」、17時には「午後」が保存されることを確認します。</summary>
    /// <param name="hour">設定する時刻の時を24時間制で指定します。</param>
    /// <param name="expectedText">設定後に文書へ保存される表示文字列です。</param>
    [Theory]
    [InlineData(5, "午前 午前")]
    [InlineData(17, "午後 午後")]
    public void SelectedDateTimeプロパティは表示言語に従って午前と午後を表示します(int hour, string expectedText)
    {
        // w:dateFormatはam/pm AM/PM、w:lidはja-JP、w:calendarはgregorianです。
        // am/pmとAM/PMはいずれも午前午後の指定です。表示言語に従って午前・午後を表示し、
        // 個々のmを分、Mを月、スラッシュを区切り文字として扱いません。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("日本語の午前午後を大小文字の指定で表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, hour, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(expectedText);
    }

    /// <summary>書式がd、M、hの一文字なら、指定した日、月、時だけが保存先に表示されることを確認します。</summary>
    /// <param name="fileName">対象の表示書式を持つ固定文書のファイル名です。</param>
    /// <param name="expectedText">設定後に文書へ保存される表示文字列です。</param>
    [Theory]
    [InlineData("日だけを一文字の書式で表示する日付選択Content Control.docx", "3")]
    [InlineData("月だけを一文字の書式で表示する日付選択Content Control.docx", "2")]
    [InlineData("時だけを一文字の書式で表示する日付選択Content Control.docx", "5")]
    public void SelectedDateTimeプロパティは一文字の書式をその項目だけの表示として扱います(string fileName, string expectedText)
    {
        // w:dateFormat全体がd（日）、M（月）、h（十二時間制の時）の一文字です。
        // w:lidはja-JP、w:calendarはgregorianです。.NETの標準書式には切り替えず、
        // 指定された一項目だけをw:sdtContent内のw:t（表示文字列）へ保存します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave(fileName);
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 2, 3, 17, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(expectedText);
    }

    /// <summary>ドイツ語の欄でも、yyyy/MM/ddに明記したスラッシュが保存先に残ることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式のスラッシュを地域別の区切り文字へ変更しません()
    {
        // w:dateFormatはyyyy/MM/dd、w:lidはde-DE、w:calendarはgregorianです。
        // .NETでは/が地域別の日付区切り文字になりますが、ここでは書式の/を保持します。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("ドイツ語設定で日付をスラッシュ区切りにする日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2026/12/31");
    }

    /// <summary>フィンランド語の欄でも、HH:mm:ssに明記したコロンが保存先に残ることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは時刻書式のコロンを地域別の区切り文字へ変更しません()
    {
        // w:dateFormatはHH:mm:ss、w:lidはfi-FI、w:calendarはgregorianです。
        // .NETでは:が地域別の時刻区切り文字になりますが、ここでは書式の:を保持します。
        // w:sdtContent内のw:t（保存された表示文字列）を検証します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("フィンランド語設定で時刻をコロン区切りにする日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 17, 4, 5, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("17:04:05");
    }

    /// <summary>対にならない単一引用符が文字として残り、それに続くyyが二桁の年として表示されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式内の閉じられていない単一引用符を表示します()
    {
        // w:dateFormatはHH:mm MMM-d, 'yy、w:lidはen-USです。
        // Wordの公式例では、対にならない'は表示文字で、その後のyyは二桁年です。
        // https://support.microsoft.com/en-us/word/format-field-results
        // .NETの閉じられていない引用文字列として例外にせず、保存後のw:tで表示を確認します。
        // 固定DOCXは最小OOXMLで、Word実機による確認資料ではありません。
        using var files = ArrangeDisplayFileSave("二桁年の前に単一引用符を表示する日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2026, 12, 31, 17, 4, 5, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("17:04 Dec-31, '26");
    }

    /// <summary>単一引用符で囲んだパスのバックスラッシュが、そのまま保存先の文字列に残ることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の単一引用符内のバックスラッシュを表示します()
    {
        // w:dateFormatは'C:\Temp' yyyy、w:lidはen-US、w:calendarはgregorianです。
        // 単一引用符は表示文字列を囲み、外側のyyyyだけが年へ置き換わります。
        // Wordでカレンダーから日付を選び直し、保存後のw:tがC:\Temp 2026となることを確認済みです。
        // .NETは引用符内でもバックスラッシュをエスケープとして扱うため、そのまま渡すと消えてしまいます。
        // 固定DOCXは最小OOXMLで作成し、ここでは年も変えて既存の表示文字列のままでないことを確認します。
        using var files = ArrangeDisplayFileSave("引用文字列にバックスラッシュを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2027, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(@"C:\Temp 2027");
    }

    /// <summary>日付の区切りに指定したバックスラッシュが残り、続く月・日の記号も数値になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の引用符外のバックスラッシュを表示します()
    {
        // w:dateFormatはyyyy\MM\dd、w:lidはen-US、w:calendarはgregorianです。
        // Wordで日付を選び直し、fullDateが2026-09-16T00:00:00Z、w:tが2026\09\16となることを確認しました。
        // バックスラッシュは表示する区切り文字であり、直後のMやdを書式記号から除外しません。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。年・月・日を変えて保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("年月日をバックスラッシュで区切る日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2027, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be(@"2027\12\31");
    }

    /// <summary>YYYYを囲む二重引用符が表示に残り、その内側の年も2027に置き換わることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の二重引用符を表示し内側の年も変換します()
    {
        // w:dateFormatの値は"YYYY" yyyy、w:lidはen-US、w:calendarはgregorianです。
        // XMLの属性内では二重引用符を&quot;で記録しますが、書式としての文字は二重引用符です。
        // Wordで日付を選び直し、fullDateが2026-09-16T00:00:00Z、w:tが"2026" 2026となることを確認しました。
        // 単一引用符とは異なり、二重引用符は表示に残り、内側のYYYYも年に変わります。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。年を変えて保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("年を二重引用符で囲んだ日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2027, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("\"2027\" 2027");
    }

    /// <summary>MMMMMで12月を表示すると、英語の月名に月番号を続けたDecember12が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは五つの月書式記号で月名と月番号を続けて表示します()
    {
        // w:dateFormatはMMMMM、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月16日を選び直し、fullDateの更新とw:tのSeptember9を確認しました。
        // 五つのMを一つの月名指定とはせず、MMMMの月名とMの月番号を続けて表示します。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。12月へ変更した後の表示を確認します。
        using var files = ArrangeDisplayFileSave("月書式記号を五つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = new(2027, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("December12");
    }

    /// <summary>MMMMMMで2月を表示すると、英語の月名に二桁の番号を続けたFebruary02が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは六つの月書式記号で月名と二桁の月番号を続けて表示します()
    {
        // w:dateFormatはMMMMMM、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月16日を選び直し、fullDateの更新とw:tのSeptember09を確認しました。
        // MMMMの月名にMMの二桁の月番号が続きます。MMMMMの月番号は一桁指定なので異なります。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。2月へ変更し、ゼロ埋めを含む表示を確認します。
        using var files = ArrangeDisplayFileSave("月書式記号を六つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("February02");
    }

    /// <summary>dddddで水曜日の3日を表示すると、曜日名に日を続けたWednesday3が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは五つの日書式記号で曜日名と日番号を続けて表示します()
    {
        // w:dateFormatはddddd、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直し、fullDateが2026-09-03T00:00:00Z、w:tがThursday3となることを確認しました。
        // ddddの曜日名にdの日番号が続き、一桁の日をゼロ埋めしません。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。別の曜日の日付を設定して保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("日書式記号を五つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("Wednesday3");
    }

    /// <summary>DDDDDでも、水曜日の3日が正式な曜日名と日の組み合わせWednesday3になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは五つの大文字の日書式記号で曜日名と日番号を続けて表示します()
    {
        // w:dateFormatはDDDDD、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直し、fullDateが2026-09-03T00:00:00Z、w:tがThursday3となることを確認しました。
        // 大文字でもDDDDの曜日名にDの日番号が続き、一桁の日をゼロ埋めしません。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。別の曜日の日付を設定して保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("大文字の日書式記号を五つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("Wednesday3");
    }

    /// <summary>ddddddで水曜日の3日を表示すると、曜日名に二桁の日を続けたWednesday03が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは六つの日書式記号で曜日名と二桁の日番号を続けて表示します()
    {
        // w:dateFormatはdddddd、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直し、fullDateが2026-09-03T00:00:00Z、w:tがThursday03となることを確認しました。
        // ddddの曜日名にddの二桁の日番号が続きます。dddddの場合と異なり、一桁の日をゼロ埋めします。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。別の曜日の日付を設定して保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("日書式記号を六つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("Wednesday03");
    }

    /// <summary>DDDDDDでも、水曜日の3日が正式な曜日名と二桁の日の組み合わせWednesday03になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは六つの大文字の日書式記号で曜日名と二桁の日番号を続けて表示します()
    {
        // w:dateFormatはDDDDDD、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直し、fullDateが2026-09-03T00:00:00Z、w:tがThursday03となることを確認しました。
        // 大文字でもDDDDの曜日名にDDの二桁の日番号が続き、一桁の日をゼロ埋めします。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。別の曜日の日付を設定して保存後の表示を確認します。
        using var files = ArrangeDisplayFileSave("大文字の日書式記号を六つ並べた日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("Wednesday03");
    }

    /// <summary>日付の区切りに指定したパーセント記号が、年月日の間にそのまま保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式のパーセントを表示に残します()
    {
        // w:dateFormatはyyyy%MM%dd、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直し、fullDateが2026-09-03T00:00:00Z、w:tが2026%09%03となることを確認しました。
        // %は表示する文字であり、.NETの一文字用カスタム書式指定として扱いません。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。年月を変え、%と月日のゼロ埋めが残ることを確認します。
        using var files = ArrangeDisplayFileSave("日付書式にパーセントを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027%02%03");
    }

    /// <summary>日付書式の末尾のfが、そのまま小文字のfとして保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の小文字fを表示に残します()
    {
        // w:dateFormatはyyyy-MM-dd f、w:lidはen-US、w:calendarはgregorianです。
        // Wordで9月3日を選び直すと、fullDateは2026-09-03T00:00:00Z、w:tは2026-09-03 fになります。
        // 小文字fは文字として残し、.NETの秒の小数部を表示する書式として解釈しません。
        // 固定DOCXは同じ書式を持つ最小OOXMLです。年月を変え、表示が更新されてもfが残ることを確認します。
        using var files = ArrangeDisplayFileSave("日付書式に小文字fを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 f");
    }

    // 以下19件は、入力を固定したSkipメモからWordの表示を確認して有効化したテストです。
    // 特記がなければw:lid=en-US、w:calendar=gregorianを使います。
    // w:dateFormatは書式文字列、fullDateは保存日時、w:tは表示文字列です。
    // Wordのカレンダーから2026-09-03を選択し、fullDateの更新とw:tの表示を確認しています。
    // 固定DOCXには同じ設定の最小OOXMLを保存し、公開APIから設定・保存した表示文字列を検証します。

    /// <summary>yyyyyで2027年を表示すると、四桁年と下二桁を連結した「202727」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは五つの小文字年記号で四桁年と下二桁を続けて表示します()
    {
        // w:dateFormat=yyyyy、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、w:tは202626になります。
        // 五桁へゼロ埋めせず、四桁年と年の下二桁を連結することを保存結果で確認します。
        using var files = ArrangeDisplayFileSave("日付書式が五つの小文字年記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("202727");
    }

    /// <summary>YYYYYでも、2027年が四桁年と下二桁の組み合わせ「202727」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは五つの大文字年記号で四桁年と下二桁を続けて表示します()
    {
        // w:dateFormat=YYYYY、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選び直すと、fullDateが更新され、w:tは202626になります。
        // 大文字指定でも四桁年と年の下二桁を続けて表示します。
        using var files = ArrangeDisplayFileSave("日付書式が五つの大文字年記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("202727");
    }

    /// <summary>午前0時のhhhは十二時間制のhhとhの組み合わせとなり、保存先の表示が「1212」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは三つの十二時間制の時記号で二桁と一桁の時を続けて表示します()
    {
        // w:dateFormat=hhh、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateは午前0時、w:tは1212になります。
        // カレンダーで再現できる午前0時を使い、hhとhの連結を検証します。単なるhhなら12です。
        using var files = ArrangeDisplayFileSave("日付書式が三つの十二時間制の時記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("1212");
    }

    /// <summary>午前0時のHHHは二十四時間制のHHとHの組み合わせとなり、保存先の表示が「000」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは三つの二十四時間制の時記号で二桁と一桁の時を続けて表示します()
    {
        // w:dateFormat=HHH、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateは午前0時、w:tは000になります。
        // カレンダーで再現できる午前0時を使い、HHとHの連結を検証します。単なるHHなら00です。
        using var files = ArrangeDisplayFileSave("日付書式が三つの二十四時間制の時記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("000");
    }

    /// <summary>0分のmmmはmmとmの組み合わせとなり、保存先の表示が「000」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは三つの分記号で二桁と一桁の分を続けて表示します()
    {
        // w:dateFormat=mmm、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateは午前0時、w:tは000になります。
        // カレンダーで再現できる0分を使い、mmとmの連結を検証します。単なるmmなら00です。
        using var files = ArrangeDisplayFileSave("日付書式が三つの分記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("000");
    }

    /// <summary>0秒のsssはssとsの組み合わせとなり、保存先の表示が「000」になることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは三つの秒記号で二桁と一桁の秒を続けて表示します()
    {
        // w:dateFormat=sss、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateは午前0時、w:tは000になります。
        // カレンダーで再現できる0秒を使い、ssとsの連結を検証します。単なるssなら00です。
        using var files = ArrangeDisplayFileSave("日付書式が三つの秒記号の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("000");
    }

    /// <summary>日付書式の末尾のFが、そのまま大文字のFとして保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の大文字Fを表示に残します()
    {
        // w:dateFormat=yyyy-MM-dd F、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示は2026-09-03 Fになります。
        // .NETのゼロ小数秒を省略する書式として解釈せず、Fの文字を残します。
        using var files = ArrangeDisplayFileSave("日付書式に大文字Fを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 F");
    }

    /// <summary>日付書式の末尾のKが、時差に変換されず文字Kとして保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の大文字Kを表示に残します()
    {
        // w:dateFormat=yyyy-MM-dd K、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示は2026-09-03 Kになります。
        // .NETの時差表示として解釈せず、Kの文字を残します。
        using var files = ArrangeDisplayFileSave("日付書式に大文字Kを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 K");
    }

    /// <summary>日付書式の末尾のzzzが、時差に変換されず三文字とも保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の三つの小文字zを表示に残します()
    {
        // w:dateFormat=yyyy-MM-dd zzz、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示は2026-09-03 zzzになります。
        // .NETの時差表示として解釈せず、zzzの文字列を残します。
        using var files = ArrangeDisplayFileSave("日付書式に三つの小文字zを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 zzz");
    }

    /// <summary>日付書式の末尾のtが、午前午後の記号に変換されず文字tとして保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の小文字tを表示に残します()
    {
        // w:dateFormat=yyyy-MM-dd t、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示は2026-09-03 tになります。
        // .NETの午前午後名の先頭文字として解釈せず、tの文字を残します。
        using var files = ArrangeDisplayFileSave("日付書式に小文字tを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 t");
    }

    /// <summary>日付書式の末尾のttが、午前午後の記号に変換されず二文字とも保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日付書式の二つの小文字tを表示に残します()
    {
        // w:dateFormat=yyyy-MM-dd tt、w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示は2026-09-03 ttになります。
        // 文書が直接持つttは文字列として残します。am/pmから内部変換したttとは区別します。
        using var files = ArrangeDisplayFileSave("日付書式に二つの小文字tを含む日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027-02-03 tt");
    }

    /// <summary>書式を省略した日本語の欄では、2027年2月3日が「2027/02/03」と保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示形式を省略すると日本語の短い日付形式で表示します()
    {
        // w:dateFormat要素はありません。w:lid=ja-JP、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶと、表示は2026/09/03、保存されるdateFormatはyyyy/MM/ddになります。
        // プロセスの現在のカルチャーではなく、文書の表示言語の短い日付形式を使います。
        using var files = ArrangeDisplayFileSave("表示形式を省略した日本語の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027/02/03");
    }

    /// <summary>書式を省略した英語の欄では、2027年2月3日が「2/3/2027」と保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示形式を省略すると英語の短い日付形式で表示します()
    {
        // w:dateFormat要素はありません。w:lid=en-US、w:calendar=gregorianです。
        // Wordで2026-09-03を選ぶと、表示は9/3/2026、保存されるdateFormatはM/d/yyyyになります。
        // 表示形式の省略時に日本語の既定形式へ固定していないことを確認します。
        using var files = ArrangeDisplayFileSave("表示形式を省略した英語の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2/3/2027");
    }

    /// <summary>欄の表示言語を省略したとき、表示文字を置くrunの英語指定に従い2月がFebruaryになることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示言語を省略するとrunの言語で月名を表示します()
    {
        // w:lidを省略し、w:dateFormat=MMMM、内容runのw:rPr/w:langをen-USにしています。
        // 文書既定のw:docDefaults内の言語はja-JPであり、直接指定との優先順位を区別できます。
        // Wordで2026-09-03を選ぶとfullDateが更新され、表示はSeptemberになります。
        using var files = ArrangeDisplayFileSave("表示言語を省略しrunに英語を指定した日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("February");
    }

    /// <summary>欄とrunの言語を省略したとき、文字スタイルの英語指定に従い2月がFebruaryになることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示言語を省略すると文字スタイルの言語で月名を表示します()
    {
        // w:lidとrunのw:langを省略し、w:dateFormat=MMMMとしています。
        // 内容runのw:rStyleが参照する文字スタイルEnglishDateのw:langはen-US、文書既定はja-JPです。
        // Wordで2026-09-03を選ぶとfullDateが更新され、文字スタイルの言語でSeptemberと表示されます。
        using var files = ArrangeDisplayFileSave("表示言語を省略し文字スタイルに英語を指定した日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("February");
    }

    /// <summary>欄、run、文字スタイルに言語がないとき、文書の既定言語に従い2月がFebruaryになることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示言語を省略すると文書既定の言語で月名を表示します()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");

            // w:lid、runと文字スタイルの言語指定を省略し、w:dateFormat=MMMMとしています。
            // styles.xmlのw:docDefaults/w:rPrDefault/w:rPr/w:langにen-USを指定しています。
            // WordではSeptemberを表示します。実行環境をja-JPにしても文書の英語指定に従うことを確認します。
            using var files = ArrangeDisplayFileSave("表示言語を省略し文書既定に英語を指定した日付選択Content Control.docx");
            files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
            files.SaveAndCloseInput();

            ReadSavedDisplayText(files.OutputPath).Should().Be("February");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    /// <summary>暦の指定がなくても、西暦の書式を指定した欄に「2027/02/03」が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは暦を省略しても西暦の年月日を表示します()
    {
        // w:calendarだけを省略し、w:dateFormat=yyyy/MM/dd、w:lid=ja-JPとしています。
        // Wordで2026-09-03を選ぶとw:calendar=gregorianが補われ、表示は2026/09/03になります。
        // 暦を明示しなくても、西暦の年月日表示を更新できることを確認します。
        using var files = ArrangeDisplayFileSave("暦を省略した日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027/02/03");
    }

    /// <summary>日本の暦を指定した欄でも、西暦の年月日書式には「2027/02/03」が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは日本の暦を指定しても西暦の書式で年月日を表示します()
    {
        // w:calendar=japan、w:dateFormat=yyyy/MM/dd、w:lid=ja-JPとしています。
        // WordのカレンダーUIは令和8年9月ですが、9月3日を選び保存したw:tは2026/09/03です。
        // 暦の指定だけを根拠に表示年を和暦へ変換せず、西暦書式の意味を保ちます。
        using var files = ArrangeDisplayFileSave("日本の暦で西暦書式を指定した日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2027/02/03");
    }

    /// <summary>表示形式の属性が空文字でも、英語の短い日付形式「2/3/2027」が保存されることを確認します。</summary>
    [Fact]
    public void SelectedDateTimeプロパティは表示形式が空文字なら表示言語の短い日付形式を使います()
    {
        // w:dateFormat要素とw:val属性を残し、値だけ空文字にしています。w:lid=en-USです。
        // Wordで2026-09-03を選ぶとw:dateFormat=M/d/yyyyが補われ、表示は9/3/2026になります。
        // .NETの空書式による日時全体の表示ではなく、言語の短い日付形式で表示します。
        using var files = ArrangeDisplayFileSave("表示形式が空文字の英語の日付選択Content Control.docx");
        files.Input.DatePickers.Single().SelectedDateTime = DefaultDisplayDate;
        files.SaveAndCloseInput();

        ReadSavedDisplayText(files.OutputPath).Should().Be("2/3/2027");
    }

    /// <summary>保存済み文書から、日付欄が表示する文字列を読み取ります。</summary>
    /// <param name="outputPath">日付欄を更新して保存した文書のパス。</param>
    /// <returns>保存されたWord文書の本文の表示文字列。</returns>
    static string ReadSavedDisplayText(string outputPath)
    {
        using var saved = WordprocessingDocument.Open(outputPath, false);
        return saved.RequiredDocument.Descendants<Wordprocessing.Text>().Single().Text;
    }

    /// <summary>表示書式を検証する入力文書と、保存して開き直すための一時ファイルを用意します。</summary>
    /// <param name="fileName">対象の書式を指定した文書名。既定の書式はyyyy/MM/ddです。</param>
    /// <returns>入力文書と保存先を所有する準備結果。</returns>
    static TestDocument.FileSave ArrangeDisplayFileSave(string fileName = DefaultDatePickerFileName) =>
        TestDocument.ArrangeFixtureFileSave(fileName, validate: true);

    /// <summary>検証付きで、既定の日付選択欄か指定された条件の固定文書のコピーを開きます。</summary>
    /// <param name="document">呼び出し側で確認する日付選択欄の文書。</param>
    /// <param name="sourcePath">既定文書と異なる条件の固定文書のパス。</param>
    /// <returns>文書を閉じてからコピーを削除するための所有者。</returns>
    static IDisposable ArrangeDatePicker(out Document document, string? sourcePath = null) =>
        TestDocument.ArrangeOpenedCopy(sourcePath ?? DefaultDatePickerPath, out document, validate: true);
}
