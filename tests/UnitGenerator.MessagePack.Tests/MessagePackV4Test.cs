using MessagePack;
using System;
using System.Collections.Generic;

namespace UnitGenerator.MessagePackTests
{
    public class MessagePackV4Test
    {
        // Native AOT and IL2CPP: only the registered formatters are used.
        [Fact]
        public void DefaultAot()
        {
            var options = new MessagePackSerializerOptions(MessagePackFormatterFactory.DefaultAot);

            Assert.Equal(new Int32Unit(1), RoundTrip(new Int32Unit(1), options));
            Assert.Equal(new StringUnit("foo"), RoundTrip(new StringUnit("foo"), options));
            Assert.Equal(new NestedUnit(new Int32Unit(1)), RoundTrip(new NestedUnit(new Int32Unit(1)), options));

            var holder = RoundTrip(new UnitHolder
            {
                Id = new Int32Unit(1),
                Name = new StringUnit("foo"),
                NullableId = new GuidUnit(Guid.NewGuid()),
                Array = new[] { new Int32Unit(2) },
                List = new List<StringUnit> { new StringUnit("bar") },
                Dictionary = new Dictionary<Int32Unit, StringUnit> { { new Int32Unit(4), new StringUnit("qux") } }
            }, options);
            Assert.Equal(new StringUnit("qux"), holder.Dictionary[new Int32Unit(4)]);
        }

        [Fact]
        public void DoesNotFallback()
        {
            var resolver = new MessagePackFormatterResolver(MessagePackFormatterFactory.Default) { ThrowOnLegacyFormatter = true };
            var options = new MessagePackSerializerOptions(resolver);

            Assert.Equal(new Int32Unit(1), RoundTrip(new Int32Unit(1), options));
            Assert.Equal(new StringUnit("foo"), RoundTrip(new StringUnit("foo"), options));
        }

        static T RoundTrip<T>(T value, MessagePackSerializerOptions options)
        {
            return MessagePackSerializer.Deserialize<T>(MessagePackSerializer.Serialize(value, options), options)!;
        }
    }
}
