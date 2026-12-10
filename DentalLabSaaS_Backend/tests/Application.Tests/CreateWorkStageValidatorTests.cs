using Application.Features.WorkStages;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreateWorkStageValidatorTests
{
    private readonly CreateWorkStageValidator _validator;

    public CreateWorkStageValidatorTests()
    {
        _validator = new CreateWorkStageValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = "تصنيع",
            DefaultDuration = 3,
            SortOrder = 1
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyStageName_Fails()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = string.Empty
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.StageName" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_StageNameTooShort_Fails()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = "A"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.StageName" &&
            e.ErrorMessage.Contains("2 characters")));
    }

    [TestMethod]
    public void Validate_NegativeDefaultDuration_Fails()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = "تصنيع",
            DefaultDuration = -1
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.DefaultDuration" &&
            e.ErrorMessage.Contains("negative")));
    }

    [TestMethod]
    public void Validate_SortOrderZero_Fails()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = "تصنيع",
            SortOrder = 0
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.SortOrder"));
    }

    [TestMethod]
    public void Validate_SortOrder255_Passes()
    {
        // Arrange
        var command = new CreateWorkStageCommand(new CreateWorkStageCommandData
        {
            StageName = "تصنيع",
            SortOrder = 255
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
    }
}
