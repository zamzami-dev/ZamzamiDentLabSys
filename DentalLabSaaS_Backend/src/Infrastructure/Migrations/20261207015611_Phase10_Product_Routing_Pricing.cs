using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase10_Product_Routing_Pricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CaseSteps_CaseItems_CaseItemItemID",
                table: "CaseSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_TechnicianPricingPolicies_CaseTypes_CaseTypeID",
                table: "TechnicianPricingPolicies");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_CaseItemItemID",
                table: "CaseSteps");

            // Preserve the existing product link before the legacy shadow column is dropped.
            migrationBuilder.Sql(
                "UPDATE CaseSteps SET ItemID = CaseItemItemID WHERE ItemID IS NULL AND CaseItemItemID IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "CaseItemItemID",
                table: "CaseSteps");

            migrationBuilder.RenameColumn(
                name: "CaseTypeID",
                table: "TechnicianPricingPolicies",
                newName: "ProductID");

            migrationBuilder.RenameIndex(
                name: "IX_TechnicianPricingPolicies_CaseTypeID",
                table: "TechnicianPricingPolicies",
                newName: "IX_TechnicianPricingPolicies_ProductID");

            migrationBuilder.AddColumn<int>(
                name: "ProductCategoryID",
                table: "TechnicianPricingPolicies",
                type: "int",
                nullable: true);

            // Legacy case-type policies become product policies when a product name matches;
            // unmatched policies are deactivated instead of silently applying to every product.
            migrationBuilder.Sql(@"
DECLARE @legacy TABLE (PolicyID int, CaseTypeID int);
INSERT INTO @legacy (PolicyID, CaseTypeID)
SELECT PolicyID, ProductID FROM TechnicianPricingPolicies WHERE ProductID IS NOT NULL;

UPDATE TechnicianPricingPolicies SET ProductID = NULL WHERE ProductID IS NOT NULL;

UPDATE pp
SET pp.ProductID = matched.ProductID
FROM TechnicianPricingPolicies pp
JOIN @legacy l ON l.PolicyID = pp.PolicyID
CROSS APPLY (
    SELECT TOP 1 p.ProductID
    FROM CaseTypes ct
    JOIN Products p ON (p.LabID = pp.LabID OR p.LabID IS NULL) AND p.IsDeleted = 0
    WHERE ct.CaseTypeID = l.CaseTypeID
      AND (p.ProductName LIKE '%' + ct.Name + '%' OR ct.Name LIKE '%' + p.ProductName + '%')
    ORDER BY CASE WHEN p.ProductName = ct.Name THEN 0 ELSE 1 END, p.ProductID
) matched;

UPDATE pp
SET pp.IsActive = 0,
    pp.Notes = ISNULL(pp.Notes + ' | ', '') + 'Legacy case-type policy; no matching product. Reassign manually.'
FROM TechnicianPricingPolicies pp
JOIN @legacy l ON l.PolicyID = pp.PolicyID
WHERE pp.ProductID IS NULL;

-- Deactivate duplicates that collapse onto the same scope after the mapping.
;WITH dup AS (
    SELECT PolicyID,
           ROW_NUMBER() OVER (
               PARTITION BY TechnicianID, ProductID, ProductCategoryID, StageTypeID
               ORDER BY PolicyID) AS rn
    FROM TechnicianPricingPolicies
    WHERE IsDeleted = 0
)
UPDATE pp
SET pp.IsActive = 0,
    pp.Notes = ISNULL(pp.Notes + ' | ', '') + 'Duplicate after legacy migration.'
FROM TechnicianPricingPolicies pp
JOIN dup d ON d.PolicyID = pp.PolicyID
WHERE d.rn > 1;
");

            migrationBuilder.AddColumn<int>(
                name: "CaseItemID",
                table: "CaseStageLogs",
                type: "int",
                nullable: true);

            // Attach existing wage logs to the case item of their step.
            migrationBuilder.Sql(
                "UPDATE l SET CaseItemID = s.ItemID FROM CaseStageLogs l JOIN CaseSteps s ON s.StepID = l.CaseStepID WHERE l.CaseItemID IS NULL AND s.ItemID IS NOT NULL;");

            migrationBuilder.CreateTable(
                name: "ProductStages",
                columns: table => new
                {
                    ProductStageID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    StageTypeID = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<byte>(type: "tinyint", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductStages", x => x.ProductStageID);
                    table.ForeignKey(
                        name: "FK_ProductStages_Products_ProductID",
                        column: x => x.ProductID,
                        principalTable: "Products",
                        principalColumn: "ProductID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductStages_WorkStageTypes_StageTypeID",
                        column: x => x.StageTypeID,
                        principalTable: "WorkStageTypes",
                        principalColumn: "StageTypeID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianPricingPolicies_ProductCategoryID",
                table: "TechnicianPricingPolicies",
                column: "ProductCategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_ItemID",
                table: "CaseSteps",
                column: "ItemID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_CaseItemID",
                table: "CaseStageLogs",
                column: "CaseItemID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductStages_ProductID_SortOrder",
                table: "ProductStages",
                columns: new[] { "ProductID", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductStages_ProductID_StageTypeID",
                table: "ProductStages",
                columns: new[] { "ProductID", "StageTypeID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductStages_StageTypeID",
                table: "ProductStages",
                column: "StageTypeID");

            migrationBuilder.AddForeignKey(
                name: "FK_CaseStageLogs_CaseItems_CaseItemID",
                table: "CaseStageLogs",
                column: "CaseItemID",
                principalTable: "CaseItems",
                principalColumn: "ItemID");

            migrationBuilder.AddForeignKey(
                name: "FK_CaseSteps_CaseItems_ItemID",
                table: "CaseSteps",
                column: "ItemID",
                principalTable: "CaseItems",
                principalColumn: "ItemID");

            migrationBuilder.AddForeignKey(
                name: "FK_TechnicianPricingPolicies_ProductCategories_ProductCategoryID",
                table: "TechnicianPricingPolicies",
                column: "ProductCategoryID",
                principalTable: "ProductCategories",
                principalColumn: "CategoryID");

            migrationBuilder.AddForeignKey(
                name: "FK_TechnicianPricingPolicies_Products_ProductID",
                table: "TechnicianPricingPolicies",
                column: "ProductID",
                principalTable: "Products",
                principalColumn: "ProductID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CaseStageLogs_CaseItems_CaseItemID",
                table: "CaseStageLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_CaseSteps_CaseItems_ItemID",
                table: "CaseSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_TechnicianPricingPolicies_ProductCategories_ProductCategoryID",
                table: "TechnicianPricingPolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_TechnicianPricingPolicies_Products_ProductID",
                table: "TechnicianPricingPolicies");

            migrationBuilder.DropTable(
                name: "ProductStages");

            migrationBuilder.DropIndex(
                name: "IX_TechnicianPricingPolicies_ProductCategoryID",
                table: "TechnicianPricingPolicies");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_ItemID",
                table: "CaseSteps");

            migrationBuilder.DropIndex(
                name: "IX_CaseStageLogs_CaseItemID",
                table: "CaseStageLogs");

            migrationBuilder.DropColumn(
                name: "ProductCategoryID",
                table: "TechnicianPricingPolicies");

            migrationBuilder.DropColumn(
                name: "CaseItemID",
                table: "CaseStageLogs");

            migrationBuilder.RenameColumn(
                name: "ProductID",
                table: "TechnicianPricingPolicies",
                newName: "CaseTypeID");

            migrationBuilder.RenameIndex(
                name: "IX_TechnicianPricingPolicies_ProductID",
                table: "TechnicianPricingPolicies",
                newName: "IX_TechnicianPricingPolicies_CaseTypeID");

            migrationBuilder.AddColumn<int>(
                name: "CaseItemItemID",
                table: "CaseSteps",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE CaseSteps SET CaseItemItemID = ItemID WHERE ItemID IS NOT NULL;");

            migrationBuilder.Sql(
                "UPDATE TechnicianPricingPolicies SET CaseTypeID = NULL WHERE CaseTypeID IS NOT NULL AND CaseTypeID NOT IN (SELECT CaseTypeID FROM CaseTypes);");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_CaseItemItemID",
                table: "CaseSteps",
                column: "CaseItemItemID");

            migrationBuilder.AddForeignKey(
                name: "FK_CaseSteps_CaseItems_CaseItemItemID",
                table: "CaseSteps",
                column: "CaseItemItemID",
                principalTable: "CaseItems",
                principalColumn: "ItemID");

            migrationBuilder.AddForeignKey(
                name: "FK_TechnicianPricingPolicies_CaseTypes_CaseTypeID",
                table: "TechnicianPricingPolicies",
                column: "CaseTypeID",
                principalTable: "CaseTypes",
                principalColumn: "CaseTypeID");
        }
    }
}
