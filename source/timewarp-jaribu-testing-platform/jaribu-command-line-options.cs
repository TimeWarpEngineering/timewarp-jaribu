namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// MTP command-line options for Jaribu selection filters and run policy:
// --filter-tag, --exclude-tag, --filter-class, --filter-method, --strict-signatures, --allow-empty.
#endregion

#region Design
// Implements ICommandLineOptionsProvider (extends IExtension) with its own uid.
// The framework extension keeps TimeWarp.Jaribu. Sharing that uid trips MTP's
// duplicate-extension check. --filter-class and --filter-method use
// ArgumentArity.ExactlyOne. --filter-tag and --exclude-tag use
// ArgumentArity.OneOrMore, so a repeated flag or several arguments are one list.
// A comma inside one argument stays part of that tag. Comma lists are the
// environment shape, not the CLI shape.
// The two policy flags use ArgumentArity.Zero. None are hidden.
// ValidateOptionArgumentsAsync rejects an empty tag argument and rejects
// an argument on a flag. Read at execute time via
// ServiceProviderExtensions.GetCommandLineOptions.
#endregion

internal sealed class JaribuCommandLineOptionsProvider : ICommandLineOptionsProvider
{
  public const string FilterTagOption = "filter-tag";

  public const string ExcludeTagOption = "exclude-tag";

  public const string FilterClassOption = "filter-class";

  public const string FilterMethodOption = "filter-method";

  public const string StrictSignaturesOption = "strict-signatures";

  public const string AllowEmptyOption = "allow-empty";

  public string Uid => "TimeWarp.Jaribu.CommandLine";
  public string Version => ExtensionVersion.Current;
  public string DisplayName => "TimeWarp.Jaribu Command Line";
  public string Description => "Jaribu selection filters and run policy";

  public Task<bool> IsEnabledAsync() => Task.FromResult(true);

  public IReadOnlyCollection<CommandLineOption> GetCommandLineOptions()
  {
    return
    [
      new CommandLineOption(
        FilterTagOption,
        "Run tests that carry any of these Jaribu tags (case-insensitive). Repeat the option or pass several arguments. A class or method whose tags exist and none match is omitted. CLI wins over JARIBU_FILTER_TAG. A blank variable is ignored.",
        ArgumentArity.OneOrMore,
        isHidden: false),
      new CommandLineOption(
        ExcludeTagOption,
        "Omit tests that carry any of these Jaribu tags (case-insensitive), after --filter-tag. Repeat the option or pass several arguments. CLI wins over JARIBU_EXCLUDE_TAG. A blank variable is ignored.",
        ArgumentArity.OneOrMore,
        isHidden: false),
      new CommandLineOption(
        FilterClassOption,
        "Run only test classes whose FullName contains this substring (ordinal ignore-case).",
        ArgumentArity.ExactlyOne,
        isHidden: false),
      new CommandLineOption(
        FilterMethodOption,
        "Run only test methods whose name contains this substring (ordinal ignore-case).",
        ArgumentArity.ExactlyOne,
        isHidden: false),
      new CommandLineOption(
        StrictSignaturesOption,
        "Fail instead of warning about near-miss test signatures, tests declared on base classes, or CleanUpOnce without SetupOnce.",
        ArgumentArity.Zero,
        isHidden: false),
      new CommandLineOption(
        AllowEmptyOption,
        "Allow a class with no discoverable tests to succeed.",
        ArgumentArity.Zero,
        isHidden: false)
    ];
  }

  public Task<ValidationResult> ValidateOptionArgumentsAsync(CommandLineOption commandOption, string[] arguments)
  {
    ArgumentNullException.ThrowIfNull(commandOption);
    ArgumentNullException.ThrowIfNull(arguments);

    if (commandOption.Name is StrictSignaturesOption
      or AllowEmptyOption)
    {
      if (arguments.Length == 0)
      {
        return ValidationResult.ValidTask;
      }

      return ValidationResult.InvalidTask(
        $"Option '--{commandOption.Name}' does not take an argument.");
    }

    if (arguments.Length == 0 || Array.Exists(arguments, string.IsNullOrWhiteSpace))
    {
      return ValidationResult.InvalidTask(
        $"Option '--{commandOption.Name}' requires a non-empty argument.");
    }

    return ValidationResult.ValidTask;
  }

  public Task<ValidationResult> ValidateCommandLineOptionsAsync(ICommandLineOptions commandLineOptions)
  {
    return ValidationResult.ValidTask;
  }
}
