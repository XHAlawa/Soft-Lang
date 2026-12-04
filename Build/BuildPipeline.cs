using System.Diagnostics;
using Soft.Compiler.Build.Bundler;
using Soft.Compiler.Diagnostics;
using Soft.Compiler.Emit;
using Soft.Compiler.Parser;

namespace Soft.Compiler.Build;








public sealed class BuildPipeline
{
    private readonly BuildConfiguration _config;
    private readonly IDiagnosticReporter _diagnosticReporter;
    private readonly bool _verbose;

    public BuildPipeline(
        BuildConfiguration config,
        IDiagnosticReporter diagnosticReporter,
        bool verbose = false)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _diagnosticReporter = diagnosticReporter ?? throw new ArgumentNullException(nameof(diagnosticReporter));
        _verbose = verbose;
    }

    
    
    
    public BuildResult Build()
    {
        var stopwatch = Stopwatch.StartNew();
        _diagnosticReporter.Clear();

        
        Console.WriteLine("[BUILD] Step 1: Compiling Soft sources to TypeScript...");
        if (_verbose) Console.WriteLine("[VERBOSE] Starting Soft → TypeScript compilation...");
        var compileResult = CompileSoftSources();
        if (!compileResult.Success)
        {
            stopwatch.Stop();
            return new BuildResult(false, compileResult.FilesProcessed, 0, stopwatch.Elapsed, _diagnosticReporter.GetDiagnostics());
        }

        
        Console.WriteLine("[BUILD] Step 2: Compiling TypeScript to JavaScript...");
        if (_verbose) Console.WriteLine("[VERBOSE] Starting TypeScript → JavaScript compilation...");
        var tsResult = CompileTypeScript();
        if (!tsResult)
        {
            stopwatch.Stop();
            return new BuildResult(false, compileResult.FilesProcessed, compileResult.FilesGenerated, stopwatch.Elapsed, _diagnosticReporter.GetDiagnostics());
        }

        
        Console.WriteLine("[BUILD] Step 3: Bundling JavaScript...");
        var bundleResult = BundleJavaScript().GetAwaiter().GetResult();
        if (!bundleResult.Success)
        {
            _diagnosticReporter.ReportError("BUILD010", $"Bundling failed: {bundleResult.Error}", null);
            stopwatch.Stop();
            return new BuildResult(false, compileResult.FilesProcessed, compileResult.FilesGenerated, stopwatch.Elapsed, _diagnosticReporter.GetDiagnostics());
        }

        
        Console.WriteLine("[BUILD] Step 4: Generating dist files...");
        GenerateDistFiles();

        stopwatch.Stop();
        return new BuildResult(
            true,
            compileResult.FilesProcessed,
            compileResult.FilesGenerated,
            stopwatch.Elapsed,
            _diagnosticReporter.GetDiagnostics(),
            bundleResult.BundleSizeBytes);
    }

    
    
    
    public CompileResult CompileSoftSources()
    {
        Console.WriteLine("[COMPILE] Getting source path...");
        var sourcePath = _config.GetSourcePath();
        if (_verbose) Console.WriteLine($"[VERBOSE] Source path: {sourcePath}");
        if (!Directory.Exists(sourcePath))
        {
            _diagnosticReporter.ReportError("BUILD004", $"Source directory not found: {sourcePath}", null);
            return new CompileResult(false, 0, 0);
        }

        Console.WriteLine($"[COMPILE] Scanning for .s files in {sourcePath}...");
        var sourceFiles = Directory.GetFiles(sourcePath, "*.s", SearchOption.AllDirectories);
        if (_verbose)
        {
            Console.WriteLine($"[VERBOSE] Found {sourceFiles.Length} .s files:");
            foreach (var file in sourceFiles)
            {
                Console.WriteLine($"[VERBOSE]   - {Path.GetFileName(file)}");
            }
        }
        if (sourceFiles.Length == 0)
        {
            _diagnosticReporter.ReportWarning("BUILD005", $"No .s files found in {sourcePath}", null);
        }

        var generatedPath = _config.GetGeneratedPath();
        Directory.CreateDirectory(generatedPath);

        
        Console.WriteLine($"[COMPILE] Parsing {sourceFiles.Length} file(s)...");
        var softParser = new SoftParser();
        var units = new List<SoftFileUnit>();
        
        foreach (var sourceFile in sourceFiles)
        {
            Console.WriteLine($"[COMPILE] Parsing {Path.GetFileName(sourceFile)}...");
            try
            {
                var source = File.ReadAllText(sourceFile);
                var unit = softParser.Parse(source, sourceFile);
                units.Add(unit);
            }
            catch (Exception ex)
            {
                _diagnosticReporter.ReportError("BUILD006", $"Failed to parse {sourceFile}: {ex.Message}", null);
            }
        }

        
        Console.WriteLine("[COMPILE] Building symbol table...");
        var symbolBuilder = new Semantics.PageSymbolBuilder();
        var pageSymbolTable = symbolBuilder.Build(units);

        
        Console.WriteLine("[COMPILE] Copying router runtime...");
        if (_verbose) Console.WriteLine("[VERBOSE] Copying router.js and router.d.ts to generated folder...");
        CopyRouterToGenerated(generatedPath);
        
        
        Console.WriteLine("[COMPILE] Copying SoftComponent runtime...");
        CopySoftComponentToGenerated(generatedPath);

        
        Console.WriteLine("[COMPILE] Registering components...");
        var componentRegistry = new Components.ComponentRegistry();
        foreach (var unit in units)
        {
            if (unit.Decorators.Any(d => d.Name == "Component"))
            {
                var componentName = unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath);
                var relativePath = "./" + Path.GetFileNameWithoutExtension(unit.FilePath) + ".generated";
                Console.WriteLine($"[COMPILE] Registered component: {componentName}");
                componentRegistry.Register(new Parser.ComponentImport
                {
                    Path = relativePath,
                    Alias = componentName,
                    Line = 0
                });
            }
        }

        
        Console.WriteLine("[COMPILE] Generating TypeScript...");
        int filesProcessed = 0;
        int filesGenerated = 0;

        foreach (var unit in units)
        {
            Console.WriteLine($"[COMPILE] Processing {Path.GetFileName(unit.FilePath)}...");
            if (_verbose) Console.WriteLine($"[VERBOSE] Generating TypeScript for {Path.GetFileName(unit.FilePath)}...");
            
            
            var cts = new System.Threading.CancellationTokenSource();
            var task = System.Threading.Tasks.Task.Run(() => ProcessSoftFile(unit, generatedPath, pageSymbolTable, componentRegistry), cts.Token);
            
            
            var timeoutSeconds = _config.IsProduction ? 5 : 10;
            
            bool success = false;
            if (task.Wait(TimeSpan.FromSeconds(timeoutSeconds)))
            {
                success = task.Result;
            }
            else
            {
                cts.Cancel();
                Console.WriteLine($"[COMPILE] ERROR: File processing timeout - {Path.GetFileName(unit.FilePath)} (took >{timeoutSeconds}s)");
                Console.WriteLine($"[COMPILE] This usually indicates an infinite loop or extremely complex template.");
                _diagnosticReporter.ReportError("BUILD007", $"File processing timeout (>{timeoutSeconds}s): {unit.FilePath}", null);
                return new CompileResult(false, filesProcessed, filesGenerated);
            }
            
            if (success)
            {
                filesProcessed++;
                filesGenerated++;
            }
            else
            {
                Console.WriteLine($"[COMPILE] ERROR: Failed to process {Path.GetFileName(unit.FilePath)}");
                return new CompileResult(false, filesProcessed, filesGenerated);
            }
        }

        return new CompileResult(!_diagnosticReporter.HasErrors, filesProcessed, filesGenerated);
    }
    
    private void CopyRouterToGenerated(string generatedPath)
    {
        
        
        var currentDir = Directory.GetCurrentDirectory();
        var possiblePaths = new[]
        {
            Path.Combine(currentDir, "Runtime", "router.js"),           
            Path.Combine(AppContext.BaseDirectory, "Runtime", "router.js"), 
            Path.Combine(currentDir, "..", "Runtime", "router.js")      
        };
        
        string? runtimePath = null;
        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                runtimePath = path;
                break;
            }
        }
        
        if (runtimePath == null)
        {
            throw new FileNotFoundException("router.js not found in Runtime folder. Ensure Runtime/router.ts has been compiled to router.js");
        }
        
        var destPath = Path.Combine(generatedPath, "router.js");
        File.Copy(runtimePath, destPath, overwrite: true);
        
        
        var runtimeDir = Path.GetDirectoryName(runtimePath);
        var typeDefPath = Path.Combine(runtimeDir!, "router.d.ts");
        if (File.Exists(typeDefPath))
        {
            var destTypeDefPath = Path.Combine(generatedPath, "router.d.ts");
            File.Copy(typeDefPath, destTypeDefPath, overwrite: true);
        }
    }
    
    private void CopySoftComponentToGenerated(string generatedPath)
    {
        var runtimeDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Runtime");
        var runtimePath = Path.Combine(runtimeDir, "SoftComponent.ts");
        
        if (!File.Exists(runtimePath))
        {
            throw new FileNotFoundException("SoftComponent.ts not found in Runtime folder");
        }
        
        var destPath = Path.Combine(generatedPath, "SoftComponent.ts");
        File.Copy(runtimePath, destPath, overwrite: true);
        
        if (_verbose) Console.WriteLine($"[VERBOSE] Copied SoftComponent.ts to {destPath}");
    }

    private bool ProcessSoftFile(SoftFileUnit unit, string outputDir, Semantics.PageSymbolTable symbolTable, Components.ComponentRegistry componentRegistry)
    {
        try
        {
            
            var generator = new TypeScriptGenerator(componentRegistry);
            var tsCode = generator.GenerateWithSymbolTable(unit, symbolTable, out var sourceMap);
            
            var appName = Path.GetFileNameWithoutExtension(unit.FilePath);
            var outputFileName = $"{appName}.generated.ts";
            var outputPath = Path.Combine(outputDir, outputFileName);
            
            File.WriteAllText(outputPath, tsCode);
            
            

            return true;
        }
        catch (Exception ex)
        {
            _diagnosticReporter.ReportError("BUILD006", $"Failed to process {unit.FilePath}: {ex.Message}", null);
            return false;
        }
    }

    private bool CompileTypeScript()
    {
        var tsCompiler = new TypeScriptCompilerHost(_config, _diagnosticReporter, _verbose);
        return tsCompiler.Compile();
    }

    private async Task<BundleResult> BundleJavaScript()
    {
        var bundler = new EsbuildBundler();
        
        if (!bundler.IsAvailable())
        {
            _diagnosticReporter.ReportWarning("BUILD011", "esbuild not found. Skipping bundling. Install with: npm install -g esbuild", null);
            
            CopyJsFilesToDist();
            return new BundleResult { Success = true };
        }

        var distPath = _config.GetOutputPath();
        var generatedPath = _config.GetGeneratedPath();
        
        
        var entryPoint = Path.Combine(distPath, "bootstrap.generated.js");
        GenerateBootstrapFile(entryPoint, distPath);

        var options = new BundleOptions
        {
            EntryPoint = entryPoint,
            OutputDirectory = distPath,
            OutputFileName = "bundle.js",
            Minify = _config.IsProduction,
            SourceMaps = _config.EnableSourceMaps && !_config.IsProduction
        };

        return await bundler.BundleAsync(options);
    }

    private void CopyJsFilesToDist()
    {
        
        var distPath = _config.GetOutputPath();
        Directory.CreateDirectory(distPath);
        
        
        
    }

    private void GenerateDistFiles()
    {
        var distPath = _config.GetOutputPath();
        Directory.CreateDirectory(distPath);

        
        var bundleFile = Path.Combine(distPath, "bundle.js");
        var bootstrapFile = Path.Combine(distPath, "bootstrap.generated.js");
        var bundleFileName = File.Exists(bundleFile) ? "bundle.js" : "bootstrap.generated.js";

        
        var htmlGenerator = new HtmlGenerator();
        var htmlOptions = new HtmlGeneratorOptions
        {
            Title = GetProjectTitle(),
            ContainerId = "app",
            BundleFileName = bundleFileName,
            StyleSheets = _config.GlobalStyles.ToList()
        };

        var html = htmlGenerator.Generate(htmlOptions);
        File.WriteAllText(Path.Combine(distPath, "index.html"), html);

        
        var generatedRouterPath = Path.Combine(_config.GetGeneratedPath(), "router.js");
        var distRouterPath = Path.Combine(distPath, "router.js");
        if (File.Exists(generatedRouterPath))
        {
            File.Copy(generatedRouterPath, distRouterPath, overwrite: true);
        }
        
        var generatedRouterTypesPath = Path.Combine(_config.GetGeneratedPath(), "router.d.ts");
        var distRouterTypesPath = Path.Combine(distPath, "router.d.ts");
        if (File.Exists(generatedRouterTypesPath))
        {
            File.Copy(generatedRouterTypesPath, distRouterTypesPath, overwrite: true);
        }

        
        CopyPublicAssets();
    }

    private void GenerateBootstrapFile(string outputPath, string distPath)
    {
        
        var jsFiles = Directory.GetFiles(distPath, "*.generated.js", SearchOption.TopDirectoryOnly);
        
        var imports = new List<string>();
        foreach (var jsFile in jsFiles)
        {
            imports.Add($"import './{Path.GetFileName(jsFile)}';");
        }
        
        var bootstrapContent = string.Join("\n", imports) + "\n";
        File.WriteAllText(outputPath, bootstrapContent);
    }

    private string GetProjectTitle()
    {
        
        var projectName = Path.GetFileName(_config.ProjectRoot);
        return string.IsNullOrEmpty(projectName) ? "Soft Application" : projectName;
    }

    private void CopyPublicAssets()
    {
        var publicPath = Path.Combine(_config.ProjectRoot, "public");
        if (!Directory.Exists(publicPath)) return;

        var distPath = _config.GetOutputPath();
        
        foreach (var file in Directory.GetFiles(publicPath, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(publicPath, file);
            var destPath = Path.Combine(distPath, relativePath);
            
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(file, destPath, true);
        }
    }

}

public sealed record CompileResult(bool Success, int FilesProcessed, int FilesGenerated);
