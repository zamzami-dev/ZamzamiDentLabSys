using Application.Features.Cases;
using Domain.Entities;
using Domain.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Application.Tests;

[TestClass]
public class CaseStatusCalculatorTests
{
    private static CaseStep Step(StepStatus status, bool isQc = false, bool? qcPassed = null)
        => new()
        {
            Status = status,
            StageType = new WorkStageType { IsQCStage = isQc },
            QCPassed = qcPassed
        };

    private static Case BuildCase(CaseStatus status, params CaseStep[] steps)
        => new()
        {
            Status = status,
            CaseSteps = new List<CaseStep>(steps)
        };

    [TestMethod]
    public void Delivered_IsNeverChanged()
    {
        var entity = BuildCase(CaseStatus.Delivered, Step(StepStatus.InProgress));
        Assert.AreEqual(CaseStatus.Delivered, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void Cancelled_IsNeverChanged()
    {
        var entity = BuildCase(CaseStatus.Cancelled, Step(StepStatus.InProgress, isQc: true));
        Assert.AreEqual(CaseStatus.Cancelled, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void NoSteps_KeepsExistingStatus()
    {
        var entity = BuildCase(CaseStatus.InProgress);
        Assert.AreEqual(CaseStatus.InProgress, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void AllStepsPending_IsReceived()
    {
        var entity = BuildCase(CaseStatus.InProgress, Step(StepStatus.Pending), Step(StepStatus.Pending));
        Assert.AreEqual(CaseStatus.Received, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void InProgressNonQcStep_IsInProgress()
    {
        var entity = BuildCase(CaseStatus.Received, Step(StepStatus.InProgress), Step(StepStatus.Pending));
        Assert.AreEqual(CaseStatus.InProgress, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void InProgressQcStep_IsQc()
    {
        var entity = BuildCase(CaseStatus.InProgress,
            Step(StepStatus.Done),
            Step(StepStatus.InProgress, isQc: true));
        Assert.AreEqual(CaseStatus.QC, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void FailedQc_AlwaysForcesRework()
    {
        var entity = BuildCase(CaseStatus.InProgress,
            Step(StepStatus.Done, isQc: true, qcPassed: false),
            Step(StepStatus.InProgress));
        Assert.AreEqual(CaseStatus.Rework, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void AllDoneWithPassedQc_IsReady()
    {
        var entity = BuildCase(CaseStatus.InProgress,
            Step(StepStatus.Done),
            Step(StepStatus.Done, isQc: true, qcPassed: true));
        Assert.AreEqual(CaseStatus.Ready, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void AllDoneWithUnresolvedQc_IsQc()
    {
        var entity = BuildCase(CaseStatus.InProgress,
            Step(StepStatus.Done),
            Step(StepStatus.Done, isQc: true, qcPassed: null));
        Assert.AreEqual(CaseStatus.QC, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void AllDoneWithoutQcStep_IsReady()
    {
        var entity = BuildCase(CaseStatus.InProgress,
            Step(StepStatus.Done),
            Step(StepStatus.Skipped));
        Assert.AreEqual(CaseStatus.Ready, CaseStatusCalculator.Calculate(entity));
    }

    [TestMethod]
    public void PartiallyDone_IsInProgress()
    {
        var entity = BuildCase(CaseStatus.Received,
            Step(StepStatus.Done),
            Step(StepStatus.Pending));
        Assert.AreEqual(CaseStatus.InProgress, CaseStatusCalculator.Calculate(entity));
    }
}
