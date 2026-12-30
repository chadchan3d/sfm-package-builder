namespace SfmPackageBuilder.Scene.Domain;

/// <summary>Length and SHA-256 (upper-case hex) of exactly the bytes that were analyzed.</summary>
public sealed record DmxIdentity(long Length, string Sha256);
