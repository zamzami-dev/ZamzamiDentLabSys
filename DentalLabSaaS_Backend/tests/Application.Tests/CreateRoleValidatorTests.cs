using Application.Features.Roles;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class CreateRoleValidatorTests
{
    private readonly CreateRoleValidator _validator;

    public CreateRoleValidatorTests()
    {
        _validator = new CreateRoleValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateRoleCommand(new CreateRoleCommandData
        {
            Name = "Receptionist",
            Permissions = new List<string> { "clinics.view", "patients.view" }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyRoleName_Fails()
    {
        // Arrange
        var command = new CreateRoleCommand(new CreateRoleCommandData
        {
            Name = string.Empty,
            Permissions = new List<string> { "clinics.view" }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Name" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_RoleNameTooShort_Fails()
    {
        // Arrange
        var command = new CreateRoleCommand(new CreateRoleCommandData
        {
            Name = "A",
            Permissions = new List<string> { "clinics.view" }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Name" &&
            e.ErrorMessage.Contains("2 characters")));
    }

    [TestMethod]
    public void Validate_NullPermissions_Fails()
    {
        // Arrange
        var command = new CreateRoleCommand(new CreateRoleCommandData
        {
            Name = "Receptionist",
            Permissions = null!
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Permissions" &&
            e.ErrorMessage.Contains("required")));
    }
}
