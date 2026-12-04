namespace Soft.Compiler.Language;






public static class SoftEventRegistry
{
    #region Event Categories
    
    
    
    
    public static readonly string[] MouseEvents = new[]
    {
        "click", "dblclick", "mousedown", "mouseup", "mousemove", "mouseover", "mouseout",
        "mouseenter", "mouseleave", "contextmenu"
    };
    
    
    
    
    public static readonly string[] PointerEvents = new[]
    {
        "pointerdown", "pointerup", "pointermove", "pointercancel", "pointerover", "pointerout",
        "pointerenter", "pointerleave", "gotpointercapture", "lostpointercapture"
    };
    
    
    
    
    public static readonly string[] KeyboardEvents = new[]
    {
        "keydown", "keyup", "keypress"
    };
    
    
    
    
    public static readonly string[] FocusEvents = new[]
    {
        "focus", "blur", "focusin", "focusout"
    };
    
    
    
    
    public static readonly string[] FormEvents = new[]
    {
        "submit", "reset", "change", "input"
    };
    
    
    
    
    public static readonly string[] ClipboardEvents = new[]
    {
        "copy", "cut", "paste"
    };
    
    
    
    
    public static readonly string[] WheelEvents = new[]
    {
        "wheel"
    };
    
    
    
    
    public static readonly string[] TouchEvents = new[]
    {
        "touchstart", "touchend", "touchmove", "touchcancel"
    };
    
    
    
    
    public static readonly string[] DragDropEvents = new[]
    {
        "drag", "dragstart", "dragend", "dragenter", "dragover", "dragleave", "drop"
    };
    
    
    
    
    public static readonly string[] AnimationEvents = new[]
    {
        "animationstart", "animationend", "animationiteration"
    };
    
    
    
    
    public static readonly string[] TransitionEvents = new[]
    {
        "transitionstart", "transitionend", "transitioncancel", "transitionrun"
    };
    
    
    
    
    public static readonly string[] MediaEvents = new[]
    {
        "abort", "canplay", "canplaythrough", "durationchange", "emptied", "ended",
        "error", "loadeddata", "loadedmetadata", "loadstart", "pause", "play", "playing",
        "progress", "ratechange", "seeked", "seeking", "stalled", "suspend", "timeupdate",
        "volumechange", "waiting"
    };
    
    
    
    
    public static readonly string[] WindowEvents = new[]
    {
        "resize", "scroll", "load", "beforeunload", "unload", "hashchange", "popstate"
    };
    
    
    
    
    public static readonly string[] HistoryEvents = new[]
    {
        "popstate"
    };
    
    
    
    
    public static readonly string[] NavigationEvents = new[]
    {
        "navigate"
    };
    
    
    
    
    public static readonly string[] DocumentEvents = new[]
    {
        "readystatechange", "DOMContentLoaded", "beforeprint", "afterprint"
    };
    
    
    
    
    public static readonly string[] SelectionEvents = new[]
    {
        "selectstart", "selectionchange"
    };
    
    
    
    
    public static readonly string[] CompositionEvents = new[]
    {
        "compositionstart", "compositionupdate", "compositionend"
    };
    
    
    
    
    public static readonly string[] InputEvents = new[]
    {
        "beforeinput", "input"
    };
    
    
    
    
    public static readonly string[] ImageEvents = new[]
    {
        "load", "error"
    };
    
    
    
    
    public static readonly string[] ErrorEvents = new[]
    {
        "error"
    };
    
    
    
    
    public static readonly string[] ProgressEvents = new[]
    {
        "loadstart", "progress", "load", "abort", "error", "loadend"
    };
    
    #endregion
    
    #region All Events
    
    
    
    
    public static readonly string[] AllEvents = MouseEvents
        .Concat(PointerEvents)
        .Concat(KeyboardEvents)
        .Concat(FocusEvents)
        .Concat(FormEvents)
        .Concat(ClipboardEvents)
        .Concat(WheelEvents)
        .Concat(TouchEvents)
        .Concat(DragDropEvents)
        .Concat(AnimationEvents)
        .Concat(TransitionEvents)
        .Concat(MediaEvents)
        .Concat(WindowEvents)
        .Concat(HistoryEvents)
        .Concat(NavigationEvents)
        .Concat(DocumentEvents)
        .Concat(SelectionEvents)
        .Concat(CompositionEvents)
        .Concat(InputEvents)
        .Concat(ImageEvents)
        .Concat(ErrorEvents)
        .Concat(ProgressEvents)
        .Distinct()
        .ToArray();
    
    #endregion
    
    #region Event Modifiers
    
    
    
    
    public const string ModifierStop = "stop";
    
    
    
    
    public const string ModifierPrevent = "prevent";
    
    
    
    
    public const string ModifierCapture = "capture";
    
    
    
    
    public const string ModifierOnce = "once";
    
    
    
    
    public const string ModifierPassive = "passive";
    
    
    
    
    public const string ModifierSelf = "self";
    
    #endregion
    
    #region Key Modifiers
    
    
    
    
    public static readonly string[] KeyModifiers = new[]
    {
        "enter", "tab", "esc", "escape", "space", "up", "down", "left", "right",
        "delete", "backspace", "insert", "home", "end", "pageup", "pagedown"
    };
    
    
    
    
    public static readonly string[] SystemKeyModifiers = new[]
    {
        "ctrl", "shift", "alt", "meta", "exact"
    };
    
    #endregion
    
    #region All Modifiers
    
    
    
    
    public static readonly string[] AllModifiers = new[]
    {
        ModifierStop, ModifierPrevent, ModifierCapture, ModifierOnce, ModifierPassive, ModifierSelf
    };
    
    
    
    
    public static readonly string[] AllKeyModifiers = KeyModifiers.Concat(SystemKeyModifiers).ToArray();
    
    #endregion
    
    #region Validation Methods
    
    
    
    
    public static bool IsValidEvent(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            return false;
        
        var normalized = eventName.ToLowerInvariant();
        return AllEvents.Contains(normalized);
    }
    
    
    
    
    public static bool IsValidModifier(string modifier)
    {
        if (string.IsNullOrWhiteSpace(modifier))
            return false;
        
        var normalized = modifier.ToLowerInvariant();
        return AllModifiers.Contains(normalized) || AllKeyModifiers.Contains(normalized);
    }
    
    
    
    
    public static bool IsDomEventModifier(string modifier)
    {
        if (string.IsNullOrWhiteSpace(modifier))
            return false;
        
        var normalized = modifier.ToLowerInvariant();
        return AllModifiers.Contains(normalized);
    }
    
    
    
    
    public static bool IsKeyModifier(string modifier)
    {
        if (string.IsNullOrWhiteSpace(modifier))
            return false;
        
        var normalized = modifier.ToLowerInvariant();
        return AllKeyModifiers.Contains(normalized);
    }
    
    
    
    
    
    public static bool IsValidModifierCombination(List<string> modifiers)
    {
        if (modifiers == null || modifiers.Count == 0)
            return true;
        
        var uniqueModifiers = modifiers.Select(m => m.ToLowerInvariant()).Distinct().ToList();
        
        
        if (uniqueModifiers.Count != modifiers.Count)
            return false;
        
        
        var hasPassive = uniqueModifiers.Contains(ModifierPassive);
        var hasPrevent = uniqueModifiers.Contains(ModifierPrevent);
        
        
        if (hasPassive && hasPrevent)
            return false;
        
        return true;
    }
    
    
    
    
    public static string? GetEventCategory(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            return null;
        
        var normalized = eventName.ToLowerInvariant();
        
        if (MouseEvents.Contains(normalized)) return "Mouse";
        if (PointerEvents.Contains(normalized)) return "Pointer";
        if (KeyboardEvents.Contains(normalized)) return "Keyboard";
        if (FocusEvents.Contains(normalized)) return "Focus";
        if (FormEvents.Contains(normalized)) return "Form";
        if (ClipboardEvents.Contains(normalized)) return "Clipboard";
        if (WheelEvents.Contains(normalized)) return "Wheel";
        if (TouchEvents.Contains(normalized)) return "Touch";
        if (DragDropEvents.Contains(normalized)) return "DragDrop";
        if (AnimationEvents.Contains(normalized)) return "Animation";
        if (TransitionEvents.Contains(normalized)) return "Transition";
        if (MediaEvents.Contains(normalized)) return "Media";
        if (WindowEvents.Contains(normalized)) return "Window";
        if (HistoryEvents.Contains(normalized)) return "History";
        if (NavigationEvents.Contains(normalized)) return "Navigation";
        if (DocumentEvents.Contains(normalized)) return "Document";
        if (SelectionEvents.Contains(normalized)) return "Selection";
        if (CompositionEvents.Contains(normalized)) return "Composition";
        if (InputEvents.Contains(normalized)) return "Input";
        if (ImageEvents.Contains(normalized)) return "Image";
        if (ErrorEvents.Contains(normalized)) return "Error";
        if (ProgressEvents.Contains(normalized)) return "Progress";
        
        return null;
    }
    
    
    
    
    public static bool IsEventCompatibleWithModifier(string eventName, string modifier)
    {
        if (!IsValidEvent(eventName) || !IsValidModifier(modifier))
            return false;
        
        var normalizedModifier = modifier.ToLowerInvariant();
        
        
        if (IsKeyModifier(normalizedModifier))
        {
            var category = GetEventCategory(eventName);
            return category == "Keyboard";
        }
        
        return true;
    }
    
    #endregion
    
    #region Event Name Normalization
    
    
    
    
    
    public static string NormalizeEventName(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            return eventName;
        
        var normalized = eventName.ToLowerInvariant();
        
        
        if (normalized.StartsWith("on"))
        {
            normalized = normalized.Substring(2);
        }
        
        return normalized;
    }
    
    #endregion
    
    #region Directive Generation
    
    
    
    
    public static string ToDirective(string eventName)
    {
        var normalized = NormalizeEventName(eventName);
        return $"@{normalized}";
    }
    
    #endregion
}
