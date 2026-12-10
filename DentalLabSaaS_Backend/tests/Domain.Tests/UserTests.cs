using Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Domain.Tests;

[TestClass]
public class UserTests
{
    [TestMethod]
    public void User_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var user = new User();

        // Assert
        Assert.AreEqual(string.Empty, user.FullName);
        Assert.AreEqual(0m, user.MonthlySalary);
        Assert.IsTrue(user.IsActive);
        Assert.IsFalse(user.IsDeleted);
        Assert.IsTrue(user.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
        Assert.IsTrue(user.UpdatedAt > DateTime.UtcNow.AddMinutes(-1));
        Assert.IsNotNull(user.CreatedCases);
        Assert.IsNotNull(user.CreatedInvoices);
        Assert.IsNotNull(user.ReceivedPayments);
        Assert.IsNotNull(user.Notifications);
    }

    [TestMethod]
    public void User_CanSetCustomValues()
    {
        // Arrange & Act
        var user = new User
        {
            LabID = 1,
            UserName = "admin",
            FullName = "المدير العام",
            RoleId = 1,
            MonthlySalary = 50000m,
            IsActive = true
        };

        // Assert
        Assert.AreEqual(1, user.LabID);
        Assert.AreEqual("admin", user.UserName);
        Assert.AreEqual("المدير العام", user.FullName);
        Assert.AreEqual(1, user.RoleId);
        Assert.AreEqual(50000m, user.MonthlySalary);
        Assert.IsTrue(user.IsActive);
    }
}
