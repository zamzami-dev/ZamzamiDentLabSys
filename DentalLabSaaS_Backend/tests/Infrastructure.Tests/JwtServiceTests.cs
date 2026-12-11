using Domain.Entities;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;

namespace Infrastructure.Tests;

[TestClass]
public class JwtServiceTests
{
    private const string SecretKey = "ThisIsA_TestOnly_SigningKey_AtLeast32BytesLong!";

    private static JwtService CreateService(out IConfiguration configuration)
    {
        configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = SecretKey,
                ["Jwt:Issuer"] = "unit-test-issuer",
                ["Jwt:Audience"] = "unit-test-audience"
            })
            .Build();

        return new JwtService(configuration);
    }

    private static User CreateUser()
        => new()
        {
            Id = 42,
            UserName = "admin",
            Email = "admin@example.com",
            FullName = "Admin User",
            RoleId = 1,
            LabID = 7,
            Role = new Role { Name = "Admin" }
        };

    [TestMethod]
    public void GenerateToken_ReturnsNonEmptyToken()
    {
        var service = CreateService(out _);

        var token = service.GenerateToken(CreateUser(), new[] { "invoices.view" });

        Assert.IsFalse(string.IsNullOrWhiteSpace(token));
        Assert.AreEqual(2, token.Count(c => c == '.'), "A JWT must have three dot-separated parts.");
    }

    [TestMethod]
    public void GenerateToken_EmbedsUserAndLabClaims()
    {
        var service = CreateService(out _);

        var token = service.GenerateToken(CreateUser(), new[] { "invoices.view", "cases.create" });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.IsTrue(jwt.Claims.Any(c => c.Value == "42"), "The user id claim is missing.");
        Assert.AreEqual("7", jwt.Claims.First(c => c.Type == "LabId").Value);
        Assert.IsTrue(jwt.Claims.Any(c => c.Value == "Admin"), "The role claim is missing.");
        CollectionAssert.AreEquivalent(
            new[] { "invoices.view", "cases.create" },
            jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value).ToList());
    }

    [TestMethod]
    public void GenerateToken_DeduplicatesPermissions()
    {
        var service = CreateService(out _);

        var token = service.GenerateToken(CreateUser(), new[] { "invoices.view", "invoices.view", " " });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.AreEqual(1, jwt.Claims.Count(c => c.Type == "permission"));
    }

    [TestMethod]
    public void GenerateToken_FallsBackToRoleId_WhenRoleNameMissing()
    {
        var service = CreateService(out _);
        var user = CreateUser();
        user.Role = null!;
        user.RoleId = (int)Domain.Enums.UserRole.Technician;

        var token = service.GenerateToken(user, Array.Empty<string>());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.IsTrue(jwt.Claims.Any(c => c.Value == "Technician"), "The fallback role claim is missing.");
    }

    [TestMethod]
    public void ValidateToken_AcceptsTokenItGenerated()
    {
        var service = CreateService(out _);

        var token = service.GenerateToken(CreateUser(), Array.Empty<string>());

        Assert.IsTrue(service.ValidateToken(token));
    }

    [TestMethod]
    public void ValidateToken_RejectsTamperedToken()
    {
        var service = CreateService(out _);
        var token = service.GenerateToken(CreateUser(), Array.Empty<string>());
        var tampered = token[..^4] + "AAAA";

        Assert.IsFalse(service.ValidateToken(tampered));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("not-a-jwt")]
    public void ValidateToken_RejectsGarbage(string token)
    {
        var service = CreateService(out _);
        Assert.IsFalse(service.ValidateToken(token));
    }

    [TestMethod]
    public void ValidateToken_RejectsTokenSignedWithDifferentKey()
    {
        var service = CreateService(out var config);
        var token = service.GenerateToken(CreateUser(), Array.Empty<string>());

        var otherConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "A_Completely_Different_Key_That_Is_Long_Enough!!",
                ["Jwt:Issuer"] = config["Jwt:Issuer"],
                ["Jwt:Audience"] = config["Jwt:Audience"]
            })
            .Build();

        Assert.IsFalse(new JwtService(otherConfig).ValidateToken(token));
    }

    [TestMethod]
    public void GenerateRefreshToken_IsRandomAndBase64Of32Bytes()
    {
        var service = CreateService(out _);

        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        Assert.AreNotEqual(first, second);
        var bytes = Convert.FromBase64String(first);
        Assert.AreEqual(32, bytes.Length);
    }
}
