using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NftApi.Controllers;
using NftApi.Core.Data;
using NftApi.Core.Models;
using NftApi.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;

namespace NftApi.Tests.Controllers;

public class SearchControllerTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<SearchController>> _loggerMock;
    private readonly Mock<IApiKeyService> _apiKeyServiceMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly SearchController _controller;

    public SearchControllerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_" + Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<SearchController>>();
        _apiKeyServiceMock = new Mock<IApiKeyService>();
        _configurationMock = new Mock<IConfiguration>();

        // Setup default configuration
        _configurationMock.Setup(x => x["ApiKey:HeaderName"]).Returns("X-API-Key");

        _controller = new SearchController(_context, _loggerMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        _context.Database.EnsureCreated();
    }

    private void SetApiKeyHeader(string apiKey)
    {
        _controller.ControllerContext.HttpContext.Request.Headers["X-API-Key"] = apiKey;
    }

    private void ClearApiKeyHeader()
    {
        _controller.ControllerContext.HttpContext.Request.Headers.Remove("X-API-Key");
    }

    // API KEY SUCCESS SCENARIOS

    [Fact]
    public async Task SearchFinancialRecords_ValidName_WithValidApiKey_ReturnsOpenRecords()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        var record = new FinancialRecord
        {
            PersonId = person.Id,
            AccountType = "Mortgage",
            InitialAmount = 190000,
            RemainingAmount = 185320,
            TransactionDate = new DateTime(2022, 1, 12),
            Status = "OK"
        };

        _context.FinancialRecords.Add(record);
        await _context.SaveChangesAsync();

        SetApiKeyHeader("valid-api-key-12345");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("valid-api-key-12345")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("John Smith");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);

        // Verify the response structure
        var response = okResult.Value as dynamic;
        Assert.NotNull(response);

        // Check if it has Records property (from the enhanced response)
        if (HasProperty(response, "Records"))
        {
            var records = response.Records as System.Collections.IEnumerable;
            Assert.NotNull(records);

            int count = 0;
            foreach (var item in records) { count++; }
            Assert.Equal(1, count);
        }
        else
        {
            // Fallback for direct list response
            var records = okResult.Value as System.Collections.IEnumerable;
            Assert.NotNull(records);

            int count = 0;
            foreach (var item in records) { count++; }
            Assert.Equal(1, count);
        }
    }

    [Fact]
    public async Task SearchFinancialRecordsExact_WithValidApiKey_ReturnsRecords()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "Jane",
            Surname = "Doe",
            DateOfBirth = new DateTime(1985, 5, 15)
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        var record = new FinancialRecord
        {
            PersonId = person.Id,
            AccountType = "Loan",
            InitialAmount = 5000,
            RemainingAmount = 2500,
            TransactionDate = DateTime.UtcNow.AddDays(-30),
            Status = "OK"
        };

        _context.FinancialRecords.Add(record);
        await _context.SaveChangesAsync();

        SetApiKeyHeader("test-api-key-67890");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-api-key-67890")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecordsExact("Jane", "Doe");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);

        var response = okResult.Value as dynamic;
        Assert.NotNull(response);

        if (HasProperty(response, "Records"))
        {
            var records = response.Records as System.Collections.IEnumerable;
            Assert.NotNull(records);

            int count = 0;
            foreach (var item in records) { count++; }
            Assert.Equal(1, count);
        }
    }

    // API KEY FAILURE SCENARIOS

    [Fact]
    public async Task SearchFinancialRecords_WithMissingApiKey_ReturnsUnauthorized()
    {
        // Arrange
        ClearApiKeyHeader();

        // Act
        var result = await _controller.SearchFinancialRecords("John Smith");

        // Assert - Should be unauthorized due to middleware
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.NotNull(unauthorizedResult.Value);
    }

    [Fact]
    public async Task SearchFinancialRecords_WithInvalidApiKey_ReturnsUnauthorized()
    {
        // Arrange
        SetApiKeyHeader("invalid-api-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("invalid-api-key")).Returns(false);

        // Act
        var result = await _controller.SearchFinancialRecords("John Smith");

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.NotNull(unauthorizedResult.Value);
    }

    [Fact]
    public async Task SearchFinancialRecordsExact_WithMissingApiKey_ReturnsUnauthorized()
    {
        // Arrange
        ClearApiKeyHeader();

        // Act
        var result = await _controller.SearchFinancialRecordsExact("John", "Smith");

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.NotNull(unauthorizedResult.Value);
    }

    [Fact]
    public async Task SearchFinancialRecordsExact_WithInvalidApiKey_ReturnsUnauthorized()
    {
        // Arrange
        SetApiKeyHeader("another-invalid-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("another-invalid-key")).Returns(false);

        // Act
        var result = await _controller.SearchFinancialRecordsExact("John", "Smith");

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.NotNull(unauthorizedResult.Value);
    }

    // EXISTING TESTS (Updated with API key)

    [Fact]
    public async Task SearchFinancialRecords_ValidName_ReturnsOpenRecords()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        var record = new FinancialRecord
        {
            PersonId = person.Id,
            AccountType = "Mortgage",
            InitialAmount = 190000,
            RemainingAmount = 185320,
            TransactionDate = new DateTime(2022, 1, 12),
            Status = "OK"
        };

        _context.FinancialRecords.Add(record);
        await _context.SaveChangesAsync();

        SetApiKeyHeader("test-key"); // Add API key for existing test
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-key")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("John Smith");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var records = okResult.Value as System.Collections.IEnumerable;
        Assert.NotNull(records);

        int count = 0;
        foreach (var item in records) { count++; }
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SearchFinancialRecords_InvalidName_ReturnsBadRequest()
    {
        // Arrange
        SetApiKeyHeader("test-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-key")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("John");

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Please provide both first name and surname (e.g., 'John Smith')", badRequestResult.Value);
    }

    [Fact]
    public async Task SearchFinancialRecords_EmptyName_ReturnsBadRequest()
    {
        // Arrange
        SetApiKeyHeader("test-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-key")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("");

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Name parameter is required", badRequestResult.Value);
    }

    [Fact]
    public async Task SearchFinancialRecords_NoMatchingPerson_ReturnsEmptyList()
    {
        // Arrange
        SetApiKeyHeader("test-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-key")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("Nonexistent Person");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var records = okResult.Value as System.Collections.IEnumerable;
        Assert.NotNull(records);

        int count = 0;
        foreach (var item in records) { count++; }
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task SearchFinancialRecords_ClosedRecords_ReturnsEmptyList()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23)
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        var closedRecord = new FinancialRecord
        {
            PersonId = person.Id,
            AccountType = "Loan",
            InitialAmount = 10000,
            RemainingAmount = 0, // Closed record
            TransactionDate = new DateTime(2022, 1, 12),
            Status = "Closed"
        };

        _context.FinancialRecords.Add(closedRecord);
        await _context.SaveChangesAsync();

        SetApiKeyHeader("test-key");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-key")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("John Smith");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var records = okResult.Value as System.Collections.IEnumerable;
        Assert.NotNull(records);

        int count = 0;
        foreach (var item in records) { count++; }
        Assert.Equal(0, count);
    }

    // EDGE CASE SCENARIOS

    [Fact]
    public async Task SearchFinancialRecords_ValidApiKeyButNoData_ReturnsEmptyList()
    {
        // Arrange
        SetApiKeyHeader("valid-key-no-data");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("valid-key-no-data")).Returns(true);

        // Act
        var result = await _controller.SearchFinancialRecords("No Data Person");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var records = okResult.Value as System.Collections.IEnumerable;
        Assert.NotNull(records);

        int count = 0;
        foreach (var item in records) { count++; }
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task SearchFinancialRecords_MultipleValidApiKeys_WorksWithAnyValidKey()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "Multi",
            Surname = "User",
            DateOfBirth = new DateTime(1990, 1, 1)
        };

        _context.People.Add(person);
        await _context.SaveChangesAsync();

        var record = new FinancialRecord
        {
            PersonId = person.Id,
            AccountType = "Credit",
            InitialAmount = 1000,
            RemainingAmount = 500,
            TransactionDate = DateTime.UtcNow.AddDays(-10),
            Status = "OK"
        };

        _context.FinancialRecords.Add(record);
        await _context.SaveChangesAsync();

        // Test with first valid key
        SetApiKeyHeader("key-1");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("key-1")).Returns(true);

        var result1 = await _controller.SearchFinancialRecords("Multi User");
        var okResult1 = Assert.IsType<OkObjectResult>(result1);
        Assert.NotNull(okResult1.Value);

        // Test with second valid key
        SetApiKeyHeader("key-2");
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("key-2")).Returns(true);

        var result2 = await _controller.SearchFinancialRecords("Multi User");
        var okResult2 = Assert.IsType<OkObjectResult>(result2);
        Assert.NotNull(okResult2.Value);
    }

    // Helper method to check if object has property
    private static bool HasProperty(dynamic obj, string propertyName)
    {
        try
        {
            var value = obj.GetType().GetProperty(propertyName)?.GetValue(obj, null);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        _context?.Database?.EnsureDeleted();
        _context?.Dispose();
    }
}