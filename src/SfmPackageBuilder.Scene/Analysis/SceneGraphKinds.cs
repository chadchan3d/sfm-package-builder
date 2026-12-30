namespace SfmPackageBuilder.Scene.Analysis;

// Wire values for RESULT schema version 1. They are shared by the host and the worker and must not be renumbered.

public enum SceneElementState { Concrete = 1, Stub = 2 }

public enum DmxValueType
{
    /// <summary>No type was declared or established (absent, damaged or indeterminate attributes only).</summary>
    Unknown = 0,
    Element = 1, Int32 = 2, Single = 3, Boolean = 4, String = 5, Binary = 6, Time = 7, Color = 8,
    Vector2 = 9, Vector3 = 10, Angle = 11, Vector4 = 12, Quaternion = 13, Matrix = 14
}

public enum DmxValueShape { Unknown = 0, Scalar = 1, Array = 2 }

public enum SceneAttributeState { Present = 1, Absent = 2, Damaged = 3, Indeterminate = 4 }

public enum SceneValueState
{
    Value = 1, Damaged = 2, Indeterminate = 3,
    /// <summary>The value exists but its content is not carried, for example a binary payload.</summary>
    NotCarried = 4
}

/// <summary>The role of a directed reference. <see cref="Unknown"/> is an explicit uncertainty, not an error.</summary>
public enum SceneRelationKind { Unknown = 0, Reference = 1, MaterialOwnership = 2, ChannelTarget = 3, ChannelLog = 4, LogLayer = 5 }

public enum SceneReferenceState { Concrete = 1, Stub = 2, Null = 3, Unresolved = 4, Unsupported = 5 }

public enum SceneLane { ActiveTimelineShot = 1, ActiveClipOutsideShot = 2, Bin = 3, OtherReachable = 4, Unreachable = 5, Unknown = 6 }

public enum SceneReachability { Reachable = 1, Unreachable = 2, Unknown = 3 }

public enum SceneAssociationState { Known = 1, None = 2, Unknown = 3 }

public enum SceneMapBindingState { Explicit = 1, Inherited = 2, Unknown = 3 }

public enum SceneMapUnknownReason { None = 0, EmptyDeclaration = 1, MissingDeclaration = 2, IndeterminateDeclaration = 3, Ambiguous = 4 }

public enum SceneFindingKind { Stub = 1, UnqualifiedBinary = 2, DamagedValue = 3, UnclassifiedString = 4, Unsupported = 5, Indeterminate = 6 }

public enum SceneFindingSubject { Document = 0, Element = 1, Attribute = 2, Occurrence = 3, Relation = 4, Channel = 5, MapBinding = 6 }
