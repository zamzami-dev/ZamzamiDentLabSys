using Application.Features.Clinics.Commands;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class UpdateClinicValidatorTests
{
    private readonly UpdateClinicValidator _validator;

    public UpdateClinicValidatorTests()
    {
        _validator = new UpdateClinicValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new UpdateClinicCommand(new UpdateClinicCommandData
        {
            ClinicID = 1,
            ClinicName = "عيادةتبارى محدثة",
            ClinicNameAr = "عيادةتبارى محدثة",
            ContactPerson = "أحمد محمود محدث",
            Phone = "+967-1-234567",
            Email = "info@clinic.com",
            Address = "صنعاء، شارعumbia",
            TaxNumber = "123-456-789",
            CreditLimit = 5000m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_ClinicIDZero_Fails()
    {
        // Arrange
        var command = new UpdateClinicCommand(new UpdateClinicCommandData
        {
            ClinicID = 0,
            ClinicName = "عيادةتبارى"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicID"));
    }

    [TestMethod]
    public void Validate_EmptyClinicName_Fails()
    {
        // Arrange
        var command = new UpdateClinicCommand(new UpdateClinicCommandData
        {
            ClinicID = 1,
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
    public void Validate_NegativeCreditLimit_Fails()
    {
        // Arrange
        var command = new UpdateClinicCommand(new UpdateClinicCommandData
        {
            ClinicID = 1,
            ClinicName = "عيادةتبارى",
            CreditLimit = -50m
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.CreditLimit" &&
            e.ErrorMessage == "Credit limit cannot be negative."));
    }
}
