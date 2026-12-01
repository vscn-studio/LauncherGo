using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace LauncherGo.Services;

internal static class WorldConfigAssembly
{
    // Read ModInfoAttribute as PE metadata. Neither a mod nor its game dependencies need to be loaded.
    public static (string Id, string Name, string? Version, string Json, string? IconPath)? Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata) return null;
        var metadata = pe.GetMetadataReader();
        if (!metadata.IsAssembly) return null;
        foreach (var handle in metadata.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attr = metadata.GetCustomAttribute(handle);
            if (attr.Constructor.Kind != HandleKind.MemberReference) continue;
            var member = metadata.GetMemberReference((MemberReferenceHandle)attr.Constructor);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (!metadata.StringComparer.Equals(type.Name, "ModInfoAttribute") ||
                !metadata.StringComparer.Equals(type.Namespace, "Vintagestory.API.Common")) continue;
            var decoded = attr.DecodeValue(new AttributeTypes());
            string? Field(string key) => decoded.NamedArguments.FirstOrDefault(a => a.Name == key).Value as string;
            if (string.Equals(Field("Side"), "client", StringComparison.OrdinalIgnoreCase) || Field("WorldConfig") is not { Length: > 0 } json) return null;
            if (decoded.FixedArguments.LastOrDefault().Value is not string id) return null;
            if (decoded.FixedArguments.Length == 1)
                id = string.Concat(id.Where(char.IsAsciiLetterOrDigit)).ToLowerInvariant();
            return (id, decoded.FixedArguments[0].Value as string ?? id, Field("Version"), json, Field("IconPath"));
        }
        return null;
    }

    private sealed class AttributeTypes : ICustomAttributeTypeProvider<PrimitiveTypeCode>
    {
        public PrimitiveTypeCode GetPrimitiveType(PrimitiveTypeCode type) => type;
        public PrimitiveTypeCode GetSystemType() => PrimitiveTypeCode.Void;
        public bool IsSystemType(PrimitiveTypeCode type) => type == PrimitiveTypeCode.Void;
        public PrimitiveTypeCode GetSZArrayType(PrimitiveTypeCode element) => PrimitiveTypeCode.Object;
        public PrimitiveTypeCode GetUnderlyingEnumType(PrimitiveTypeCode type) => PrimitiveTypeCode.Int32;
        public PrimitiveTypeCode GetTypeFromSerializedName(string name) => PrimitiveTypeCode.Int32;
        public PrimitiveTypeCode GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte kind) => PrimitiveTypeCode.Int32;
        public PrimitiveTypeCode GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte kind) => PrimitiveTypeCode.Int32;
    }
}
