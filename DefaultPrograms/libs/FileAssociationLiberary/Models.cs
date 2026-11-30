using Microsoft.Win32;

namespace FileAssociationLibrary;

public enum AssociationType {
    FileExtension,
    UrlProtocol,
    StartMenuClient,
    MimeType
}

public enum RegistryLocation {
    System,
    SystemExtension,
    SystemProgID,
    SystemPerceivedType,
    SystemBaseClass,
    SystemAllFSObjects,
    User,
    UserExtension,
    UserProgID,
    UserPerceivedType,
    UserBaseClass,
    UserAllFSObjects,
    None,
    BothSystemAndUser
}

/// <summary>The ProgID (class key) that currently handles an extension.</summary>
public class ProgID {
    public string KeyName { get; init; } = string.Empty;
    public RegistryKey? LocationKey { get; init; }

    /// <summary>True when the ProgID comes from the user's explicit choice (UserChoice key).</summary>
    public bool IsSpad { get; init; }
    public bool NeverShowExt { get; init; }

    public override string ToString() => KeyName;
}

/// <summary>Human readable description of a file type, e.g. "Text Document".</summary>
public class FileTypeDescription {
    public FileTypeDescription() { }

    public FileTypeDescription(string? data) {
        Data = data;
    }

    /// <summary>Raw registry text; may be an indirect resource reference such as "@%SystemRoot%\system32\shell32.dll,-1".</summary>
    public string? Data { get; set; }

    public string Description {
        get {
            if (Data == null)
                return string.Empty;
            return Data.StartsWith('@')
                ? FileAssociationManager.GetResourceString(Data) ?? string.Empty
                : Data;
        }
    }

    public override string ToString() => Description;
}

/// <summary>A shell verb ("open", "edit", ...) and the command line it runs.</summary>
public class Verb {
    public Verb(string keyName, string? command) {
        KeyName = keyName;
        Command = command;
    }

    public string KeyName { get; }

    /// <summary>Null/empty for verbs that use DelegateExecute (UWP and other COM based handlers).</summary>
    public string? Command { get; }

    public override string ToString() => KeyName;
}

public class VerbList {
    public List<Verb> Verbs { get; set; } = new();
    public string? DefaultVerbKeyName { get; set; }
    public RegistryLocation HomogenousVerbsLocation { get; set; } = RegistryLocation.None;

    public Verb? DefaultVerb =>
        Verbs.LastOrDefault(verb => string.Equals(verb.KeyName, DefaultVerbKeyName, StringComparison.OrdinalIgnoreCase));

    internal bool VerbExists(string? keyName) =>
        keyName != null && Verbs.Any(verb => string.Equals(verb.KeyName, keyName, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => $"{DefaultVerbKeyName}, {Verbs.Count} verbs";
}

/// <summary>Registry information about one file extension. Everything is resolved lazily.</summary>
public class ExtensionInfo {
    private string? perceivedType;
    private FileTypeDescription? descriptionInfo;
    private VerbList? contextMenuVerbs;

    public ExtensionInfo(string extension, ProgID? progId) {
        Extension = extension;
        ProgID = progId;
    }

    public string Extension { get; }

    public ProgID? ProgID { get; }

    public string PerceivedType =>
        perceivedType ??= FileAssociationManager.GetPerceivedType(Extension) ?? string.Empty;

    public FileTypeDescription DescriptionInfo =>
        descriptionInfo ??= FileAssociationManager.GetTypeDescriptionView(this);

    public VerbList ContextMenuVerbs =>
        contextMenuVerbs ??= FileAssociationManager.GetContextMenu(this);

    public override string ToString() => Extension;
}
