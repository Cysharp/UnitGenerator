using MessagePack;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using UnitGenerator;

// no namespace
[UnitOf<int>(UnitGenerateOptions.MessagePackFormatter)]
public readonly partial struct GlobalId;

namespace UnitGenerator.MessagePackTests
{
    [UnitOf<bool>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct BoolUnit;
    [UnitOf<sbyte>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct SByteUnit;
    [UnitOf<byte>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct ByteUnit;
    [UnitOf<short>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct Int16Unit;
    [UnitOf<ushort>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct UInt16Unit;
    [UnitOf<int>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct Int32Unit;
    [UnitOf<uint>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct UInt32Unit;
    [UnitOf<long>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct Int64Unit;
    [UnitOf<ulong>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct UInt64Unit;
    [UnitOf<float>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct SingleUnit;
    [UnitOf<double>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct DoubleUnit;
    [UnitOf<decimal>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct DecimalUnit;
    [UnitOf<string>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct StringUnit;
    [UnitOf<Guid>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct GuidUnit;
    [UnitOf<DateTime>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct DateTimeUnit;
    [UnitOf<byte[]>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct BytesUnit;

    // wraps the other unit
    [UnitOf<Int32Unit>(UnitGenerateOptions.MessagePackFormatter)] public readonly partial struct NestedUnit;

    // with the other options
    [UnitOf<int>(UnitGenerateOptions.MessagePackFormatter | UnitGenerateOptions.JsonConverter | UnitGenerateOptions.Comparable | UnitGenerateOptions.Validate)]
    internal readonly partial struct ValidatedUnit
    {
        private partial void Validate()
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        }
    }

    [MessagePackObject]
    public class UnitHolder
    {
        [Key(0)] public Int32Unit Id { get; set; }
        [Key(1)] public StringUnit Name { get; set; }
        [Key(2)] public GuidUnit? NullableId { get; set; }
        [Key(3)] public GuidUnit? NullId { get; set; }
        [Key(4)] public Int32Unit[] Array { get; set; } = default!;
        [Key(5)] public List<StringUnit> List { get; set; } = default!;
        [Key(6)] public Dictionary<Int32Unit, StringUnit> Dictionary { get; set; } = default!;
    }

    public class MessagePackFormatterTest
    {
        static void Verify<TUnit, TValue>(TUnit unit, TValue value)
        {
            var bin = MessagePackSerializer.Serialize(unit);
            Assert.Equal(MessagePackSerializer.Serialize(value), bin); // same as the underlying type
            Assert.Equal(unit, MessagePackSerializer.Deserialize<TUnit>(bin));

            var writer = new ArrayBufferWriter<byte>();
            MessagePackSerializer.Serialize(writer, unit);
            Assert.Equal(bin, writer.WrittenSpan.ToArray());
            Assert.Equal(unit, MessagePackSerializer.Deserialize<TUnit>(new ReadOnlySequence<byte>(bin)));
        }

        [Fact]
        public void SameBinaryAsUnderlyingType()
        {
            Verify(new GlobalId(1000), 1000);
            Verify(new BoolUnit(true), true);
            Verify(new SByteUnit(-100), (sbyte)-100);
            Verify(new ByteUnit(200), (byte)200);
            Verify(new Int16Unit(-30000), (short)-30000);
            Verify(new UInt16Unit(60000), (ushort)60000);
            Verify(new Int32Unit(int.MinValue), int.MinValue);
            Verify(new UInt32Unit(uint.MaxValue), uint.MaxValue);
            Verify(new Int64Unit(long.MinValue), long.MinValue);
            Verify(new UInt64Unit(ulong.MaxValue), ulong.MaxValue);
            Verify(new SingleUnit(1.5f), 1.5f);
            Verify(new DoubleUnit(1.5), 1.5);
            Verify(new DecimalUnit(12.345m), 12.345m);
            Verify(new StringUnit("あいう"), "あいう");
            var guid = Guid.NewGuid();
            Verify(new GuidUnit(guid), guid);
            var now = DateTime.UtcNow;
            Verify(new DateTimeUnit(now), now);
            Verify(new NestedUnit(new Int32Unit(7)), 7);
            Verify(new ValidatedUnit(7), 7);
        }

        [Fact]
        public void Member()
        {
            var value = new UnitHolder
            {
                Id = new Int32Unit(1),
                Name = new StringUnit("foo"),
                NullableId = new GuidUnit(Guid.NewGuid()),
                NullId = null,
                Array = new[] { new Int32Unit(2), new Int32Unit(3) },
                List = new List<StringUnit> { new StringUnit("bar"), new StringUnit("baz") },
                Dictionary = new Dictionary<Int32Unit, StringUnit> { { new Int32Unit(4), new StringUnit("qux") } }
            };

            var deserialized = MessagePackSerializer.Deserialize<UnitHolder>(MessagePackSerializer.Serialize(value));
            Assert.Equal(value.Id, deserialized.Id);
            Assert.Equal(value.Name, deserialized.Name);
            Assert.Equal(value.NullableId, deserialized.NullableId);
            Assert.Null(deserialized.NullId);
            Assert.Equal(value.Array, deserialized.Array);
            Assert.Equal(value.List, deserialized.List);
            Assert.Equal(value.Dictionary, deserialized.Dictionary);
        }

        [Fact]
        public void Bytes()
        {
            var bin = MessagePackSerializer.Serialize(new BytesUnit(new byte[] { 1, 2, 3 }));
            Assert.Equal(new byte[] { 196, 3, 1, 2, 3 }, bin);
            Assert.Equal(new byte[] { 1, 2, 3 }, MessagePackSerializer.Deserialize<BytesUnit>(bin).AsPrimitive());
        }

        [Fact]
        public void ValidateOnDeserialize()
        {
            Assert.Equal(1, MessagePackSerializer.Deserialize<ValidatedUnit>(new byte[] { 1 }).AsPrimitive());
            Assert.ThrowsAny<Exception>(() => MessagePackSerializer.Deserialize<ValidatedUnit>(new byte[] { 255 })); // -1
        }
    }
}
