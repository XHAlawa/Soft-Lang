using Soft.Compiler.Diagnostics;
using Soft.Compiler.Emit;
using Soft.Compiler.Parser;
using Soft.Compiler.Template;
using Xunit;

namespace Soft.Compiler.Tests;

public class CodeGeneratorTests
{
    private static TemplateRoot Parse(string source) =>
        new TemplateParser(new DiagnosticReporter()).Parse(source, "Component.soft");

    [Fact]
    public void TemplateCodeGenerator_emits_render_method_for_static_markup()
    {
        var code = new TemplateCodeGenerator().Generate(
            Parse("<div class=\"hero\"><p>Hello</p></div>"),
            "Sample");

        Assert.Contains("public __render(container: HTMLElement): void {", code);
        Assert.Contains("this.__container = container;", code);
        Assert.Contains("container.innerHTML = '';", code);
        Assert.Contains("let el0Tpl = this.__cacheStore.get('el0Tpl')", code);
        Assert.Contains("document.createElement('template')", code);
        Assert.Contains("el0Tpl.content.firstElementChild!.cloneNode(true)", code);
    }

    [Fact]
    public void TemplateCodeGenerator_emits_element_creation_and_interpolation()
    {
        var code = new TemplateCodeGenerator().Generate(Parse("<p>{count}</p>"), "Sample");

        Assert.Contains("const el0 = document.createElement('p') as HTMLParagraphElement;", code);
        Assert.Contains("container.appendChild(el0);", code);
        Assert.Contains("document.createTextNode(String(this.count))", code);
    }

    [Fact]
    public void TemplateCodeGenerator_emits_if_directive()
    {
        var code = new TemplateCodeGenerator().Generate(
            Parse("@if (this.show) {<p>Yes</p>}"),
            "Sample");

        Assert.Contains("const __if_show_current = this.show;", code);
        Assert.Contains("if (__if_show_current) {", code);
    }

    [Fact]
    public void TemplateCodeGenerator_emits_foreach_loop_with_loop_variables()
    {
        var code = new TemplateCodeGenerator().Generate(
            Parse("@foreach (item of this.items) {<span>{item}</span>}"),
            "Sample");

        Assert.Contains("(this.items || []).forEach((item, index) => {", code);
        Assert.Contains("document.createTextNode(String(item))", code);
    }

    [Fact]
    public void TemplateCodeGenerator_emits_switch_cases()
    {
        var code = new TemplateCodeGenerator().Generate(
            Parse("@switch (this.kind) {@case ('a') {<p>A</p>}@default {<p>D</p>}}"),
            "Sample");

        Assert.Contains("switch (this.kind) {", code);
        Assert.Contains("case 'a':", code);
        Assert.Contains("default:", code);
    }

    [Fact]
    public void TypeScriptGenerator_emits_import_class_and_render_for_minimal_component()
    {
        var unit = new SoftFileUnit
        {
            FilePath = "Counter.soft",
            ClassName = "Counter",
            CodeContent = "export class Counter extends SoftComponent {\n    count = 0;\n}",
            TemplateContent = "<div class=\"counter\">{count}</div>"
        };

        var output = new TypeScriptGenerator().Generate(unit);

        Assert.Contains("import { SoftComponent } from './SoftComponent.js';", output);
        Assert.Contains("export class Counter extends SoftComponent {", output);
        Assert.Contains("public __render(container: HTMLElement): void {", output);
        Assert.Contains("$navigate?: any;", output);
        Assert.DoesNotContain("import { __router } from './router.js';", output);
    }

    [Fact]
    public void TypeScriptGenerator_emits_route_registration_for_page()
    {
        var unit = new SoftFileUnit
        {
            FilePath = "Home.soft",
            ClassName = "Home",
            CodeContent = "export class Home extends SoftComponent {\n}",
            TemplateContent = "<div>Home</div>",
            PageRoute = "/home",
            PageMetadata = new PageMetadata { Routes = new List<string> { "/home" } }
        };

        var output = new TypeScriptGenerator().Generate(unit);

        Assert.Contains("import { __router } from './router.js';", output);
        Assert.Contains("declare const window: any;", output);
        Assert.Contains("window.SoftRouter.register('/home', Home, { canonical: true });", output);
    }
}
