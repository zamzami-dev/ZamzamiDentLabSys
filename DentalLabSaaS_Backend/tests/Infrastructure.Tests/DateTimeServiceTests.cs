using Infrastructure.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Infrastructure.Tests;

[TestClass]
public class DateTimeServiceTests
{
    [TestMethod]
    public void Now_IsCloseToSystemNow()
    {
        var service = new DateTimeService();
        var before = DateTime.Now;

        var value = service.Now;

        var after = DateTime.Now;
        Assert.IsTrue(value >= before.AddSeconds(-1) && value <= after.AddSeconds(1));
    }

    [TestMethod]
    public void UtcNow_IsCloseToSystemUtcNow()
    {
        var service = new DateTimeService();
        var before = DateTime.UtcNow;

        var value = service.UtcNow;

        var after = DateTime.UtcNow;
        Assert.IsTrue(value >= before.AddSeconds(-1) && value <= after.AddSeconds(1));
    }

    [TestMethod]
    public void UtcNow_MatchesKindUtc()
    {
        var value = new DateTimeService().UtcNow;
        Assert.AreEqual(DateTimeKind.Utc, value.Kind);
    }
}
