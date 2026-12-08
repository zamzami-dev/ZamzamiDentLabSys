using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.Common.Shades
{
    /// <summary>A single shade in a VITA shade guide.</summary>
    public sealed record VitaShade(string Code, string Description);

    /// <summary>
    /// Canonical VITA shade catalogues used by the request and case forms.
    /// <see cref="All"/> holds the 26 natural shades of the VITA Toothguide
    /// 3D-MASTER in official order (lightness group, then hue L/M/R, then chroma).
    /// <see cref="Bleached"/> holds the three VITA Bleachedguide 3D-MASTER shades.
    /// </summary>
    public static class Vita3DMasterShades
    {
        public const string SystemName = "VITA 3D-Master";
        public const string BleachedSystemName = "VITA Bleached 3D-Master";

        public static IReadOnlyList<VitaShade> All { get; } = new List<VitaShade>
        {
            new("1M1", "Group 1 - lightest"),
            new("1M2", "Group 1 - lightest"),

            new("2L1.5", "Group 2 - light, yellowish"),
            new("2L2.5", "Group 2 - light, yellowish"),
            new("2M1", "Group 2 - light"),
            new("2M2", "Group 2 - light"),
            new("2M3", "Group 2 - light"),
            new("2R1.5", "Group 2 - light, reddish"),
            new("2R2.5", "Group 2 - light, reddish"),

            new("3L1.5", "Group 3 - medium, yellowish"),
            new("3L2.5", "Group 3 - medium, yellowish"),
            new("3M1", "Group 3 - medium"),
            new("3M2", "Group 3 - medium"),
            new("3M3", "Group 3 - medium"),
            new("3R1.5", "Group 3 - medium, reddish"),
            new("3R2.5", "Group 3 - medium, reddish"),

            new("4L1.5", "Group 4 - dark, yellowish"),
            new("4L2.5", "Group 4 - dark, yellowish"),
            new("4M1", "Group 4 - dark"),
            new("4M2", "Group 4 - dark"),
            new("4M3", "Group 4 - dark"),
            new("4R1.5", "Group 4 - dark, reddish"),
            new("4R2.5", "Group 4 - dark, reddish"),

            new("5M1", "Group 5 - darkest"),
            new("5M2", "Group 5 - darkest"),
            new("5M3", "Group 5 - darkest")
        };

        public static IReadOnlyList<VitaShade> Bleached { get; } = new List<VitaShade>
        {
            new("0M1", "Bleached - extra light"),
            new("0M2", "Bleached - extra light"),
            new("0M3", "Bleached - extra light")
        };

        private static readonly Dictionary<string, int> OrderByCode = All
            .Concat(Bleached)
            .Select((shade, index) => (shade.Code, index))
            .ToDictionary(item => item.Code, item => item.index, StringComparer.OrdinalIgnoreCase);

        /// <summary>Returns the official position of a shade, or a large value for unknown codes.</summary>
        public static int OrderOf(string? shadeCode) =>
            shadeCode != null && OrderByCode.TryGetValue(shadeCode, out var index)
                ? index
                : int.MaxValue;
    }
}
