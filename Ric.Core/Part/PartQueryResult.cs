namespace Ric.Core.Part
{
    public enum PartQueryResultKind
    {
        Missing,
        Part,
        Parts,
        Value
    }

    public sealed class PartQueryResult
    {
        private readonly object? _value;

        private PartQueryResult(PartQueryResultKind kind, object? value)
        {
            Kind = kind;
            _value = value;
        }

        public PartQueryResultKind Kind { get; }
        public Part? Part => Kind == PartQueryResultKind.Part ? (Part?)_value : null;
        public IReadOnlyList<Part>? Parts => Kind == PartQueryResultKind.Parts ? (List<Part>?)_value : null;
        public object? Value => Kind == PartQueryResultKind.Value ? _value : null;

        public static PartQueryResult Missing() => new(PartQueryResultKind.Missing, null);
        public static PartQueryResult FromPart(Part part) => new(PartQueryResultKind.Part, part ?? throw new ArgumentNullException(nameof(part)));
        public static PartQueryResult FromParts(IEnumerable<Part> parts) =>
            new(PartQueryResultKind.Parts, (parts ?? throw new ArgumentNullException(nameof(parts))).ToList());
        public static PartQueryResult FromValue(object? value) => value switch
        {
            null => Missing(),
            Part part => FromPart(part),
            List<Part> parts => new(PartQueryResultKind.Parts, parts),
            _ => new(PartQueryResultKind.Value, value)
        };

        public object? ToValue() => _value;
    }
}
