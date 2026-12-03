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

    /// <summary>固定文書から生成した型をテストで使えるようコンパイルします。</summary>
    /// <param name="templatePath">コードを生成するテンプレート。</param>
    /// <param name="configure">生成名などの設定。</param>
    /// <returns>生成した型を含むアセンブリ。</returns>
    internal static Assembly CompileTemplate(
        string templatePath,
        Action<CodeGenerationOptions>? configure = null) =>
        GeneratedSourceCompiler.Compile(DocumentWrapperGenerator.GenerateSources(templatePath, configure));

    /// <summary>一時パスのファイル名を補正し、指定された項目名の対応を追加します。</summary>
    /// <param name="filePath">ファイル名を自動生成した一時文書のパス。</param>
    /// <param name="documentName">一時ファイル名に代えて使う文書の生成名。</param>
    /// <param name="itemNames">検証する文書上の名前と生成名の組。</param>
    /// <returns>一時パスに対する名前変換の設定。</returns>
    internal static Action<CodeGenerationOptions> ArrangeTemporaryDocumentMappings(
        string filePath, string documentName, params (string Source, string Generated)[] itemNames) =>
        options =>
        {
            options.NameMappings[Path.GetFileNameWithoutExtension(filePath)] = documentName;
            foreach (var (source, generated) in itemNames)
                options.NameMappings[source] = generated;
        };

    /// <summary>テンプレートから生成した型でテスト用の文書を開きます。</summary>
    /// <param name="templatePath">コードを生成するテンプレート。</param>
    /// <param name="typeName">生成された文書型の名前。</param>
    /// <param name="documentPath">開く文書。省略時はテンプレートを開きます。</param>
    /// <param name="configure">生成名などの設定。</param>
    /// <returns>呼び出し側で破棄する文書。</returns>
    internal static Document ArrangeGeneratedDocument(
        string templatePath,
        string typeName,
        string? documentPath = null,
        Action<CodeGenerationOptions>? configure = null) =>
        CompileTemplate(templatePath, configure)
            .GeneratedType(typeName)
            .InvokeStaticMethod<Document>("Open", documentPath ?? templatePath);

    /// <summary>同じアセンブリから、型付き文書と空の文書データを用意します。</summary>
    /// <param name="templatePath">型の生成元であり、実際に開く文書。</param>
    /// <param name="typeName">生成される文書型とデータ型で共通する名前。</param>
    /// <param name="configure">生成名などの設定。</param>
    /// <returns>呼び出し側で破棄する文書と、操作に渡せる空のデータ。</returns>
    internal static GeneratedDocumentWithData ArrangeGeneratedDocumentWithData(
        string templatePath,
        string typeName,
        Action<CodeGenerationOptions>? configure = null)
    {
        var assembly = CompileTemplate(templatePath, configure);
        var document = assembly.GeneratedType(typeName + "Document").InvokeStaticMethod<Document>("Open", templatePath);
        try
        {
            return new(document, assembly.CreateData(typeName + "Data"));
        }
        catch
        {
            document.Dispose();
            throw;
        }
    }

    /// <summary>同じアセンブリから生成された文書と、操作へ渡す文書データを保持します。</summary>
    /// <param name="document">テストで使用するために開いた生成文書。</param>
    /// <param name="data">その文書に対応する生成データ。</param>
    internal sealed class GeneratedDocumentWithData(Document document, dynamic data) : IDisposable
    {
        /// <summary>検証する生成文書または、その基底APIの操作対象。</summary>
        internal Document Document => document;

        /// <summary>生成型固有のプロパティを設定する文書データ。</summary>
        internal dynamic Data => data;

        /// <summary>開いた生成文書を閉じます。</summary>
        public void Dispose() => document.Dispose();
    }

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

    /// <summary>生成型の名前付きメンバーを、テスト対象の型から検索します。</summary>
    /// <param name="self">生成コードをコンパイルした型。</param>
    extension(Type self)
    {
        /// <summary>指定した型から直接公開するインスタンスメソッドを検索します。</summary>
        /// <param name="name">検索するメソッド名。</param>
        /// <returns>指定された名前で生成型が直接公開するインスタンスメソッド。</returns>
        internal IEnumerable<MethodInfo> DeclaredInstanceMethods(string name) =>
            self.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(it => it.Name == name);
    }

    /// <summary>生成型の公開メンバーを動的に呼び出すための入口です。</summary>
    /// <param name="self">通常の Document API も利用できる生成文書。</param>
    extension(Document self)
    {
        /// <summary>生成型固有のプロパティ・メソッドにアクセスします。</summary>
        internal dynamic Generated => self;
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
