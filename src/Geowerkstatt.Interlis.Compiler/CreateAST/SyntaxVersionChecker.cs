using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Microsoft.Extensions.Logging;

namespace Geowerkstatt.Interlis.Compiler.CreateAST;

/// <summary>
/// The syntax version check: one grammar serves INTERLIS 2.3 and 2.4, so this pass over the
/// parse tree reports every construct the grammar accepts but the file's <see cref="InterlisLanguage"/> does not have,
/// as an error <c>{Construct} is not available in INTERLIS {Version}</c>. It reads only the flags of the
/// language, never a version number, and reports nothing else: the AST is still built completely afterwards, so a
/// file with a construct of the wrong version keeps compiling and every other error is still reported.
/// <para>
/// It runs on the parse tree, not on the AST, because some syntax is no longer visible in the AST. The reader
/// attaches it to the parser as a parse listener (<see cref="InterlisReader.ReadRule{TResult}"/>): as soon as the rule
/// the reader was asked to parse is complete (a whole file or a fragment), the tree of that rule is visited, before
/// the AST visitor sees it. The tree may come from error recovery, so every token and label is checked for presence.
/// </para>
/// <para>
/// A diagnostic covers the tokens of the construct: from its first keyword to the end of what the keywords introduce
/// (e.g. <c>LINE ATTRIBUTES Name</c>).
/// </para>
/// </summary>
internal sealed class SyntaxVersionChecker(ILoggerFactory loggerFactory, InterlisLanguage language) : Interlis24ParserBaseVisitor<object?>, IParseTreeListener
{
    private readonly ILogger logger = loggerFactory.CreateLogger<SyntaxVersionChecker>();

    /// <summary>
    /// <c>LINE ATTRIBUTES Structure-Name</c> exists only in INTERLIS 2.3 (LineAttrDef, RefHB 2.3 2.8.12.2-27); RefHB 2.4
    /// removed line attributes (RefHB 2.4 1.2-23).
    /// </summary>
    public override object? VisitLineType(Interlis24Parser.LineTypeContext context)
    {
        if (!language.LineAttributes && IsPresent(context.LINE()) && IsPresent(context.ATTRIBUTES()))
        {
            ReportUnavailable("LINE ATTRIBUTES", context.LINE().Symbol, context.lineAttributes?.Stop ?? context.ATTRIBUTES().Symbol);
        }

        return VisitChildren(context);
    }

    private void ReportUnavailable(string construct, IToken start, IToken? stop)
    {
        logger.LogError("{Construct} is not available in {Language} at {Range}.", construct, language.DisplayName, start.ToRange(stop));
    }

    /// <summary>Whether <paramref name="terminal"/> was matched in the input, rather than missing or conjured up by error recovery.</summary>
    private static bool IsPresent(ITerminalNode? terminal) => terminal is not null and not IErrorNode && terminal.Symbol.TokenIndex >= 0;

    /// <summary>Visits the tree of the rule the reader parses once it is complete: the outermost rule, which has no parent.</summary>
    void IParseTreeListener.ExitEveryRule(ParserRuleContext ctx)
    {
        if (ctx.Parent is null)
        {
            Visit(ctx);
        }
    }

    void IParseTreeListener.EnterEveryRule(ParserRuleContext ctx)
    {
    }

    void IParseTreeListener.VisitTerminal(ITerminalNode node)
    {
    }

    void IParseTreeListener.VisitErrorNode(IErrorNode node)
    {
    }
}
