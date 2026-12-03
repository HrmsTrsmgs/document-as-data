using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 文書と項目の名前が、型付きラッパーの生成名へ反映されることを検証します。
/// </summary>
public sealed partial class DocumentWrapperGeneratorのテスト
{
    /// <summary>
    /// 先頭が小文字のファイル名から文書型名を生成するテンプレート。
    /// </summary>
    const string キャメルケースIdentifierDocumentFilePath =
        @"TestData\コード生成\salesReport.docx";
    /// <summary>
    /// 先頭が小文字の差し込みフィールド名を持つ文書。
    /// </summary>
    const string キャメルケースMergeFieldDocumentFilePath =
        @"TestData\コード生成\customerData.docx";
    /// <summary>
    /// 小文字から始まる Tag を持つ文字列項目のテンプレート。
    /// </summary>
    const string キャメルケースTextContentControlDocumentFilePath =
        @"TestData\コード生成\customerForm.docx";
    /// <summary>
    /// 小文字から始まる Tag を持つチェックボックスの文書。
    /// </summary>
    const string キャメルケースCheckBoxDocumentFilePath =
        @"TestData\コード生成\acceptanceForm.docx";
    /// <summary>
    /// 小文字から始まる Tag を持つ日付選択項目の文書。
    /// </summary>
    const string キャメルケースDatePickerDocumentFilePath =
        @"TestData\コード生成\deliveryForm.docx";

    /// <summary>
    /// salesReport.docx から SalesReportDocument 型をコンパイルできることを確認します。
    /// </summary>
    [Fact]
    public void キャメルケース文書ファイル名はPascalCaseのDocument型名へ変換します()
    {
        GeneratedCodeInspection.CompileTemplate(
                キャメルケースIdentifierDocumentFilePath)
            .DefinedTypes
            .Select(it => it.Name)
            .Should().Contain("SalesReportDocument");
    }

    /// <summary>
    /// キャメルケースの差し込みフィールドを CustomerName プロパティとして公開することを確認します。
    /// </summary>
    [Fact]
    public void キャメルケースMERGEFIELD名はPascalCaseのプロパティ名へ変換します()
    {
        GeneratedCodeInspection.CompileTemplate(
                キャメルケースMergeFieldDocumentFilePath)
            .GeneratedType("CustomerDataDocument")
            .GetProperty("CustomerName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 文字列項目のキャメルケースの Tag を PascalCase のプロパティから参照できることを確認します。
    /// </summary>
    [Fact]
    public void キャメルケース文字列ContentControlのTagはPascalCaseのプロパティ名へ変換します()
    {
        GeneratedCodeInspection.CompileTemplate(
                キャメルケースTextContentControlDocumentFilePath)
            .GeneratedType("CustomerFormDocument")
            .GetProperty("CustomerName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// チェックボックスの Tag から TermsAccepted プロパティが生成されることを確認します。
    /// </summary>
    [Fact]
    public void キャメルケースCheckBoxのTagはPascalCaseのプロパティ名へ変換します()
    {
        GeneratedCodeInspection.CompileTemplate(
                キャメルケースCheckBoxDocumentFilePath)
            .GeneratedType("AcceptanceFormDocument")
            .GetProperty("TermsAccepted")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 日付選択項目のキャメルケースの Tag を PascalCase のプロパティで表すことを確認します。
    /// </summary>
    [Fact]
    public void キャメルケースDatePickerのTagはPascalCaseのプロパティ名へ変換します()
    {
        GeneratedCodeInspection.CompileTemplate(
                キャメルケースDatePickerDocumentFilePath)
            .GeneratedType("DeliveryFormDocument")
            .GetProperty("DeliveryDate")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 辞書で顧客名の生成プロパティ名を変更するための固定文書。
    /// </summary>
    const string CustomerDataDocumentFilePath =
        @"TestData\コード生成\customerData.docx";

    /// <summary>
    /// 文書名と文書内の項目に同じ元名を使う固定文書。
    /// </summary>
    const string SharedNameDocumentFilePath =
        @"TestData\コード生成\顧客.docx";

    /// <summary>
    /// 元名から自動変換される名前より、辞書に指定した生成名が優先されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは自動名前変換より優先されます()
    {
        GeneratedCodeInspection.CompileTemplate(
                CustomerDataDocumentFilePath,
                options =>
                    options.NameMappings["customerName"] = "ClientName")
            .GeneratedType("CustomerDataDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 名前変換辞書をまとめて代入しても、指定した名前のプロパティが生成されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは辞書を代入して設定できます()
    {
        GeneratedCodeInspection.CompileTemplate(
                CustomerDataDocumentFilePath,
                options =>
                    options.NameMappings =
                        new()
                        {
                            ["customerName"] = "ClientName"
                        })
            .GeneratedType("CustomerDataDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 同じ辞書キーを文書名と項目名に使うと、種類を指定せず両方の生成名を変更できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは対象種類を指定せず同じ元名へ適用されます()
    {
        var assembly =
            GeneratedCodeInspection.CompileTemplate(
                SharedNameDocumentFilePath,
                options => options.NameMappings["顧客"] = "Customer");

        var generatedType = assembly.GeneratedType("CustomerDocument");

        generatedType.GetProperty("Customer").Should().NotBeNull();
    }

    /// <summary>
    /// 文字列 Content Control の Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは文字列ContentControlのTagへ適用されます()
    {
        GeneratedCodeInspection.CompileTemplate(
                TextContentControlDocumentFilePath,
                options =>
                    options.NameMappings["CustomerName"] = "ClientName")
            .GeneratedType("文字列ContentControlDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// チェックボックスの Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsはCheckBoxのTagへ適用されます()
    {
        GeneratedCodeInspection.CompileTemplate(
                CheckBoxDocumentFilePath,
                options =>
                    options.NameMappings["Agreement"] = "Consent")
            .GeneratedType("チェック済みCheckBoxDocument")
            .GetProperty("Consent")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 日付選択項目の Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsはDatePickerのTagへ適用されます()
    {
        GeneratedCodeInspection.CompileTemplate(
                DatePickerDocumentFilePath,
                options =>
                    options.NameMappings["DeliveryDate"] = "DueDate")
            .GeneratedType("日付選択ContentControlDocument")
            .GetProperty("DueDate")
            .Should().NotBeNull();
    }
}
