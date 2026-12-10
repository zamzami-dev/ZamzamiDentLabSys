using Application.Features.Products.Commands;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreateProductValidatorTests
{
    private readonly CreateProductValidator _validator;

    public CreateProductValidatorTests()
    {
        _validator = new CreateProductValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = "ZRC-001",
            ProductName = "zirconia crown",
            Material = "zirconia",
            BasePrice = 500m,
            TurnaroundDays = 7,
            CategoryID = 1,
            UnitID = 1
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyProductCode_Fails()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = string.Empty,
            ProductName = "zirconia crown"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ProductCode" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_EmptyProductName_Fails()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = "ZRC-001",
            ProductName = string.Empty
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ProductName" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_ProductNameTooShort_Fails()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = "ZRC-001",
            ProductName = "A"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ProductName" &&
            e.ErrorMessage.Contains("2 characters")));
    }

    [TestMethod]
    public void Validate_NegativeBasePrice_Fails()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = "ZRC-001",
            ProductName = "zirconia crown",
            BasePrice = -100m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.BasePrice" &&
            e.ErrorMessage.Contains("negative")));
    }

    [TestMethod]
    public void Validate_CategoryIDZero_Fails()
    {
        // Arrange
        var command = new CreateProductCommand(new CreateProductCommandData
        {
            ProductCode = "ZRC-001",
            ProductName = "zirconia crown",
            CategoryID = 0
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.CategoryID"));
    }
}
