using System.Text;

namespace UnitGenerator;

// MessagePack for C# v4 has no runtime tier for a type-level [MessagePackFormatter]: its own source generator compiles the attribute to a registration.
// A source generator can not see the output of other source generators, so the registration (and the parts of the formatter
// that the generator of MessagePack adds to the partial class written by hand) must be emitted here.
static class MessagePackV4Emitter
{
    // The pairs of buffers that MessagePack uses on the target frameworks before net9.0, where the formatter is requested by System.Type.
    static readonly (string Write, string Read)[] CompatibleBufferPairs =
    {
        ("CompatibleArrayPoolListWriteBuffer", "CompatibleReadOnlySpanReadBuffer"),
        ("CompatibleArrayPoolListWriteBuffer", "CompatibleReadOnlySequenceReadBuffer"),
        ("CompatibleBufferWriterWriteBuffer", "CompatibleReadOnlySpanReadBuffer"),
        ("CompatibleBufferWriterWriteBuffer", "CompatibleReadOnlySequenceReadBuffer"),
    };

    const string BufferConstraints = """
            where TWriteBuffer : struct, global::SerializerFoundation.IWriteBuffer
#if NET9_0_OR_GREATER
                , allows ref struct
#endif
            where TReadBuffer : struct, global::SerializerFoundation.IReadBuffer
#if NET9_0_OR_GREATER
                , allows ref struct
#endif
""";

    public static void EmitFormatter(StringBuilder sb, string unitTypeName, string innerTypeName)
    {
        sb.AppendLine($$"""
        // UnitGenerateOptions.MessagePackFormatter
        private sealed class {{unitTypeName}}MessagePackFormatter<TWriteBuffer, TReadBuffer> : global::MessagePack.IMessagePackFormatter<TWriteBuffer, TReadBuffer, {{unitTypeName}}>
{{BufferConstraints}}
        {
""");

        if (GetPrimitiveMethodName(innerTypeName) is { } primitive)
        {
            sb.AppendLine($$"""
            public void Initialize(global::MessagePack.MessagePackFormatterResolver resolver)
            {
            }

            public void Serialize(ref TWriteBuffer buffer, ref global::MessagePack.SerializeState state, {{unitTypeName}} value)
            {
                buffer.Write{{primitive}}(value.value);
            }

            public void Deserialize(ref TReadBuffer buffer, ref global::MessagePack.DeserializeState state, ref {{unitTypeName}} value)
            {
                value = new {{unitTypeName}}(buffer.Read{{primitive}}());
            }
""");
        }
        else
        {
            sb.AppendLine($$"""
            private global::MessagePack.IMessagePackFormatter<TWriteBuffer, TReadBuffer, {{innerTypeName}}> formatter;

            public void Initialize(global::MessagePack.MessagePackFormatterResolver resolver)
            {
                formatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, {{innerTypeName}}>();
            }

            public void Serialize(ref TWriteBuffer buffer, ref global::MessagePack.SerializeState state, {{unitTypeName}} value)
            {
                state.Enter();
                formatter.Serialize(ref buffer, ref state, value.value);
                state.Exit();
            }

            public void Deserialize(ref TReadBuffer buffer, ref global::MessagePack.DeserializeState state, ref {{unitTypeName}} value)
            {
                {{innerTypeName}} inner = default;
                state.Enter();
                formatter.Deserialize(ref buffer, ref state, ref inner);
                state.Exit();
                value = new {{unitTypeName}}(inner);
            }
""");
        }

        sb.AppendLine($$"""
        }

        private sealed class {{unitTypeName}}MessagePackFormatterFactory : global::MessagePack.MessagePackFormatterFactory
        {
#if NET9_0_OR_GREATER
            public override object CreateFormatter<TWriteBuffer, TReadBuffer>(global::System.Type type)
            {
                return type == typeof({{unitTypeName}}) ? new {{unitTypeName}}MessagePackFormatter<TWriteBuffer, TReadBuffer>() : null;
            }
#endif

            public override object CreateFormatter(global::System.Type writeBufferType, global::System.Type readBufferType, global::System.Type valueType)
            {
#if !NET9_0_OR_GREATER
                if (valueType != typeof({{unitTypeName}})) return null;
""");
        foreach (var (write, read) in CompatibleBufferPairs)
        {
            sb.AppendLine($$"""
                if (writeBufferType == typeof(global::SerializerFoundation.{{write}}) && readBufferType == typeof(global::SerializerFoundation.{{read}})) return new {{unitTypeName}}MessagePackFormatter<global::SerializerFoundation.{{write}}, global::SerializerFoundation.{{read}}>();
""");
        }
        sb.AppendLine($$"""
#endif
                return null;
            }
        }

#if UNITY_2022_3_OR_NEWER
#if UNITY_EDITOR
        [global::UnityEditor.InitializeOnLoadMethod]
#endif
        [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#else
        [global::System.Runtime.CompilerServices.ModuleInitializer]
#endif
        internal static void RegisterMessagePackFormatter()
        {
            global::MessagePack.SourceGeneratedFormatterFactory.Instance.Register<{{unitTypeName}}>(new {{unitTypeName}}MessagePackFormatterFactory());
        }

""");
    }

    // A file-local type(C# 11) does not conflict with the polyfill of others(MessagePack, PolySharp...).
    // Before C# 11, the project itself must have the attribute.
    public static void EmitModuleInitializerPolyfill(StringBuilder sb)
    {
        sb.AppendLine("""

#if !NET5_0_OR_GREATER && !UNITY_2022_3_OR_NEWER
namespace System.Runtime.CompilerServices
{
    [global::System.AttributeUsage(global::System.AttributeTargets.Method, Inherited = false)]
    file sealed class ModuleInitializerAttribute : global::System.Attribute
    {
    }
}
#endif
""");
    }

    // Same as the formatters that MessagePack generates, primitives are written directly.
    static string? GetPrimitiveMethodName(string typeName)
    {
        return typeName switch
        {
            "bool" => "Boolean",
            "char" => "Char",
            "sbyte" => "SByte",
            "byte" => "Byte",
            "short" => "Int16",
            "ushort" => "UInt16",
            "int" => "Int32",
            "uint" => "UInt32",
            "long" => "Int64",
            "ulong" => "UInt64",
            "float" => "Single",
            "double" => "Double",
            _ => null
        };
    }
}
