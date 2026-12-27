namespace TimeWarp.Jaribu.Analyzers;

#region Purpose
// Compile-time tautology checks: empty body, no assertion, self-comparison, assigned literal.
#endregion

#region Design
// Names that are assertions only on Assert. Anywhere else they hide a test with no assertion.
// A literal inside if, foreach, or a lambda did not necessarily run.
// Only the statement's own assignment is remembered. Nested writes forget.
#endregion

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TautologyAnalyzer : DiagnosticAnalyzer
{
  public const string EmptyId = "JARIBU1001";

  public const string NoAssertionId = "JARIBU1002";

  public const string SelfComparisonId = "JARIBU1003";

  public const string AssignedLiteralId = "JARIBU1004";

  private const string HelpLink =
    "https://github.com/TimeWarpEngineering/timewarp-jaribu/blob/master/documentation/tautology.md";

  private static readonly DiagnosticDescriptor EmptyRuleDiagnosticDescriptor = Rule(
    EmptyId,
    "Test body is empty",
    "Test '{0}' has an empty body");

  private static readonly DiagnosticDescriptor NoAssertionRuleDiagnosticDescriptor = Rule(
    NoAssertionId,
    "Test reaches no assertion",
    "Test '{0}' reaches no assertion");

  private static readonly DiagnosticDescriptor SelfComparisonRuleDiagnosticDescriptor = Rule(
    SelfComparisonId,
    "Test compares a value with itself",
    "Test compares '{0}' with itself");

  private static readonly DiagnosticDescriptor AssignedLiteralRuleDiagnosticDescriptor = Rule(
    AssignedLiteralId,
    "Test asserts a literal it just assigned",
    "Test asserts {0}, which was just assigned");

  private static readonly ImmutableHashSet<string> NonAssertions = ImmutableHashSet.Create(
    StringComparer.Ordinal,
    "CompletedTask",
    "FromResult",
    "FromException",
    "Delay",
    "Yield",
    "Write",
    "WriteLine",
    "GetAwaiter",
    "GetResult",
    "ConfigureAwait");

  private static readonly ImmutableHashSet<string> NotProof = ImmutableHashSet.Create(
    StringComparer.Ordinal,
    "Contains",
    "Empty",
    "Single",
    "True",
    "Null");

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    [EmptyRuleDiagnosticDescriptor, NoAssertionRuleDiagnosticDescriptor, SelfComparisonRuleDiagnosticDescriptor, AssignedLiteralRuleDiagnosticDescriptor];

  public override void Initialize(AnalysisContext context)
  {
    if (context is null)
    {
      throw new ArgumentNullException(nameof(context));
    }

    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
  }

  private static void AnalyzeMethod(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext)
  {
    if (syntaxNodeAnalysisContext.Node is not MethodDeclarationSyntax methodDeclarationSyntax || !IsTest(syntaxNodeAnalysisContext, methodDeclarationSyntax))
    {
      return;
    }

    AssertionApi assertionApi = new(syntaxNodeAnalysisContext.SemanticModel, syntaxNodeAnalysisContext.CancellationToken);

    if (methodDeclarationSyntax.Body is null)
    {
      if (methodDeclarationSyntax.ExpressionBody is not null &&
          !HasAssertion(methodDeclarationSyntax.ExpressionBody, assertionApi) &&
          !HasProductionCall(methodDeclarationSyntax.ExpressionBody, assertionApi) &&
          !HasObjectCreation(methodDeclarationSyntax.ExpressionBody))
      {
        syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(
          NoAssertionRuleDiagnosticDescriptor,
          methodDeclarationSyntax.Identifier.GetLocation(),
          methodDeclarationSyntax.Identifier.Text));
      }

      return;
    }

    if (IsEmpty(methodDeclarationSyntax.Body))
    {
      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(EmptyRuleDiagnosticDescriptor, methodDeclarationSyntax.Identifier.GetLocation(), methodDeclarationSyntax.Identifier.Text));
      return;
    }

    if (!HasAssertion(methodDeclarationSyntax.Body, assertionApi) &&
        !HasProductionCall(methodDeclarationSyntax.Body, assertionApi) &&
        !HasObjectCreation(methodDeclarationSyntax.Body))
    {
      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(NoAssertionRuleDiagnosticDescriptor, methodDeclarationSyntax.Identifier.GetLocation(), methodDeclarationSyntax.Identifier.Text));
    }

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in methodDeclarationSyntax.Body.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
      if (TrySelfComparison(invocationExpressionSyntax, assertionApi, out string symbol))
      {
        syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(SelfComparisonRuleDiagnosticDescriptor, invocationExpressionSyntax.GetLocation(), symbol));
      }
    }

    ReportAssignedLiterals(syntaxNodeAnalysisContext, methodDeclarationSyntax, assertionApi);
  }

  private static void ReportAssignedLiterals(
    SyntaxNodeAnalysisContext syntaxNodeAnalysisContext,
    MethodDeclarationSyntax methodDeclarationSyntax,
    AssertionApi assertionApi)
  {
    if (methodDeclarationSyntax.Body is null)
    {
      return;
    }

    List<AssignedLiteral> assigned = [];
    foreach (StatementSyntax statementSyntax in methodDeclarationSyntax.Body.Statements)
    {
      if (ClearsLiterals(statementSyntax, assertionApi))
      {
        assigned.Clear();
        continue;
      }

      foreach (InvocationExpressionSyntax invocationExpressionSyntax in statementSyntax.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
      {
        if (TryAssignedLiteral(invocationExpressionSyntax, assigned, assertionApi, out string literal))
        {
          syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(AssignedLiteralRuleDiagnosticDescriptor, invocationExpressionSyntax.GetLocation(), literal));
        }
      }

      RememberLiterals(statementSyntax, assigned);
    }
  }

  private static void RememberLiterals(StatementSyntax statementSyntax, List<AssignedLiteral> assigned)
  {
    if (statementSyntax is LocalDeclarationStatementSyntax localDeclarationStatementSyntax)
    {
      foreach (VariableDeclaratorSyntax variableDeclaratorSyntax in localDeclarationStatementSyntax.Declaration.Variables)
      {
        string name = variableDeclaratorSyntax.Identifier.ValueText;
        Forget(assigned, name);
        if (variableDeclaratorSyntax.Initializer?.Value is LiteralExpressionSyntax literalExpressionSyntax)
        {
          assigned.Add(new AssignedLiteral(name, literalExpressionSyntax.Token.Text));
        }
      }
    }

    foreach (SyntaxNode syntaxNode in statementSyntax.DescendantNodesAndSelf())
    {
      if (syntaxNode is AssignmentExpressionSyntax assignmentExpressionSyntax && assignmentExpressionSyntax.Left is IdentifierNameSyntax targetIdentifierNameSyntax)
      {
        string name = targetIdentifierNameSyntax.Identifier.ValueText;
        Forget(assigned, name);
        if (assignmentExpressionSyntax.Parent == statementSyntax &&
            assignmentExpressionSyntax.Kind() == SyntaxKind.SimpleAssignmentExpression &&
            assignmentExpressionSyntax.Right is LiteralExpressionSyntax literalExpressionSyntax)
        {
          assigned.Add(new AssignedLiteral(name, literalExpressionSyntax.Token.Text));
        }
      }
      else if (syntaxNode is PrefixUnaryExpressionSyntax prefixUnaryExpressionSyntax &&
               prefixUnaryExpressionSyntax.Operand is IdentifierNameSyntax prefixTargetIdentifierNameSyntax &&
               prefixUnaryExpressionSyntax.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression)
      {
        Forget(assigned, prefixTargetIdentifierNameSyntax.Identifier.ValueText);
      }
      else if (syntaxNode is PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax &&
               postfixUnaryExpressionSyntax.Operand is IdentifierNameSyntax postfixTargetIdentifierNameSyntax &&
               postfixUnaryExpressionSyntax.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression)
      {
        Forget(assigned, postfixTargetIdentifierNameSyntax.Identifier.ValueText);
      }
    }
  }

  private static void Forget(List<AssignedLiteral> assigned, string name)
  {
    assigned.RemoveAll(assignedLiteral => assignedLiteral.Name == name);
  }

  private static bool ClearsLiterals(StatementSyntax statementSyntax, AssertionApi assertionApi)
  {
    if (HasProductionCall(statementSyntax, assertionApi) || HasObjectCreation(statementSyntax))
    {
      return true;
    }

    foreach (MemberAccessExpressionSyntax memberAccessExpressionSyntax in statementSyntax.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>())
    {
      if (memberAccessExpressionSyntax.Parent is InvocationExpressionSyntax invocationExpressionSyntax && assertionApi.IsAssertion(invocationExpressionSyntax))
      {
        continue;
      }

      if (NonAssertions.Contains(memberAccessExpressionSyntax.Name.Identifier.ValueText))
      {
        continue;
      }

      return true;
    }

    return false;
  }

  private static bool TryAssignedLiteral(
    InvocationExpressionSyntax invocationExpressionSyntax,
    List<AssignedLiteral> assigned,
    AssertionApi assertionApi,
    out string literalText)
  {
    literalText = string.Empty;
    if (!assertionApi.IsAssertion(invocationExpressionSyntax) ||
        invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax ||
        memberAccessExpressionSyntax.Expression is not IdentifierNameSyntax identifierNameSyntax ||
        invocationExpressionSyntax.ArgumentList.Arguments.Count == 0 ||
        invocationExpressionSyntax.ArgumentList.Arguments[0].Expression is not LiteralExpressionSyntax literalExpressionSyntax)
    {
      return false;
    }

    string name = identifierNameSyntax.Identifier.ValueText;
    foreach (AssignedLiteral assignedLiteral in assigned)
    {
      if (assignedLiteral.Name == name && assignedLiteral.Literal == literalExpressionSyntax.Token.Text)
      {
        literalText = literalExpressionSyntax.Token.Text;
        return true;
      }
    }

    return false;
  }

  private readonly struct AssignedLiteral
  {
    public AssignedLiteral(string name, string literal)
    {
      Name = name;
      Literal = literal;
    }

    public string Name { get; }

    public string Literal { get; }
  }

  private static bool TrySelfComparison(
    InvocationExpressionSyntax invocationExpressionSyntax,
    AssertionApi assertionApi,
    out string symbol)
  {
    symbol = string.Empty;
    if (!assertionApi.IsAssertion(invocationExpressionSyntax) || invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      return false;
    }

    if (memberAccessExpressionSyntax.Expression is IdentifierNameSyntax receiverIdentifierNameSyntax &&
        invocationExpressionSyntax.ArgumentList.Arguments.Count > 0 &&
        invocationExpressionSyntax.ArgumentList.Arguments[0].Expression is IdentifierNameSyntax argumentIdentifierNameSyntax &&
        receiverIdentifierNameSyntax.Identifier.ValueText == argumentIdentifierNameSyntax.Identifier.ValueText)
    {
      symbol = receiverIdentifierNameSyntax.Identifier.ValueText;
      return true;
    }

    if (invocationExpressionSyntax.ArgumentList.Arguments.Count >= 2 &&
        invocationExpressionSyntax.ArgumentList.Arguments[0].Expression is IdentifierNameSyntax leftIdentifierNameSyntax &&
        invocationExpressionSyntax.ArgumentList.Arguments[1].Expression is IdentifierNameSyntax rightIdentifierNameSyntax &&
        leftIdentifierNameSyntax.Identifier.ValueText == rightIdentifierNameSyntax.Identifier.ValueText)
    {
      symbol = leftIdentifierNameSyntax.Identifier.ValueText;
      return true;
    }

    return false;
  }

  private static bool IsTest(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, MethodDeclarationSyntax methodDeclarationSyntax)
  {
    if (methodDeclarationSyntax.Body is null && methodDeclarationSyntax.ExpressionBody is null)
    {
      return false;
    }

    if (syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(methodDeclarationSyntax) is not IMethodSymbol methodSymbol)
    {
      return false;
    }

    if (methodSymbol.DeclaredAccessibility != Accessibility.Public || !methodSymbol.IsStatic || methodSymbol.IsGenericMethod)
    {
      return false;
    }

    if (methodSymbol.ReturnType is not INamedTypeSymbol namedTypeSymbol || namedTypeSymbol.IsGenericType)
    {
      return false;
    }

    if (namedTypeSymbol.Name != "Task" ||
        namedTypeSymbol.ContainingNamespace.ToDisplayString() != "System.Threading.Tasks")
    {
      return false;
    }

    if (methodSymbol.Name is "Setup" or "CleanUp" or "SetupOnce" or "CleanUpOnce")
    {
      return false;
    }

    if (syntaxNodeAnalysisContext.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(
          "build_property.JaribuAnalyzeSelfRegisteringSuitesOnly", out string? suitesOnly) &&
        string.Equals(suitesOnly, "true", StringComparison.OrdinalIgnoreCase) &&
        !methodSymbol.ContainingType.GetMembers().OfType<IMethodSymbol>().Any(memberMethodSymbol =>
          memberMethodSymbol.GetAttributes().Any(attributeData =>
            attributeData.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.ModuleInitializerAttribute")))
    {
      return false;
    }

    return !HasKnownTautology(syntaxNodeAnalysisContext, methodDeclarationSyntax);
  }

  private static bool HasKnownTautology(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, MethodDeclarationSyntax methodDeclarationSyntax)
  {
    foreach (AttributeListSyntax attributeListSyntax in methodDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        if (syntaxNodeAnalysisContext.SemanticModel.GetSymbolInfo(attributeSyntax).Symbol is not IMethodSymbol methodSymbol)
        {
          continue;
        }

        if (methodSymbol.ContainingType is { Name: "KnownTautologyAttribute" } namedTypeSymbol &&
            namedTypeSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Jaribu")
        {
          return true;
        }
      }
    }

    return false;
  }

  private static bool IsEmpty(BlockSyntax blockSyntax)
  {
    foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
    {
      if (statementSyntax is not EmptyStatementSyntax)
      {
        return false;
      }
    }

    return true;
  }

  private static bool HasAssertion(SyntaxNode syntaxNode, AssertionApi assertionApi)
  {
    if (syntaxNode.DescendantNodesAndSelf().OfType<ThrowStatementSyntax>().Any() ||
        syntaxNode.DescendantNodesAndSelf().OfType<ThrowExpressionSyntax>().Any())
    {
      return true;
    }

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in syntaxNode.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
    {
      if (assertionApi.IsAssertion(invocationExpressionSyntax))
      {
        return true;
      }
    }

    return false;
  }

  private static bool HasObjectCreation(SyntaxNode syntaxNode)
  {
    return syntaxNode.DescendantNodesAndSelf().OfType<ObjectCreationExpressionSyntax>().Any() ||
      syntaxNode.DescendantNodesAndSelf().OfType<ImplicitObjectCreationExpressionSyntax>().Any();
  }

  private static bool HasProductionCall(SyntaxNode syntaxNode, AssertionApi assertionApi)
  {
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in syntaxNode.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
    {
      string? name = InvocationName(invocationExpressionSyntax);
      if (name is null)
      {
        return true;
      }

      if (!assertionApi.IsAssertion(invocationExpressionSyntax) && !NonAssertions.Contains(name) && !NotProof.Contains(name))
      {
        return true;
      }
    }

    return false;
  }

  private static string? InvocationName(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    return invocationExpressionSyntax.Expression switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.ValueText,
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText,
      _ => null
    };
  }

  private static DiagnosticDescriptor Rule(string id, string title, string message)
  {
    return new DiagnosticDescriptor(
      id,
      title,
      message,
      "Tautology",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      helpLinkUri: HelpLink);
  }
}
