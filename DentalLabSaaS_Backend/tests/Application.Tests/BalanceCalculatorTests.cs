using Application.Features.Balances;
using Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class BalanceCalculatorTests
{
    // ---------- Aging buckets ----------

    [DataTestMethod]
    [DataRow(0, 100)]
    [DataRow(15, 100)]
    [DataRow(30, 100)]
    public void AddAgingBucket_UpTo30Days_GoesToCurrent(int days, int amount)
    {
        var value = (decimal)amount;
        var result = BalanceCalculator.AddAgingBucket(days, value, 0, 0, 0, 0);
        Assert.AreEqual(value, result.Current);
        Assert.AreEqual(0m, result.Days31To60);
        Assert.AreEqual(0m, result.Days61To90);
        Assert.AreEqual(0m, result.Over90);
    }

    [DataTestMethod]
    [DataRow(31)]
    [DataRow(45)]
    [DataRow(60)]
    public void AddAgingBucket_31To60Days_GoesToSecondBucket(int days)
    {
        var result = BalanceCalculator.AddAgingBucket(days, 250m, 0, 0, 0, 0);
        Assert.AreEqual(0m, result.Current);
        Assert.AreEqual(250m, result.Days31To60);
        Assert.AreEqual(0m, result.Days61To90);
        Assert.AreEqual(0m, result.Over90);
    }

    [DataTestMethod]
    [DataRow(61)]
    [DataRow(75)]
    [DataRow(90)]
    public void AddAgingBucket_61To90Days_GoesToThirdBucket(int days)
    {
        var result = BalanceCalculator.AddAgingBucket(days, 400m, 0, 0, 0, 0);
        Assert.AreEqual(0m, result.Current);
        Assert.AreEqual(0m, result.Days31To60);
        Assert.AreEqual(400m, result.Days61To90);
        Assert.AreEqual(0m, result.Over90);
    }

    [DataTestMethod]
    [DataRow(91)]
    [DataRow(365)]
    public void AddAgingBucket_Over90Days_GoesToOver90(int days)
    {
        var result = BalanceCalculator.AddAgingBucket(days, 500m, 0, 0, 0, 0);
        Assert.AreEqual(0m, result.Current);
        Assert.AreEqual(0m, result.Days31To60);
        Assert.AreEqual(0m, result.Days61To90);
        Assert.AreEqual(500m, result.Over90);
    }

    [TestMethod]
    public void AddAgingBucket_AccumulatesOntoExistingBuckets()
    {
        var result = BalanceCalculator.AddAgingBucket(10, 50m, 10m, 20m, 30m, 40m);
        Assert.AreEqual(60m, result.Current);
        Assert.AreEqual(20m, result.Days31To60);
        Assert.AreEqual(30m, result.Days61To90);
        Assert.AreEqual(40m, result.Over90);
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-100)]
    public void AddAgingBucket_NonPositiveAmount_IsIgnored(int amount)
    {
        var result = BalanceCalculator.AddAgingBucket(120, amount, 1m, 2m, 3m, 4m);
        Assert.AreEqual(1m, result.Current);
        Assert.AreEqual(2m, result.Days31To60);
        Assert.AreEqual(3m, result.Days61To90);
        Assert.AreEqual(4m, result.Over90);
    }

    // ---------- Custody remaining ----------

    [TestMethod]
    public void CustodyRemaining_SubtractsSpentAndReturnedForSameCustody()
    {
        var custody = new Custody { CustodyID = 1, Amount = 1000m };
        var settlements = new List<CustodySettlement>
        {
            new() { CustodyID = 1, AmountSpent = 200m, AmountReturned = 100m },
            new() { CustodyID = 1, AmountSpent = 50m, AmountReturned = 50m },
            // Belongs to another custody and must be ignored.
            new() { CustodyID = 2, AmountSpent = 9999m, AmountReturned = 9999m }
        };

        Assert.AreEqual(600m, BalanceCalculator.CustodyRemaining(custody, settlements));
    }

    [TestMethod]
    public void CustodyRemaining_NoSettlements_ReturnsFullAmount()
    {
        var custody = new Custody { CustodyID = 5, Amount = 750m };
        Assert.AreEqual(750m, BalanceCalculator.CustodyRemaining(custody, Array.Empty<CustodySettlement>()));
    }

    [TestMethod]
    public void CustodyRemaining_OverSettled_CanGoNegative()
    {
        var custody = new Custody { CustodyID = 7, Amount = 100m };
        var settlements = new List<CustodySettlement>
        {
            new() { CustodyID = 7, AmountSpent = 80m, AmountReturned = 60m }
        };
        Assert.AreEqual(-40m, BalanceCalculator.CustodyRemaining(custody, settlements));
    }
}
