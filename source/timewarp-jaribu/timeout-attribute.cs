namespace TimeWarp.Jaribu;

#region Purpose
// Declares a positive millisecond budget for a test method or for a class's hooks.
#endregion

#region Design
// Zero and negative values are rejected here so Task.Delay and the timer
// constructor never see them. A method attribute limits that test body.
// A class attribute limits Setup, CleanUp, SetupOnce, CleanUpOnce, and
// session fixture creation while that class runs. The class value does not
// limit test bodies; those use their own method attribute.
// When the class has no attribute, TestRunner.DefaultHookTimeout is the hook budget.
#endregion

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class TimeoutAttribute : Attribute
{
  public int Milliseconds { get; }

  public TimeoutAttribute(int milliseconds)
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(milliseconds);
    Milliseconds = milliseconds;
  }
}
