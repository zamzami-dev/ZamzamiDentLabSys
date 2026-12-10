using Application.Features.Inventory.Commands;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreateMaterialValidatorTests
{
    private readonly CreateMaterialValidator _validator;

    public CreateMaterialValidatorTests()
    {
        _validator = new CreateMaterialValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = "zirconia disc",
            Unit = "pcs",
            UnitID = 1,
            MinStockLevel = 10,
            ReorderQty = 50,
            UnitCost = 100m,
            SupplierID = 1
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyMaterialName_Fails()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = string.Empty,
            Unit = "pcs"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.MaterialName" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_MaterialNameTooShort_Fails()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = "A",
            Unit = "pcs"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.MaterialName" &&
            e.ErrorMessage.Contains("2 characters")));
    }

    [TestMethod]
    public void Validate_NegativeMinStockLevel_Fails()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = "zirconia disc",
            MinStockLevel = -5
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.MinStockLevel" &&
            e.ErrorMessage.Contains("negative")));
    }

    [TestMethod]
    public void Validate_NegativeReorderQty_Fails()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = "zirconia disc",
            ReorderQty = -10
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ReorderQty" &&
            e.ErrorMessage.Contains("negative")));
    }

    [TestMethod]
    public void Validate_NegativeUnitCost_Fails()
    {
        // Arrange
        var command = new CreateMaterialCommand(new CreateMaterialCommandData
        {
            MaterialName = "zirconia disc",
            UnitCost = -50m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.UnitCost" &&
            e.ErrorMessage.Contains("negative")));
    }
}
