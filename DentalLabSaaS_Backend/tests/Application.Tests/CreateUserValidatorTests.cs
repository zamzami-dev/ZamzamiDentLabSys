using Application.Features.Users;
using Application.Validators;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Application.Tests;

[TestClass]
public class CreateUserValidatorTests
{
    private readonly CreateUserValidator _validator;

    public CreateUserValidatorTests()
    {
        _validator = new CreateUserValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "receptionist1",
            Password = "Admin@123",
            FullName = "موظف استقبال",
            Email = "reception@lab.com",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_EmptyUsername_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = string.Empty,
            Password = "Admin@123",
            FullName = "موظف استقبال",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Username" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_UsernameTooShort_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "ab",
            Password = "Admin@123",
            FullName = "موظف استقبال",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Username" &&
            e.ErrorMessage.Contains("3 characters")));
    }

    [TestMethod]
    public void Validate_EmptyPassword_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "receptionist1",
            Password = string.Empty,
            FullName = "موظف استقبال",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Password" &&
            e.ErrorMessage.Contains("required")));
    }

    [TestMethod]
    public void Validate_PasswordTooShort_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "receptionist1",
            Password = "123",
            FullName = "موظف استقبال",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Password" &&
            e.ErrorMessage.Contains("6 characters")));
    }

    [TestMethod]
    public void Validate_InvalidEmail_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "receptionist1",
            Password = "Admin@123",
            FullName = "موظف استقبال",
            Email = "invalid-email",
            RoleId = 2
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Email" &&
            e.ErrorMessage.Contains("valid email")));
    }

    [TestMethod]
    public void Validate_RoleIdZero_Fails()
    {
        // Arrange
        var command = new CreateUserCommand(new CreateUserCommandData
        {
            Username = "receptionist1",
            Password = "Admin@123",
            FullName = "موظف استقبال",
            RoleId = 0
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.RoleId" &&
            e.ErrorMessage.Contains("required")));
    }
}
