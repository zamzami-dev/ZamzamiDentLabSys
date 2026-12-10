using Application.Features.Patients;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreatePatientValidatorTests
{
    private readonly CreatePatientValidator _validator;

    public CreatePatientValidatorTests()
    {
        _validator = new CreatePatientValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            Phone = "+967-1-234567",
            ClinicID = 1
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
        var command = new CreatePatientCommand(new CreatePatientCommandData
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
    public void Validate_EmptyLastName_Fails()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "أحمد",
            LastName = string.Empty
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.LastName" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_FirstNameTooShort_Fails()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "A",
            LastName = "محمد"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.FirstName" &&
            e.ErrorMessage.Contains("2 characters")));
    }

    [TestMethod]
    public void Validate_PhoneTooLong_Fails()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            Phone = new string('1', 31)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Phone"));
    }

    [TestMethod]
    public void Validate_DateOfBirthInFuture_Fails()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            DateOfBirth = DateTime.Today.AddDays(1)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.DateOfBirth" &&
            e.ErrorMessage.Contains("future")));
    }

    [TestMethod]
    public void Validate_ClinicIDZero_Fails()
    {
        // Arrange
        var command = new CreatePatientCommand(new CreatePatientCommandData
        {
            FirstName = "أحمد",
            LastName = "محمد",
            ClinicID = 0
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicID"));
    }
}
