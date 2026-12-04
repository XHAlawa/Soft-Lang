using Soft.Compiler.Parser;
using Soft.Compiler.Template;
using Soft.Compiler.Diagnostics;
using System.Text.RegularExpressions;

namespace Soft.Compiler.Emit;





public sealed class TypeScriptGenerator
{
    private static readonly Regex ClassDeclarationPattern =
        new(@"(?:export\s+)?class\s+\w+[^{]*\{", RegexOptions.Compiled);

    private static readonly Regex SoftComponentDerivationPattern =
        new(@"class\s+\w+[^{]*\bextends\s+SoftComponent\b", RegexOptions.Compiled);

    private static readonly Regex ExportClassPattern =
        new(@"export\s+class\s+\w+", RegexOptions.Compiled);

    private static readonly Regex ClassHeaderPattern =
        new(@"class\s+\w+", RegexOptions.Compiled);

    private static readonly Regex UnExportedClassPattern =
        new(@"^(\s*)class\s+(\w+)", RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Regex ConstructorPattern =
        new(@"constructor\s*\([^)]*\)\s*\{", RegexOptions.Compiled);

    private const string RouterProperties =
        "\n    // Router properties (injected at runtime)\n" +
        "    $route?: any;\n" +
        "    $navigate?: any;\n";

    private const string LegacyRuntimeMembers =
        "\n    // Lifecycle state\n" +
        "    private __mounted = false;\n" +
        "    private __container?: HTMLElement;\n" +
        "    private __cacheStore = new Map<string, any>();\n" +
        "    private __cleanup: (() => void)[] = [];\n" +
        "    private __validationErrors?: Record<string, string | null>;\n" +
        "    private __touchedFields?: Record<string, boolean>;\n" +
        "    private __renderScheduled = false;\n" +
        "\n    // Schedule render with debouncing to prevent multiple queued renders\n" +
        "    private __scheduleRender(): void {\n" +
        "        if (this.__renderScheduled) return;\n" +
        "        this.__renderScheduled = true;\n" +
        "        queueMicrotask(() => {\n" +
        "            if (this.__mounted && this.__container) {\n" +
        "                this.__render(this.__container);\n" +
        "            }\n" +
        "        });\n" +
        "    }\n" +
        "\n    // Localization helper\n" +
        "    private __localize(key: string, fallback?: string): string {\n" +
        "        return (globalThis as any).__softLocalize?.(key, fallback) || fallback || key;\n" +
        "    }\n" +
        "\n    // Component disposal (compiler-generated)\n" +
        "    __dispose(): void {\n" +
        "        // Dispose children first\n" +
        "        (this as any).__disposeChildren?.();\n" +
        "        \n" +
        "        // Then own cleanup\n" +
        "        (this as any).onDestroy?.();\n" +
        "        this.__cleanup.forEach(fn => fn());\n" +
        "        this.__cleanup = [];\n" +
        "        this.__mounted = false;\n" +
        "    }\n";

    private readonly Components.ComponentRegistry _componentRegistry;
    private Semantics.PageSymbolTable? _currentSymbolTable;
    
    public TypeScriptGenerator(Components.ComponentRegistry? componentRegistry = null)
    {
        _componentRegistry = componentRegistry ?? new Components.ComponentRegistry();
    }
    
    public string Generate(SoftFileUnit unit)
    {
        var writer = new CodeWriter();
        
        
        writer.WriteLine("import { SoftComponent } from './SoftComponent.js';");
        writer.WriteLine();
        
        
        if (unit.PageMetadata != null && unit.PageMetadata.Routes.Any())
        {
            writer.WriteLine("import { __router } from './router.js';");
            writer.WriteLine();
        }
        
        
        
        var allComponents = new HashSet<string>();
        
        
        foreach (var import in unit.ComponentImports)
        {
            allComponents.Add(import.Alias ?? Path.GetFileNameWithoutExtension(import.Path));
        }
        
        
        var selfName = unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath);
        foreach (var comp in _componentRegistry.GetAll())
        {
            if (comp.Name != selfName)
            {
                allComponents.Add(comp.Name);
            }
        }
        
        if (allComponents.Any())
        {
            foreach (var compName in allComponents.OrderBy(n => n))
            {
                writer.WriteLine($"import {{ {compName} }} from './{compName}.generated';");
            }
            writer.WriteLine();
        }
        
        
        if (unit.ServiceDependencies.Any())
        {
            var uniqueTypes = unit.ServiceDependencies.Select(d => d.ServiceType).Distinct();
            foreach (var serviceType in uniqueTypes)
            {
                writer.WriteLine($"import {{ {serviceType} }} from './{serviceType}.generated';");
            }
            writer.WriteLine();
        }
        
        
        if (unit.Decorators.Any())
        {
            writer.WriteLine("// Soft decorators:");
            foreach (var decorator in unit.Decorators)
            {
                var arg = decorator.Argument != null ? $"(\"{decorator.Argument}\")" : "";
                writer.WriteLine($"// @{decorator.Name}{arg}");
            }
            writer.WriteLine();
        }
        
        
        if (!string.IsNullOrEmpty(unit.CodeContent))
        {
            
            var codeWithClass = EnsureComponentClass(unit.CodeContent, unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath));
            
            
            var stateGenerator = new StateCodeGenerator();
            var computedGenerator = new ComputedCodeGenerator();
            var propsGenerator = new PropsCodeGenerator();
            var watchGenerator = new WatchCodeGenerator();
            var propertyGenerator = new PropertyCodeGenerator();
            var customDirectiveGenerator = new CustomDirectiveCodeGenerator();
            var processedCode = stateGenerator.ProcessStateDecorators(codeWithClass);
            processedCode = computedGenerator.ProcessComputedDecorators(processedCode);
            processedCode = propsGenerator.ProcessPropDecorators(processedCode);
            processedCode = watchGenerator.ProcessWatchDecorators(processedCode);
            processedCode = propertyGenerator.ProcessPropertyDecorators(processedCode);
            processedCode = ProcessNavDirectives(processedCode, unit);
            processedCode = customDirectiveGenerator.ProcessCustomDirectives(processedCode);
            
            
            if (unit.ServiceDependencies.Any())
            {
                processedCode = InjectServiceDependencies(processedCode, unit.ServiceDependencies);
            }
            
            
            if (!string.IsNullOrEmpty(unit.TemplateContent))
            {
                var className = unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath);
                var templateCode = GenerateTemplateCode(unit.TemplateContent, className, unit.FilePath, unit, _currentSymbolTable);
                
                
                var code = processedCode;

                
                
                var injectedCode = RouterProperties +
                                   (DerivesFromSoftComponent(code) ? "" : LegacyRuntimeMembers) +
                                   "\n    // Auto-generated template rendering code\n" +
                                   IndentCode(templateCode, 1);

                code = InjectIntoClassBody(code, injectedCode) ?? code;
                
                
                code = ProcessCacheDecorators(code);
                
                writer.WriteLine(code);
                
                
                var hasPageDecorator = unit.Decorators.Any(d => d.Name == "Page");

                if (unit.PageRoute != null && unit.PageMetadata != null)
                {
                    
                    var canonicalRoute = unit.PageMetadata.Routes.First();
                    var registrations = string.Join("\n", unit.PageMetadata.Routes.Select(route =>
                        $"        window.SoftRouter.register('{RouteResolver.ConvertToUrlPattern(route)}', {className}, {{ canonical: {(route == canonicalRoute).ToString().ToLower()} }});"));

                    writer.WriteLine();
                    writer.WriteLine($$"""
                    // Route registration - guaranteed execution
                    declare const window: any;
                    const registerRoutes = () => {
                        if (typeof window !== 'undefined' && window.SoftRouter) {
                    {{registrations}}
                            return true;
                        }
                        return false;
                    };

                    // Try immediate registration, fallback to retry
                    if (!registerRoutes()) {
                        // Router not ready, wait for it
                        const checkRouter = () => {
                            if (registerRoutes()) {
                                return;
                            }
                            setTimeout(checkRouter, 1);
                        };
                        checkRouter();
                    }

                    // Auto-start router on first page load
                    if (typeof document !== 'undefined') {
                        document.addEventListener('DOMContentLoaded', () => {
                            if (window.SoftRouter && !window.SoftRouter.currentRoute) {
                                window.SoftRouter.start('#app');
                            }
                        });
                    }
                    """);
                }
                else if (hasPageDecorator && !unit.ServiceDependencies.Any())
                {
                    
                    writer.WriteLine();
                    writer.WriteLine($$"""
                    // Auto-mount component
                    if (typeof document !== 'undefined') {
                        document.addEventListener('DOMContentLoaded', () => {
                            const app = new {{className}}();
                            const container = document.querySelector('#app') as HTMLElement;
                            if (container) {
                                app.__render(container);
                            }
                        });
                    }
                    """);
                }
                
            }
            else
            {
                
                writer.WriteLine(processedCode);
            }
        }
        else if (!string.IsNullOrEmpty(unit.TemplateContent))
        {
            
            var className = unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath);
            writer.WriteLine($"export class {className} extends SoftComponent {{");
            
            var templateCode = GenerateTemplateCode(unit.TemplateContent, className, unit.FilePath, unit, _currentSymbolTable);
            
            
            var injectedCode = "\n    // Router properties (injected at runtime)\n" +
                              "    $route?: any;\n" +
                              "    $navigate?: any;\n" +
                              "\n    // Auto-generated template rendering code\n" +
                              IndentCode(templateCode, 1);
            
            writer.WriteLine(injectedCode);
            writer.WriteLine("}");
        }
        
        
        if (!string.IsNullOrEmpty(unit.StyleContent))
        {
            var scopedStyleGen = new ScopedStyleGenerator();
            
            var className = unit.ClassName ?? Path.GetFileNameWithoutExtension(unit.FilePath);
            var styles = scopedStyleGen.GenerateScopedStyles(unit.StyleContent, className, unit.ScopedStyles);
            
            
            var styleVarName = $"styles_{className}";
            
            writer.WriteLine();
            writer.WriteLine("// Styles");
            writer.WriteLine($"const {styleVarName} = `");
            writer.WriteLine(styles);
            writer.WriteLine("`;");
            writer.WriteLine();
            writer.WriteLine("// Inject styles");
            writer.WriteLine("if (typeof document !== 'undefined') {");
            writer.WriteLine("    const styleEl = document.createElement('style');");
            writer.WriteLine($"    styleEl.textContent = {styleVarName};");
            writer.WriteLine("    document.head.appendChild(styleEl);");
            writer.WriteLine("}");
        }
        
        return writer.GetCode();
    }
    
    private string IndentCode(string code, int levels)
    {
        var indent = new string(' ', levels * 4);
        var lines = code.Split('\n');
        return string.Join("\n", lines.Select(line => string.IsNullOrWhiteSpace(line) ? line : indent + line));
    }

    private static bool DerivesFromSoftComponent(string code) =>
        SoftComponentDerivationPattern.IsMatch(code);

    
    
    
    
    private static string? InjectIntoClassBody(string code, string injectedCode)
    {
        var classMatch = ClassDeclarationPattern.Match(code);
        if (!classMatch.Success)
            return null;

        var classStart = classMatch.Index + classMatch.Length - 1;
        var braceDepth = 1;

        for (int i = classStart + 1; i < code.Length; i++)
        {
            if (code[i] == '{')
            {
                braceDepth++;
            }
            else if (code[i] == '}')
            {
                braceDepth--;
                if (braceDepth == 0)
                {
                    return code.Substring(0, i) + injectedCode + "\n" + code.Substring(i);
                }
            }
        }

        return null;
    }
    
    private string ProcessCacheDecorators(string code)
    {
        
        
        return code.Replace("@Cache", "// @Cache - TODO: implement caching");
    }
    
    private string GenerateTemplateCode(string templateContent, string className, string filePath, SoftFileUnit unit, Semantics.PageSymbolTable? symbolTable)
    {
        try
        {
            var diagnosticReporter = new DiagnosticReporter();
            var parser = new TemplateParser(diagnosticReporter);
            var templateRoot = parser.Parse(templateContent, filePath);
            
            
            var generator = new TemplateCodeGenerator(_componentRegistry);
            
            
            if (unit.ComponentImports.Any())
            {
                generator.RegisterComponents(unit.ComponentImports);
            }
            
            
            if (symbolTable != null)
            {
                generator.SetSymbolTable(symbolTable);
            }
            
            return generator.Generate(templateRoot, className);
        }
        catch
        {
            
            return "// Template parsing failed";
        }
    }
    
    
    
    
    
    private string EnsureComponentClass(string code, string className)
    {
        if (string.IsNullOrEmpty(code)) return code;

        if (ExportClassPattern.IsMatch(code))
            return code;

        if (ClassHeaderPattern.IsMatch(code))
            return UnExportedClassPattern.Replace(code, "$1export class $2 extends SoftComponent");

        var indentedCode = IndentCode(code, 1);
        return $"export class {className} extends SoftComponent {{\n{indentedCode}\n}}";
    }
    
    private string ProcessNavDirectives(string code, SoftFileUnit unit)
    {
        
        if (!code.Contains("@nav:route") && !code.Contains("@nav:query"))
            return code;
        
        
        if (unit.PageMetadata == null || !unit.PageMetadata.Routes.Any())
            return code;
        
        var result = code;
        
        
        if (System.Text.RegularExpressions.Regex.IsMatch(code, @"@nav:route"))
        {
            
            result = System.Text.RegularExpressions.Regex.Replace(result, @"\s*@nav:route\s*\n", "\n");
            
            
            result = InjectConstructorInitialization(result, "params", "__router.currentParams");
        }
        
        
        if (System.Text.RegularExpressions.Regex.IsMatch(code, @"@nav:query"))
        {
            result = System.Text.RegularExpressions.Regex.Replace(result, @"\s*@nav:query\s*\n", "\n");
            result = InjectConstructorInitialization(result, "query", "__router.currentQuery");
        }
        
        
        if (System.Text.RegularExpressions.Regex.IsMatch(code, @"@nav:state"))
        {
            result = System.Text.RegularExpressions.Regex.Replace(result, @"\s*@nav:state\s*\n", "\n");
            result = InjectConstructorInitialization(result, "state", "__router.currentState");
        }
        
        return result;
    }
    
    private string InjectConstructorInitialization(string code, string propertyName, string runtimeValue)
    {
        
        var defaultValue = "{} as any";
        
        
        var constructorMatch = ConstructorPattern.Match(code);
        
        if (constructorMatch.Success)
        {
            
            var insertPos = constructorMatch.Index + constructorMatch.Length;
            var injection = $"\n        this.{propertyName} = {defaultValue};";
            return code.Insert(insertPos, injection);
        }
        else
        {
            
            var classMatch = ClassDeclarationPattern.Match(code);
            if (classMatch.Success)
            {
                var insertPos = classMatch.Index + classMatch.Length;
                var injection = $"\n    constructor() {{\n        this.{propertyName} = {defaultValue};\n    }}\n";
                return code.Insert(insertPos, injection);
            }
        }
        
        return code;
    }
    
    public string GenerateWithSymbolTable(SoftFileUnit unit, Semantics.PageSymbolTable symbolTable, out SourceMap sourceMap)
    {
        
        _currentSymbolTable = symbolTable;
        
        sourceMap = new SourceMap();
        
        
        int generatedLine = 1;
        int originalLine = unit.CodeStartLine;
        
        
        if (unit.Decorators.Any())
        {
            generatedLine += unit.Decorators.Count + 2; 
        }
        
        
        if (!string.IsNullOrEmpty(unit.CodeContent))
        {
            var codeLines = unit.CodeContent.Split('\n').Length;
            for (int i = 0; i < codeLines; i++)
            {
                sourceMap.AddMapping(generatedLine + i, unit.FilePath, originalLine + i);
            }
        }
        
        return Generate(unit);
    }
    
    public string GenerateWithSourceMap(SoftFileUnit unit, out SourceMap sourceMap)
    {
        return GenerateWithSymbolTable(unit, new Semantics.PageSymbolTable(), out sourceMap);
    }
    
    private string InjectServiceDependencies(string code, List<ServiceDependency> dependencies)
    {
        
        var constructorPattern = @"constructor\s*\((.*?)\)\s*\{";
        var match = System.Text.RegularExpressions.Regex.Match(code, constructorPattern, System.Text.RegularExpressions.RegexOptions.Singleline);
        
        if (!match.Success)
            return code;
        
        var constructorStart = match.Index + match.Length;
        var injectionCode = new System.Text.StringBuilder();
        
        
        injectionCode.AppendLine();
        injectionCode.AppendLine("        // Dependency injection (compiler-generated)");
        
        foreach (var dep in dependencies)
        {
            if (dep.IsOptional)
            {
                injectionCode.AppendLine($"        this.{dep.ParameterName} = (window as any).__softRuntime?.resolveService('{dep.ServiceType}') ?? null;");
            }
            else
            {
                injectionCode.AppendLine($"        this.{dep.ParameterName} = (window as any).__softRuntime.resolveService('{dep.ServiceType}');");
            }
        }
        
        
        return code.Insert(constructorStart, injectionCode.ToString());
    }
}





public sealed class SourceMap
{
    private readonly List<LineMapping> _mappings = new();
    
    public void AddMapping(int generatedLine, string originalFile, int originalLine)
    {
        _mappings.Add(new LineMapping(generatedLine, originalFile, originalLine));
    }
    
    public (string File, int Line)? MapBack(int generatedLine)
    {
        var mapping = _mappings.FirstOrDefault(m => m.GeneratedLine == generatedLine);
        return mapping != null ? (mapping.OriginalFile, mapping.OriginalLine) : null;
    }
    
    public IReadOnlyList<LineMapping> Mappings => _mappings;
}

public sealed record LineMapping(int GeneratedLine, string OriginalFile, int OriginalLine);
