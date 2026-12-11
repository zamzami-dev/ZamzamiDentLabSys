using Application.DTOs;
using Application.Features.Invoices.Commands;
using Application.Validators;
using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class RecordPaymentValidatorTests
{
    private readonly RecordPaymentValidator _validator;

    public RecordPaymentValidatorTests()
    {
        _validator = new RecordPaymentValidator();
    }

    [TestMethod]
    public void Validate_ValidCommand_Passes()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 1,
            Amount = 500m,
            Method = PaymentMethod.Cash,
            Reference = "REF-123",
            Notes = "دفعة جزئية"
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
    }

    [TestMethod]
    public void Validate_InvoiceIDZero_Fails()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 0,
            Amount = 500m,
            Method = PaymentMethod.Cash
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.InvoiceID"));
    }

    [TestMethod]
    public void Validate_AmountZero_Fails()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 1,
            Amount = 0m,
            Method = PaymentMethod.Cash
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Amount" &&
            e.ErrorMessage.Contains("greater than zero")));
    }

    [TestMethod]
    public void Validate_AmountNegative_Fails()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 1,
            Amount = -100m,
            Method = PaymentMethod.Cash
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == "Data.Amount"));
    }

    [TestMethod]
    public void Validate_InvalidPaymentMethod_Fails()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 1,
            Amount = 500m,
            Method = (PaymentMethod)999
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage.Contains("Invalid payment method")));
    }

    [TestMethod]
    public void Validate_ReferenceTooLong_Fails()
    {
        // Arrange
        var command = new RecordPaymentCommand(new CreatePaymentCommand
        {
            InvoiceID = 1,
            Amount = 500m,
            Method = PaymentMethod.Cash,
            Reference = new string('A', 101)
        });

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage.Contains("100")));
    }
}
