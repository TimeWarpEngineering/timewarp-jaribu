namespace TimeWarp.Jaribu.Instrument;

#region Purpose
// Build-time instrumenter. Every eligible method starts with TautologyProbe.Enter.
#endregion

#region Design
// Constructors are skipped. The CLR requires a base constructor call first, and
// a static constructor that throws would break type load.
// Probe types are skipped so Enter cannot recurse.
// A second run sees InstrumentedAssemblyAttribute and leaves the assembly alone.

// The rewritten assembly has no symbols. Deleting the stale PDB would make
// CopyFilesToOutputDirectory fail with MSB3030, so the marker tells the
// targets to skip that copy.
// tail. is illegal inside the try this wrap adds.
// init-only setters are void modreq(IsExternalInit). The modifier is not a value.
// A branch that targeted the ret must store too. Otherwise `a || b`
// leaves the bool on the stack and leave rejects the method.
#endregion

internal static class Instrumenter
{
  private static readonly string[] SkippedTypes =
  [
    "TautologyProbe",
    "ProbeBrokenException",
    "InstrumentedAssemblyAttribute",
    "TautologyException"
  ];

  public static void Main(string[] args)
  {
    ArgumentNullException.ThrowIfNull(args);
    if (args.Length != 2)
    {
      throw new ArgumentException("Usage: timewarp-jaribu-instrument <assembly> <probeAssembly>");
    }

    Rewrite(args[0], args[1]);
  }

  private static void Rewrite(string assemblyPath, string probePath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
    ArgumentException.ThrowIfNullOrWhiteSpace(probePath);
    using AssemblyDefinition assemblyDefinition = Read(assemblyPath);
    if (HasMarker(assemblyDefinition))
    {
      return;
    }

    bool sameAssembly = string.Equals(
      Path.GetFullPath(assemblyPath),
      Path.GetFullPath(probePath),
      StringComparison.OrdinalIgnoreCase);
    MethodReference enterMethodReference = ImportMethod(assemblyDefinition, probePath, sameAssembly, "Enter");
    MethodReference leaveMethodReference = ImportMethod(assemblyDefinition, probePath, sameAssembly, "Leave");
    AddMarker(assemblyDefinition, probePath, sameAssembly);

    foreach (ModuleDefinition moduleDefinition in assemblyDefinition.Modules)
    {
      foreach (TypeDefinition typeDefinition in AllTypes(moduleDefinition.Types))
      {
        if (SkipType(typeDefinition))
        {
          continue;
        }

        foreach (MethodDefinition methodDefinition in typeDefinition.Methods)
        {
          if (SkipMethod(methodDefinition))
          {
            continue;
          }

          Insert(methodDefinition, enterMethodReference, leaveMethodReference, Token(assemblyDefinition, methodDefinition));
        }
      }
    }

    bool symbols = assemblyDefinition.MainModule.HasSymbols;
    string? directory = Path.GetDirectoryName(assemblyPath);
    if (string.IsNullOrEmpty(directory))
    {
      throw new InvalidOperationException($"'{assemblyPath}' has no directory.");
    }

    string tempDirectory = Path.Combine(directory, "jaribu-instrument-temp");
    Directory.CreateDirectory(tempDirectory);
    string tempPath = Path.Combine(tempDirectory, Path.GetFileName(assemblyPath));
    assemblyDefinition.Write(tempPath, new WriterParameters
    {
      WriteSymbols = symbols,
      SymbolWriterProvider = symbols ? new DefaultSymbolWriterProvider() : null
    });
    File.Move(tempPath, assemblyPath, overwrite: true);
    string tempPdb = Path.ChangeExtension(tempPath, ".pdb");
    string pdb = Path.ChangeExtension(assemblyPath, ".pdb");
    string marker = Path.Combine(directory, "jaribu-dropped-symbols");
    if (symbols && File.Exists(tempPdb))
    {
      File.Move(tempPdb, pdb, overwrite: true);
      if (File.Exists(marker))
      {
        File.Delete(marker);
      }
    }
    else if (File.Exists(pdb))
    {
      File.Delete(pdb);
      File.WriteAllText(marker, "symbols dropped");
    }
    else if (File.Exists(marker))
    {
      File.Delete(marker);
    }

    Directory.Delete(tempDirectory, recursive: true);
  }

  private static AssemblyDefinition Read(string path)
  {
    try
    {
      return AssemblyDefinition.ReadAssembly(path, new ReaderParameters
      {
        InMemory = true,
        ReadSymbols = true,
        SymbolReaderProvider = new DefaultSymbolReaderProvider(throwIfNoSymbol: false)
      });
    }
    catch (Exception exception) when (exception is BadImageFormatException
      or InvalidOperationException
      or IOException
      or ArgumentException
      or NotSupportedException)
    {
      return AssemblyDefinition.ReadAssembly(path, new ReaderParameters
      {
        InMemory = true,
        ReadSymbols = false
      });
    }
  }

  private static bool HasMarker(AssemblyDefinition assemblyDefinition)
  {
    return assemblyDefinition.CustomAttributes.Any(customAttribute =>
      customAttribute.AttributeType.Name == "InstrumentedAssemblyAttribute");
  }

  private static MethodReference ImportMethod(
    AssemblyDefinition assemblyDefinition,
    string probePath,
    bool sameAssembly,
    string name)
  {
    ModuleDefinition moduleDefinition = assemblyDefinition.MainModule;
    if (sameAssembly)
    {
      TypeDefinition localTypeDefinition = FindType(moduleDefinition, "TimeWarp.Jaribu.TautologyProbe");
      return localTypeDefinition.Methods.Single(candidateMethodDefinition => candidateMethodDefinition.Name == name && candidateMethodDefinition.Parameters.Count == (name == "Enter" ? 1 : 0));
    }

    using AssemblyDefinition probeAssemblyDefinition = AssemblyDefinition.ReadAssembly(probePath);
    TypeDefinition typeDefinition = FindType(probeAssemblyDefinition.MainModule, "TimeWarp.Jaribu.TautologyProbe");
    MethodDefinition methodDefinition = typeDefinition.Methods.Single(candidateMethodDefinition =>
      candidateMethodDefinition.Name == name && candidateMethodDefinition.Parameters.Count == (name == "Enter" ? 1 : 0));
    return moduleDefinition.ImportReference(methodDefinition);
  }

  private static void AddMarker(AssemblyDefinition assemblyDefinition, string probePath, bool sameAssembly)
  {
    MethodReference methodReference;
    if (sameAssembly)
    {
      TypeDefinition typeDefinition = FindType(assemblyDefinition.MainModule, "TimeWarp.Jaribu.InstrumentedAssemblyAttribute");
      methodReference = typeDefinition.Methods.Single(candidateMethodDefinition => candidateMethodDefinition.IsConstructor && candidateMethodDefinition.Parameters.Count == 0);
    }
    else
    {
      using AssemblyDefinition probeAssemblyDefinition = AssemblyDefinition.ReadAssembly(probePath);
      TypeDefinition typeDefinition = FindType(probeAssemblyDefinition.MainModule, "TimeWarp.Jaribu.InstrumentedAssemblyAttribute");
      MethodDefinition methodDefinition = typeDefinition.Methods.Single(candidateMethodDefinition => candidateMethodDefinition.IsConstructor && candidateMethodDefinition.Parameters.Count == 0);
      methodReference = assemblyDefinition.MainModule.ImportReference(methodDefinition);
    }

    assemblyDefinition.CustomAttributes.Add(new CustomAttribute(methodReference));
  }

  private static TypeDefinition FindType(ModuleDefinition moduleDefinition, string fullName)
  {
    foreach (TypeDefinition typeDefinition in AllTypes(moduleDefinition.Types))
    {
      if (typeDefinition.FullName == fullName)
      {
        return typeDefinition;
      }
    }

    throw new InvalidOperationException($"'{fullName}' was not found in '{moduleDefinition.Name}'.");
  }

  private static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
  {
    foreach (TypeDefinition typeDefinition in types)
    {
      yield return typeDefinition;
      foreach (TypeDefinition nestedTypeDefinition in AllTypes(typeDefinition.NestedTypes))
      {
        yield return nestedTypeDefinition;
      }
    }
  }

  private static bool SkipType(TypeDefinition typeDefinition)
  {
    for (TypeDefinition? currentTypeDefinition = typeDefinition; currentTypeDefinition is not null; currentTypeDefinition = currentTypeDefinition.DeclaringType)
    {
      if (currentTypeDefinition.Name.Contains('<', StringComparison.Ordinal))
      {
        return true;
      }

      if (HasCompilerGenerated(currentTypeDefinition))
      {
        return true;
      }
    }

    TypeDefinition rootTypeDefinition = typeDefinition;
    while (rootTypeDefinition.DeclaringType is not null)
    {
      rootTypeDefinition = rootTypeDefinition.DeclaringType;
    }

    return rootTypeDefinition.Namespace == "TimeWarp.Jaribu" &&
      SkippedTypes.Contains(rootTypeDefinition.Name, StringComparer.Ordinal);
  }

  private static bool SkipMethod(MethodDefinition methodDefinition)
  {
    if (!methodDefinition.HasBody || methodDefinition.IsConstructor || methodDefinition.Body.Instructions.Count == 0)
    {
      return true;
    }

    if (methodDefinition.Name.Contains('<', StringComparison.Ordinal))
    {
      return true;
    }

    if (!HasCompilerGenerated(methodDefinition))
    {
      return false;
    }

    return !IsAccessor(methodDefinition.Name);
  }

  private static void StripTailCalls(MethodBody methodBody)
  {
    ILProcessor iLProcessor = methodBody.GetILProcessor();
    foreach (Instruction instruction in methodBody.Instructions.ToList())
    {
      if (instruction.OpCode == OpCodes.Tail)
      {
        iLProcessor.Remove(instruction);
      }
    }
  }

  private static void RetargetReturns(MethodBody methodBody, Dictionary<Instruction, Instruction> stores)
  {
    foreach (Instruction instruction in methodBody.Instructions)
    {
      if (instruction.Operand is Instruction targetInstruction && stores.TryGetValue(targetInstruction, out Instruction? storeInstruction))
      {
        instruction.Operand = storeInstruction;
      }
      else if (instruction.Operand is Instruction[] targets)
      {
        for (int index = 0; index < targets.Length; index++)
        {
          if (stores.TryGetValue(targets[index], out Instruction? switchedInstruction))
          {
            targets[index] = switchedInstruction;
          }
        }
      }
    }
  }

  private static bool ReturnsValue(MethodDefinition methodDefinition)
  {
    TypeReference typeReference = methodDefinition.ReturnType;
    while (typeReference is IModifierType modifierType)
    {
      typeReference = modifierType.ElementType;
    }

    if (typeReference.MetadataType == MetadataType.Void || typeReference.FullName == "System.Void")
    {
      return false;
    }

    return typeReference != methodDefinition.Module.TypeSystem.Void;
  }

  private static bool IsAccessor(string name)
  {
    return name.StartsWith("get_", StringComparison.Ordinal)
      || name.StartsWith("set_", StringComparison.Ordinal)
      || name.StartsWith("add_", StringComparison.Ordinal)
      || name.StartsWith("remove_", StringComparison.Ordinal);
  }

  private static bool HasCompilerGenerated(ICustomAttributeProvider customAttributeProvider)
  {
    return customAttributeProvider.CustomAttributes.Any(customAttribute =>
      customAttribute.AttributeType.Name == "CompilerGeneratedAttribute");
  }

  private static string Token(AssemblyDefinition assemblyDefinition, MethodDefinition methodDefinition)
  {
    string assemblyName = assemblyDefinition.Name.Name;
    string typeName = methodDefinition.DeclaringType.FullName.Replace('/', '+');
    string parameters = string.Join(
      ',',
      methodDefinition.Parameters.Select(parameterDefinition => parameterDefinition.ParameterType.FullName.Replace('/', '+')));
    return assemblyName + "|" + typeName + "." + methodDefinition.Name + "(" + parameters + ")";
  }

  private static void Insert(MethodDefinition methodDefinition, MethodReference enterMethodReference, MethodReference leaveMethodReference, string token)
  {
    MethodBody methodBody = methodDefinition.Body;
    methodBody.SimplifyMacros();
    StripTailCalls(methodBody);
    ILProcessor iLProcessor = methodBody.GetILProcessor();
    Instruction originalFirstInstruction = methodBody.Instructions[0];
    Instruction loadInstruction = iLProcessor.Create(OpCodes.Ldstr, token);
    Instruction callEnterInstruction = iLProcessor.Create(OpCodes.Call, enterMethodReference);
    iLProcessor.InsertBefore(originalFirstInstruction, loadInstruction);
    iLProcessor.InsertBefore(originalFirstInstruction, callEnterInstruction);

    Instruction callLeaveInstruction = iLProcessor.Create(OpCodes.Call, leaveMethodReference);
    Instruction endFinallyInstruction = iLProcessor.Create(OpCodes.Endfinally);
    foreach (ExceptionHandler exceptionHandler in methodBody.ExceptionHandlers)
    {
      exceptionHandler.TryEnd ??= callLeaveInstruction;
      exceptionHandler.HandlerEnd ??= callLeaveInstruction;
    }

    List<Instruction> returns = [];
    foreach (Instruction instruction in methodBody.Instructions)
    {
      if (instruction.OpCode == OpCodes.Ret)
      {
        returns.Add(instruction);
      }
    }

    bool returnsValue = returns.Count > 0 && ReturnsValue(methodDefinition);
    Instruction? returnPointInstruction = null;
    if (returns.Count > 0)
    {
      if (returnsValue)
      {
        VariableDefinition variableDefinition = new(methodDefinition.ReturnType);
        methodBody.Variables.Add(variableDefinition);
        methodBody.InitLocals = true;
        returnPointInstruction = iLProcessor.Create(OpCodes.Ldloc, variableDefinition);
        Dictionary<Instruction, Instruction> stores = [];
        foreach (Instruction instruction in returns)
        {
          Instruction storeInstruction = iLProcessor.Create(OpCodes.Stloc, variableDefinition);
          iLProcessor.InsertBefore(instruction, storeInstruction);
          stores.Add(instruction, storeInstruction);
          instruction.OpCode = OpCodes.Leave;
          instruction.Operand = returnPointInstruction;
        }

        RetargetReturns(methodBody, stores);
      }
      else
      {
        returnPointInstruction = iLProcessor.Create(OpCodes.Ret);
        foreach (Instruction instruction in returns)
        {
          instruction.OpCode = OpCodes.Leave;
          instruction.Operand = returnPointInstruction;
        }
      }
    }

    iLProcessor.Append(callLeaveInstruction);
    iLProcessor.Append(endFinallyInstruction);
    if (returnPointInstruction is not null)
    {
      iLProcessor.Append(returnPointInstruction);
      if (returnsValue)
      {
        iLProcessor.Append(iLProcessor.Create(OpCodes.Ret));
      }
    }

    methodBody.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
    {
      TryStart = loadInstruction,
      TryEnd = callLeaveInstruction,
      HandlerStart = callLeaveInstruction,
      HandlerEnd = returnPointInstruction
    });
    if (methodBody.MaxStackSize < 1)
    {
      methodBody.MaxStackSize = 1;
    }

    methodBody.OptimizeMacros();
  }
}
