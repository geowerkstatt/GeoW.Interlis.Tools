using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Geowerkstatt.Interlis.Compiler.AST;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;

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
/// The diagnostics of a tree are reported in source order, once the whole tree is visited. A diagnostic covers the
/// written tokens its construct names, never the whole definition around them: a clause the
/// other version lacks from its first keyword to its end (<c>LINE ATTRIBUTES Name</c>, <c>CONSTRAINTS name: …</c> of a
/// domain, <c>UNIQUE (BASKET)</c>, a constraint's <c>Name :</c>), a keyword (<c>DATE</c>) or operator (<c>+</c>) on its
/// own, and a form the other version restricts as a whole (<c>WITHOUT OVERLAPS</c> without its tolerance,
/// <c>BAG OF</c> with its type, the expression after <c>:=</c>, a function name with its empty parentheses).
/// </para>
/// <para>
/// The 14 keywords new in INTERLIS 2.4 (<c>MULTISURFACE</c>, <c>CONTEXT</c>, …) never reach this check in a 2.3 file:
/// the reader turns them into names (<see cref="InterlisReader.RunLexer"/>), so the parser
/// reports their constructs as syntax errors. The syntax differences that need resolved names (<c>BAG OF</c> a domain,
/// <c>CONSTRAINTS OF</c> a view) are left to the type checker.
/// </para>
/// </summary>
internal sealed class SyntaxVersionChecker(ILoggerFactory loggerFactory, InterlisLanguage language) : Interlis24ParserBaseVisitor<object?>, IParseTreeListener
{
    private readonly ILogger logger = loggerFactory.CreateLogger<SyntaxVersionChecker>();

    /// <summary>The tree visited last, which a later outermost tree may contain (see <see cref="VisitChildren"/>).</summary>
    private IParseTree? checkedTree;

    /// <summary>
    /// The diagnostics found in the tree being visited, reported in source order once it is visited completely: a
    /// node is checked before its children, but some constructs start after a construct of a child (the operator of
    /// <c>a * b =&gt; c</c> after the <c>*</c> of its left operand).
    /// </summary>
    private readonly List<(IToken Start, string Construct, RangePosition Range)> diagnostics = [];

    /// <summary>
    /// <c>DATE</c>, <c>TIMEOFDAY</c> and <c>DATETIME</c> are types only in INTERLIS 2.4 (DateTimeType, RefHB 2.4 3.8.7-3).
    /// The BaseType of RefHB 2.3 has no date type (RefHB 2.3 2.8-13), and <c>DATE</c> is only a reserved word kept from
    /// INTERLIS 1 (RefHB 2.3 2.2.7-2); the other two are names in a 2.3 file and never get here.
    /// </summary>
    public override object? VisitDateTimeType(Interlis24Parser.DateTimeTypeContext context)
    {
        if (!language.DateTimeTypes && context.kind is { TokenIndex: >= 0 } kind)
        {
            ReportUnavailable(kind.Text, kind, kind);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// A domain may end in <c>CONSTRAINTS Name: Logical-Expression, …</c> only in INTERLIS 2.4 (DomainDef, RefHB 2.4 3.8-10);
    /// the DomainDef of RefHB 2.3 ends with the type (RefHB 2.3 2.8-10).
    /// </summary>
    public override object? VisitDomainTypeDef(Interlis24Parser.DomainTypeDefContext context)
    {
        if (!language.DomainConstraints && IsPresent(context.CONSTRAINTS()))
        {
            var constraints = context.domainConstraint();
            ReportUnavailable("CONSTRAINTS in a domain definition", context.CONSTRAINTS().Symbol, constraints.Length > 0 ? StopOf(constraints[^1]) : null);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// <c>WITHOUT OVERLAPS</c> may stand without a tolerance only in INTERLIS 2.4 (IntersectionDef, RefHB 2.4 3.8.12.2-32:
    /// <c>[ '&gt;' Dec ]</c>); RefHB 2.3 requires <c>'&gt;' Dec</c> (RefHB 2.3 2.8.12.2-24).
    /// <c>LINE ATTRIBUTES Structure-Name</c> exists only in INTERLIS 2.3 (LineAttrDef, RefHB 2.3 2.8.12.2-27); RefHB 2.4
    /// removed line attributes (RefHB 2.4 1.2-23).
    /// </summary>
    public override object? VisitLineType(Interlis24Parser.LineTypeContext context)
    {
        if (!language.OverlapsWithoutTolerance && IsPresent(context.WITHOUT()) && IsPresent(context.OVERLAPS()) && context.GREATER() is null)
        {
            ReportUnavailable("WITHOUT OVERLAPS without a tolerance", context.WITHOUT().Symbol, context.OVERLAPS().Symbol);
        }

        if (!language.LineAttributes && IsPresent(context.LINE()) && IsPresent(context.ATTRIBUTES()))
        {
            ReportUnavailable("LINE ATTRIBUTES", context.LINE().Symbol, context.lineAttributes?.Stop ?? context.ATTRIBUTES().Symbol);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// <c>BAG OF</c> and <c>LIST OF</c> take any attribute type only in INTERLIS 2.4 (AttrTypeDef, RefHB 2.4 3.6.1-11:
    /// <c>'OF' AttrType</c>); RefHB 2.3 allows only a structure (<c>'OF' RestrictedStructureRef</c>, RefHB 2.3 2.6.1-11).
    /// Only a written type or reference is certainly no structure here; a name may denote a domain or a structure, which
    /// the type checker tells apart once it is resolved.
    /// </summary>
    public override object? VisitAttrTypeDef(Interlis24Parser.AttrTypeDefContext context)
    {
        var collection = context.BAG() ?? context.LIST();
        if (!language.BagOfAnyType && IsPresent(collection) && IsPresent(context.OF()) && context.attrType() is { } attrType && (attrType.type() is not null || attrType.referenceAttr() is not null))
        {
            ReportUnavailable($"{collection.GetText()} OF a type other than a structure", collection.Symbol, StopOf(attrType));
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// The values after <c>:=</c> of an attribute are expressions only in INTERLIS 2.4 (AttributeDef, RefHB 2.4 3.6.1-3);
    /// RefHB 2.3 allows only factors (RefHB 2.3 2.6.1-3; Factor 2.13-26).
    /// </summary>
    public override object? VisitAttributeDef(Interlis24Parser.AttributeDefContext context)
    {
        foreach (var value in context.expression())
        {
            CheckAttributeDefault(value);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// The value after <c>:=</c> of a derived view attribute is an expression only in INTERLIS 2.4 (ViewAttributes,
    /// RefHB 2.4 3.15-6); RefHB 2.3 allows only a factor (RefHB 2.3 2.15-41; Factor 2.13-26).
    /// </summary>
    public override object? VisitDerivedViewAttribute(Interlis24Parser.DerivedViewAttributeContext context)
    {
        CheckAttributeDefault(context.expression());
        return VisitChildren(context);
    }

    private void CheckAttributeDefault(Interlis24Parser.ExpressionContext? value)
    {
        if (!language.ExpressionsAsAttributeDefaults && value is not null and not Interlis24Parser.FactorExpressionContext && value.Start.TokenIndex >= 0)
        {
            ReportUnavailable("An expression other than a factor after ':='", value.Start, StopOf(value));
        }
    }

    /// <summary>
    /// A constraint may be named only in INTERLIS 2.4 (<c>[ Constraint-Name ':' ]</c>, RefHB 2.4 3.12-32);
    /// RefHB 2.3 2.12-27 has no name.
    /// </summary>
    public override object? VisitMandatoryConstraint(Interlis24Parser.MandatoryConstraintContext context)
    {
        CheckConstraintName(context, context.name);
        return VisitChildren(context);
    }

    /// <summary>Like <see cref="VisitMandatoryConstraint"/>: RefHB 2.4 3.12-33 vs RefHB 2.3 2.12-28.</summary>
    public override object? VisitPlausibilityConstraint(Interlis24Parser.PlausibilityConstraintContext context)
    {
        CheckConstraintName(context, context.name);
        return VisitChildren(context);
    }

    /// <summary>Like <see cref="VisitMandatoryConstraint"/>: RefHB 2.4 3.12-34 vs RefHB 2.3 2.12-29.</summary>
    public override object? VisitExistenceConstraint(Interlis24Parser.ExistenceConstraintContext context)
    {
        CheckConstraintName(context, context.name);
        return VisitChildren(context);
    }

    /// <summary>
    /// <c>UNIQUE (BASKET)</c> exists only in INTERLIS 2.4 (UniquenessConstraint, RefHB 2.4 3.12-35), and so does a
    /// constraint name; RefHB 2.3 2.12-30 has neither.
    /// </summary>
    public override object? VisitUniquenessConstraint(Interlis24Parser.UniquenessConstraintContext context)
    {
        CheckBasket(context, context.UNIQUE(), "UNIQUE (BASKET)");
        CheckConstraintName(context, context.name);
        return VisitChildren(context);
    }

    /// <summary>
    /// <c>SET CONSTRAINT (BASKET)</c> exists only in INTERLIS 2.4 (SetConstraint, RefHB 2.4 3.12-39), and so does a
    /// constraint name; RefHB 2.3 2.12-34 has neither.
    /// </summary>
    public override object? VisitSetConstraint(Interlis24Parser.SetConstraintContext context)
    {
        CheckBasket(context, context.SET(), "SET CONSTRAINT (BASKET)");
        CheckConstraintName(context, context.name);
        return VisitChildren(context);
    }

    private void CheckConstraintName(ParserRuleContext context, IToken? name)
    {
        if (!language.ConstraintNames && name is { TokenIndex: >= 0 })
        {
            ReportUnavailable("A constraint name", name, NextToken(context, name));
        }
    }

    private void CheckBasket(ParserRuleContext context, ITerminalNode? keyword, string construct)
    {
        var basket = context.GetToken(Interlis24Lexer.BASKET, 0);
        if (!language.BasketConstraints && IsPresent(keyword) && IsPresent(basket))
        {
            ReportUnavailable(construct, keyword.Symbol, NextToken(context, basket.Symbol) ?? basket.Symbol);
        }
    }

    /// <summary>
    /// The arithmetic operators and the implication exist only in INTERLIS 2.4 (RefHB 2.4 3.13-3 to 3.13-5). RefHB 2.3
    /// expressions combine terms with <c>OR</c> (Term, 2.13-4) and <c>AND</c> (Term1, 2.13-5) only, and an expression is
    /// a single term (2.13-3). The <c>*</c> and <c>/</c> of unit definitions are no expressions and allowed in both.
    /// </summary>
    public override object? VisitBinaryExpression(Interlis24Parser.BinaryExpressionContext context)
    {
        if (!language.ArithmeticAndImplicationOperators && context.binOp is { TokenIndex: >= 0 } binOp)
        {
            if (binOp.Type is Interlis24Lexer.PLUS or Interlis24Lexer.HYPHEN or Interlis24Lexer.ASTERISK or Interlis24Lexer.SLASH or Interlis24Lexer.FAT_ARROW)
            {
                ReportUnavailable($"The operator '{binOp.Text}'", binOp, binOp);
            }
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// A function may be defined with an empty argument list only in INTERLIS 2.4 (FunctionDef, RefHB 2.4 3.14-10);
    /// RefHB 2.3 requires at least one argument (RefHB 2.3 2.14-16).
    /// </summary>
    public override object? VisitFunctionDef(Interlis24Parser.FunctionDefContext context)
    {
        if (!language.FunctionsWithoutArguments && context.name is { TokenIndex: >= 0 } name && EmptyParentheses(context) is { } close)
        {
            ReportUnavailable("A function definition without arguments", name, close);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// A function may be called with an empty argument list only in INTERLIS 2.4 (FunctionCall, RefHB 2.4 3.13-31);
    /// RefHB 2.3 requires at least one argument (RefHB 2.3 2.13-32).
    /// </summary>
    public override object? VisitFunctionCall(Interlis24Parser.FunctionCallContext context)
    {
        if (!language.FunctionsWithoutArguments && context.definitionRef() is { Start.TokenIndex: >= 0 } function && EmptyParentheses(context) is { } close)
        {
            ReportUnavailable("A function call without arguments", function.Start, close);
        }

        return VisitChildren(context);
    }

    /// <summary>
    /// The closing parenthesis of the argument list of <paramref name="context"/> if the list is written and empty:
    /// <c>(</c> directly followed by <c>)</c>, with nothing in between, not even tokens error recovery skipped.
    /// </summary>
    private static IToken? EmptyParentheses(ParserRuleContext context)
    {
        var open = context.GetToken(Interlis24Lexer.L_PAREN, 0);
        var close = context.GetToken(Interlis24Lexer.R_PAREN, 0);
        return IsPresent(open) && IsPresent(close) && context.children.IndexOf(close) == context.children.IndexOf(open) + 1 ? close.Symbol : null;
    }

    private void ReportUnavailable(string construct, IToken start, IToken? stop)
    {
        diagnostics.Add((start, construct, start.ToRange(stop)));
    }

    /// <summary>The last token of <paramref name="context"/>, or <see langword="null"/> if error recovery left it without one.</summary>
    private static IToken? StopOf(ParserRuleContext context) => context.Stop is { } stop && stop.TokenIndex >= context.Start.TokenIndex ? stop : null;

    /// <summary>The token of the child of <paramref name="context"/> that follows <paramref name="token"/>, if that child is a matched token.</summary>
    private static IToken? NextToken(ParserRuleContext context, IToken token)
    {
        var index = context.children.IndexOf(context.children.OfType<ITerminalNode>().FirstOrDefault(child => child.Symbol == token));
        return index >= 0 && index + 1 < context.ChildCount && context.GetChild(index + 1) is ITerminalNode next && IsPresent(next) ? next.Symbol : null;
    }

    /// <summary>Whether <paramref name="terminal"/> was matched in the input, rather than missing or conjured up by error recovery.</summary>
    private static bool IsPresent([NotNullWhen(true)] ITerminalNode? terminal) => terminal is not null and not IErrorNode && terminal.Symbol.TokenIndex >= 0;

    /// <summary>
    /// Visits the children of <paramref name="node"/> except the tree visited last. A left-recursive rule parsed as the
    /// outermost rule (an <c>expression</c> fragment such as <c>1 + 2 - 3</c>) exits once per operator, and each time
    /// the tree that exited before becomes the first child of the next one; it has been checked already.
    /// </summary>
    public override object? VisitChildren(IRuleNode node)
    {
        for (var i = 0; i < node.ChildCount; i++)
        {
            var child = node.GetChild(i);
            if (!ReferenceEquals(child, checkedTree))
            {
                child.Accept(this);
            }
        }

        return DefaultResult;
    }

    /// <summary>Visits the tree of the rule the reader parses once it is complete: the outermost rule, which has no parent.</summary>
    void IParseTreeListener.ExitEveryRule(ParserRuleContext ctx)
    {
        if (ctx.Parent is null)
        {
            Visit(ctx);
            checkedTree = ctx;

            foreach (var (_, construct, range) in diagnostics.OrderBy(diagnostic => diagnostic.Start.TokenIndex))
            {
                logger.LogError("{Construct} is not available in {Language} at {Range}.", construct, language.DisplayName, range);
            }

            diagnostics.Clear();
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
