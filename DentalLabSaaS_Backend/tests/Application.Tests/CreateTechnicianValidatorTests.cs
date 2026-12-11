using Application.Features.Technicians;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Application.Tests;

[TestClass]
public class CreateTechnicianValidatorTests
{
    private readonly CreateTechnicianValidator _validator;

    public CreateTechnicianValidatorTests()
    {
        _validator = new CreateTechnicianValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateTechnicianCommand(new CreateTechnicianCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            Specialization = "صناعات أسنان",
            Phone = "+967-1-234567",
            Email = "tech@lab.com",
            HourlyRate = 50m,
            HiredAt = DateTime.Today.AddMonths(-6)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyFirstName_Fails()
    {
        // Arrange
        var command = new CreateTechnicianCommand(new CreateTechnicianCommandData
        {
            FirstName = string.Empty,
            LastName = "محمد"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.FirstName" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_InvalidEmail_Fails()
    {
        // Arrange
        var command = new CreateTechnicianCommand(new CreateTechnicianCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            Email = "invalid-email"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Email" &&
            e.ErrorMessage.Contains("valid email")));
    }

    [TestMethod]
    public void Validate_NegativeHourlyRate_Fails()
    {
        // Arrange
        var command = new CreateTechnicianCommand(new CreateTechnicianCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            HourlyRate = -10m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.HourlyRate" &&
            e.ErrorMessage.Contains("negative")));
    }

    [TestMethod]
    public void Validate_HiredAtInFuture_Fails()
    {
        // Arrange
        var command = new CreateTechnicianCommand(new CreateTechnicianCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            HiredAt = DateTime.Today.AddDays(1)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.HiredAt" &&
            e.ErrorMessage.Contains("future")));
    }
}
