namespace TautologyFixture;

#region Purpose
// Production methods the detector covers and breaks. Add calls Scale.
#endregion

#region Design
// Sum takes a closed generic parameter type.
// Reset is called last in a test body; a trailing call is not the implied claim.
// Note is called before and after the other work; that bracketing makes it a reset.
// Reading.Value is an auto-property the detector claims with nameof.
// Slot<T>.Item is an auto-property claimed through typeof(Slot<int>).
#endregion

public static class TautologySubject
{
  public static int Add(int left, int right) => left + Scale(right);

  public static int Scale(int value) => value;

  public static int Sum(IEnumerable<int> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    int total = 0;
    foreach (int value in values)
    {
      total = Add(total, value);
    }

    return total;
  }

  public static void Reset()
  {
  }

  public static void Note()
  {
  }
}

public sealed class Reading
{
  public int Value { get; set; }
}

public sealed class Slot<T>
  where T : struct
{
  public T Item { get; set; }
}
