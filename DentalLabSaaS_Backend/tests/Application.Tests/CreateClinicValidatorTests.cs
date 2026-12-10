using Application.Features.Clinics.Commands;
using Application.Validators;
using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreateClinicValidatorTests
{
    private readonly CreateClinicValidator _validator;

    public CreateClinicValidatorTests()
    {
        _validator = new CreateClinicValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = "عيادةتبارى",
            ClinicNameAr = "عيادةتبارى",
            ContactPerson = "أحمد محمود",
            Phone = "+967-1-234567",
            Email = "info@clinic.com",
            Address = "صنعاء، شارعumbia",
            TaxNumber = "123-456-789",
            PaymentTerms = PaymentTerms.Net30,
            CreditLimit = 5000m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyClinicName_Fails()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = string.Empty
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicName" &&
            e.ErrorMessage == "Clinic name is required."));
    }

    [TestMethod]
    public void Validate_ClinicNameTooShort_Fails()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = "A"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicName" &&
            e.ErrorMessage == "Clinic name must be at least 2 characters."));
    }

    [TestMethod]
    public void Validate_ClinicNameTooLong_Fails()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = new string('A', 151)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicName" &&
            e.ErrorMessage == "Clinic name must not exceed 150 characters."));
    }

    [TestMethod]
    public void Validate_InvalidEmail_Fails()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = "عيادةتبارى",
            Email = "invalid-email"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Email" &&
            e.ErrorMessage == "Email must be a valid email address."));
    }

    [TestMethod]
    public void Validate_NegativeCreditLimit_Fails()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = "عيادةتبارى",
            CreditLimit = -100m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.CreditLimit" &&
            e.ErrorMessage == "Credit limit cannot be negative."));
    }

    [TestMethod]
    public void Validate_ZeroCreditLimit_Passes()
    {
        // Arrange
        var command = new CreateClinicCommand(new CreateClinicCommandData
        {
            ClinicName = "عيادةتبارى",
            CreditLimit = 0m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }
}
