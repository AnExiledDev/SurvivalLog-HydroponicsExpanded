using System.Globalization;

namespace HydroponicsExpanded.Core;

/// <summary>What the buttons on the game's planting windows ask for: "count|3" or "details|-1", after <see cref="Prefix"/>.</summary>
public abstract record RackPageCommand
{
    public const string Prefix = "slmod|growrack|";

    /// <summary>The web view lost the page script.</summary>
    public sealed record NoScript : RackPageCommand;

    /// <summary>Sow this many plants.</summary>
    public sealed record Sow(int Count) : RackPageCommand;

    /// <summary>Show the crop this many places further on the rack.</summary>
    public sealed record Turn(int By) : RackPageCommand;

    public static RackPageCommand? Parse(string? message)
    {
        if (message == null || !message.StartsWith(Prefix, System.StringComparison.Ordinal)) return null;

        var parts = message[Prefix.Length..].Split('|');

        if (parts is ["noscript"]) return new NoScript();
        if (parts.Length != 2 || !int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)) return null;

        return parts[0] switch
        {
            "count" => new Sow(number),
            "details" when number is 1 or -1 => new Turn(number),
            _ => null,
        };
    }
}
