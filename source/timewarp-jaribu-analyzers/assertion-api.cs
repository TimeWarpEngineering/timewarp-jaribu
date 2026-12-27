namespace TimeWarp.Jaribu.Analyzers;

#region Purpose
// Decides whether an invocation is an assertion from the method it binds to.
#endregion

#region Design
// The containing type decides, not the method name. Shouldly (any type in the Shouldly namespace)
// and Assert-style types (name ends in Assert: xUnit, NUnit, MSTest) are assertion APIs.
// Jaribu ships no assertion types. A production method named Should... is a production call.
// IsAssertion treats an unresolved call as an assertion only when every
// candidate belongs to an assertion API. A production overload makes the call ambiguous.
#endregion

internal readonly struct AssertionApi
{
  private readonly SemanticModel SemanticModel;
  private readonly CancellationToken cancellationToken;

  public AssertionApi(SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    this.SemanticModel = semanticModel;
    this.cancellationToken = cancellationToken;
  }

  public bool IsAssertion(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);
    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return IsAssertionType(methodSymbol.ContainingType);
    }

    if (symbolInfo.CandidateSymbols.IsDefaultOrEmpty)
    {
      return false;
    }

    foreach (ISymbol symbol in symbolInfo.CandidateSymbols)
    {
      if (symbol is not IMethodSymbol candidateMethodSymbol || !IsAssertionType(candidateMethodSymbol.ContainingType))
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsAssertionType(INamedTypeSymbol? namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.Name.EndsWith("Assert", StringComparison.Ordinal))
      {
        return true;
      }
    }

    INamespaceSymbol? namespaceSymbol = namedTypeSymbol?.ContainingNamespace;
    while (namespaceSymbol is { ContainingNamespace.IsGlobalNamespace: false })
    {
      namespaceSymbol = namespaceSymbol.ContainingNamespace;
    }

    return namespaceSymbol is { IsGlobalNamespace: false, Name: "Shouldly" };
  }
}
