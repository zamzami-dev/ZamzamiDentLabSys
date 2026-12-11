using Application.Features.Cash;
using Domain.Entities;
using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class CashLedgerTests
{
    private static CashTransaction Tx(CashDirection direction, decimal amount)
        => new() { Direction = direction, Amount = amount, CashAccountID = 1 };

    [TestMethod]
    public void CalculateBalance_OpeningPlusInflowsMinusOutflows()
    {
        var account = new CashAccount { OpeningBalance = 100m, Type = CashAccountType.Cash };
        var transactions = new List<CashTransaction>
        {
            Tx(CashDirection.In, 50m),
            Tx(CashDirection.In, 25m),
            Tx(CashDirection.Out, 20m)
        };

        Assert.AreEqual(155m, CashLedger.CalculateBalance(account, transactions));
    }

    [TestMethod]
    public void CalculateBalance_NoTransactions_ReturnsOpeningBalance()
    {
        var account = new CashAccount { OpeningBalance = 340.75m };
        Assert.AreEqual(340.75m, CashLedger.CalculateBalance(account, new List<CashTransaction>()));
    }

    [TestMethod]
    public void CalculateBalance_OutflowsOnly_CanReduceBelowOpening()
    {
        var account = new CashAccount { OpeningBalance = 10m };
        var transactions = new List<CashTransaction> { Tx(CashDirection.Out, 30m) };
        Assert.AreEqual(-20m, CashLedger.CalculateBalance(account, transactions));
    }

    [TestMethod]
    public void CalculateBalance_BalancedInAndOut_LeavesOpening()
    {
        var account = new CashAccount { OpeningBalance = 500m };
        var transactions = new List<CashTransaction>
        {
            Tx(CashDirection.In, 200m),
            Tx(CashDirection.Out, 200m)
        };
        Assert.AreEqual(500m, CashLedger.CalculateBalance(account, transactions));
    }
}
