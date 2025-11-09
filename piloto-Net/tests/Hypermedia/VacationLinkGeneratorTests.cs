using Xunit;
using VacationApi.Hypermedia;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;

namespace Tests.Hypermedia;

/// <summary>
/// EN: Unit tests for Link domain model and LinkRelationship constants.
/// EN: VacationLinkGenerator requires HttpContext so it's tested in integration tests.
/// ES: Tests unitarios para el modelo de dominio Link y constantes LinkRelationship.
/// ES: VacationLinkGenerator requiere HttpContext así que se testea en tests de integración.
/// </summary>
public class HypermediaModelsTests
{
    #region Link Smart Constructor

    [Fact]
    public void Link_Create_WithValidInputs_ReturnsRight()
    {
        // Arrange
        var href = "https://api.example.com/resource";
        var rel = "self";
        var method = "GET";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsRight);
        result.IfRight(link =>
        {
            Assert.Equal(href, link.Href);
            Assert.Equal(rel, link.Rel);
            Assert.Equal(method, link.Method);
        });
    }

    [Fact]
    public void Link_Create_WithEmptyHref_ReturnsLeft()
    {
        // Arrange
        var href = "";
        var rel = "self";
        var method = "GET";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsLeft);
        result.IfLeft(error =>
        {
            Assert.Contains("href", error.Message.ToLowerInvariant());
        });
    }

    [Fact]
    public void Link_Create_WithInvalidUri_ReturnsLeft()
    {
        // Arrange
        var href = "not a valid uri";
        var rel = "self";
        var method = "GET";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsLeft);
        result.IfLeft(error =>
        {
            Assert.Contains("Invalid URI", error.Message);
        });
    }

    [Fact]
    public void Link_Create_WithEmptyRel_ReturnsLeft()
    {
        // Arrange
        var href = "https://api.example.com/resource";
        var rel = "";
        var method = "GET";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsLeft);
        result.IfLeft(error =>
        {
            Assert.Contains("rel", error.Message.ToLowerInvariant());
        });
    }

    [Fact]
    public void Link_Create_WithInvalidHttpMethod_ReturnsLeft()
    {
        // Arrange
        var href = "https://api.example.com/resource";
        var rel = "self";
        var method = "INVALID";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsLeft);
        result.IfLeft(error =>
        {
            Assert.Contains("Invalid HTTP method", error.Message);
        });
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public void Link_Create_WithValidHttpMethods_ReturnsRight(string method)
    {
        // Arrange
        var href = "https://api.example.com/resource";
        var rel = "self";

        // Act
        var result = Link.Create(href, rel, method);

        // Assert
        Assert.True(result.IsRight);
        result.IfRight(link =>
        {
            Assert.Equal(method, link.Method);
        });
    }

    [Fact]
    public void Link_CreateUnsafe_WithValidInputs_CreatesLink()
    {
        // Arrange
        var href = "https://api.example.com/resource";
        var rel = "self";
        var method = "GET";

        // Act
        var link = Link.CreateUnsafe(href, rel, method);

        // Assert
        Assert.NotNull(link);
        Assert.Equal(href, link.Href);
        Assert.Equal(rel, link.Rel);
        Assert.Equal(method, link.Method);
    }

    #endregion

    #region LinkRelationship Constants

    [Fact]
    public void LinkRelationship_Self_IsWellDefined()
    {
        Assert.Equal("self", LinkRelationship.Self);
    }

    [Fact]
    public void LinkRelationship_Cancel_IsWellDefined()
    {
        Assert.Equal("cancel", LinkRelationship.Cancel);
    }

    [Fact]
    public void LinkRelationship_CancelWeek_IsWellDefined()
    {
        Assert.Equal("cancel-week", LinkRelationship.CancelWeek);
    }

    [Fact]
    public void LinkRelationship_ViewAllocations_IsWellDefined()
    {
        Assert.Equal("view-allocations", LinkRelationship.ViewAllocations);
    }

    [Fact]
    public void LinkRelationship_AllocateDay_IsWellDefined()
    {
        Assert.Equal("allocate-day", LinkRelationship.AllocateDay);
    }

    [Fact]
    public void LinkRelationship_AllocateWeek_IsWellDefined()
    {
        Assert.Equal("allocate-week", LinkRelationship.AllocateWeek);
    }

    [Fact]
    public void LinkRelationship_CheckDuplicates_IsWellDefined()
    {
        Assert.Equal("check-duplicates", LinkRelationship.CheckDuplicates);
    }

    [Fact]
    public void LinkRelationship_CheckConstraints_IsWellDefined()
    {
        Assert.Equal("check-constraints", LinkRelationship.CheckConstraints);
    }

    [Fact]
    public void LinkRelationship_Bootstrap_IsWellDefined()
    {
        Assert.Equal("bootstrap", LinkRelationship.Bootstrap);
    }

    [Fact]
    public void LinkRelationship_AuditTrail_IsWellDefined()
    {
        Assert.Equal("audit-trail", LinkRelationship.AuditTrail);
    }

    #endregion

    #region Link Immutability

    [Fact]
    public void Link_IsImmutable_RecordEquality()
    {
        // Arrange
        var link1 = Link.CreateUnsafe("https://api.example.com/resource", "self", "GET");
        var link2 = Link.CreateUnsafe("https://api.example.com/resource", "self", "GET");
        var link3 = Link.CreateUnsafe("https://api.example.com/other", "self", "GET");

        // Assert
        Assert.Equal(link1, link2); // Same values => equal
        Assert.NotEqual(link1, link3); // Different href => not equal
    }

    #endregion
}
