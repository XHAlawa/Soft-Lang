namespace Soft.Compiler.Template;

public enum TemplateNodeKind
{
    Root,
    Element,
    Text,
    Interpolation,
    
    
    TextBinding,
    ValueBinding,
    ClassBinding,
    StyleBinding,
    AttributeBinding,
    
    
    IfDirective,
    ElseIfDirective,
    ElseDirective,
    ForEachDirective,
    SwitchDirective,
    CaseDirective,
    DefaultDirective,
    SlotDirective,
    
    
    VisibleDirective,
    EnabledDirective,
    
    
    EventBinding,
    
    
    ComponentReference,
    
    
    PropertyExtension,
    
    
    LocalizationDirective
}
