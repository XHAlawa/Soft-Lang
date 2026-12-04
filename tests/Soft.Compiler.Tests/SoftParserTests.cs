using Soft.Compiler.Parser;
using Xunit;

namespace Soft.Compiler.Tests;

public class SoftParserTests
{
    private const string Source = """
@Component
@Page("/home")
@State
@Prop
@importComponent Button from './Button.soft'
@Template {
<div class="page">Hi</div>
}
@Style scoped {
.page { color: red; }
}
@Code {
export class Home {
constructor(private api: ApiService) {}
}
}
""";

    private static SoftFileUnit Parse() => new SoftParser().Parse(Source, "Home.soft");

    [Fact]
    public void Parse_collects_component_page_state_and_prop_decorators()
    {
        var unit = Parse();

        Assert.Contains(unit.Decorators, d => d.Name == "Component");
        Assert.Contains(unit.Decorators, d => d.Name == "Page" && d.Argument == "/home");
        Assert.Contains(unit.Decorators, d => d.Name == "State");
        Assert.Contains(unit.Decorators, d => d.Name == "Prop");
    }

    [Fact]
    public void Parse_extracts_page_route_and_metadata()
    {
        var unit = Parse();

        Assert.Equal("/home", unit.PageRoute);
        Assert.NotNull(unit.PageMetadata);
        Assert.Equal(new[] { "/home" }, unit.PageMetadata!.Routes);
    }

    [Fact]
    public void Parse_extracts_template_style_and_code_blocks()
    {
        var unit = Parse();

        Assert.NotNull(unit.TemplateContent);
        Assert.Contains("<div class=\"page\">Hi</div>", unit.TemplateContent);

        Assert.True(unit.ScopedStyles);
        Assert.NotNull(unit.StyleContent);
        Assert.Contains(".page", unit.StyleContent);

        Assert.Equal("Home", unit.ClassName);
        Assert.NotNull(unit.CodeContent);
        Assert.Contains("export class Home", unit.CodeContent);
    }

    [Fact]
    public void Parse_resolves_component_import_and_service_dependencies()
    {
        var unit = Parse();

        var import = Assert.Single(unit.ComponentImports);
        Assert.Equal("Button", import.Alias);
        Assert.Equal("./Button.soft", import.Path);

        var dependency = Assert.Single(unit.ServiceDependencies);
        Assert.Equal("api", dependency.ParameterName);
        Assert.Equal("ApiService", dependency.ServiceType);
        Assert.False(dependency.IsOptional);
    }
}
