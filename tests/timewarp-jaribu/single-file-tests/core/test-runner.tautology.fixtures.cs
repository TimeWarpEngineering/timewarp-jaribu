namespace Tautology_;

#region Purpose
// Production subjects the detector runs under coverage and prove mode.
#endregion

public class Explicit_Given_
{
  [Proves(typeof(TautologyFixture.TautologySubject), nameof(TautologyFixture.TautologySubject.Add))]
  public static async Task Add_Should_ReturnTheSum()
  {
    TautologyFixture.TautologySubject.Add(2, 3).ShouldBe(5);
    await Task.CompletedTask;
  }
}

public class Inferred_Given_
{
  public static async Task Add_Should_ImplyTheDirectCall()
  {
    TautologyFixture.TautologySubject.Add(2, 3).ShouldBe(5);
    await Task.CompletedTask;
  }
}

public class TrailingGetter_Given_
{
  public static async Task Add_Should_IgnoreTheGetter()
  {
    int sum = TautologyFixture.TautologySubject.Add(2, 3);
    TautologyFixture.Reading reading = new() { Value = sum };
    reading.Value.ShouldBe(5);
    await Task.CompletedTask;
  }
}

public class Generic_Given_
{
  public static async Task Sum_Should_AddTheValues()
  {
    TautologyFixture.TautologySubject.Sum([1, 2]).ShouldBe(3);
    await Task.CompletedTask;
  }
}

public class Property_Given_
{
  [Proves(typeof(TautologyFixture.Reading), nameof(TautologyFixture.Reading.Value))]
  public static async Task Value_Should_RoundTrip()
  {
    TautologyFixture.Reading reading = new() { Value = 4 };
    reading.Value.ShouldBe(4);
    await Task.CompletedTask;
  }
}

public class ClosedGeneric_Given_
{
  [Proves(typeof(TautologyFixture.Slot<int>), nameof(TautologyFixture.Slot<int>.Item))]
  public static async Task Item_Should_RoundTrip()
  {
    TautologyFixture.Slot<int> slot = new() { Item = 4 };
    slot.Item.ShouldBe(4);
    await Task.CompletedTask;
  }
}

public class Unknown_Given_
{
  [Proves(typeof(TautologyFixture.TautologySubject), "MissingMember")]
  public static async Task Add_Should_StillPass()
  {
    TautologyFixture.TautologySubject.Add(1, 1).ShouldBe(2);
    await Task.CompletedTask;
  }
}

public class Nested_Given_
{
  public static async Task Scale_Should_RunAfterTheInnerRunner()
  {
    await RunTestsAsync<Constant_Given_>(new TautologyCollectingSink());
    TautologyFixture.TautologySubject.Scale(1).ShouldBe(1);
    await Task.CompletedTask;
  }
}

public class Discarded_Given_
{
  [Proves(typeof(TautologyFixture.TautologySubject), nameof(TautologyFixture.TautologySubject.Add))]
  public static async Task Add_Should_DiscardTheResult()
  {
    try
    {
      _ = TautologyFixture.TautologySubject.Add(2, 3);
    }
    catch (ProbeBrokenException probeBrokenException)
    {
      _ = probeBrokenException.Token;
    }

    true.ShouldBeTrue();
    await Task.CompletedTask;
  }
}

public class Using_Given_
{
  public static async Task Parse_Should_ReturnTheText()
  {
    using TautologyFixture.Parser parser = new();
    parser.Parse("x").ShouldBe("x");
    await Task.CompletedTask;
  }
}

public class FinallyReset_Given_
{
  public static async Task Add_Should_ReturnTheSum()
  {
    try
    {
      TautologyFixture.TautologySubject.Add(2, 3).ShouldBe(5);
    }
    finally
    {
      TautologyFixture.TautologySubject.Reset();
    }

    await Task.CompletedTask;
  }
}

public class BracketReset_Given_
{
  public static async Task Add_Should_ReturnTheSum()
  {
    TautologyFixture.TautologySubject.Note();
    try
    {
      TautologyFixture.TautologySubject.Add(2, 3).ShouldBe(5);
    }
    finally
    {
      TautologyFixture.TautologySubject.Note();
    }

    await Task.CompletedTask;
  }
}

public class Timeout_Given_
{
  [Timeout(5_000)]
  public static async Task Idle_Should_CoverNothing()
  {
    await Task.CompletedTask;
  }
}

public class Constant_Given_
{
  public static async Task Value_Should_EqualTheSameLiteral()
  {
    1.ShouldBe(1);
    await Task.CompletedTask;
  }
}

public class Known_Given_
{
  [KnownTautology("compile-only smoke")]
  public static async Task Smoke_Should_StayListed()
  {
    await Task.CompletedTask;
  }
}

public class Rank_Given_
{
  [Proves(typeof(TautologyFixture.TautologySubject), nameof(TautologyFixture.TautologySubject.Add))]
  public static async Task Keep_Should_ReturnTheSum()
  {
    TautologyFixture.TautologySubject.Add(2, 3).ShouldBe(5);
    await Task.CompletedTask;
  }

  [Proves(typeof(TautologyFixture.TautologySubject), nameof(TautologyFixture.TautologySubject.Add))]
  public static async Task Discard_Should_IgnoreTheThrow()
  {
    try
    {
      _ = TautologyFixture.TautologySubject.Add(2, 3);
    }
    catch (ProbeBrokenException probeBrokenException)
    {
      _ = probeBrokenException.Token;
    }

    true.ShouldBeTrue();
    await Task.CompletedTask;
  }
}
