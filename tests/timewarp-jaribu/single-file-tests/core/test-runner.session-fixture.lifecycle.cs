#region Purpose
// Session-fixture create, share, and skip behavior across one class or a host session.
#endregion

namespace TestRunner_;

public partial class SessionFixture_Given_
{
  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SingleClass_Should_CreateOnceAndDispose()
  {
    CountingSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesSessionFixtureA>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(2);
      CountingSessionFixture.CreateCount.ShouldBe(1);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
      CountingSessionFixture.BodyUses.ShouldBe(2);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.BeginTestSession))]
  public static async Task MultiClassSharedSession_Should_CreateOnce()
  {
    CountingSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sinkASessionFixtureCollectingSink = new();
      SessionFixtureCollectingSink sinkBSessionFixtureCollectingSink = new();

      TestRunner.BeginTestSession();
      try
      {
        TestRunStats statsATestRunStats = await TestRunner.RunTestsAsync<UsesSessionFixtureA>(sinkASessionFixtureCollectingSink);
        TestRunStats statsBTestRunStats = await TestRunner.RunTestsAsync<UsesSessionFixtureB>(sinkBSessionFixtureCollectingSink);
        statsATestRunStats.Success.ShouldBeTrue();
        statsBTestRunStats.Success.ShouldBeTrue();
        CountingSessionFixture.CreateCount.ShouldBe(1);
        CountingSessionFixture.DisposeCount.ShouldBe(0);
      }
      finally
      {
        await TestRunner.EndTestSessionAsync();
      }

      CountingSessionFixture.CreateCount.ShouldBe(1);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
      CountingSessionFixture.BodyUses.ShouldBe(3);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SeparateRunTestsAsync_Should_CreatePerCall()
  {
    CountingSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sink1SessionFixtureCollectingSink = new();
      SessionFixtureCollectingSink sink2SessionFixtureCollectingSink = new();

      TestRunStats stats1TestRunStats = await TestRunner.RunTestsAsync<UsesSessionFixtureA>(sink1SessionFixtureCollectingSink);
      TestRunStats stats2TestRunStats = await TestRunner.RunTestsAsync<UsesSessionFixtureA>(sink2SessionFixtureCollectingSink);

      stats1TestRunStats.Success.ShouldBeTrue();
      stats2TestRunStats.Success.ShouldBeTrue();
      CountingSessionFixture.CreateCount.ShouldBe(2);
      CountingSessionFixture.DisposeCount.ShouldBe(2);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task NeverGetAsync_Should_NotCreate()
  {
    CountingSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<NeverGetsSessionFixture>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      CountingSessionFixture.CreateCount.ShouldBe(0);
      CountingSessionFixture.DisposeCount.ShouldBe(0);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task AllSkip_Should_NotCreate()
  {
    CountingSessionFixture.Reset();
    AllSkipSessionFixtureUser.SetupOnceCount = 0;
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<AllSkipSessionFixtureUser>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.SkippedCount.ShouldBe(2);
      CountingSessionFixture.CreateCount.ShouldBe(0);
      CountingSessionFixture.DisposeCount.ShouldBe(0);
      AllSkipSessionFixtureUser.SetupOnceCount.ShouldBe(0);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
      AllSkipSessionFixtureUser.SetupOnceCount = 0;
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SecondType_Should_BeIndependent()
  {
    CountingSessionFixture.Reset();
    OtherSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    TestRunner.RegisterSessionFixture<OtherSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesTwoSessionFixtures>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      CountingSessionFixture.CreateCount.ShouldBe(1);
      OtherSessionFixture.CreateCount.ShouldBe(1);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
      OtherSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
      OtherSessionFixture.Reset();
    }
  }
}
