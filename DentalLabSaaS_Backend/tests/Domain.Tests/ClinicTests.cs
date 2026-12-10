using Domain.Entities;
using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Domain.Tests;

[TestClass]
public class ClinicTests
{
    [TestMethod]
    public void Clinic_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var clinic = new Clinic();

        // Assert
        Assert.AreEqual(string.Empty, clinic.ClinicName);
        Assert.AreEqual(PaymentTerms.Net30, clinic.PaymentTerms);
        Assert.AreEqual(0m, clinic.CreditLimit);
        Assert.AreEqual(0m, clinic.BalanceDue);
        Assert.IsFalse(clinic.PortalEnabled);
        Assert.IsTrue(clinic.IsActive);
        Assert.IsFalse(clinic.IsDeleted);
        Assert.IsTrue(clinic.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        Assert.IsTrue(clinic.UpdatedAt > DateTime.UtcNow.AddMinutes(-1));
        Assert.IsNotNull(clinic.Dentists);
        Assert.IsNotNull(clinic.Patients);
        Assert.IsNotNull(clinic.Cases);
        Assert.IsNotNull(clinic.Invoices);
    }

    [TestMethod]
    public void Clinic_CanSetCustomValues()
    {
        // Arrange & Act
        var clinic = new Clinic
        {
            LabID = 1,
            ClinicName = "عيادةتبارى",
            ClinicNameAr = "عيادةتبارى",
            ContactPerson = "أحمد محمود",
            Phone = "+967-1-234567",
            Email = "info@clinic.com",
            Address = "صنعاء، شارعumbia",
            TaxNumber = "123-456-789",
            PaymentTerms = PaymentTerms.Net15,
            CreditLimit = 5000m,
            BalanceDue = 1200m,
            PortalEnabled = true,
            IsActive = true
        };

        // Assert
        Assert.AreEqual(1, clinic.LabID);
        Assert.AreEqual("عيادةتبارى", clinic.ClinicName);
        Assert.AreEqual("عيادةتبارى", clinic.ClinicNameAr);
        Assert.AreEqual("أحمد محمود", clinic.ContactPerson);
        Assert.AreEqual("+967-1-234567", clinic.Phone);
        Assert.AreEqual("info@clinic.com", clinic.Email);
        Assert.AreEqual(PaymentTerms.Net15, clinic.PaymentTerms);
        Assert.AreEqual(5000m, clinic.CreditLimit);
        Assert.AreEqual(1200m, clinic.BalanceDue);
        Assert.IsTrue(clinic.PortalEnabled);
        Assert.IsTrue(clinic.IsActive);
    }
}
