using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Data-only migration that upserts the shade catalogue (VITA classical,
    /// Chromascop and the full VITA Toothguide / Bleachedguide 3D-MASTER) into
    /// existing databases. It never deletes rows, so historical
    /// CaseItems.ShadeID / CaseRequestItems.ShadeID references stay valid.
    /// </summary>
    public partial class AddVita3DMasterShades : Migration
    {
        private const string ManagedSystems =
            "N'VITA Classical', N'Chromascop', N'VITA 3D-Master', N'Vita 3D-Master', N'VITA Bleached 3D-Master'";

        private const string UpsertShadesSql = @"
IF OBJECT_ID(N'[ShadeGuides]', N'U') IS NOT NULL
BEGIN
    DECLARE @shades TABLE ([System] nvarchar(50) NOT NULL, [ShadeCode] nvarchar(50) NOT NULL, [Description] nvarchar(200) NULL);

    INSERT INTO @shades ([System], [ShadeCode], [Description]) VALUES
        (N'VITA Classical', N'A1', N'Reddish-brownish'),
        (N'VITA Classical', N'A2', N'Reddish-brownish'),
        (N'VITA Classical', N'A3', N'Reddish-brownish'),
        (N'VITA Classical', N'A3.5', N'Reddish-brownish'),
        (N'VITA Classical', N'A4', N'Reddish-brownish'),
        (N'VITA Classical', N'B1', N'Reddish-yellowish'),
        (N'VITA Classical', N'B2', N'Reddish-yellowish'),
        (N'VITA Classical', N'B3', N'Reddish-yellowish'),
        (N'VITA Classical', N'B4', N'Reddish-yellowish'),
        (N'VITA Classical', N'C1', N'Greyish'),
        (N'VITA Classical', N'C2', N'Greyish'),
        (N'VITA Classical', N'C3', N'Greyish'),
        (N'VITA Classical', N'C4', N'Greyish'),
        (N'VITA Classical', N'D2', N'Reddish-greyish'),
        (N'VITA Classical', N'D3', N'Reddish-greyish'),
        (N'VITA Classical', N'D4', N'Reddish-greyish'),
        (N'Chromascop', N'110', N'Very light'),
        (N'Chromascop', N'120', N'Light'),
        (N'Chromascop', N'210', N'Light yellow'),
        (N'VITA 3D-Master', N'1M1', N'Group 1 - lightest'),
        (N'VITA 3D-Master', N'1M2', N'Group 1 - lightest'),
        (N'VITA 3D-Master', N'2L1.5', N'Group 2 - light, yellowish'),
        (N'VITA 3D-Master', N'2L2.5', N'Group 2 - light, yellowish'),
        (N'VITA 3D-Master', N'2M1', N'Group 2 - light'),
        (N'VITA 3D-Master', N'2M2', N'Group 2 - light'),
        (N'VITA 3D-Master', N'2M3', N'Group 2 - light'),
        (N'VITA 3D-Master', N'2R1.5', N'Group 2 - light, reddish'),
        (N'VITA 3D-Master', N'2R2.5', N'Group 2 - light, reddish'),
        (N'VITA 3D-Master', N'3L1.5', N'Group 3 - medium, yellowish'),
        (N'VITA 3D-Master', N'3L2.5', N'Group 3 - medium, yellowish'),
        (N'VITA 3D-Master', N'3M1', N'Group 3 - medium'),
        (N'VITA 3D-Master', N'3M2', N'Group 3 - medium'),
        (N'VITA 3D-Master', N'3M3', N'Group 3 - medium'),
        (N'VITA 3D-Master', N'3R1.5', N'Group 3 - medium, reddish'),
        (N'VITA 3D-Master', N'3R2.5', N'Group 3 - medium, reddish'),
        (N'VITA 3D-Master', N'4L1.5', N'Group 4 - dark, yellowish'),
        (N'VITA 3D-Master', N'4L2.5', N'Group 4 - dark, yellowish'),
        (N'VITA 3D-Master', N'4M1', N'Group 4 - dark'),
        (N'VITA 3D-Master', N'4M2', N'Group 4 - dark'),
        (N'VITA 3D-Master', N'4M3', N'Group 4 - dark'),
        (N'VITA 3D-Master', N'4R1.5', N'Group 4 - dark, reddish'),
        (N'VITA 3D-Master', N'4R2.5', N'Group 4 - dark, reddish'),
        (N'VITA 3D-Master', N'5M1', N'Group 5 - darkest'),
        (N'VITA 3D-Master', N'5M2', N'Group 5 - darkest'),
        (N'VITA 3D-Master', N'5M3', N'Group 5 - darkest'),
        (N'VITA Bleached 3D-Master', N'0M1', N'Bleached - extra light'),
        (N'VITA Bleached 3D-Master', N'0M2', N'Bleached - extra light'),
        (N'VITA Bleached 3D-Master', N'0M3', N'Bleached - extra light');

    -- Normalise existing rows (legacy spellings such as 'Vita 3D-Master').
    UPDATE sg
    SET sg.[System] = s.[System],
        sg.[Description] = s.[Description]
    FROM [ShadeGuides] AS sg
    INNER JOIN @shades AS s ON s.[ShadeCode] = sg.[ShadeCode]
    WHERE sg.[System] IN (" + ManagedSystems + @");

    -- Add only the shades that are still missing.
    INSERT INTO [ShadeGuides] ([System], [ShadeCode], [Description])
    SELECT s.[System], s.[ShadeCode], s.[Description]
    FROM @shades AS s
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM [ShadeGuides] AS sg
        WHERE sg.[ShadeCode] = s.[ShadeCode]
          AND sg.[System] IN (" + ManagedSystems + @")
    );
END";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(UpsertShadesSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally a no-op: removing shades could break historical
            // CaseItems/CaseRequestItems rows that reference them.
        }
    }
}
