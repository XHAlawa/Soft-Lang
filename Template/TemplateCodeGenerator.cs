using System.Text;
using Soft.Compiler.Abstractions;
using Soft.Compiler.Emit;
using Soft.Compiler.Emit.Generators;
using Soft.Compiler.Emit.Processors;
using Soft.Compiler.Components;
using Soft.Compiler.Parser;
using Soft.Compiler.Template.Analysis;
using Soft.Compiler.Template.Generators;

namespace Soft.Compiler.Template;





public sealed class TemplateCodeGenerator : ICodeGenerator
{
    private readonly List<INodeGenerator> _generators;
    private readonly List<IAttributeProcessor> _processors;
    private readonly ComponentRegistry _componentRegistry;
    private Semantics.PageSymbolTable? _symbolTable;
    private readonly StaticContentAnalyzer _staticAnalyzer;
    private readonly HtmlStringGenerator _htmlGenerator;
    
    public TemplateCodeGenerator(ComponentRegistry? componentRegistry = null)
    {
        _componentRegistry = componentRegistry ?? new ComponentRegistry();
        _staticAnalyzer = new StaticContentAnalyzer();
        _htmlGenerator = new HtmlStringGenerator();
        
        
        _processors = new List<IAttributeProcessor>
        {
            new BindingAttributeProcessor(),    
            new EventAttributeProcessor(),      
            new FormsAttributeProcessor(),     
            new ClassAttributeProcessor(),      
            new StyleAttributeProcessor(),      
            new VisibilityAttributeProcessor(), 
            new RefAttributeProcessor(),        
            new KeyAttributeProcessor(),        
            new SoftDirectiveProcessor(),       
            new CustomDirectiveAttributeProcessor() 
        };
        
        
        _generators = new List<INodeGenerator>
        {
            new ErrorBoundaryGenerator(),          
            new SlotGenerator(),                   
            new ComponentGenerator(_componentRegistry),
            new TextNodeGenerator(),               
            new ElementGenerator(_processors),
            
            new LocalizationGenerator(),           
            new InterpolationGenerator()
        };
    }
    
    public void RegisterComponents(IEnumerable<ComponentImport> imports)
    {
        foreach (var import in imports)
        {
            _componentRegistry.Register(import);
        }
    }
    
    public void SetSymbolTable(Semantics.PageSymbolTable symbolTable)
    {
        _symbolTable = symbolTable;
    }
    
    private sealed record InstanceGroups(
        List<IGrouping<string, ComponentInstanceMetadata>> Conditional,
        List<IGrouping<string, ComponentInstanceMetadata>> Loop,
        List<ComponentInstanceMetadata> Static);

    
    private static InstanceGroups GroupInstances(CodeGenerationContext context) => new(
        context.ComponentInstances.Where(c => c.ConditionalContext != null).GroupBy(c => c.ConditionalContext!).ToList(),
        context.ComponentInstances.Where(c => c.LoopContext != null).GroupBy(c => c.LoopContext!).ToList(),
        context.ComponentInstances.Where(c => c.ConditionalContext == null && c.LoopContext == null).ToList());

    private static string LoopContextName(string loopContext) =>
        loopContext.Replace(".", "_").Replace("this_", "");

    public string GenerateInstanceFields(CodeGenerationContext context)
    {
        var code = new StringBuilder();
        var groups = GroupInstances(context);

        foreach (var group in groups.Conditional)
        {
            var name = SanitizeIdentifier(group.Key);
            code.AppendLine($"    private __if_{name}_comp: {group.First().ComponentType} | null = null;");
            code.AppendLine($"    private __if_{name}_prev = false;");
        }

        foreach (var group in groups.Loop)
        {
            var name = LoopContextName(group.Key);
            code.AppendLine($"    private __foreach_{name}_instances: Map<any, {group.First().ComponentType}> = new Map();");
        }

        foreach (var comp in groups.Static)
        {
            code.AppendLine($"    private __{comp.InstanceVar}: {comp.ComponentType} | null = null;");
        }

        return code.ToString();
    }
    
    public string GenerateChildDisposal(CodeGenerationContext context)
    {
        if (!context.ComponentInstances.Any())
            return "";

        var code = new StringBuilder();
        var groups = GroupInstances(context);

        code.AppendLine();
        code.AppendLine("    // Dispose child components (compiler-generated)");
        code.AppendLine("    __disposeChildren(): void {");

        foreach (var group in groups.Conditional)
        {
            var name = SanitizeIdentifier(group.Key);
            code.AppendLine($"        this.__if_{name}_comp?.__dispose();");
        }

        foreach (var group in groups.Loop)
        {
            var name = LoopContextName(group.Key);
            code.AppendLine($"        this.__foreach_{name}_instances.forEach(comp => comp.__dispose());");
            code.AppendLine($"        this.__foreach_{name}_instances.clear();");
        }

        foreach (var comp in groups.Static)
        {
            code.AppendLine($"        this.__{comp.InstanceVar}?.__dispose();");
        }

        code.AppendLine("    }");

        return code.ToString();
    }
    
    public string Generate(TemplateRoot template, string className)
    {
        var code = new StringBuilder();
        var context = new CodeGenerationContext
        {
            ParentVar = "container",
            ClassName = className,
            IndentLevel = 1,
            SymbolTable = _symbolTable
        };
        
        
        context.ResetVarCounter();
        
        
        code.AppendLine("public __render(container: HTMLElement): void {");
        code.AppendLine("    this.__container = container;");
        code.AppendLine("    this.__renderScheduled = false;");
        code.AppendLine("    container.innerHTML = '';");
        code.AppendLine();
        
        
        foreach (var node in template.Nodes)
        {
            code.Append(GenerateNode(node, context));
        }
        
        code.AppendLine();
        
        
        
        
        
        code.AppendLine("    if (!this.__mounted && (this as any).onMounted) {");
        code.AppendLine("        this.__mounted = true;");
        code.AppendLine("        setTimeout(() => (this as any).onMounted?.(), 0);");
        code.AppendLine("    } else if ((this as any).onUpdated) {");
        code.AppendLine("        setTimeout(() => (this as any).onUpdated?.(), 0);");
        code.AppendLine("    }");
        
        code.AppendLine("}");
        
        
        var childDisposal = GenerateChildDisposal(context);
        if (!string.IsNullOrEmpty(childDisposal))
        {
            code.Append(childDisposal);
        }
        
        
        var instanceFields = GenerateInstanceFields(context);
        if (!string.IsNullOrEmpty(instanceFields))
        {
            return instanceFields + "\n" + code.ToString();
        }
        
        return code.ToString();
    }
    
    private string GenerateNode(TemplateNode node, CodeGenerationContext context)
    {
        
        if (node is TemplateIfDirective ifDir)
        {
            return GenerateIfWithChildren(ifDir, context);
        }
        else if (node is TemplateForEachDirective forEach)
        {
            return GenerateForEachWithChildren(forEach, context);
        }
        else if (node is TemplateSwitchDirective switchDir)
        {
            return GenerateSwitchWithChildren(switchDir, context);
        }
        
        
        if (node is TemplateElement element && _staticAnalyzer.IsStatic(element))
        {
            return GenerateStaticElement(element, context);
        }
        
        
        foreach (var generator in _generators)
        {
            if (generator.CanGenerate(node))
            {
                var result = new StringBuilder(generator.Generate(node, context));
                
                
                if (node is TemplateElement elem && elem.ChildNodes.Any())
                {
                    
                    string childParent = context.ParentVar;
                    
                    
                    if (result.ToString().Contains("slotContent_"))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(result.ToString(), @"const (slotContent_\w+) = \[\]");
                        if (match.Success)
                        {
                            childParent = match.Groups[1].Value;
                        }
                    }
                    
                    else if (result.ToString().Contains("let el"))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(result.ToString(), @"let (el\d+):");
                        if (match.Success)
                        {
                            childParent = match.Groups[1].Value;
                        }
                    }
                    
                    
                    var childContext = context.Child(parentVar: childParent);
                    
                    
                    foreach (var child in elem.ChildNodes)
                    {
                        result.Append(GenerateNode(child, childContext));
                    }
                }
                
                return result.ToString();
            }
        }
        
        return "";
    }
    
    private string GenerateIfWithChildren(TemplateIfDirective ifNode, CodeGenerationContext context)
    {
        var code = new StringBuilder();
        var condition = ExpressionHelper.AddThisPrefix(ifNode.Condition, context.LoopVariables);
        var contextName = SanitizeIdentifier(condition);
        
        
        code.AppendLine($"{context.Indent()}const __if_{contextName}_current = {condition};");
        code.AppendLine($"{context.Indent()}if (__if_{contextName}_current) {{");
        
        var thenContext = context.Child(indentDelta: 1);
        thenContext.LoopContext = null;
        thenContext.ConditionalContext = condition;
        
        
        foreach (var child in ifNode.ThenNodes)
        {
            code.Append(GenerateNode(child, thenContext));
        }
        
        
        var hasConditionalComponents = context.ComponentInstances.Any(c => c.ConditionalContext == condition);
        
        if (hasConditionalComponents)
        {
            
            code.AppendLine($"{context.Indent()}}} else {{");
            code.AppendLine($"{context.Indent()}    // Dispose if was showing");
            code.AppendLine($"{context.Indent()}    if (this.__if_{contextName}_prev && this.__if_{contextName}_comp) {{");
            code.AppendLine($"{context.Indent()}        this.__if_{contextName}_comp.__dispose();");
            code.AppendLine($"{context.Indent()}        this.__if_{contextName}_comp = null;");
            code.AppendLine($"{context.Indent()}    }}");
            code.AppendLine($"{context.Indent()}}}");
            code.AppendLine($"{context.Indent()}this.__if_{contextName}_prev = __if_{contextName}_current;");
        }
        else
        {
            
            code.AppendLine($"{context.Indent()}}}");
        }
        
        
        
        
        return code.ToString();
    }
    
    private string GenerateForEachWithChildren(TemplateForEachDirective forEach, CodeGenerationContext context)
    {
        var code = new StringBuilder();
        var itemVar = forEach.ItemVariable;
        var indexVar = forEach.IndexVariable ?? "index";
        var collectionExpr = ExpressionHelper.AddThisPrefix(forEach.CollectionExpression, context.LoopVariables);
        var contextName = LoopContextName(forEach.CollectionExpression);
        
        
        var loopVars = new HashSet<string>(context.LoopVariables) { itemVar, indexVar };
        
        
        code.AppendLine($"{context.Indent()}const __new_{contextName}_map = new Map<any, any>();");
        code.AppendLine($"{context.Indent()}({collectionExpr} || []).forEach(({itemVar}, {indexVar}) => {{");
        
        var bodyContext = context.Child(indentDelta: 1, loopVariables: loopVars);
        bodyContext.ConditionalContext = null;
        bodyContext.LoopContext = forEach.CollectionExpression;
        
        foreach (var child in forEach.BodyNodes)
        {
            code.Append(GenerateNode(child, bodyContext));
        }
        
        code.AppendLine($"{context.Indent()}}});");
        
        
        var hasLoopComponents = context.ComponentInstances.Any(c => c.LoopContext == forEach.CollectionExpression);
        if (hasLoopComponents)
        {
            code.AppendLine();
            code.AppendLine($"{context.Indent()}// Dispose components no longer in collection");
            code.AppendLine($"{context.Indent()}if (this.__foreach_{contextName}_instances) {{");
            code.AppendLine($"{context.Indent()}    this.__foreach_{contextName}_instances.forEach((comp, key) => {{");
            code.AppendLine($"{context.Indent()}        if (!__new_{contextName}_map.has(key)) {{");
            code.AppendLine($"{context.Indent()}            comp.__dispose();");
            code.AppendLine($"{context.Indent()}        }}");
            code.AppendLine($"{context.Indent()}    }});");
            code.AppendLine($"{context.Indent()}    this.__foreach_{contextName}_instances = __new_{contextName}_map;");
            code.AppendLine($"{context.Indent()}}}");
        }
        
        return code.ToString();
    }
    
    private string GenerateSwitchWithChildren(TemplateSwitchDirective switchNode, CodeGenerationContext context)
    {
        var code = new StringBuilder();
        var expr = ExpressionHelper.AddThisPrefix(switchNode.Expression, context.LoopVariables);
        
        code.AppendLine($"{context.Indent()}switch ({expr}) {{");
        
        var caseContext = context.Child(indentDelta: 1);
        caseContext.ConditionalContext = null;
        caseContext.LoopContext = null;
        
        foreach (var caseNode in switchNode.Cases)
        {
            code.AppendLine($"{caseContext.Indent()}case {caseNode.Value}:");
            
            var caseBodyContext = caseContext.Child(indentDelta: 1);
            foreach (var child in caseNode.Nodes)
            {
                code.Append(GenerateNode(child, caseBodyContext));
            }
            
            code.AppendLine($"{caseBodyContext.Indent()}break;");
        }
        
        if (switchNode.DefaultCase != null)
        {
            code.AppendLine($"{caseContext.Indent()}default:");
            
            var defaultContext = caseContext.Child(indentDelta: 1);
            foreach (var child in switchNode.DefaultCase.Nodes)
            {
                code.Append(GenerateNode(child, defaultContext));
            }
        }
        
        code.AppendLine($"{context.Indent()}}}");
        
        return code.ToString();
    }
    
    private static readonly (string Token, string Replacement)[] IdentifierSanitizers =
    {
        
        ("===", "_seq_"), ("!==", "_sneq_"), (">=", "_gte_"), ("<=", "_lte_"),
        ("==", "_eq_"), ("!=", "_neq_"), ("&&", "_and_"), ("||", "_or_"),
        (".", "_"), ("this_", ""), ("!", "not_"), (" ", ""),
        (">", "_gt_"), ("<", "_lt_"),
        ("(", "_"), (")", "_"), ("[", "_"), ("]", "_"), ("{", "_"), ("}", "_"),
        ("+", "_plus_"), ("-", "_minus_"), ("*", "_mul_"), ("/", "_div_"), ("%", "_mod_"),
        ("&", "_amp_"), ("|", "_pipe_"), ("^", "_xor_"), ("~", "_not_"),
        ("?", "_q_"), (":", "_colon_")
    };

    private static string SanitizeIdentifier(string expression)
    {
        foreach (var (token, replacement) in IdentifierSanitizers)
        {
            expression = expression.Replace(token, replacement);
        }

        return expression;
    }
    
    private string GenerateStaticElement(TemplateElement element, CodeGenerationContext context)
    {
        var code = new StringBuilder();
        var elemVar = context.NextVar();
        
        
        var html = _htmlGenerator.GenerateHtml(new List<TemplateNode> { element });
        var escapedHtml = ExpressionHelper.EscapeString(html);
        
        
        var tplVar = $"{elemVar}Tpl";
        code.AppendLine($"{context.Indent()}let {tplVar} = this.__cacheStore.get('{tplVar}') as HTMLTemplateElement | undefined;");
        code.AppendLine($"{context.Indent()}if (!{tplVar}) {{");
        code.AppendLine($"{context.Indent()}    {tplVar} = document.createElement('template');");
        code.AppendLine($"{context.Indent()}    {tplVar}.innerHTML = '{escapedHtml}';");
        code.AppendLine($"{context.Indent()}    this.__cacheStore.set('{tplVar}', {tplVar});");
        code.AppendLine($"{context.Indent()}}}");
        code.AppendLine($"{context.Indent()}{context.ParentVar}.appendChild({tplVar}.content.firstElementChild!.cloneNode(true));");
        
        return code.ToString();
    }
}
