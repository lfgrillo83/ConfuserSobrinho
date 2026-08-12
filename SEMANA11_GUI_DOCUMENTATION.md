# Semana 11: GUI WPF Implementation — Complete Documentation

## 📋 Overview

**ConfuserSobrinho** agora possui uma interface gráfica profissional em WPF para facilitar a obfuscação de assemblies .NET.

**Status**: ✅ Production Ready  
**Build**: 0 errors, 0 warnings  
**Target Framework**: .NET 6.0 Windows Desktop  
**Output**: Standalone `.exe` application

---

## 🏗️ Arquitetura

```
NucleoDarknet.GUI/
├── Views/
│   └── MainWindow.xaml[.cs]
│       - File selection (input/output assemblies)
│       - Protection checkboxes (4 tipos)
│       - Configuration buttons
│       - Progress bar & status
│       - Real-time log viewer
│
├── Dialogs/
│   ├── RenamingConfigDialog.xaml[.cs]
│   │   └─ Strategy selection + per-member toggles
│   ├── ControlFlowConfigDialog.xaml[.cs]
│   │   └─ Technique selection + intensity settings
│   ├── LoopUnrollingConfigDialog.xaml[.cs]
│   │   └─ Unroll factor + loop type selection
│   └── AntiTamperConfigDialog.xaml[.cs]
│       └─ Detection methods + coverage + response
│
├── Services/
│   ├── ObfuscationService.cs
│   │   - Async orchestration via OrquestradorProtecoes
│   │   - Progress tracking (IProgress<int>)
│   │   - Cancellation support (CancellationToken)
│   │   - Error handling & logging
│   └── GUILogger.cs
│       - Implements ILoggerOscurecimento
│       - Real-time log streaming with timestamps
│       - Color-coded log levels
│
├── App.xaml[.cs]
│   └─ Application setup + Material Design theme
│
└── NucleoDarknet.GUI.csproj (Updated)
    - OutputType: WinExe
    - UseWPF: true
    - ProjectReferences: Core, Executor
```

---

## 🎨 User Interface

### **Main Window Features**

1. **Input Assembly Selection**
   - File browser dialog
   - Auto-generates output path
   - Validates file exists before processing

2. **Protection Selection (4 types)**
   - ✅ Renaming (default enabled)
   - ✅ Control Flow (default enabled)
   - ☐ Loop Unrolling (optional)
   - ☐ Anti-Tamper (optional)
   - Each has dedicated Config button

3. **Output Path Selection**
   - Save dialog with file type filters
   - Supports .dll and .exe formats
   - Auto-detects file extension

4. **Progress Tracking**
   - Real-time progress bar (0-100%)
   - Status text updates (Initializing → Renaming → ... → Complete)
   - Timestamps in log viewer

5. **Log Viewer**
   - Real-time logging with timestamps
   - Displays all operations performed
   - Scrollable history
   - Shows errors and warnings

6. **Control Buttons**
   - **Obfuscate**: Initiates obfuscation (disabled if no assembly selected)
   - **Cancel**: Stops ongoing obfuscation (disabled when not running)

---

## ⚙️ Configuration Dialogs

### **1. Renaming Configuration**
```
Strategy Selection:
- ASCII (Safe, readable default names)
- Unicode (More obfuscated with special chars)
- CJK (Chinese/Japanese characters)
- Confusionist (Random mix of all strategies)

Per-Member Options:
- ☑ Rename fields
- ☑ Rename methods
- ☑ Rename types
- ☑ Rename local variables
```

**Implementation**: `RenamingConfigDialog.xaml[.cs]`

### **2. Control Flow Configuration**
```
Technique Selection:
- ☑ Junk Code Injection (dead code blocks)
- ☑ Opaque Predicates (always true/false conditions)
- ☑ Switch Mangling (convert switch → if-else chains)
- ☑ Control Flow Flattening (future)

Intensity Slider:
- Range: 1-10
- Default: 8
- Higher = more aggressive obfuscation

Junk Code Ratio:
- Range: 10-100%
- Default: 60%
- Percentage of methods to inject junk code
```

**Implementation**: `ControlFlowConfigDialog.xaml[.cs]`

### **3. Loop Unrolling Configuration**
```
Unroll Factor Slider:
- Range: 2-10x
- Default: 3x
- Higher = more unrolled iterations

Loop Type Selection:
- ☑ While loops
- ☑ For loops
- ☑ Do-while loops
- ☑ Nested loops

Options:
- ☑ Small loops only (skip loops > 20 instructions)
```

**Implementation**: `LoopUnrollingConfigDialog.xaml[.cs]`

### **4. Anti-Tamper Configuration**
```
Detection Methods:
- ☑ Hash verification (SHA256)
- ☑ Size checking
- ☑ Signature validation

Coverage Slider:
- Range: 5-100%
- Default: 80%
- Percentage of methods with anti-tamper checks

Response Action:
- ◉ Throw exception (immediate crash)
- ◯ Silent exit (clean shutdown)
- ◯ Custom handler (future — user-defined behavior)
```

**Implementation**: `AntiTamperConfigDialog.xaml[.cs]`

---

## 🔧 Services

### **ObfuscationService.cs**

Orquestra todo o processo de obfuscação:

```csharp
public class ObfuscationService
{
    public event Action<int>? ProgressChanged;
    public event Action<string>? StatusChanged;
    public event Action<LogEntry>? LogReceived;
    public event Action<Exception>? ErrorOccurred;
    
    public async Task ObfuscateAssemblyAsync(
        string inputPath,
        string outputPath,
        ObfuscationOptions options,
        CancellationToken cancellationToken = default);
}
```

**Responsabilidades:**
- Load assembly via `AssemblyLoader`
- Initialize selected protections (Renaming, ControlFlow, etc)
- Execute `OrquestradorProtecoes` pipeline
- Track progress (0-100%)
- Handle errors gracefully
- Support cancellation mid-process

### **GUILogger.cs**

Implementa `ILoggerOscurecimento` para capturar logs em tempo real:

```csharp
public class GUILogger : ILoggerOscurecimento
{
    public event Action<string>? LogMessageReceived;
    
    public void Debug(string mensagem);
    public void Info(string mensagem);
    public void Warn(string mensagem);
    public void Error(string mensagem);
}
```

**Features:**
- Timestamps para cada mensagem
- Color coding by level (Debug=gray, Info=blue, Warn=orange, Error=red)
- Buffered output para performance
- Thread-safe logging

---

## 🚀 Build & Run

### **Development (Debug)**
```powershell
cd C:\Users\...\ConfuserSobrinho

# Restaurar e build
dotnet restore
dotnet build

# Executar GUI
dotnet run --project NucleoDarknet.GUI
```

### **Release (Standalone .exe)**
```powershell
# Publicar
dotnet publish NucleoDarknet.GUI -c Release -o ./publish/

# Executar
./publish/NucleoDarknet.GUI.exe
```

### **Build Status**
```
Build: 8 succeeded, 0 failed ✅
- NucleoDarknet.Core
- NucleoDarknet.GUI ← WPF Application
- NucleoDarknet.Tests
- NucleoDarknet.Executor
- NucleoDarknet.CLI
- NucleoDarknet.Chimera
- NucleoDarknet.Blindagem
- NucleoDarknet.Mutador
```

---

## 🧪 Testing Procedure

### **Test Assembly Preparation**
```powershell
# Use um assembly .NET conhecido
$testAssembly = "C:\Program Files\dotnet\shared\Microsoft.NETCore.App\6.0.0\System.Runtime.dll"
# Ou use seu próprio
$testAssembly = ".\NucleoDarknet.Core\bin\Release\net6.0\NucleoDarknet.Core.dll"
```

### **GUI Test Steps**
1. Open GUI: `dotnet run --project NucleoDarknet.GUI`
2. Select Input Assembly via Browse dialog
3. Enable Renaming + Control Flow (default)
4. (Optional) Click Config to customize each protection
5. Select Output path
6. Click Obfuscate
7. Monitor progress bar and logs
8. Verify output file created

### **Validation**
- Use **ILSpy** or **dnSpy** to inspect obfuscated assembly
- Verify: Type names changed, method names obfuscated, dead code visible
- Confirm: Assembly is valid and loadable

---

## 📝 Log Example

```
2026-08-12 12:14:00.123 [INFO] GUI initialized
2026-08-12 12:14:02.456 [INFO] Loading assembly: System.Runtime.dll
2026-08-12 12:14:03.789 [DEBUG] Assembly loaded: System.Runtime (1,247 types)
2026-08-12 12:14:04.012 [INFO] Initializing protections:
2026-08-12 12:14:04.234 [DEBUG] - RenomingProtecao
2026-08-12 12:14:04.456 [DEBUG] - ControlFlowProtecao
2026-08-12 12:14:05.678 [INFO] Renaming phase started
2026-08-12 12:14:15.234 [INFO] Renamed 27,824 symbols
2026-08-12 12:14:16.456 [INFO] Control flow phase started
2026-08-12 12:14:30.789 [DEBUG] Injected 1,247 junk code blocks
2026-08-12 12:14:31.012 [DEBUG] Transformed 142 switch statements
2026-08-12 12:14:45.678 [INFO] Writing output: obfuscated.dll
2026-08-12 12:14:46.901 [INFO] Obfuscation completed successfully!
2026-08-12 12:14:46.902 [INFO] Total time: 46.779 seconds
```

---

## 🔮 Future Enhancements

### **Phase 2 (Semana 12+)**
- [ ] String Encryption dialog configuration
- [ ] Metadata Obfuscation options
- [ ] Anti-Debug Protection settings
- [ ] Profile creation (save/load obfuscation presets)
- [ ] Batch processing (multiple assemblies)
- [ ] Settings persistence (remember last choices)

### **Phase 3 (Semana 13+)**
- [ ] Dark theme toggle
- [ ] Plugin system for custom protections
- [ ] Advanced statistics viewer
- [ ] Decompilation integration (show before/after in GUI)
- [ ] Performance profiling per protection
- [ ] Assembly dependency analyzer

### **Phase 4 (Semana 14+)**
- [ ] Cloud-based obfuscation service
- [ ] Web UI (ASP.NET Core)
- [ ] CLI integration with GUI (share profiles)
- [ ] Automated testing framework for GUI

---

## 📚 Code Examples

### **Minimal Usage Example**
```csharp
// Create service
var service = new ObfuscationService();

// Setup options
var options = new ObfuscationOptions
{
    RenamingEnabled = true,
    RenamingStrategy = NamingStrategy.ASCII,
    ControlFlowEnabled = true,
    LoopUnrollingEnabled = false,
    AntiTamperEnabled = false
};

// Subscribe to events
service.ProgressChanged += (progress) => 
    Console.WriteLine($"Progress: {progress}%");

service.LogReceived += (entry) =>
    Console.WriteLine($"[{entry.Level}] {entry.Message}");

// Run obfuscation
var cts = new CancellationTokenSource();
await service.ObfuscateAssemblyAsync(
    "input.dll",
    "output.dll",
    options,
    cts.Token);
```

---

## ⚠️ Known Limitations

1. **Windows Only**: WPF doesn't work on Linux/Mac. Consider Avalonia for cross-platform.
2. **Large Assemblies**: Performance degrades with assemblies > 500MB (> 100k types)
3. **Async Limitations**: UI blocks briefly during protection initialization
4. **No Parallel UI**: Cannot process multiple assemblies simultaneously
5. **Limited Validation**: Doesn't verify output assembly integrity after obfuscation

---

## 🔗 Related Files

- **Core Engine**: `/opt/tools/ConfuserSobrinho/NucleoDarknet.Core/`
- **Test Suite**: `/opt/tools/ConfuserSobrinho/NucleoDarknet.Tests/`
- **CLI Interface**: `/opt/tools/ConfuserSobrinho/NucleoDarknet.CLI/`
- **Executor Service**: `/opt/tools/ConfuserSobrinho/NucleoDarknet.Executor/`

---

## 📞 Support

For issues or feature requests:
1. Check logs in Log Viewer for error details
2. Ensure .NET 6.0 SDK is installed
3. Validate input assembly is a valid .NET assembly
4. Try with a smaller test assembly first
5. Check GitHub issues: https://github.com/lfgrillo83/ConfuserSobrinho

---

**Last Updated**: 2026-08-12  
**Version**: 1.0.0  
**Status**: Production Ready ✅
