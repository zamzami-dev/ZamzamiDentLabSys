using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Domain.Tests;

[TestClass]
public class CaseStatusTests
{
    [TestMethod]
    public void CaseStatus_EnumValues_AreCorrect()
    {
        // Assert
        Assert.AreEqual(1, (int)CaseStatus.Received);
        Assert.AreEqual(2, (int)CaseStatus.InProgress);
        Assert.AreEqual(3, (int)CaseStatus.QC);
        Assert.AreEqual(4, (int)CaseStatus.Ready);
        Assert.AreEqual(5, (int)CaseStatus.Delivered);
        Assert.AreEqual(6, (int)CaseStatus.Cancelled);
        Assert.AreEqual(7, (int)CaseStatus.Rework);
    }

    [TestMethod]
    public void CaseStatus_CanParseFromString()
    {
        // Arrange & Act
        var status = Enum.Parse<CaseStatus>("Ready");

        // Assert
        Assert.AreEqual(CaseStatus.Ready, status);
    }

    [TestMethod]
    public void CaseStatus_AllDefinedValues_AreValid()
    {
        // Arrange
        var values = Enum.GetValues<CaseStatus>();

        // Assert
        Assert.AreEqual(7, values.Length);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.Received) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.InProgress) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.QC) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.Ready) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.Delivered) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.Cancelled) >= 0);
        Assert.IsTrue(Array.IndexOf(values, CaseStatus.Rework) >= 0);
    }
}
