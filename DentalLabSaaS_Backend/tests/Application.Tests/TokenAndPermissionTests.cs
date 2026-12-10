using Application.Common.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace Application.Tests;

[TestClass]
public class TokenHasherTests
{
    [TestMethod]
    public void Hash_SameInput_ProducesSameValue()
    {
        var first = TokenHasher.Hash("refresh-token-123");
        var second = TokenHasher.Hash("refresh-token-123");
        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void Hash_DifferentInput_ProducesDifferentValue()
    {
        Assert.AreNotEqual(TokenHasher.Hash("token-a"), TokenHasher.Hash("token-b"));
    }

    [TestMethod]
    public void Hash_UsesSha256HexOfKnownValue()
    {
        // SHA256("abc") = ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad
        Assert.AreEqual(
            "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
            TokenHasher.Hash("abc"));
    }

    [TestMethod]
    public void Hash_NeverReturnsThePlainToken()
    {
        const string token = "visible-secret-token";
        var hash = TokenHasher.Hash(token);
        Assert.AreNotEqual(token, hash);
        Assert.IsFalse(hash.Contains(token));
    }
}

[TestClass]
public class PermissionCatalogTests
{
    [TestMethod]
    public void FullAccess_IsWildcard()
    {
        Assert.AreEqual("*", PermissionCatalog.FullAccess);
        Assert.AreEqual("permission", PermissionCatalog.ClaimType);
    }

    [TestMethod]
    public void AllKeys_AreUnique()
    {
        var duplicates = PermissionCatalog.AllKeys
            .GroupBy(k => k)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.AreEqual(0, duplicates.Count, $"Duplicated permission keys: {string.Join(", ", duplicates)}");
    }

    [TestMethod]
    public void EveryGroupPermission_IsPartOfAll()
    {
        var flat = PermissionCatalog.Groups.SelectMany(g => g.Permissions).Select(p => p.Key).ToList();
        CollectionAssert.AreEquivalent(PermissionCatalog.AllKeys.ToList(), flat);
    }

    [TestMethod]
    public void IsValid_AcceptsKnownKeysAndWildcard()
    {
        Assert.IsTrue(PermissionCatalog.IsValid(PermissionCatalog.FullAccess));
        Assert.IsTrue(PermissionCatalog.IsValid("invoices.view"));
        Assert.IsTrue(PermissionCatalog.IsValid("balances.view"));
    }

    [TestMethod]
    public void IsValid_RejectsUnknownOrProtectedValues()
    {
        Assert.IsFalse(PermissionCatalog.IsValid("invoices.deleteAll"));
        Assert.IsFalse(PermissionCatalog.IsValid(""));
        Assert.IsFalse(PermissionCatalog.IsValid("not.a.permission"));
    }

    [TestMethod]
    public void Normalize_DropsUnknownAndWhitespace()
    {
        var result = PermissionCatalog.Normalize(new[] { " invoices.view ", "unknown.key", "", "   ", "invoices.view" });

        CollectionAssert.AreEqual(new[] { "invoices.view" }, result);
    }

    [TestMethod]
    public void Normalize_WildcardCollapsesEverythingElse()
    {
        var result = PermissionCatalog.Normalize(new[] { "invoices.view", "*", "cases.create" });

        CollectionAssert.AreEqual(new[] { "*" }, result);
    }

    [TestMethod]
    public void Normalize_Null_ReturnsEmptyList()
    {
        Assert.AreEqual(0, PermissionCatalog.Normalize(null).Count);
    }
}
