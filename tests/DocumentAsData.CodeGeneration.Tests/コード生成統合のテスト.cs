using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 固定文書から生成したソースのコンパイル、生成先の名前空間、生成結果の再現性を検証します。
/// </summary>
public sealed partial class DocumentWrapperGeneratorのテスト
{
    /// <summary>
    /// 名前付き項目を持たない文書に対する型生成を確認する固定テンプレート。
    /// </summary>
    const string IntegratedDocumentFilePath = @"TestData\コード生成\統合.docx";

    /// <summary>
    /// 固定の Word 文書から得たソースをまとめてコンパイルし、生成アセンブリを取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 基本的なWord文書からコンパイルできるソースを生成します()
    {
        GeneratedSourceCompiler.Compile(
                DocumentWrapperGenerator.GenerateSources(
                    IntegratedDocumentFilePath))
            .Should().NotBeNull();
    }

    /// <summary>同じ明細にある4種類の項目を、利用側コードから一緒に参照できます。</summary>
    [Fact]
    public void 同じWord文書の4種類の明細項目を利用側コードと一緒にコンパイルできます()
    {
        var sources = DocumentWrapperGenerator.GenerateSources(@"TestData\コード生成\repeatingKinds.docx");
        var consumer = ArrangeFor同じWord文書の4種類の明細項目を利用側コードと一緒にコンパイルできます();

        GeneratedSourceCompiler.Compile([.. sources, consumer])
            .GetType("Consumer").Should().NotBeNull();
    }

    /// <summary>生成された明細の四種類の項目に型付きでアクセスする利用側コードを用意します。</summary>
    /// <returns>生成ソースと共にコンパイルする C# ソース。</returns>
    static string ArrangeFor同じWord文書の4種類の明細項目を利用側コードと一緒にコンパイルできます() =>
        """
        using System;
        using System.Linq;
        using Generated;

        public static class Consumer
        {
            public static (string Name, string Code, bool Agreement, DateTimeOffset DeliveryDate)
                ReadFirst(RepeatingKindsDocument document)
            {
                var item = document.Items.First();
                return (item.ItemName, item.Code, item.Agreement, item.DeliveryDate);
            }
        }
        """;

    /// <summary>
    /// 名前空間を指定したとき、その名前空間にすべての生成型が収まることを確かめます。
    /// </summary>
    [Fact]
    public void 指定した名前空間へすべての型を生成します()
    {
        var generatedTypes =
            GeneratedSourceCompiler.Compile(
                    DocumentWrapperGenerator.GenerateSources(
                        IntegratedDocumentFilePath,
                        options => options.Namespace = "Generated.Custom"))
                .DefinedTypes
                .ToArray();

        generatedTypes
            .Should().NotBeEmpty();

        generatedTypes
            .Should().OnlyContain(it => it.Namespace == "Generated.Custom");
    }

    /// <summary>
    /// 同じテンプレートと設定で生成を繰り返しても、返るソースの内容と並びが一致することを確かめます。
    /// </summary>
    [Fact]
    public void 同じWord文書と設定から同じ生成結果を返します()
    {
        DocumentWrapperGenerator.GenerateSources(IntegratedDocumentFilePath)
            .Should().Equal(DocumentWrapperGenerator.GenerateSources(
                IntegratedDocumentFilePath));
    }

    /// <summary>
    /// 有効なテンプレートに対する診断にエラーが含まれないことを確かめます。
    /// </summary>
    [Fact]
    public void 正常なWord文書ではエラー診断を返しません()
    {
        DocumentWrapperGenerator.GenerateDiagnostics(IntegratedDocumentFilePath)
            .Should().BeEmpty();
    }
}
