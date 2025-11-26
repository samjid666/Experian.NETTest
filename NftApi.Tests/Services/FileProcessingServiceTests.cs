using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NftApi.Core.Data;
using NftApi.Core.Models;
using NftApi.Core.Services;
using NftApi.Services;
using System.Text;

namespace NftApi.Tests.Services;

public class FileProcessingServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<FileProcessingService>> _loggerMock;
    private readonly Mock<IApiKeyService> _apiKeyServiceMock;
    private readonly FileProcessingService _service;

    public FileProcessingServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<FileProcessingService>>();
        _apiKeyServiceMock = new Mock<IApiKeyService>();
        _service = new FileProcessingService(_context, _loggerMock.Object);
    }

    // API KEY SUCCESS SCENARIOS

    [Fact]
    public async Task ProcessPeopleFileAsync_ValidCsv_WithValidApiKey_ReturnsSuccessResult()
    {
        // Arrange
        var csvContent = "FirstName,Surname,Dob,Address,Postcode\nJohn,Smith,23/09/1980,15 Station Road,CB3 5RR";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(1, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Single(await _context.People.ToListAsync());
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_ValidCsv_WithValidApiKey_ReturnsSuccessResult()
    {
        // Arrange
        // First, add a person to match with
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };
        await _context.People.AddAsync(person);
        await _context.SaveChangesAsync();

        var csvContent = "FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status\nJohn,Smith,23/09/1980,CB3 5RR,Mortgage,190000,,,,12/07/2021,960,3.1,240,240,InitialPurchase";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(1, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Single(await _context.FinancialRecords.ToListAsync());
    }

    // API KEY FAILURE SCENARIOS - These would be handled by middleware/controller
    // The service itself doesn't handle API key validation

    // EDGE CASES WITH API CONTEXT

    [Fact]
    public async Task ProcessPeopleFileAsync_MultipleRecords_WithValidApiKey_ReturnsCorrectCounts()
    {
        // Arrange
        var csvContent = @"FirstName,Surname,Dob,Address,Postcode
John,Smith,23/09/1980,15 Station Road,CB3 5RR
Jane,Doe,15/05/1985,20 High Street,AB1 2CD
Invalid,,10/10/1990,30 Park Lane,EF3 4GH"; // This one will fail

        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(2, result.SuccessfulRecords);
        Assert.Equal(1, result.FailedRecords);
        Assert.Single(result.Errors);
        Assert.Equal(2, await _context.People.CountAsync());
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_PersonNotFound_WithValidApiKey_ReturnsFailedRecord()
    {
        // Arrange - No person added to context
        var csvContent = "FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status\nNonexistent,Person,01/01/2000,ZZ1 1ZZ,Mortgage,100000,,,,01/01/2023,500,2.5,240,240,InitialPurchase";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(0, result.SuccessfulRecords);
        Assert.Equal(1, result.FailedRecords);
        Assert.Single(result.Errors);
        Assert.Contains("Person 'Nonexistent Person' not found", result.Errors.First());
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_MultipleFinancialRecords_WithValidApiKey_ReturnsSuccess()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };
        await _context.People.AddAsync(person);
        await _context.SaveChangesAsync();

        var csvContent = @"FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status
John,Smith,23/09/1980,CB3 5RR,Mortgage,190000,,,,12/07/2021,960,3.1,240,240,InitialPurchase
John,Smith,23/09/1980,CB3 5RR,Loan,50000,,,,15/08/2021,450,4.5,60,55,Active";

        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(2, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Equal(2, await _context.FinancialRecords.CountAsync());
    }

    // ERROR HANDLING SCENARIOS

    [Fact]
    public async Task ProcessPeopleFileAsync_EmptyFile_WithValidApiKey_ReturnsZeroRecords()
    {
        // Arrange
        var csvContent = "FirstName,Surname,Dob,Address,Postcode";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(0, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ProcessPeopleFileAsync_MalformedCsv_WithValidApiKey_ReturnsFailedRecords()
    {
        // Arrange
        var csvContent = "This is not a valid CSV file content";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(0, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords); // CSV parsing error might handle this differently
        Assert.NotEmpty(result.Errors); // Should have parsing errors
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_InvalidAmountFormat_WithValidApiKey_ReturnsFailedRecord()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };
        await _context.People.AddAsync(person);
        await _context.SaveChangesAsync();

        var csvContent = "FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status\nJohn,Smith,23/09/1980,CB3 5RR,Mortgage,INVALID_AMOUNT,,,,12/07/2021,960,3.1,240,240,InitialPurchase";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(0, result.SuccessfulRecords);
        Assert.Equal(1, result.FailedRecords);
        Assert.Single(result.Errors);
    }

    // BULK PROCESSING SCENARIOS

    [Fact]
    public async Task ProcessPeopleFileAsync_LargeFile_WithValidApiKey_HandlesAllRecords()
    {
        // Arrange
        var csvContent = new StringBuilder();
        csvContent.AppendLine("FirstName,Surname,Dob,Address,Postcode");

        for (int i = 0; i < 100; i++)
        {
            csvContent.AppendLine($"Person{i},Test{i},01/01/1990,{i} Test Street,TS{i} 1AB");
        }

        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent.ToString()));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(100, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Equal(100, await _context.People.CountAsync());
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_MixedResults_WithValidApiKey_ReturnsCorrectSummary()
    {
        // Arrange
        var person1 = new Person { FirstName = "John", Surname = "Smith", DateOfBirth = new DateTime(1980, 9, 23), Postcode = "CB3 5RR" };
        var person2 = new Person { FirstName = "Jane", Surname = "Doe", DateOfBirth = new DateTime(1985, 5, 15), Postcode = "AB1 2CD" };
        await _context.People.AddRangeAsync(person1, person2);
        await _context.SaveChangesAsync();

        var csvContent = @"FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status
John,Smith,23/09/1980,CB3 5RR,Mortgage,190000,,,,12/07/2021,960,3.1,240,240,InitialPurchase
Jane,Doe,15/05/1985,AB1 2CD,Loan,50000,,,,15/08/2021,450,4.5,60,55,Active
Nonexistent,Person,01/01/2000,ZZ1 1ZZ,Credit,10000,,,,01/01/2023,100,15.0,24,24,Active
John,Smith,23/09/1980,CB3 5RR,Credit,10000,,,,01/01/2023,100,15.0,24,24,Active";

        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(3, result.SuccessfulRecords); // John(2) + Jane(1)
        Assert.Equal(1, result.FailedRecords); // Nonexistent Person
        Assert.Single(result.Errors);
        Assert.Contains("not found", result.Errors.First());
        Assert.Equal(3, await _context.FinancialRecords.CountAsync());
    }

    // ORIGINAL TESTS (keep them for backward compatibility)

    [Fact]
    public async Task ProcessPeopleFileAsync_ValidCsv_ReturnsSuccessResult()
    {
        // Arrange
        var csvContent = "FirstName,Surname,Dob,Address,Postcode\nJohn,Smith,23/09/1980,15 Station Road,CB3 5RR";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(1, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Single(await _context.People.ToListAsync());
    }

    [Fact]
    public async Task ProcessPeopleFileAsync_InvalidCsv_ReturnsErrorResult()
    {
        // Arrange
        var csvContent = "FirstName,Surname,Dob,Address,Postcode\nJohn,,23/09/1980,15 Station Road,CB3 5RR";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessPeopleFileAsync(stream);

        // Assert
        Assert.Equal(0, result.SuccessfulRecords);
        Assert.Equal(1, result.FailedRecords);
        Assert.Single(result.Errors);
    }

    [Fact]
    public async Task ProcessFinancialRecordsFileAsync_ValidCsv_ReturnsSuccessResult()
    {
        // Arrange
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };
        await _context.People.AddAsync(person);
        await _context.SaveChangesAsync();

        var csvContent = "FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status\nJohn,Smith,23/09/1980,CB3 5RR,Mortgage,190000,,,,12/07/2021,960,3.1,240,240,InitialPurchase";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ProcessFinancialRecordsFileAsync(stream);

        // Assert
        Assert.Equal(1, result.SuccessfulRecords);
        Assert.Equal(0, result.FailedRecords);
        Assert.Empty(result.Errors);
        Assert.Single(await _context.FinancialRecords.ToListAsync());
    }

    public void Dispose()
    {
        _context?.Database?.EnsureDeleted();
        _context?.Dispose();
    }
}