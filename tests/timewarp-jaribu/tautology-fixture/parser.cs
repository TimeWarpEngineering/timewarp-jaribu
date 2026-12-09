namespace TautologyFixture;

#region Purpose
// Disposable production subject. A trailing using must not become the implied claim.
// Parse has more callees than Dispose, so the smallest subtree alone would pick Dispose.
#endregion

#region Design
// Dispose only writes the field, so it stays callee-free. Copy is a callee of Parse,
// which makes Parse the larger subtree.
#endregion

public sealed class Parser : IDisposable
{
  private bool IsDisposed;

  public bool Disposed => IsDisposed;

  public string Parse(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    ObjectDisposedException.ThrowIf(Disposed, this);
    return Copy(text);
  }

  public void Dispose()
  {
    IsDisposed = true;
  }

  private static string Copy(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    return text;
  }
}
