using Ric.Core.Part;

namespace Ric.Core.Inspection
{
    /// <summary>
    /// Per-inspection-run state. Replaces the scattered <c>AsyncLocal</c>
    /// slots on the legacy <c>ContextService</c> with a single ambient POCO that
    /// operators read through <see cref="InspectionContextHolder.Current"/>.
    /// </summary>
    /// <remarks>
    /// Operators cannot receive this via constructor injection because Json.Logic
    /// constructs <see cref="Json.Logic.Rule"/> instances through a
    /// <see cref="System.Text.Json.Serialization.JsonConverter"/> outside of the DI
    /// container. The accessor pattern (a single <see cref="System.Threading.AsyncLocal{T}"/>
    /// slot exposed through <see cref="InspectionContextHolder"/>) is the smallest
    /// surface that keeps operators state-free at construction while still giving
    /// hosts a per-run state container.
    /// </remarks>
    public record InspectionContext
    {
        /// <summary>
        /// Reporter for progress messages emitted by operators (e.g. "Starting GET request").
        /// Optional — when null, operator progress messages are dropped.
        /// </summary>
        public IInspectionMessageReporter? MessageReporter { get; set; }

        /// <summary>
        /// The current rule's name. Set by the inspection engine just before the rule's
        /// JsonLogic expression is evaluated; consumed by progress message formatting.
        /// </summary>
        public string? RuleName { get; set; }

        /// <summary>
        /// File-system path of the part currently being inspected. Set per-part by the
        /// inspection engine; consumed by progress message formatting.
        /// </summary>
        public string? ItemPath { get; set; }

        /// <summary>
        /// The part query backing the current rule traversal, when applicable.
        /// </summary>
        public IPartQuery? PartQuery { get; set; }

        /// <summary>
        /// The part currently under inspection, when applicable. Mutated per part
        /// within a rule's traversal.
        /// </summary>
        public Part.Part? Part { get; set; }
    }
}
