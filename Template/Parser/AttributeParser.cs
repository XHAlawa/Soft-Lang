using System.Text;
using Soft.Compiler.Diagnostics;
using Soft.Compiler.Models;
using Soft.Compiler.Language;

namespace Soft.Compiler.Template.Parser;





public class AttributeParser
{
    private readonly IDiagnosticReporter _diagnosticReporter;
    
    public AttributeParser(IDiagnosticReporter diagnosticReporter)
    {
        _diagnosticReporter = diagnosticReporter;
    }
    
    public TemplateAttribute ParseAttribute(string name, string? value, string elementTag, SourceLocation location)
    {
        var attr = new TemplateAttribute
        {
            Name = name,
            Value = value,
            Location = location
        };
        
        
        if (name.StartsWith("@"))
        {
            attr.IsBinding = true;
            ParseBindingAttribute(attr, elementTag);
        }
        
        return attr;
    }
    
    private void ParseBindingAttribute(TemplateAttribute attr, string elementTag)
    {
        var name = attr.Name.Substring(1); 
        
        
        if (IsEventBinding(name))
        {
            attr.BindingKind = TemplateBindingKind.Event;
            
            var eventName = name.StartsWith("on", StringComparison.OrdinalIgnoreCase) 
                ? name.Substring(2) 
                : name;
            
            
            var modifiers = new List<string>();
            if (eventName.Contains("."))
            {
                var parts = eventName.Split('.');
                eventName = parts[0];
                modifiers.AddRange(parts.Skip(1));
            }
            
            
            var normalizedEventName = SoftEventRegistry.NormalizeEventName(eventName);
            
            if (!SoftEventRegistry.IsValidEvent(normalizedEventName))
            {
                _diagnosticReporter.Report(DiagnosticMessages.UnknownEvent(normalizedEventName, attr.Location));
            }
            
            
            foreach (var modifier in modifiers)
            {
                var normalizedModifier = modifier.ToLowerInvariant();
                
                if (!SoftEventRegistry.IsValidModifier(normalizedModifier))
                {
                    _diagnosticReporter.Report(DiagnosticMessages.InvalidEventModifier(modifier, attr.Location));
                }
                
                
                if (SoftEventRegistry.IsKeyModifier(normalizedModifier))
                {
                    var category = SoftEventRegistry.GetEventCategory(normalizedEventName);
                    if (category != "Keyboard")
                    {
                        _diagnosticReporter.Report(DiagnosticMessages.KeyModifierOnNonKeyboardEvent(modifier, normalizedEventName, attr.Location));
                    }
                }
            }
            
            
            var uniqueModifiers = modifiers.Select(m => m.ToLowerInvariant()).Distinct().ToList();
            if (uniqueModifiers.Count != modifiers.Count)
            {
                var duplicates = modifiers.GroupBy(m => m.ToLowerInvariant())
                    .Where(g => g.Count() > 1)
                    .Select(g => g.First());
                
                foreach (var duplicate in duplicates)
                {
                    _diagnosticReporter.Report(DiagnosticMessages.DuplicateEventModifier(duplicate, attr.Location));
                }
            }
            
            
            if (!SoftEventRegistry.IsValidModifierCombination(modifiers))
            {
                
                var hasPassive = modifiers.Any(m => m.ToLowerInvariant() == SoftEventRegistry.ModifierPassive);
                var hasPrevent = modifiers.Any(m => m.ToLowerInvariant() == SoftEventRegistry.ModifierPrevent);
                
                if (hasPassive && hasPrevent)
                {
                    _diagnosticReporter.Report(DiagnosticMessages.IncompatibleModifierCombination(
                        SoftEventRegistry.ModifierPassive, 
                        SoftEventRegistry.ModifierPrevent, 
                        attr.Location
                    ));
                }
            }
            
            var colonIndex = eventName.IndexOf(':');
            if (colonIndex > 0)
            {
                attr.Name = eventName.Substring(0, colonIndex);
                attr.BindingExpression = eventName.Substring(colonIndex + 1);
            }
            else
            {
                attr.Name = eventName;
                attr.BindingExpression = attr.Value;
            }
            
            
            if (modifiers.Count > 0)
            {
                
                attr.Name = $"{attr.Name}.{string.Join(".", modifiers)}";
            }
            
            return;
        }
        
        
        var nameLower = name.ToLowerInvariant();
        if (nameLower == "bind" || nameLower == "if" || nameLower == "class" || nameLower == "style" || nameLower == "disabled" || nameLower == "enabled" || nameLower == "show" || nameLower == "visible")
        {
            attr.BindingKind = nameLower switch
            {
                "bind" => TemplateBindingKind.TwoWay,
                "if" => TemplateBindingKind.Visible,
                "class" => TemplateBindingKind.PropertyExtension, 
                "style" => TemplateBindingKind.PropertyExtension, 
                "visible" => TemplateBindingKind.Visible,
                "show" => TemplateBindingKind.Visible,
                "enabled" => TemplateBindingKind.Enabled,
                "disabled" => TemplateBindingKind.PropertyExtension,
                _ => TemplateBindingKind.PropertyExtension
            };
            attr.Name = nameLower;
            attr.BindingExpression = attr.Value;
            return;
        }
        
        
        var colonIdx = name.IndexOf(':');
        if (colonIdx > 0)
        {
            var directive = name.Substring(0, colonIdx).ToLowerInvariant();
            var target = name.Substring(colonIdx + 1);
            
            attr.BindingKind = directive switch
            {
                "bind" => TemplateBindingKind.TwoWay,
                "class" => TemplateBindingKind.Class,
                "style" => TemplateBindingKind.Style,
                "visible" => TemplateBindingKind.Visible,
                "enabled" => TemplateBindingKind.Enabled,
                "disabled" => TemplateBindingKind.PropertyExtension,
                "placeholder" => TemplateBindingKind.PropertyExtension,
                "href" => TemplateBindingKind.PropertyExtension,
                "src" => TemplateBindingKind.PropertyExtension,
                _ => TemplateBindingKind.PropertyExtension
            };
            
            attr.Name = directive;
            attr.BindingExpression = target;
            return;
        }
        
        
        attr.BindingKind = TemplateBindingKind.PropertyExtension;
        attr.Name = InferPropertyFromElement(elementTag.ToLowerInvariant());
        attr.BindingExpression = name;
    }
    
    private bool IsEventBinding(string name)
    {
        
        if (name.StartsWith("on", StringComparison.OrdinalIgnoreCase))
            return true;
        
        
        var eventName = name.Contains(".") ? name.Split('.')[0] : name;
        
        
        var normalized = SoftEventRegistry.NormalizeEventName(eventName);
        return SoftEventRegistry.IsValidEvent(normalized);
    }
    
    private string InferPropertyFromElement(string tagName)
    {
        return tagName switch
        {
            "img" => "src",
            "video" => "src",
            "audio" => "src",
            "a" => "href",
            "iframe" => "src",
            _ => "textContent"
        };
    }
}
