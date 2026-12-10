using Application.Features.Invoices.Commands;
using Application.Validators;
using CreateInvoiceLineCommand = Application.DTOs.CreateInvoiceLineCommand;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class CreateInvoiceValidatorTests
{
    private readonly CreateInvoiceValidator _validator;

    public CreateInvoiceValidatorTests()
    {
        _validator = new CreateInvoiceValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand
                {
                    Description = " zirconia crown",
                    Quantity = 1,
                    UnitPrice = 500m
                }
            }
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
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 0,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand { Description = "Test", Quantity = 1, UnitPrice = 100m }
            }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.ClinicID"));
    }

    [TestMethod]
    public void Validate_DueDateInPast_Fails()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(-1),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand { Description = "Test", Quantity = 1, UnitPrice = 100m }
            }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.DueDate" &&
            e.ErrorMessage.Contains("المستقبل")));
    }

    [TestMethod]
    public void Validate_EmptyLines_Fails()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>()
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Lines" &&
            e.ErrorMessage.Contains("بند واحد على الأقل")));
    }

    [TestMethod]
    public void Validate_LineWithEmptyDescription_Fails()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand { Description = string.Empty, Quantity = 1, UnitPrice = 100m }
            }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage.Contains("الوصف مطلوب")));
    }

    [TestMethod]
    public void Validate_LineWithZeroQuantity_Fails()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand { Description = "Test", Quantity = 0, UnitPrice = 100m }
            }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage.Contains("أكبر من صفر")));
    }

    [TestMethod]
    public void Validate_LineWithNegativeUnitPrice_Fails()
    {
        // Arrange
        var command = new CreateInvoiceCommand(new CreateInvoiceCommandData
        {
            ClinicID = 1,
            DueDate = DateTime.Today.AddDays(30),
            Lines = new List<CreateInvoiceLineCommand>
            {
                new CreateInvoiceLineCommand { Description = "Test", Quantity = 1, UnitPrice = -50m }
            }
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage.Contains("صفر أو أكبر")));
    }
}
