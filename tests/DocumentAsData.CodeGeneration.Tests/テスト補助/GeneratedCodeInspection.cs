using System.Reflection;
using Marimo.DocumentAsData.CodeGeneration;

namespace Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

/// <summary>
/// コード生成テストで、生成結果を観測するための入口を提供します。
/// </summary>
static class GeneratedCodeInspection
{
    /// <summary>
    /// テスト内で生成コードをコンパイルするときの既定の名前空間です。
    /// </summary>
    internal const string NamespaceName = "Generated";

    /// <summary>
    /// 指定したWord文書から生成されるC#ソースコードを取得します。
    /// </summary>
    /// <param name="filePath">コード生成元のWord文書。</param>
    /// <param name="configure">コード生成設定を変更する処理。</param>
    /// <returns>生成されたC#ソースコード。</returns>
    internal static string[] GenerateSources(
        string filePath,
        Action<CodeGenerationOptions>? configure = null) =>
        DocumentWrapperGenerator.GenerateSources(filePath, configure);

    /// <summary>
    /// 製品コードのコード生成診断APIを呼び出します。
    /// </summary>
    /// <param name="filePath">診断対象のWord文書。</param>
    /// <param name="configure">コード生成設定を変更する処理。</param>
    /// <returns>コード生成前に検出された診断情報。</returns>
    internal static CodeGenerationDiagnostic[] GenerateDiagnostics(
        string filePath,
        Action<CodeGenerationOptions>? configure = null) =>
        DocumentWrapperGenerator.GenerateDiagnostics(filePath, configure);

    /// <summary>
    /// 生成済みソースコードをコンパイルします。
    /// </summary>
    /// <param name="sources">コンパイルするC#ソースコード。</param>
    /// <returns>生成コードをコンパイルしたアセンブリ。</returns>
    internal static Assembly AssemblyFrom(IEnumerable<string> sources) =>
        GeneratedSourceCompiler.Compile(sources);

    /// <summary>固定文書から生成した型をテストで使えるようコンパイルします。</summary>
    /// <param name="templatePath">コードを生成するテンプレート。</param>
    /// <param name="configure">生成名などの設定。</param>
    /// <returns>生成した型を含むアセンブリ。</returns>
    internal static Assembly CompileTemplate(
        string templatePath,
        Action<CodeGenerationOptions>? configure = null) =>
        AssemblyFrom(GenerateSources(templatePath, configure));

    /// <summary>テンプレートから生成した型でテスト用の文書を開きます。</summary>
    /// <param name="templatePath">コードを生成するテンプレート。</param>
    /// <param name="typeName">生成された文書型の名前。</param>
    /// <param name="documentPath">開く文書。省略時はテンプレートを開きます。</param>
    /// <param name="configure">生成名などの設定。</param>
    /// <returns>呼び出し側で破棄する文書。</returns>
    internal static Document OpenGeneratedDocument(
        string templatePath,
        string typeName,
        string? documentPath = null,
        Action<CodeGenerationOptions>? configure = null) =>
        CompileTemplate(templatePath, configure)
            .GeneratedType(typeName)
            .InvokeStaticMethod<Document>("Open", documentPath ?? templatePath);

    /// <summary>
    /// コンパイルした結果から、既定の名前空間に生成された型を取得するための拡張です。
    /// </summary>
    /// <param name="self">生成コードをコンパイルしたアセンブリ。</param>
    extension(Assembly self)
    {
        /// <summary>
        /// コンパイルしたアセンブリから、指定した生成型を取得します。
        /// </summary>
        /// <param name="typeName">既定名前空間を除いた生成型名。</param>
        /// <returns>指定した生成型。</returns>
        /// <exception cref="InvalidOperationException">既定の名前空間に指定した型が存在しない場合。</exception>
        internal Type GeneratedType(string typeName) =>
            self.GetType($"{NamespaceName}.{typeName}")
                ?? throw new InvalidOperationException(typeName);

        /// <summary>生成データ型の空インスタンスを作ります。</summary>
        /// <param name="typeName">既定の名前空間を除いたデータ型名。</param>
        /// <returns>テストに必要な値を設定できる生成データ。</returns>
        internal object CreateData(string typeName) =>
            Activator.CreateInstance(self.GeneratedType(typeName))
                ?? throw new InvalidOperationException(typeName);
    }

    /// <summary>
    /// 生成した型の公開静的メソッドを、コンパイル時に型名を持たないテストから呼び出すための拡張です。
    /// </summary>
    /// <param name="self">テスト対象の生成型。</param>
    extension(Type self)
    {
        /// <summary>
        /// 生成型のpublicなstaticメソッドを呼び出し、指定した型として結果を取得します。
        /// </summary>
        /// <typeparam name="T">呼び出し結果を扱う型。</typeparam>
        /// <param name="methodName">呼び出すメソッド名。</param>
        /// <param name="arguments">メソッドへ渡す引数。</param>
        /// <returns>指定した型として扱う呼び出し結果。</returns>
        /// <exception cref="InvalidOperationException">呼び出しの結果を指定した型として取得できない場合。</exception>
        internal T InvokeStaticMethod<T>(
            string methodName,
            params object?[] arguments) =>
            self.InvokeMember(
                methodName,
                BindingFlags.Public |
                    BindingFlags.Static |
                    BindingFlags.InvokeMethod,
                binder: null,
                target: null,
                arguments) is T result
                    ? result
                    : throw new InvalidOperationException(methodName);
    }
}
